using System.Collections.Concurrent;
using Microsoft.Win32.SafeHandles;

namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>A pack of JPEG frames: "VPF1", width, height, count, count + 1 offsets (int32, little endian), then the pictures. Each picture is
/// read from the disk when it is needed: the whole film would take hundreds of megabytes of the game's memory.</summary>
sealed class FramePack : IDisposable
{
    readonly SafeFileHandle _file;
    readonly int[] _offsets;
    public int Width { get; }
    public int Height { get; }
    public int Count { get; }

    public FramePack(string path)
    {
        _file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.RandomAccess);
        try
        {
            byte[] head = Read(0, 16);
            if (!head.AsSpan(0, 4).SequenceEqual("VPF1"u8)) throw new InvalidDataException("not a frame pack");
            Width = BitConverter.ToInt32(head, 4); Height = BitConverter.ToInt32(head, 8); Count = BitConverter.ToInt32(head, 12);
            if (Count is <= 0 or > 100000 || Width is <= 0 or > 4096 || Height is <= 0 or > 4096) throw new InvalidDataException("damaged frame pack");
            byte[] table = Read(16, (Count + 1) * 4);
            _offsets = new int[Count + 1];
            Buffer.BlockCopy(table, 0, _offsets, 0, table.Length);
            if (_offsets[0] != 16 + table.Length || _offsets[Count] != RandomAccess.GetLength(_file)) throw new InvalidDataException("damaged frame pack");
            for (int i = 0; i < Count; i++) if (_offsets[i + 1] <= _offsets[i]) throw new InvalidDataException("damaged frame pack");
        }
        catch { _file.Dispose(); throw; }
    }

    byte[] Read(long at, int length)
    {
        byte[] data = new byte[length];
        for (int done = 0; done < length;)
        {
            int n = RandomAccess.Read(_file, data.AsSpan(done), at + done);
            if (n == 0) throw new InvalidDataException("frame pack too short");
            done += n;
        }
        return data;
    }

    public void Decode(Jpeg jpeg, int frame, byte[] rgba)
    {
        byte[] data = Read(_offsets[frame], _offsets[frame + 1] - _offsets[frame]);
        jpeg.Decode(data, 0, data.Length, Width, Height, rgba);
    }

    public void Dispose() => _file.Dispose();
}

/// <summary>Plays a frame pack round and round. Frames are decoded ahead on the thread pool; when one is not ready in time, the film
/// waits for it: a short wait is not seen, a jump is.</summary>
sealed class Film(FramePack pack, int fps) : IDisposable
{
    const int Ahead = 12, Workers = 6, Enough = 8;

    readonly Lock _gate = new();
    readonly Dictionary<long, byte[]> _ready = [];
    readonly HashSet<long> _working = [];
    readonly Stack<byte[]> _free = [];
    readonly ConcurrentBag<Jpeg> _decoders = [];
    readonly ManualResetEventSlim _idle = new(true);
    double _time;
    long _shown = -1;
    bool _closed;

    public int Width => pack.Width;
    public int Height => pack.Height;
    public bool Started { get; private set; }
    public long Skipped { get; private set; }
    public long Shown { get; private set; }
    /// <summary>Seconds the film stood still because a picture was not ready.</summary>
    public double Waited { get; private set; }
    public string? Error { get; private set; }

    /// <summary>Advances the clock and hands the newest due frame to <paramref name="show"/>.</summary>
    public void Step(float seconds, Action<byte[]> show)
    {
        lock (_gate)
        {
            if (Started) _time += Math.Clamp(seconds, 0f, 0.25f);
            else Started = _ready.Count >= Enough;
            long due = (long)(_time * fps + 0.01), best = -1;
            if (Started)
                foreach (long n in _ready.Keys)
                    if (n <= due && n > best) best = n;
            if (Started && best < due)
            {
                double until = (Math.Max(best, _shown) + 1.0) / fps;
                if (_time > until) { Waited += _time - until; _time = until; }
                due = Math.Min(due, Math.Max(best, _shown) + 1);
            }
            if (best > _shown)
            {
                if (_shown >= 0) Skipped += best - _shown - 1;
                show(_ready[best]);
                _shown = best; Shown++;
            }
            foreach (long n in _ready.Keys.Where(n => n <= _shown || n < due).ToArray()) { _free.Push(_ready[n]); _ready.Remove(n); }
            for (long n = Math.Max(_shown + 1, due); n < due + Ahead && _working.Count < Workers; n++)
                if (!_ready.ContainsKey(n) && _working.Add(n))
                {
                    long frame = n;
                    byte[] into = _free.TryPop(out byte[]? b) ? b : new byte[Width * Height * 4];
                    _idle.Reset();
                    Task.Run(() => Decode(frame, into));
                }
        }
    }

    void Decode(long n, byte[] into)
    {
        string? error = null;
        try
        {
            if (!_decoders.TryTake(out Jpeg? jpeg)) jpeg = new Jpeg();
            pack.Decode(jpeg, (int)(n % pack.Count), into);
            _decoders.Add(jpeg);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or IndexOutOfRangeException or ArgumentException or ObjectDisposedException) { error = $"frame {n % pack.Count}: {e.Message}"; }
        lock (_gate)
        {
            _working.Remove(n);
            if (error is not null) Error ??= error;
            else if (!_closed) _ready[n] = into;
            if (_working.Count == 0) _idle.Set();
        }
    }

    /// <summary>Waits for the running decodes, so no thread still runs this assembly when the mod unloads.</summary>
    public void Dispose()
    {
        lock (_gate) _closed = true;
        _idle.Wait(1000);
        lock (_gate) { _ready.Clear(); _free.Clear(); }
        pack.Dispose();
    }
}
