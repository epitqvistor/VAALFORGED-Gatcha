using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>One decoded picture, 4:2:0.</summary>
sealed class Planes(int width, int height)
{
    public readonly int Width = width, Height = height;
    public readonly byte[] Y = new byte[width * height], U = new byte[width * height / 4], V = new byte[width * height / 4];
}

/// <summary>Decodes our own films: H.264 baseline as x264 writes it with "-profile:v baseline -refs 1 -bf 0 -slices N". One reference picture,
/// no B pictures, no CABAC, whole macroblocks. Anything else is refused, never guessed. All memory access is checked, so a damaged file
/// ends in an exception, not in a damaged game.</summary>
sealed class H264
{
    internal int Mw, Mh, W, H;                 // in macroblocks, in pixels
    int _logFrame, _pocType, _logPoc, _initQp, _chromaOffset;
    bool _sps, _pps, _deblockControl, _pocPresent, _constrained;
    internal Planes Now = null!, Before = null!;
    internal short[] SliceOf = [], Mvx = [], Mvy = [];
    internal byte[] Nz = [], NzU = [], NzV = [], Qp = [], Kind = [];   // Kind: 0 skip or inter without inner edges, 1 inter, 2 intra
    internal sbyte[] Mode = [];
    internal int[] SliceA = new int[256], SliceB = new int[256], SliceIdc = new int[256];
    internal byte[] ChromaQp = new byte[52];
    readonly List<(int At, int Length)> _parts = [];
    readonly List<SliceDecoder> _workers = [];
    int[] _progress = [];
    bool _any;
    public int Threads { get; init; } = Math.Clamp(Environment.ProcessorCount / 2, 1, 8);

    static readonly byte[] ChromaTable = [29, 30, 31, 32, 32, 33, 34, 34, 35, 35, 36, 36, 37, 37, 37, 38, 38, 38, 39, 39, 39, 39];

    /// <summary>Decodes one picture's bytes (Annex B). The result is valid until the call after the next.</summary>
    public Planes Decode(byte[] data, int length)
    {
        _parts.Clear();
        int start = -1;
        for (int i = 0; i + 2 < length;)
        {
            int next = data.AsSpan(i, length - i).IndexOf("\0\0\u0001"u8);
            if (next < 0) break;
            if (start >= 0) _parts.Add((start, i + next - start));
            start = i = i + next + 3;
        }
        if (start >= 0) _parts.Add((start, length - start));
        var slices = new List<(int At, int Length)>();
        foreach (var part in _parts)
            switch (data[part.At] & 31)
            {
                case 7: ReadSps(new Bits(data, part.At + 1, part.Length - 1)); break;
                case 8: ReadPps(new Bits(data, part.At + 1, part.Length - 1)); break;
                case 1 or 5: slices.Add(part); break;
            }
        if (!_sps || !_pps || slices.Count == 0 || slices.Count > 256) throw new InvalidDataException("no picture");
        (Now, Before) = (Before, Now);
        Array.Fill(SliceOf, (short)-1);
        while (_workers.Count < slices.Count) _workers.Add(new SliceDecoder(this));
        int done = 0;
        var options = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        Parallel.For(0, slices.Count, options, n =>
        {
            int macroblocks = _workers[n].Run(data, slices[n].At, slices[n].Length, n);
            Interlocked.Add(ref done, macroblocks);
        });
        if (done != Mw * Mh) throw new InvalidDataException("picture not whole");
        Array.Clear(_progress);
        int row = -1;
        bool failed = false;
        Parallel.For(0, Threads, options, _ =>
        {
            var filter = new Deblock(this);
            for (int y; (y = Interlocked.Increment(ref row)) < Mh;)
                try { filter.Row(y, _progress, ref failed); }
                catch { Volatile.Write(ref failed, true); throw; }
        });
        _any = true;
        return Now;
    }

    void ReadSps(Bits b)
    {
        int profile = b.Read(8); b.Read(16); b.Ue();
        if (profile != 66) throw new InvalidDataException("not a baseline film");
        _logFrame = b.Ue() + 4;
        _pocType = b.Ue();
        if (_pocType == 0) _logPoc = b.Ue() + 4; else if (_pocType != 2) throw new InvalidDataException("order type");
        if (b.Ue() > 1) throw new InvalidDataException("more than one reference");
        b.Read(1);
        int w = b.Ue() + 1, h = b.Ue() + 1;
        if (b.Read(1) != 1) throw new InvalidDataException("interlaced");
        if (w is < 1 or > 256 || h is < 1 or > 256) throw new InvalidDataException("size");
        if (_sps && w == Mw && h == Mh) return;
        (Mw, Mh, W, H, _sps, _any) = (w, h, w * 16, h * 16, true, false);
        int n = w * h;
        (Now, Before) = (new Planes(W, H), new Planes(W, H));
        (SliceOf, Qp, Kind, _progress) = (new short[n], new byte[n], new byte[n], new int[h]);
        (Mvx, Mvy, Nz, Mode, NzU, NzV) = (new short[n * 16], new short[n * 16], new byte[n * 16], new sbyte[n * 16], new byte[n * 4], new byte[n * 4]);
    }

    void ReadPps(Bits b)
    {
        b.Ue(); b.Ue();
        if (b.Read(1) != 0) throw new InvalidDataException("CABAC");
        _pocPresent = b.Read(1) != 0;
        if (b.Ue() != 0) throw new InvalidDataException("slice groups");
        if (b.Ue() != 0) throw new InvalidDataException("references");
        b.Ue();
        if (b.Read(3) != 0) throw new InvalidDataException("weights");
        _initQp = 26 + b.Se(); b.Se(); _chromaOffset = b.Se();
        _deblockControl = b.Read(1) != 0;
        _constrained = b.Read(1) != 0;
        if (b.Read(1) != 0 || _constrained) throw new InvalidDataException("unsupported");
        for (int q = 0; q < 52; q++) { int c = Math.Clamp(q + _chromaOffset, 0, 51); ChromaQp[q] = c < 30 ? (byte)c : ChromaTable[c - 30]; }
        _pps = true;
    }

    /// <summary>Reads the slice's head: first macroblock, whether P, and its quantiser.</summary>
    internal (int First, bool P, int Qp) Head(Bits b, int type, int refIdc, int slice)
    {
        int first = b.Ue(), kind = b.Ue() % 5;
        if (kind is not (0 or 2)) throw new InvalidDataException("slice kind");
        b.Ue(); b.Read(_logFrame);
        if (type == 5) b.Ue(); else if (!_any && kind == 0) throw new InvalidDataException("begins without a whole picture");
        if (_pocType == 0) { b.Read(_logPoc); if (_pocPresent) b.Se(); }
        if (kind == 0)
        {
            if (b.Read(1) != 0 && b.Ue() != 0) throw new InvalidDataException("more than one reference");
            if (b.Read(1) != 0) throw new InvalidDataException("reordered references");
        }
        if (refIdc != 0) { if (type == 5) b.Read(2); else if (b.Read(1) != 0) throw new InvalidDataException("reference marking"); }
        int qp = _initQp + b.Se();
        if (qp is < 0 or > 51) throw new InvalidDataException("quantiser");
        int idc = 0, alpha = 0, beta = 0;
        if (_deblockControl) { idc = b.Ue(); if (idc != 1) (alpha, beta) = (b.Se() * 2, b.Se() * 2); }
        (SliceIdc[slice], SliceA[slice], SliceB[slice]) = (idc, alpha, beta);
        return (first, kind == 0, qp);
    }
}

/// <summary>Reads bits; the bytes that only guard the start codes are taken out first.</summary>
sealed class Bits
{
    byte[] _data;
    int _at, _end;     // in bits
    public Bits(int room = 1 << 16) => _data = new byte[room];
    public Bits(byte[] from, int at, int length) : this(length + 8) => Fill(from, at, length);

    public void Fill(byte[] from, int at, int length)
    {
        if (_data.Length < length + 8) _data = new byte[length * 3 / 2 + 8];
        int n = 0, zeros = 0;
        while (length > 0 && from[at + length - 1] == 0) length--;
        for (int i = at; i < at + length; i++)
        {
            byte b = from[i];
            if (zeros >= 2 && b == 3) { zeros = 0; continue; }
            zeros = b == 0 ? zeros + 1 : 0;
            _data[n++] = b;
        }
        _data.AsSpan(n, 8).Clear();
        _at = 0;
        _end = n == 0 ? 0 : n * 8 - 1 - BitOperations.TrailingZeroCount((uint)_data[n - 1]);
    }

    public bool More => _at < _end;
    /// <summary>The next 25 bits or more, at the top of the word.</summary>
    public uint Peek => BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(_at >> 3)) << (_at & 7);
    public void Skip(int n) => _at += n;
    public int Read(int n)
    {
        if (n == 0) return 0;
        if (n > 24) throw new InvalidDataException("too many bits");
        int v = (int)(Peek >> (32 - n)); _at += n; return v;
    }
    public int Ue()
    {
        uint p = Peek;
        int z = BitOperations.LeadingZeroCount(p);
        if (z <= 12) { _at += 2 * z + 1; return (int)(p >> (31 - 2 * z)) - 1; }
        if (z > 23) throw new InvalidDataException("damaged code");
        _at += z;
        return Read(z + 1) - 1;
    }
    public int Se() { int k = Ue(); return (k & 1) != 0 ? (k + 1) >> 1 : -(k >> 1); }
    public void Align() => _at = (_at + 7) & ~7;
}

/// <summary>The code tables for coefficients, as lookups.</summary>
static class Codes
{
    static readonly byte[][] TokenLen =
    [
        [1,0,0,0, 6,2,0,0, 8,6,3,0, 9,8,7,5, 10,9,8,6, 11,10,9,7, 13,11,10,8, 13,13,11,9, 13,13,13,10, 14,14,13,11, 14,14,14,13, 15,15,14,14, 15,15,15,14, 16,15,15,15, 16,16,16,15, 16,16,16,16, 16,16,16,16],
        [2,0,0,0, 6,2,0,0, 6,5,3,0, 7,6,6,4, 8,6,6,4, 8,7,7,5, 9,8,8,6, 11,9,9,6, 11,11,11,7, 12,11,11,9, 12,12,12,11, 12,12,12,11, 13,13,13,12, 13,13,13,13, 13,14,13,13, 14,14,14,13, 14,14,14,14],
        [4,0,0,0, 6,4,0,0, 6,5,4,0, 6,5,5,4, 7,5,5,4, 7,5,5,4, 7,6,6,4, 7,6,6,4, 8,7,7,5, 8,8,7,6, 9,8,8,7, 9,9,8,8, 9,9,9,8, 10,9,9,9, 10,10,10,10, 10,10,10,10, 10,10,10,10],
        [2,0,0,0, 6,1,0,0, 6,6,3,0, 6,7,7,6, 6,8,8,7],
    ];
    static readonly byte[][] TokenBits =
    [
        [1,0,0,0, 5,1,0,0, 7,4,1,0, 7,6,5,3, 7,6,5,3, 7,6,5,4, 15,6,5,4, 11,14,5,4, 8,10,13,4, 15,14,9,4, 11,10,13,12, 15,14,9,12, 11,10,13,8, 15,1,9,12, 11,14,13,8, 7,10,9,12, 4,6,5,8],
        [3,0,0,0, 11,2,0,0, 7,7,3,0, 7,10,9,5, 7,6,5,4, 4,6,5,6, 7,6,5,8, 15,6,5,4, 11,14,13,4, 15,10,9,4, 11,14,13,12, 8,10,9,8, 15,14,13,12, 11,10,9,12, 7,11,6,8, 9,8,10,1, 7,6,5,4],
        [15,0,0,0, 15,14,0,0, 11,15,13,0, 8,12,14,12, 15,10,11,11, 11,8,9,10, 9,14,13,9, 8,10,9,8, 15,14,13,13, 11,14,10,12, 15,10,13,12, 11,14,9,12, 8,10,13,8, 13,7,9,12, 9,12,11,10, 5,8,7,6, 1,4,3,2],
        [1,0,0,0, 7,1,0,0, 4,6,1,0, 3,3,2,5, 2,3,2,0],
    ];
    static readonly byte[][] ZerosLen =
    [
        [1,3,3,4,4,5,5,6,6,7,7,8,8,9,9,9], [3,3,3,3,3,4,4,4,4,5,5,6,6,6,6], [4,3,3,3,4,4,3,3,4,5,5,6,5,6], [5,3,4,4,3,3,3,4,3,4,5,5,5], [4,4,4,3,3,3,3,3,4,5,4,5], [6,5,3,3,3,3,3,3,4,3,6],
        [6,5,3,3,3,2,3,4,3,6], [6,4,5,3,2,2,3,3,6], [6,6,4,2,2,3,2,5], [5,5,3,2,2,2,4], [4,4,3,3,1,3], [4,4,2,1,3], [3,3,1,2], [2,2,1], [1,1],
        [1,2,3,3], [1,2,2], [1,1],
    ];
    static readonly byte[][] ZerosBits =
    [
        [1,3,2,3,2,3,2,3,2,3,2,3,2,3,2,1], [7,6,5,4,3,5,4,3,2,3,2,3,2,1,0], [5,7,6,5,4,3,4,3,2,3,2,1,1,0], [3,7,5,4,6,5,4,3,3,2,2,1,0], [5,4,3,7,6,5,4,3,2,1,1,0], [1,1,7,6,5,4,3,2,1,1,0],
        [1,1,5,4,3,3,2,1,1,0], [1,1,1,3,3,2,2,1,0], [1,0,1,3,2,1,1,1], [1,0,1,3,2,1,1], [0,1,1,2,1,3], [0,1,1,1,1], [0,1,1,1], [0,1,1], [0,1],
        [1,1,1,0], [1,1,0], [1,0],
    ];
    static readonly byte[][] RunLen = [[1,1], [1,2,2], [2,2,2,2], [2,2,2,3,3], [2,2,3,3,3,3], [2,3,3,3,3,3,3], [3,3,3,3,3,3,3,4,5,6,7,8,9,10,11]];
    static readonly byte[][] RunBits = [[1,0], [1,1,0], [3,2,1,0], [3,2,1,1,0], [3,2,3,2,1,0], [3,0,1,3,2,5,4], [7,6,5,4,3,2,1,1,1,1,1,1,1,1,1]];

    /// <summary>[table][the next bits] = value &lt;&lt; 8 | length; 0 where no code begins so.</summary>
    public static readonly ushort[][] Token = Build(TokenLen, TokenBits, 16), Zeros = Build(ZerosLen, ZerosBits, 9), Run = Build(RunLen, RunBits, 11);

    static ushort[][] Build(byte[][] lengths, byte[][] bits, int width)
    {
        var all = new ushort[lengths.Length][];
        for (int t = 0; t < all.Length; t++)
        {
            all[t] = new ushort[1 << width];
            for (int v = 0; v < lengths[t].Length; v++)
            {
                int n = lengths[t][v];
                if (n == 0) continue;
                var part = all[t].AsSpan(bits[t][v] << (width - n), 1 << (width - n));
                if (part.ContainsAnyExcept((ushort)0)) throw new InvalidOperationException($"code table {t} is wrong at {v}");
                part.Fill((ushort)(v << 8 | n));
            }
        }
        return all;
    }
}

/// <summary>Decodes one slice, a band of the picture, without the smoothing of edges.</summary>
sealed class SliceDecoder(H264 d)
{
    static readonly byte[] CbpIntra = [47,31,15,0,23,27,29,30,7,11,13,14,39,43,45,46,16,3,5,10,12,19,21,26,28,35,37,42,44,1,2,4,8,17,18,20,24,6,9,22,25,32,33,34,36,40,38,41];
    static readonly byte[] CbpInter = [0,16,1,2,4,8,32,3,5,10,12,15,47,7,11,13,14,6,9,31,35,37,42,44,33,34,36,40,39,43,45,46,17,18,20,24,19,21,26,28,23,27,29,30,22,25,38,41];
    static readonly byte[] BlockX = [0,1,0,1,2,3,2,3,0,1,0,1,2,3,2,3], BlockY = [0,0,1,1,0,0,1,1,2,2,3,3,2,2,3,3];
    static readonly byte[] Zigzag = [0,1,4,8,5,2,3,6,9,12,13,10,7,11,14,15];
    static readonly byte[] Scale = [10,16,13, 11,18,14, 13,20,16, 14,23,18, 16,25,20, 18,29,23];
    static readonly bool[] UpRight = MakeUpRight();   // inside the macroblock: is the block up and to the right already there?
    static readonly int[] Dequant = MakeDequant();    // [qp * 16 + place]

    static bool[] MakeUpRight()
    {
        var order = new int[16]; var r = new bool[16];
        for (int i = 0; i < 16; i++) order[BlockY[i] * 4 + BlockX[i]] = i;
        for (int i = 4; i < 16; i++) r[i] = (i & 3) != 3 && order[i - 3] < order[i];
        return r;
    }
    static int[] MakeDequant()
    {
        var t = new int[52 * 16];
        for (int q = 0; q < 52; q++) for (int i = 0; i < 16; i++) { int x = i & 1, y = (i >> 2) & 1; t[q * 16 + i] = Scale[q % 6 * 3 + (x + y == 0 ? 0 : x + y == 2 ? 1 : 2)] << (q / 6); }
        return t;
    }

    readonly Bits _b = new();
    readonly int[] _c = new int[24 * 16], _dc = new int[16], _levels = new int[16];
    readonly int[] _last = new int[24];               // per block: 0 empty, 1 only the first coefficient, 2 more
    readonly byte[] _edge = new byte[40 * 32], _half1 = new byte[16 * 24], _half2 = new byte[16 * 24], _p = new byte[13];
    readonly short[] _mid = new short[16 * 24];
    readonly int[] _sub = new int[4];
    Planes _to = null!, _from = null!;
    int _slice, _mb, _mx, _my, _qp, _filled;          // _filled: the current macroblock's 4x4 blocks that have their movement
    bool _left, _up, _upLeft, _upRight;

    public int Run(byte[] data, int at, int length, int slice)
    {
        (_to, _from, _slice) = (d.Now, d.Before, slice);
        _b.Fill(data, at + 1, length - 1);
        (int first, bool inter, int qp) = d.Head(_b, data[at] & 31, data[at] >> 5 & 3, slice);
        int n = first, total = d.Mw * d.Mh;
        _qp = qp;
        while (_b.More)
        {
            if (inter)
            {
                for (int skip = _b.Ue(); skip > 0; skip--) { Begin(n++, total); Skipped(); }
                if (!_b.More) break;
            }
            Begin(n++, total);
            int type = _b.Ue();
            if (inter && type < 5) Inter(type); else Intra(inter ? type - 5 : type);
        }
        return n - first;
    }

    void Begin(int n, int total)
    {
        if (n >= total) throw new InvalidDataException("too many macroblocks");
        (_mb, _mx, _my, _filled) = (n, n % d.Mw, n / d.Mw, 0);
        bool Same(int m) => d.SliceOf[m] == _slice;
        _left = _mx > 0 && Same(n - 1);
        _up = _my > 0 && Same(n - d.Mw);
        _upLeft = _mx > 0 && _my > 0 && Same(n - d.Mw - 1);
        _upRight = _my > 0 && _mx + 1 < d.Mw && Same(n - d.Mw + 1);
        d.SliceOf[n] = (short)_slice;
    }

    // ---- movement

    /// <summary>The movement of the 4x4 block at (x, y) of this macroblock, which may lie in a neighbour. -2 not there, -1 no movement (drawn anew), 0 yes.</summary>
    int Move(int x, int y, out int mx, out int my)
    {
        mx = my = 0;
        int m = _mb;
        if (y < 0)
        {
            if (x < 0) { if (!_upLeft) return -2; m -= d.Mw + 1; }
            else if (x > 3) { if (!_upRight) return -2; m -= d.Mw - 1; }
            else { if (!_up) return -2; m -= d.Mw; }
        }
        else if (x < 0) { if (!_left) return -2; m--; }
        else if (x > 3 || (_filled >> (y * 4 + x) & 1) == 0) return -2;
        if (d.Kind[m] == 2 && m != _mb) return -1;
        int i = m * 16 + (y & 3) * 4 + (x & 3);
        (mx, my) = (d.Mvx[i], d.Mvy[i]);
        return 0;
    }

    static int Median(int a, int b, int c) => Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));

    /// <summary>What movement to expect. side: 0 the middle of three, 1 left first, 2 above first, 3 above right first.</summary>
    (int X, int Y) Expect(int x, int y, int w, int side)
    {
        int a = Move(x - 1, y, out int ax, out int ay), b = Move(x, y - 1, out int bx, out int by), c = Move(x + w, y - 1, out int cx, out int cy);
        if (c == -2) c = Move(x - 1, y - 1, out cx, out cy);
        if (side == 1 && a == 0) return (ax, ay);
        if (side == 2 && b == 0) return (bx, by);
        if (side == 3 && c == 0) return (cx, cy);
        if ((b == -2 && c == -2) || (a == 0 && b != 0 && c != 0)) return (ax, ay);
        if (b == 0 && a != 0 && c != 0) return (bx, by);
        if (c == 0 && a != 0 && b != 0) return (cx, cy);
        return (Median(ax, bx, cx), Median(ay, by, cy));
    }

    void Place(int x, int y, int w, int h, int mx, int my)
    {
        for (int j = y; j < y + h; j++)
        {
            int i = _mb * 16 + j * 4 + x;
            d.Mvx.AsSpan(i, w).Fill((short)mx); d.Mvy.AsSpan(i, w).Fill((short)my);
            _filled |= ((1 << w) - 1) << (j * 4 + x);
        }
        Luma(_mx * 16 + x * 4, _my * 16 + y * 4, w * 4, h * 4, mx, my);
        Chroma(_from.U, _to.U, _mx * 8 + x * 2, _my * 8 + y * 2, w * 2, h * 2, mx, my);
        Chroma(_from.V, _to.V, _mx * 8 + x * 2, _my * 8 + y * 2, w * 2, h * 2, mx, my);
    }

    void Moved(int x, int y, int w, int h, int side)
    {
        (int px, int py) = Expect(x, y, w, side);
        px += _b.Se(); py += _b.Se();
        Place(x, y, w, h, px, py);
    }

    void Empty()
    {
        d.Nz.AsSpan(_mb * 16, 16).Clear(); d.NzU.AsSpan(_mb * 4, 4).Clear(); d.NzV.AsSpan(_mb * 4, 4).Clear();
    }

    void Skipped()
    {
        (d.Kind[_mb], d.Qp[_mb]) = (0, (byte)_qp);
        d.Mode.AsSpan(_mb * 16, 16).Fill(2);
        Empty();
        int a = Move(-1, 0, out int ax, out int ay), b = Move(0, -1, out int bx, out int by);
        (int x, int y) = a == -2 || b == -2 || (a == 0 && ax == 0 && ay == 0) || (b == 0 && bx == 0 && by == 0) ? (0, 0) : Expect(0, 0, 4, 0);
        Place(0, 0, 4, 4, x, y);
    }

    void Inter(int type)
    {
        d.Kind[_mb] = 1;
        d.Mode.AsSpan(_mb * 16, 16).Fill(2);
        switch (type)
        {
            case 0: Moved(0, 0, 4, 4, 0); break;
            case 1: Moved(0, 0, 4, 2, 2); Moved(0, 2, 4, 2, 1); break;
            case 2: Moved(0, 0, 2, 4, 1); Moved(2, 0, 2, 4, 3); break;
            default:
                for (int i = 0; i < 4; i++) if ((_sub[i] = _b.Ue()) > 3) throw new InvalidDataException("block kind");
                for (int i = 0; i < 4; i++)
                {
                    int x = (i & 1) * 2, y = (i >> 1) * 2;
                    switch (_sub[i])
                    {
                        case 0: Moved(x, y, 2, 2, 0); break;
                        case 1: Moved(x, y, 2, 1, 0); Moved(x, y + 1, 2, 1, 0); break;
                        case 2: Moved(x, y, 1, 2, 0); Moved(x + 1, y, 1, 2, 0); break;
                        default: Moved(x, y, 1, 1, 0); Moved(x + 1, y, 1, 1, 0); Moved(x, y + 1, 1, 1, 0); Moved(x + 1, y + 1, 1, 1, 0); break;
                    }
                }
                break;
        }
        int code = _b.Ue();
        if (code > 47) throw new InvalidDataException("block pattern");
        int cbp = CbpInter[code];
        if (cbp != 0) Quantiser();
        d.Qp[_mb] = (byte)_qp;
        Residual(cbp, false);
        if ((cbp & 15) != 0)
            for (int i = 0; i < 16; i++) if (_last[i] != 0) Add(_to.Y, (_my * 16 + BlockY[i] * 4) * d.W + _mx * 16 + BlockX[i] * 4, d.W, i);
        AddChroma(cbp);
        if (type == 0 && (cbp & 15) == 0) d.Kind[_mb] = 0;
    }

    void Quantiser() { int q = _qp + _b.Se(); _qp = ((q % 52) + 52) % 52; }

    // ---- pictures drawn anew

    void Intra(int type)
    {
        d.Kind[_mb] = 2;
        d.Mvx.AsSpan(_mb * 16, 16).Clear(); d.Mvy.AsSpan(_mb * 16, 16).Clear();
        if (type == 25) { Raw(); return; }
        if (type > 25) throw new InvalidDataException("macroblock kind");
        var modes = d.Mode.AsSpan(_mb * 16, 16);
        int stride = d.W, origin = _my * 16 * stride + _mx * 16;
        if (type == 0)
        {
            for (int i = 0; i < 16; i++)
            {
                int x = BlockX[i], y = BlockY[i];
                int a = x > 0 ? modes[y * 4 + x - 1] : _left ? d.Mode[(_mb - 1) * 16 + y * 4 + 3] : -1, b = y > 0 ? modes[y * 4 - 4 + x] : _up ? d.Mode[(_mb - d.Mw) * 16 + 12 + x] : -1;
                int want = a < 0 || b < 0 ? 2 : Math.Min(a, b);
                if (_b.Read(1) == 0) { int r = _b.Read(3); want = r < want ? r : r + 1; }
                modes[y * 4 + x] = (sbyte)want;
            }
            int chroma = _b.Ue(), code = _b.Ue();
            if (code > 47) throw new InvalidDataException("block pattern");
            int cbp = CbpIntra[code];
            if (cbp != 0) Quantiser();
            d.Qp[_mb] = (byte)_qp;
            Residual(cbp, false);
            for (int i = 0; i < 16; i++)
            {
                int x = BlockX[i], y = BlockY[i], at = origin + y * 4 * stride + x * 4;
                bool right = y == 0 ? x < 3 ? _up : _upRight : UpRight[y * 4 + x];
                Small(at, stride, modes[y * 4 + x], x > 0 || _left, y > 0 || _up, x > 0 ? y > 0 || _up : y > 0 ? _left : _upLeft, right);
                if (_last[i] != 0) Add(_to.Y, at, stride, i);
            }
            PredictChroma(chroma);
            AddChroma(cbp);
        }
        else
        {
            modes.Fill(2);
            int t = type - 1, cbp = (t >= 12 ? 15 : 0) | (t / 4 % 3) << 4, chroma = _b.Ue();
            Quantiser();
            d.Qp[_mb] = (byte)_qp;
            Residual(cbp, true);
            Large(_to.Y, origin, stride, 16, t & 3);
            for (int i = 0; i < 16; i++) if (_last[i] != 0) Add(_to.Y, origin + BlockY[i] * 4 * stride + BlockX[i] * 4, stride, i);
            PredictChroma(chroma);
            AddChroma(cbp);
        }
    }

    void Raw()
    {
        _b.Align();
        d.Qp[_mb] = 0;
        d.Mode.AsSpan(_mb * 16, 16).Fill(2);
        d.Nz.AsSpan(_mb * 16, 16).Fill(16); d.NzU.AsSpan(_mb * 4, 4).Fill(16); d.NzV.AsSpan(_mb * 4, 4).Fill(16);
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) _to.Y[(_my * 16 + y) * d.W + _mx * 16 + x] = (byte)_b.Read(8);
        foreach (byte[] p in new[] { _to.U, _to.V }) for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) p[(_my * 8 + y) * d.W / 2 + _mx * 8 + x] = (byte)_b.Read(8);
    }

    static byte Clip(int v) => (byte)((uint)v <= 255 ? v : v < 0 ? 0 : 255);

    /// <summary>A 16x16 field, or 8x8 of colour (whose flat mode is made elsewhere). mode: 0 from above, 1 from the left, 2 flat, 3 slope.</summary>
    void Large(byte[] p, int at, int stride, int size, int mode)
    {
        if ((mode == 0 && !_up) || (mode == 1 && !_left) || (mode == 3 && !(_up && _left && _upLeft))) throw new InvalidDataException("no neighbour");
        switch (mode)
        {
            case 0: for (int y = 0; y < size; y++) p.AsSpan(at - stride, size).CopyTo(p.AsSpan(at + y * stride)); break;
            case 1: for (int y = 0; y < size; y++) p.AsSpan(at + y * stride, size).Fill(p[at + y * stride - 1]); break;
            case 2:
                int s = 0, n = 0;
                if (_up) { for (int x = 0; x < size; x++) s += p[at - stride + x]; n += size; }
                if (_left) { for (int y = 0; y < size; y++) s += p[at + y * stride - 1]; n += size; }
                byte v = n == 0 ? (byte)128 : (byte)((s + n / 2) / n);
                for (int y = 0; y < size; y++) p.AsSpan(at + y * stride, size).Fill(v);
                break;
            default:
                int half = size / 2, h = 0, w = 0;
                for (int i = 1; i <= half; i++) { h += i * (p[at - stride + half - 1 + i] - p[at - stride + half - 1 - i]); w += i * (p[at + (half - 1 + i) * stride - 1] - p[at + (half - 1 - i) * stride - 1]); }
                (int b, int c) = size == 16 ? ((5 * h + 32) >> 6, (5 * w + 32) >> 6) : ((34 * h + 32) >> 6, (34 * w + 32) >> 6);
                int a = 16 * (p[at + (size - 1) * stride - 1] + p[at - stride + size - 1]);
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) p[at + y * stride + x] = Clip((a + b * (x - half + 1) + c * (y - half + 1) + 16) >> 5);
                break;
        }
    }

    void PredictChroma(int mode)
    {
        int stride = d.W / 2, at = _my * 8 * stride + _mx * 8;
        foreach (byte[] p in (ReadOnlySpan<byte[]>)[_to.U, _to.V])
        {
            if (mode > 3) throw new InvalidDataException("colour mode");
            if (mode != 0) { Large(p, at, stride, 8, mode == 1 ? 1 : mode == 2 ? 0 : 3); continue; }
            for (int i = 0; i < 4; i++)
            {
                int x = (i & 1) * 4, y = (i >> 1) * 4, up = 0, left = 0;
                if (_up) for (int k = 0; k < 4; k++) up += p[at - stride + x + k];
                if (_left) for (int k = 0; k < 4; k++) left += p[at + (y + k) * stride - 1];
                int v = i switch
                {
                    1 when _up => (up + 2) >> 2,
                    2 when _left => (left + 2) >> 2,
                    _ => _up && _left ? (up + left + 4) >> 3 : _up ? (up + 2) >> 2 : _left ? (left + 2) >> 2 : 128,
                };
                for (int k = 0; k < 4; k++) p.AsSpan(at + (y + k) * stride + x, 4).Fill((byte)v);
            }
        }
    }

    /// <summary>A 4x4 field. _p holds its neighbours in one line: from the lower left up to the corner (4) and on to the upper right.</summary>
    void Small(int at, int s, int mode, bool left, bool up, bool corner, bool right)
    {
        byte[] y = _to.Y;
        Span<byte> p = _p;
        if (left) for (int i = 0; i < 4; i++) p[3 - i] = y[at + i * s - 1];
        if (corner) p[4] = y[at - s - 1];
        if (up) { y.AsSpan(at - s, 4).CopyTo(p[5..]); if (right) y.AsSpan(at - s + 4, 4).CopyTo(p[9..]); else p[9..].Fill(p[8]); }
        if (mode switch { 0 or 3 or 7 => !up, 1 or 8 => !left, 2 => false, _ => !(up && left && corner) }) throw new InvalidDataException("no neighbour");
        switch (mode)
        {
            case 0: for (int j = 0; j < 4; j++) p.Slice(5, 4).CopyTo(y.AsSpan(at + j * s)); return;
            case 1: for (int j = 0; j < 4; j++) y.AsSpan(at + j * s, 4).Fill(p[3 - j]); return;
            case 2:
                int a = p[0] + p[1] + p[2] + p[3], b = p[5] + p[6] + p[7] + p[8];
                int v = up && left ? (a + b + 4) >> 3 : left ? (a + 2) >> 2 : up ? (b + 2) >> 2 : 128;
                for (int j = 0; j < 4; j++) y.AsSpan(at + j * s, 4).Fill((byte)v);
                return;
        }
        static byte Two(Span<byte> p, int i) => (byte)((p[i] + p[i + 1] + 1) >> 1);
        static byte Three(Span<byte> p, int i) => (byte)((p[i - 1] + 2 * p[i] + p[i + 1] + 2) >> 2);
        for (int j = 0; j < 4; j++)
            for (int i = 0; i < 4; i++)
            {
                byte v;
                switch (mode)
                {
                    case 3: v = i + j == 6 ? (byte)((p[11] + 3 * p[12] + 2) >> 2) : Three(p, 6 + i + j); break;
                    case 4: v = Three(p, 4 + i - j); break;
                    case 5: { int z = 2 * i - j; v = z >= 0 ? (z & 1) == 0 ? Two(p, 4 + i - (j >> 1)) : Three(p, 4 + i - (j >> 1)) : z == -1 ? Three(p, 4) : Three(p, 5 - j); break; }
                    case 6: { int z = 2 * j - i; v = z >= 0 ? (z & 1) == 0 ? Two(p, 3 - j + (i >> 1)) : Three(p, 4 - j + (i >> 1)) : z == -1 ? Three(p, 4) : Three(p, 3 + i); break; }
                    case 7: v = (j & 1) == 0 ? Two(p, 5 + i + (j >> 1)) : Three(p, 6 + i + (j >> 1)); break;
                    default:
                        int k = i + 2 * j;
                        v = k > 5 ? p[0] : k == 5 ? (byte)((p[1] + 3 * p[0] + 2) >> 2) : (k & 1) == 0 ? Two(p, 2 - j - (i >> 1)) : Three(p, 2 - j - (i >> 1));
                        break;
                }
                y[at + j * s + i] = v;
            }
    }

    // ---- what is left to add

    int Around(byte[] nz, int per, int x, int y)
    {
        int n = per * per, side = per - 1;
        int a = x > 0 ? nz[_mb * n + y * per + x - 1] : _left ? nz[(_mb - 1) * n + y * per + side] : -1;
        int b = y > 0 ? nz[_mb * n + (y - 1) * per + x] : _up ? nz[(_mb - d.Mw) * n + side * per + x] : -1;
        return a >= 0 && b >= 0 ? (a + b + 1) >> 1 : a >= 0 ? a : b >= 0 ? b : 0;
    }

    void Residual(int cbp, bool large)
    {
        Array.Clear(_last);
        int nz = _mb * 16;
        int dequant = _qp * 16;
        if (large)
        {
            Array.Clear(_dc);
            if (Read(Around(d.Nz, 4, 0, 0), 16, 0, _dc, 0, null, 0) > 0) LargeDc();
        }
        if ((cbp & 15) == 0) d.Nz.AsSpan(nz, 16).Clear();
        else
            for (int i = 0; i < 16; i++)
            {
                int x = BlockX[i], y = BlockY[i], n = 0;
                if ((cbp >> (i >> 2) & 1) != 0)
                {
                    n = Read(Around(d.Nz, 4, x, y), large ? 15 : 16, large ? 1 : 0, _c, i * 16, Dequant, dequant);
                    if (n > 0) _last[i] = large || n > 1 || _c[i * 16] == 0 ? 2 : 1;
                }
                d.Nz[nz + y * 4 + x] = (byte)n;
            }
        d.NzU.AsSpan(_mb * 4, 4).Clear(); d.NzV.AsSpan(_mb * 4, 4).Clear();
        if (cbp >> 4 == 0) return;
        int cq = d.ChromaQp[_qp];
        for (int c = 0; c < 2; c++)
        {
            Array.Clear(_dc, 0, 4);
            if (Read(-1, 4, 0, _dc, 0, null, 0) == 0) continue;
            int a = _dc[0] + _dc[1], b = _dc[0] - _dc[1], e = _dc[2] + _dc[3], f = _dc[2] - _dc[3], q = Scale[cq % 6 * 3] * 16 << (cq / 6);
            Span<int> v = [a + e, b + f, a - e, b - f];
            for (int k = 0; k < 4; k++) if ((_c[(16 + c * 4 + k) * 16] = (v[k] * q) >> 5) != 0) _last[16 + c * 4 + k] = 1;
        }
        if (cbp >> 4 != 2) return;
        for (int c = 0; c < 2; c++)
        {
            byte[] counts = c == 0 ? d.NzU : d.NzV;
            for (int k = 0; k < 4; k++)
            {
                int n = Read(Around(counts, 2, k & 1, k >> 1), 15, 1, _c, (16 + c * 4 + k) * 16, Dequant, cq * 16);
                counts[_mb * 4 + k] = (byte)n;
                if (n > 0) _last[16 + c * 4 + k] = 2;
            }
        }
    }

    void LargeDc()
    {
        Span<int> t = _dc;
        for (int pass = 0; pass < 2; pass++)
        {
            (int step, int next) = pass == 0 ? (1, 4) : (4, 1);
            for (int i = 0; i < 4; i++)
            {
                int o = i * next, a = t[o] + t[o + step], b = t[o] - t[o + step], c = t[o + 2 * step] + t[o + 3 * step], e = t[o + 2 * step] - t[o + 3 * step];
                (t[o], t[o + step], t[o + 2 * step], t[o + 3 * step]) = (a + c, a - c, b - e, b + e);
            }
        }
        int q = Scale[_qp % 6 * 3] * 16, s = _qp / 6;
        for (int i = 0; i < 16; i++)
        {
            int f = t[BlockY[i] * 4 + BlockX[i]], v = s >= 6 ? f * q << (s - 6) : (f * q + (1 << (5 - s))) >> (6 - s);
            if ((_c[i * 16] = v) != 0) _last[i] = 1;
        }
    }

    /// <summary>Reads one block's coefficients into <paramref name="to"/>; gives how many there are. around: the neighbours' count, -1 for the colour's first ones.</summary>
    int Read(int around, int room, int skip, int[] to, int at, int[]? scale, int scaleAt)
    {
        int total, ones;
        uint p = _b.Peek;
        if (around >= 8)
        {
            int v = (int)(p >> 26); _b.Skip(6);
            (total, ones) = v == 3 ? (0, 0) : ((v >> 2) + 1, v & 3);
        }
        else
        {
            int v = Codes.Token[around < 0 ? 3 : around < 2 ? 0 : around < 4 ? 1 : 2][p >> 16];
            if (v == 0) throw new InvalidDataException("damaged coefficients");
            _b.Skip(v & 255);
            (total, ones) = (v >> 10, v >> 8 & 3);
        }
        if (total == 0) return 0;
        if (total > room || ones > total) throw new InvalidDataException("too many coefficients");
        int[] levels = _levels;
        for (int i = 0; i < ones; i++) levels[i] = _b.Read(1) == 0 ? 1 : -1;
        int suffix = total > 10 && ones < 3 ? 1 : 0;
        for (int i = ones; i < total; i++)
        {
            int prefix = BitOperations.LeadingZeroCount(_b.Peek);
            if (prefix > 20) throw new InvalidDataException("damaged level");
            _b.Skip(prefix + 1);
            int code = Math.Min(15, prefix) << suffix, size = prefix == 14 && suffix == 0 ? 4 : prefix >= 15 ? prefix - 3 : suffix;
            code += _b.Read(size);
            if (prefix >= 15 && suffix == 0) code += 15;
            if (prefix >= 16) code += (1 << (prefix - 3)) - 4096;
            if (i == ones && ones < 3) code += 2;
            int level = (code & 1) == 0 ? (code + 2) >> 1 : (-code - 1) >> 1;
            levels[i] = level;
            if (suffix == 0) suffix = 1;
            if (suffix < 6 && Math.Abs(level) > 3 << (suffix - 1)) suffix++;
        }
        int zeros = 0;
        if (total < room)
        {
            int v = Codes.Zeros[around < 0 ? 14 + total : total - 1][_b.Peek >> 23];
            if (v == 0) throw new InvalidDataException("damaged zeros");
            _b.Skip(v & 255);
            zeros = v >> 8;
        }
        int place = zeros + total - 1 + skip;
        if (place >= room + skip) throw new InvalidDataException("too many zeros");
        for (int i = 0; ; i++)
        {
            int z = room == 4 ? place : Zigzag[place];
            to[at + z] = scale is null ? levels[i] : levels[i] * scale[scaleAt + z];
            if (i == total - 1) return total;
            if (zeros > 0)
            {
                int v = Codes.Run[Math.Min(zeros, 7) - 1][_b.Peek >> 21];
                if (v == 0 || v >> 8 > zeros) throw new InvalidDataException("damaged run");
                _b.Skip(v & 255);
                zeros -= v >> 8;
                place -= v >> 8;
            }
            place--;
        }
    }

    void AddChroma(int cbp)
    {
        if (cbp >> 4 == 0) return;
        int stride = d.W / 2, at = _my * 8 * stride + _mx * 8;
        for (int k = 0; k < 8; k++)
            if (_last[16 + k] != 0) Add(k < 4 ? _to.U : _to.V, at + (k >> 1 & 1) * 4 * stride + (k & 1) * 4, stride, 16 + k);
    }

    void Add(byte[] p, int at, int stride, int block)
    {
        Span<int> c = _c.AsSpan(block * 16, 16);
        if (_last[block] == 1)
        {
            int v = (c[0] + 32) >> 6;
            c[0] = 0;
            for (int y = 0; y < 4; y++) { Span<byte> r = p.AsSpan(at + y * stride, 4); r[0] = Clip(r[0] + v); r[1] = Clip(r[1] + v); r[2] = Clip(r[2] + v); r[3] = Clip(r[3] + v); }
            return;
        }
        for (int i = 0; i < 16; i += 4)
        {
            int e = c[i] + c[i + 2], f = c[i] - c[i + 2], g = (c[i + 1] >> 1) - c[i + 3], h = c[i + 1] + (c[i + 3] >> 1);
            (c[i], c[i + 1], c[i + 2], c[i + 3]) = (e + h, f + g, f - g, e - h);
        }
        Span<byte> r0 = p.AsSpan(at, 4), r1 = p.AsSpan(at + stride, 4), r2 = p.AsSpan(at + 2 * stride, 4), r3 = p.AsSpan(at + 3 * stride, 4);
        for (int i = 0; i < 4; i++)
        {
            int e = c[i] + c[i + 8] + 32, f = c[i] - c[i + 8] + 32, g = (c[i + 4] >> 1) - c[i + 12], h = c[i + 4] + (c[i + 12] >> 1);
            r0[i] = Clip(r0[i] + ((e + h) >> 6)); r1[i] = Clip(r1[i] + ((f + g) >> 6)); r2[i] = Clip(r2[i] + ((f - g) >> 6)); r3[i] = Clip(r3[i] + ((e - h) >> 6));
        }
        c.Clear();
    }

    // ---- taking pieces of the picture before

    /// <summary>Where to read a piece from: the picture itself, or a copy with its border drawn out when the piece reaches over it.</summary>
    (byte[] From, int At, int Stride) Source(byte[] p, int width, int height, int x, int y, int w, int h)
    {
        if (x >= 0 && y >= 0 && x + w <= width && y + h <= height) return (p, y * width + x, width);
        for (int j = 0; j < h; j++)
        {
            int row = Math.Clamp(y + j, 0, height - 1) * width;
            for (int i = 0; i < w; i++) _edge[j * 40 + i] = p[row + Math.Clamp(x + i, 0, width - 1)];
        }
        return (_edge, 0, 40);
    }

    void Luma(int x, int y, int w, int h, int mx, int my)
    {
        int fx = mx & 3, fy = my & 3, stride = d.W, to = y * stride + x, wide = w == 16 ? 16 : 8;
        x += mx >> 2; y += my >> 2;
        byte[] dst = _to.Y;
        if ((fx | fy) == 0)
        {
            var (g, ga, gs) = Source(_from.Y, d.W, d.H, x, y, w, h);
            for (int j = 0; j < h; j++) g.AsSpan(ga + j * gs, w).CopyTo(dst.AsSpan(to + j * stride));
            return;
        }
        var (s, a, ss) = Source(_from.Y, d.W, d.H, x - 2, y - 2, wide + 5, h + 5);
        a += 2 * ss + 2;
        byte[] first = _half1, second = _half2;
        if (fy == 0) HalfX(s, a, ss, first, wide, h);
        else if (fx == 0) HalfY(s, a, ss, first, wide, h);
        else if (fx == 2) { HalfXY(s, a, ss, first, wide, h); if (fy != 2) HalfX(s, a + (fy == 3 ? ss : 0), ss, second, wide, h); }
        else if (fy == 2) { HalfXY(s, a, ss, first, wide, h); HalfY(s, a + (fx == 3 ? 1 : 0), ss, second, wide, h); }
        else { HalfX(s, a + (fy == 3 ? ss : 0), ss, first, wide, h); HalfY(s, a + (fx == 3 ? 1 : 0), ss, second, wide, h); }
        if ((fx == 2 && fy is 0 or 2) || (fy == 2 && fx == 0)) { for (int j = 0; j < h; j++) first.AsSpan(j * 16, w).CopyTo(dst.AsSpan(to + j * stride)); return; }
        int ps = 16, pa = 0;
        if (fy == 0) (second, pa, ps) = (s, a + (fx == 3 ? 1 : 0), ss); else if (fx == 0) (second, pa, ps) = (s, a + (fy == 3 ? ss : 0), ss);
        for (int j = 0; j < h; j++)
        {
            Span<byte> r = dst.AsSpan(to + j * stride, w);
            ReadOnlySpan<byte> u = first.AsSpan(j * 16, w), v = second.AsSpan(pa + j * ps, w);
            if (w == 16) Average(Vector128.Create(u), Vector128.Create(v)).CopyTo(r);
            else if (w == 8) Average(Vector128.CreateScalar(MemoryMarshal.Read<ulong>(u)).AsByte(), Vector128.CreateScalar(MemoryMarshal.Read<ulong>(v)).AsByte()).GetLower().CopyTo(r);
            else for (int i = 0; i < w; i++) r[i] = (byte)((u[i] + v[i] + 1) >> 1);
        }
    }

    static Vector128<byte> Average(Vector128<byte> a, Vector128<byte> b) => (a | b) - (Vector128.ShiftRightLogical(a ^ b, 1) & Vector128.Create((byte)127));

    /// <summary>Eight pixels as 16-bit numbers.</summary>
    static Vector128<short> Eight(byte[] s, int at) => Vector128.WidenLower(Vector128.CreateScalar(MemoryMarshal.Read<ulong>(s.AsSpan(at, 8))).AsByte()).AsInt16();
    static Vector128<short> Six(Vector128<short> a, Vector128<short> b, Vector128<short> c, Vector128<short> d, Vector128<short> e, Vector128<short> f)
        => a + f - (b + e) * 5 + (c + d) * 20;
    static void Store(Vector128<short> v, byte[] to, int at)
    {
        v = Vector128.Min(Vector128.Max(Vector128.ShiftRightArithmetic(v + Vector128.Create((short)16), 5), Vector128<short>.Zero), Vector128.Create((short)255));
        Vector128.Narrow(v.AsUInt16(), v.AsUInt16()).GetLower().CopyTo(to.AsSpan(at, 8));
    }

    static void HalfX(byte[] s, int at, int stride, byte[] to, int w, int h)
    {
        for (int x = 0; x < w; x += 8)
            for (int y = 0; y < h; y++)
            {
                int o = at + y * stride + x;
                Store(Six(Eight(s, o - 2), Eight(s, o - 1), Eight(s, o), Eight(s, o + 1), Eight(s, o + 2), Eight(s, o + 3)), to, y * 16 + x);
            }
    }

    static void HalfY(byte[] s, int at, int stride, byte[] to, int w, int h)
    {
        for (int x = 0; x < w; x += 8)
        {
            int o = at + x;
            Vector128<short> a = Eight(s, o - 2 * stride), b = Eight(s, o - stride), c = Eight(s, o), e = Eight(s, o + stride), f = Eight(s, o + 2 * stride);
            for (int y = 0; y < h; y++)
            {
                Vector128<short> g = Eight(s, o + (y + 3) * stride);
                Store(Six(a, b, c, e, f, g), to, y * 16 + x);
                (a, b, c, e, f) = (b, c, e, f, g);
            }
        }
    }

    void HalfXY(byte[] s, int at, int stride, byte[] to, int w, int h)
    {
        for (int x = 0; x < w; x += 8)
        {
            for (int y = 0; y < h + 5; y++)
            {
                int o = at + (y - 2) * stride + x;
                Six(Eight(s, o - 2), Eight(s, o - 1), Eight(s, o), Eight(s, o + 1), Eight(s, o + 2), Eight(s, o + 3)).CopyTo(_mid, y * 16 + x);
            }
            for (int y = 0; y < h; y++)
            {
                int o = y * 16 + x;
                (Vector128<int> l0, Vector128<int> h0) = Vector128.Widen(Vector128.Create(_mid, o)); (Vector128<int> l5, Vector128<int> h5) = Vector128.Widen(Vector128.Create(_mid, o + 80));
                (Vector128<int> l1, Vector128<int> h1) = Vector128.Widen(Vector128.Create(_mid, o + 16)); (Vector128<int> l4, Vector128<int> h4) = Vector128.Widen(Vector128.Create(_mid, o + 64));
                (Vector128<int> l2, Vector128<int> h2) = Vector128.Widen(Vector128.Create(_mid, o + 32)); (Vector128<int> l3, Vector128<int> h3) = Vector128.Widen(Vector128.Create(_mid, o + 48));
                Vector128<int> round = Vector128.Create(512);
                Vector128<int> lo = Vector128.ShiftRightArithmetic(l0 + l5 - (l1 + l4) * 5 + (l2 + l3) * 20 + round, 10), hi = Vector128.ShiftRightArithmetic(h0 + h5 - (h1 + h4) * 5 + (h2 + h3) * 20 + round, 10);
                Vector128<short> v = Vector128.Min(Vector128.Max(Vector128.Narrow(lo, hi), Vector128<short>.Zero), Vector128.Create((short)255));
                Vector128.Narrow(v.AsUInt16(), v.AsUInt16()).GetLower().CopyTo(to.AsSpan(o, 8));
            }
        }
    }

    void Chroma(byte[] from, byte[] dst, int x, int y, int w, int h, int mx, int my)
    {
        int fx = mx & 7, fy = my & 7, stride = d.W / 2, to = y * stride + x;
        x += mx >> 3; y += my >> 3;
        var (s, a, ss) = Source(from, stride, d.H / 2, x, y, 9, h + 1);
        if ((fx | fy) == 0) { for (int j = 0; j < h; j++) s.AsSpan(a + j * ss, w).CopyTo(dst.AsSpan(to + j * stride)); return; }
        Vector128<short> k0 = Vector128.Create((short)((8 - fx) * (8 - fy))), k1 = Vector128.Create((short)(fx * (8 - fy))), k2 = Vector128.Create((short)((8 - fx) * fy)), k3 = Vector128.Create((short)(fx * fy)), round = Vector128.Create((short)32);
        Vector128<short> p = Eight(s, a), q = Eight(s, a + 1);
        Span<byte> eight = stackalloc byte[8];
        for (int j = 0; j < h; j++)
        {
            int o = a + (j + 1) * ss;
            Vector128<short> r = Eight(s, o), t = Eight(s, o + 1);
            Vector128<ushort> v = Vector128.ShiftRightLogical((p * k0 + q * k1 + r * k2 + t * k3 + round).AsUInt16(), 6);
            (p, q) = (r, t);
            Vector64<byte> done = Vector128.Narrow(v, v).GetLower();
            if (w == 8) done.CopyTo(dst.AsSpan(to + j * stride, 8));
            else { done.CopyTo(eight); eight[..w].CopyTo(dst.AsSpan(to + j * stride)); }
        }
    }
}

/// <summary>Smooths the edges between blocks, in the order the format asks for: a row may run behind the row above it, two macroblocks back.</summary>
sealed class Deblock(H264 d)
{
    static readonly byte[] Alpha = [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,4,4,5,6,7,8,9,10,12,13,15,17,20,22,25,28,32,36,40,45,50,56,63,71,80,90,101,113,127,144,162,182,203,226,255,255];
    static readonly byte[] Beta = [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,2,2,2,3,3,3,3,4,4,4,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13,14,14,15,15,16,16,17,17,18,18];
    static readonly byte[] Tc = [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,1,1,1,1,1,1,2,2,2,2,3,3,3,4,4,4,5,6,6,7,8,9,10,11,13,
                                 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,1,1,1,1,1,1,2,2,2,2,3,3,3,4,4,5,5,6,7,8,8,10,11,12,13,15,17,
                                 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,1,1,1,1,1,1,2,2,2,2,3,3,3,4,4,4,5,6,6,7,8,9,10,11,13,14,16,18,20,23,25];
    readonly int[] _s = new int[4];

    public void Row(int y, int[] progress, ref bool failed)
    {
        Planes p = d.Now;
        int w = d.Mw;
        for (int x = 0; x < w; x++)
        {
            if (y > 0)
            {
                int need = Math.Min(x + 2, w);
                var wait = new SpinWait();
                while (Volatile.Read(ref progress[y - 1]) < need) { if (Volatile.Read(ref failed)) return; wait.SpinOnce(-1); }
            }
            int m = y * w + x, slice = d.SliceOf[m], idc = d.SliceIdc[slice];
            if (idc != 1)
            {
                if (x > 0 && (idc == 0 || d.SliceOf[m - 1] == slice)) Edge(p, m, m - 1, x, y, 0, true);
                bool inner = d.Kind[m] != 0;
                if (inner) for (int e = 1; e < 4; e++) Edge(p, m, m, x, y, e, true);
                if (y > 0 && (idc == 0 || d.SliceOf[m - w] == slice)) Edge(p, m, m - w, x, y, 0, false);
                if (inner) for (int e = 1; e < 4; e++) Edge(p, m, m, x, y, e, false);
            }
            Volatile.Write(ref progress[y], x + 1);
        }
    }

    void Edge(Planes p, int m, int n, int x, int y, int e, bool upright)
    {
        int any = 0;
        if (d.Kind[m] == 2 || d.Kind[n] == 2) { any = m == n ? 3 : 4; Array.Fill(_s, any); }
        else
            for (int k = 0; k < 4; k++)
            {
                int a = m * 16 + (upright ? k * 4 + e : e * 4 + k), b = n * 16 + (upright ? k * 4 + ((e + 3) & 3) : ((e + 3) & 3) * 4 + k);
                int s = (d.Nz[a] | d.Nz[b]) != 0 ? 2 : Math.Abs(d.Mvx[a] - d.Mvx[b]) >= 4 || Math.Abs(d.Mvy[a] - d.Mvy[b]) >= 4 ? 1 : 0;
                _s[k] = s; any |= s;
            }
        if (any == 0) return;
        int slice = d.SliceOf[m], stride = d.W, half = stride / 2;
        int q = (d.Qp[m] + d.Qp[n] + 1) >> 1, qc = (d.ChromaQp[d.Qp[m]] + d.ChromaQp[d.Qp[n]] + 1) >> 1;
        (int across, int along) = upright ? (1, stride) : (stride, 1);
        Luma(p.Y, (y * 16 + (upright ? 0 : e * 4)) * stride + x * 16 + (upright ? e * 4 : 0), across, along, q, slice);
        if ((e & 1) != 0) return;
        (across, along) = upright ? (1, half) : (half, 1);
        int at = (y * 8 + (upright ? 0 : e * 2)) * half + x * 8 + (upright ? e * 2 : 0);
        Colour(p.U, at, across, along, qc, slice);
        Colour(p.V, at, across, along, qc, slice);
    }

    static byte Clip(int v) => (byte)((uint)v <= 255 ? v : v < 0 ? 0 : 255);

    void Luma(byte[] p, int at, int s, int along, int q, int slice)
    {
        int ia = Math.Clamp(q + d.SliceA[slice], 0, 51), alpha = Alpha[ia], beta = Beta[Math.Clamp(q + d.SliceB[slice], 0, 51)];
        if (alpha == 0 || beta == 0) return;
        for (int k = 0; k < 16; k++, at += along)
        {
            int bs = _s[k >> 2];
            if (bs == 0) { k += 3; at += 3 * along; continue; }
            int p0 = p[at - s], q0 = p[at], p1 = p[at - 2 * s], q1 = p[at + s];
            if (Math.Abs(p0 - q0) >= alpha || Math.Abs(p1 - p0) >= beta || Math.Abs(q1 - q0) >= beta) continue;
            int p2 = p[at - 3 * s], q2 = p[at + 2 * s];
            bool ap = Math.Abs(p2 - p0) < beta, aq = Math.Abs(q2 - q0) < beta;
            if (bs < 4)
            {
                int t0 = Tc[(bs - 1) * 52 + ia], t = t0 + (ap ? 1 : 0) + (aq ? 1 : 0);
                int v = Math.Clamp((((q0 - p0) << 2) + (p1 - q1) + 4) >> 3, -t, t);
                p[at - s] = Clip(p0 + v); p[at] = Clip(q0 - v);
                if (ap) p[at - 2 * s] = (byte)(p1 + Math.Clamp((p2 + ((p0 + q0 + 1) >> 1) - (p1 << 1)) >> 1, -t0, t0));
                if (aq) p[at + s] = (byte)(q1 + Math.Clamp((q2 + ((p0 + q0 + 1) >> 1) - (q1 << 1)) >> 1, -t0, t0));
            }
            else
            {
                bool strong = Math.Abs(p0 - q0) < (alpha >> 2) + 2;
                if (strong && ap)
                {
                    int p3 = p[at - 4 * s];
                    p[at - s] = (byte)((p2 + 2 * p1 + 2 * p0 + 2 * q0 + q1 + 4) >> 3); p[at - 2 * s] = (byte)((p2 + p1 + p0 + q0 + 2) >> 2); p[at - 3 * s] = (byte)((2 * p3 + 3 * p2 + p1 + p0 + q0 + 4) >> 3);
                }
                else p[at - s] = (byte)((2 * p1 + p0 + q1 + 2) >> 2);
                if (strong && aq)
                {
                    int q3 = p[at + 3 * s];
                    p[at] = (byte)((p1 + 2 * p0 + 2 * q0 + 2 * q1 + q2 + 4) >> 3); p[at + s] = (byte)((p0 + q0 + q1 + q2 + 2) >> 2); p[at + 2 * s] = (byte)((2 * q3 + 3 * q2 + q1 + q0 + p0 + 4) >> 3);
                }
                else p[at] = (byte)((2 * q1 + q0 + p1 + 2) >> 2);
            }
        }
    }

    void Colour(byte[] p, int at, int s, int along, int q, int slice)
    {
        int ia = Math.Clamp(q + d.SliceA[slice], 0, 51), alpha = Alpha[ia], beta = Beta[Math.Clamp(q + d.SliceB[slice], 0, 51)];
        if (alpha == 0 || beta == 0) return;
        for (int k = 0; k < 8; k++, at += along)
        {
            int bs = _s[k >> 1];
            if (bs == 0) continue;
            int p0 = p[at - s], q0 = p[at], p1 = p[at - 2 * s], q1 = p[at + s];
            if (Math.Abs(p0 - q0) >= alpha || Math.Abs(p1 - p0) >= beta || Math.Abs(q1 - q0) >= beta) continue;
            if (bs == 4) { p[at - s] = (byte)((2 * p1 + p0 + q1 + 2) >> 2); p[at] = (byte)((2 * q1 + q0 + p1 + 2) >> 2); continue; }
            int t = Tc[(bs - 1) * 52 + ia] + 1, v = Math.Clamp((((q0 - p0) << 2) + (p1 - q1) + 4) >> 3, -t, t);
            p[at - s] = Clip(p0 + v); p[at] = Clip(q0 - v);
        }
    }
}
