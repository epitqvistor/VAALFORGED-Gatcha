using System.Collections.Concurrent;
using System.Diagnostics;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>A pack of JPEG frames: "VPF1", width, height, count, count + 1 offsets (int32, little endian), then the pictures.</summary>
sealed class FramePack
{
    readonly byte[] _data;
    public int Width { get; }
    public int Height { get; }
    public int Count { get; }

    public FramePack(string path)
    {
        _data = File.ReadAllBytes(path);
        if (_data.Length < 20 || !_data.AsSpan(0, 4).SequenceEqual("VPF1"u8)) throw new InvalidDataException($"not a frame pack: {path}");
        Width = Int(4); Height = Int(8); Count = Int(12);
        if (Count <= 0 || Width is <= 0 or > 4096 || Height is <= 0 or > 4096 || Int(16 + Count * 4) != _data.Length) throw new InvalidDataException($"damaged frame pack: {path}");
    }

    int Int(int at) => BitConverter.ToInt32(_data, at);

    public void Decode(Jpeg jpeg, int frame, byte[] rgba)
    {
        int from = Int(16 + frame * 4);
        jpeg.Decode(_data, from, Int(20 + frame * 4) - from, Width, Height, rgba);
    }
}

/// <summary>Picture buffers kept between clips: a 2560 x 1440 frame is 15 MB, too much to allocate anew for every card.</summary>
sealed class Buffers
{
    /// <summary>How many are kept at most.</summary>
    public int Most { get; set; } = 12;
    readonly Lock _gate = new();
    readonly List<byte[]> _free = [];

    public byte[] Take(int size)
    {
        lock (_gate)
        {
            int i = _free.FindIndex(b => b.Length == size);
            if (i < 0) return new byte[size];
            byte[] found = _free[i];
            _free.RemoveAt(i);
            return found;
        }
    }

    public void Give(byte[] buffer) { lock (_gate) if (_free.Count < Most) _free.Add(buffer); }
    public void Clear() { lock (_gate) _free.Clear(); }
}

/// <summary>Plays frame packs one after another at 30 or 60 frames a second. Frames are decoded ahead on the thread pool; a frame that is
/// not ready in time is skipped, so the picture stays in step with the sound.</summary>
sealed class Movie(FramePack[] packs, bool loop, Buffers buffers, int loopFrom = 0, int fps = 30, int start = 0, Action<byte[]>? finish = null) : IClip
{
    const int Ahead = 8, Workers = 4, Enough = 5;

    readonly Lock _gate = new();
    readonly Dictionary<int, byte[]> _ready = [];
    readonly HashSet<int> _working = [];
    readonly ConcurrentBag<Jpeg> _decoders = [];
    readonly ManualResetEventSlim _idle = new(true);
    readonly int _count = packs.Sum(p => p.Count);
    double _time = (start + 0.01) / fps;
    int _shown = start - 1, _decoded;
    long _decodeTicks;
    bool _closed;

    public int Width => packs[0].Width;
    public int Height => packs[0].Height;
    public int Skipped { get; private set; }
    public string? Error { get; private set; }
    public bool Started { get; private set; }
    public int Frame => Math.Max(_shown, 0);
    public int Shown { get; private set; }
    public bool Ended => !loop && _shown >= _count - 1;
    public double DecodeMs { get { lock (_gate) return _decoded == 0 ? 0 : _decodeTicks * 1000.0 / Stopwatch.Frequency / _decoded; } }

    int Due => loop ? (int)(_time * fps) : Math.Min((int)(_time * fps), _count - 1);

    /// <summary>Advances the clock and hands the newest due frame to <paramref name="show"/>. The clock starts when a few frames are ready.</summary>
    public void Step(float seconds, Action<byte[]> show)
    {
        lock (_gate)
        {
            if (Started) _time += Math.Clamp(seconds, 0f, 0.25f);
            else Started = Ready;
            int due = Due, best = -1;
            if (Started)
                foreach (int n in _ready.Keys)
                    if (n <= due && n > best) best = n;
            if (best > _shown)
            {
                if (_shown >= start) Skipped += Math.Max(0, best - _shown - Math.Max(1, (fps + 59) / 60)); // a clip shown faster leaves pictures out by itself
                show(_ready[best]);
                Shown++;
                _shown = best;
            }
            foreach (int n in _ready.Keys.Where(n => n <= _shown || n < due).ToArray())
            { buffers.Give(_ready[n]); _ready.Remove(n); }
            Order(due, Ahead);
        }
    }

    /// <summary>Whether the first frames are there, so that the clip starts at once.</summary>
    public bool Ready { get { lock (_gate) return Started || _ready.Count >= Math.Min(Enough, _count - start); } }

    /// <summary>Decodes the first frames without starting the clock.</summary>
    public void Prepare() { lock (_gate) if (!Started) Order(start, Enough); }

    void Order(int from, int ahead)
    {
        for (int n = Math.Max(_shown + 1, from); n < from + ahead && (loop || n < _count) && _working.Count < Workers; n++)
            if (!_ready.ContainsKey(n) && _working.Add(n))
            {
                int frame = n;
                byte[] into = buffers.Take(Width * Height * 4);
                Task.Run(() => Decode(frame, into));
            }
    }

    /// <summary>Jumps forward to a frame; it shows as soon as it is decoded.</summary>
    public void SkipTo(int frame) { lock (_gate) { if (frame > Due) { _time = (frame + 0.01) / fps; _shown = Math.Max(_shown, frame - 1); } } }

    void Decode(int n, byte[] into)
    {
        long from = Stopwatch.GetTimestamp();
        string? error = null;
        try
        {
            if (!_decoders.TryTake(out Jpeg? jpeg)) jpeg = new Jpeg();
            int left = n < _count ? n : loopFrom + (n - loopFrom) % (_count - loopFrom), pack = 0; // a loop repeats the part from loopFrom on
            while (left >= packs[pack].Count) left -= packs[pack++].Count;
            packs[pack].Decode(jpeg, left, into);
            finish?.Invoke(into);
            _decoders.Add(jpeg);
        }
        catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentException) { error = $"frame {n}: {e.Message}"; }
        lock (_gate)
        {
            _working.Remove(n);
            if (error is not null) Error ??= error;
            if (error is not null || _closed) buffers.Give(into);
            else { _ready[n] = into; _decoded++; _decodeTicks += Stopwatch.GetTimestamp() - from; }
            if (_working.Count == 0) _idle.Set();
        }
    }

    /// <summary>Waits for the running decodes, so no thread still runs this assembly when the mod unloads.</summary>
    public void Dispose()
    {
        lock (_gate) { _closed = true; if (_working.Count > 0) _idle.Reset(); }
        _idle.Wait(1000);
        lock (_gate) { foreach (byte[] b in _ready.Values) buffers.Give(b); _ready.Clear(); }
    }
}
