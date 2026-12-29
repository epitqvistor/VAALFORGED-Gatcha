namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>The shop's pictures from the player's own game. The recipes keep to the numbers of src/index.html of the mockup.</summary>
sealed partial class GameArt
{
    // Whole files of the game: the loading screens behind four banners and the two currencies.
    static readonly Dictionary<string, string> Whole = new()
    {
        ["Scene0"] = "Art/Textures/Interface/LoadingImages/AbyssBoss.dds", ["Scene1"] = "Art/Textures/Interface/LoadingImages/Delirium.dds",
        ["Scene2"] = "Art/Textures/Interface/LoadingImages/VaalAreas.dds", ["Scene3"] = "Art/Textures/Interface/LoadingImages/BreachSkyHive.dds",
        ["Scene4"] = "Art/Textures/Interface/LoadingImages/LegionBoss.dds", ["Scene5"] = "Art/Textures/Interface/LoadingImages/SanctumMausoleum.dds",
        ["Scene6"] = "Art/Textures/Interface/LoadingImages/LakeOfKalandra.dds", ["Scene7"] = "Art/Textures/Interface/LoadingImages/SanctumCathedral.dds",
        ["Divine"] = "Art/2DItems/Currency/CurrencyModValues.dds", ["Chaos"] = "Art/2DItems/Currency/CurrencyRerollRare.dds",
    };
    /// <summary>The part of a loading screen that a banner shows.</summary>
    static readonly Dictionary<string, (int X, int Y, int W, int H)> Scenes = Enumerable.Range(0, 8).ToDictionary(i => "Scene" + i, i => (i switch { 4 => 500, 5 => 560, 7 => 300, _ => 0 }, 0, 1692, 1100));

    /// <summary>A banner: its name, colour, the pet it features (-1: none) and what stands beside the pet's card.</summary>
    static readonly (string Name, uint Colour, int Pet, string Kind)[] Shop =
    [
        ("Depths of the Abyss", 0xA6E06AFF, 1, "Legendary \u00B7 Abysses"), ("Whispers in the Mist", 0xDFE6EEFF, 3, "Legendary \u00B7 Delirium"), ("Blood of the Vaal", 0xFF8A5CFF, 2, "Legendary \u00B7 Incursions"),
        ("Into the Breach", 0xD18CFFFF, 0, "Legendary \u00B7 Breach"), ("Scales of Decay", 0xB79CF5FF, 12, "Legendary Battle Pet"), ("Forged for War", 0xF0A06AFF, 13, "Legendary Battle Pet"),
        ("Against the Storm", 0x8FC4C8FF, 14, "Legendary Battle Pet"), ("The Hollow Bride", 0xD65C60FF, 15, "Legendary \u00B7 Hollow Reliquary"), ("Common Stock", 0xE8CF9DFF, -1, ""),
    ];

    const uint Legend = 0xFFB84AFF;

    void ShopRecipes()
    {
        Make("shop_back", 2160, 1080, c => c.Tile(_parts["Background1"], 0, 0));
        Make("shop_frame", 2160, 1080, Frame, -120);
        for (int i = 0; i < 8; i++) { string scene = "Scene" + i; Make("shop_scene" + i, 1058, 688, c => c.Image(_parts[scene], 0, 0, 1058, 688)); }
        Make("shop_scene8", 1058, 688, c => { Pix p = _parts["Scene8"]; float w = 688f * p.Width / p.Height; c.Image(p, 0, 0, w, 688); });
        Make("shop_shade", 1006, 636, c =>
        {
            for (int y = 0; y < 223; y++) c.Rect(0, 636 - y - 1, 1006, 1, (uint)(0xDD * (1 - y / 222.6f)));
            for (int x = 0; x < 684; x++) { uint a = (uint)(x < 422 ? 0xEE + (0x99 - 0xEE) * x / 422f : 0x99 * (684 - x) / 262f); c.Rect(x, 0, 1, 636, a); }
        });
        Make("shop_shadow", 360, 520, c => c.Shadow(32, 32, 296, 451, 14, 0.8f));
        _recipes["shop_puff"] = Puff;
        for (int i = 0; i < Shop.Length; i++)
        {
            (string name, uint colour, int pet, string kind) = Shop[i];
            string own = pet < 0 ? "" : PetShopTestClientMod.Pets[pet];
            foreach ((string end, string look, uint text) in ((string, string, uint)[])[("_hover", "TabInactiveHover", 0xFFFFFFFF), ("_on", "TabActive", 0xFFE7AEFF)]) Make($"shop_tab{i}{end}", 290, 58, c => Tab(c, 0, 0, 290, 58, name, 22, look, text));
            Make("shop_text" + i, 500, 330, c =>
            {
                (float, float) soft = (2, 5);
                string tag = pet < 0 ? "Always available" : "Featured";
                c.Rect(10, 7, _caps.Width(tag) * 22 + 32, 33.5f, 0x5A2412FF);
                c.Text(_caps, 22, tag, 26, 11, 25.2f, 0xFFE7AEFF, shadows: soft);
                float y = Rows(c, _caps, 54, name, 10, 51.7f, 56, colour, 470, soft) + 18;
                y = Rows(c, _plain, 22, pet < 0 ? "Every pet for Chaos Orbs. Half the Legendary chance." : own + " chance up!", 10, y, 29.7f, Cream, 470, soft);
                if (pet < 0) return;
                string rule = $"When you draw a Legendary, it has a 50% chance to be {own}. If it is not, the next one will be.";
                GameCanvas lines = new(c.K, 500, 200);
                float high = Rows(lines, _plain, 22, rule, 27, 6, 29.7f, 0xFFFFFFFF, 439, soft) + 6;
                c.Rect(10, y + 20, 470, high, 0x00000099); c.Rect(10, y + 20, 3, high, colour);
                c.Image(lines.Pix, 0, y + 20, lines.Pix.Width / c.K, lines.Pix.Height / c.K);
            });
            Make("shop_kind" + i, 340, 36, c => c.Text(_plain, 22, kind, 0, 3, 29.7f, Legend, 330, end: true, shadows: (2, 5)));
            Make("shop_plate" + i, 408, 420, c =>
            {
                c.Text(_caps, 27, pet < 0 ? "Choose a draw" : own, 0, 0, 46, pet < 0 ? 0xE8CF9DFF : Legend, 408, middle: true);
                c.Text(_caps, 24, pet < 0 ? "Any pet" : "Featured", 106, 368, 50, 0xE8CF9DFF, 200, middle: true);
            });
        }
        // What a draw costs and gives: 0 for Divine Orbs, 1 for Chaos Orbs.
        foreach ((int k, string orb, int cost, string now, int most, string[] odds) in ((int, string, int, string, int, string[])[])[(0, "Divine", 1, "1.50", 116, ["86.5", "12", "1.5"]), (1, "Chaos", 20, "0.75", 183, ["91.25", "8", "0.75"])]) Make("shop_price" + k, 1010, 100, c =>
        {
            c.Text(_plain, 21, $"Legendary chance now {now}%", 0, 11, 25, 0xB7A888FF); c.Text(_plain, 21, $"Guaranteed within {most} draws", 0, 36, 25, 0xB7A888FF);
            float x = 0;
            foreach ((string text, uint rgba) in ((string, uint)[])[($"Rare {odds[0]}%", 0x6F9CFFFF), ($"Epic {odds[1]}%", 0xC07BF0FF), ($"Legendary {odds[2]}%", Legend)]) x = c.Text(_plain, 21, text, x, 69, 25, rgba) + 18;
            Pix icon = _parts[orb];
            string one = cost.ToString(), ten = (cost * 8).ToString(), full = (cost * 10).ToString();
            float wide = _plain.Width(one) * 25, at = 454 + (270 - 50 - wide) / 2;
            c.Image(icon, at, 2, 46, 46); c.Text(_plain, 25, one, at + 50, -1, 50, 0xFFFFFFFF);
            float a = _plain.Width(ten) * 25, b = _plain.Width(full) * 21, less = _plain.Width("-20%") * 19 + 16;
            at = 740 + (270 - (46 + 4 + a + 4 + b + 12 + less)) / 2;
            c.Image(icon, at, 2, 46, 46); at += 50;
            c.Text(_plain, 25, ten, at, -1, 50, 0xFFFFFFFF); at += a + 4;
            c.Text(_plain, 21, full, at, 0, 50, 0xA99A7CFF); c.Rect(at, 25, b, 1.4f, 0xA99A7CFF); at += b + 12;
            c.Rect(at, 12.2f, less, 25.6f, 0x8C2A14FF); c.Text(_plain, 19, "-20%", at + 8, 12.2f, 25.6f, 0xFFFFFFFF);
        });
        Button("shop_close", 122, 58, "Close", 25, 56); Button("shop_one", 270, 58, "Single Draw", 25, 56); Button("shop_ten", 270, 58, "10 Draws", 25, 56);
        // The same buttons with room round them, for My Pets.
        foreach (bool over in (bool[])[false, true]) Make("close" + (over ? "_hover" : ""), 134, 66, c => Button(c, 6, 4, 122, 58, "Close", 25, 56, over));
        foreach (bool over in (bool[])[false, true]) Make("pets_tab" + (over ? "_hover" : ""), 291, 75, c => Tab(c, 0, 0, 291, 75, "My Pets", 25, over ? "TabInactiveHover" : "TabInactive", over ? 0xFFFFFFFF : 0xB7A888FF));
        Make("skip", 110, 56, c => c.Text(_caps, 25, "Skip", 0, 0, 56, 0xFFFFFFFF, 110, middle: true, shadows: [(0, 18), (0, 10), (2, 3)]));
    }

    void Tab(GameCanvas c, float x, float y, float w, float h, string text, float size, string look, uint rgba)
    {
        c.Image(_parts[look], x, y, w, h); c.Text(_caps, size, text, x + 24, y, h, rgba);
    }

    /// <summary>All of the window that no banner changes, except its background, which shows through where nothing is.</summary>
    void Frame(GameCanvas c)
    {
        Pix l = _parts["WindowTitlebarLeft"], m = _parts["WindowTitlebarMiddle"], r = _parts["WindowTitlebarRight"], title = _parts["WindowTitlebarCenterpiece"];
        for (float x = -120; x < 2040; x += m.Width - 1) c.Image(m, x, 0, m.Width, m.Height); // a pixel over the next one, so no seam shows
        c.Image(r, 2040 - r.Width, 0, r.Width, r.Height); c.Image(l, -120, 0, l.Width, l.Height);
        for (int i = 0; i < Shop.Length; i++) Tab(c, 40, 198 + 62 * i, 290, 58, Shop[i].Name, 22, "TabInactive", 0xB7A888FF);
        c.Frame(341, 191, 1028, 658, 0, 1, Black); c.Frame(342, 192, 1026, 656, 0, 1, 0x5B4626FF); c.Frame(343, 193, 1024, 654, 0, 7, 0x17120CFF); c.Frame(350, 200, 1010, 640, 0, 2, 0x7D6236FF);
        c.Rect(352, 202, 1006, 636, 0x080605FF);
        c.Image(_parts["ShopFrame"], 1382, 92, 520, 852);
        c.Image(title, 758, -8, 404, 199);
        c.Text(_caps, 34, "Pet Shop", 758, 96, 42, 0xFBE9BDFF, 404, middle: true, shadows: (2, 4));
        c.Text(_plain, 22, "Test build: draws are free and nothing is saved.", 350, 1010, 29.7f, 0xFFE7AEFF);
    }

    /// <summary>A soft cloud, white, to be tinted where it is drawn.</summary>
    static Pix Puff()
    {
        const int n = 256;
        Pix made = new(n, n);
        Random random = new(77);
        float[] grid = [.. Enumerable.Range(0, 4096).Select(_ => random.NextSingle())];
        static float Soft(float t) => t * t * (3 - 2 * t);
        float Noise(float x, float y)
        {
            int i = (int)x, j = (int)y; float u = Soft(x - i), v = Soft(y - j);
            float At(int a, int b) => grid[(a & 63) + (b & 63) * 64];
            return (At(i, j) * (1 - u) + At(i + 1, j) * u) * (1 - v) + (At(i, j + 1) * (1 - u) + At(i + 1, j + 1) * u) * v;
        }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float f = 0, a = 0.5f, q = 4f / n;
            for (int o = 0; o < 5; o++) { f += a * Noise(x * q + o * 9, y * q + o * 5); a *= 0.5f; q *= 2; }
            float edge = Math.Max(0, 1 - MathF.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)) / 128);
            made.Data.AsSpan((y * n + x) * 4, 4).Fill((byte)(255 * Math.Clamp((f - 0.34f) * 2.6f, 0, 1) * Soft(edge)));
        }
        return made;
    }
}
