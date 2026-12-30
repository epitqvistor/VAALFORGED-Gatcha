namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>A picture painted while the game runs: places and sizes are in the units of the 1920 x 1080 page, drawn at the size of the player's screen.</summary>
sealed class GameCanvas(float k, float width, float height)
{
    public readonly float K = k; // pixels in a unit
    public readonly Pix Pix = new(Math.Max(1, (int)MathF.Round(width * k)), Math.Max(1, (int)MathF.Round(height * k)));

    /// <summary>Changes every pixel: its place on the page and its colour, multiplied by its cover, each 0 to 1.</summary>
    public void Each(Func<float, float, (float R, float G, float B, float A), (float R, float G, float B, float A)> paint)
    {
        for (int y = 0, i = 0; y < Pix.Height; y++) for (int x = 0; x < Pix.Width; x++, i += 4)
        {
            Span<byte> p = Pix.Data.AsSpan(i, 4);
            var (r, g, b, a) = paint((x + .5f) / K, (y + .5f) / K, (p[0] / 255f, p[1] / 255f, p[2] / 255f, p[3] / 255f));
            for (int c = 0; c < 4; c++) p[c] = (byte)Math.Clamp((c == 0 ? r : c == 1 ? g : c == 2 ? b : a) * 255 + .5f, 0, 255);
        }
    }

    /// <summary>Draws a picture at any size. <paramref name="round"/> cuts it to a disc with a soft dark edge, as the icons in the passive tree have it.</summary>
    public void Image(Pix part, float x, float y, float w, float h, float alpha = 1, bool round = false, float bright = 1, float shade = 6, float inset = 1)
    {
        float left = x * K, top = y * K, wide = w * K, high = h * K;
        (int From, float[] Of)[] across = Weigh(left, wide, part.Width, Pix.Width, out int x0), down = Weigh(top, high, part.Height, Pix.Height, out int y0);
        float[] rows = new float[across.Length * part.Height * 4];
        for (int sy = down.Length == 0 ? part.Height : down[0].From; sy < part.Height; sy++) for (int i = 0; i < across.Length; i++)
        {
            (int from, float[] of) = across[i];
            for (int c = 0; c < 4; c++) { float v = 0; for (int s = 0; s < of.Length; s++) v += part.Data[(sy * part.Width + Math.Min(part.Width - 1, from + s)) * 4 + c] * of[s]; rows[(sy * across.Length + i) * 4 + c] = v; }
        }
        Span<float> mixed = stackalloc float[4];
        for (int j = 0; j < down.Length; j++) for (int i = 0; i < across.Length; i++)
        {
            (int from, float[] of) = down[j];
            mixed.Clear();
            for (int s = 0; s < of.Length; s++) for (int c = 0; c < 4; c++) mixed[c] += rows[(Math.Min(part.Height - 1, from + s) * across.Length + i) * 4 + c] * of[s];
            int px = x0 + i, py = y0 + j;
            float cover = alpha * Math.Clamp(Math.Min(px + 1 - left, left + wide - px), 0, 1) * Math.Clamp(Math.Min(py + 1 - top, top + high - py), 0, 1), dark = 1;
            if (round)
            {
                float dx = px + 0.5f - left - wide / 2, dy = py + 0.5f - top - high / 2, inside = wide / 2 - MathF.Sqrt(dx * dx + dy * dy);
                cover *= Math.Clamp(inside + 0.5f, 0, 1);
                dark = 1 / (1 + MathF.Exp(-1.7f * (inside - inset * K) / (shade / 2 * K))); // close to a blurred edge
            }
            if (cover <= 0) continue;
            Span<byte> to = Pix.Data.AsSpan((py * Pix.Width + px) * 4, 4);
            for (int c = 0; c < 4; c++) mixed[c] = Math.Clamp(mixed[c], 0, 255);
            float a = mixed[3] / 255 * cover;
            if (round) a = cover; // the shadow lies on the empty parts too
            for (int c = 0; c < 3; c++) to[c] = (byte)Math.Clamp(Math.Min(mixed[c] * bright, mixed[3]) * cover * dark + to[c] * (1 - a) + 0.5f, 0, 255);
            to[3] = (byte)Math.Clamp(255 * a + to[3] * (1 - a) + 0.5f, 0, 255);
        }
    }

    static float Curve(float x) => x < 1 ? 1 + x * x * (1.5f * x - 2.5f) : x < 2 ? 2 + x * (-4 + x * (2.5f - .5f * x)) : 0;

    /// <summary>For each pixel along one side: the first pixel of the source and how much of each to take.</summary>
    static (int, float[])[] Weigh(float from, float size, int source, int limit, out int first)
    {
        first = Math.Max(0, (int)MathF.Floor(from));
        int last = Math.Min(limit, (int)MathF.Ceiling(from + size));
        float step = source / size, reach = step < 1 ? 2 : step;   // a picture made larger is drawn by a curve through four pixels, not by a straight line between two: no steps on its edges
        (int, float[])[] made = new (int, float[])[Math.Max(0, last - first)];
        for (int i = 0; i < made.Length; i++)
        {
            float at = (first + i + 0.5f - from) * step - 0.5f;
            int s0 = Math.Clamp((int)MathF.Ceiling(at - reach), 0, source - 1), s1 = Math.Clamp((int)MathF.Floor(at + reach), s0, source - 1);
            float[] of = new float[s1 - s0 + 1]; float all = 0;
            for (int s = s0; s <= s1; s++) all += of[s - s0] = step < 1 ? Curve(MathF.Abs(s - at)) : Math.Max(1e-4f, 1 - MathF.Abs(s - at) / reach);
            for (int s = 0; s < of.Length; s++) of[s] /= all;
            made[i] = (s0, of);
        }
        return made;
    }
}
