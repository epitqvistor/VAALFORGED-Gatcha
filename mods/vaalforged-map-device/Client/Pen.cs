using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>Draws in the page's measures (1920 x 1080): where its corner lies on the screen, how large it is across and down, and how much of it shows.</summary>
readonly record struct Pen(IOverlayDraw Ui, Func<string, OverlayTextureHandle> Pictures, OverlayFontHandle Plain, OverlayFontHandle Caps, GameFont? PlainWidths, GameFont? CapsWidths,
    float Left, float Top, float Across, float Down, float Shows)
{
    internal Pen Fade(float a) => this with { Shows = Shows * Math.Clamp(a, 0, 1) };
    /// <summary>A pen whose (0, 0) is a point of this page.</summary>
    internal Pen At(float x, float y, float across = 1, float down = 1) => this with { Left = Left + x * Across, Top = Top + y * Down, Across = Across * across, Down = Down * down };

    internal uint Ink(uint rgb, float a) => (uint)(Math.Clamp(a * Shows, 0, 1) * 255 + .5f) << 24 | (rgb & 0xFF) << 16 | rgb & 0xFF00 | rgb >> 16 & 0xFF;

    internal void Fill(float x, float y, float w, float h, uint rgb, float a = 1) => Ui.CanvasRect(Left + x * Across, Top + y * Down, Left + (x + w) * Across, Top + (y + h) * Down, Ink(rgb, a), filled: true);

    internal void Frame(float x, float y, float w, float h, uint rgb, float a, float thick) =>
        Ui.CanvasRect(Left + x * Across, Top + y * Down, Left + (x + w) * Across, Top + (y + h) * Down, Ink(rgb, a), filled: false, thickness: Math.Max(1, thick * Down));

    internal void Image(string name, float x, float y, float w, float h, float a = 1, uint tint = 0xFFFFFF, bool turned = false) => Image(Pictures(name), x, y, w, h, a, tint, turned);

    internal void Image(OverlayTextureHandle picture, float x, float y, float w, float h, float a = 1, uint tint = 0xFFFFFF, bool turned = false)
    {
        if (picture.IsValid && a * Shows > .003f) Ui.CanvasImage(picture, Left + x * Across, Top + y * Down, Left + (x + w) * Across, Top + (y + h) * Down, Ink(tint, a), turned ? 1 : 0, 0, turned ? 0 : 1, 1);
    }

    /// <summary>A picture that stands still: laid on whole pixels, so that it is shown as it was painted.</summary>
    internal void Still(string name, float x, float y, float w, float h, float a = 1, uint tint = 0xFFFFFF)
    {
        if (Across != Down) { Image(name, x, y, w, h, a, tint); return; }
        float left = MathF.Round(Left + x * Across), top = MathF.Round(Top + y * Down);
        if (Pictures(name) is { IsValid: true } picture && a * Shows > .003f) Ui.CanvasImage(picture, left, top, left + MathF.Round(w * Across), top + MathF.Round(h * Down), Ink(tint, a), 0, 0, 1, 1);
    }

    /// <summary>A picture round a point.</summary>
    internal void Round(string name, float x, float y, float w, float h, float a = 1, uint tint = 0xFFFFFF) => Image(name, x - w / 2, y - h / 2, w, h, a, tint);

    /// <summary>A picture that may be larger than the page; what lies outside of the page is not drawn.</summary>
    internal void Inside(OverlayTextureHandle picture, float x, float y, float w, float h, float a, uint tint = 0xFFFFFF)
    {
        float x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(1920, x + w), y1 = Math.Min(1080, y + h);
        if (!picture.IsValid || a * Shows <= .003f || x1 <= x0 || y1 <= y0) return;
        Ui.CanvasImage(picture, Left + x0 * Across, Top + y0 * Down, Left + x1 * Across, Top + y1 * Down, Ink(tint, a), (x0 - x) / w, (y0 - y) / h, (x1 - x) / w, (y1 - y) / h);
    }

    void Part(OverlayTextureHandle picture, float x0, float y0, float x1, float y1, uint tint) { if (picture.IsValid && Shows > .003f) Ui.CanvasImage(picture, x0, y0, x1, y1, Ink(tint, 1), 0, 0, 1, 1); }

    /// <summary>A part of a sheet.</summary>
    internal void Piece((string Sheet, float U0, float V0, float U1, float V1) from, float x, float y, float w, float h, float a = 1, uint tint = 0xFFFFFF)
    {
        if (Pictures(from.Sheet) is { IsValid: true } sheet && a * Shows > .003f) Ui.CanvasImage(sheet, Left + x * Across, Top + y * Down, Left + (x + w) * Across, Top + (y + h) * Down, Ink(tint, a), from.U0, from.V0, from.U1, from.V1);
    }

    internal void Line(float x0, float y0, float x1, float y1, uint rgb, float a, float thick) => Ui.CanvasLine(Left + x0 * Across, Top + y0 * Down, Left + x1 * Across, Top + y1 * Down, Ink(rgb, a), thick * Down);

    internal void Circle(float x, float y, float r, uint rgb, float a, bool filled = true, float thick = 1) => Ui.CanvasCircle(Left + x * Across, Top + y * Down, r * Down, Ink(rgb, a), filled, thick * Down);

    /// <summary>A dashed curve from one point to another, drawn towards a third.</summary>
    internal void Dashes(float x0, float y0, float bx, float by, float x1, float y1, uint rgb, float a)
    {
        const int steps = 64;
        const float dash = 9, gap = 8;
        Span<float> far = stackalloc float[steps + 1];
        (float X, float Y) At(float t) => ((1 - t) * (1 - t) * x0 + 2 * (1 - t) * t * bx + t * t * x1, (1 - t) * (1 - t) * y0 + 2 * (1 - t) * t * by + t * t * y1);
        var last = At(0);
        for (int i = 1; i <= steps; i++) { var now = At(i / (float)steps); far[i] = far[i - 1] + MathF.Sqrt((now.X - last.X) * (now.X - last.X) + (now.Y - last.Y) * (now.Y - last.Y)); last = now; }
        int count = Math.Max(1, (int)((far[steps] + gap) / (dash + gap)));
        float each = (far[steps] + gap) / count, along = each - gap;   // whole dashes, from end to end
        for (int pass = 0; pass < 2; pass++) for (int d = 0, k = 1; d < count; d++)
        {
            (float X, float Y) Find(float length, ReadOnlySpan<float> f) { while (k < steps && f[k] < length) k++; return At((k - 1 + Math.Clamp((length - f[k - 1]) / Math.Max(.001f, f[k] - f[k - 1]), 0, 1)) / steps); }
            var from = Find(d * each, far); var to = Find(d * each + along, far);
            Ui.CanvasLine(Left + from.X * Across, Top + from.Y * Down, Left + to.X * Across, Top + to.Y * Down, pass == 0 ? Ink(0, a * .5f) : Ink(rgb, a), (pass == 0 ? 5 : 2.6f) * Down);
        }
    }

    /// <summary>A bar whose ends keep their shape.</summary>
    internal void Bar(string name, float x, float y, float w, float h, float end, uint tint = 0xFFFFFF)
    {
        // The parts meet on whole pixels, or their half covered edges show as lines.
        float x0 = MathF.Round(Left + x * Across), x3 = MathF.Round(Left + (x + w) * Across), wide = MathF.Round(end * Across), y0 = MathF.Round(Top + y * Down), y1 = y0 + MathF.Round(h * Down);
        Part(Pictures(name + "M"), x0 + wide, y0, x3 - wide, y1, tint); Part(Pictures(name + "L"), x0, y0, x0 + wide, y1, tint); Part(Pictures(name + "R"), x3 - wide, y0, x3, y1, tint);
    }

    /// <summary>How wide a text is, in the page's measures.</summary>
    internal float Wide(string text, float size, bool caps = false) => (caps ? CapsWidths : PlainWidths) is { } font ? font.Width(text) * High(size, font) / (font.Ascent + font.Descent) / Down : text.Length * size * .45f;

    /// <summary>The height of a line in pixels of the screen. The overlay draws letters in whole sizes only, counted from their highest to their lowest point.</summary>
    float High(float size, GameFont? font) => Math.Max(4, MathF.Round(size * (font is null ? 1.2f : font.Ascent + font.Descent) * Down));

    /// <summary>One line of text; <paramref name="y"/> is its middle, <paramref name="place"/> tells whether x is its left end (-1), its middle (0) or its right end (1).</summary>
    internal void Text(string text, float x, float y, float size, uint rgb, bool caps = false, int place = -1, float a = 1, float dark = 1, uint under = 0)
    {
        if (text.Length == 0 || a * Shows < .01f) return;
        GameFont? font = caps ? CapsWidths : PlainWidths;
        float high = High(size, font), left = Left + x * Across - (place + 1) / 2f * Wide(text, size, caps) * Down, top = Top + y * Down - high / 2, one = Math.Max(1, Down);
        Ui.PushFont(caps ? Caps : Plain, high / Math.Max(.1f, Ui.Scale));   // the overlay enlarges every font by its own scale: 1.25 on a screen 1440 high
        left = MathF.Round(left); top = MathF.Round(top);
        if (dark > 0)
        {
            uint edge = Ink(under, .55f * dark), near = Ink(under, .8f * dark);
            Ui.CanvasText(left - one, top, edge, text); Ui.CanvasText(left + one, top, edge, text); Ui.CanvasText(left, top + 2 * one, edge, text); Ui.CanvasText(left, top + one, near, text);
        }
        Ui.CanvasText(left, top, Ink(rgb, a), text);
        Ui.PopFont();
    }

    internal IEnumerable<string> Lines(string text, float size, float width)
    {
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Wide(longer, size) > width) { yield return line; line = word; } else line = longer;
        }
        yield return line;
    }

    /// <summary>A text over several lines, from its top; returns where it ends.</summary>
    internal float Wrapped(string text, float x, float y, float width, float size, float step, uint rgb, int place = -1)
    {
        foreach (string line in Lines(text, size, width)) { Text(line, place == 0 ? x + width / 2 : x, y + step / 2, size, rgb, place: place); y += step; }
        return y;
    }
}
