using System.Numerics;
using System.Runtime.Intrinsics;
using Microsoft.Win32.SafeHandles;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>A film for the overlay: "VPH1", width, height, pictures a second, count, count + 1 offsets (int32, little endian), then H.264
/// pictures (see <see cref="H264"/>). Plays once, by the clock of its sound. Every picture is decoded, for each needs the one before; one that
/// comes too late is only not shown, so picture and sound stay together. <paramref name="finish"/> may still change a picture before it is shown, beside the game's thread.</summary>
sealed class FilmReel : IDisposable
{
    const int Ahead = 6;
    readonly SafeFileHandle _file;
    readonly int[] _offsets;
    readonly H264 _decoder = new();
    readonly Lock _gate = new();
    readonly Queue<(int N, byte[] Rgba)> _ready = new();
    readonly Stack<byte[]> _free = new();
    readonly ManualResetEventSlim _idle = new(true);
    byte[] _part = [];
    readonly Action<int, byte[]>? _finish;
    int _next, _due, _made, _from;
    bool _working, _closed;

    public int Width { get; }
    public int Height { get; }
    public int Fps { get; }
    public int Count { get; }
    public double Length => (double)Count / Fps;
    public int Shown { get; private set; }
    /// <summary>How often no new picture was ready when one was due.</summary>
    public int Late { get; private set; }
    /// <summary>How many pictures were never shown.</summary>
    public int Skipped { get; private set; }
    public string? Error { get; private set; }
    /// <summary>How long the longer of the two steps of a picture took, on average.</summary>
    public double MakeMs { get { lock (_gate) return _pictures == 0 ? 0 : _spent.TotalMilliseconds / _pictures; } }
    TimeSpan _spent;
    int _pictures;
    public bool Ready { get { lock (_gate) return _ready.Count >= Math.Min(Ahead, Count); } }

    public FilmReel(string path, Action<int, byte[]>? finish = null)
    {
        _finish = finish;
        _file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.SequentialScan);
        try
        {
            var head = new byte[20];
            Fill(head, 20, 0);
            if (!head.AsSpan(0, 4).SequenceEqual("VPH1"u8)) throw new InvalidDataException("not a film");
            (Width, Height, Fps, Count) = (BitConverter.ToInt32(head, 4), BitConverter.ToInt32(head, 8), BitConverter.ToInt32(head, 12), BitConverter.ToInt32(head, 16));
            if (Count is <= 0 or > 100000 || Fps is <= 0 or > 240 || Width is <= 0 or > 4096 || Height is <= 0 or > 4096) throw new InvalidDataException("damaged film");
            var table = new byte[(Count + 1) * 4];
            Fill(table, table.Length, 20);
            _offsets = new int[Count + 1];
            Buffer.BlockCopy(table, 0, _offsets, 0, table.Length);
            if (_offsets[0] != 20 + table.Length || _offsets[Count] != RandomAccess.GetLength(_file)) throw new InvalidDataException("damaged film");
            for (int i = 0; i < Count; i++) if (_offsets[i + 1] <= _offsets[i]) throw new InvalidDataException("damaged film");
        }
        catch { _file.Dispose(); throw; }
    }

    void Fill(byte[] to, int length, long at)
    {
        for (int done = 0; done < length;)
        {
            int n = RandomAccess.Read(_file, to.AsSpan(done, length - done), at + done);
            if (n == 0) throw new InvalidDataException("film too short");
            done += n;
        }
    }

    public void Prepare() { lock (_gate) Start(); }

    /// <summary>Goes on from a later picture that needs none before it.</summary>
    public void Jump(int key)
    {
        lock (_gate)
        {
            if (key <= _next) return;
            while (_ready.TryDequeue(out var old)) _free.Push(old.Rgba);
            _next = _from = _due = key;
            Start();
        }
    }

    void Start()
    {
        if (_working || _closed || Error is not null || _next >= Count || _ready.Count >= Ahead) return;
        _working = true;
        _idle.Reset();
        Task.Run(Work);
    }

    /// <summary>Hands the picture for this moment to <paramref name="show"/>, if it is a new one, and lets the next ones be made.</summary>
    public void Step(double time, Action<byte[]> show)
    {
        byte[]? picture = null;
        lock (_gate)
        {
            int before = Math.Max(_made, _from - 1), due = Math.Clamp((int)(time * Fps + .01), 0, Count - 1);
            _due = due;
            while (_ready.Count > 0 && _ready.Peek().N <= due) { if (picture is not null) _free.Push(picture); (_made, picture) = _ready.Dequeue(); }
            if (picture is not null) { Shown++; if (Shown > 1) Skipped += Math.Max(0, _made - before - 1); }
            if (_made < due) Late++;
            Start();
        }
        if (picture is null) return;
        show(picture);
        lock (_gate) _free.Push(picture);
    }

    void Work()
    {
        Task laying = Task.CompletedTask; // the picture before this one is finished while this one is decoded
        try
        {
            while (true)
            {
                int n; bool wanted; byte[]? into = null;
                lock (_gate)
                {
                    if (laying.IsCompletedSuccessfully && (_closed || _next >= Count || _ready.Count >= Ahead)) { _working = false; _idle.Set(); return; }
                    n = _closed || _next >= Count || _ready.Count >= Ahead ? -1 : _next++;
                    wanted = n >= 0 && (n >= _due || n == Count - 1);
                    if (wanted) into = _free.TryPop(out byte[]? b) ? b : new byte[Width * Height * 4];
                }
                if (n < 0) { laying.Wait(); continue; }
                long begun = System.Diagnostics.Stopwatch.GetTimestamp();
                int length = _offsets[n + 1] - _offsets[n];
                if (_part.Length < length) _part = new byte[length * 3 / 2];
                Fill(_part, length, _offsets[n]);
                Planes p = _decoder.Decode(_part, length);
                if (p.Width != Width || p.Height != Height) throw new InvalidDataException("size");
                if (into is null) continue;
                Colours.ToRgba(p, into, _decoder.Threads);
                TimeSpan decoding = System.Diagnostics.Stopwatch.GetElapsedTime(begun);
                laying.Wait();
                laying = Task.Run(() =>
                {
                    long from = System.Diagnostics.Stopwatch.GetTimestamp();
                    _finish?.Invoke(n, into);
                    TimeSpan finishing = System.Diagnostics.Stopwatch.GetElapsedTime(from);
                    lock (_gate) { _spent += decoding > finishing ? decoding : finishing; _pictures++; if (n >= _from) _ready.Enqueue((n, into)); else _free.Push(into); }
                });
            }
        }
        catch (Exception e)   // a damaged film must end the film, not the game
        {
            try { laying.Wait(); } catch (AggregateException) { } // it is told of below
            lock (_gate) { Error ??= $"picture {_next - 1}: {(e is AggregateException a ? a.InnerException ?? e : e).Message}"; _working = false; _idle.Set(); }
        }
    }

    /// <summary>Waits for the running work, so no thread still runs this assembly when the mod unloads.</summary>
    public void Dispose()
    {
        lock (_gate) _closed = true;
        bool ended = _idle.Wait(2000);
        lock (_gate) { _ready.Clear(); _free.Clear(); }
        if (ended) _file.Dispose();
    }
}

/// <summary>4:2:0 of BT.709, 16 to 235, into RGBA. The colour is drawn out smoothly in both directions, or red fire would show steps.</summary>
static class Colours
{
    public static void ToRgba(Planes p, byte[] rgba, int threads)
        => Parallel.For(0, threads, new ParallelOptions { MaxDegreeOfParallelism = threads }, () => (new short[p.Width + 16], new short[p.Width + 16]), (t, _, lines) =>
        {
            for (int y = p.Height * t / threads; y < p.Height * (t + 1) / threads; y++)
            {
                Line(p.U, p.Width / 2, p.Height / 2, y, lines.Item1);
                Line(p.V, p.Width / 2, p.Height / 2, y, lines.Item2);
                Row(p.Y.AsSpan(y * p.Width, p.Width), lines.Item1, lines.Item2, rgba.AsSpan(y * p.Width * 4, p.Width * 4));
            }
            return lines;
        }, _ => { });

    /// <summary>One line of colour at full width, times 8, around 0.</summary>
    static void Line(byte[] c, int w, int h, int y, short[] to)
    {
        int near = y >> 1, far = Math.Clamp((y & 1) == 0 ? near - 1 : near + 1, 0, h - 1);
        ReadOnlySpan<byte> a = c.AsSpan(near * w, w), b = c.AsSpan(far * w, w);
        int now = 3 * a[0] + b[0] - 512;
        for (int x = 0; x < w; x++)
        {
            int next = x + 1 < w ? 3 * a[x + 1] + b[x + 1] - 512 : now;
            to[2 * x] = (short)(2 * now); to[2 * x + 1] = (short)(now + next);
            now = next;
        }
    }

    static void Row(ReadOnlySpan<byte> luma, short[] us, short[] vs, Span<byte> to)
    {
        Vector256<int> zero = Vector256<int>.Zero, top = Vector256.Create(255), solid = Vector256.Create(255 << 24), k = Vector256.Create(76309), begin = Vector256.Create(-16 * 76309 + 32768);
        for (int x = 0; x + 8 <= luma.Length; x += 8)
        {
            Vector128<ushort> wide = Vector128.WidenLower(Vector128.CreateScalar(BitConverter.ToUInt64(luma.Slice(x, 8))).AsByte());
            (Vector128<uint> l, Vector128<uint> h) = Vector128.Widen(wide);
            Vector256<int> y = Vector256.Create(l, h).AsInt32() * k + begin, u = Wide(us, x), v = Wide(vs, x);
            Vector256<int> r = Vector256.ShiftRightArithmetic(y + v * 14686, 16), g = Vector256.ShiftRightArithmetic(y - u * 1747 - v * 4366, 16), b = Vector256.ShiftRightArithmetic(y + u * 17305, 16);
            r = Vector256.Min(Vector256.Max(r, zero), top); g = Vector256.Min(Vector256.Max(g, zero), top); b = Vector256.Min(Vector256.Max(b, zero), top);
            (r | Vector256.ShiftLeft(g, 8) | Vector256.ShiftLeft(b, 16) | solid).AsByte().CopyTo(to.Slice(x * 4, 32));
        }
    }

    static Vector256<int> Wide(short[] s, int at) { (Vector128<int> l, Vector128<int> h) = Vector128.Widen(Vector128.Create(s, at)); return Vector256.Create(l, h); }
}
