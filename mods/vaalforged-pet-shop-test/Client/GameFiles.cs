using System.Buffers.Binary;
using System.Text;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>A picture in memory, 8 bits a channel, colours multiplied by alpha.</summary>
sealed class Pix(int width, int height)
{
    public readonly int Width = width, Height = height;
    public readonly byte[] Data = new byte[width * height * 4];

    /// <summary>The same picture as the overlay wants it: colours not multiplied.</summary>
    public byte[] Straight()
    {
        byte[] made = new byte[Data.Length];
        for (int i = 0; i < made.Length; i += 4)
        {
            int a = Data[i + 3];
            if (a == 0) continue;
            for (int c = 0; c < 3; c++) made[i + c] = (byte)Math.Min(255, (Data[i + c] * 255 + a / 2) / a);
            made[i + 3] = (byte)a;
        }
        return made;
    }
}

/// <summary>Reads a part of one of the game's DDS pictures (BC1, BC7 or not packed). Written from Microsoft's public description of the formats.</summary>
static class GameDds
{
    /// <summary>The part from (x, y); a width of 0 takes the whole picture.</summary>
    public static Pix Read(ReadOnlySpan<byte> file, int x = 0, int y = 0, int width = 0, int height = 0)
    {
        if (file.Length < 148 || BinaryPrimitives.ReadUInt32LittleEndian(file) != 0x20534444) throw new InvalidDataException("not a DDS picture");
        int high = BinaryPrimitives.ReadInt32LittleEndian(file[12..]), wide = BinaryPrimitives.ReadInt32LittleEndian(file[16..]), kind = BinaryPrimitives.ReadInt32LittleEndian(file[128..]);
        int size = kind is 71 or 72 ? 8 : kind is 98 or 99 ? 16 : kind is 28 or 29 ? 64 : 0, row = (wide + 3) / 4;
        if (BinaryPrimitives.ReadUInt32LittleEndian(file[84..]) != 0x30315844 || size == 0 || size == 64 && (wide % 4 != 0 || high % 4 != 0)) throw new InvalidDataException($"DDS format {kind} is not one this mod reads");
        if (width == 0) (width, height) = (wide, high);
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > wide || y + height > high || file.Length < 148 + (long)row * ((high + 3) / 4) * size) throw new InvalidDataException("a part outside of the picture");
        Pix made = new(width, height);
        Span<byte> block = stackalloc byte[64];
        for (int by = y / 4; by <= (y + height - 1) / 4; by++) for (int bx = x / 4; bx <= (x + width - 1) / 4; bx++)
        {
            if (size == 64) for (int i = 0; i < 4; i++) file.Slice(148 + ((by * 4 + i) * wide + bx * 4) * 4, 16).CopyTo(block[(i * 16)..]);
            else if (size == 8) Bc1(file.Slice(148 + (by * row + bx) * size, size), block);
            else Bc7(file.Slice(148 + (by * row + bx) * size, size), block);
            for (int i = 0; i < 16; i++)
            {
                int px = bx * 4 + i % 4 - x, py = by * 4 + i / 4 - y;
                if (px < 0 || py < 0 || px >= width || py >= height) continue;
                int to = (py * width + px) * 4, a = block[i * 4 + 3];
                for (int c = 0; c < 3; c++) made.Data[to + c] = (byte)((block[i * 4 + c] * a + 127) / 255);
                made.Data[to + 3] = (byte)a;
            }
        }
        return made;
    }

    static void Bc1(ReadOnlySpan<byte> from, Span<byte> to)
    {
        int c0 = from[0] | from[1] << 8, c1 = from[2] | from[3] << 8;
        Span<int> colour = stackalloc int[16];
        for (int k = 0; k < 2; k++)
        {
            int c = k == 0 ? c0 : c1, r = c >> 11, g = c >> 5 & 63, b = c & 31;
            (colour[k * 4], colour[k * 4 + 1], colour[k * 4 + 2], colour[k * 4 + 3]) = (r << 3 | r >> 2, g << 2 | g >> 4, b << 3 | b >> 2, 255);
        }
        for (int c = 0; c < 4; c++)
        {
            (int a, int b) = (colour[c], colour[4 + c]);
            (colour[8 + c], colour[12 + c]) = c0 > c1 ? ((2 * a + b) / 3, (a + 2 * b) / 3) : ((a + b) / 2, 0);
        }
        uint which = BinaryPrimitives.ReadUInt32LittleEndian(from[4..]);
        for (int i = 0; i < 16; i++) for (int c = 0; c < 4; c++) to[i * 4 + c] = (byte)colour[(int)(which >> 2 * i & 3) * 4 + c];
    }

    // For each of the eight modes: subsets, bits for the partition, rotation, index choice, colour, alpha, shared low bits per end and per subset, index bits, second index bits.
    static readonly byte[][] Modes =
        [[3, 4, 0, 0, 4, 0, 1, 0, 3, 0], [2, 6, 0, 0, 6, 0, 0, 1, 3, 0], [3, 6, 0, 0, 5, 0, 0, 0, 2, 0], [2, 6, 0, 0, 7, 0, 1, 0, 2, 0],
         [1, 0, 2, 1, 5, 6, 0, 0, 2, 3], [1, 0, 2, 0, 7, 8, 0, 0, 2, 2], [1, 0, 0, 0, 7, 7, 1, 0, 4, 0], [2, 6, 0, 0, 5, 5, 1, 0, 2, 0]];
    static readonly byte[][] Weights = [[], [], [0, 21, 43, 64], [0, 9, 18, 27, 37, 46, 55, 64], [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64]];
    static readonly ushort[] Two =
        [0xCCCC, 0x8888, 0xEEEE, 0xECC8, 0xC880, 0xFEEC, 0xFEC8, 0xEC80, 0xC800, 0xFFEC, 0xFE80, 0xE800, 0xFFE8, 0xFF00, 0xFFF0, 0xF000, 0xF710, 0x008E, 0x7100, 0x08CE, 0x008C, 0x7310, 0x3100, 0x8CCE, 0x088C, 0x3110, 0x6666, 0x366C, 0x17E8, 0x0FF0, 0x718E, 0x399C,
         0xAAAA, 0xF0F0, 0x5A5A, 0x33CC, 0x3C3C, 0x55AA, 0x9696, 0xA55A, 0x73CE, 0x13C8, 0x324C, 0x3BDC, 0x6996, 0xC33C, 0x9966, 0x0660, 0x0272, 0x04E4, 0x4E40, 0x2720, 0xC936, 0x936C, 0x39C6, 0x639C, 0x9336, 0x9CC6, 0x817E, 0xE718, 0xCCF0, 0x0FCC, 0x7744, 0xEE22];
    static readonly uint[] Three =
        [0xAA685050, 0x6A5A5040, 0x5A5A4200, 0x5450A0A8, 0xA5A50000, 0xA0A05050, 0x5555A0A0, 0x5A5A5050, 0xAA550000, 0xAA555500, 0xAAAA5500, 0x90909090, 0x94949494, 0xA4A4A4A4, 0xA9A59450, 0x2A0A4250, 0xA5945040, 0x0A425054, 0xA5A5A500, 0x55A0A0A0, 0xA8A85454, 0x6A6A4040,
         0xA4A45000, 0x1A1A0500, 0x0050A4A4, 0xAAA59090, 0x14696914, 0x69691400, 0xA08585A0, 0xAA821414, 0x50A4A450, 0x6A5A0200, 0xA9A58000, 0x5090A0A8, 0xA8A09050, 0x24242424, 0x00AA5500, 0x24924924, 0x24499224, 0x50A50A50, 0x500AA550, 0xAAAA4444, 0x66660000, 0xA5A0A5A0,
         0x50A050A0, 0x69286928, 0x44AAAA44, 0x66666600, 0xAA444444, 0x54A854A8, 0x95809580, 0x96969600, 0xA85454A8, 0x80959580, 0xAA141414, 0x96960000, 0xAAAA1414, 0xA05050A0, 0xA0A5A5A0, 0x96000000, 0x40804080, 0xA9A8A9A8, 0xAAAAAA44, 0x2A4A5254];
    static readonly byte[] TwoAnchor =
        [15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 2, 8, 2, 2, 8, 8, 15, 2, 8, 2, 2, 8, 8, 2, 2, 15, 15, 6, 8, 2, 8, 15, 15, 2, 8, 2, 2, 2, 15, 15, 6, 6, 2, 6, 8, 15, 15, 2, 2, 15, 15, 15, 15, 15, 2, 2, 15];
    static readonly byte[] ThreeAnchor =
        [3, 3, 15, 15, 8, 3, 15, 15, 8, 8, 6, 6, 6, 5, 3, 3, 3, 3, 8, 15, 3, 3, 6, 10, 5, 8, 8, 6, 8, 5, 15, 15, 8, 15, 3, 5, 6, 10, 8, 15, 15, 3, 15, 5, 15, 15, 15, 15, 3, 15, 5, 5, 5, 8, 5, 10, 5, 10, 8, 13, 15, 12, 3, 3];
    static readonly byte[] ThirdAnchor =
        [15, 8, 8, 3, 15, 15, 3, 8, 15, 15, 15, 15, 15, 15, 15, 8, 15, 8, 15, 3, 15, 8, 15, 8, 3, 15, 6, 10, 15, 15, 10, 8, 15, 3, 15, 10, 10, 8, 9, 10, 6, 15, 8, 15, 3, 6, 6, 8, 15, 3, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 3, 15, 15, 8];

    static void Bc7(ReadOnlySpan<byte> from, Span<byte> to)
    {
        to.Clear();
        UInt128 bits = BinaryPrimitives.ReadUInt128LittleEndian(from);
        int mode = 0;
        while (mode < 8 && (from[0] >> mode & 1) == 0) mode++;
        if (mode == 8) return;
        int at = mode + 1;
        int Take(int n) { int v = (int)((uint)(bits >> at) & (1u << n) - 1); at += n; return v; }
        byte[] m = Modes[mode];
        int subsets = m[0], shape = Take(m[1]), turn = Take(m[2]), swap = Take(m[3]), ends = subsets * 2;
        Span<int> end = stackalloc int[24]; // end * 4 + channel
        for (int c = 0; c < 4; c++) for (int e = 0; e < ends; e++) end[e * 4 + c] = m[c == 3 ? 5 : 4] is > 0 and byte b ? Take(b) : 255;
        Span<int> low = stackalloc int[6];
        if (m[6] > 0) for (int e = 0; e < ends; e++) low[e] = Take(1);
        else if (m[7] > 0) for (int s = 0; s < subsets; s++) low[s * 2] = low[s * 2 + 1] = Take(1);
        bool shared = m[6] + m[7] > 0;
        for (int e = 0; e < ends; e++) for (int c = 0; c < 4; c++)
        {
            int b = m[c == 3 ? 5 : 4];
            if (b == 0) continue;
            int v = end[e * 4 + c];
            if (shared) { v = v << 1 | low[e]; b++; }
            v <<= 8 - b;
            end[e * 4 + c] = v | v >> b;
        }
        Span<int> first = stackalloc int[16], second = stackalloc int[16], part = stackalloc int[16];
        for (int i = 0; i < 16; i++) part[i] = subsets == 1 ? 0 : subsets == 2 ? Two[shape] >> i & 1 : (int)(Three[shape] >> 2 * i & 3);
        for (int i = 0; i < 16; i++)
        {
            bool anchor = i == 0 || subsets == 2 && i == TwoAnchor[shape] || subsets == 3 && (i == ThreeAnchor[shape] || i == ThirdAnchor[shape]);
            first[i] = Take(m[8] - (anchor ? 1 : 0));
        }
        if (m[9] > 0) for (int i = 0; i < 16; i++) second[i] = Take(m[9] - (i == 0 ? 1 : 0));
        for (int i = 0; i < 16; i++)
        {
            int colour = Weights[m[8]][first[i]], alpha = m[9] > 0 ? Weights[m[9]][second[i]] : colour, e = part[i] * 8;
            if (swap == 1) (colour, alpha) = (alpha, colour);
            for (int c = 0; c < 4; c++) { int w = c == 3 ? alpha : colour; to[i * 4 + c] = (byte)((end[e + c] * (64 - w) + end[e + 4 + c] * w + 32) >> 6); }
            if (turn > 0) (to[i * 4 + turn - 1], to[i * 4 + 3]) = (to[i * 4 + 3], to[i * 4 + turn - 1]);
        }
    }
}

/// <summary>The outlines and widths of one of the game's fonts (TrueType, no hinting).</summary>
sealed class GameFont
{
    readonly byte[] _file;
    readonly Dictionary<string, int> _tables = [];
    readonly int _unit, _widths, _glyphs, _map;
    readonly bool _long;
    public readonly float Ascent, Descent; // parts of the font's size

    public GameFont(byte[] file)
    {
        _file = file;
        for (int i = 0; i < U16(4); i++) _tables[Encoding.ASCII.GetString(file, 12 + 16 * i, 4)] = (int)BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(20 + 16 * i));
        int head = _tables["head"], hhea = _tables["hhea"], cmap = _tables["cmap"];
        (_unit, _long, _widths, _glyphs) = (U16(head + 18), U16(head + 50) == 1, U16(hhea + 34), U16(_tables["maxp"] + 4));
        (Ascent, Descent) = (S16(hhea + 4) / (float)_unit, -S16(hhea + 6) / (float)_unit);
        for (int i = 0; i < U16(cmap + 2) && _map == 0; i++)
        {
            int at = cmap + (int)BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(cmap + 8 + 8 * i));
            if (U16(cmap + 4 + 8 * i) is 0 or 3 && U16(at) == 4) _map = at;
        }
        if (_map == 0) throw new InvalidDataException("a font without letters");
    }

    int U16(int at) => BinaryPrimitives.ReadUInt16BigEndian(_file.AsSpan(at));
    int S16(int at) => BinaryPrimitives.ReadInt16BigEndian(_file.AsSpan(at));

    public int Glyph(char c)
    {
        int twice = U16(_map + 6), ends = _map + 14, starts = ends + twice + 2, deltas = starts + twice, ranges = deltas + twice;
        for (int i = 0; i < twice; i += 2)
        {
            if (c > U16(ends + i)) continue;
            if (c < U16(starts + i)) return 0;
            int range = U16(ranges + i);
            if (range == 0) return c + U16(deltas + i) & 0xFFFF;
            int glyph = U16(ranges + i + range + 2 * (c - U16(starts + i)));
            return glyph == 0 ? 0 : glyph + U16(deltas + i) & 0xFFFF;
        }
        return 0;
    }

    public float Width(char c) => U16(_tables["hmtx"] + 4 * Math.Min(Glyph(c), _widths - 1)) / (float)_unit;

    public float Width(string text) { float all = 0; foreach (char c in text) all += Width(c); return all; }

    /// <summary>The letter's outline as straight lines, for a font of <paramref name="size"/> with the baseline at 0 and y going down.</summary>
    public void Outline(char c, float size, Action<float, float, float, float> line) => Outline(Glyph(c), size / _unit, 0, 0, line, 0);

    void Outline(int glyph, float k, float dx, float dy, Action<float, float, float, float> line, int deep)
    {
        if (glyph >= _glyphs || deep > 4) return;
        int loca = _tables["loca"], glyf = _tables["glyf"];
        int Place(int g) => _long ? (int)BinaryPrimitives.ReadUInt32BigEndian(_file.AsSpan(loca + 4 * g)) : 2 * U16(loca + 2 * g);
        int at = glyf + Place(glyph);
        if (at == glyf + Place(glyph + 1)) return;
        int contours = S16(at), p = at + 10;
        if (contours < 0)
        {
            for (int flags = 0x20; (flags & 0x20) != 0;)
            {
                flags = U16(p); int part = U16(p + 2); p += 4;
                (int x, int y) = (flags & 1) != 0 ? (S16(p), S16(p + 2)) : ((sbyte)_file[p], (sbyte)_file[p + 1]);
                p += (flags & 1) != 0 ? 4 : 2;
                p += (flags & 0x08) != 0 ? 2 : (flags & 0x40) != 0 ? 4 : (flags & 0x80) != 0 ? 8 : 0; // the game's fonts use no scaled parts
                Outline(part, k, dx + x * k, dy - y * k, line, deep + 1);
            }
            return;
        }
        int count = contours == 0 ? 0 : U16(p + 2 * contours - 2) + 1, ends = p;
        p += 2 * contours; p += 2 + U16(p);
        byte[] flag = new byte[count];
        for (int i = 0; i < count;) { byte f = _file[p++]; int n = (f & 8) != 0 ? _file[p++] + 1 : 1; while (n-- > 0 && i < count) flag[i++] = f; }
        float[] xs = Axis(2, 16), ys = Axis(4, 32);
        float[] Axis(int small, int same)
        {
            float[] made = new float[count]; int v = 0;
            for (int i = 0; i < count; i++)
            {
                if ((flag[i] & small) != 0) v += (flag[i] & same) != 0 ? _file[p++] : -_file[p++];
                else if ((flag[i] & same) == 0) { v += S16(p); p += 2; }
                made[i] = v;
            }
            return made;
        }
        for (int i = 0, from = 0; i < contours; i++)
        {
            int to = U16(ends + 2 * i), n = to - from + 1, start = from;
            if (n > 1)
            {
                (float X, float Y) P(int j) => (dx + xs[start + j % n] * k, dy - ys[start + j % n] * k);
                bool On(int j) => (flag[start + j % n] & 1) != 0;
                (float X, float Y) Mid((float X, float Y) a, (float X, float Y) b) => ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                int s = 0; while (s < n && !On(s)) s++;
                (float X, float Y) here = s < n ? P(s) : Mid(P(0), P(n - 1));
                int first = s < n ? s + 1 : 0, last = s < n ? s + n : n - 1;
                for (int j = first; j <= last; j++)
                {
                    if (On(j)) { (float X, float Y) q = P(j); line(here.X, here.Y, q.X, q.Y); here = q; continue; }
                    (float X, float Y) c = P(j), end = On(j + 1) ? P(j + 1) : Mid(c, P(j + 1)), a = here;
                    if (On(j + 1)) j++;
                    for (int q = 1; q <= 6; q++)
                    {
                        float t = q / 6f, u = 1 - t; (float X, float Y) b = (u * u * a.X + 2 * u * t * c.X + t * t * end.X, u * u * a.Y + 2 * u * t * c.Y + t * t * end.Y);
                        line(here.X, here.Y, b.X, b.Y); here = b;
                    }
                }
            }
            from = to + 1;
        }
    }
}
