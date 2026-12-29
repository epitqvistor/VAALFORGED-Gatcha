namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// A small painter for pictures made while the game runs. Places and sizes are in the units of the 1920 x 1080 page, drawn at the
/// size of the player's screen. Colours are 0xRRGGBBAA.
/// </summary>
sealed class GameCanvas
{
    public readonly float K; // pixels in a unit
    public readonly Pix Pix;
    float _x, _y; // the place of the picture's corner

    public GameCanvas(float k, float width, float height, float x = 0, float y = 0) { K = k; Pix = new((int)(width * K + 0.001f), (int)(height * K + 0.001f)); (_x, _y) = (x, y); }

    /// <summary>Moves everything painted from here on right and down.</summary>
    public void Shift(float by) { _x -= by; _y -= by; }

    void Blend(int at, uint rgba, float cover, float round = 0.5f)
    {
        float a = (rgba & 255) * cover / 255;
        if (a <= 0) return;
        Span<byte> to = Pix.Data.AsSpan(at, 4);
        for (int c = 0; c < 3; c++) to[c] = (byte)Math.Min(255, (rgba >> 24 - 8 * c & 255) * a + to[c] * (1 - a) + round);
        to[3] = (byte)Math.Min(255, 255 * a + to[3] * (1 - a) + round);
    }

    /// <summary>Paints every pixel of a box with a colour and a cover that depend on its middle, given in page units.</summary>
    void Each(float x0, float y0, float x1, float y1, Func<float, float, (uint Rgba, float Cover)> paint)
    {
        int left = Math.Max(0, (int)((x0 - _x) * K)), right = Math.Min(Pix.Width, (int)MathF.Ceiling((x1 - _x) * K)), bottom = Math.Min(Pix.Height, (int)MathF.Ceiling((y1 - _y) * K));
        for (int y = Math.Max(0, (int)((y0 - _y) * K)); y < bottom; y++) for (int x = left; x < right; x++)
        {
            (uint rgba, float cover) = paint((x + 0.5f) / K + _x, (y + 0.5f) / K + _y);
            Blend((y * Pix.Width + x) * 4, rgba, cover);
        }
    }

    /// <summary>A short straight stroke.</summary>
    public void Slash(float x0, float y0, float x1, float y1, float wide, uint rgba)
    {
        float dx = x1 - x0, dy = y1 - y0, all = MathF.Sqrt(dx * dx + dy * dy);
        Each(MathF.Min(x0, x1) - wide, MathF.Min(y0, y1) - wide, MathF.Max(x0, x1) + wide, MathF.Max(y0, y1) + wide, (px, py) =>
        {
            float along = ((px - x0) * dx + (py - y0) * dy) / all, off = MathF.Abs((px - x0) * dy - (py - y0) * dx) / all;
            return (rgba, Edge(wide / 2 - off) * Edge(MathF.Min(along, all - along)));
        });
    }

    float Edge(float inside) => Math.Clamp(inside * K + 0.5f, 0, 1); // how much of a pixel is covered when its middle lies this far inside

    public static uint Mix(uint a, uint b, float t)
    {
        uint made = 0;
        for (int s = 0; s < 32; s += 8) made |= (uint)Math.Clamp((a >> s & 255) + ((int)(b >> s & 255) - (int)(a >> s & 255)) * Math.Clamp(t, 0, 1) + 0.5f, 0, 255) << s;
        return made;
    }

    /// <summary>A colour at a place between stops.</summary>
    static uint Between((float At, uint Rgba)[] stops, float at)
    {
        int i = 1; while (i < stops.Length - 1 && at > stops[i].At) i++;
        return Mix(stops[i - 1].Rgba, stops[i].Rgba, (at - stops[i - 1].At) / (stops[i].At - stops[i - 1].At));
    }

    /// <summary>Spreads the rounding over neighbouring pixels, or a slow change of colour would show steps.</summary>
    static readonly float[] Grain = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

    /// <summary>A box whose colour changes to the right, or downwards; the stops lie between 0 and 1.</summary>
    public void Fade(float x, float y, float w, float h, bool down, params (float At, uint Rgba)[] stops)
    {
        int x0 = (int)MathF.Round((x - _x) * K), x1 = (int)MathF.Round((x + w - _x) * K), y0 = (int)MathF.Round((y - _y) * K), y1 = (int)MathF.Round((y + h - _y) * K);
        for (int py = Math.Max(0, y0); py < Math.Min(Pix.Height, y1); py++) for (int px = Math.Max(0, x0); px < Math.Min(Pix.Width, x1); px++)
            Blend((py * Pix.Width + px) * 4, Between(stops, down ? (py + 0.5f - y0) / (y1 - y0) : (px + 0.5f - x0) / (x1 - x0)), 1, (Grain[(py & 3) * 4 + (px & 3)] + 0.5f) / 16);
    }

    /// <summary>A box lit from a point inside it.</summary>
    public void Round(float x, float y, float w, float h, float cx, float cy, params (float At, uint Rgba)[] stops) =>
        Each(x, y, x + w, y + h, (px, py) => (Between(stops, MathF.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy))), Edge(Math.Min(Math.Min(px - x, x + w - px), Math.Min(py - y, y + h - py)))));

    /// <summary>How much of a softened box lies at a point.</summary>
    static float Soft(float px, float py, float x, float y, float w, float h, float blur)
    {
        float s = blur / 2;
        static float Step(float v) => 1 / (1 + MathF.Exp(-1.7f * v));
        return (Step((px - x) / s) - Step((px - x - w) / s)) * (Step((py - y) / s) - Step((py - y - h) / s));
    }

    /// <summary>A soft shadow that falls inwards from the edges of a box, and light that spreads outwards from them.</summary>
    public void Hollow(float x, float y, float w, float h, float blur, uint rgba, float down = 0) => Each(x, y, x + w, y + h, (px, py) => px < x || px > x + w || py < y || py > y + h ? default : (rgba, 1 - Soft(px, py, x, y + down, w, h, blur)));
    public void Halo(float x, float y, float w, float h, float blur, float grow, uint rgba) => Each(x - 2 * blur, y - 2 * blur, x + w + 2 * blur, y + h + 2 * blur, (px, py) => px > x && px < x + w && py > y && py < y + h ? default : (rgba, Soft(px, py, x - grow, y - grow, w + 2 * grow, h + 2 * grow, blur)));

    int Thin => Math.Max(1, (int)(K + 0.01f)); // a line one unit thick

    public void Rect(float x, float y, float w, float h, uint rgba, uint? right = null)
    {
        // Snapped to whole pixels, so that thin lines stay sharp and equally thick.
        int x0 = (int)MathF.Round((x - _x) * K), x1 = w <= 1 ? x0 + Thin : Math.Max(x0 + 1, (int)MathF.Round((x + w - _x) * K)), y0 = (int)MathF.Round((y - _y) * K), y1 = h <= 1 ? y0 + Thin : Math.Max(y0 + 1, (int)MathF.Round((y + h - _y) * K));
        for (int py = Math.Max(0, y0); py < Math.Min(Pix.Height, y1); py++) for (int px = Math.Max(0, x0); px < Math.Min(Pix.Width, x1); px++)
            Blend((py * Pix.Width + px) * 4, right is { } other ? Mix(rgba, other, (px + 0.5f - x0) / (x1 - x0)) : rgba, 1);
    }

    /// <summary>The frame between two distances from the edge of a box.</summary>
    public void Frame(float x, float y, float w, float h, float from, float to, uint rgba)
    {
        int x0 = (int)MathF.Round((x - _x) * K), x1 = (int)MathF.Round((x + w - _x) * K), y0 = (int)MathF.Round((y - _y) * K), y1 = (int)MathF.Round((y + h - _y) * K), a = (int)(from * K + 0.01f), b = Math.Max(a + 1, (int)(to * K + 0.01f));
        for (int py = Math.Max(0, y0 + a); py < Math.Min(Pix.Height, y1 - a); py++) for (int px = Math.Max(0, x0 + a); px < Math.Min(Pix.Width, x1 - a); px++)
        {
            if (px >= x0 + b && px < x1 - b && py >= y0 + b && py < y1 - b) { px = x1 - b - 1; continue; }
            Blend((py * Pix.Width + px) * 4, rgba, 1);
        }
    }

    public void Ring(float x, float y, float radius, float wide, uint rgba, float alpha = 1, float from = -9, float to = 9)
    {
        float r = radius + wide;
        Each(x - r, y - r, x + r, y + r, (px, py) =>
        {
            float dx = px - x, dy = py - y, off = MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - radius);
            if (off > wide + 1) return default;
            float turn = MathF.Atan2(dy, dx);
            while (turn < from) turn += MathF.Tau;
            return (rgba, turn > to ? 0 : alpha * Math.Clamp((wide / 2 - off) * K + 0.5f, 0, Math.Min(1, wide * K)));
        });
    }

    /// <summary>A disc whose light starts a little above its middle.</summary>
    public void Disc(float x, float y, float radius, float up, float heart, uint inner, uint outer) => Each(x - radius - 1, y - radius - 1, x + radius + 1, y + radius + 1, (px, py) =>
    {
        // Between the circle of radius heart round (x, y - up) and the disc's own edge.
        float dx = px - x, dy = py - (y - up), grow = radius - heart, a = up * up - grow * grow, b = dy * up + heart * grow, c = dx * dx + dy * dy - heart * heart;
        float root = MathF.Sqrt(Math.Max(0, b * b - a * c)), t = MathF.Abs(a) < 1e-3f ? c / (2 * b) : Math.Max((b + root) / a, (b - root) / a);
        return (Mix(inner, outer, t), Edge(radius - MathF.Sqrt(dx * dx + (py - y) * (py - y))));
    });

    /// <summary>Light or shadow round a point: colours at the given distances, over the whole picture.</summary>
    public void Glow(float x, float y, params (float At, uint Rgba)[] stops) => Each(_x, _y, _x + Pix.Width / K, _y + Pix.Height / K, (px, py) =>
    {
        float r = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
        int i = 1; while (i < stops.Length - 1 && r > stops[i].At) i++;
        return (Mix(stops[i - 1].Rgba, stops[i].Rgba, (r - stops[i - 1].At) / (stops[i].At - stops[i - 1].At)), 1);
    });

    /// <summary>Repeats a picture over everything, one of its pixels to one of this.</summary>
    public void Tile(Pix part, int x, int y)
    {
        for (int py = 0; py < Pix.Height; py++) for (int px = 0; px < Pix.Width; px++)
        {
            int from = (((py - y) % part.Height + part.Height) % part.Height * part.Width + ((px - x) % part.Width + part.Width) % part.Width) * 4;
            part.Data.AsSpan(from, 4).CopyTo(Pix.Data.AsSpan((py * Pix.Width + px) * 4));
        }
    }

    /// <summary>Draws a picture at any size. <paramref name="round"/> cuts it to a disc with a soft dark edge, as the icons in the passive tree have it.</summary>
    public void Image(Pix part, float x, float y, float w, float h, float alpha = 1, bool round = false, float bright = 1, float shade = 6, float inset = 1)
    {
        float left = (x - _x) * K, top = (y - _y) * K, wide = w * K, high = h * K;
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
            float a = mixed[3] / 255 * cover;
            if (round) a = cover; // the shadow lies on the empty parts too
            for (int c = 0; c < 3; c++) to[c] = (byte)Math.Clamp(Math.Min(mixed[c] * bright, mixed[3]) * cover * dark + to[c] * (1 - a) + 0.5f, 0, 255);
            to[3] = (byte)Math.Clamp(255 * a + to[3] * (1 - a) + 0.5f, 0, 255);
        }
    }

    /// <summary>For each pixel along one side: the first pixel of the source and how much of each to take.</summary>
    static (int, float[])[] Weigh(float from, float size, int source, int limit, out int first)
    {
        first = Math.Max(0, (int)MathF.Floor(from));
        int last = Math.Min(limit, (int)MathF.Ceiling(from + size));
        float step = source / size, reach = Math.Max(1, step);
        (int, float[])[] made = new (int, float[])[Math.Max(0, last - first)];
        for (int i = 0; i < made.Length; i++)
        {
            float at = (first + i + 0.5f - from) * step - 0.5f;
            int s0 = Math.Clamp((int)MathF.Ceiling(at - reach), 0, source - 1), s1 = Math.Clamp((int)MathF.Floor(at + reach), s0, source - 1);
            float[] of = new float[s1 - s0 + 1]; float all = 0;
            for (int s = s0; s <= s1; s++) all += of[s - s0] = Math.Max(1e-4f, 1 - MathF.Abs(s - at) / reach);
            for (int s = 0; s < of.Length; s++) of[s] /= all;
            made[i] = (s0, of);
        }
        return made;
    }

    /// <summary>One of the tree's lines along a path: its picture shows a short piece, whose columns repeat along the way.</summary>
    public void Line(Pix part, (float X, float Y)[] path, float thick, float alpha = 1)
    {
        float half = thick / 2 * K;
        float[] near = new float[Pix.Width * Pix.Height], along = new float[near.Length], side = new float[near.Length];
        Array.Fill(near, float.MaxValue);
        float gone = 0;
        for (int i = 1; i < path.Length; i++)
        {
            (float ax, float ay, float bx, float by) = ((path[i - 1].X - _x) * K, (path[i - 1].Y - _y) * K, (path[i].X - _x) * K, (path[i].Y - _y) * K);
            float dx = bx - ax, dy = by - ay, long_ = MathF.Sqrt(dx * dx + dy * dy);
            if (long_ < 1e-4f) continue;
            (dx, dy) = (dx / long_, dy / long_);
            for (int y = Math.Max(0, (int)(Math.Min(ay, by) - half - 1)); y <= Math.Min(Pix.Height - 1, (int)(Math.Max(ay, by) + half + 1)); y++)
                for (int x = Math.Max(0, (int)(Math.Min(ax, bx) - half - 1)); x <= Math.Min(Pix.Width - 1, (int)(Math.Max(ax, bx) + half + 1)); x++)
                {
                    float qx = x + 0.5f - ax, qy = y + 0.5f - ay, t = qx * dx + qy * dy, off = qy * dx - qx * dy, beyond = Math.Max(0, Math.Max(-t, t - long_)), far = off * off + beyond * beyond;
                    int at = y * Pix.Width + x;
                    if (far >= near[at] || beyond > 0.9f) continue;
                    (near[at], along[at], side[at]) = (far, (gone + t) / K, off);
                }
            gone += long_;
        }
        Span<float> c4 = stackalloc float[4];
        for (int at = 0; at < near.Length; at++)
        {
            if (near[at] > half * half) continue;
            float u = 10.5f + (along[at] % 40 + 40) % 40, v = (side[at] / (2 * half) + 0.5f) * part.Height - 0.5f;
            int u0 = Math.Clamp((int)u, 0, part.Width - 1), u1 = Math.Min(part.Width - 1, u0 + 1), v0 = Math.Clamp((int)MathF.Floor(v), 0, part.Height - 1), v1 = Math.Min(part.Height - 1, v0 + 1);
            float fu = u - (int)u, fv = Math.Clamp(v - v0, 0, 1);
            for (int c = 0; c < 4; c++)
                c4[c] = (part.Data[(v0 * part.Width + u0) * 4 + c] * (1 - fu) + part.Data[(v0 * part.Width + u1) * 4 + c] * fu) * (1 - fv) + (part.Data[(v1 * part.Width + u0) * 4 + c] * (1 - fu) + part.Data[(v1 * part.Width + u1) * 4 + c] * fu) * fv;
            float a = c4[3] / 255, full = 1 - MathF.Pow(1 - a, 2.4f), k = a > 0 ? full / a * alpha : 0; // the first pictures were laid down in overlapping steps, which made their soft edges fuller
            Span<byte> to = Pix.Data.AsSpan(at * 4, 4);
            for (int c = 0; c < 4; c++) to[c] = (byte)Math.Clamp(c4[c] * k + to[c] * (1 - full * alpha) + 0.5f, 0, 255);
        }
    }

    /// <summary>
    /// A line of text in a row of the given height. <paramref name="middle"/> and <paramref name="end"/> put it in the middle of a width or at its end.
    /// Returns where the text ends.
    /// </summary>
    public float Text(GameFont font, float size, string text, float x, float y, float high, uint rgba, float width = 0, bool middle = false, bool end = false, params (float Down, float Blur)[] shadows)
    {
        float wide = font.Width(text) * size;
        if (middle) x += (width - wide) / 2; else if (end) x += width - wide;
        float up = MathF.Round(font.Ascent * size * K), low = MathF.Round(font.Descent * size * K), line = MathF.Floor((y - _y) * K + (high * K - up - low) / 2 + up + 0.01f), at = (x - _x) * K;
        int left = (int)at - 24, top = (int)(line - up) - 24, w = (int)(wide * K) + 52, h = (int)(up + low) + 52;
        float[] cover = new float[w * h + 1];
        foreach (char c in text) { font.Outline(c, size * K, (ax, ay, bx, by) => Stroke(cover, w, h, ax + at - left, ay + line - top, bx + at - left, by + line - top)); at += font.Width(c) * size * K; }
        for (int row = 0; row < h; row++) { float sum = 0; for (int i = row * w; i < row * w + w; i++) { sum += cover[i]; cover[i] = Math.Min(1, MathF.Abs(sum)); } }
        foreach ((float down, float blur) in shadows) Lay(Blur(cover, w, h, blur / 2 * K), w, h, left, top + (int)MathF.Round(down * K), 0x000000FF);
        for (int i = 0; i < cover.Length; i++) cover[i] = MathF.Pow(cover[i], 0.8f); // light letters on a dark page look too thin otherwise
        Lay(cover, w, h, left, top, rgba);
        return x + wide;
    }

    void Lay(float[] cover, int w, int h, int left, int top, uint rgba)
    {
        for (int y = Math.Max(0, -top); y < Math.Min(h, Pix.Height - top); y++) for (int x = Math.Max(0, -left); x < Math.Min(w, Pix.Width - left); x++)
            if (cover[y * w + x] > 0.002f) Blend(((y + top) * Pix.Width + x + left) * 4, rgba, cover[y * w + x]);
    }

    /// <summary>Adds what one side of an outline covers, as differences along each row.</summary>
    static void Stroke(float[] cover, int w, int h, float ax, float ay, float bx, float by)
    {
        if (ay == by) return;
        float way = ay < by ? 1 : -1;
        if (way < 0) (ax, ay, bx, by) = (bx, by, ax, ay);
        float slope = (bx - ax) / (by - ay);
        for (int y = Math.Max(0, (int)ay); y < Math.Min(h, MathF.Ceiling(by)); y++)
        {
            float y0 = Math.Max(y, ay), y1 = Math.Min(y + 1, by), d = way * (y1 - y0), x0 = ax + (y0 - ay) * slope, x1 = ax + (y1 - ay) * slope;
            if (x0 > x1) (x0, x1) = (x1, x0);
            int from = (int)x0, to = (int)MathF.Ceiling(x1);
            if (from < 0 || to >= w) continue;
            if (to <= from + 1) { float mid = (x0 + x1) / 2 - from; cover[y * w + from] += d * (1 - mid); cover[y * w + from + 1] += d * mid; continue; }
            float each = d / (x1 - x0), before = 0, last = 0;
            for (int x = from; x < to; x++)
            {
                // The part of this pixel to the right of the side.
                float l = Math.Max(x, x0), r = Math.Min(x + 1, x1), here = before + each * ((r - l) * (x + 1 - (l + r) / 2)), done = before + each * (r - l);
                cover[y * w + x] += here - last; last = here; before = done;
            }
            cover[y * w + to] += d - last;
        }
    }

    /// <summary>The soft shadow of a box.</summary>
    public void Shadow(float x, float y, float w, float h, float blur, float alpha)
    {
        float[] cover = new float[Pix.Width * Pix.Height];
        for (int py = (int)((y - _y) * K); py < (y + h - _y) * K; py++) for (int px = (int)((x - _x) * K); px < (x + w - _x) * K; px++) cover[py * Pix.Width + px] = alpha;
        Lay(Blur(cover, Pix.Width, Pix.Height, blur * K), Pix.Width, Pix.Height, 0, 0, 0x000000FF);
    }

    public static float[] Blur(float[] from, int w, int h, float sigma)
    {
        int reach = Math.Max(1, (int)MathF.Ceiling(sigma * 3));
        float[] of = [.. Enumerable.Range(-reach, 2 * reach + 1).Select(i => MathF.Exp(-i * i / (2 * sigma * sigma)))], half = new float[w * h], made = new float[w * h];
        float all = of.Sum();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = 0; for (int i = Math.Max(-reach, -x); i <= Math.Min(reach, w - 1 - x); i++) v += from[y * w + x + i] * of[i + reach]; half[y * w + x] = v / all; }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = 0; for (int i = Math.Max(-reach, -y); i <= Math.Min(reach, h - 1 - y); i++) v += half[(y + i) * w + x] * of[i + reach]; made[y * w + x] = v / all; }
        return made;
    }
}
