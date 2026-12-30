namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The pages of the menu, as they were approved in the mockup.</summary>
internal sealed partial class DeviceScreen
{
    const uint Head = 0xECD9AE, Body = 0xCBBD9F, Soft = 0xA99C82, Dim = 0x8C8068, Blue = 0x8888FF, Bright = 0xF0E2BF, Blood = 0xD1604A;
    const float PanelX = 1340, PanelY = 112, InX = PanelX + 62, InW = 416;
    static readonly string[] Ordinal = ["First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh"];

    bool Over(float x, float y, float w, float h) => _at.X >= x && _at.X <= x + w && _at.Y >= y && _at.Y <= y + h;

    /// <summary>Whether this place was clicked; a click counts once.</summary>
    bool Pressed(bool live, float x, float y, float w, float h) { if (!live || !_click || !Over(x, y, w, h)) return false; _click = false; return true; }

    bool Button(Pen pen, bool live, string text, float x, float y, float w = 180, bool can = true, bool gold = false)
    {
        bool over = live && can && Over(x, y, w, 52);
        pen.Bar(over ? "buttonH" : "buttonN", x, y, w, 52, 29, can ? 0xFFFFFFu : 0x5A5A5A);
        pen.Text(text, x + w / 2, y + 25, 23, !can ? 0x6B604Cu : over ? 0xFFFFFFu : gold ? 0xF3DCA6u : 0xDCC79A, caps: true, place: 0);
        return can && Pressed(live, x, y, w, 52);
    }

    static void Gem(Pen pen, float x, float y, float size, bool full)
    {
        pen.Round("gem", x, y, size * 1.75f, size * 1.75f, 1, 0x97733A); pen.Round("gem", x, y, size * 1.4f, size * 1.4f, 1, full ? 0xF0B04Cu : 0x120D08);
    }

    /// <summary>The meter with its notches, round a middle.</summary>
    static void Meter(Pen pen, float x, float y, int full, int of, float wide = 236)
    {
        pen.Bar("meter", x - wide / 2, y, wide, 36, 22);
        float each = (wide - 28 - (of - 1)) / of;
        for (int i = 0; i < full && i < of; i++) pen.Image("notch", x - wide / 2 + 14 + i * (each + 1), y + 9, each, 18, 1, 0xF0DCB8);
    }

    static string TiersOf(Face f) => f.Low == f.High ? $"Tier {f.Low} maps" : $"Tier {f.Low} to {f.High} maps";
    static string LevelOf(Face f) => f.Low == f.High ? $"area level {Realm.AreaLevel(f.Low)}" : $"area level {Realm.AreaLevel(f.Low)} to {Realm.AreaLevel(f.High)}";

    void DrawPages(Pen pen)
    {
        DeviceMenu menu = _menu!;
        bool live = _shown && !_asked && _open > .6f && _fresh < 0;
        if (_layer[(int)Stage.Tree] < 1 || _open < 1) { Backdrop(pen); Air(pen); }
        pen.Image("edge", 0, 0, 1920, 1080, 1, 0x020304);
        for (int i = 0; i < _layer.Length; i++)
        {
            if (_layer[i] <= 0) continue;
            Pen layer = pen.Fade(Ease(_layer[i]));
            bool on = live && (int)_stage == i && _layer[i] > .6f;
            switch ((Stage)i)
            {
                case Stage.World: if (menu.Face == Realm.Nightmares) Eighth(layer, on, menu); else World(layer, on, menu); Worn(layer, on, menu); break;
                case Stage.Faces: FacesPage(layer, on, menu); break;
                case Stage.Region: Region(layer, on, menu); break;
                case Stage.Map: Chosen(layer, on, menu); break;
                case Stage.Deck: DeckPage(layer, on, menu); break;
                case Stage.Threshold: ThresholdPage(layer, on, menu); break;
                case Stage.Tree: TreePage(layer, on, menu); break;
            }
        }
        Heading(pen, live, menu);
        if (_says > 0 && _stage is not (Stage.Map or Stage.Threshold) && !(_stage == Stage.World && menu.Face == Realm.Nightmares)) pen.Text(_word, 960, _stage == Stage.Tree ? 128 : 126, 21, Blood, place: 0, a: Math.Min(1, _says));
        if (_toasts > 0)
        {
            Pen note = pen.Fade(Math.Min(1, Math.Min(_toasts, 2.6f - _toasts) / .4f));
            note.Image("note", 460, 112, 1000, 147);
            note.Text(_toast, 960, 202, 33, 0xF0C98A, caps: true, place: 0);
        }
        NodeWords(pen.Fade(_layer[(int)Stage.Tree]));
        if (_fresh >= 0) Mythic(pen, menu);
    }

    // ---- the scenery

    void Backdrop(Pen pen)
    {
        float into = _dive / 1.15f, arrives = Math.Clamp((_dive - .33f) / .75f, 0, 1);
        if (arrives < 1)
        {
            Land land = Realm.Lands[_land];
            float zoom = 1 + 1.3f * Ease(into), x = land.X * (1 - zoom), y = land.Y * (1 - zoom);
            pen.Inside(_lands.Get("world"), x, y, 1920 * zoom, 1080 * zoom, 1);
            if (_broken > 0) pen.Inside(_lands.Get("b_world"), x, y, 1920 * zoom, 1080 * zoom, _broken);
            if (_eighth > 0) pen.Inside(_lands.Get("eighth"), 0, 0, 1920, 1080, _eighth);
            if (_lit > 0) { Land lit = Realm.Lands[_litLand]; pen.Inside(_lands.Get($"{(_menu!.Face == 6 ? "b_world" : "world")} lit {_litLand}"), lit.X - 430, lit.Y - 260, 860, 520, Ease(_lit)); }
        }
        if (arrives <= 0) return;
        float large = 1 + .16f * (1 - Ease((_dive - .33f) / 1.15f));
        (float cx, float cy, float z) = _camera;
        pen.Inside(_lands.Get(LandPicture(_land)), cx + (960 - 960 * large) * z, cy + (540 - 540 * large) * z, 1920 * z * large, 1080 * z * large, Ease(arrives));
    }

    readonly record struct Ember(float X, float Y, float Life, float Size, float Turn);
    readonly Ember[] _embers = new Ember[46];
    readonly Random _chance = new();
    float _airTime;

    static readonly (float X, float Y, float Wide)[] OfWorld = [(968, 560, 85), (1592, 700, 14)], OfSnow = [(1890, 230, 40)], OfAsh = [(1040, 300, 34)], OfVoid = [(690, 800, 380), (690, 560, 240)], OfMythic = [(960, 620, 330), (960, 760, 240)];

    void Air(Pen pen)
    {
        // Mist, two sheets of it that drift against each other.
        float near = _stage == Stage.Map ? .6f : 1;
        foreach ((float sx, float sy, float speed, float a) in ((float, float, float, float)[])[(3.4f, 1.9f, 11, .2f), (2.1f, 1.15f, -17, .13f)])
        {
            float w = 512 * sx, h = 512 * sy, x0 = _time * speed % w, y0 = _time * 3 % h;
            for (float y = y0 - h; y < 1080; y += h) for (float x = x0 > 0 ? x0 - w : x0; x < 1920; x += w) pen.Inside(Picture("mist"), x, y, w, h, a * near);
        }
        // Sparks rise from what burns: the crater, or the maps where the rarest cards lie.
        List<(float X, float Y, float Wide)> from = [];
        bool region = _dive > .85f;
        if (_fresh >= 0) from.AddRange(OfMythic);
        else if (region && _stage == Stage.Region)
        {
            for (int i = 0; i < Realm.PerLand; i++)
                if (Realm.CardOf(_menu!.Cards[_land * Realm.PerLand + i]) is { Rarity: > 1 } card)
                { Map map = Realm.Lands[_land].Maps[i]; for (int k = card.Rarity == 3 ? 3 : 1; k > 0; k--) from.Add((map.X, map.Y - 5, card.Rarity == 3 ? 72 : 46)); }
            if (from.Count == 0) from.AddRange(_land == 1 ? OfSnow : _land == 3 ? OfAsh : []);
        }
        else if (!region && _stage is Stage.World or Stage.Faces) from.AddRange(_eighth > .5f ? OfVoid : OfWorld);
        float dt = Math.Clamp(_time - _airTime, 0, .1f);
        _airTime = _time;
        int most = _fresh >= 0 || from.Count > 4 ? _embers.Length : Math.Min(_embers.Length, Math.Max(from.Count * 11, region ? 0 : 30));
        for (int i = 0; i < _embers.Length; i++)
        {
            Ember e = _embers[i];
            float life = e.Life + dt * (.1f + .02f * (i % 4));
            if (e.Size == 0 || life >= 1)
            {
                if (i >= most || from.Count == 0) { _embers[i] = default; continue; }
                var (sx, sy, wide) = from[i % from.Count];
                float angle = _chance.NextSingle() * MathF.Tau, away = MathF.Sqrt(_chance.NextSingle()) * wide;
                _embers[i] = e = new(sx + MathF.Cos(angle) * away, sy + MathF.Sin(angle) * away * .55f, e.Size == 0 ? _chance.NextSingle() : 0, .9f + _chance.NextSingle() * 1.5f, _chance.NextSingle() * 9);
                life = e.Life;
            }
            else _embers[i] = e with { Life = life };
            float x = e.X + 16 * MathF.Sin(life * 5 + e.Turn) + 26 * life, y = e.Y - life * (70 + 30 * (i % 5)), size = 3.4f * e.Size * (1 - .5f * life);
            uint colour = 0xFF0000 | (uint)(150 - 70 * life) << 8 | (uint)(60 - 40 * life);
            pen.Round("dot", x, y, size, size, MathF.Sin(life * MathF.PI) * .85f, colour);
        }
    }

    // ---- what stays on every page

    static readonly string[] Counted = ["None", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];

    void Heading(Pen pen, bool live, DeviceMenu menu)
    {
        (string title, string under) = _stage switch
        {
            Stage.World when menu.Face == Realm.Nightmares => (Realm.Faces[menu.Face].Name, $"{System.Numerics.BitOperations.PopCount((uint)menu.Keys.Night)} of {Thresholds.Night.Length} Nightmare Maps completed"),
            Stage.Tree => ("", ""),   // its own line holds more
            Stage.Threshold => ("The Threshold", Thresholds.All[_land].Of),
            Stage.World => ("The Riven Lands", $"{menu.Have.Count(h => h >= Realm.PerLand)} of 4 lands completed on this Face"),
            Stage.Faces => ("The Eight Faces", "How deep the maps go"),
            Stage.Deck => ("The Deck", $"{_deck.Length} of {Realm.DeckMost} cards chosen. {Counted[Math.Clamp(_rules.Dealt, 0, 9)]} {(_rules.Dealt == 1 ? "is" : "are")} dealt to each land"),
            Stage.Region => (Realm.Lands[_land].Name, "Choose a map"),
            _ => (_map == Realm.Road ? "The Riven Lands" : Realm.Lands[_land].Name, ""),
        };
        if (_stage == Stage.Tree) { if (Button(pen, live, "Back", 44, 8, 150)) Back(); return; }
        pen.Text(title, 960, 51, 42, Head, caps: true, place: 0);
        pen.Text(under, 960, 88, 20, Soft, place: 0);
        if (Button(pen, live, _stage == Stage.World ? "Close" : "Back", 44, 34)) Back();
    }

    void Tier(Pen pen, bool live)
    {
        Face face = Realm.Faces[_menu!.Face];
        foreach (int way in (int[])[-1, 1])
        {
            float x = way < 0 ? 46 : 298;
            bool can = way < 0 ? _tier > face.Low : _tier < face.High, over = live && can && Over(x, 994, 40, 50);
            pen.Image(over ? "arrowH" : "arrowN", x, 994, 40, 50, can ? 1 : .25f, turned: way < 0);
            if (can && Pressed(live, x, 994, 40, 50)) _tier += way;
        }
        pen.Text($"Tier {_tier} Map", 192, 1007, 25, Head, caps: true, place: 0);
        pen.Text($"area level {Realm.AreaLevel(_tier)}", 192, 1035, 20, Body, place: 0);
    }

    // ---- the four lands

    void World(Pen pen, bool live, DeviceMenu menu)
    {
        int under = -1;
        for (int i = 0; i < 4; i++)
        {
            Land land = Realm.Lands[i];
            float x = land.X - 195, y = land.Y - 71;
            bool over = live && Over(x, y, 390, 142), all = menu.Have[i] >= Realm.PerLand;
            if (over) under = i;
            pen.Round("disc", land.X, land.Y, 480, 196, .62f, 0x040506);
            pen.Text(land.Name, land.X, y + 37, 37, over ? 0xFFF3D0u : 0xE6D8B8, caps: true, place: 0);
            Meter(pen, land.X, y + 61, menu.Have[i], Realm.PerLand);
            pen.Text(land.Guardian + (all ? " is awake" : " stirs"), land.X, y + 111, 19, all ? 0xC98B4Bu : 0xB8AB90, place: 0);
            if (Set(i)) pen.Round(StonePicture(i, true), land.X, y + 148, 44, 44, 1, over ? 0xFFFFFFu : 0xD8D8D8);
            if (Pressed(live, x, y, 390, 142)) Enter(i);
        }
        if (under >= 0) _litLand = under;
        _lit = Toward(_lit, under >= 0 ? 1 : 0, .05f);
        if (menu.Road)
        {
            bool over = live && Over(736, 690, 460, 104);
            pen.Round("disc", 966, 742, 560, 150, .62f, 0x040506);
            pen.Text(Realm.RoadName, 966, 726, 34, over ? 0xFFD9A0u : 0xF2B56A, caps: true, place: 0);
            pen.Text("One long road, and a map's boss at its end", 966, 762, 19, 0xB8AB90, place: 0);
            if (Pressed(live, 736, 690, 460, 104)) Choose(Realm.Road);
        }
    }

    /// <summary>The Face that is worn, and the deck.</summary>
    void Worn(Pen pen, bool live, DeviceMenu menu)
    {
        bool face = live && Over(52, 926, 420, 120);
        pen.Round("disc", 113, 986, 92, 92, 1, 0); pen.Image(menu.Face == 6 ? "bearer_joined" : "bearer", 69, 942, 88, 88); pen.Image(face ? "ringH" : "ringN", 52, 926, 122, 120);
        pen.Text(Realm.Faces[menu.Face].Name, 192, 972, 29, face ? 0xFFF3D0u : Head, caps: true); pen.Text(TiersOf(Realm.Faces[menu.Face]), 192, 1003, 20, Soft);
        if (Pressed(live, 52, 926, 420, 120)) { _face = menu.Face; Go(Stage.Faces); }
        if (menu.Face != Realm.Nightmares && Button(pen, live, "The deck", 1694, 992)) OpenDeck();
        if (Button(pen, live, "The Eight Roads", 1694 - 14 - 226, 992, 226)) OpenTree();
    }

    // ---- the eight Faces

    void FacesPage(Pen pen, bool live, DeviceMenu menu)
    {
        pen.Fill(0, 0, 420, 1080, 0x030405, .55f); pen.Image("left", 420, 0, 340, 1080, .55f, 0x030405);
        for (int i = 0; i < Realm.Faces.Length; i++)
        {
            float d = i - 3.5f, y = 178 + i * 88, x = (i == _face ? 74 : 64) + d * d * 5;
            bool chosen = i == _face, over = live && !chosen && Over(x, y, 404, 71);
            if (chosen) pen.Bar("chosen", x, y, 446, 71, 60); else pen.Image("row", x, y, 404, 71, 1, over ? 0xFFFFFFu : 0xD0D0D0);
            if (!chosen) Gem(pen, x + 50.5f, y + 34.5f, 10, menu.Beaten[i]);
            pen.Text(Realm.Faces[i].Name, x + 78, y + 34, 25, chosen ? 0xEF8F4Cu : over ? 0xF3E2B6u : 0xA59778, caps: true);
            if (i == menu.Face) pen.Text("Current", x + (chosen ? 380 : 352), y + 35, 17, chosen ? 0xC99A6Cu : 0x8D8068, place: 1);
            if (Pressed(live, x, y, 404, 71)) _face = i;
        }
        Face face = Realm.Faces[_face];
        float at = Panel(pen, face.Name, $"{TiersOf(face)}, {LevelOf(face)}", face.Words);
        at = Title(pen, "What changes", at);
        int cards = Realm.Cards.Count(c => c.Face == _face && c.Rarity < 3), mythic = Realm.Cards.Count(c => c.Face == _face && c.Rarity == 3);
        List<string> changes = [];
        if (_face == 6) changes.Add("The lands break open");
        if (_face == 7) { changes.Add("The four lands are gone"); changes.Add("Only Nightmare Maps are left. Their fragments open the uber fights behind the Thresholds"); }
        if (cards > 0) changes.Add(cards == 1 ? "One more card for the deck" : $"{cards} more cards for the deck");
        if (mythic > 0) changes.Add(mythic == 1 ? "One more Mythic card can be dealt" : $"{mythic} more Mythic cards can be dealt");
        if (_face is > 0 and < 7) changes.Add("Cards grow stronger");
        foreach (string line in changes) at = pen.Wrapped(line, InX, at + 3, InW, 19, 25, Blue) + 3;
        at = Title(pen, _face == Realm.Nightmares ? "Nightmare Maps completed" : "Lands completed", at + 6);
        pen.Text(_face == Realm.Nightmares ? $"{System.Numerics.BitOperations.PopCount((uint)menu.Keys.Night)} of {Thresholds.Night.Length}" : _face == menu.Face ? $"{menu.Have.Count(h => h >= Realm.PerLand)} of 4" : menu.Beaten[_face] ? "All four" : "Not all yet", InX, at + 15, 20, Body);
        Rows(pen, face, at + 36);
        bool worn = _face == menu.Face, open = _face <= Realm.LastFace;
        if (Button(pen, live, worn ? "Current Face" : open ? "Choose this Face" : "Not open yet", InX, 832, InW, can: !worn && open, gold: true)) Ask("face", _face);
    }

    /// <summary>The panel at the right with a name, a line and some words; returns where the rest begins.</summary>
    static float Panel(Pen pen, string name, string line, string words)
    {
        pen.Round("soft", PanelX + 270, PanelY + 450, 760, 1100, .8f, 0);
        pen.Image("panel", PanelX, PanelY, 540, 870);
        pen.Text(name, InX, 226, 34, Head, caps: true);
        pen.Text(line, InX, 260, 20, Body);
        return Math.Max(pen.Wrapped(words, InX, 282, InW, 19, 25, 0xA4967B), 332) + 14;
    }

    static float Title(Pen pen, string text, float y) { y += 10; pen.Text(text, InX, y + 14, 22, 0xC9954A, caps: true); pen.Image("line", InX, y + 27, InW, 12); return y + 43; }

    static void Row(Pen pen, string what, string value, float y, uint colour = Bright) { pen.Text(what, InX, y + 15, 20, Body); pen.Text(value, InX + InW, y + 15, 20, colour, place: 1); }

    static float Rows(Pen pen, Face face, float y)
    {
        y = Title(pen, "In every map", y);
        Row(pen, "Item Quantity", $"+{face.Quantity}%", y); Row(pen, "Item Rarity", $"+{face.Rarity}%", y + 31); Row(pen, "Pack Size", $"+{face.Packs}%", y + 62);
        return y + 100;
    }

    // ---- a land

    void Region(Pen pen, bool live, DeviceMenu menu)
    {
        Land land = Realm.Lands[_land];
        (float cx, float cy, float z) = _camera;
        bool choosing = _stage == Stage.Map;
        int under = -1;
        for (int i = 0; i < Realm.PerLand; i++) { Map m = land.Maps[i]; if (live && Over(m.X - 52, m.Y - 84, 104, 158)) under = i; }
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < Realm.PerLand; i++)
        {
            Map map = land.Maps[i];
            int at = _land * Realm.PerLand + i;
            Card? card = Realm.CardOf(menu.Cards[at]);
            bool chosen = choosing && at == _map, over = i == under || chosen;
            float x = cx + map.X * z, y = cy + map.Y * z, show = choosing && !chosen ? .28f : 1;
            if (i == _fresh || x is < -80 or > 2000 || y is < -120 or > 1200) continue;
            if (choosing && !chosen && x < 420 && y > 880) continue;   // the tier stands there
            Pen node = pen.Fade(show);
            if (pass == 0)
            {
                if (card is not null) Glow(node, x, y - 5, card.Rarity);
                continue;
            }
            float turn = _turned < .7f ? MathF.Max(.03f, MathF.Abs(MathF.Cos(Ease(_turned / .7f) * MathF.PI))) : 1, grow = over ? 1.13f : 1;
            if (i == _hitMap && _hit < .8f) grow *= 1.5f - .5f * Ease(_hit / .8f);
            bool done = (menu.Done[_land] >> i & 1) != 0;
            float w = card?.Rarity switch { 2 => 137, 3 => 145, _ => 133 }, wide = w * grow * turn, high = w * 1.5385f * grow;
            node.Round("disc", x, y + 4, wide * .86f, high * .8f, .8f, 0);
            node.Round(card is null || Unseen(card, menu.Uses[at]) ? "plaque " + map.Area : "plaque " + card.Key, x, y - 5, wide, high, 1, over ? 0xFFFFFFu : card is null && done ? 0xA8A098u : 0xE4E4E4);
            if (card is not null && turn > .9f) for (int k = 0; k < _rules.UsesOf(card); k++) Gem(node, x + (k - (_rules.UsesOf(card) - 1) / 2f) * 16, y - 5 + 90 * grow, 9, k < menu.Uses[at]);
            uint colour = over ? 0xFFF1CDu : card?.Rarity switch { 0 => 0xB9B9FF, 1 => Light[1], 2 => 0xF5A066, 3 => 0xFFB896, _ => done ? 0x988C77u : 0xD9CCB0 };
            float name = y + (card is null ? 92 : 108) + (over ? 6 : 0), across = node.Wide(map.Name, 19) + 70;
            node.Image("strip", x - across / 2, name - 13, across, 27, .77f, 0x070605);
            node.Text(map.Name, x, name, 19, colour, place: 0);
            if (Pressed(live, map.X - 52, map.Y - 84, 104, 158)) Choose(at);
        }
        Guardian(pen.Fade(choosing ? .25f : 1), land, cx + land.FaceX * z, cy + land.FaceY * z, menu.Have[_land]);
        Gate(pen.Fade(choosing ? .25f : 1), live && !choosing, land, cx, cy, z);
        if (choosing) return;
        if (Button(pen, live, "The Eight Roads", 1920 - 44 - 226, 34, 226)) OpenTree();
        Tier(pen, live);
        int lying = Enumerable.Range(_land * Realm.PerLand, Realm.PerLand).Count(i => Realm.CardOf(menu.Cards[i]) is { Rarity: 3 });
        if (Button(pen, live, "Deal new cards", 1652, 992, 222, menu.Deals > 0 && lying < _rules.Dealt)) Ask("deal", _land);
        if (Button(pen, live, "The deck", 1454, 992)) OpenDeck();
        pen.Text(menu.Deals == 1 ? "1 deal ready" : $"{menu.Deals} deals ready", 1303, 970, 23, Head, caps: true, place: 0);
        Meter(pen, 1303, 986, menu.Steps, _rules.Every);
        pen.Text($"{menu.Steps} of {_rules.Every} maps to the next", 1303, 1035, 17, 0xB8AB90, place: 0);
    }

    int _hitMap;

    /// <summary>The light a card throws on the land round its map; the rarer the card, the farther and the less at rest.</summary>
    void Glow(Pen pen, float x, float y, int rarity)
    {
        float size = rarity switch { 0 => 230, 1 => 270, 2 => 320, _ => 430 }, pace = rarity switch { 0 => 0, 1 => 1.05f, 2 => 1.43f, _ => 1.96f };
        float alive = pace == 0 ? 1 : .78f + .14f * MathF.Sin(_time * pace + x) + .08f * MathF.Sin(_time * pace * 2.7f + y);
        (uint near, float a, uint far, float b) = rarity switch { 0 => (0x8088B8u, .26f, 0x3A4268u, .20f), 1 => (0xC8A860u, .32f, 0x6E5626u, .24f), 2 => (0xC8703Au, .42f, 0x6E3214u, .32f), _ => (0xC8432Au, .55f, 0x7A1A10u, .42f) };
        pen.Round("disc", x, y, size, size * .78f, b * alive, far);
        pen.Round("soft", x, y, size * .82f, size * .64f, a * alive, near);
        if (rarity >= 2) { float wide = rarity == 2 ? 250 : 430; pen.Round("ember", x, y, wide, wide, (rarity == 2 ? .22f : .5f) * alive); }
    }

    void Guardian(Pen pen, Land land, float x, float y, int have)
    {
        bool full = have >= Realm.PerLand;
        float top = y - 150;
        pen.Round("disc", x, top + 128, 262, 264, .75f, 0);
        pen.Image("guardian" + _land, x - 80, top + 44, 160, 165, 1, full ? 0xFFFFFFu : 0x887F78);
        pen.Image("keystone", x - 125, top, 250, 255, 1, full ? 0xFFFFFFu : 0x9A948C);
        pen.Text(land.Guardian, x, top + 273, 27, Head, caps: true, place: 0);
        if (!full) Meter(pen, x, top + 292, have, Realm.PerLand);
        pen.Text(full ? "Awake" : $"{have} of {Realm.PerLand} maps completed", x, top + (full ? 303 : 343), 20, full ? 0xC98B4Bu : Body, place: 0);
    }

    // ---- a map that was chosen

    void Chosen(Pen pen, bool live, DeviceMenu menu)
    {
        Face face = Realm.Faces[menu.Face];
        bool road = _map == Realm.Road;
        int land = road ? 0 : _map / Realm.PerLand;
        Card? card = road ? null : Realm.CardOf(menu.Cards[_map]);
        if (card is not null) {
            Pen at_ = pen.At(930 + 50 * (1 - Ease(_layer[(int)Stage.Map])), 205);
            float turn = _turned < .5f ? MathF.Max(.03f, MathF.Abs(MathF.Cos(Ease(_turned / .5f) * MathF.PI))) : 1;
            CardFace(turn < 1 ? at_.At(200 * (1 - turn), 0, turn) : at_, card, menu.Face, $"{menu.Uses[_map]} of {_rules.UsesOf(card)} use{(_rules.UsesOf(card) == 1 ? "" : "s")} left", turn < .98f ? 0 : 1, land, blind: Unseen(card, menu.Uses[_map]));
            // One More Look: once for each time cards are dealt to the land.
            if (_rules.Swap && card.Rarity < 3)
            {
                bool still = (menu.Swapped >> land & 1) == 0;
                if (Button(pen, live && !_asked, still ? "Exchange this card" : "Exchanged already", 980, 832, 300, can: still)) { _swaps = _map; Ask("swap", _map); }
            }
        }
        float at = Panel(pen, road ? Realm.RoadName : Realm.MapAt(_map).Name, $"Tier {_tier}, area level {Realm.AreaLevel(_tier)}", road ? "Seven stolen faces look down on it. Nothing leaves this road but forwards." : Realm.Lands[land].Words);
        at = Rows(pen, face, at);
        if (!road)
        {
            at = Title(pen, "For completing it", at - 6);
            Row(pen, Realm.Lands[land].Name, menu.Have[land] >= Realm.PerLand ? "All maps completed" : $"{menu.Have[land]} of {Realm.PerLand}, +1", at);
            Row(pen, "To the next deal", $"{menu.Steps} of {_rules.Every}, +{(card is { Rarity: 3 } && _rules.Mute ? 0 : card is null && menu.Bare < _rules.Plain ? 2 : 1)}", at + 29);
            Watchers(pen, live, menu, at + 58);
        }
        Refused(pen);
        if (Button(pen, live, Opens(menu), InX, 832, InW, can: !_asked && menu.Here, gold: true)) Ask("open", _map, _tier, c: Watching);
        Tier(pen, live);
    }

    /// <summary>A card of 400 x 608, from the pen's corner. Text cannot be drawn askew, so it waits until the card faces the player.</summary>
    int _swaps = -1;

    /// <summary>Dealt Face Down: a card is not shown until it was played once. A Mythic one is, for it comes with a page of its own.</summary>
    bool Unseen(Card card, int left) => _rules.Blind && card.Rarity < 3 && left == _rules.UsesOf(card);

    /// <summary><paramref name="land"/>: where it lies, or -1; a card may do more in one land than in another. <paramref name="blind"/>: it was dealt face down, and only its rarity can be told.</summary>
    void CardFace(Pen pen, Card card, int face, string small, float text = 1, int land = -1, bool blind = false)
    {
        uint colour = Light[card.Rarity];
        pen.Round("soft", 200, 324, 600, 820, .75f, 0);
        pen.Still(card.Rarity == 3 ? "card_hot" : "card", 0, 0, 400, 608);
        if (!blind) pen.Still("card " + card.Key, 26, 68, 348, 250);
        else { pen.Round("disc", 200, 193, 240, 240, .4f, colour); pen.Image("cube", 135, 128, 130, 130); pen.Image("keystone", 104, 96, 192, 195); }
        pen.Image("line", 44, 358, 312, 14);
        if (text <= 0) return;
        pen = pen.Fade(text);
        string name = blind ? "Face Down" : card.Name;
        float title = Math.Min(25, 25 * 322 / Math.Max(1, pen.Wide(name, 25, caps: true)));
        pen.Text(name, 200, 37, title, 0x0C0704, caps: true, place: 0, dark: .3f, under: 0xD8C8A8);
        pen.Text(Realm.Rarities[card.Rarity], 200, 341, 22, colour, caps: true, place: 0);
        string[] lines = [.. (blind ? (IEnumerable<string>)["You will see what this card is when you play it"] : card.LinesOn(face, land < 0 ? _rules.Effect[card.Rarity] : _rules.EffectOf(card.Rarity, land, _menu!.Last))).SelectMany(l => pen.Lines(l, 19, 324))];
        float y = 474 - (lines.Length * 26 + (small.Length > 0 ? 40 : 0)) / 2f;
        foreach (string line in lines) { pen.Text(line, 200, y + 13, 19, card.Rarity == 3 ? 0xA9A5FFu : Blue, place: 0); y += 26; }
        pen.Text(small, 200, y + 27, 18, 0xA4967B, place: 0);
    }

    // ---- the deck

    void OpenDeck()
    {
        _before = _stage;
        if (Realm.CardOf(_card) is null) _card = _deck[0];
        Go(Stage.Deck);
    }

    static readonly Card[] Common = [.. Realm.Cards.Where(c => c.Rarity < 3).OrderBy(c => c.Rarity).ThenBy(c => c.Face)], Rarest = [.. Realm.Cards.Where(c => c.Rarity == 3).OrderBy(c => c.Face)];

    void DeckPage(Pen pen, bool live, DeviceMenu menu)
    {
        pen.Fill(0, 0, 1920, 1080, 0x030405, .66f); pen.Fill(0, 0, 1290, 1080, 0x030405, .78f); pen.Image("left", 1290, 0, 260, 1080, .78f, 0x030405);
        float x = 58;
        for (int g = -1; g <= Realm.Groups.Length; g++)
        {
            bool rare = g == Realm.Groups.Length, on = g == _group;
            string name = g < 0 ? "All" : rare ? "Mythic" : Realm.Groups[g];
            if (rare) x += 22;
            float wide = pen.Wide(name, 24, caps: true);
            bool over = live && Over(x - 8, 122, wide + 16, 42);
            pen.Text(name, x, 140, 24, rare ? on || over ? 0xFF8A5Eu : 0xC4553C : on ? Head : over ? 0xF3E2B6u : 0x968970, caps: true);
            if (on) pen.Image("line", x, 157, wide, 9);
            if (Pressed(live, x - 8, 122, wide + 16, 42)) { bool was = _group == Realm.Groups.Length; _group = g; if (rare) _card = Rarest[0].Key; else if (was) _card = _deck[0]; }
            x += wide + 34;
        }
        bool big = _group == Realm.Groups.Length;
        Card[] cards = big ? Rarest : Common;
        for (int i = 0; i < cards.Length; i++)
        {
            Card card = cards[i];
            (int columns, float w, float h, float sx, float sy, float top) = big ? (7, 166f, 310f, 175f, 332f, 206f) : (9, 130f, 206f, 138f, 216f, 176f);
            float cx = 52 + i % columns * sx, cy = top + i / columns * sy;
            bool shut = card.Face > menu.Face, chosen = card.Key == _card, inside = _deck.Contains(card.Key), over = live && Over(cx, cy, w, h);
            if (over || chosen) cy -= 3;
            uint tint = shut ? over ? 0x6A6A6Au : 0x484848 : over ? 0xFFFFFFu : inside || big ? 0xE8E8E8u : 0xB8B8B8;
            Pen one = pen.Fade(big || _group < 0 || Realm.Groups[_group] == card.Group ? 1 : .16f);
            if (inside || chosen) one.Round("disc", cx + w / 2, cy + h / 2, w * 1.35f, h * 1.25f, .3f, chosen ? 0xF0B862u : 0xC98A3A);
            one.Image(big ? "card_small" : "card_tiny", cx, cy, w, h, 1, tint);
            if (big) one.Image("card small " + card.Key, cx + 14, cy + 34, 138, 172, 1, tint); else one.Image("card tiny " + card.Key, cx + 12, cy + 22, 106, 106, 1, tint);
            one.Image("strip", cx + 10, cy + 4, w - 20, big ? 25 : 16, shut ? .12f : .24f, Light[card.Rarity]);
            float size = big ? 20 : 17, step = big ? 25 : 20; string[] lines = [.. one.Lines(card.Name, size, w - 26)];
            for (int k = 0; k < lines.Length; k++) one.Text(lines[k], cx + w / 2, cy + (big ? 250 : 164) + (k - (lines.Length - 1) / 2f) * step, size, shut ? 0x6E675Bu : Light[card.Rarity], place: 0);
            if (inside || chosen) one.Frame(cx - 3, cy - 3, w + 6, h + 6, chosen ? 0xFFE2A4u : 0xB98A45, 1, 2);
            if (!Pressed(live, cx, cy, w, h)) continue;
            if (_pressedCard == card.Key && _pressed > 0) Swap(card);
            (_card, _pressedCard, _pressed) = (card.Key, card.Key, .4f);
        }
        if (Realm.CardOf(_card) is not { } shown) return;
        CardFace(pen.At(1398, 150), shown, Math.Max(menu.Face, shown.Face), _rules.UsesOf(shown) == 1 ? "One use" : $"{_rules.UsesOf(shown)} uses");
        bool open = shown.Face <= menu.Face, there = _deck.Contains(_card), full = _deck.Length >= Realm.DeckMost, few = _deck.Length <= Realm.DeckLeast, grows = shown.Lines.Any(l => l.Contains('{'));
        string word = !open ? $"Opens on the {Ordinal[shown.Face]} Face" : shown.Rarity == 3 ? "It takes no place in the deck. Any deal may bring one, about once in fifty, and it stays until you play it." : grows && menu.Face < 6 ? "Grows stronger with each Face" : "";
        pen.Wrapped(word, 1398, 786, 400, 20, 27, Soft, place: 0);
        if (shown.Rarity < 3 && Button(pen, live, there ? few ? "Six is the fewest" : "Take out of the deck" : open && full ? "The deck is full" : "Put in the deck", 1443, 828, 310, open && (there ? !few : !full), gold: true)) Swap(shown);
    }

    // ---- a Mythic card is dealt

    // Part of the way, how far below its place, its turn in degrees, its size, how much of it shows.
    static readonly (float T, float Y, float Turn, float Size, float A)[] Flip = [(0, 340, 180, .55f, 0), (.38f, 0, 174, 1, 1), (.42f, 0, 177, 1, 1), (.45f, 0, 172, 1, 1), (.48f, 0, 178, 1, 1), (.66f, 0, -9, 1.2f, 1), (.82f, 0, 3, 1.13f, 1), (1, 0, 0, 1.15f, 1)];

    void Mythic(Pen pen, DeviceMenu menu)
    {
        Map map = Realm.Lands[_land].Maps[_fresh];
        _hitMap = _fresh;
        if (Realm.CardOf(menu.Cards[_land * Realm.PerLand + _fresh]) is not { } card) return;
        float t = Math.Clamp(_shows / FlipLong, 0, 1), taken = _takes < 0 ? 0 : Math.Clamp(_takes / TakeLong, 0, 1), away = 1 - taken;
        int k = 0;
        while (k < Flip.Length - 2 && t > Flip[k + 1].T) k++;
        var (a, b) = (Flip[k], Flip[k + 1]);
        float part = Ease((t - a.T) / (b.T - a.T)), turn = a.Turn + (b.Turn - a.Turn) * part, size = a.Size + (b.Size - a.Size) * part, y = a.Y + (b.Y - a.Y) * part, shows = a.A + (b.A - a.A) * part;
        pen.Fill(0, 0, 1920, 1080, 0x0A0302, .9f * Math.Min(1, _shows / .7f) * away);
        float flash = MathF.Exp(-MathF.Pow((t - .57f) / .07f, 2)), glow = Ease(t / .5f) * (.62f + .08f * MathF.Sin(_time * 2.1f)) + .5f * flash;
        pen.Round("disc", 960, 540, 1250 * (.4f + .6f * Ease(t / .57f)) + 260 * flash, 1150 * (.4f + .6f * Ease(t / .57f)) + 240 * flash, .5f * glow * away, 0xB32C16);
        pen.Round("soft", 960, 540, 900 + 260 * flash, 960 + 240 * flash, .85f * glow * away, 0xFF7A36);
        pen.Round("ember", 960, 540, 1080, 1080, .5f * glow * away);
        float go = taken * taken, cx = 960 + (map.X - 960) * go, cy = 540 + y + (map.Y - 5 - 540) * go, cos = MathF.Cos(turn * MathF.PI / 180);
        size *= 1 - .88f * go;
        Pen body = pen.At(cx - 200 * size * MathF.Abs(cos), cy - 304 * size, size * Math.Max(.02f, MathF.Abs(cos)), size).Fade(shows * (1 - .5f * go));
        if (cos < 0)
        {
            body.Image("card_hot", 0, 0, 400, 608); body.Round("disc", 200, 304, 330, 330, .5f, 0xFF5A24);
            body.Image("cube", 112, 216, 176, 176); body.Image("keystone", 70, 172, 260, 264);
        }
        else CardFace(body, card, menu.Face, "One use", text: taken > 0 ? 0 : (MathF.Abs(cos) - .975f) / .02f);
        if (t >= 1 && taken == 0) pen.Text("Click to take it", 960, 962, 20, 0xC9A88A, place: 0, a: Math.Min(1, (_shows - FlipLong) / .4f));
        if (Pressed(_shown && t >= 1, 0, 0, 1920, 1080)) Take();
    }
}
