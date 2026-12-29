using System.Text;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The pictures of the Pact Page and, in ShopArt.cs and PetsArt.cs, of the shop and My Pets, put together from the pictures and the fonts of the player's own game, so that none of them is shipped with the mod.
/// Files are read on the game's thread, one a frame; the painting happens beside it. The recipes keep to the numbers of src/pact.html of the mockup.
/// </summary>
sealed partial class GameArt
{
    const string Ui = "Art/2DArt/UIImages/", Tree = Ui + "InGame/4K/PassiveSkillScreen", Icons = "Art/2DArt/SkillIcons/passives/", Fonts = "Art/2DArt/Fonts/", Index = "Art/UIImages1.txt";

    // The interface's pictures lie on large sheets; the game's index says where.
    static readonly Dictionary<string, string> Sprites = new()
    {
        ["Background1"] = Ui + "Common/4K/Background1",
        ["Fold"] = Ui + "InGame/InvCollapseNormal", ["FoldHover"] = Ui + "InGame/InvCollapseHover", ["Unfold"] = Ui + "InGame/InvExpandNormal", ["UnfoldHover"] = Ui + "InGame/InvExpandHover",
    };

    static GameArt()
    {
        foreach (string name in (string[])["LineActive", "LineNormal", "StartNodeBackgroundInactive", "GroupBackgroundMediumAlt", "AllocatedGlow", "CanAllocateGlow", "PointsBackground", "PassivePopupSeparator",
            "AscendancyFrameLargeNormal", "AscendancyFrameLargeAllocated", "AscendancyFrameSmallNormal", "AscendancyFrameSmallCanAllocate", "AscendancyFrameSmallAllocated",
            "NotableFrameNormal", "NotableFrameCanAllocate", "NotableFrameActive", "KeystoneFrameNormal", "KeystoneFrameCanAllocate", "KeystoneFrameActive"]) Sprites[name] = Tree + name;
        foreach (string part in (string[])["WindowTitlebarLeft", "WindowTitlebarMiddle", "WindowTitlebarRight", "WindowTitlebarCenterpiece"]) Sprites[part] = Ui + "Common/4K/" + part;
        foreach (string look in (string[])["Active", "Inactive", "InactiveHover"]) Sprites["Tab" + look] = Ui + "InGame/Market/4K/MarketPopupTab" + look;
        foreach (string look in (string[])["Normal", "Hover"]) { Sprites["Combo" + look] = Ui + "Common/4K/ButtonComboBox" + look; Sprites["Close" + look] = Ui + "Common/4K/ButtonClose" + look; }
        foreach (string look in (string[])["Checked", "Unchecked"]) Sprites[look] = Ui + "Common/4K/CheckBox" + look;
        foreach (string look in (string[])["Default", "Highlight"]) Sprites["Gear" + look] = Ui + "InGame/StashAffinitySettingsButton" + look;
        Sprites["Pencil"] = Ui + "InGame/AtlasScreen/AtlasTabEditIcon"; Sprites["Chosen"] = Ui + "InGame/MTX/DivinationCardStash/4K/StackCompleteFrame";
        Sprites["ShopFrame"] = Ui + "InGame/MysteryBox/4K/MysteryBoxWindow"; Sprites["Scene8"] = Ui + "InGame/Hideout/HideoutImages/CorruptedHideout";
        foreach (string look in (string[])["Normal", "Hover"]) foreach (string part in (string[])["Left", "Middle", "Right"]) Sprites["Button" + look + part] = Ui + "Common/4K/ButtonGeneric" + look + part;
    }

    /// <summary>A passive of a pet's path: its name, its icon in the game and its lines; {braces} mark the name of the pet's buff.</summary>
    sealed record Passive(string Name, string Icon, params string[] Lines);

    static readonly (int Pet, string Name, string End, string Word, Passive[] Path)[] Paths =
    [
        (Companions.WitheringDrake, "Withering Drake", "", "Withering",
        [
            new("Chaos Damage", "ChaosDamagenode", "6% increased Chaos Damage"), new("Chaos Damage", "ChaosDamagenode", "6% increased Chaos Damage"),
            new("Black Scales", "ChaosResistNotable", "10% increased Chaos Damage", "+8% to Chaos Resistance"),
            new("Damage over Time", "ChaosDamageOverTimeNode", "8% increased Chaos Damage over Time"), new("Damage over Time", "ChaosDamageOverTimeNode", "8% increased Chaos Damage over Time"),
            new("Rotting Breath", "ChaosDamage2", "Hits have 8% chance to inflict Withered", "10% increased Skill Effect Duration"),
            new("Chaos Resistance", "ChaosResistNode", "+4% to Chaos Resistance"), new("Chaos Resistance", "ChaosResistNode", "+4% to Chaos Resistance"),
            new("Shed and Reform", "GrowthandDecay", "0.3% of Chaos Damage Leeched as Life", "5% increased maximum Life"),
            new("Swarm of Decay", "Occultist/WitheringPresence", "Gain {Withering}", "5% increased effect of Withered", "25% more Chaos Damage", "Damage penetrates 5% Chaos Resistance", "Effect of Withered raised to 10%", "+5 stacks, 10% more Chaos Damage\nGrants Level 21 Despair Skill"),
        ]),
        (Companions.BladeforgedLion, "Bladeforged Lion", "_13", "Mane of Blades",
        [
            new("Attack Damage", "IncreasedAttackDamageNode", "6% increased Attack Damage"), new("Attack Damage", "IncreasedAttackDamageNode", "6% increased Attack Damage"),
            new("Tempered Steel", "SwordNotable1", "10% increased Attack Damage", "5% increased Armour"),
            new("Attack Speed", "attackspeed", "2% increased Attack Speed"), new("Attack Speed", "attackspeed", "2% increased Attack Speed"),
            new("Relentless Claws", "newnewattackspeed", "4% increased Attack Speed", "3% increased Movement Speed"),
            new("Attack Critical Strike", "criticalstrikechance", "12% increased Attack Critical Strike Chance"), new("Attack Critical Strike", "criticalstrikechance", "12% increased Attack Critical Strike Chance"),
            new("Killing Edge", "newincreasedcritical", "25% increased Attack Critical Strike Chance", "+12% to Attack Critical Strike Multiplier"),
            new("Mane of Blades", "bladebarrier", "Gain {Mane of Blades}", "+15% to Attack Critical Strike Multiplier", "25% more Attack Damage", "10% more Attack Speed", "3% increased Attack Speed per Blade", "+5 Blades, 10% more Attack Damage\nGrants Level 21 Assassin's Mark Skill"),
        ]),
        (Companions.BulwarkTortoise, "Bulwark Tortoise", "_14", "Unbroken Shell",
        [
            new("Armour", "ArmourNode", "10% increased Armour"), new("Armour", "ArmourNode", "10% increased Armour"),
            new("Stone Scales", "KeystoneArmourMaster", "20% increased Armour", "5% increased maximum Life"),
            new("Energy Shield", "EnergyShieldNode", "6% increased maximum Energy Shield"), new("Energy Shield", "EnergyShieldNode", "6% increased maximum Energy Shield"),
            new("Tidal Ward", "EnergisedFortress", "12% increased maximum Energy Shield", "10% faster start of Energy Shield Recharge"),
            new("Elemental Resistances", "ElementalResistance2", "+4% to all Elemental Resistances"), new("Elemental Resistances", "ElementalResistance2", "+4% to all Elemental Resistances"),
            new("Weathered Storms", "MaximumElementalResistances2", "+8% to all Elemental Resistances", "20% chance to Avoid Elemental Ailments"),
            new("Unbroken Shell", "ManaandSpellBlock", "Gain {Unbroken Shell}", "+12% to all Elemental Resistances", "20% more maximum Energy Shield", "30% increased Global Defences", "Physical Damage Reduction raised to 12%", "10% less Damage taken\nGrants Level 21 Determination Skill"),
        ]),
    ];

    // What each buff does, by the levels that change it.
    static readonly (string Name, string Title, string Text, string Small)[] Words =
    [
        ("word_box", "Withering", "While you have this buff, you inflict 15 additional stacks when you inflict Withered", "(Withered applies 6% increased Chaos Damage Taken, and can be inflicted up to 15 times, or 20 at level 6)"),
        ("word_box6", "Withering", "While you have this buff, you inflict 20 additional stacks when you inflict Withered", "(Withered applies 6% increased Chaos Damage Taken, and can be inflicted up to 20 times)"),
        .. new[] { ("", 10, 2), ("5", 10, 3), ("6", 15, 3) }.Select(l => ("word_box" + l.Item1 + "_13", "Mane of Blades", $"Gain a Blade when you deal a Critical Strike with an Attack, up to a maximum of {l.Item2} Blades",
            $"(Each Blade grants {l.Item3}% increased Attack Speed and 10% increased Attack Critical Strike Chance for 4 seconds)")),
        .. new[] { ("", 8), ("5", 12), ("6", 12) }.Select(l => ("word_box" + l.Item1 + "_14", "Unbroken Shell", $"{l.Item2}% additional Physical Damage Reduction\n+2% to all maximum Elemental Resistances",
            "(Additional Physical Damage Reduction is added to the reduction from Armour, up to a total of 90%)")),
    ];

    static bool Named(int k) => k % 3 == 2;

    // ---- reading

    readonly Dictionary<string, Func<Pix>> _recipes = [];
    Dictionary<string, Pix> _made = [];
    readonly Dictionary<string, Pix> _parts = [];
    readonly Queue<string> _wanted = new();
    readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, (string Sheet, int X, int Y, int W, int H)> _places = [];
    GameFont _plain = null!, _caps = null!;
    Task? _work;
    bool _indexed, _listed;
    float _wait;
    int _tries;

    public bool Ready { get; private set; }
    /// <summary>What went wrong, once.</summary>
    public string? Problem { get; private set; }

    /// <summary>Pixels in a unit of the 1920 x 1080 page, for the pictures that are ready.</summary>
    public float Scale { get; private set; } = 4 / 3f;
    /// <summary>Goes up whenever the pictures were made anew, for a screen of another size.</summary>
    public int Version { get; private set; }

    Dictionary<string, Pix> _next = [];
    float _paintScale = 4 / 3f, _changed;
    bool _done;

    public GameArt() { Recipes(); ShopRecipes(); PetsRecipes(); CardRecipes(); }

    /// <summary>Whether the picture is made here and not a file of the mod.</summary>
    public bool Owns(string name) => _recipes.ContainsKey(name);

    /// <summary>The pixels of a picture. The largest ones are kept only until they are on the graphics card.</summary>
    public (int Width, int Height, byte[] Rgba)? Take(string name)
    {
        if (!Ready || !_made.TryGetValue(name, out Pix? pix)) return null;
        if (name is "pact_bg" or "shop_back" or "shop_frame" || name.StartsWith("shop_scene")) _made.Remove(name);
        return (pix.Width, pix.Height, pix.Straight());
    }

    /// <summary>One step a frame until everything is there: the index, then the sheets it names, icons and fonts, then the painting.</summary>
    public void Step(float seconds, float scale, Func<string, byte[]?> read)
    {
        if (scale <= 0 || Problem is not null) return; // no screen yet
        scale = Math.Clamp(scale, 0.75f, 2);
        if (_done)
        {
            // Another screen size that stays for a while: everything once more.
            _changed = MathF.Abs(scale - Scale) > 0.002f ? _changed + seconds : 0;
            if (_changed < 1.5f) return;
            (_done, _listed, _changed) = (false, false, 0);
        }
        if (_work is { IsCompleted: false } || (_wait -= seconds) > 0) return;
        if (_work?.Exception is { } error) { Problem = error.GetBaseException().Message; _work = null; _files.Clear(); return; }
        if (!_indexed)
        {
            if (read(Index) is not { } index) { if (++_tries == 60) Problem = "the game does not hand out " + Index; _wait = 1; return; } // not yet, right after the start
            _work = Task.Run(() => FindSprites(index));
            _indexed = true;
            return;
        }
        if (!_listed)
        {
            _listed = true; _paintScale = scale;
            foreach (string file in _places.Values.Select(p => p.Sheet).Concat(Paths.SelectMany(p => p.Path).Select(IconFile)).Concat(Whole.Values).Append(Fonts + "Fontin-Regular.ttf").Append(Fonts + "Fontin-SmallCaps.ttf").Distinct(StringComparer.OrdinalIgnoreCase)) _wanted.Enqueue(file);
        }
        if (_wanted.TryDequeue(out string? next))
        {
            if (read(next) is not { } bytes) { Problem = "the game has no file " + next; _files.Clear(); return; }
            _files[next] = bytes;
            if (_wanted.Count == 0) _work = Task.Run(Paint);
            return;
        }
        _work = null;
        (_made, _next, Scale) = (_next, [], _paintScale);
        Paintings = _nextPaintings;
        Ready = _done = true; Version++;
    }

    /// <summary>Waits for a painting under way, before the mod is unloaded.</summary>
    public void Stop() { try { _work?.Wait(5000); } catch (AggregateException) { } }

    static string IconFile(Passive p) => p.Icon.Split('/') is [var folder, var name] ? $"{Icons}{folder}/4K/{name}.dds" : $"{Icons}4K/{p.Icon}.dds";

    void FindSprites(byte[] index)
    {
        Dictionary<string, string> names = Sprites.ToDictionary(s => s.Value, s => s.Key, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, (string, int, int, int, int)> found = [];
        foreach (ReadOnlySpan<char> line in Encoding.Unicode.GetString(index).AsSpan().EnumerateLines())
        {
            int from = line.IndexOf('"') + 1, to = line[from..].IndexOf('"');
            if (from == 0 || to < 0 || !names.TryGetValue(line.Slice(from, to).ToString(), out string? name)) continue;
            string[] rest = line[(from + to + 1)..].ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (rest.Length != 5) continue;
            int[] at = [.. rest[1..].Select(int.Parse)];
            found[name] = (rest[0].Trim('"'), at[0], at[1], at[2] - at[0] + 1, at[3] - at[1] + 1); // the last pixel is part of the picture
        }
        if (Sprites.Keys.FirstOrDefault(s => !found.ContainsKey(s)) is { } missing) throw new InvalidDataException("the game has no picture " + Sprites[missing]);
        _places = found;
    }

    void Paint()
    {
        (_plain, _caps) = (new(_files[Fonts + "Fontin-Regular.ttf"]), new(_files[Fonts + "Fontin-SmallCaps.ttf"]));
        foreach ((string name, (string sheet, int x, int y, int w, int h)) in _places) _parts[name] = GameDds.Read(_files[sheet], x, y, w, h);
        foreach (Passive p in Paths.SelectMany(p => p.Path)) _parts.TryAdd(p.Icon, GameDds.Read(_files[IconFile(p)]));
        foreach ((string name, string file) in Whole) _parts[name] = Scenes.TryGetValue(name, out var cut) ? GameDds.Read(_files[file], cut.X, cut.Y, cut.W, cut.H) : GameDds.Read(_files[file]);
        PaintPets();
        _files.Clear();
        Parallel.ForEach(_recipes, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, r => { Pix made = r.Value(); lock (_next) _next[r.Key] = made; });
        _parts.Clear();
        _cards = [];
    }

    // ---- the recipes

    const uint Black = 0x000000FF, Clear = 0, Cream = 0xD8C9A8FF, Gold = 0xF0AE4AFF, Head = 0xE8B75CFF, Pale = 0xCDBF9FFF, Dim = 0xA99A7CFF, Blue = 0x8888FFFF, Grey = 0x7D745FFF;

    void Make(string name, float w, float h, Action<GameCanvas> paint, float x = 0, float y = 0) => _recipes[name] = () => { GameCanvas c = new(MathF.Min(_paintScale, 4096 / MathF.Max(w, h)), w, h, x, y); paint(c); return c.Pix; };
    void Sprite(string name, string part, float w, float bright = 1) => Make(name, w, w, c =>
    {
        Pix p = _parts[part]; float k = w / Math.Max(p.Width, p.Height);
        c.Image(p, (w - p.Width * k) / 2, (w - p.Height * k) / 2, p.Width * k, p.Height * k, bright: bright);
    });

    /// <summary>One letter for the mod's own writing. The game's font lacks most Polish letters, so they are put together from a letter and a mark that it has.</summary>
    void Letter(GameCanvas c, char letter, float x, float y)
    {
        const float size = 22;
        int at = "ąćęłńśżźĄĆĘŁŃŚŻŹ".IndexOf(letter);
        char bare = at < 0 ? letter : "acelnszzACELNSZZ"[at];
        c.Text(_plain, size, bare.ToString(), x, y, 30, 0xFFFFFFFF);
        if (at < 0) return;
        float wide = _plain.Width(bare) * size;
        if (bare is 'l' or 'L') { float middle = bare == 'l' ? wide / 2 : wide * 0.3f; c.Slash(x + middle - 3.6f, y + 16.4f, x + middle + 3.6f, y + 12.2f, 1.6f, 0xFFFFFFFF); return; }
        if (char.ToLowerInvariant(bare) is 'a' or 'e')
        {
            float tail = x + wide * (bare == 'e' ? 0.66f : 0.9f), foot = y + 21.4f; // a small hook under the letter
            (float X, float Y)[] hook = [(tail, foot), (tail - 1.5f, foot + 1.3f), (tail - 2, foot + 2.8f), (tail - 1.2f, foot + 4), (tail + 0.6f, foot + 4)];
            for (int i = 1; i < hook.Length; i++) c.Slash(hook[i - 1].X, hook[i - 1].Y, hook[i].X, hook[i].Y, 1.4f, 0xFFFFFFFF);
            return;
        }
        string mark = char.ToLowerInvariant(letter) == 'ż' ? "\u02D9" : "\u00B4";
        c.Text(_plain, size, mark, x + (wide - _plain.Width(mark) * size) / 2, y - (char.IsUpper(bare) ? 4.5f : 0), 30, 0xFFFFFFFF);
    }

    void Button(string name, float w, float h, string text, float size, float line)
    {
        Make(name, w, h, c => Button(c, 0, 0, w, h, text, size, line, false)); Make(name + "_hover", w, h, c => Button(c, 0, 0, w, h, text, size, line, true));
    }

    void Button(GameCanvas c, float x, float y, float w, float h, string text, float size, float line, bool over)
    {
        string look = over ? "ButtonHover" : "ButtonNormal";
        Pix l = _parts[look + "Left"], m = _parts[look + "Middle"], r = _parts[look + "Right"];
        float lw = l.Width * h / l.Height, rw = r.Width * h / r.Height, side = h >= 58 ? 26 : 23;
        c.Image(m, x + side, y, w - 2 * side, h); c.Image(r, x + w - rw, y, rw, h); c.Image(l, x, y, lw, h);
        c.Text(_caps, size, text, x, y, line, over ? 0xFFFFFFFF : 0xE8CF9DFF, w, middle: true);
    }

    static void Box(GameCanvas c, float w, float h)
    {
        c.Rect(0, 0, w, h, 0x0A0706E0, 0x0A0706EA);
        c.Frame(0, 0, w, h, 1, 7, 0x3A2C18FF); c.Frame(0, 0, w, h, 1, 6, 0x0D0906C0); c.Frame(0, 0, w, h, 0, 1, 0x7D6236FF);
    }

    static void Tip(GameCanvas c, float w, float h) { c.Rect(0, 0, w, h, 0x070504F4); c.Frame(0, 0, w, h, 1, 5, 0x0B0806FF); c.Frame(0, 0, w, h, 0, 1, 0x8A6B39FF); }

    /// <summary>Text that goes on in new rows where it would leave its width.</summary>
    static float Rows(GameCanvas c, GameFont font, float size, string text, float x, float y, float high, uint rgba, float width, params (float, float)[] shadows)
    {
        foreach (string part in text.Split('\n'))
        {
            string line = "";
            foreach (string word in part.Split(' '))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && font.Width(longer) * size > width) { c.Text(font, size, line, x, y, high, rgba, shadows: shadows); y += high; line = word; } else line = longer;
            }
            c.Text(font, size, line, x, y, high, rgba, shadows: shadows); y += high;
        }
        return y;
    }

    void Under(GameCanvas c, float size, string text, float x, float y, float high, uint rgba, float thick)
    {
        float end = c.Text(_plain, size, text, x, y, high, rgba), line = y + (high - (_plain.Ascent + _plain.Descent) * size) / 2 + _plain.Ascent * size;
        c.Rect(x, line + 4, end - x, thick, rgba);
    }

    // The board's places, as in PactPage.cs.
    const float X = 1005, Y = 540, Inner = 290, Outer = 430, Ends = 96, CodicilAway = 592, SlotsAway = 136, Turn = MathF.PI / 180;
    static readonly float[] ArmAt = [150, -90, 30];
    static readonly (float Angle, float Away)[] Nodes = [(16, Inner), (33.6f, Inner), (51.2f, Inner), (68.8f, Inner), (86.4f, Inner), (104, Inner), (90, Outer), (75, Outer), (60, Outer), (32, Outer)];
    static (float X, float Y) At(int arm, float angle, float away) => (X + away * MathF.Cos((ArmAt[arm] + angle) * Turn), Y + away * MathF.Sin((ArmAt[arm] + angle) * Turn));
    static (float X, float Y) Codicil(int arm) => At(arm, 32, CodicilAway);
    static (float X, float Y) SlotOf(int arm, float half) { (float x, float y) = Codicil(arm); float t = (ArmAt[arm] + 32 - 86 + 21.5f * half) * Turn; return (x + SlotsAway * MathF.Cos(t), y + SlotsAway * MathF.Sin(t)); }

    /// <summary>The way to a passive: straight outwards, round a corner and on along the circle, or only along it.</summary>
    static (float X, float Y)[] Way(int arm, int k)
    {
        (float a1, float r1) = Nodes[k]; (float a0, float r0) = k > 0 ? Nodes[k - 1] : (0, Ends);
        List<(float X, float Y)> way = [];
        void Arc(float from, float to) { int n = (int)MathF.Ceiling(MathF.Abs(to - from) * Turn * r1 / 2); for (int i = 0; i <= n; i++) way.Add(At(arm, from + (to - from) * i / n, r1)); }
        if (r0 == r1) { Arc(a0, a1); return [.. way]; }
        float turn = a0 + Math.Sign(a1 - a0) * 34 / r1 / Turn;
        (float X, float Y) p = At(arm, a0, r1 - 34), m = At(arm, a0, r1), e = At(arm, turn, r1);
        way.Add(At(arm, a0, r0));
        for (int i = 0; i < 24; i++) { float t = i / 24f, u = 1 - t; way.Add((u * u * p.X + 2 * u * t * m.X + t * t * e.X, u * u * p.Y + 2 * u * t * m.Y + t * t * e.Y)); }
        Arc(turn, a1);
        return [.. way];
    }

    static float Grid(float v) => MathF.Floor(v / 3) * 3; // PactPage.cs and SealMenu.cs place the lines on this grid

    void Path(string name, (float X, float Y)[] way, string line)
    {
        float x = Grid(way.Min(p => p.X) - 20), y = Grid(way.Min(p => p.Y) - 20);
        Make(name, Grid(way.Max(p => p.X) + 23) - x, Grid(way.Max(p => p.Y) + 23) - y, c => c.Line(_parts[line], way, 24), x, y);
    }

    void Recipes()
    {
        Make("pact_bg", 2760, 1620, Board, -420, -270);
        Make("pact_shade", 480, 270, c => c.Glow(240, 135, (105, Clear), (282.5f, 0x000000DD)));
        for (int a = 0; a < 3; a++)
        {
            for (int k = 0; k < 10; k++) Path($"pact_l{a}_{k}", Way(a, k), "LineActive");
            (float X, float Y) middle = Codicil(a);
            Path("seal_l" + a, [At(a, 32, Outer), middle], "LineActive");
            for (int j = 0; j < 9; j++) { Path($"seal_w{a}_{j}", [middle, SlotOf(a, j)], "LineNormal"); Path($"seal_a{a}_{j}", [middle, SlotOf(a, j)], "LineActive"); }
        }
        foreach ((string kind, string frame, float w, string last) in ((string, string, float, string)[])[("s", "AscendancyFrameSmall", 51, "Allocated"), ("g", "NotableFrame", 74, "Active"), ("m", "KeystoneFrame", 126, "Active")])
            foreach ((int i, string look) in ((int, string)[])[(0, "Normal"), (1, "CanAllocate"), (2, last)]) Sprite($"pact_{kind}{i}", frame + look, w);
        Sprite("pact_ring", "AscendancyFrameLargeNormal", 120); Sprite("pact_ring_on", "AscendancyFrameLargeAllocated", 120);
        Sprite("pact_glow", "AllocatedGlow", 150); Sprite("pact_burst", "CanAllocateGlow", 150); Sprite("pact_emblem", "StartNodeBackgroundInactive", 84, 1.5f);
        foreach ((string name, string part) in ((string, string)[])[("pact_fold", "Fold"), ("pact_fold_hover", "FoldHover"), ("pact_unfold", "Unfold"), ("pact_unfold_hover", "UnfoldHover")]) _recipes[name] = () => _parts[part];
        Make("pact_plus", 60, 60, c => c.Text(_caps, 58, "+", 0, 0, 54, 0x8B6C3CFF, 60, middle: true));
        foreach (bool over in (bool[])[false, true]) Make("pact_word" + (over ? "_hover" : ""), 150, 36, c => c.Text(_caps, 25, "Pact Page", 0, 0, 34, over ? 0xFFFFFFFF : 0xE8CF9DFF, 150, end: true, shadows: (1, 3)));
        Make("pact_title", 300, 66, c => c.Text(_caps, 42, "Pact Page", 0, 0, 64, 0xFBE9BDFF, shadows: [(0, 14), (2, 4)]));
        Make("pact_hint", 330, 108, c => Rows(c, _plain, 18, "Test build: points are not saved, and only the Withering Drake's bonuses work. Right-click a passive to place a Pact Seal there.", 0, 0, 24, Dim, 330));
        Button("pact_return", 135, 60, "Back", 25, 58); Button("pact_auto", 186, 60, "Auto Allocate", 21, 58); Button("pact_reset", 186, 60, "Reset", 21, 58); Button("seal_remove", 186, 52, "Remove", 21, 50);
        for (int d = 0; d <= 30; d++) { string count = d.ToString(); Make("pact_d" + d, 60, 36, c => c.Text(_caps, 30, count, 0, 0, 34, 0xFFF1CFFF, 60, middle: true, shadows: (1, 3))); }
        Make("pact_side", 378, 210, c =>
        {
            Box(c, 378, 210);
            c.Image(_parts["PointsBackground"], 15, 19, 350, 51);
            c.Text(_caps, 25, "Pact Points", 41, 19, 50, 0xFFE7AEFF, shadows: (1, 3));
            foreach ((string text, int most, float y) in ((string, int, float)[])[("Passives", 27, 91), ("Main Buff", 3, 139)])
            {
                c.Text(_caps, 23, text, 27, y, 42, Pale); c.Text(_caps, 23, "/ " + most, 27, y, 42, Pale, 324, end: true);
                c.Rect(27, y + 41, 324, 1, 0x33281AFF);
            }
        });
        Make("pact_empty", 378, 186, c =>
        {
            Box(c, 378, 186);
            c.Text(_caps, 27, "No Battle Pet", 25, 19, 34, Head); c.Rect(25, 58, 328, 1, 0x4A3A22FF);
            Rows(c, _plain, 20, "Choose a battle pet in one of the three places. Its path of passives opens here.", 25, 75, 28, Pale, 328);
        });
        foreach ((int i, string text, uint rgba) in ((int, string, uint)[])[(0, "Click to allocate", 0xC9B98FFF), (1, "Click to take back this point and those after it", Dim), (2, "Not enough Pact Points", 0xD2553CFF)])
            Make("pact_state" + i, 420, 30, c => c.Text(_plain, 18, text, 0, 0, 27, rgba, 420, middle: true));
        Make("pact_choose", 240, 45, c => { Tip(c, 240, 45); c.Text(_plain, 20, "Choose a battle pet", 0, 1, 42, Cream, 240, middle: true); });
        Make("seal_rule", 340, 13, c => c.Image(_parts["PassivePopupSeparator"], 0, 0, 340, 13));
        Make("seal_text", 640, 240, c => { for (int i = 1; i < 95; i++) c.Text(_caps, 27, ((char)(32 + i)).ToString(), i % 16 * 40 + 4, i / 16 * 40 + 2, 36, 0xFFFFFFFF); });
        Make("plan_text", 576, 272, c =>
        {
            foreach ((int i, char letter) in PetShopTestClientMod.Alphabet.Index()) if (i > 0) Letter(c, letter, i % 16 * 36 + 4, i / 16 * 34 + 2);
        });
        for (int level = 1; level <= Companions.MaxLevel; level++)
        {
            string number = level.ToString();
            Make("pets_lv" + level, 42, 42, c => { c.Disc(21, 21, 21, 0, 0.1f, 0xB98A3EFF, 0xB98A3EFF); c.Disc(21, 21, 19, 6, 0.1f, 0x352612FF, 0x070503FF); c.Disc(21, 21, 17, 6, 0.1f, 0x3A2A14FF, 0x0A0705FF); c.Text(_caps, 25, number, 0, 2, 37, 0xFFE7AEFF, 42, middle: true); });
        }
        foreach ((int pet, string name, string end, string word, Passive[] path) in Paths)
        {
            for (int k = 0; k < path.Length; k++)
            {
                Passive p = path[k];
                float w = k == 9 ? 81 : Named(k) ? 50 : 39;
                Make($"pact_i{k}{end}", w, w, c => c.Image(_parts[p.Icon], 0, 0, w, w, round: true));
                if (k == 9) { Make("pact_t9" + end, 510, 315, c => Main(c, p, word, true)); Make("pact_t9_off" + end, 510, 315, c => Main(c, p, word, false)); }
                else { float h = 135 + 27 * p.Lines.Length; Make($"pact_t{k}{end}", 420, h, c => Small(c, p, h)); }
            }
            Make("pact_p" + pet, 384, 804, c => Panel(c, name, path, false, end.Length > 0)); Make($"pact_p{pet}_on", 384, 804, c => Panel(c, name, path, true, end.Length > 0));
            foreach (bool over in (bool[])[false, true])
            {
                uint colour = over ? 0x9FF5EAFF : 0x2BB5A8FF; string look = over ? "_hover" : "";
                Make("word_big" + look + end, end.Length == 0 ? 150 : 200, 36, c => Under(c, 22, word, 0, 0, 30, colour, 1.5f));
                Make("word_small" + look + end, end.Length == 0 ? 120 : 160, 30, c => Under(c, 17.5f, word, 0, 0, 27, colour, 1.5f));
            }
        }
        foreach ((string name, string title, string text, string small) in Words) Make(name, 480, 198, c =>
        {
            c.Rect(0, 0, 480, 198, 0x070504F6); c.Frame(0, 0, 480, 198, 0, 1, 0x8A6B39FF);
            c.Text(_caps, 29, title, 24, 14, 36, Head); c.Rect(24, 57, 432, 1, 0x4A3A22FF);
            Rows(c, _plain, 20, text, 24, 68, 26, Blue, 436); Rows(c, _plain, 17, small, 24, 128, 23, Dim, 436);
        });
    }

    void Board(GameCanvas c)
    {
        c.Tile(_parts["Background1"], (int)(420 * c.K), (int)(270 * c.K));
        c.Glow(X, Y, (80, 0x6A4A2238), (377, 0x3A28141C), (620, Clear));
        foreach ((float r, float a) in ((float, float)[])[(Inner, 0.5f), (Outer, 0.42f)]) { c.Ring(X, Y, r, 5, Black, a); c.Ring(X, Y, r - 3.2f, 1.2f, 0x5A4628FF, a); c.Ring(X, Y, r + 3.2f, 1.2f, 0x5A4628FF, a); }
        void Centre(string part, (float X, float Y) p, float w, float alpha = 1) => c.Image(_parts[part], p.X - w / 2, p.Y - w / 2, w, w, alpha);
        for (int a = 0; a < 3; a++) Centre("GroupBackgroundMediumAlt", At(a, 32, Outer), 222, 0.9f);
        Centre("StartNodeBackgroundInactive", (X, Y), 339);
        for (int a = 0; a < 3; a++) { (float x, float y) = Codicil(a); Piece([At(a, 32, Outer), (x, y)]); c.Disc(x, y, 36, 10, 3, 0x1E1710FF, 0x050403FF); }
        for (int a = 0; a < 3; a++)
        {
            for (int k = 0; k < 10; k++) Piece(Way(a, k));
            foreach ((int k, (float angle, float away)) in Nodes.Index()) { (float x, float y) = At(a, angle, away); float w = k == 9 ? 50.4f : 20.4f; c.Disc(x, y, w, w * 0.3f, 2, 0x1E1710FF, 0x070504FF); }
            (float mx, float my) = At(a, 0, Ends); c.Disc(mx, my, 52, 14, 4, 0x1E1710FF, 0x050403FF);
        }
        // Painted beside the board first: a line touches only a small part of it.
        void Piece((float X, float Y)[] way)
        {
            float x = Grid(way.Min(p => p.X) - 20), y = Grid(way.Min(p => p.Y) - 20), w = Grid(way.Max(p => p.X) + 23) - x, h = Grid(way.Max(p => p.Y) + 23) - y;
            GameCanvas piece = new(c.K, w, h, x, y); piece.Line(_parts["LineNormal"], way, 24);
            c.Image(piece.Pix, x, y, w, h);
        }
    }

    void Small(GameCanvas c, Passive p, float h)
    {
        Tip(c, 420, h);
        c.Text(_caps, 27, p.Name, 0, 11, 38, Gold, 420, middle: true); c.Text(_plain, 18, "Passive", 0, 49, 20, Dim, 420, middle: true);
        c.Image(_parts["PassivePopupSeparator"], 28.5f, 73, 363, 13);
        for (int i = 0; i < p.Lines.Length; i++) c.Text(_plain, 20, p.Lines[i], 0, 90 + 27 * i, 27, Blue, 420, middle: true);
    }

    void Main(GameCanvas c, Passive p, string word, bool on)
    {
        Tip(c, 510, 315);
        c.Text(_caps, 27, p.Name, 0, 11, 38, Gold, 510, middle: true); c.Text(_plain, 18, "Main Buff", 0, 49, 20, Dim, 510, middle: true);
        float y = 81; int level = 1;
        foreach (string line in p.Lines)
        {
            c.Text(_caps, 20, "Level " + level++, 31, y, 27, on ? 0xC9A35CFF : 0x8D8169FF);
            foreach (string part in line.Split('\n')) { Buff(c, part, word, 20, 109, y, 27, on ? Blue : Grey, on ? 0x2BB5A8FFu : 0x5D7F78FFu); y += 27; }
        }
    }

    /// <summary>A line in which the name of the pet's buff stands out; without a colour for it, its place stays empty for the mod to draw it there.</summary>
    void Buff(GameCanvas c, string line, string word, float size, float x, float y, float high, uint rgba, uint? own)
    {
        int at = line.IndexOf('{');
        if (at < 0) { c.Text(_plain, size, line, x, y, high, rgba); return; }
        c.Text(_plain, size, line[..at], x, y, high, rgba);
        if (own is { } colour) Under(c, size, word, x + _plain.Width(line[..at]) * size, y, high, colour, 1);
    }

    void Panel(GameCanvas c, string name, Passive[] path, bool on, bool narrow)
    {
        Box(c, 384, 804);
        c.Text(_caps, 33, name, 25, 17, 44, Gold); c.Text(_plain, 20, "Legendary Battle Pet", 25, 63, 28, Pale); c.Rect(25, 102, 334, 1, 0x4A3A22FF);
        uint text = on ? Blue : Grey, head = on ? Gold : 0x8D8169FF, number = on ? 0xC9A35CFF : 0x8D8169FF;
        float y = 115, size = narrow ? 17.5f : 19;
        for (int k = 0; k < path.Length; k++)
        {
            Passive p = path[k];
            if (k < 9 && !Named(k)) { c.Text(_plain, size, p.Lines[0], 25, y, 27, text); y += 30; continue; }
            c.Text(_caps, 22, p.Name, 25, y, 30, head);
            float row = y + 30; int i = 1;
            foreach (string line in p.Lines)
            {
                if (k == 9) c.Text(_caps, 19, i++.ToString(), 25, row, 27, number);
                foreach (string part in line.Split('\n')) { Buff(c, part, "", k == 9 ? 17.5f : size, k == 9 ? 45 : 25, row, 27, text, null); row += 27; }
            }
            y += 93;
        }
    }
}
