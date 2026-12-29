using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>What the window needs of a clip, whatever it is stored as.</summary>
interface IClip : IDisposable
{
    int Width { get; }
    int Height { get; }
    bool Started { get; }
    bool Ended { get; }
    int Frame { get; }
    int Skipped { get; }
    double DecodeMs { get; }
    string? Error { get; }
    void Step(float seconds, Action<byte[]> show);
    void SkipTo(int frame);
}

/// <summary>Where the card lies in each picture of a film, how much of it is seen and how much light falls on it: "VCL1", the size of the pictures,
/// their number, number + 1 offsets (int32, little endian), then a deflated block a picture: 8 numbers that lead from the picture to the card, the box
/// that is seen (4 x int16), how much of each pixel is seen, and the light of every 8th pixel. An empty block: no card is seen.</summary>
sealed class CardLight
{
    const int Step = 8;
    readonly byte[] _data;
    readonly int _count;
    public int Width { get; }
    public int Height { get; }

    public CardLight(string path)
    {
        _data = File.ReadAllBytes(path);
        if (_data.Length < 20 || !_data.AsSpan(0, 4).SequenceEqual("VCL1"u8)) throw new InvalidDataException($"not the light of a card: {path}");
        (Width, Height, _count) = (Int(4), Int(8), Int(12));
        if (_count is <= 0 or > 100000 || _data.Length < 20 + _count * 4 || Int(16 + _count * 4) != _data.Length) throw new InvalidDataException($"damaged light of a card: {path}");
    }

    int Int(int at) => BitConverter.ToInt32(_data, at);

    /// <summary>Puts a pet's painting and its words into a picture of the film.</summary>
    public void Lay(Painting face, int frame, byte[] rgba, int threads = 4)
    {
        int from = Int(16 + 4 * frame), to = Int(20 + 4 * frame);
        if (to == from) return;
        using MemoryStream raw = new();
        using (DeflateStream packed = new(new MemoryStream(_data, from, to - from), CompressionMode.Decompress)) packed.CopyTo(raw);
        byte[] all = raw.GetBuffer();
        float[] m = MemoryMarshal.Cast<byte, float>(all.AsSpan(0, 32)).ToArray();
        int x0 = BitConverter.ToInt16(all, 32), y0 = BitConverter.ToInt16(all, 34), w = BitConverter.ToInt16(all, 36), h = BitConverter.ToInt16(all, 38), lw = w / Step + 2, lh = h / Step + 2;
        if (x0 < 0 || y0 < 0 || w <= 0 || h <= 0 || x0 + w > Width || y0 + h > Height || raw.Length != 40 + w * h + lw * lh * 3) throw new InvalidDataException("damaged light of a card");
        // Each line holds only what is different from the one above it.
        Up(all.AsSpan(40, w * h), w);
        Up(all.AsSpan(40 + w * h, lw * lh * 3), lw * 3);
        Vector128<float>[] light = new Vector128<float>[lw * lh];
        for (int i = 0, at = 40 + w * h; i < light.Length; i++, at += 3) light[i] = Vector128.Create(Tone.Light[all[at]], Tone.Light[all[at + 1]], Tone.Light[all[at + 2]], 0f);
        Vector128<float>[] paint = face.Ready();
        Parallel.For(0, threads, new ParallelOptions { MaxDegreeOfParallelism = threads }, t =>
        {
            for (int y = h * t / threads; y < h * (t + 1) / threads; y++)
            {
                float py = (y0 + y + 0.5f) / Height, ly = Math.Max(0, (y + 0.5f) / Step - 0.5f);
                int row = (int)ly * lw, below = Math.Min((int)ly + 1, lh - 1) * lw;
                Vector128<float> fy = Vector128.Create(ly - (int)ly);
                int cell = -1;
                Vector128<float> near = default, far = default;
                Span<int> line = MemoryMarshal.Cast<byte, int>(rgba.AsSpan(((y0 + y) * Width + x0) * 4, w * 4));
                for (int x = 0; x < w; x++)
                {
                    int seen = all[40 + y * w + x];
                    if (seen == 0) continue;
                    // Where this pixel lies on the painting.
                    float px = (x0 + x + 0.5f) / Width, q = 1 / (m[6] * px + m[7] * py + 1), u = (m[0] * px + m[1] * py + m[2]) * q * face.Width - 0.5f, v = (m[3] * px + m[4] * py + m[5]) * q * face.Height - 0.5f;
                    if (!(u >= 0 && v >= 0 && u < face.Width - 1 && v < face.Height - 1)) continue;
                    int at = (int)v * face.Width + (int)u;
                    Vector128<float> fu = Vector128.Create(u - (int)u), fv = Vector128.Create(v - (int)v);
                    Vector128<float> c = Mix(Mix(paint[at], paint[at + 1], fu), Mix(paint[at + face.Width], paint[at + face.Width + 1], fu), fv);
                    float a = c.GetElement(3);
                    if (a < 0.004f) continue;
                    // The light there; it is the same four corners for eight pixels.
                    float lx = Math.Max(0, (x + 0.5f) / Step - 0.5f);
                    if ((int)lx != cell) { cell = (int)lx; int next = Math.Min(cell + 1, lw - 1); near = Mix(light[row + cell], light[below + cell], fy); far = Mix(light[row + next], light[below + next], fy); }
                    Vector128<float> lit = Mix(near, far, Vector128.Create(lx - cell));
                    line[x] = Tone.Map(c / a * (lit + Vector128.Create(0.1f)) + lit * 0.007f, a * seen / 255, line[x]);
                }
            }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector128<float> Mix(Vector128<float> a, Vector128<float> b, Vector128<float> t) => a + (b - a) * t;

    static void Up(Span<byte> lines, int width) { for (int i = width; i < lines.Length; i++) lines[i] += lines[i - width]; }
}

/// <summary>From light to the colours of the screen, the same way the films were made: a table of 33 x 33 x 33 colours over the logarithm of the light.</summary>
static class Tone
{
    const int N = 33;
    const float Low = -10, High = 6, Exposure = 0.75f;
    static Vector128<float>[] _table = [];
    /// <summary>The light behind a stored byte.</summary>
    public static readonly float[] Light = [.. Enumerable.Range(0, 256).Select(i => MathF.Pow(i / 255f, 3) * 20)];

    public static void Read(string path)
    {
        byte[] table = File.ReadAllBytes(path);
        if (table.Length != N * N * N * 3) throw new InvalidDataException($"damaged table: {path}");
        _table = [.. Enumerable.Range(0, N * N * N).Select(i => Vector128.Create(table[i * 3], table[i * 3 + 1], table[i * 3 + 2], 0f))];
    }

    /// <summary>Lays light over a pixel of the screen, as much as <paramref name="cover"/> says.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Map(Vector128<float> light, float cover, int pixel)
    {
        Vector128<float> place = (Vector128.Log2(Vector128.Max(light, Vector128.Create(1e-6f))) + Vector128.Create(Exposure - Low)) * ((N - 1) / (High - Low));
        place = Vector128.Min(Vector128.Max(place, Vector128<float>.Zero), Vector128.Create(N - 1.001f));
        Vector128<int> whole = Vector128.ConvertToInt32(place);
        Vector128<float> part = place - Vector128.ConvertToSingle(whole), x = Vector128.Shuffle(part, Vector128.Create(0, 0, 0, 0)), y = Vector128.Shuffle(part, Vector128.Create(1, 1, 1, 1)), z = Vector128.Shuffle(part, Vector128.Create(2, 2, 2, 2));
        int at = (whole.GetElement(2) * N + whole.GetElement(1)) * N + whole.GetElement(0);
        Vector128<float>[] t = _table;
        Vector128<float> a = t[at] + (t[at + 1] - t[at]) * x, b = t[at + N] + (t[at + N + 1] - t[at + N]) * x, c = t[at + N * N] + (t[at + N * N + 1] - t[at + N * N]) * x, d = t[at + N * N + N] + (t[at + N * N + N + 1] - t[at + N * N + N]) * x;
        a += (b - a) * y; c += (d - c) * y; a += (c - a) * z;
        Vector128<float> old = Vector128.ConvertToSingle(Vector128.WidenLower(Vector128.WidenLower(Vector128.CreateScalar(pixel).AsByte())).AsInt32());
        Vector128<int> made = Vector128.ConvertToInt32(old + (a - old) * cover + Vector128.Create(0.5f));
        return made.GetElement(0) | made.GetElement(1) << 8 | made.GetElement(2) << 16 | 255 << 24;
    }
}

/// <summary>The opening of a card: our film with an empty niche, into which the pet's painting is laid picture by picture.</summary>
sealed class CardFilm(string film, CardLight light, Painting face, int key) : IClip
{
    readonly FilmReel _reel = new(film, (n, rgba) => light.Lay(face, n, rgba));
    double _time;

    public int Width => _reel.Width;
    public int Height => _reel.Height;
    public bool Started { get; private set; }
    public bool Ended => Frame >= _reel.Count - 1;
    public int Frame => Started ? Math.Min((int)(_time * _reel.Fps + 0.01), _reel.Count - 1) : 0;
    public int Skipped => _reel.Skipped;
    public double DecodeMs => _reel.MakeMs;
    public string? Error => _reel.Error;

    /// <summary>The clock starts when a few pictures are ready, so that picture and sound begin together.</summary>
    public void Step(float seconds, Action<byte[]> show)
    {
        if (Started) _time += Math.Clamp(seconds, 0f, 0.25f);
        else if (_reel.Ready) Started = true;
        else { _reel.Prepare(); return; }
        _reel.Step(_time, show);
    }

    /// <summary>Only the moment of the opening can be reached at once; the film has a picture there that needs none before it.</summary>
    public void SkipTo(int frame) { if (frame != key || Frame >= key) return; _reel.Jump(key); _time = (double)key / _reel.Fps; }

    public void Dispose() { _reel.Dispose(); face.Rest(); }
}
