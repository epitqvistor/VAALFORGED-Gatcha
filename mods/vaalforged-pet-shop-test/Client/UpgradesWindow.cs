using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The upgrades of the Reliquary, opened from its talk: a constellation around it that can be dragged and zoomed. Nodes are planned here and applied
/// together; whether they may be is the server half's to say, and its answer is what is shown. The rules of the plan are in UpgradesView.cs.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float WallW = 4472, WallH = 2580, NameW = 600, NameH = 80;
    static readonly int FirstBeneath = Upgrades.Find("beneath-0");
    static readonly string[] TreePictures = ["tree_button", "tree_points", "tree_hollow", "tree_shade", "tree_bar", "tree_names", "tree_names_half", "seal_tip", "seal_rule", "seal_text", "plan_text"];
    static readonly Box TreeBack = new(40, 42, 134, 52), TreeStats = new(1694, 42, 190, 52), TreeApply = new(753, 90, 200, 52), TreeCancel = new(967, 90, 200, 52),
        TreeShards = new(1640, 797, 262, 268), TreeRebirth = new(1666, 916, 210, 52), TreeList = new(1324, 104, 560, 700), AskRebirth = new(650, 330, 620, 392), RebirthYes = new(756, 642, 190, 52), RebirthNo = new(974, 642, 190, 52);
    const uint TreeGold = 0x4AAEF0, TreeCold = 0xE8D6B9, TreeSand = 0x8FB9C9, TreeRust = 0x3C55D2; // blue, green, red

    /// <summary>The pictures of a node or a link in its three looks, so that nothing is looked up by name while drawing.</summary>
    readonly record struct Look3((int Atlas, int X, int Y, int W, int H) Dark, (int Atlas, int X, int Y, int W, int H) Dim, (int Atlas, int X, int Y, int W, int H) Lit);
    static readonly Look3[] NodeLooks = [.. Upgrades.All.Select(n => LookOf(n.Art))];
    static readonly (int From, int To, float X, float Y, Look3 Look)[] TreeLinks =
        [.. from to in Enumerable.Range(0, Upgrades.All.Length) from start in Upgrades.All[to].Links where start < to
            let a = start < 0 ? (X: 0f, Y: 0f) : (X: Upgrades.All[start].X, Y: Upgrades.All[start].Y)
            select (start, to, (a.X + Upgrades.All[to].X) / 2, (a.Y + Upgrades.All[to].Y) / 2, LookOf(UpgradeArt.RailOf(start, to)))];
    static Look3 LookOf(string art) => new(UpgradeArt.Sprites[art + "_0"], UpgradeArt.Sprites[art + "_1"], UpgradeArt.Sprites[art + "_2"]);

    readonly UpgradesView _view = new();
    UpgradesPlan? _treePlan;
    Task<List<TreeSheet>>? _treeLoad;
    readonly Queue<TreeSheet> _treeSheets = [];
    sealed record TreeSheet(int Place, int W, int H, byte[] Rgba);
    readonly OverlayTextureHandle[] _tree = new OverlayTextureHandle[UpgradeArt.Atlases * 2 + 1]; // the atlases, the same at half their size, the wall
    readonly float[] _nodeLit = new float[Upgrades.All.Length], _nodeHit = new float[Upgrades.All.Length], _linkLit = new float[TreeLinks.Length];
    float _treeShown, _treeWait, _treeNoteFrom, _wave, _deep = 9, _listAt;
    int _treeOver = -1, _treeNext, _focusSearch;
    bool _searching, _cutSearch, _rebirthAsk, _treeList, _treeReady, _treeMoving;
    string _search = "";
    HashSet<int>? _found;
    (float X, float Y)? _treeGrab;

    static bool IsSound(UpgradesState? s) => s is { Event: >= 0 and <= 2, Total: >= 0, Reborn: >= 0 and <= Upgrades.MostReborn, Taken: not null, Refused: not null, Gathered: >= 0, Stones: >= 0 };

    // ---- opening, closing, the server half

    void OpenTree()
    {
        if (_context is not { } context || _place != Place.Talk) return;
        _place = Place.Tree; _treePlan = null; _rebirthAsk = _treeList = false; _treeWait = 0.001f; _treeOver = -1; _treeGrab = null; _wave = 0; _deep = 9; _stallNoteFor = 0;
        EndSearch(true);
        (_view.X, _view.Y, _view.Zoom) = (0, 0, 1.25f); _view.Stop();
        if (!_treeReady && _treeLoad is null)
        {
            _treeNext = 0;
            string[] files = [.. Enumerable.Range(0, UpgradeArt.Atlases).Select(i => FileOf($"tree_{i}.bin")), FileOf("tree_wall.bin")];
            _treeLoad = Task.Run(() => LoadTree(files));
        }
        PlayStall("flip0", 0.7f);
        Send(context, new UpgradesAsk());
    }

    static List<TreeSheet> LoadTree(string[] files)
    {
        var sheets = new TreeSheet?[UpgradeArt.Atlases * 2 + 1];
        Parallel.For(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            FramePack pack = new(files[i]);
            byte[] rgba = new byte[pack.Width * pack.Height * 4];
            pack.Decode(new Jpeg(), 0, rgba);
            if (i == UpgradeArt.Atlases) { sheets[^1] = new(sheets.Length - 1, pack.Width, pack.Height, rgba); return; }
            Join(rgba);
            sheets[i] = new(i, pack.Width, pack.Height / 2, rgba);
            sheets[i + UpgradeArt.Atlases] = new(i + UpgradeArt.Atlases, pack.Width / 2, pack.Height / 4, Halve(rgba, pack.Width, pack.Height / 2));
        });
        return [.. sheets.OfType<TreeSheet>()];
    }

    /// <summary>A picture at half its size. The overlay has no smaller levels of its own, and without one the whole tree would glitter while it moves.</summary>
    static byte[] Halve(byte[] from, int w, int h)
    {
        byte[] to = new byte[w / 2 * (h / 2) * 4];
        for (int y = 0; y < h / 2; y++) for (int x = 0; x < w / 2; x++)
        {
            int a = (y * 2 * w + x * 2) * 4, b = a + 4, c = a + w * 4, d = c + 4, o = (y * (w / 2) + x) * 4;
            int p = from[a + 3], q = from[b + 3], r = from[c + 3], s = from[d + 3], all = p + q + r + s;
            for (int i = 0; i < 3; i++) to[o + i] = (byte)(all == 0 ? (from[a + i] + from[b + i] + from[c + i] + from[d + i]) / 4 : (from[a + i] * p + from[b + i] * q + from[c + i] * r + from[d + i] * s + all / 2) / all);
            to[o + 3] = (byte)((all + 2) / 4);
        }
        return to;
    }

    void CloseTree()
    {
        if (_treeLoad is { IsCompleted: false } busy) _cubeEnding.Add(busy);
        _treeLoad = null; _treeSheets.Clear(); _treeReady = false; _treePlan = null; _treeShown = 0; _treeWait = 0; _rebirthAsk = false;
        EndSearch(true);
        for (int i = 0; i < _tree.Length; i++) Drop(ref _tree[i]);
    }

    void OnUpgrades(UpgradesState state)
    {
        if (_place != Place.Tree || !IsSound(state)) return;
        bool first = _treePlan is null;
        HashSet<int> before = _treePlan?.Taken ?? [];
        _treeWait = 0; _treePlan = new(state); _view.Reborn = state.Reborn;
        if (first) for (int i = 0; i < _nodeLit.Length; i++) { _nodeLit[i] = _treePlan.Taken.Contains(i) ? 1 : 0; _nodeHit[i] = 0; }
        if (first) for (int i = 0; i < TreeLinks.Length; i++) _linkLit[i] = IsLit(TreeLinks[i].From) && IsLit(TreeLinks[i].To) ? 1 : 0;
        if (state.Refused.Length > 0) { TreeSay(state.Refused); return; }
        if (state.Event == 2)
        {
            _wave = 1; _rebirthAsk = false; if (state.Reborn == 1) _deep = 0;
            _view.Home(3); PlayStall("cube_stir", 1);
        }
        if (state.Event != 1) return;
        int[] fresh = [.. _treePlan.Taken.Except(before)];
        foreach (int node in fresh) _nodeHit[node] = 1;
        PlayStall(fresh.Length == 0 ? "pact_back" : fresh.Any(i => Upgrades.All[i].Kind == 'K') ? "pact_mythic" : fresh.Any(i => Upgrades.All[i].Kind == 'N') ? "pact_notable" : "pact_small", 0.8f);
    }

    void TreeSay(string note) { Say(note); _treeNoteFrom = _time; }

    /// <summary>Taken, and not planned to be given back.</summary>
    bool IsLit(int node) => node < 0 || _treePlan is { } plan && plan.Taken.Contains(node) && plan.Wished.Contains(node);

    void ClickNode(int node)
    {
        if (_treePlan is not { } plan || _treeWait > 0) return;
        int had = plan.Wished.Count;
        plan.Click(node);
        if (plan.Wished.Count != had) PlayStall("flip0", 0.35f);
    }

    void ApplyTree()
    {
        if (_context is not { } context || _treePlan is not { Changed: true } plan || _treeWait > 0) return;
        _treeWait = 0.001f; _stallNoteFor = 0;
        Send(context, new UpgradesTake([.. plan.Wished.Order().Select(i => Upgrades.All[i].Id)]));
    }

    void AskForRebirth() { if (_treePlan is { NoRebirth: "" } && _treeWait == 0) { _rebirthAsk = true; PlayStall("flip0", 0.5f); } }

    void Reborn()
    {
        if (_context is not { } context || !_rebirthAsk || _treeWait > 0 || _treePlan is not { NoRebirth: "" } plan) return;
        _rebirthAsk = false; _treeWait = 0.001f; _stallNoteFor = 0;
        Send(context, new UpgradesRebirth(plan.State.Reborn));
    }

    /// <summary>Escape: out of the question, out of the search, and back to the talk.</summary>
    void TreeEscape()
    {
        if (_rebirthAsk) _rebirthAsk = false;
        else if (_searching || _search.Length > 0) EndSearch(true);
        else LeaveTree();
    }

    void LeaveTree() { _place = Place.Talk; _talkTime = 1; _rebirthAsk = false; _treeWait = 0; EndSearch(true); }

    void EndSearch(bool clear) { _searching = false; if (clear) { _search = ""; _found = null; } }

    void Seek()
    {
        string text = _search.Trim();
        _found = text.Length == 0 ? null : [.. Enumerable.Range(0, Upgrades.All.Length).Where(_view.Shows).Where(i => Upgrades.All[i] is var n && (n.Name + " " + string.Join(' ', n.Lines)).Contains(text, StringComparison.OrdinalIgnoreCase))];
    }

    // ---- time

    void StepTree(IClientContext context, float seconds)
    {
        if (_treeLoad?.Exception is { } error) { Fail(error.GetBaseException().Message); return; }
        if (_treeLoad is { IsCompletedSuccessfully: true } load) { foreach (TreeSheet sheet in load.Result) _treeSheets.Enqueue(sheet); _treeLoad = null; }
        if (_place == Place.Tree && _treeNext < TreePictures.Length)
        {
            string name = TreePictures[_treeNext++];
            if (!_pictures.ContainsKey(name)) _stallOwn.Add(name);
            Picture(name);
            if (_failed) return;
        }
        if (_treeSheets.TryDequeue(out TreeSheet? next)) // one a frame
        {
            if (next.Place < UpgradeArt.Atlases) _sizes[next.Place] = new(next.W, next.H);
            _tree[next.Place] = context.Game.Overlay.CreateOrUpdateTexture((uint)next.W, (uint)next.H, next.Rgba.AsSpan(0, next.W * next.H * 4));
            _treeReady = _treeSheets.Count == 0;
        }
        bool there = _place == Place.Tree && _treeReady && _treeNext >= TreePictures.Length && _treePlan is not null;
        if (there && _treeShown == 0) _view.Home(2.4f);
        _treeShown = Math.Clamp(_treeShown + (there ? seconds : -seconds) / 0.55f, 0, 1);
        if (_treeWait > 0 && (_treeWait += seconds) >= AnswerTime)
        {
            _treeWait = 0; TreeSay("The Reliquary gave no answer.");
            if (_treePlan is null) { if (_place == Place.Tree) LeaveTree(); } else Send(context, new UpgradesAsk());
        }
        if (_treeShown == 0) return;
        if (_treeShown > 0.4f) _view.Step(seconds);
        _wave = Math.Max(0, _wave - seconds * 0.7f); _deep = Math.Min(9, _deep + seconds);
        static float Go(float at, bool on, float by) => Math.Clamp(at + (on ? by : -by), 0, 1);
        for (int i = 0; i < _nodeLit.Length; i++) { _nodeLit[i] = Go(_nodeLit[i], IsLit(i), seconds * 3); _nodeHit[i] = Math.Max(0, _nodeHit[i] - seconds * 1.3f); }
        for (int i = 0; i < TreeLinks.Length; i++) _linkLit[i] = Go(_linkLit[i], IsLit(TreeLinks[i].From) && IsLit(TreeLinks[i].To), seconds * 3);
    }

    /// <summary>How far a node beneath has come out since the first rebirth: one after another.</summary>
    float Seen(int node) => Upgrades.All[node].Beneath ? Math.Clamp(_deep * 1.5f - 0.7f - 0.16f * (node - FirstBeneath), 0, 1) : 1;

    // ---- drawing

    Action? DrawTree(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        if (_treePlan is not { } plan) return null;
        Fit fit = Whole(ui, width, height);
        float mx = (mouse.MouseX - fit.Left) / fit.Scale, my = (mouse.MouseY - fit.Top) / fit.Scale;
        _view.Screen = (-fit.Left / fit.Scale, -fit.Top / fit.Scale, (width - fit.Left) / fit.Scale, (height - fit.Top) / fit.Scale);
        bool free = _treeShown >= 1 && _place == Place.Tree && mouse.IsHovered;
        bool cold = plan.State.Reborn > 0;
        float row = cold ? 444 : 576;
        Box points = new(row, 38, 300, 44), hollow = new(row + 314, 38, 250, 44), search = new(cold ? 1022 : 890, 38, 250, 44), refund = new(cold ? 1286 : 1154, 34, 190, 52);
        _searchBox = search;

        // The hand holds the wall; on a node, a button or a panel it does not.
        if (_treeGrab is { } grab)
        {
            if (mouse.IsDragging && !_rebirthAsk) { _treeMoving = true; _view.Drag(mx - grab.X, my - grab.Y); _treeGrab = (mx, my); }
            else if (_treeMoving) { _treeMoving = false; _treeGrab = null; }
        }
        bool onList = _treeList && ListBox(plan).Has(mx, my);
        bool onBoxes = onList || points.Has(mx, my) || search.Has(mx, my) || refund.Has(mx, my) || TreeBack.Has(mx, my) || TreeStats.Has(mx, my) || TreeShards.Has(mx, my) || cold && hollow.Has(mx, my)
            || plan.Changed && (TreeApply.Has(mx, my) || TreeCancel.Has(mx, my));
        bool onWall = free && !_rebirthAsk && !onBoxes;
        if (mouse.Wheel != 0 && free && !_rebirthAsk) { if (onList) _listAt -= Math.Sign(mouse.Wheel) * 54; else if (onWall) _view.Roll(mouse.Wheel, mx, my); }
        _treeOver = onWall && !_treeMoving ? _view.Pick(mx, my) : -1;
        int over = _treeOver;
        Action? click = over >= 0 ? () => ClickNode(over) : null;

        DrawWorld(ui, fit, plan, over, width, height);

        // The boxes over it.
        bool Over(Box b) => free && !_rebirthAsk && b.Has(mx, my);
        void Button(Box b, string text, Action action, bool works = true)
        {
            bool at = works && Over(b);
            if (at) click = action;
            TreeButton(fit, b, text, works, at);
        }
        Button(TreeBack, "Back", LeaveTree);
        Caps(fit, "Upgrades", 194, 40, 0xBDE9FB, size: 40);
        Plate("tree_points", points, $"{plan.Left} Point{(plan.Left == 1 ? "" : "s")} Left", 0xAEE7FF);
        if (cold) Plate("tree_hollow", hollow, $"{plan.HollowLeft} Hollow Point{(plan.HollowLeft == 1 ? "" : "s")}", 0xFFF2E4);
        Frame(fit, search, _searching ? 0x5C94C0u : 0x36627Du, 0x030406);
        if (!_searching) Write(fit, _search.Length > 0 ? _search : "Search", search.X + 15, search.Y + 6, _search.Length > 0 ? 0xC6E3EFu : 0x607D8Du, most: search.W - 30, size: 20);
        if (Over(search) && !_searching) click = () => { _searching = true; _focusSearch = 4; _cutSearch = true; };
        Button(refund, "Refund All", () => { if (_treeWait == 0) { plan.RefundAll(); PlayStall("pact_back", 0.5f); } }, plan.Wished.Count > 0);
        Button(TreeStats, _treeList ? "Hide Stats" : "Show Stats", () => { _treeList = !_treeList; _listAt = 0; });
        if (plan.Changed)
        {
            Button(TreeApply, "Apply", ApplyTree, _treeWait == 0);
            Button(TreeCancel, "Cancel", plan.Cancel, _treeWait == 0);
        }
        DrawShards(fit, plan, Button);
        Write(fit, "Drag to move, scroll to zoom", 42, 1020, 0x708D9C, size: 18);
        if (_treeList) DrawList(fit, plan);
        if (_stallNoteFor > 0)
        {
            float wide = WidthOf(_stallNote, 22) + 60, seen = Math.Min(Math.Min(1, _stallNoteFor * 2), (_time - _treeNoteFrom) * 6);
            Slice(fit, "seal_tip", new(960 - wide / 2, 158, wide, 52), seen);
            Write(fit, _stallNote, 960 - WidthOf(_stallNote, 22) / 2, 166, TreeRust, seen, size: 22);
        }
        if (over >= 0) DrawTreeTip(fit, plan, over);
        if (_rebirthAsk) { click = null; DrawRebirth(ui, fit, free, mx, my, width, height, ref click); }

        if (mouse.LeftClicked && free)
        {
            _treeMoving = false;
            _treeGrab = click is null && onWall ? (mx, my) : null;
            if (_searching && !search.Has(mx, my)) _searching = false;
        }
        return click;

        void Plate(string picture, Box b, string text, uint rgb)
        {
            fit.Image(Picture(picture), b.X, b.Y, b.W, b.H, 1);
            Caps(fit, text, b.X + b.W / 2, b.Y + 4, rgb, size: 24, centred: true);
        }
    }

    Box _searchBox;

    /// <summary>A thin rim around a dark field.</summary>
    static void Frame(Fit fit, Box b, uint rim, uint ground)
    {
        void Fill(float x, float y, float w, float h, uint rgb) => fit.Ui.CanvasRect(fit.Left + x * fit.Scale, fit.Top + y * fit.Scale, fit.Left + (x + w) * fit.Scale, fit.Top + (y + h) * fit.Scale, 0xFF000000 | rgb, true);
        Fill(b.X, b.Y, b.W, b.H, rim); Fill(b.X + 1, b.Y + 1, b.W - 2, b.H - 2, 0x06090D); Fill(b.X + 4, b.Y + 4, b.W - 8, b.H - 8, ground);
    }

    void TreeButton(Fit fit, Box b, string text, bool works, bool over)
    {
        const float sheetW = 125, rowH = 77, sheetH = 154;
        float lit = Lit(b, over), end = 42 * b.H / rowH;
        Span<float> x = [b.X, b.X + end, b.X + b.W - end, b.X + b.W], cut = [0, 42 / sheetW, 84 / sheetW, 1];
        for (int look = 0; look < 2; look++) for (int i = 0; i < 3; i++)
            fit.Image(Picture("tree_button"), x[i], b.Y, x[i + 1] - x[i], b.H, look == 0 ? 1 : lit, works ? 0xFFFFFFu : 0x6E6E6Eu, cut[i] + 0.5f / sheetW, (look * rowH + 0.5f) / sheetH, cut[i + 1] - 0.5f / sheetW, ((look + 1) * rowH - 0.5f) / sheetH);
        Caps(fit, text, b.X + b.W / 2, b.Y + 8, !works ? 0x57666Eu : lit > 0.5f ? 0xFFFFFFu : 0x9DCFE8u, size: 22, centred: true);
    }

    void DrawWorld(IOverlayDraw ui, Fit fit, UpgradesPlan plan, int over, float width, float height)
    {
        UpgradesView view = _view;
        float zoom = view.Zoom;
        int level = UpgradeArt.Pixels / (zoom * fit.Scale) > 1.7f ? 1 : 0; // the half-size atlas once two of its pixels would share one of the screen
        void Put((int Atlas, int X, int Y, int W, int H) s, float x, float y, float w = 0, float alpha = 1, uint rgb = 0xFFFFFF)
        {
            float h = w == 0 ? s.H / UpgradeArt.Pixels : w * s.H / s.W;
            if (w == 0) w = s.W / UpgradeArt.Pixels;
            if (!view.Sees(x, y, Math.Max(w, h) / 2)) return;
            (float a, float b) = view.ToScreen(x - w / 2, y - h / 2);
            TreeSize size = _sizes[s.Atlas];
            fit.Image(_tree[s.Atlas + level * UpgradeArt.Atlases], a, b, w * zoom, h * zoom, alpha, rgb, s.X / size.W, s.Y / size.H, (s.X + s.W) / size.W, (s.Y + s.H) / size.H);
        }

        // The wall goes on beyond its picture as its own mirror image.
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
        {
            (float x, float y) = view.ToScreen((i - 0.5f) * WallW, (j - 0.5f) * WallH);
            if (x > view.Screen.Right || y > view.Screen.Bottom || x + WallW * zoom < view.Screen.Left || y + WallH * zoom < view.Screen.Top) continue;
            fit.Image(_tree[^1], x, y, WallW * zoom, WallH * zoom, 1, 0xFFFFFF, i == 0 ? 0 : 1, j == 0 ? 0 : 1, i == 0 ? 1 : 0, j == 0 ? 1 : 0);
        }
        if (Picture("tree_shade") is { IsValid: true } shade) ui.CanvasImage(shade, 0, 0, width, height, 0xFFFFFFFF, 0, 0, 1, 1);

        HashSet<int> way = over >= 0 && !plan.Wished.Contains(over) ? [.. plan.WayOf(over)] : [];
        bool Planned(int node) => node < 0 || plan.Wished.Contains(node) || way.Contains(node);
        for (int i = 0; i < TreeLinks.Length; i++)
        {
            var link = TreeLinks[i];
            if (!view.Shows(link.To)) continue;
            float lit = _linkLit[i], seen = Seen(link.To);
            uint rgb = Upgrades.Open(link.To) ? 0xFFFFFFu : 0xA8A8A8u;
            if (lit < 1) Put(Planned(link.From) && Planned(link.To) ? link.Look.Dim : link.Look.Dark, link.X, link.Y, alpha: seen, rgb: rgb);
            Put(link.Look.Lit, link.X, link.Y, alpha: lit * seen);
        }
        if (_wave > 0) Put(UpgradeArt.Sprites["wave"], 0, 0, 700 + 3600 * (1 - _wave), Math.Min(0.62f, _wave * 1.1f));
        if (plan.State.Reborn == 0) Put(UpgradeArt.Sprites["seal"], Upgrades.All[FirstBeneath].X, Upgrades.All[FirstBeneath].Y, 132, over == FirstBeneath ? 1 : 0.8f);
        Put(UpgradeArt.Sprites["start"], 0, 0, 570);
        for (int i = 0; i < Upgrades.All.Length; i++) if (view.Shows(i)) Node(i);
        for (int i = 0; i < Upgrades.Arms.Length; i++)
        {
            (string _, float x, float y) = Upgrades.Arms[i];
            bool beneath = i == Upgrades.Arms.Length - 1;
            if (beneath && plan.State.Reborn == 0 || !view.Sees(x, y, NameW / 2)) continue;
            (float a, float b) = view.ToScreen(x - NameW / 2, y - NameH / 2);
            if (plan.Changed && b + NameH * zoom > TreeApply.Y && b < TreeApply.Y + TreeApply.H && a + NameW * zoom > TreeApply.X && a < TreeCancel.X + TreeCancel.W) continue; // it would look out between the two buttons
            fit.Image(Picture(level == 1 ? "tree_names_half" : "tree_names"), a, b, NameW * zoom, NameH * zoom, beneath ? Seen(FirstBeneath) : 1, 0xFFFFFF, 0, i / 8f, 1, (i + 1) / 8f);
        }
        if (_found is { } found)
        {
            ui.CanvasRect(0, 0, width, height, 0xB8080604, true);
            foreach (int i in found) Node(i);
        }
        (float cx, float cy) = view.ToScreen(4, 4 * MathF.Sin(_time * 0.9f));
        if (_talkCube.IsValid) fit.Image(_talkCube, cx - 186 * zoom, cy - 186 * zoom, 372 * zoom, 372 * zoom, 1);

        void Node(int i)
        {
            UpgradeNode n = Upgrades.All[i];
            float size = view.SizeOf(i), lit = _nodeLit[i], hit = _nodeHit[i], seen = Seen(i);
            bool open = Upgrades.Open(i), wished = plan.Wished.Contains(i);
            bool dim = open && (wished && !plan.Taken.Contains(i) || way.Contains(i) || i == over || !wished && plan.LeftFor(i) > 0 && n.Links.Any(to => to < 0 || plan.Wished.Contains(to)));
            if (lit > 0) Put(UpgradeArt.Sprites[n.Beneath ? "hglow" : "glow"], n.X, n.Y, size * (2.1f + 1.6f * hit), Math.Min(1, lit * 0.75f + hit) * seen);
            if (lit < 1) Put(dim ? NodeLooks[i].Dim : NodeLooks[i].Dark, n.X, n.Y, size, seen, open ? 0xFFFFFFu : 0xA8A8A8u);
            Put(NodeLooks[i].Lit, n.X, n.Y, size, lit * seen);
            if (_found is { } sought && sought.Contains(i)) Put(UpgradeArt.Sprites["ring"], n.X, n.Y, size * (1.5f + 0.1f * MathF.Sin(_time * 4.5f)), 1);
        }
    }

    readonly record struct TreeSize(float W, float H);
    readonly TreeSize[] _sizes = new TreeSize[UpgradeArt.Atlases];

    void DrawShards(Fit fit, UpgradesPlan plan, TreeButtonOf button)
    {
        int total = plan.State.Total, rest = total % Upgrades.ShardsEach;
        bool full = Upgrades.Points(total) >= Upgrades.MostPoints;
        const float mid = 1771;
        Slice(fit, "seal_tip", TreeShards);
        Middle(fit, "Hollow Shards for points", mid, 807, 19, 0x8CABB9);
        Middle(fit, total.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), mid, 831, 21, 0xC9F1FF);
        Box bar = new(1660, 862, 222, 14);
        Frame(fit, bar, 0x36627D, 0x020305);
        fit.Image(Picture("tree_bar"), bar.X + 1, bar.Y + 1, (bar.W - 2) * (full ? 1 : rest / (float)Upgrades.ShardsEach), bar.H - 2, 1);
        Middle(fit, full ? "All points earned" : $"{Upgrades.ShardsEach - rest} to the next point", mid, 881, 19, 0x8CABB9);
        string no = plan.NoRebirth;
        button(TreeRebirth, "Rebirth", AskForRebirth, no.Length == 0 && _treeWait == 0);
        (string Text, bool Met)[] needs = plan.State.Reborn < Upgrades.MostReborn ? plan.Needs : [];
        if (needs.Any(n => !n.Met)) { for (int i = 0; i < needs.Length; i++) Middle(fit, needs[i].Text, mid, 978 + 25 * i, 17, needs[i].Met ? 0x6F8A98u : 0xC6B69Fu); return; }
        List<string> under = Wrap(no.Length > 0 ? no : $"Reborn {plan.State.Reborn} of {Upgrades.MostReborn} times", 222, 17);
        for (int i = 0; i < under.Count; i++) Middle(fit, under[i], mid, (under.Count > 1 ? 992 : 1002) + 20 * i, 17, 0xC6B69F);
    }

    delegate void TreeButtonOf(Box b, string text, Action action, bool works = true);

    void Middle(Fit fit, string text, float x, float y, float size, uint rgb, float alpha = 1) => Write(fit, text, x - WidthOf(text, size) / 2, y, rgb, alpha, size: size);

    List<(string Text, int Kind, float High)> ListRows(UpgradesPlan plan)
    {
        List<(string, int)> stats = UpgradesText.Stats(plan);
        List<(string Text, int Kind, float High)> rows = [];
        if (stats.Count == 0) { rows.Add(("Allocate an upgrade to see what it changes.", 4, 30)); return rows; }
        bool keys = stats.Any(s => s.Item2 == 2), rest = false;
        foreach ((string text, int kind) in stats)
        {
            if (kind == 0 && keys && !rest) { rest = true; rows.Add(("Other upgrades", 3, 54)); }
            if (kind == 2) { rows.Add((text, 2, 38)); continue; }
            List<string> lines = Wrap(text, TreeList.W - 60, 19);
            for (int i = 0; i < lines.Count; i++) rows.Add((lines[i], kind, i == lines.Count - 1 ? 32 : 26));
        }
        return rows;
    }

    Box ListBox(UpgradesPlan plan) => TreeList with { H = Math.Min(TreeList.H, 82 + ListRows(plan).Sum(r => r.High)) };

    void DrawList(Fit fit, UpgradesPlan plan)
    {
        List<(string Text, int Kind, float High)> rows = ListRows(plan);
        float all = rows.Sum(r => r.High), seen = Math.Min(TreeList.H - 82, all), x = TreeList.X + 28;
        _listAt = Math.Clamp(_listAt, 0, all - seen);
        Slice(fit, "seal_tip", TreeList with { H = seen + 82 });
        Caps(fit, "Your Reliquary", x, TreeList.Y + 14, Gold, size: 26);
        float y = TreeList.Y + 62 - _listAt, top = TreeList.Y + 60, foot = top + seen + 2;
        foreach ((string text, int kind, float high) in rows)
        {
            if (y >= top && y + high <= foot + 1) // whole lines only, there is no clipping to lean on
            {
                if (kind == 3) Caps(fit, text, x, y + 14, Gold, size: 24);
                else if (kind == 2) Caps(fit, text, x, y + 4, 0xA0D3E9, size: 23);
                else Write(fit, text, x, y, kind == 4 ? Pale : Blue, size: 19);
            }
            y += high;
        }
        if (all <= seen) return;
        float rail = seen - 4, part = Math.Max(40, rail * seen / all);
        Frame(fit, new(TreeList.X + TreeList.W - 20, top, 9, rail), 0x1E3040, 0x030406);
        fit.Image(Picture("tree_bar"), TreeList.X + TreeList.W - 18, top + (rail - part) * _listAt / (all - seen), 5, part, 0.9f);
    }

    void DrawTreeTip(Fit fit, UpgradesPlan plan, int node)
    {
        const float w = 540;
        UpgradesText.Tip tip = UpgradesText.Of(plan, node);
        bool cold = Upgrades.All[node].Beneath;
        List<string> lines = [.. tip.Lines.SelectMany(l => Wrap(l, w - 48, 20))];
        float high = 16 + 38 + (tip.Sub.Length > 0 ? 24 : 0) + 24 + 27 * lines.Count + (tip.Note.Length > 0 ? 29 : 0) + 42;
        (float x, float y) = _view.ToScreen(Upgrades.All[node].X, Upgrades.All[node].Y);
        float away = _view.SizeOf(node) / 2 * _view.Zoom + 16;
        x = x > 1000 ? x - away - w : x + away; x = Math.Clamp(x, _view.Screen.Left + 16, _view.Screen.Right - 16 - w); y = Math.Clamp(y - high / 2, 16, 1064 - high);
        float mid = x + w / 2;
        Slice(fit, "seal_tip", new(x, y, w, high), 1, cold ? 0xFFE6CCu : 0xFFFFFFu);
        y += 10;
        Caps(fit, tip.Title, mid, y, cold ? TreeCold : TreeGold, most: w - 40, centred: true); y += 38;
        if (tip.Sub.Length > 0) { Middle(fit, tip.Sub, mid, y, 18, 0x7C9AA9); y += 24; }
        fit.Image(Picture("seal_rule"), mid - 182, y + 6, 363, 13, 1, cold ? 0xFFD8B0u : 0xFFFFFFu); y += 24;
        foreach (string line in lines) { Middle(fit, line, mid, y, 20, Blue); y += 27; }
        if (tip.Note.Length > 0) { Middle(fit, tip.Note, mid, y + 2, 18, 0x7C9AA9); y += 29; }
        Middle(fit, tip.Message, mid, y + 9, 18, tip.Bad ? TreeRust : TreeSand);
    }

    void DrawRebirth(IOverlayDraw ui, Fit fit, bool free, float mx, float my, float width, float height, ref Action? click)
    {
        ui.CanvasRect(0, 0, width, height, 0xB0040302, true);
        Slice(fit, "seal_tip", AskRebirth, 1, 0xFFE6CC);
        const float mid = 960;
        Caps(fit, "Rebirth", mid, 348, 0xEAE0CF, size: 36, centred: true);
        float y = 414;
        foreach (string line in Wrap("The Reliquary closes over everything you have taught it and opens deeper.", 540, 20)) { Middle(fit, line, mid, y, 20, 0xA8C9D8); y += 27; }
        y += 12;
        foreach (string line in (string[])["Your tree is emptied and 20 points are spent.", "Points above 20 stay with you."]) { Middle(fit, line, mid, y, 20, 0x5A70D0); y += 27; }
        y += 12;
        foreach (string line in (string[])["You gain 1 Hollow Point for what lies beneath.", "It is never lost, whatever you do to the tree above."]) { Middle(fit, line, mid, y, 20, 0xDEC9A9); y += 27; }
        bool yes = free && RebirthYes.Has(mx, my), no = free && RebirthNo.Has(mx, my);
        TreeButton(fit, RebirthYes, "Rebirth", true, yes); TreeButton(fit, RebirthNo, "Not Yet", true, no);
        if (yes) click = Reborn; else if (no) click = () => _rebirthAsk = false;
    }

    /// <summary>The search field while it is typed in: LECE's own, laid over the drawn one.</summary>
    void DrawSearchField(IOverlayDraw ui, float width, float height)
    {
        bool done = TypeIn(ui, Whole(ui, width, height), _searchBox, "tree-search", 20, 24, ref _search, ref _focusSearch, ref _cutSearch);
        Seek();
        if (done) _context!.Scheduler.RunOnGameThread(() => EndSearch(false));
    }
}
