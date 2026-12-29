using System.Text;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The molten gold in the board's rims, painted point by point: where it can run is in plate_gold.bin (see tools/pack_plate.py), when it comes
/// to each point and how it cools is counted here. It paints into plain buffers and may do so on another thread.
/// </summary>
sealed class GoldField
{
    internal const int Size = CubeScene.BoardPoints, AirSize = 216;
    const int Coarse = 8, AirEdge = (AirSize - Size / Coarse) / 2;
    /// <summary>The air's picture is larger than the board's: how much of the board's width it is, and how far it reaches over it.</summary>
    internal const float AirWide = AirSize * Coarse / (float)Size, AirOver = AirEdge * Coarse / (float)Size;

    sealed record Course(int[] At, ushort[] Along, byte[] Much, byte[] Across);
    /// <summary>The picture of a pour: where it lies on the board and how opaque it is.</summary>
    internal sealed record Patch(int X, int Y, int W, int H, byte[] Cover);

    /// <summary>What is to be painted. Still: how hot the rims are that stay molten, for rewards that count more than once.</summary>
    internal sealed record Moment(CubeScene.Stream? Stream, float T, float Still, float[] Rims, float Time);

    readonly Course[] _courses = new Course[24]; // eight ways from the cube, eight rims, eight ways from the socket before
    readonly byte[] _skin, _colour, _thrown;
    internal Patch[] Patches { get; } = new Patch[CubeScene.Places];

    // The run that is painted now: when the gold comes to each of its points.
    CubeScene.Stream? _stream;
    readonly List<(Course Course, float[] When, float[] Skin, float First, float Last, bool End)> _legs = [];
    readonly float[] _heat = new float[Size * Size];
    readonly List<int> _touched = [];
    readonly float[] _air = new float[AirSize * AirSize], _air2 = new float[AirSize * AirSize], _airSum = new float[AirSize * AirSize];

    internal GoldField(string file)
    {
        byte[] d = File.ReadAllBytes(file); int at = 8;
        if (d.Length < 8 || Encoding.ASCII.GetString(d, 0, 4) != "VGP1" || BitConverter.ToInt32(d, 4) != Size) throw new InvalidDataException("plate_gold.bin is of another kind");
        byte[] Bytes(int n) { byte[] b = d.AsSpan(at, n).ToArray(); at += n; return b; }
        int Int() { at += 4; return BitConverter.ToInt32(d, at - 4); }
        for (int i = 0; i < _courses.Length; i++)
        {
            int n = Int(); int[] where = new int[n]; ushort[] along = new ushort[n];
            Buffer.BlockCopy(d, at, where, 0, n * 4); at += n * 4; Buffer.BlockCopy(d, at, along, 0, n * 2); at += n * 2;
            if (where.Any(w => w < 0 || w >= Size * Size)) throw new InvalidDataException("plate_gold.bin is damaged");
            _courses[i] = new(where, along, Bytes(n), Bytes(n));
        }
        _skin = Bytes(4096 * 32); _colour = Bytes(1024); _thrown = Bytes(256);
        for (int k = 0; k < Patches.Length; k++) { int x = Int(), y = Int(), w = Int(), h = Int(); Patches[k] = new(x, y, w, h, Bytes(w * h)); }
        if (at != d.Length) throw new InvalidDataException("plate_gold.bin is of another length");
    }

    void Follow(CubeScene.Stream? stream)
    {
        if (ReferenceEquals(stream, _stream)) return;
        _stream = stream; _legs.Clear();
        if (stream is null) return;
        void Leg(Course c, Func<int, float> when, Func<int, float> skin, bool end)
        {
            float[] w = new float[c.At.Length], s = new float[c.At.Length]; float first = 99, last = 0;
            for (int i = 0; i < w.Length; i++) { w[i] = when(i); s[i] = skin(i) * 900; first = Math.Min(first, w[i]); last = Math.Max(last, w[i]); }
            _legs.Add((c, w, s, first, last, end));
        }
        Course spring = _courses[stream.From]; Leg(spring, i => CubeScene.Stream.Way * spring.Along[i] / 65535f * 1.25f, i => spring.Along[i] / 65535f * 1.6f, false);
        for (int st = 0; st < stream.Rings; st++)
        {
            int k = (stream.From + st) % CubeScene.Places, start = st; Course rim = _courses[8 + k], between = _courses[16 + k];
            var (into, over) = CubeScene.Doors(k, st == 0);
            float Round(int i)
            {
                float q = rim.Along[i] / 65535f * MathF.Tau - MathF.PI - into; q -= MathF.Tau * MathF.Floor(q / MathF.Tau);
                return start + 0.16f + 0.84f * (q < over ? q / over : (MathF.Tau - q) / (MathF.Tau - over));
            }
            Leg(rim, i => stream.When(Round(i)), Round, st == stream.Rings - 1);
            if (st > 0) Leg(between, i => stream.When(start + 0.16f * Math.Clamp(between.Along[i] / 65535f * 2 - 0.5f, 0, 1)), i => start + 0.16f * between.Along[i] / 65535f, false);
        }
    }

    void Hot(int at, float heat)
    {
        if (heat <= 0.004f) return;
        if (_heat[at] == 0) _touched.Add(at);
        if (heat > _heat[at]) _heat[at] = heat;
    }

    /// <summary>Paints the gold and the light that it throws into the air.</summary>
    internal void Paint(Moment m, byte[] board, byte[] air)
    {
        foreach (int at in _touched) _heat[at] = 0;
        _touched.Clear(); Follow(m.Stream);
        if (m.Stream is { } stream)
            foreach (var (c, when, skin, first, last, end) in _legs)
            {
                if (m.T < first - 0.02f || !end && m.T > last + stream.Cools * 6.5f || end && m.T > last + 3 && m.Still <= 0) continue;
                float cools = 1 / stream.Cools, flows = m.T * 330;
                for (int i = 0; i < when.Length; i++)
                {
                    float age = m.T - when[i];
                    if (age <= -0.012f) continue;
                    float come = age < 0.03f ? CubeScene.Smooth(-0.012f, 0.03f, age) : 1, h = come * MathF.Exp(-Math.Max(age, 0) * cools);
                    if (end) h = Math.Max(h, come * 0.72f * m.Still);
                    float streak = (_skin[((int)(skin[i] - flows) & 4095) * 32 + (c.Across[i] >> 3)] - 128) / 32f, head = age is > 0 and < 0.09f ? CubeScene.Smooth(0.09f, 0, age) * 0.42f : 0;
                    Hot(c.At[i], Math.Min(1.05f, h * (0.60f + 0.24f * streak) - (1 - h) * 0.10f + head) * (c.Much[i] / 255f));
                }
            }
        for (int k = 0; k < CubeScene.Places; k++)
        {
            // Rims that stay molten: the metal creeps down both sides, dark skin on it that tears open here and there.
            float still = m.Rims[k];
            if (still <= 0.01f) continue;
            Course c = _courses[8 + k];
            for (int i = 0; i < c.At.Length; i++)
            {
                float side = Math.Abs(((c.Along[i] / 65535f + 0.25f) % 1) - 0.5f) * 2; // 0 below, 1 above
                float streak = (_skin[((int)(side * 760 + k * 517 + m.Time * 46) & 4095) * 32 + (c.Across[i] >> 3)] - 128) / 32f, slow = (_skin[((int)(side * 210 + k * 911 - m.Time * 13) & 4095) * 32 + 16] - 128) / 32f;
                Hot(c.At[i], Math.Clamp(0.36f + 0.15f * streak + 0.12f * slow, 0, 0.9f) * still * (c.Much[i] / 255f));
            }
        }
        Array.Clear(board, 0, Size * Size * 4); Array.Clear(_air);
        foreach (int at in _touched)
        {
            int heat = Math.Min(255, (int)(_heat[at] * (255 / 1.05f))), to = at * 4, from = heat * 4;
            board[to] = _colour[from]; board[to + 1] = _colour[from + 1]; board[to + 2] = _colour[from + 2]; board[to + 3] = _colour[from + 3];
            _air[(at / Size / Coarse + AirEdge) * AirSize + at % Size / Coarse + AirEdge] += _thrown[heat] * (1.2f / 255 / (Coarse * Coarse));
        }
        Array.Clear(_airSum);
        if (_touched.Count > 0) { Spread(1, 0.42f); Spread(3, 0.40f); Spread(10, 0.72f); }
        for (int i = 0; i < _airSum.Length; i++) { air[i * 4] = 255; air[i * 4 + 1] = 128; air[i * 4 + 2] = 41; air[i * 4 + 3] = (byte)(Math.Min(0.92f, _airSum[i]) * 255); }
    }

    /// <summary>Adds the light, spread out as far as said: three means over a square, one after another, are as good as round.</summary>
    void Spread(int far, float strong)
    {
        Array.Copy(_air, _air2, _air.Length); Span<float> line = stackalloc float[AirSize]; float part = 1f / (2 * far + 1);
        for (int time = 0; time < 3; time++)
            for (int way = 0; way < 2; way++)
                for (int row = 0; row < AirSize; row++)
                {
                    int first = way == 0 ? row * AirSize : row, step = way == 0 ? 1 : AirSize; float sum = 0;
                    for (int i = 0; i < AirSize; i++) line[i] = _air2[first + i * step];
                    for (int i = 0; i < far; i++) sum += line[i];
                    for (int i = 0; i < AirSize; i++) { if (i + far < AirSize) sum += line[i + far]; if (i - far - 1 >= 0) sum -= line[i - far - 1]; _air2[first + i * step] = Math.Max(0, sum * part); }
                }
        for (int i = 0; i < _air2.Length; i++) _airSum[i] += _air2[i] * strong;
    }
}
