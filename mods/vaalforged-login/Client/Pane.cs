using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>A part of the game's screen with the scene behind it: the login window, or text on the bare background.</summary>
sealed class Pane(IUiControl control, bool text)
{
    OverlayTextureHandle _sharp, _soft;
    byte[] _sharpPixels = [], _softPixels = [];
    (int X, int Y, int Width, int Height) _part;

    public IUiControl Control { get; set; } = control;
    public bool Text => text;
    public Area Area { get; set; }
    /// <summary>The game's part is black now, so the scene can be laid over it.</summary>
    public bool Dark { get; private set; }
    public bool Ready => Dark && _sharp.IsValid;

    public void Darken() { if (!Dark) Dark = Control.SetBackgroundColorRgba(text ? Glass.Black : Glass.WarmBlack); }
    public void Lighten() { if (Dark) Control.SetBackgroundColorRgba(text ? 0u : Glass.GameWindow); Dark = false; }

    /// <summary>Takes the pane's part of a new picture. The area is in points of the picture.</summary>
    public void Show(IOverlayService overlay, byte[] picture, int pictureWidth, int pictureHeight, Area at)
    {
        int x = Math.Max(0, (int)at.Left), y = Math.Max(0, (int)at.Top), w = Math.Min(pictureWidth, (int)MathF.Ceiling(at.Right)) - x, h = Math.Min(pictureHeight, (int)MathF.Ceiling(at.Bottom)) - y;
        if (w < 2 || h < 2) { Drop(overlay); return; }
        if ((x, y, w, h) != _part)
        {
            Drop(overlay);
            _part = (x, y, w, h); _sharpPixels = new byte[w * h * 4]; _softPixels = new byte[Glass.Small(w) * Glass.Small(h) * 4];
        }
        Glass.Fill(picture, pictureWidth, x, y, w, h, text ? Glass.Clear : Glass.Sharp, _sharpPixels);
        _sharp = overlay.CreateOrUpdateTexture((uint)w, (uint)h, _sharpPixels, _sharp);
        if (text) return;
        Glass.FillSoft(picture, pictureWidth, x, y, w, h, Glass.Soft, _softPixels);
        _soft = overlay.CreateOrUpdateTexture((uint)Glass.Small(w), (uint)Glass.Small(h), _softPixels, _soft);
    }

    /// <summary>Draws one rectangle of the pane; <paramref name="from"/> is the same rectangle in points of the picture.</summary>
    public void Draw(IOverlayDraw ui, Area a, Area from, uint tint)
    {
        void Layer(OverlayTextureHandle texture, float width, float height)
        {
            if (texture.IsValid) ui.CanvasImage(texture, a.Left, a.Top, a.Right, a.Bottom, tint, (from.Left - _part.X) / width, (from.Top - _part.Y) / height, (from.Right - _part.X) / width, (from.Bottom - _part.Y) / height);
        }
        Layer(_soft, Glass.Small(_part.Width) * Glass.Step, Glass.Small(_part.Height) * Glass.Step);
        Layer(_sharp, _part.Width, _part.Height);
    }

    public void Drop(IOverlayService overlay)
    {
        if (_sharp.IsValid) overlay.DestroyTexture(_sharp);
        if (_soft.IsValid) overlay.DestroyTexture(_soft);
        _sharp = _soft = default; _part = default;
    }
}
