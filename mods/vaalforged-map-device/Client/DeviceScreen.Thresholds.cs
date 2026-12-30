namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The Thresholds, one behind each land, the Eighth Face with its five Nightmare Maps, and who watches a map.</summary>
internal sealed partial class DeviceScreen
{
    int _way = -1, _night, _watch;
    bool _uber;

    /// <summary>As in the ordinary window: The Maven, The Searing Exarch, The Eater of Worlds. The numbers are the server's own.</summary>
    static readonly int[] WatchOrder = [1, 3, 2];

    int Held(string code) => _menu!.Keys.Bag[Thresholds.IndexOf(code)];
    static string ArtOf(string code) => Thresholds.Keys[Thresholds.IndexOf(code)].Art;
    static string NameOf(string code) => Thresholds.Keys[Thresholds.IndexOf(code)].Name;
    bool Set(int land) => (_menu!.Keys.Stones >> land & 1) != 0;
    static string StonePicture(int land, bool set) => (set ? "stone " : "stone grey ") + land;
    bool Holds(Way way, bool uber) => uber ? way.Uber != "" && Held(way.Uber) >= Thresholds.Pieces : way.Cost.All(c => Held(c) >= Thresholds.Need(c, false));

    /// <summary>Whether the pointer is on a round thing.</summary>
    bool Near(float x, float y, float across) => (_at.X - x) * (_at.X - x) + (_at.Y - y) * (_at.Y - y) <= across * across / 4;

    void EnterThreshold() { (_way, _uber) = (-1, false); Go(Stage.Threshold); }

    /// <summary>A Voidstone at its own size, in a dark hollow; light rises round it when it is set.</summary>
    void Stone(Pen pen, int land, float x, float y, float wide)
    {
        bool set = Set(land);
        pen.Round("dot", x, y, wide, wide, 1, 0x07080C);
        if (set) pen.Round("soft", x, y, wide * 1.05f, wide * 1.05f, .5f + .08f * MathF.Sin(_time * 1.4f), 0x4C74C8);
        pen.Round(StonePicture(land, set), x, y, 60, 60);
    }

    // ---- the way to it, on the land's own page

    void Gate(Pen pen, bool live, Land land, float cx, float cy, float z)
    {
        float px = land.FaceX, py = land.FaceY > 500 ? land.FaceY - 330 : land.FaceY + 400, x = cx + px * z, y = cy + py * z;
        bool set = Set(_land), over = live && Over(px - 130, py - 122, 260, 218);
        pen.Round("disc", x, y - 8, 300, 262, .72f, 0);
        Stone(pen, _land, x, y - 41, 104);
        pen.Round("keystone", x, y - 41, over ? 146 : 139, over ? 149 : 142, 1, over ? 0xFFFFFFu : 0xC4BCB2);
        pen.Text("The Threshold", x, y + 56, 27, over ? 0xFFF3D0u : Head, caps: true, place: 0);
        pen.Text(_land == 3 ? "Exarch and Eater" : Thresholds.All[_land].Of, x, y + 83, 19, 0xB8AB90, place: 0);
        if (Pressed(live, px - 130, py - 122, 260, 218)) EnterThreshold();
    }

    // ---- behind it

    void ThresholdPage(Pen pen, bool live, DeviceMenu menu)
    {
        Threshold t = Thresholds.All[_land];
        pen.Fill(0, 0, 1920, 1080, 0x030405, .5f); pen.Round("disc", 690, 560, 2500, 1700, .5f, 0x030405);
        (float X, float Y) At(string code) => code == "stone" ? (t.StoneX, t.StoneY) : t.Ways.First(w => w.Code == code) is var w ? (w.X, w.Y) : default;
        foreach ((string from, string to) in t.Lines)
        {
            Way way = t.Ways.First(w => w.Code == from);
            var (x, y) = At(from); var (u, v) = At(to);
            float far = MathF.Sqrt((u - x) * (u - x) + (v - y) * (v - y)), dx = (u - x) / far, dy = (v - y) / far, bend = .1f * (x + u < 1300 == v > y ? 1 : -1), off = way.Guards ? 50 : 88, end = to == "stone" ? 58 : 88;
            bool lit = way.Guards && Held(way.Gives[0]) > 0 || to == "stone" && Set(_land);
            pen.Dashes(x + dx * off, y + dy * off, (x + u) / 2 - (v - y) * bend, (y + v) / 2 + (u - x) * bend, u - dx * end, v - dy * end, lit ? 0xF3C46Du : 0xB79A63, lit ? 1 : .62f);
        }
        int under = live ? Array.FindIndex(t.Ways, w => Near(w.X, w.Y, w.Guards ? 92 : 156)) : -1;
        pen.Round("disc", t.StoneX, t.StoneY, 220, 190, .7f, 0);
        Stone(pen, _land, t.StoneX, t.StoneY - 13, 112);
        pen.Round(Set(_land) ? "ringH" : "ringN", t.StoneX, t.StoneY - 13, 122, 120);
        pen.Text(t.Stone, t.StoneX, t.StoneY + 62, 19, Set(_land) ? Head : 0xB8AB90, place: 0);
        for (int i = 0; i < t.Ways.Length; i++)
        {
            Way way = t.Ways[i];
            bool over = i == under || i == _way, ready = !way.Guards && (Holds(way, false) || Holds(way, true)), has = way.Guards && Held(way.Gives[0]) > 0;
            float grow = over ? 1.08f : 1, frame = (way.Guards ? 96 : 168) * grow, inner = (way.Guards ? 58 : 98) * grow;
            pen.Round("disc", way.X, way.Y, frame * 1.25f, frame * 1.25f, .85f, 0);
            pen.Round("dot", way.X, way.Y, inner * 1.12f, inner * 1.12f, 1, 0x0A0806);
            if (i == _way) pen.Round("soft", way.X, way.Y, frame * 1.7f, frame * 1.7f, .55f, 0xFFB84F);
            pen.Round(way.Guards ? "art small " + way.Art : "face " + way.Code, way.X, way.Y, inner, inner, 1, over ? 0xFFFFFFu : way.Guards || ready ? 0xE8E8E8u : 0xB4B4B4);
            pen.Round(way.Guards ? over ? "ringH" : "ringN" : "keystone", way.X, way.Y, frame, frame, 1, over ? 0xFFFFFFu : way.Guards ? has ? 0xFFE2B0u : 0xC8C0B4 : ready ? 0xF0E4D0u : 0x8A8078);
            if (!way.Guards)
            {
                (float x, float y, int place) = ((float, float, int))(way.Label switch { Label.Above => ((float)way.X, way.Y - 104f, 0), Label.Beside => (way.X + 96f, way.Y, -1), _ => (way.X, way.Y + 100f, 0) });
                pen.Text(way.Name, x, y, 25, over ? 0xFFF3D0u : ready ? 0xFFD48Au : Head, caps: true, place: place);
            }
            if (Pressed(live && i == under, 0, 0, 1920, 1080)) (_way, _uber) = (i, !Holds(way, false) && Holds(way, true));
        }
        // A guardian's name comes last, over whatever lies there.
        foreach (int i in (int[])[_way, under]) if (i >= 0 && t.Ways[i] is { Guards: true } way)
        {
            float y = way.Y is < 300 or > 860 ? way.Y - 64 : way.Y + 64, wide = pen.Wide(way.Name, 22, caps: true) + 90;
            pen.Image("strip", way.X - wide / 2, y - 15, wide, 31, .92f, 0x070605);
            pen.Text(way.Name, way.X, y, 22, i == under ? 0xFFF3D0u : 0xF3DCA6, caps: true, place: 0);
        }
        if (t.Call != "")
        {
            int calls = menu.Keys.Calls[_land];
            pen.Text($"{calls} call{(calls == 1 ? "" : "s")} ready", 52, 985, 24, Head, caps: true);
            pen.Text($"One call wakes one {t.Call}", 52, 1013, 19, 0xB8AB90);
            int every = Thresholds.EveryCall + Roads.Sum(menu.Tree, "call");
            Meter(pen, 444, 981, menu.Keys.Steps[_land], every);
            pen.Text($"Every {(every switch { 2 => "second", 3 => "third", 4 => "fourth", 5 => "fifth", _ => every + "th" })} Tier {Thresholds.CallTier} map finished in this land gives a call", 590, 999, 19, 0xB8AB90);
        }
        else foreach ((int k, float x) in ((int, float)[])[(1, 52), (0, 690)])
        {
            pen.Text($"Maps {Thresholds.WatchersFull[k + 1]} watched", x, 970, 19, 0xB8AB90);
            Meter(pen, x + 210, 985, menu.Keys.Watched[k], Thresholds.Watches, 420);
            pen.Text($"{menu.Keys.Watched[k]} of {Thresholds.Watches}", x + 434, 1003, 19, 0xB8AB90);
        }
        if (_way < 0) About(pen, t); else if (t.Ways[_way] is { Guards: true } guardian) Guard(pen, live, guardian, menu); else Boss(pen, live, t, t.Ways[_way]);
    }

    void About(Pen pen, Threshold t)
    {
        float at = Panel(pen, Realm.Lands[_land].Name, t.Of, t.Words);
        at = Title(pen, t.Stone, at);
        at = pen.Wrapped(Set(_land) ? "It is yours." : t.StoneHow, InX, at, InW, 20, 26, Set(_land) ? Bright : Body);
        at = Title(pen, "How it opens", at + 8);
        at = pen.Wrapped(t.Call != "" ? $"Tier {Thresholds.CallTier} maps finished in this land give calls. A call wakes one {t.Call}, and each of them holds a part of the way to the ones above."
            : "Choose who watches when you open a map. Watched maps drop the invitations.", InX, at, InW, 19, 25, 0xA4967B);
        at = Title(pen, "Uber fights", at + 8);
        pen.Wrapped("Four fragments of one kind. Only the Nightmare Maps of the Eighth Face drop them.", InX, at, InW, 19, 25, 0xA4967B);
    }

    void Guard(Pen pen, bool live, Way way, DeviceMenu menu)
    {
        string gives = way.Gives[0];
        int calls = menu.Keys.Calls[_land];
        float at = Panel(pen, way.Name, $"Tier {Thresholds.CallTier}, area level {Realm.AreaLevel(Thresholds.CallTier)}", way.Words);
        bool deed = Thresholds.Keys[Thresholds.IndexOf(gives)].Items.Length == 0;
        at = Title(pen, deed ? "Counts as" : "Drops", at);
        at = Cells(pen, [(gives, 1)], at);
        Row(pen, NameOf(gives), deed ? Held(gives) > 0 ? "Done" : "Not yet" : $"{Held(gives)} owned", at);
        at = Title(pen, "Cost to open", at + 35);
        Row(pen, "Call", $"1 ({calls} ready)", at, calls > 0 ? Bright : Blood);
        Refused(pen);
        if (Button(pen, live, calls > 0 ? Opens(menu) : "No call ready", InX, 832, InW, !_asked && menu.Here && calls > 0, gold: true)) Ask("way", _land, _way);
    }

    void Boss(Pen pen, bool live, Threshold t, Way way)
    {
        float at = Panel(pen, way.Name, $"Area level {(_uber ? 85 : way.Code is "hun" or "sta" or "eld" or "cor" ? 83 : 84)}", way.Words);
        if (way.Uber != "")
        {
            foreach (bool uber in (bool[])[false, true])
            {
                float x = InX + (uber ? InW / 2 : 0);
                bool over = live && Over(x, at - 4, InW / 2, 42);
                pen.Text(uber ? "Uber" : "Ordinary", x + InW / 4, at + 16, 23, uber == _uber ? 0xF3DCA6u : over ? 0xD8C8A0u : 0x8D8067, caps: true, place: 0);
                pen.Fill(x, at + 35, InW / 2, uber == _uber ? 3 : 1, uber == _uber ? 0xC9954Au : 0x4B3B24);
                if (Pressed(live, x, at - 4, InW / 2, 42)) _uber = uber;
            }
            at += 42;
        }
        (string Code, int Need)[] cost = _uber ? [(way.Uber, Thresholds.Pieces)] : [.. way.Cost.Select(c => (c, Thresholds.Need(c, false)))];
        at = Title(pen, "The way in", at);
        at = Cells(pen, cost, at);
        (string Code, int Need)[] missing = [.. cost.Where(c => Held(c.Code) < c.Need)];
        string word = missing.Length switch { 0 => "All of it is yours", 1 => $"Missing: {NameOf(missing[0].Code)}" + (missing[0].Need > 1 ? $" x{missing[0].Need - Held(missing[0].Code)}" : ""), _ => $"{missing.Length} still missing" };
        pen.Text(word, InX, at + 14, 20, missing.Length == 0 ? Bright : Blood);
        string how = _uber ? $"Drops in {string.Join(" and ", Thresholds.Night.Where(n => n.Keys.Contains(way.Uber)).Select(n => n.Name))} on the Eighth Face." : way.How;
        at = pen.Wrapped(how, InX, at + 32, InW, 18, 24, 0xA4967B) + 4;
        if (!_uber && way.Gives is [var first, ..] && first != "writ") { at = Title(pen, "May drop", at); at = Cells(pen, [.. way.Gives.Select(g => (g, 0))], at); }
        if (!_uber && t.Lines.Contains((way.Code, "stone"))) { at = Title(pen, "Leads to", at); Row(pen, t.Stone, Set(_land) ? "Yours" : "", at); }
        Refused(pen);
        bool can = missing.Length == 0;
        if (Button(pen, live, can ? Opens(_menu!) : "The way is closed", InX, 832, InW, !_asked && can && _menu!.Here, gold: true)) Ask("way", _land, _way, c: _uber ? 1 : 0);
    }

    /// <summary>Keys side by side, each with how many are held of how many are needed. <c>Need</c> 0: only shown.</summary>
    float Cells(Pen pen, (string Code, int Need)[] keys, float y)
    {
        const float size = 86;
        for (int i = 0; i < keys.Length; i++)
        {
            var (code, need) = keys[i];
            float x = InX + i * (size + 10);
            bool held = need == 0 || Held(code) >= need;
            pen.Fill(x, y, size, size, 0x070504); pen.Round("disc", x + size / 2, y + size / 2, size, size, .8f, 0x1F1811);
            pen.Round("art small " + ArtOf(code), x + size / 2, y + size / 2, 58, 58, held ? 1 : .55f, held ? 0xFFFFFFu : 0x6A6A6A);
            pen.Frame(x, y, size, size, held ? 0x7A6038u : 0x4B3B24, 1, 1);
            if (need > 1) pen.Text($"{Math.Min(Held(code), need)}/{need}", x + size - 6, y + size - 13, 20, Bright, caps: true, place: 1);
        }
        return y + size + 6;
    }

    /// <summary>What a button that opens says. The menu can be read anywhere, but portals only stand round the device.</summary>
    string Opens(DeviceMenu menu) => _asked ? "Opening" : menu.Here ? "Open portals" : "Open it at your map device";

    /// <summary>Why the server refused, above the button.</summary>
    void Refused(Pen pen)
    {
        if (_says <= 0) return;
        string[] lines = [.. pen.Lines(_word, 19, InW)];
        for (int i = 0; i < lines.Length; i++) pen.Text(lines[i], InX + InW / 2, 812 - (lines.Length - 1 - i) * 25, 19, Blood, place: 0, a: Math.Min(1, _says));
    }

    // ---- who watches a map

    void Watchers(Pen pen, bool live, DeviceMenu menu, float at)
    {
        at = Title(pen, "Who watches", at);
        for (int i = 0; i < 3; i++)
        {
            int who = WatchOrder[i];
            float wide = InW / 3, x = InX + i * wide, middle = x + wide / 2;
            bool met = (menu.Keys.Eyes >> who - 1 & 1) != 0, can = met && (who == 1 || _tier >= Thresholds.WatchTier), on = can && _watch == who, over = live && can && Over(x, at, wide, 122);
            if (on) pen.Round("soft", middle, at + 39, 150, 150, .5f, 0xFFB84F);
            pen.Round((on ? "watchOn" : "watch") + who, middle, at + 39, 78, 78, 1, on || over ? 0xFFFFFFu : can ? 0xBEBEBEu : 0x585858);
            pen.Text(Thresholds.Watchers[who - 1], middle, at + 90, 18, on ? 0xF3DCA6u : over ? Bright : can ? 0xA4967Bu : 0x6B604C, place: 0);
            pen.Text(!met ? "Not met yet" : !can ? $"From Tier {Thresholds.WatchTier}" : who == 1 ? "" : $"{menu.Keys.Watched[who - 2]} of {Thresholds.Watches}", middle, at + 111, 16, 0x857A64, place: 0);
            if (can && Pressed(live, x, at, wide, 122)) _watch = on ? 0 : who;
        }
    }

    /// <summary>The watcher that goes with the map as it stands now.</summary>
    int Watching => _map != Realm.Road && _watch > 0 && (_menu!.Keys.Eyes >> _watch - 1 & 1) != 0 && (_watch == 1 || _tier >= Thresholds.WatchTier) ? _watch : 0;

    // ---- the Eighth Face

    void Eighth(Pen pen, bool live, DeviceMenu menu)
    {
        for (int i = 0; i < Thresholds.Night.Length; i++)
        {
            Nightmare n = Thresholds.Night[i];
            bool over = live && Over(n.X - 75, n.Y - 100, 150, 235), chosen = i == _night, done = (menu.Keys.Night >> i & 1) != 0;
            float grow = chosen ? 1.06f : over ? 1.03f : 1;
            pen.Round("disc", n.X, n.Y + 26, 330, 370, .86f, 0x020101);
            if (chosen) pen.Round("red smoke", n.X, n.Y - 6, 420, 490, .92f + .08f * MathF.Sin(_time * 1.3f));
            pen.Round((chosen ? "night lit " : "night ") + n.Area, n.X, n.Y, 164 * grow, 166 * grow, 1, chosen || over ? 0xFFFFFFu : 0xC8C2BC);
            pen.Text(n.Name, n.X, n.Y + 112, 28, chosen ? 0xF4DDB8u : over ? 0xE6D3B0u : 0xBFAE90, caps: true, place: 0);
            for (int k = 0; k < n.Keys.Length; k++) pen.Round("art tiny " + ArtOf(n.Keys[k]), n.X + (k - (n.Keys.Length - 1) / 2f) * 46, n.Y + 146, 40, 40, 1, chosen || over ? 0xFFFFFFu : 0xB4ACA4);
            if (done) Gem(pen, n.X, n.Y - 90 * grow, 8, true);
            if (Pressed(live, n.X - 75, n.Y - 100, 150, 285)) (_night, _says) = (i, 0);
        }
        Nightmare night = Thresholds.Night[_night];
        int held = Held("night");
        float at = Panel(pen, night.Name, $"Tier {Realm.Faces[Realm.Nightmares].High} Nightmare Map, area level {Realm.AreaLevel(Realm.Faces[Realm.Nightmares].High)}", night.Bosses);
        at = Title(pen, "May drop", at);
        at = Cells(pen, [.. night.Keys.Select(k => (k, 0))], at);
        foreach (string key in night.Keys) { Row(pen, NameOf(key), $"{Held(key)} owned", at); at += 29; }
        at = Title(pen, "What they open", at + 4);
        Row(pen, "Uber fights in " + Realm.Lands[night.Land].Name, "", at);
        at = Title(pen, "Cost to open", at + 33);
        Row(pen, "Nightmare Map", $"1 ({held} owned)", at, held > 0 ? Bright : Blood);
        Refused(pen);
        if (Button(pen, live, held > 0 ? Opens(menu) : "No Nightmare Map", InX, 832, InW, !_asked && menu.Here && held > 0, gold: true)) Ask("night", _night);
    }
}
