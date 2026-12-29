using System.Text.RegularExpressions;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>The pictures of My Pets and of the plans' windows from the player's own game. The recipes keep to the numbers of src/pets.html of the mockup.</summary>
sealed partial class GameArt
{
    static readonly (string Name, uint Colour, int Double, int Triple, int Last)[] Tiers = [("Rare", 0x7F9FDCFF, 6, 2, 4), ("Epic", 0xB483DCFF, 10, 3, 6), ("Legendary", 0xF0AE4AFF, 15, 5, 10)];
    /// <summary>What the drop pets stand for, by pet; the battle pets have none.</summary>
    static readonly string[] Leagues = ["Breach", "Abysses", "Incursions", "Delirium", "Ultimatums", "Rituals", "Heists", "Harvests", "Strongboxes", "Delves", "Essences", "Expeditions", "", "", "", "the Hollow Reliquary"];

    static readonly string[] Triggers = ["When entering a Map", "When starting a Ritual", "When entering Delirium", "When starting an Ultimatum", "When entering an Incursion", "When entering the Sacred Grove", "When detonating an Expedition",
        "When releasing an Essence", "When opening a Strongbox", "When opening a Breach", "When reaching an Abyss", "When entering a Heist", "When entering the Azurite Mine"];

    /// <summary>What a pet gives at each level. The main buff of a battle pet is left out: the mod draws its name itself, so that it can light up.</summary>
    static string[] Perks(int pet)
    {
        if (pet == Companions.ThornboundBride)
            return ["20% increased Quantity of Hollow Shards\n20% increased Quantity of Scarabs\n15% increased Quantity of Items\n22% chance to double Hollow Reliquary rewards\nRolled when the Reliquary is first opened", "3% increased Quantity of Items",
                "Triples instead, with another 22% chance to double", "Level 2 bonus raised to 6%", "The second chance triples as well", "First chance raised to 30%"];
        if (Companions.IsBattle(pet)) return [.. Paths.First(p => p.Pet == pet).Path[^1].Lines.Select(l => l.Split('{')[0])];
        string from = Leagues[pet], come = from switch { "Breach" => "Breaches appear", "Delirium" => "Delirium appears", _ => from + " appear" };
        (_, _, int twice, int thrice, int last) = Tiers[PetShopTestClientMod.TierOf(pet)];
        return [$"{twice}% chance for double rewards from {from}", come + " slightly more often", $"{thrice}% chance for triple rewards from {from}", "Slightly more item quantity from " + from, "Slightly more item rarity from " + from, $"Triple reward chance raised to {last}%"];
    }

    void PetsRecipes()
    {
        Make("pets_slots", 501, 746, c => { Box(c, 501, 746); foreach (float y in (float[])[75, 387]) for (int k = 0; k < 3; k++) Well(c, 24 + 156 * k, y); c.Shift(1); Heading(c, "Battle Pets", 24, 18, 451); Heading(c, "Drop Pets", 24, 330, 451); });
        Make("pets_list", 657, 891, c => { Box(c, 657, 891); c.Shift(1); Heading(c, "Choose a Drop Pet", 24, 18, 607); });
        Make("pets_list_battle", 501, 891, c => { Box(c, 501, 891); c.Shift(1); Heading(c, "Choose a Battle Pet", 24, 18, 451); });
        Make("pets_all", 627, 891, c => { Box(c, 627, 891); c.Shift(1); Heading(c, "Active Effects", 30, 18, 565); });
        Make("pets_none", 570, 60, c => c.Text(_plain, 22, "No pet is equipped.", 0, 0, 30, Dim));
        Make("pets_title", 300, 66, c => c.Text(_caps, 42, "My Pets", 0, 0, 64, 0xFBE9BDFF, shadows: [(0, 14), (2, 4)]));
        Make("pets_note", 480, 60, c => Rows(c, _plain, 18, "Test build: only the plans are saved. Of the drop pets only the Thornbound Bride gives its bonuses yet.", 0, 0, 24, Dim, 480, (1, 3)));
        foreach ((string name, string text, float w) in ((string, string, float)[])[("change", "Change", 186), ("equip", "Equip", 186), ("unequip", "Unequip", 186), ("back2", "Back", 186), ("effects", "Active Effects", 240), ("shop", "Pet Shop", 186)]) Button("pets_" + name, w, 60, text, 25, 58);
        Make("pets_sel", 159, 213, c => { c.Halo(9, 9, 141, 195, 9, 2, 0xFFB84A90); c.Image(_parts["Chosen"], 3, 3, 153, 207); });
        Make("pets_veil", 141, 195, c => c.Rect(0, 0, 141, 195, 0xFFE9C0FF));
        Make("pets_worn", 96, 27, c => { c.Fade(0, 0, 96, 27, false, (0, 0x4A2A0EF0), (1, 0x4A2A0E00)); c.Rect(0, 0, 3, 27, Gold); c.Text(_caps, 19, "Equipped", 11, 0, 26, 0xFFE7AEFF); });
        Make("pets_shade", 600, 30, c => c.Fade(0, 0, 600, 30, false, (0, Black), (0.34f, Black), (0.55f, 0x000000BB), (0.82f, 0x00000044), (1, Clear)));
        for (int level = 1; level <= Companions.MaxLevel; level++) { int l = level; Make("pets_seal" + l, 96, 96, c => Seal(c, l)); }
        for (int i = 0; i < Leagues.Length; i++)
        {
            int pet = i; float more = pet == Companions.ThornboundBride ? 120 : 0, high = (Companions.IsBattle(pet) ? 651 : 621) + more;
            Make("pets_cell" + pet, 141, 195, c => Cell(c, pet));
            Make("pets_p" + pet, 627, high, c => Sheet(c, pet, high, more, false)); Make($"pets_p{pet}_on", 627, high, c => Sheet(c, pet, high, more, true));
            Make("pets_t" + pet, 627, 522 + more, c => Bonuses(c, pet, more));
        }
        PlanRecipes();
    }

    void PlanRecipes()
    {
        foreach (bool over in (bool[])[false, true])
        {
            string end = over ? "_hover" : "", look = over ? "Hover" : "Normal", other = over ? "Highlight" : "Default";
            Make("plan_bar" + end, 353, 48, c => { Field(c, 0, 0, 353, 48, over); c.Image(Flipped(_parts["Combo" + look]), 312, 7, 33, 34); });
            Make("plan_field" + end, 330, 42, c => { Field(c, 0, 0, 330, 42, over); c.Image(_parts["Combo" + look], 289, 4, 33, 34); });
            // The game's button with the gear has the same frame: the pencil lies in it instead.
            Make("plan_edit" + end, 42, 48, c => { c.Image(Emptied(_parts["Gear" + other]), 0, 0, 42, 48); c.Image(_parts["Pencil"], 7, 10, 28, 28, bright: over ? 1.25f : 1); });
            Make("plan_auto" + end, 42, 48, c => c.Image(_parts["Gear" + other], 0, 0, 42, 48));
            Make("plan_close" + end, 42, 42, c => c.Image(_parts["Close" + look], 0, 0, 41, 41));
            Make("plan_check" + (over ? "_on" : ""), 54, 54, c => c.Image(_parts[over ? "Checked" : "Unchecked"], 0, 0, 54, 54));
        }
        Button("plan_cancel", 186, 60, "Cancel", 25, 58); Button("plan_confirm", 186, 60, "Confirm", 25, 58);
        Make("plan_list", 353, 520, c => List(c, 353, 520)); Make("plan_choose", 330, 536, c => List(c, 330, 536));
        Make("plan_mark", 341, 42, c => { c.Fade(0, 0, 341, 42, false, (0, 0x7A4A18C0), (0.6f, 0x4A2A0E60), (1, 0x4A2A0E00)); c.Rect(0, 0, 3, 42, Gold); });
        Make("plan_hud", 340, 46, c => { c.Fade(0, 0, 340, 46, false, (0, 0x0A0706D8), (0.6f, 0x0A0706B0), (1, 0x0A070600)); c.Rect(0, 0, 3, 46, 0xB98A3EFF); });
        Make("plan_name", 560, 276, c => { Box(c, 560, 276); c.Shift(1); Heading(c, "Edit the name of the current plan", 24, 18, 510); Field(c, 24, 86, 510, 54, false); });
        Make("plan_window", 820, 960, c =>
        {
            Box(c, 820, 960); c.Shift(1); Heading(c, "Auto Switch Settings", 30, 20, 758);
            c.Text(_plain, 23, "Main Screen Display", 34, 80, 30, 0xE8DCC0FF); c.Text(_plain, 19, "Shows the current plan on the game screen", 34, 110, 26, Dim);
            Band(c, "Trigger", 30, 156, 408, 25, 0.6f, 0x120C0640); Band(c, "Use plan", 448, 156, 340, 25, 0.6f, 0x120C0640);
            for (int i = 0; i < Triggers.Length; i++) { c.Text(_plain, 22, Triggers[i], 42, 215 + 53 * i, 30, Cream); c.Rect(30, 256 + 53 * i, 758, 1, 0x2C2216FF); }
            c.Text(_plain, 19, "A plan stays until the next trigger. Empty leaves the plan as it is.", 34, 907, 26, Dim);
        });
    }

    void Heading(GameCanvas c, string text, float x, float y, float w) { c.Text(_caps, 29, text, x, y, 36, Head); c.Rect(x, y + 41, w, 1, 0x4A3A22FF); }

    /// <summary>A heading on a band of dark bronze that fades to the right.</summary>
    void Band(GameCanvas c, string text, float x, float y, float w, float size, float middle, uint last)
    {
        c.Fade(x, y, w, 40, false, (0, 0x33230FFF), (middle, 0x1D140AE0), (1, last));
        c.Rect(x, y, w, 1, 0x5B442566); c.Rect(x, y + 39, w, 1, 0x00000090);
        c.Text(_caps, size, text, x + 12, y, 38, Head);
    }

    void Well(GameCanvas c, float x, float y)
    {
        c.Rect(x - 1, y - 1, 143, 197, Black); c.Rect(x, y, 141, 195, 0x4A3A22FF);
        const float far = 130.1f; // from the light to the furthest corner
        c.Round(x + 2, y + 2, 137, 191, x + 2 + 68.5f, y + 2 + 0.42f * 191, (0, 0x1C150EFF), (0.75f * far, 0x060403FF));
        c.Hollow(x + 2, y + 2, 137, 191, 22, Black);
        c.Text(_caps, 64, "+", x + 2, y + 2, 179, 0x5B4626FF, 137, middle: true);
    }

    static void Field(GameCanvas c, float x, float y, float w, float h, bool over)
    {
        c.Fade(x, y, w, h, true, (0, over ? 0x0A0604FFu : 0x050302FFu), (1, over ? 0x21150CFFu : 0x120C08FFu));
        c.Hollow(x + 1, y + 1, w - 2, h - 2, 9, Black, 2); c.Frame(x, y, w, h, 1, 2, Black); c.Frame(x, y, w, h, 0, 1, over ? 0xC79A55FF : 0x7D6236FF);
    }

    static void List(GameCanvas c, float w, float h) { c.Rect(0, 0, w, h, 0x070504FA); c.Frame(0, 0, w, h, 1, 4, 0x0D0906FF); c.Frame(0, 0, w, h, 4, 5, 0x3A2C18FF); c.Frame(0, 0, w, h, 0, 1, 0x8A6B39FF); }

    /// <summary>What lies round a pet's portrait in a list: the frame in the colour of its tier and its name.</summary>
    void Cell(GameCanvas c, int pet)
    {
        uint colour = Tiers[PetShopTestClientMod.TierOf(pet)].Colour;
        c.Fade(2, 151, 137, 42, true, (0, 0x0A0706FF), (1, 0x050403FF)); c.Rect(2, 151, 137, 1, colour);
        string name = PetShopTestClientMod.Pets[pet];
        string[] rows = [name];
        if (_caps.Width(name) * 18 > 137)
        {
            // As many words as fit in the first row, the rest in the second.
            int cut = name.Length;
            while ((cut = name.LastIndexOf(' ', cut - 1)) > 0 && _caps.Width(name[..cut]) * 18 > 137) { }
            if (cut > 0) rows = [name[..cut], name[(cut + 1)..]];
        }
        float y = 152 + (41 - 17 * rows.Length) / 2f;
        foreach (string row in rows) { c.Text(_caps, 18, row, 2, y, 17, 0xF0E2C0FF, 137, middle: true); y += 17; }
        c.Hollow(2, 2, 137, 191, 14, 0x000000AA); c.Frame(2, 2, 137, 191, 0, 1, 0x00000088);
        c.Frame(0, 0, 141, 195, 0, 2, colour);
    }

    /// <summary>The pet's level in a ring of six parts, of which the reached ones shine.</summary>
    void Seal(GameCanvas c, int level)
    {
        c.Disc(48, 48, 36, 0, 0.1f, Black, Black);
        c.Disc(48, 48, 35, 12.6f, 0.1f, 0x2E2110FF, 0x0B0806FF);
        c.Ring(48, 49, 35, 3, Black, 0.35f);
        c.Text(_caps, 42, level.ToString(), 13, 13, 68, 0xFFE7AEFF, 70, middle: true, shadows: (2, 3));
        Pix ring = _parts["AscendancyFrameLargeAllocated"], made = new(ring.Width, ring.Height);
        for (int y = 0; y < ring.Height; y++) for (int x = 0; x < ring.Width; x++)
        {
            int at = (y * ring.Width + x) * 4;
            float turn = (MathF.Atan2(x + 0.5f - ring.Width / 2f, ring.Height / 2f - y - 0.5f) / GameArt.Turn + 360) % 360, part = turn % 60;
            if (part is < 2.2f or > 57.8f) continue; // the gaps between the parts
            bool on = (int)(turn / 60) < level;
            float grey = 0.213f * ring.Data[at] + 0.715f * ring.Data[at + 1] + 0.072f * ring.Data[at + 2];
            for (int k = 0; k < 3; k++) made.Data[at + k] = (byte)Math.Min(ring.Data[at + 3], on ? ring.Data[at + k] * 1.18f : (grey + (ring.Data[at + k] - grey) * 0.25f) * 0.42f);
            made.Data[at + 3] = ring.Data[at + 3];
        }
        c.Image(made, 0, 0, 96, 96);
    }

    /// <summary>A pet's text in My Pets; dim where its level is not reached, with the numbers standing out.</summary>
    void Sheet(GameCanvas c, int pet, float high, float more, bool on)
    {
        (string tier, uint colour, _, _, _) = Tiers[PetShopTestClientMod.TierOf(pet)];
        bool battle = Companions.IsBattle(pet); string[] perks = Perks(pet);
        Box(c, 627, high); c.Shift(1);
        c.Text(_caps, 44, PetShopTestClientMod.Pets[pet], 142, 25, 50, colour); c.Text(_plain, 22, $"{tier} {(battle ? "Battle" : "Drop")} Pet", 143, 77, 30, Pale);
        Band(c, "Pet Overview", 26, 134, 573, 27, 0.45f, 0x120C0600);
        c.Text(_plain, 22, pet switch { Companions.WitheringDrake => "Chaos Damage, Damage over Time, Chaos Resistance", Companions.BladeforgedLion => "Attack Damage, Attack Critical Strikes, Attack Speed", Companions.BulwarkTortoise => "Armour, Energy Shield, Elemental Resistances", _ => "Better rewards from " + Leagues[pet] }, 30, 184, 30, 0xFFFFFFFF);
        Band(c, "Pet Effect", 26, 232, 573, 27, 0.45f, 0x120C0600);
        foreach ((int i, string line) in perks[0].Split('\n').Index()) c.Text(_plain, 22, line, 30, 282 + 30 * i, 30, 0xFFFFFFFF);
        Band(c, "Upgrade Rewards", 26, 330 + more, 573, 27, 0.45f, 0x120C0600);
        for (int j = 1; j < perks.Length; j++) Reward(c, j + 1, perks[j], 384 + more + 42 * (j - 1), on ? colour : 0x8D8169FF, on ? 0xFFFFFFFF : 0x8D8169FF, on ? 0xFFFFFFFF : 0xE4D8BDFF);
    }

    /// <summary>All levels of a pet without a box, for the list of what the equipped pets give together.</summary>
    void Bonuses(GameCanvas c, int pet, float more)
    {
        (string tier, uint colour, _, _, _) = Tiers[PetShopTestClientMod.TierOf(pet)]; string[] perks = Perks(pet);
        c.Text(_caps, 45, PetShopTestClientMod.Pets[pet], 30, 21, 51, colour, shadows: (1, 2)); c.Text(_plain, 22, $"{tier} {(Companions.IsBattle(pet) ? "Battle" : "Drop")} Pet", 30, 75, 30, Pale);
        for (int j = 0; j < perks.Length; j++) Reward(c, j + 1, perks[j], 234 + 42 * j + (j > 0 ? more : 0), colour, 0xFFFFFFFF, 0xFFFFFFFF, (1, 2));
    }

    void Reward(GameCanvas c, int level, string text, float y, uint head, uint rgba, uint number, params (float, float)[] shadows)
    {
        string[] lines = text.Split('\n');
        c.Rect(30, y, 567, 1, 0x33281AFF);
        c.Text(_caps, 22, "Level " + level, 30, y + (lines.Length > 1 ? 7 : 1), lines.Length > 1 ? 27 : 41, head, shadows: shadows);
        for (int i = 0; i < lines.Length; i++)
        {
            float x = 108; int from = 0;
            void Part(string part, uint colour) { if (part.Length > 0) x = c.Text(_plain, 21, part, x, y + (lines.Length > 1 ? 7 + 30 * i : 1), lines.Length > 1 ? 30 : 41, colour, shadows: shadows); }
            foreach (Match m in Regex.Matches(lines[i], "[+]?[0-9.]+%?")) { Part(lines[i][from..m.Index], rgba); Part(m.Value, number); from = m.Index + m.Length; }
            Part(lines[i][from..], rgba);
        }
    }

    static Pix Flipped(Pix p)
    {
        Pix made = new(p.Width, p.Height); int row = p.Width * 4;
        for (int y = 0; y < p.Height; y++) p.Data.AsSpan((p.Height - 1 - y) * row, row).CopyTo(made.Data.AsSpan(y * row));
        return made;
    }

    /// <summary>A button of the game without its sign.</summary>
    static Pix Emptied(Pix p)
    {
        Pix made = new(p.Width, p.Height); p.Data.CopyTo(made.Data, 0);
        int left = p.Width * 9 / 64, right = p.Width * 54 / 64;
        for (int y = p.Height * 16 / 74; y < p.Height * 60 / 74; y++) for (int x = left + 1; x < right; x++) for (int c = 0; c < 4; c++)
        {
            float t = (float)(x - left) / (right - left);
            made.Data[(y * p.Width + x) * 4 + c] = (byte)(p.Data[(y * p.Width + left) * 4 + c] * (1 - t) + p.Data[(y * p.Width + right) * 4 + c] * t + 0.5f);
        }
        return made;
    }
}
