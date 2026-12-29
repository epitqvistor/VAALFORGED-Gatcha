using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The Pact Seals on the Pact Page: the wax in the places of the passives, the Codicils behind the main buffs with their slots, the menu that
/// a right click opens, and an item's text. The server half decides everything; this shows what it last said and sends wishes.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float CodicilAway = 592, SlotAway = 136, MenuW = 372, TipW = 404, CellStep = 82, WellY = 248;
    const int CellsInRow = 4, MostRows = 4, Lesser = 1, Greater = 2, CodicilKind = 3, Mythic = 4, Drake = 5, Lion = 6, Flame = 7;
    const uint Blue = 0xFF8888, Red = 0x3C55D2, Pale = 0x7C9AA9; // blue, green, red
    static readonly uint[] TitleColour = [0xC8C8C8, 0xFF8888, 0x77FFFF, 0x357BE0, 0xB4D6E3, 0x69C4F0]; // normal, magic, rare, unique; the last two are a Codicil's and a Mythic Seal's
    static readonly float[] WaxSize = [0, 58, 82, 104, 86, 58, 82, 86], WaxPicture = [0, 76, 106, 134, 110, 76, 106, 110];

    static readonly string[][] PassiveNames =
    [
        ["Chaos Damage", "Chaos Damage", "Black Scales", "Damage over Time", "Damage over Time", "Rotting Breath", "Chaos Resistance", "Chaos Resistance", "Shed and Reform"],
        ["Attack Damage", "Attack Damage", "Tempered Steel", "Attack Speed", "Attack Speed", "Relentless Claws", "Attack Critical Strike", "Attack Critical Strike", "Killing Edge"],
        ["Armour", "Armour", "Stone Scales", "Energy Shield", "Energy Shield", "Tidal Ward", "Elemental Resistances", "Elemental Resistances", "Weathered Storms"],
    ];
    static readonly string[] Uses =
    [
        "", "Place on a small passive of the Pact Page. It replaces that passive.", "Place on a notable passive of the Pact Page. It replaces that passive.",
        "Place in the Codicil Slot beside a Battle Pet's Main Buff. Its slots do not count towards your Seal limits.",
        "Place on a notable passive of the Pact Page. It replaces that passive.",
        "Place on a small passive of the Pact Page. It replaces that passive. At most two Seals with the same modifier fit on the page.",
        "Place on a notable passive of the Pact Page. It replaces that passive. At most two Seals with the same modifier fit on the page.",
        "Place on a notable passive of the Pact Page. It replaces that passive.",
    ];

    /// <summary>How far each letter of seal_text.png (the game's small capitals, from the space to ~) moves the next one, at 27 units.</summary>
    static readonly float[] CapsWidths =
    [
        7.69f, 6.60f, 10.57f, 19.00f, 12.35f, 21.54f, 17.60f, 6.26f, 8.90f, 8.90f, 10.85f, 12.71f, 5.39f, 8.15f, 5.39f, 7.84f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 13.20f, 6.96f, 6.96f, 9.95f, 12.96f, 9.95f, 9.93f,
        24.35f, 15.93f, 15.00f, 16.44f, 18.27f, 13.50f, 12.81f, 17.44f, 20.38f, 8.61f, 8.48f, 15.68f, 12.71f, 24.30f, 20.41f, 18.35f, 14.92f, 18.43f, 16.06f, 12.96f, 14.59f, 19.05f, 16.88f, 25.05f, 14.23f, 14.03f, 15.28f, 6.68f, 9.61f, 6.71f, 16.84f, 12.14f,
        9.12f, 14.07f, 13.43f, 14.59f, 16.22f, 12.04f, 11.36f, 15.82f, 18.22f, 8.25f, 8.53f, 14.15f, 11.47f, 22.11f, 18.54f, 16.47f, 13.25f, 16.44f, 14.44f, 11.01f, 12.63f, 16.76f, 14.79f, 21.88f, 12.58f, 11.76f, 13.35f, 8.98f, 2.15f, 8.98f, 14.23f,
    ];
    const float CapsSize = 27, CapsCell = 40, CapsW = 640, CapsH = 240;

    SealsState? _seals;                                          // null until the server half has answered in this area
    readonly SealItem?[] _placed = new SealItem?[SealsState.Places];
    readonly float[] _stamped = [.. Enumerable.Repeat(-9f, SealsState.Places)]; // when the Seal of a place was pressed on, for its movement
    int _sealPlace = -1, _sealRow;                               // the place whose menu is open, and the first row of Seals it shows
    float _sealWait;                                             // seconds left to wait for the answer to a wish
    string _sealNote = "";
    Box _menuBox;

    // ---- what the server half says

    void OnSeals(SealsState state)
    {
        if (state.Items is null || state.Greater is not { Length: Arms } || state.Lesser is not { Length: Arms }
            || state.Items.Any(i => i is not { Kind: >= Lesser and <= Flame, Rarity: >= 0 and <= 3, Name: not null, Base: not null, Lines: not null })) return;
        bool first = _seals is null, pressed = false, left = false;
        _seals = state;
        _sealWait = 0;
        _sealNote = state.Refused ?? "";
        for (int place = 0; place < _placed.Length; place++)
        {
            SealItem? now = Array.Find(state.Items, i => i.Place == place), before = _placed[place];
            _placed[place] = now;
            if (first || now?.Id == before?.Id) continue;
            if (now is null) left = true; else { pressed = true; _stamped[place] = _time; }
        }
        if (_place == Place.Pact && (pressed || left)) PactSound(pressed ? "notable" : "back", pressed ? 0.7f : 0.5f);
        if (_sealPlace >= 0 && KindAt(_sealPlace) == 0) _sealPlace = -1;
    }

    /// <summary>A small passive takes Drake Seals, too, a notable one Mythic and Lion Seals.</summary>
    static bool Fits(int kind, int place) => kind == place || (kind, place) is (Drake, Lesser) or (Mythic or Flame or Lion, Greater);

    /// <summary>The number in the names of its pictures: a Drake Seal has the wax of the Lesser Drake Seal.</summary>
    static int WaxOf(SealItem seal) => seal.Kind == Drake ? Lesser : seal.Kind;

    /// <summary>How many of the same one must work before it gives anything.</summary>
    static int SetOf(int kind) => kind is Mythic or Flame ? 3 : 2;

    void ForgetSeals() { _seals = null; _sealPlace = -1; _sealWait = 0; Array.Clear(_placed); }

    void AskSeals()
    {
        if (_context is { } context && context.Net.IsHandshakeComplete) Send(context, new SealsAsk());
    }

    void Wish<T>(T wish) where T : class
    {
        if (_context is not { } context || _sealWait > 0) return;
        _sealWait = 3; _sealNote = "";
        Send(context, wish);
    }

    /// <summary>What goes there: 1 a Lesser Seal, 2 a Greater one, 3 a Codicil, 0 nothing, because no Codicil adds that slot.</summary>
    int KindAt(int place)
    {
        if (place < SealsState.Codicils) return SealsState.Notable(place % SealsState.Passives) ? Greater : Lesser;
        if (place < SealsState.OwnSlots) return CodicilKind;
        int arm = ArmOf(place), slot = (place - SealsState.OwnSlots) % SealsState.SlotsEach;
        return _seals is not { } s ? 0 : slot < s.Greater[arm] ? Greater : slot < s.Greater[arm] + s.Lesser[arm] ? Lesser : 0;
    }

    static int ArmOf(int place) => place < SealsState.Codicils ? place / SealsState.Passives : place < SealsState.OwnSlots ? place - SealsState.Codicils : (place - SealsState.OwnSlots) / SealsState.SlotsEach;

    /// <summary>Why a Seal in this place gives nothing now; empty when it works.</summary>
    string Idle(int place)
    {
        int pet = PetOf(ArmOf(place));
        return pet < 0 ? "Inactive: no Battle Pet in this place"
            : place < SealsState.Codicils ? _pact[pet] > place % SealsState.Passives ? "" : "Inactive: this passive is not allocated"
            : _pact[pet] >= Nodes.Length ? "" : "Inactive: the Main Buff is not allocated";
    }

    // ---- the menu

    void OpenSealMenu(int place)
    {
        if (KindAt(place) == 0) return;
        _sealPlace = place; _sealRow = 0; _sealNote = "";
        PactSound("open", 0.25f);
        AskSeals();
    }

    string SealTitle(int place)
    {
        if (place >= SealsState.OwnSlots) return KindAt(place) == Greater ? "Greater Seal Slot" : "Lesser Seal Slot";
        if (place >= SealsState.Codicils) return "Codicil Slot";
        int passive = place % SealsState.Passives, names = PetOf(ArmOf(place)) - Companions.WitheringDrake;
        return names >= 0 && names < PassiveNames.Length ? PassiveNames[names][passive] : SealsState.Notable(passive) ? "Notable Passive" : "Small Passive";
    }

    /// <summary>Where a place lies on the board, and how large it is.</summary>
    ((float X, float Y) At, float Size) SpotOf(int place)
    {
        int arm = ArmOf(place);
        if (place < SealsState.Codicils) { int k = place % SealsState.Passives; return (At(arm, Nodes[k].Angle, Nodes[k].Away), FrameOf(k)); }
        if (place < SealsState.OwnSlots) return (At(arm, Nodes[^1].Angle, CodicilAway), 104);
        return (SlotAt(arm, HalfStep(arm, (place - SealsState.OwnSlots) % SealsState.SlotsEach)), KindAt(place) == Greater ? 74 : 51);
    }

    /// <summary>A Codicil's slots stand 43 degrees apart, evenly to both sides of the way out; counted in half steps from the first of five.</summary>
    int HalfStep(int arm, int slot) => SealsState.SlotsEach - (_seals is { } s ? s.Greater[arm] + s.Lesser[arm] : 0) + 2 * slot;

    static (float X, float Y) SlotAt(int arm, int halfStep)
    {
        (float x, float y) = At(arm, Nodes[^1].Angle, CodicilAway);
        (float sin, float cos) = MathF.SinCos((ArmAt[arm] + Nodes[^1].Angle - 86 + 21.5f * halfStep) * MathF.PI / 180);
        return (x + SlotAway * cos, y + SlotAway * sin);
    }

    /// <summary>The open menu, over everything else. Whatever a click hits here, it does not reach the board.</summary>
    Action DrawSealMenu(Fit fit, OverlayCanvasInput mouse, float sx, float sy)
    {
        int place = _sealPlace, kind = KindAt(place);
        if (_sealWait > 0 && (_sealWait -= _frame) <= 0) { _sealWait = 0; _sealNote = "The server did not answer. Try again."; }
        SealItem? there = _placed[place];
        SealItem[] fitting = _seals is { } known ? [.. known.Items.Where(i => i.Place < 0 && Fits(i.Kind, kind))] : [];
        int rows = Math.Max(1, (fitting.Length + CellsInRow - 1) / CellsInRow), shown = Math.Min(rows, MostRows);
        if (mouse.Wheel != 0) _sealRow -= Math.Sign(mouse.Wheel);
        _sealRow = Math.Clamp(_sealRow, 0, rows - shown);

        ((float px, float py), float size) = SpotOf(place);
        float high = WellY + CellStep * shown + 56, away = size / 2 + 16, x = px + _pan.X + away, y = py + _pan.Y - high / 2;
        if (x + MenuW > ArtWidth - 20) x = px + _pan.X - away - MenuW;
        x = Math.Clamp(x, 20, ArtWidth - 20 - MenuW); y = Math.Clamp(y, 20, ArtHeight - 20 - high);
        _menuBox = new(x, y, MenuW, high);
        bool free = _seals is { Free: true } && _sealWait <= 0;
        SealItem? read = null;
        Action click = _menuBox.Has(sx, sy) ? static () => { } : () => _sealPlace = -1;

        Slice(fit, "seal_box", _menuBox);
        Caps(fit, SealTitle(place), x + 24, y + 12, Gold, most: MenuW - 48);
        Rule(y + 58);
        Box well = new(x + 24, y + 74, 104, 104);
        bool overWell = mouse.IsHovered && well.Has(sx, sy);
        fit.Image(Picture("seal_well"), well.X, well.Y, well.W, well.H, 1);
        fit.Image(Picture("seal_well_on"), well.X, well.Y, well.W, well.H, there is null ? 0 : Lit(new Box(place, -30, 0, 0), overWell));
        if (there is null)
        {
            fit.Image(Picture("pact_plus"), well.X + 22, well.Y + 22, 60, 60, 0.75f);
            float line = y + 76;
            foreach (string text in Wrap(kind == CodicilKind ? "Place a Codicil here. It adds Seal Slots around it." : place >= SealsState.OwnSlots ? "Place a Pact Seal here. It works with the Main Buff."
                : "Place a Pact Seal here. It replaces this passive.", 206, 19)) { Write(fit, text, x + 144, line, Pale, size: 19); line += 26; }
        }
        else
        {
            fit.Image(Picture("seal_r" + WaxOf(there)), well.X - 3, well.Y - 3, 110, 110, 1);
            if (overWell) read = there;
            float line = y + 71;
            float letters = 20;
            while (letters > 14 && Wrap(there.Name, 206, letters).Count > 2) letters--;
            foreach (string text in Wrap(there.Name, 206, letters)) { Write(fit, text, x + 144, line, ColourOf(there), size: letters); line += 26; }
            Box remove = new(x + 142, y + 127, 186, 52);
            bool over = free && mouse.IsHovered && remove.Has(sx, sy);
            if (over) click = () => Wish(new SealTake(place));
            uint grey = free ? 0xFFFFFFu : 0x808080u;
            fit.Image(Picture("seal_remove"), remove.X, remove.Y, remove.W, remove.H, 1, grey);
            fit.Image(Picture("seal_remove_hover"), remove.X, remove.Y, remove.W, remove.H, Lit(new Box(-31, -31, 0, 0), over));
        }

        Caps(fit, kind == CodicilKind ? "Your Codicils" : kind == Greater ? "Your Greater Seals" : "Your Lesser Seals", x + 24, y + 194, Gold, 24);
        if (place < SealsState.Codicils)
        {
            string count = $"{_placed.Take(SealsState.Codicils).Count(i => i is not null && Fits(i.Kind, kind))} / {(kind == Greater ? SealsState.MostGreater : SealsState.MostLesser)} placed";
            Write(fit, count, x + MenuW - 24 - WidthOf(count, 18), y + 199, Pale, size: 18);
        }
        Rule(y + 234);
        for (int i = 0; i < shown * CellsInRow; i++)
        {
            int at = _sealRow * CellsInRow + i;
            SealItem? seal = at < fitting.Length ? fitting[at] : null;
            Box cell = new(x + 24 + CellStep * (i % CellsInRow), y + WellY + CellStep * (i / CellsInRow), 76, 76);
            bool over = seal is not null && mouse.IsHovered && cell.Has(sx, sy);
            fit.Image(Picture("seal_cell"), cell.X, cell.Y, cell.W, cell.H, 1);
            fit.Image(Picture("seal_cell_on"), cell.X, cell.Y, cell.W, cell.H, Lit(new Box(i, -32, 0, 0), over));
            if (seal is null) continue;
            fit.Image(Picture("seal_r" + WaxOf(seal)), cell.X - 3, cell.Y - 3, 82, 82, 1, seal.Known && _seals is { Free: true } ? 0xFFFFFF : 0x808080u);
            if (!over) continue;
            read = seal;
            if (free) click = () => Wish(new SealPut(place, seal.Id));
        }
        // One line of help, or why the last wish was refused.
        (string note, uint colour) = _seals is not { } state ? ("Waiting for the server.", Pale) : _sealNote.Length > 0 ? (_sealNote, Red)
            : !state.Free ? ("Seals change only in a town or in your hideout.", Red)
            : fitting.Length == 0 ? (kind == CodicilKind ? "There is no Codicil in your inventory." : kind == Greater ? "There is no Greater Seal in your inventory." : "There is no Lesser Seal in your inventory.", Pale)
            : ($"Click a {(kind == CodicilKind ? "Codicil" : "Seal")} to {(there is null ? "place it" : "swap it in")}.{(rows > shown ? " Scroll to see more." : "")}", Pale);
        float below = y + WellY + CellStep * shown;
        foreach (string text in Wrap(note, MenuW - 48, 17).Take(2)) { Write(fit, text, x + 24, below, colour, size: 17); below += 22; }

        if (read is not null) DrawSealTip(fit, read, x + MenuW + 12, x - 12, sy, read.Place >= 0 ? Idle(read.Place) : "", "");
        return click;

        void Rule(float at) => fit.Image(Picture("pets_veil"), x + 24, at, MenuW - 48, 1, 1, 0x223A4A);
    }

    // ---- an item's text

    static int LookOf(SealItem seal) => !seal.Known ? seal.Rarity : seal.Kind == CodicilKind ? 4 : seal.Kind is Mythic or Flame ? 5 : seal.Rarity;

    static uint ColourOf(SealItem seal) => TitleColour[LookOf(seal)];

    /// <summary>The item as the game shows one, right of <paramref name="right"/>, or where that is off the screen, left of <paramref name="left"/>.</summary>
    void DrawSealTip(Fit fit, SealItem seal, float right, float left, float middle, string idle, string help)
    {
        float x = 0, high = Lines(0, false);
        x = right + TipW > ArtWidth - 20 ? Math.Max(20, left - TipW) : right;
        float y = Math.Clamp(middle - high / 2, 20, Math.Max(20, ArtHeight - 20 - high));
        Slice(fit, "seal_tip", new(x, y, TipW, high));
        Lines(y, true);

        // Goes through the text twice: first for its height, then to draw it.
        float Lines(float y, bool draw)
        {
            float top = y, centre = x + TipW / 2;
            bool two = seal.Base.Length > 0;
            float head = two ? 84 : 52;
            if (draw)
            {
                fit.Image(Picture("seal_h" + LookOf(seal)), x + 1, y + 1, TipW - 2, head, 1);
                Caps(fit, seal.Name, centre, y + 8, ColourOf(seal), most: TipW - 24, centred: true);
                if (two) Caps(fit, seal.Base, centre, y + 40, ColourOf(seal), most: TipW - 24, centred: true);
            }
            y += head + 8;
            if (seal.Limit > 0) Property("Limited to: ", seal.Limit);
            Property("Item Level: ", seal.Level);
            Rule();
            if (!seal.Known) Put("Unidentified", Red);
            else if (seal.Kind is Greater or Mythic or Flame)
            {
                int working = _placed.Where((s, at) => s is not null && s.Kind == seal.Kind && s.Name == seal.Name && Idle(at).Length == 0).Count(), set = SetOf(seal.Kind);
                Put($"Sealed: {Math.Min(working, set)}/{set}", working >= set ? 0xFFFFFF : Pale);
                Rule();
            }
            foreach (string line in seal.Lines) Put(line, Blue);
            if (seal.Known && seal.Lines.Length == 0) Put("No modifiers", Pale);
            Rule();
            Put(seal.Limit > 0 ? "Place on a notable passive of the Pact Page. It replaces that passive. Only one Seal with Maximum Charges fits on the page." : Uses[seal.Kind], Pale, 18, 24);
            if (idle.Length > 0) { y += 6; Put(idle, Red, 18, 24); }
            if (help.Length > 0) { y += 6; Put(help, Cream, 18, 24); }
            return y + 14 - top;

            void Property(string text, int value)
            {
                string number = value.ToString();
                float from = centre - (WidthOf(text, 20) + WidthOf(number, 20)) / 2;
                if (draw) { Write(fit, text, from, y, Pale, size: 20); Write(fit, number, from + WidthOf(text, 20), y, 0xFFFFFF, size: 20); }
                y += 27;
            }
            void Rule() { if (draw) fit.Image(Picture("seal_rule"), centre - 170, y + 7, 340, 13, 1); y += 27; }
            void Put(string text, uint colour, float size = 20, float step = 27)
            {
                while (size > 18 && WidthOf(text, size) is > TipW - 32 and < (TipW - 32) * 1.12f) size -= 0.5f; // a little smaller rather than one word on its own
                foreach (string line in Wrap(text, TipW - 32, size)) { if (draw) Write(fit, line, centre - WidthOf(line, size) / 2, y, colour, size: size); y += step; }
            }
        }
    }

    /// <summary>A title and a few words for a place without a Seal.</summary>
    void DrawPlaceTip(Fit fit, int place, float right, float left, float middle)
    {
        const float w = 360;
        string text = place >= SealsState.OwnSlots ? "Click to place a Pact Seal. It does not count towards your Seal limits." : place >= SealsState.Codicils ? "Click to place a Codicil. It adds Seal Slots around it."
            : "Choose a Battle Pet to use this passive. Right-click to place a Pact Seal.";
        List<string> lines = Wrap(text, w - 40, 19);
        float high = 62 + 26 * lines.Count, x = right + w > ArtWidth - 20 ? left - w : right, y = Math.Clamp(middle - high / 2, 20, ArtHeight - 20 - high);
        Slice(fit, "seal_tip", new(x, y, w, high));
        Caps(fit, SealTitle(place), x + w / 2, y + 6, Gold, centred: true);
        for (int i = 0; i < lines.Count; i++) Write(fit, lines[i], x + (w - WidthOf(lines[i], 19)) / 2, y + 46 + 26 * i, Pale, size: 19);
    }

    // ---- the board

    /// <summary>A Seal in its place: pressed on when it is new, glowing while it works, dark while it does not.</summary>
    void DrawWax(Fit fit, SealItem seal, int place, (float X, float Y) at, float on, float hover)
    {
        float since = _time - _stamped[place], land = Math.Clamp(since / 0.2f, 0, 1), wax = WaxSize[seal.Kind], size = WaxPicture[seal.Kind] * (1 + 0.5f * (1 - land) * (1 - land));
        void Centre(string name, float s, float alpha, uint rgb = 0xFFFFFF) => fit.Image(Picture(name), at.X - s / 2, at.Y - s / 2, s, s, alpha, rgb);
        Centre("pact_glow", wax * 1.75f, land * (0.42f * on + 0.30f * hover + 0.05f * on * MathF.Sin(_time * 1.7f + place)));
        uint grey = (uint)(0x6C + 0x93 * Math.Max(on, 0.5f * hover));
        Centre("seal_k" + WaxOf(seal), size, 0.25f + 0.75f * land, grey << 16 | grey << 8 | grey);
        float flash = (since - 0.17f) / 0.6f;
        if (flash is > 0 and < 1) Centre("pact_burst", wax * (1.1f + 1.1f * MathF.Sqrt(flash)), 0.7f * (1 - flash) * (1 - flash));
    }

    // ---- three Mythic Seals

    readonly bool[] _crowned = new bool[2];                      // three of the Stolen Crown work, three of the Threefold Flame do
    readonly float[] _crownedAt = [-9, -9];
    bool _crownQuiet;                                            // the page was just opened: what already works makes no show
    /// <summary>The light between the three (the body of the thread, its haze, its brightest part): old gold for the Crown; garnet, emerald and sapphire, one for each stretch, for the Flame.</summary>
    static readonly (uint Thread, uint Haze, uint Bright)[] CrownLight = [(0x9CE4FF, 0x58B4F0, 0xD0F0FF)],
        FlameLight = [(0x7C8CF0, 0x3040C8, 0xC8D0FF), (0x98DCA0, 0x489850, 0xD8F8DC), (0xF0B88C, 0xC07038, 0xFFE8D4)];

    /// <summary>Joins three working Mythic Seals: a thread of old gold runs from one to the next when the third begins to work, and then
    /// stays, with a few sparks on their way along it.</summary>
    void DrawCrown(Fit fit)
    {
        DrawOath(fit, 0, Mythic, CrownLight);
        DrawOath(fit, 1, Flame, FlameLight);
        if (_seals is not null) _crownQuiet = false;
    }

    void DrawOath(Fit fit, int which, int kind, (uint Thread, uint Haze, uint Bright)[] lights)
    {
        int[] places = [.. Enumerable.Range(0, SealsState.Places).Where(p => _placed[p]?.Kind == kind && Idle(p).Length == 0
            && _reach[ArmOf(p)] >= (p < SealsState.Codicils ? p % SealsState.Passives + 1 : Nodes.Length))];
        bool whole = places.Length >= 3;
        if (whole && !_crowned[which])
        {
            _crownedAt[which] = _crownQuiet ? -9 : _time;
            if (!_crownQuiet) PactSound("mythic", 0.8f);
        }
        _crowned[which] = whole;
        if (!whole) return;

        (float X, float Y)[] at = [.. places.Take(3).Select(p => SpotOf(p).At).OrderBy(p => MathF.Atan2(p.Y - PactY, p.X - PactX))];
        float since = _time - _crownedAt[which], calm = Math.Clamp((since - 2) / 1.5f, 0, 1); // bright while it is new
        void Dot((float X, float Y) p, float size, float alpha, uint rgb) => fit.Image(Picture("pact_glow"), p.X - size / 2, p.Y - size / 2, size, size, alpha, rgb);
        for (int i = 0; i < 3; i++)
        {
            (float X, float Y) a = at[i], b = at[(i + 1) % 3], bend = ((a.X + b.X) * 0.275f + PactX * 0.45f, (a.Y + b.Y) * 0.275f + PactY * 0.45f);
            (float X, float Y) On(float t) => ((1 - t) * (1 - t) * a.X + 2 * t * (1 - t) * bend.X + t * t * b.X, (1 - t) * (1 - t) * a.Y + 2 * t * (1 - t) * bend.Y + t * t * b.Y);
            var (thread, haze, bright) = lights[i % lights.Length];
            float come = Math.Clamp((since - 0.15f) / 0.5f - i, 0, 1), length = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
            int steps = Math.Clamp((int)(length / 2.6f), 12, 260);
            for (int s = 1; s < steps * come; s++)
            {
                float t = s / (float)steps, breath = 0.8f + 0.2f * MathF.Sin(t * 11 - _time * 1.3f + i * 2);
                Dot(On(t), 13, (0.62f - 0.20f * calm) * breath, thread);
                if (s % 6 == 0) Dot(On(t), 46, (0.24f - 0.13f * calm) * breath, haze);
            }
            if (come is > 0 and < 1) { Dot(On(come), 70, 0.9f, haze); Dot(On(come), 24, 1, bright); }
            if (come < 1) continue;
            for (int n = 0; n < 2; n++)
                for (int tail = 0; tail < 14; tail++)
                {
                    float t = (_time * 0.11f + n * 0.5f + i * 0.17f) % 1 - tail * 3 / length;
                    if (t > 0) Dot(On(t), 17 - 0.9f * tail, 0.5f * (1 - tail / 14f) * Math.Clamp(Math.Min(t, 1 - t) * 8, 0, 1), thread);
                }
            float flash = (since - 0.65f - 0.5f * i) / 0.9f; // the light has reached this Seal
            if (flash is > 0 and < 1)
            {
                float size = 150 + 260 * MathF.Sqrt(flash);
                Dot(b, size, (1 - flash) * (1 - flash), haze);
                Dot(b, size * 0.45f, (1 - flash) * (1 - flash), bright);
            }
        }
        foreach ((float X, float Y) p in at) Dot(p, 210, (0.62f + 0.09f * MathF.Sin(_time * 1.5f + p.X)) * Math.Clamp(since, 0, 1), CrownLight[0].Haze);
    }

    /// <summary>The Codicil Slot of one arm and what lies round it; the place under the mouse, or -1.</summary>
    int DrawCodicil(Fit fit, int arm, bool on, Func<(float X, float Y), float, bool> near)
    {
        int over = -1, place = SealsState.Codicils + arm;
        (float X, float Y) middle = At(arm, Nodes[^1].Angle, CodicilAway);
        void Centre(string name, (float X, float Y) p, float s, float alpha, uint rgb = 0xFFFFFF) => fit.Image(Picture(name), p.X - s / 2, p.Y - s / 2, s, s, alpha, rgb);
        // The pictures of the lines were cut out on a grid of three units, as src/pact.html does it.
        void Line(string name, (float X, float Y) from, (float X, float Y) to, float alpha = 1)
        {
            float x = Grid(Math.Min(from.X, to.X) - 20), y = Grid(Math.Min(from.Y, to.Y) - 20);
            fit.Image(Picture(name), x, y, Grid(Math.Max(from.X, to.X) + 23) - x, Grid(Math.Max(from.Y, to.Y) + 23) - y, alpha);
        }
        static float Grid(float v) => MathF.Floor(v / 3) * 3;

        SealItem? codicil = _placed[place];
        float lit = Lit(new Box(arm, -33, 0, 0), codicil is not null && on);
        Line("seal_l" + arm, At(arm, Nodes[^1].Angle, Nodes[^1].Away), middle, lit);
        if (codicil is not null && _seals is { } seals)
        {
            int count = Math.Min(SealsState.SlotsEach, seals.Greater[arm] + seals.Lesser[arm]);
            if (count > 1)
            {
                (float x0, float y0, float x1, float y1) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
                for (int j = HalfStep(arm, 0); j <= HalfStep(arm, count - 1); j++)
                {
                    (float x, float y) = SlotAt(arm, j);
                    (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
                }
                Line($"seal_c{arm}_{count}", (x0, y0), (x1, y1));
            }
            for (int i = 0; i < count; i++)
            {
                int j = HalfStep(arm, i);
                bool filled = _placed[SealsState.OwnSlots + arm * SealsState.SlotsEach + i] is not null;
                Line($"seal_w{arm}_{j}", middle, SlotAt(arm, j));
                Line($"seal_a{arm}_{j}", middle, SlotAt(arm, j), Lit(new Box(arm, -34, i, 0), filled && on));
            }
            for (int i = 0; i < count; i++)
            {
                int slot = SealsState.OwnSlots + arm * SealsState.SlotsEach + i;
                (float X, float Y) p = SlotAt(arm, HalfStep(arm, i));
                bool great = KindAt(slot) == Greater, here = near(p, great ? 42 : 31);
                if (here) over = slot;
                float hover = Lit(new Box(arm, -35, i, 0), here);
                if (_placed[slot] is { } seal) { DrawWax(fit, seal, slot, p, Lit(new Box(arm, -36, i, 0), on), hover); continue; }
                Centre("seal_hole", p, great ? 52 : 42, 1);
                Centre(great ? "pact_g0" : "pact_s0", p, great ? 74 : 51, 1);
                Centre("pact_plus", p, great ? 40 : 32, 0.65f + 0.35f * hover);
                Centre("pact_glow", p, great ? 120 : 90, 0.35f * hover);
            }
        }
        bool inside = near(middle, 52);
        if (inside) over = place;
        float lift = Lit(new Box(arm, -37, 0, 0), inside);
        if (codicil is not null) DrawWax(fit, codicil, place, middle, lit, lift);
        else
        {
            Centre("pact_glow", middle, 150, 0.30f * lift);
            uint grey = (uint)(0x90 + 0x6F * lift);
            Centre("pact_ring", middle, 84, 1, grey << 16 | grey << 8 | grey);
            Centre("pact_plus", middle, 46, 0.55f + 0.45f * lift);
        }
        return over;
    }

    // ---- boxes and letters

    /// <summary>A box of any size from a picture of 200 units: its corners stay as they are, what is between them is stretched. The outer 40 units are its shadow.</summary>
    void Slice(Fit fit, string name, Box box, float alpha = 1, uint rgb = 0xFFFFFF)
    {
        OverlayTextureHandle picture = Picture(name);
        Span<float> x = [box.X - 40, box.X + 40, box.X + box.W - 40, box.X + box.W + 40], y = [box.Y - 40, box.Y + 40, box.Y + box.H - 40, box.Y + box.H + 40], cut = [0, 0.4f, 0.6f, 1];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            fit.Image(picture, x[i], y[j], x[i + 1] - x[i], y[j + 1] - y[j], alpha, rgb, cut[i], cut[j], cut[i + 1], cut[j + 1]);
    }

    /// <summary>A line in the game's small capitals; one that is too long for <paramref name="most"/> is drawn smaller.</summary>
    void Caps(Fit fit, string text, float x, float y, uint rgb, float size = CapsSize, float most = float.MaxValue, bool centred = false)
    {
        float width = 0;
        foreach (char c in text) width += Of(c);
        float k = Math.Min(size / CapsSize, most / Math.Max(1, width));
        y += (size / CapsSize - k) * CapsCell / 2;
        if (centred) x -= width * k / 2;
        OverlayTextureHandle letters = Picture("seal_text");
        foreach (char c in text)
        {
            int i = c is > ' ' and <= '~' ? c - ' ' : 0, column = i % LettersInRow, row = i / LettersInRow;
            if (i > 0) fit.Image(letters, x - 4 * k, y, CapsCell * k, CapsCell * k, 1, rgb, column * CapsCell / CapsW, row * CapsCell / CapsH, (column + 1) * CapsCell / CapsW, (row + 1) * CapsCell / CapsH);
            x += Of(c) * k;
        }
        static float Of(char c) => CapsWidths[c is > ' ' and <= '~' ? c - ' ' : 0];
    }

    static float WidthOf(string text, float size)
    {
        float width = 0;
        foreach (char c in text) width += LetterWidths[Math.Max(0, Alphabet.IndexOf(c))];
        return width * size / LetterSize;
    }

    static List<string> Wrap(string text, float width, float size)
    {
        List<string> lines = [];
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && WidthOf(longer, size) > width) { lines.Add(line); line = word; } else line = longer;
        }
        lines.Add(line);
        return lines;
    }
}
