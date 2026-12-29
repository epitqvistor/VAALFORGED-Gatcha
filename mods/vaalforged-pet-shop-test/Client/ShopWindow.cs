using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The shop: banners on the left, the chosen one in the middle, its pet on the right. Drawn in layers, so that the scene, the pet's card, the mist and the motes
/// each move by themselves. The pictures come from <see cref="GameArt"/>.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float ShopMargin = 120; // the shop's background is 120 wider on each side
    static readonly Box CloseButton = new(40, 104, 122, 58), OneButton = new(804, 916, 270, 58), TenButton = new(1090, 916, 270, 58), PetsTab = new(40, 764, 291, 75);
    static readonly Box Art = new(352, 202, 1006, 636), Side = new(1382, 92, 520, 852), Behind = new(-ShopMargin, 0, ArtWidth + 2 * ShopMargin, ArtHeight);
    static Box Tab(int banner) => new(40, 198 + 62 * banner, 290, 58);
    static readonly (byte R, byte G, byte B)[] Tint = [(166, 224, 106), (223, 230, 238), (255, 138, 92), (209, 140, 255), (183, 156, 245), (240, 160, 106), (143, 196, 200), (214, 92, 96), (232, 207, 157)];

    int _banner, _bannerBefore = -1; // the one that fades out, or -1
    float _shopFade = 1, _lookX, _lookY;

    bool ArtReady(IClientContext context)
    {
        if (_art.Ready) return true;
        context.Game.Toasts.Show("Pet Shop", _art.Problem is null ? "Its pictures are still being made; try again in a moment." : "Its pictures could not be made from the game's files; see the LECE log.", ToastSeverity.Warning);
        return false;
    }

    void ShowBanner(int banner)
    {
        if (banner == _banner) return;
        (_bannerBefore, _banner, _shopFade) = (_banner, banner, 0);
    }

    /// <summary>The banner comes in once its scene is there; its picture is made with the others.</summary>
    void StepShop(IClientContext context, float seconds)
    {
        if (Scene(_banner).IsValid) _shopFade = Math.Min(1, _shopFade + seconds / 0.6f);
    }

    OverlayTextureHandle Scene(int banner) => Picture("shop_scene" + banner);

    /// <summary>A picture of which only what lies in a box is drawn.</summary>
    static void Inside(Fit fit, Box box, OverlayTextureHandle image, float x, float y, float w, float h, float alpha, uint rgb = 0xFFFFFF)
    {
        float x0 = Math.Max(x, box.X), y0 = Math.Max(y, box.Y), x1 = Math.Min(x + w, box.X + box.W), y1 = Math.Min(y + h, box.Y + box.H);
        if (x1 > x0 && y1 > y0) fit.Image(image, x0, y0, x1 - x0, y1 - y0, alpha, rgb, (x0 - x) / w, (y0 - y) / h, (x1 - x) / w, (y1 - y) / h);
    }

    Action? DrawShop(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        float scale = Math.Min(height / ArtHeight, width / ArtWidth), left = MathF.Round((width - ArtWidth * scale) / 2), top = MathF.Round((height - ArtHeight * scale) / 2);
        Fit fit = new(ui, left, top, scale);
        float mx = (mouse.MouseX - left) / scale, my = (mouse.MouseY - top) / scale, open = _bannerBefore < 0 ? _shopFade : 1;
        // The scene follows the mouse a little, slowly.
        float pull = Math.Min(1, _frame * 3);
        _lookX += ((mouse.IsHovered ? Math.Clamp(mx / ArtWidth - 0.5f, -0.5f, 0.5f) : 0) - _lookX) * pull; _lookY += ((mouse.IsHovered ? Math.Clamp(my / ArtHeight - 0.5f, -0.5f, 0.5f) : 0) - _lookY) * pull;

        fit.Image(Picture("shop_back"), Behind.X, Behind.Y, Behind.W, Behind.H, 1);
        Mist(fit, Behind, 0, 12, 620, 0.10f, 0.014f); Motes(fit, Behind, 0, 60);
        fit.Image(Picture("shop_frame"), Behind.X, Behind.Y, Behind.W, Behind.H, 1);

        float now = Math.Min(1, _shopFade * 1.7f), settle = 1 - MathF.Pow(1 - _shopFade, 3), words = Math.Clamp(_shopFade * 2.2f - 0.5f, 0, 1), gone = Math.Clamp(1 - _shopFade * 3, 0, 1);
        if (_bannerBefore >= 0 && now < 1) DrawScene(fit, _bannerBefore, 1, 1);
        DrawScene(fit, _banner, now, settle);
        Mist(fit, Art, 12, 9, 500, _banner == 1 ? 0.20f : 0.11f, _banner == 1 ? 0.045f : 0.03f); Motes(fit, Art, 60, 90);
        fit.Image(Picture("shop_shade"), Art.X, Art.Y, Art.W, Art.H, 1);

        float breath = 0.5f + 0.5f * MathF.Sin(_time * 1.5f), later = 0.5f + 0.5f * MathF.Sin(_time * 1.5f - 1.4f);
        fit.Image(Picture("dot"), Side.X + 60, Side.Y + 70, 400, 380, 0.08f + 0.10f * breath, Colour); fit.Image(Picture("dot"), Side.X + 130, Side.Y + 520, 260, 210, 0.05f + 0.10f * later, Colour);
        if (_bannerBefore >= 0) DrawBanner(fit, _bannerBefore, gone, 1);
        DrawBanner(fit, _banner, words, settle);

        Action? click = null;
        void Button(string name, Box b, Action action, float alpha = 1)
        {
            bool over = mouse.IsHovered && b.Has(mx, my);
            if (over) click = action;
            fit.Image(Picture(name), b.X, b.Y, b.W, b.H, alpha);
            fit.Image(Picture(name + "_hover"), b.X, b.Y, b.W, b.H, Lit(b, over) * alpha);
        }
        Button("shop_close", CloseButton, Close);
        for (int i = 0; i < Banners; i++)
        {
            int banner = i; Box b = Tab(i);
            float on = i == _banner ? now : i == _bannerBefore ? 1 - now : 0;
            bool over = i != _banner && mouse.IsHovered && b.Has(mx, my);
            if (over) click = () => ShowBanner(banner);
            fit.Image(Picture($"shop_tab{i}_hover"), b.X, b.Y, b.W, b.H, Lit(b, over));
            fit.Image(Picture($"shop_tab{i}_on"), b.X, b.Y, b.W, b.H, on);
        }
        Button("pets_tab", PetsTab, () => OpenPets(true));
        Button("shop_one", OneButton, () => StartDraw(1)); Button("shop_ten", TenButton, () => StartDraw(10));
        if (open < 1) ui.CanvasRect(0, 0, width, height, (uint)((1 - open) * 255) << 24, true); // the window comes up from the dark
        return click;
    }

    uint Colour { get { (byte r, byte g, byte b) = Tint[_banner]; return (uint)(b << 16 | g << 8 | r); } }

    /// <summary>The scene behind a banner: it slides in, then drifts, breathes and leans away from the mouse. It is 26 larger than its frame on each side.</summary>
    void DrawScene(Fit fit, int banner, float alpha, float settle)
    {
        float size = 1.02f + 0.018f * MathF.Sin(_time * 0.37f) + 0.07f * (1 - settle), w = 1058 * size, h = 688 * size;
        float x = Art.X + Art.W / 2 - w / 2 - _lookX * 26 + 5 * MathF.Sin(_time * 0.31f) - 45 * (1 - settle), y = Art.Y + Art.H / 2 - h / 2 - _lookY * 20 + 4 * MathF.Sin(_time * 0.43f);
        // Never past the picture's own edge.
        x = Math.Clamp(x, Art.X + Art.W - w, Art.X); y = Math.Clamp(y, Art.Y + Art.H - h, Art.Y);
        uint light = (uint)(255 * (0.93f + 0.06f * MathF.Sin(_time * 1.3f)));
        Inside(fit, Art, Scene(banner), x, y, w, h, alpha, light << 16 | light << 8 | light);
    }

    /// <summary>What a banner says and shows: its words, its pet's card, the pet in the round frame and the prices.</summary>
    void DrawBanner(Fit fit, int banner, float alpha, float settle)
    {
        if (alpha <= 0) return;
        float slide = 1 - settle, lift = 6 * MathF.Sin(_time * 1.7f);
        fit.Image(Picture("shop_text" + banner), 382 - 16 * slide, 236, 500, 330, alpha);
        fit.Image(Picture("shop_plate" + banner), 1438, 486, 408, 420, alpha);
        fit.Image(Picture("shop_price" + (banner < BannerPets.Length ? 0 : 1)), 350, 866, 1010, 100, alpha);
        if (banner >= BannerPets.Length) return;
        int pet = BannerPets[banner];
        float x = 1026 + _lookX * 14 - 70 * slide, y = 243 + _lookY * 8 + lift;
        fit.Image(Picture("shop_shadow"), x - 32, y - 18 - lift * 0.4f, 360, 520, alpha);
        fit.Image(Picture("shop_card" + pet), x, y, 296, 451.4f, alpha);
        fit.Image(Picture("shop_kind" + banner), 992, 713, 340, 36, alpha);
        fit.Image(Picture("shop_face" + pet), 1511.5f - 40 * slide, 221.5f + 0.6f * lift, 262, 262, alpha);
    }

    /// <summary>Soft clouds in the banner's colour that cross a box slowly and turn as they go.</summary>
    void Mist(Fit fit, Box box, int first, int count, float size, float strength, float speed)
    {
        OverlayTextureHandle puff = Picture("shop_puff");
        for (int i = 0; i < count; i++)
        {
            float[] s = _seeds[first + i];
            float q = size * (0.7f + 0.7f * s[2]), u = (s[0] + _time * speed * (0.6f + 0.8f * s[3])) % 1, v = (s[1] + 1000 - _time * 0.008f * (0.6f + 0.8f * s[4])) % 1;
            Inside(fit, box, puff, box.X + u * (box.W + q) - q, box.Y + v * (box.H + q) - q, q, q, strength * MathF.Sin(MathF.PI * u) * MathF.Sin(MathF.PI * v) * (0.65f + 0.35f * MathF.Sin(_time * 0.4f + s[4] * 9)) * 1.6f, Colour);
        }
    }

    /// <summary>Drifting motes in the banner's colour; quick embers for the banners of fire.</summary>
    void Motes(Fit fit, Box box, int first, int end)
    {
        OverlayTextureHandle dot = Picture("dot");
        bool ember = _banner is 2 or 5;
        for (int i = first; i < end; i++)
        {
            float[] s = _seeds[i];
            float near = s[4] * s[4] * s[4], u = (s[1] + _time * (ember ? 0.11f : 0.05f) * (0.5f + s[3] * 0.9f + near) * 0.6f) % 1;
            float x = box.X + s[0] * box.W + MathF.Sin(_time * (0.5f + s[2]) + s[0] * 20) * 24, y = box.Y + box.H * (1 - u), size = (1.4f + 2.6f * s[2] + 6 * near) * 4;
            Inside(fit, box, dot, x - size / 2, y - size / 2, size, size, 0.75f * MathF.Sin(MathF.PI * u) * (0.55f + 0.45f * MathF.Sin(_time * (ember ? 7 : 2) * (0.6f + s[2]) + s[3] * 9)) * (near > 0.4f ? 0.4f : 1), Colour);
        }
    }
}
