using System.Runtime.CompilerServices;
namespace Vaalytics.Mods.ReliquaryHall.Client;

/// <summary>Baseline JPEG decoder (8-bit, 1 or 3 components, sampling 1 or 2, no progressive). LECE plays no video and .NET has no
/// JPEG decoder, so the pictures of the offering are decoded here. One instance per thread; it keeps its buffers.</summary>
sealed class Jpeg
{
    static ReadOnlySpan<byte> ZigZag =>
    [
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63,
    ];

    sealed class Huffman
    {
        public readonly ushort[] Fast = new ushort[65536]; // next 16 bits -> length << 8 | symbol; 0 = no such code
        public void Build(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> symbols)
        {
            Array.Clear(Fast);
            int code = 0, k = 0;
            for (int len = 1; len <= 16; len++, code <<= 1)
                for (int i = 0; i < counts[len - 1]; i++, code++, k++)
                    Fast.AsSpan(code << (16 - len), 1 << (16 - len)).Fill((ushort)(len << 8 | symbols[k]));
        }
    }

    sealed class Component
    {
        public int H, V, Quant, Dc, Ac, Previous, Stride;
        public byte[] Plane = [];
    }

    readonly int[][] _quant = [new int[64], new int[64], new int[64], new int[64]];
    readonly Huffman[] _huffman = [new(), new(), new(), new(), new(), new(), new(), new()];
    readonly int[] _block = new int[64], _work = new int[64];
    Component[] _parts = [];
    byte[] _data = [];
    int _at, _end, _bits;
    ulong _hold;

    /// <summary>Decodes one picture of the given size into <paramref name="rgba"/> (width * height * 4 bytes).</summary>
    public void Decode(byte[] data, int start, int length, int width, int height, byte[] rgba)
    {
        _data = data; _at = start + 2; _end = start + length; _hold = 0; _bits = 0;
        int restart = 0;
        while (_at + 4 <= _end)
        {
            if (data[_at] != 0xFF) throw new InvalidDataException("JPEG marker expected");
            int marker = data[_at + 1], size = data[_at + 2] << 8 | data[_at + 3], p = _at + 4, stop = _at + 2 + size;
            if (stop > _end) throw new InvalidDataException("JPEG segment too long");
            _at = stop;
            switch (marker)
            {
                case 0xDB:
                    while (p < stop)
                    {
                        int info = data[p++];
                        if (info > 3) throw new InvalidDataException("only 8-bit quantization tables");
                        for (int i = 0; i < 64; i++) _quant[info][ZigZag[i]] = data[p++];
                    }
                    break;
                case 0xC4:
                    while (p < stop)
                    {
                        int info = data[p++], total = 0;
                        for (int i = 0; i < 16; i++) total += data[p + i];
                        _huffman[(info >> 4 & 1) * 4 + (info & 3)].Build(data.AsSpan(p, 16), data.AsSpan(p + 16, total));
                        p += 16 + total;
                    }
                    break;
                case 0xC0:
                    if (data[p] != 8 || (data[p + 1] << 8 | data[p + 2]) != height || (data[p + 3] << 8 | data[p + 4]) != width)
                        throw new InvalidDataException("unexpected picture size");
                    int count = data[p + 5];
                    if (_parts.Length != count) _parts = [.. Enumerable.Range(0, count).Select(_ => new Component())];
                    for (int i = 0; i < count; i++)
                    {
                        _parts[i].H = data[p + 7 + i * 3] >> 4; _parts[i].V = data[p + 7 + i * 3] & 15; _parts[i].Quant = data[p + 8 + i * 3] & 3;
                    }
                    break;
                case 0xC2: throw new InvalidDataException("progressive JPEG");
                case 0xDD: restart = data[p] << 8 | data[p + 1]; break;
                case 0xDA:
                    for (int i = 0; i < _parts.Length; i++) { _parts[i].Dc = data[p + 2 + i * 2] >> 4 & 3; _parts[i].Ac = data[p + 2 + i * 2] & 3; }
                    Scan(width, height, restart);
                    ToRgba(width, height, rgba);
                    return;
            }
        }
        throw new InvalidDataException("JPEG without a picture");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // fast from the first frame on
    void Scan(int width, int height, int restart)
    {
        int hMax = _parts.Max(c => c.H), vMax = _parts.Max(c => c.V);
        int across = (width + 8 * hMax - 1) / (8 * hMax), down = (height + 8 * vMax - 1) / (8 * vMax);
        foreach (Component c in _parts)
        {
            c.Stride = across * c.H * 8; c.Previous = 0;
            if (c.Plane.Length != c.Stride * down * c.V * 8) c.Plane = new byte[c.Stride * down * c.V * 8];
        }
        for (int my = 0, n = 0; my < down; my++)
            for (int mx = 0; mx < across; mx++, n++)
            {
                if (restart > 0 && n > 0 && n % restart == 0)
                {
                    _hold = 0; _bits = 0;
                    while (_at + 1 < _end && !(_data[_at] == 0xFF && _data[_at + 1] is >= 0xD0 and <= 0xD7)) _at++;
                    _at += 2;
                    foreach (Component c in _parts) c.Previous = 0;
                }
                foreach (Component c in _parts)
                    for (int v = 0; v < c.V; v++)
                        for (int h = 0; h < c.H; h++)
                            Block(c, ((my * c.V + v) * c.Stride + mx * c.H + h) * 8);
            }
    }

    void Fill()
    {
        while (_bits <= 48)
        {
            int b = 0;
            if (_at < _end)
            {
                b = _data[_at];
                if (b != 0xFF) _at++;
                else if (_at + 1 < _end && _data[_at + 1] == 0) _at += 2;
                else b = 0; // a marker: the picture data is over
            }
            _hold = _hold << 8 | (uint)b; _bits += 8;
        }
    }

    int Symbol(Huffman table)
    {
        if (_bits < 32) Fill();
        int hit = table.Fast[(int)(_hold >> (_bits - 16)) & 0xFFFF];
        if (hit == 0) throw new InvalidDataException("bad JPEG code");
        _bits -= hit >> 8;
        return hit & 0xFF;
    }

    int Number(int size)
    {
        if (size == 0) return 0;
        _bits -= size;
        int v = (int)(_hold >> _bits) & (1 << size) - 1;
        return v < 1 << (size - 1) ? v - (1 << size) + 1 : v;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // fast from the first frame on
    void Block(Component c, int at)
    {
        int[] q = _quant[c.Quant], b = _block;
        Array.Clear(b);
        c.Previous += Number(Symbol(_huffman[c.Dc]));
        b[0] = c.Previous * q[0];
        Huffman ac = _huffman[4 + c.Ac];
        int last = 0;
        for (int k = 1; k < 64; k++)
        {
            int rs = Symbol(ac), size = rs & 15;
            if (size == 0) { if (rs != 0xF0) break; k += 15; continue; }
            k += rs >> 4;
            if (k > 63) throw new InvalidDataException("bad JPEG block");
            int z = ZigZag[k];
            b[z] = Number(size) * q[z]; last = k;
        }
        if (last == 0)
        {
            byte flat = Clamp((b[0] + 4 >> 3) + 128);
            for (int y = 0; y < 8; y++) c.Plane.AsSpan(at + y * c.Stride, 8).Fill(flat);
            return;
        }
        Inverse(b, c.Plane, at, c.Stride);
    }

    static byte Clamp(int v) => (byte)Math.Clamp(v, 0, 255);

    /// <summary>Integer inverse DCT (the 12-bit fixed-point form of the JPEG reference "islow" transform).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // fast from the first frame on
    void Inverse(int[] b, byte[] plane, int at, int stride)
    {
        int[] w = _work;
        for (int i = 0; i < 8; i++)
        {
            if ((b[i + 8] | b[i + 16] | b[i + 24] | b[i + 32] | b[i + 40] | b[i + 48] | b[i + 56]) == 0)
            {
                int dc = b[i] * 4;
                for (int y = 0; y < 64; y += 8) w[i + y] = dc;
                continue;
            }
            Line(b[i], b[i + 8], b[i + 16], b[i + 24], b[i + 32], b[i + 40], b[i + 48], b[i + 56], 512,
                out int e0, out int e1, out int e2, out int e3, out int o0, out int o1, out int o2, out int o3);
            w[i] = e0 + o3 >> 10; w[i + 56] = e0 - o3 >> 10; w[i + 8] = e1 + o2 >> 10; w[i + 48] = e1 - o2 >> 10;
            w[i + 16] = e2 + o1 >> 10; w[i + 40] = e2 - o1 >> 10; w[i + 24] = e3 + o0 >> 10; w[i + 32] = e3 - o0 >> 10;
        }
        for (int y = 0; y < 8; y++, at += stride)
        {
            int r = y * 8;
            Line(w[r], w[r + 1], w[r + 2], w[r + 3], w[r + 4], w[r + 5], w[r + 6], w[r + 7], 65536 + (128 << 17),
                out int e0, out int e1, out int e2, out int e3, out int o0, out int o1, out int o2, out int o3);
            plane[at] = Clamp(e0 + o3 >> 17); plane[at + 7] = Clamp(e0 - o3 >> 17); plane[at + 1] = Clamp(e1 + o2 >> 17); plane[at + 6] = Clamp(e1 - o2 >> 17);
            plane[at + 2] = Clamp(e2 + o1 >> 17); plane[at + 5] = Clamp(e2 - o1 >> 17); plane[at + 3] = Clamp(e3 + o0 >> 17); plane[at + 4] = Clamp(e3 - o0 >> 17);
        }
    }

    static void Line(int s0, int s1, int s2, int s3, int s4, int s5, int s6, int s7, int round,
        out int e0, out int e1, out int e2, out int e3, out int o0, out int o1, out int o2, out int o3)
    {
        int p = (s2 + s6) * 2217, t2 = p - s6 * 7567, t3 = p + s2 * 3135, t0 = (s0 + s4) * 4096 + round, t1 = (s0 - s4) * 4096 + round;
        e0 = t0 + t3; e3 = t0 - t3; e1 = t1 + t2; e2 = t1 - t2;
        int p3 = s7 + s3, p4 = s5 + s1, p1 = s7 + s1, p2 = s5 + s3, p5 = (p3 + p4) * 4816;
        p1 = p5 - p1 * 3685; p2 = p5 - p2 * 10497; p3 *= -8034; p4 *= -1597;
        o3 = s1 * 6149 + p1 + p4; o2 = s3 * 12586 + p2 + p3; o1 = s5 * 8410 + p2 + p4; o0 = s7 * 1223 + p1 + p3;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // fast from the first frame on
    void ToRgba(int width, int height, byte[] rgba)
    {
        Component y = _parts[0];
        if (_parts.Length < 3) throw new InvalidDataException("colour picture expected");
        Component cb = _parts[1], cr = _parts[2];
        int sx = y.H / cb.H - 1, sy = y.V / cb.V - 1, o = 0; // 0 or 1: shifts
        for (int row = 0; row < height; row++)
        {
            int a = row * y.Stride, c = (row >> sy) * cb.Stride;
            for (int x = 0; x < width; x++, o += 4)
            {
                int l = (y.Plane[a + x] << 16) + 32768, u = cb.Plane[c + (x >> sx)] - 128, v = cr.Plane[c + (x >> sx)] - 128;
                rgba[o] = Clamp(l + 91881 * v >> 16); rgba[o + 1] = Clamp(l - 22554 * u - 46802 * v >> 16); rgba[o + 2] = Clamp(l + 116130 * u >> 16); rgba[o + 3] = 255;
            }
        }
    }
}
