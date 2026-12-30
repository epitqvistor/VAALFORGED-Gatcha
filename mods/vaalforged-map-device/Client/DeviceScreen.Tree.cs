using System.Text.RegularExpressions;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The Eight Roads: our own tree of the Atlas on one page, drawn as the game draws its own. Points are planned here and taken by the server.</summary>
internal sealed partial class DeviceScreen
{
    const float MiddleX = 960, MiddleY = 556, Home = .10638f, Nearest = 1, FarX = 8800, FarY = 5000;
    const uint Night = 0x090B12, Lit = 0x8FC0FF, Bronze = 0xB98A45, Cost = 0xCF7460, Added = 0xB9D0FF;

    readonly HashSet<int> _plan = [], _drop = [];
    HashSet<int> _taken = [];
    RoadArt _roads;
    (float X, float Y, float Z) _view = (0, 0, Home), _aim = (0, 0, Home);
    /// <summary>A flight of the view from one place to another; it draws back a little on a long way.</summary>
    ((float X, float Y, float Z) From, (float X, float Y, float Z) To, float At, float Long, float Lift)? _trip;
    Stage _treeFrom;
    /// <summary>The heart whose mastery is open, or -1.</summary>
    int _heart = -1;
    int _overNode = -1, _pressedNode = -1, _overPlate = -1, _overName = -1;
    HashSet<int> _path = [];
    HashSet<int>? _found;
    string _search = "";
    bool _dragged, _held, _wasHeld, _stats;
    float _pressing, _statsDown;
    readonly float[] _glow = new float[Roads.Nodes.Length], _hits = new float[Roads.Nodes.Length], _plateGlow = new float[Roads.Plates.Length], _flash = new float[4];
    readonly List<(int Plate, float X, float Y, float W, float H)> _names = [];
    int _stonesSeen = -1;

    bool Has(int i) => i == 0 || (_taken.Contains(i) ? !_drop.Contains(i) : _plan.Contains(i));
    int[] Held_ => [.. _taken.Where(i => !_drop.Contains(i)).Concat(_plan).Where(i => i != 0)];
    int Stones => _menu!.Keys.Stones;
    int Free() => _menu!.Points - Roads.Price(Held_);
    /// <summary>The choice that is taken into a heart, or null.</summary>
    RoadNode? ChosenIn(int heart) => Roads.Masteries.TryGetValue(heart, out RoadMastery? m) && m.Choices.FirstOrDefault(Has) is > 0 and var i ? Roads.Nodes[i] : null;

    void OpenTree()
    {
        if (_stage == Stage.Tree) return;
        _treeFrom = _stage is Stage.Region or Stage.Threshold ? Stage.Region : Stage.World;
        (_view, _aim, _trip, _heart) = ((0, 0, .15f), (0, 0, Home), null, -1);
        Go(Stage.Tree);
    }

    /// <summary>The server's word on what is taken: what was only planned is gone when it came true, and stays when it was refused.</summary>
    void Learn(DeviceMenu now)
    {
        HashSet<int> tree = [.. now.Tree.Where(i => i > 0 && i < Roads.Nodes.Length)];
        if (!tree.SetEquals(_taken))
        {
            foreach (int i in tree) if (!_taken.Contains(i) && _stage == Stage.Tree) _hits[Roads.Nodes[i] is { Type: 'M' } choice ? choice.Host : i] = 1;
            _taken = tree; _plan.Clear(); _drop.Clear(); Changed();
        }
        if (_stonesSeen >= 0) for (int i = 0; i < 4; i++) if ((now.Keys.Stones & ~_stonesSeen >> i & 1) != 0) _flash[i] = 1;
        _stonesSeen = now.Keys.Stones;
    }

    // ---- planning

    static string Points(int n) => $"{n} point{(n == 1 ? "" : "s")}";

    /// <summary>What a click on a node would do: the nodes it takes, the one of the same mechanic or mastery it gives back for them (or -1), whether it can be done, and what to say about it.</summary>
    (int[] Way, int Instead, bool Can, string Says) Plan(int node)
    {
        RoadNode n = Roads.Nodes[node];
        (int[], int, bool, string) No(string why) => ([], -1, false, why);
        if (Roads.Shut(n, Stones)) return No($"Opens with the {Thresholds.All[n.Land].Stone}");
        HashSet<int> held = [.. Held_];
        if (Has(node)) return Roads.Sound([.. held.Where(i => i != node)]) ? ([], -1, true, n.Cost > 1 ? $"Click to refund {n.Cost} points" : "Click to refund this point") : No("Other passives depend on this one");
        if (n.Type == 'C' && held.Count(i => Roads.Nodes[i].Type == 'C') >= Roads.Crowns) return No("You already hold two crowns. Refund one to take this");
        if (n.Type == 'C' && !Roads.Earns(n, Has)) return No($"Needs one keystone of {n.Arm} first");
        if (n.Type == 'M' && !Roads.Seated(n, Has)) return No($"Needs a notable or a keystone of {n.Arm} first");
        int rival = Roads.Rival(n, Has);
        int[] way = Roads.Way(node, i => i != rival && Has(i), Stones);
        if (way.Length == 0) return No("No road leads here yet");
        if (rival >= 0 && !Roads.Sound([.. held.Where(i => i != rival).Union(way)])) return No($"Refund what hangs on {Roads.Nodes[rival].Name} first");
        int price = Roads.Price(way), free = Free();
        if (price > free + (rival >= 0 ? Roads.Nodes[rival].Cost : 0)) return No($"Needs {Points(price)}, you have {Math.Max(0, free)}");
        return (way, rival, true, rival >= 0 ? $"Click to take this instead of {Roads.Nodes[rival].Name}" : way.Length > 1 ? $"Click to allocate the path ({price} points)" : n.Cost > 1 ? $"Click to allocate ({n.Cost} points)" : "Click to allocate");
    }

    void Click(int node)
    {
        if (node < 1 || _asked) return;
        if (Roads.Masteries.ContainsKey(node)) { (_heart, _path) = (node, []); return; }
        Press(node);
    }

    void Press(int node)
    {
        if (node < 1 || _asked) return;
        var (way, instead, can, _) = Plan(node);
        if (!can) return;
        if (Has(node)) Give(node);
        else { if (instead >= 0) Give(instead); foreach (int i in way) if (!_drop.Remove(i)) _plan.Add(i); }
        Changed();
        void Give(int i) { if (!_plan.Remove(i)) _drop.Add(i); }
    }

    /// <summary>The way that shows under the pointer belongs to the nodes as they were.</summary>
    void Changed() { int over = _overNode; _overNode = -1; _path = []; Point(over); }

    void Point(int node)
    {
        if (node == _overNode) return;
        _overNode = node;
        _path = node > 0 && _heart < 0 && !Has(node) && Plan(node) is { Can: true } plan ? [.. plan.Way] : [];
    }

    void Apply() { _waits = Patience; (_asked, _says, _heart) = (true, 0, -1); _context.Net.Send(new DeviceAsk("take", 0, 0, 0, [], Held_)); }

    void Seek(string text)
    {
        string what = text.Trim();
        bool Speaks(RoadNode n) => (n.Name + " " + n.Arm + " " + string.Join(' ', n.Lines.Select(l => l.Text))).Contains(what, StringComparison.OrdinalIgnoreCase);
        // A choice of a mastery is found on its heart.
        _found = what.Length == 0 ? null : [.. Roads.Nodes.Where(n => n.Index > 0 && Speaks(n)).Select(n => n.Type == 'M' ? n.Host : n.Index)];
        _heart = -1;
    }

    // ---- the view

    static (float, float, float) Kept((float X, float Y, float Z) v)
    {
        float z = Math.Clamp(v.Z, Home, Nearest);
        if (z <= Home * 1.002f) return (0, 0, Home);   // the whole tree always stands in the middle
        float Room(float far, float page) => Math.Max(0, far - page * .42f / z);
        return (Math.Clamp(v.X, -Room(FarX, 1920), Room(FarX, 1920)), Math.Clamp(v.Y, -Room(FarY, 1080), Room(FarY, 1080)), z);
    }

    void Fly(float x, float y, float z)
    {
        float far = MathF.Sqrt((x - _view.X) * (x - _view.X) + (y - _view.Y) * (y - _view.Y));
        (_heart, _aim) = (-1, (x, y, z));
        Point(-1);
        _trip = (_view, (x, y, z), 0, .65f + Math.Min(.6f, far / 14000), Math.Min(1, far * Math.Min(_view.Z, z) / 2600));
    }

    void FlyTo(RoadPlate p) => Fly(p.X, p.Y + (p.Side == 't' ? -90 : 90), .43f);

    (float X, float Y) OnPage(float x, float y) => (MiddleX + (x - _view.X) * _view.Z, MiddleY + (y - _view.Y) * _view.Z);

    static float SizeOf(RoadNode n) => n.Large ? 262 : n.Type switch { 's' => 104, 'N' => 172, 'P' => 186, 'K' => 236, 'C' => 330, 'J' => 184, _ => 300 };

    int NodeAt(float x, float y)
    {
        int best = -1; float near = float.MaxValue;
        foreach (RoadNode n in Roads.Nodes)
        {
            if (n.Index == 0 || n.Type == 'M') continue;
            var (px, py) = OnPage(n.X, n.Y);
            float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
            if (far < Math.Max(8, SizeOf(n) / 2 * (Roads.Masteries.ContainsKey(n.Index) ? 1.34f : 1) * _view.Z) && far < near) (near, best) = (far, n.Index);
        }
        return best;
    }

    int PlateAt(float x, float y)
    {
        float wx = (x - MiddleX) / _view.Z + _view.X, wy = (y - MiddleY) / _view.Z + _view.Y;
        return Array.FindIndex(Roads.Plates, p => (p.X - wx) * (p.X - wx) + (p.Y - wy) * (p.Y - wy) < p.Radius * p.Radius);
    }

    int NameAt(float x, float y) { foreach (var n in _names) if (MathF.Abs(x - n.X) < n.W / 2 + 10 && MathF.Abs(y - n.Y) < n.H / 2 + 7) return n.Plate; return -1; }

    /// <summary>One frame of the tree: the view glides to where it is wanted, light comes and goes.</summary>
    void StepTree(float dt)
    {
        if (_trip is { } t)
        {
            float at = Math.Min(1, t.At + dt / t.Long), u = at < .5f ? 4 * at * at * at : 1 - MathF.Pow(-2 * at + 2, 3) / 2;
            float z = MathF.Exp(MathF.Log(t.From.Z) + (MathF.Log(t.To.Z) - MathF.Log(t.From.Z)) * u - MathF.Sin(MathF.PI * u) * t.Lift * .9f);
            _view = at >= 1 ? t.To : (t.From.X + (t.To.X - t.From.X) * u, t.From.Y + (t.To.Y - t.From.Y) * u, Math.Max(Home, z));
            _trip = at >= 1 ? null : t with { At = at };
        }
        else
        {
            float f = 1 - MathF.Exp(-dt * 13);
            _view = Kept((_view.X + (_aim.X - _view.X) * f, _view.Y + (_aim.Y - _view.Y) * f, _view.Z * MathF.Pow(_aim.Z / _view.Z, f)));
        }
        _pressing += dt;
        for (int i = 1; i < _glow.Length; i++) { _glow[i] = Toward(_glow[i], _taken.Contains(i) && !_drop.Contains(i) ? 1 : 0, dt * 3.5f); _hits[i] = Math.Max(0, _hits[i] - dt * 1.5f); }
        for (int i = 0; i < _plateGlow.Length; i++) _plateGlow[i] = Toward(_plateGlow[i], Array.Exists(Roads.Plates[i].Nodes, n => _glow[n] > 0) ? 1 : 0, dt * 2);
        for (int i = 0; i < 4; i++) _flash[i] = Math.Max(0, _flash[i] - dt * .62f);
    }

    void Steer(bool live, OverlayCanvasInput mouse)
    {
        float scale = Math.Max(.01f, _scale);
        bool panel = _heart >= 0 && Over(_heartAt.X, _heartAt.Y, PanelWide, _heartAt.H);
        bool open = live && _at.Y > 74 && !panel && !(_stats && Over(StatsX, StatsY, StatsW, _statsHigh)) && !(Changes && Over(ToolsX, 58, ToolsW, 52)) && !(Zoomed && Over(HomeX, HomeY, 180, 52)) && Over(0, 0, 1920, 1080) || _dragged;
        if (live && mouse.LeftClicked && open)
        {
            (_pressedNode, _pressing, _wasHeld, _dragged) = (NodeAt(_at.X, _at.Y), 0, false, false); _press = _at; _pressed_ = true;
            if (_heart >= 0) { _heart = -1; if (_pressedNode < 0) _pressed_ = false; }
        }
        if (_pressed_ && mouse.IsDragging && (_dragged || MathF.Abs(_at.X - _press.X) + MathF.Abs(_at.Y - _press.Y) > 6))
        {
            if (!_dragged) { _dragged = true; Point(-1); }
            _trip = null;
            _view = _aim = Kept((_view.X - mouse.DragDeltaX / scale / _view.Z, _view.Y - mouse.DragDeltaY / scale / _view.Z, _view.Z));
        }
        // A press counts when the button is let go, so that the tree can be dragged from a node too.
        _wasHeld |= _held;
        if (_pressed_ && !_held && (_wasHeld || _pressing > .25f))
        {
            if (!_dragged && live) { if (_pressedNode > 0) Click(_pressedNode); else if (NameAt(_press.X, _press.Y) is >= 0 and var plate) FlyTo(Roads.Plates[plate]); }
            (_pressed_, _dragged) = (false, false);
        }
        if (_stats && live && Over(StatsX, StatsY, StatsW, _statsHigh)) _statsDown = Math.Max(0, _statsDown - mouse.Wheel * 60);
        else if (open && MathF.Abs(mouse.Wheel) > .001f)
        {
            // What lies under the pointer stays there.
            if (_trip is not null) (_trip, _aim) = (null, _view);
            float z = Math.Clamp(_aim.Z * MathF.Exp(mouse.Wheel * .17f), Home, Nearest), wx = _aim.X + (_at.X - MiddleX) / _aim.Z, wy = _aim.Y + (_at.Y - MiddleY) / _aim.Z;
            _aim = Kept((wx - (_at.X - MiddleX) / z, wy - (_at.Y - MiddleY) / z, z));
            _heart = -1;
            Point(-1);
        }
        bool looks = open && !_dragged && _trip is null;
        if (!_dragged) Point(looks ? NodeAt(_at.X, _at.Y) : -1);
        _overName = looks && _overNode < 0 ? NameAt(_at.X, _at.Y) : -1;
        _overPlate = !looks ? -1 : _overName >= 0 ? _overName : _overNode > 0 ? Roads.Nodes[_overNode].Seat : PlateAt(_at.X, _at.Y);
    }
    (float X, float Y) _press; bool _pressed_; float _scale = 1;

    // ---- drawing

    /// <summary>A colour of a circle: its hue, how much of it (1 all), how light, both in the measures of the preview.</summary>
    static uint Tone(RoadPlate p, float light, float much = 1)
    {
        float s = p.Colour / 100 * much, l = Math.Clamp(light / 100, 0, 1), a = s * Math.Min(l, 1 - l);
        uint One(float n) { float k = (n + p.Hue / 30) % 12; return (uint)Math.Clamp((l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))) * 255 + .5f, 0, 255); }
        return One(0) << 16 | One(8) << 8 | One(4);
    }

    void TreePage(Pen pen, bool live, DeviceMenu menu)
    {
        pen.Fill(0, 0, 1920, 1080, Night);
        if (!RoadsReady) { pen.Text(_roads.Problem is null ? "The roads are drawing near" : "The tree's pictures could not be loaded from the game", 960, 560, 30, Soft, caps: true, place: 0); return; }
        Steer(live, _mouse);
        float z = _view.Z;
        int[] held = Held_;
        int free = menu.Points - Roads.Price(held);
        Ground(pen, z);
        Edges(pen, z);
        var (sx, sy) = OnPage(0, 0);
        float wide = 996 * z;
        if (Seen(sx, sy, wide)) pen.Round("start " + Math.Clamp((int)MathF.Log2(1194 / Math.Max(1, wide * pen.Across)), 0, 2), sx, sy, wide, 1032 * z);
        foreach (RoadNode n in Roads.Nodes) if (n.Index > 0 && n.Type != 'M') Node(pen, n, z, free);
        if (_found is not null) { pen.Fill(0, 0, 1920, 1080, 0x04060B, .72f); foreach (int i in _found) Node(pen, Roads.Nodes[i], z, free); }
        // The Cube turns in the middle.
        else if (Seen(sx, sy, wide)) _roads.Cube?.Draw(pen, _context.Game.Overlay, _time, sx, sy, 372 * z);
        for (int i = 0; i < 4; i++) if (_flash[i] > 0 && Roads.Nodes.FirstOrDefault(n => n.Type == 'H' && n.Land == i) is { } hub)
            foreach (RoadNode n in Roads.Nodes.Where(n => n.Locked && n.Land == i))
            {
                float far = MathF.Sqrt((n.X - hub.X) * (float)(n.X - hub.X) + (n.Y - hub.Y) * (float)(n.Y - hub.Y)), a = Math.Max(0, 1 - MathF.Abs((1 - _flash[i]) * 5200 - far) / 620);
                if (a > 0) { var (x, y) = OnPage(n.X, n.Y); pen.Round("soft", x, y, 900 * z, 900 * z, a, 0x5F9BFF); }
            }
        Names(pen, z, held);
        Tools(pen, live, held, free);
        Heart(pen, live);
    }

    /// <summary>Under each circle lies a disc of its colour with a worn rim.</summary>
    void Ground(Pen pen, float z)
    {
        for (int i = 0; i < Roads.Plates.Length; i++)
        {
            RoadPlate p = Roads.Plates[i];
            var (x, y) = OnPage(p.X, p.Y);
            float r = p.Radius * z, lit = _plateGlow[i], over = i == _overPlate ? 1 : 0, w = Math.Max(8 * z, 1.1f);
            if (!Seen(x, y, r * 1.1f)) continue;
            pen.Round("plate", x, y, 2 * r, 2 * r, 1, Tone(p, 17 + 5 * lit + 5 * over, .72f));
            pen.Circle(x, y, r, Tone(p, 4), .9f, false, w * 2.6f);
            pen.Circle(x, y, r, Tone(p, 46), .62f + .3f * Math.Max(lit, over), false, w);
            if (p.Inner <= 0) continue;
            pen.Circle(x, y, (p.Radius - 34) * z, Tone(p, 40), .3f, false, w * .5f);
            pen.Circle(x, y, p.Outer * z, Tone(p, 3), .34f, false, w * 4);
        }
        foreach (RoadNode n in Roads.Nodes) if (n.Type == 'H')
        {
            var (x, y) = OnPage(n.X, n.Y);
            if (Seen(x, y, 460 * z)) pen.Round("hub " + Math.Clamp((int)MathF.Log2(440 / Math.Max(1, 460 * z * pen.Across)), 0, 2), x, y, 460 * z, 460 * z);
        }
    }

    static bool Seen(float x, float y, float size) => x > -size && y > -size && x < 1920 + size && y < 1080 + size;

    /// <summary>A line of the tree, from one of its points to another; what lies wholly outside of the page is left out.</summary>
    void Stroke(Pen pen, (float X, float Y) a, (float X, float Y) b, uint rgb, float alpha, float thick)
    {
        var (x0, y0) = OnPage(a.X, a.Y); var (x1, y1) = OnPage(b.X, b.Y);
        if (Math.Max(x0, x1) < -thick || Math.Min(x0, x1) > 1920 + thick || Math.Max(y0, y1) < -thick || Math.Min(y0, y1) > 1080 + thick) return;
        pen.Line(x0, y0, x1, y1, rgb, alpha, thick);
    }

    /// <summary>A part of a ring, from one angle to another.</summary>
    static void Arc(Pen pen, float x, float y, float r, float from, float to, uint rgb, float a, float thick)
    {
        int steps = Math.Clamp((int)((to - from) * r / 6), 2, 18);
        float px = x + r * MathF.Cos(from), py = y + r * MathF.Sin(from);
        for (int i = 1; i <= steps; i++)
        {
            float t = from + (to - from) * i / steps, qx = x + r * MathF.Cos(t), qy = y + r * MathF.Sin(t);
            // Each part reaches a little into the next, or thin gaps show on the outer edge.
            float more = a < 1 ? 0 : thick * (to - from) / steps * .26f / MathF.Max(.001f, MathF.Sqrt((qx - px) * (qx - px) + (qy - py) * (qy - py))), dx = (qx - px) * more, dy = (qy - py) * more;
            pen.Line(px - dx, py - dy, qx + dx, qy + dy, rgb, a, thick);
            (px, py) = (qx, qy);
        }
    }

    static readonly float[] Lengths = [.. Roads.Edges.Select(e => MathF.Sqrt(MathF.Pow(Roads.Nodes[e.From].X - Roads.Nodes[e.To].X, 2) + MathF.Pow(Roads.Nodes[e.From].Y - Roads.Nodes[e.To].Y, 2)))];

    void Edges(Pen pen, float z)
    {
        float fat = Math.Max(1.7f, .21f / z) * z;
        Span<(float X, float Y)> at = stackalloc (float, float)[17];
        for (int pass = 0; pass < 4; pass++) for (int k = 0; k < Roads.Edges.Length; k++)
        {
            RoadEdge e = Roads.Edges[k];
            RoadNode a = Roads.Nodes[e.From], b = Roads.Nodes[e.To];
            var (mx, my) = OnPage((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);
            if (!Seen(mx, my, Lengths[k] * z + 20)) continue;
            float lit = Math.Min(e.From == 0 ? 1 : _glow[e.From], e.To == 0 ? 1 : _glow[e.To]);
            bool planned = lit < 1 && (Has(e.From) || _path.Contains(e.From)) && (Has(e.To) || _path.Contains(e.To));
            if (pass == 3 && lit <= 0 && !planned) continue;
            bool shut = Closed(a) || Closed(b);
            int parts = 1; at[0] = (a.X, a.Y);
            if (e.Bend.Length == 4)
            {
                parts = Math.Clamp((int)(Lengths[k] * z / 14), 2, 16);
                for (int i = 1; i < parts; i++) at[i] = RoadArt.Bend((a.X, a.Y), (e.Bend[0], e.Bend[1]), (e.Bend[2], e.Bend[3]), (b.X, b.Y), i / (float)parts);
            }
            at[parts] = (b.X, b.Y);
            void Draw(Span<(float X, float Y)> p, uint rgb, float alpha, float thick) { for (int i = 0; i < parts; i++) Stroke(pen, p[i], p[i + 1], rgb, alpha, thick * fat); }
            switch (pass)
            {
                case 0: Draw(at, 0, .63f, 12); break;
                case 1: Draw(at, shut ? 0x4D4840u : 0x8F7F58, 1, 7); break;
                case 2: Draw(at, shut ? 0x100F0Du : 0x2A2417, 1, 3.6f); break;
                default:
                    if (planned) { Draw(at, 0x4A78FF, .19f, 15); Draw(at, 0x8FA9E6, 1, 7); Draw(at, 0xDFE8FF, 1, 3); }
                    if (lit <= 0) break;
                    Draw(at, 0x2F6BFF, .17f * lit, 24); Draw(at, 0x3F86FF, .44f * lit, 13); Draw(at, 0x5AA2FF, lit, 7.5f); Draw(at, 0xEEF6FF, lit, 3.4f);
                    // Light runs along what is taken.
                    float run = (_time * 190 / Math.Max(1, Lengths[k]) + k * .37f) % 2.4f;
                    if (lit < 1 || run >= 1 || _found is not null) break;
                    var here = e.Bend.Length == 4 ? RoadArt.Bend((a.X, a.Y), (e.Bend[0], e.Bend[1]), (e.Bend[2], e.Bend[3]), (b.X, b.Y), run) : (a.X + (b.X - a.X) * run, a.Y + (b.Y - a.Y) * run);
                    var (x, y) = OnPage(here.Item1, here.Item2); float s = Math.Max(46 * z, 12);
                    pen.Round("soft", x, y, s, s, MathF.Sin(run * MathF.PI) * .9f, 0xBBDCFF);
                    break;
            }
        }
    }

    bool Closed(RoadNode n) => Roads.Shut(n, Stones) || n.Type == 'K' && !Has(n.Index) && Roads.Rival(n, Has) >= 0;

    void Node(Pen pen, RoadNode n, float z, int free)
    {
        var (x, y) = OnPage(n.X, n.Y);
        float size = SizeOf(n) * z;
        if (!Seen(x, y, size)) return;
        int i = n.Index;
        bool heart = Roads.Masteries.TryGetValue(i, out RoadMastery? mastery), taken = _taken.Contains(i) && !_drop.Contains(i), over = i == _overNode || i == _heart, planned = !taken && (_plan.Contains(i) || _path.Contains(i) || over),
            shut = Closed(n) && !taken, near = !taken && !planned && !shut && n.Near.Any(j => Has(j) && Roads.Nodes[j].Type != 'C');
        if (_glow[i] > 0 && n.Type != 's' || _hits[i] > 0) { float halo = size * (1.6f + 1.3f * _hits[i]); pen.Round("soft", x, y, halo, halo, Math.Min(1, _glow[i] * .55f + _hits[i]), 0x4C86FF); }
        int state = taken ? 2 : planned || near ? 1 : 0;
        if (heart) Teeth(pen, mastery!, x, y, size * (n.Type == 'C' ? .7f : .6f), (n.Type == 'C' ? 20 : 17) * z);
        if (n.Type == 'H')
        {
            pen.Round("road Slot", x, y, size, size);
            pen.Round(StonePicture(n.Land, Set(n.Land)), x, y, size * .66f, size * .66f, Set(n.Land) ? 1 : .55f);
            if (taken || planned) { pen.Circle(x, y, size * .53f, taken ? 0x3F86FFu : 0x8FA9E6, .38f, false, Math.Max(16 * z, 2)); pen.Circle(x, y, size * .53f, taken ? 0xA9D0FFu : 0x8FA9E6, 1, false, Math.Max(5 * z, 1.4f)); }
        }
        else if (n.Type == 'J') pen.Piece(_roads.FrameOf(3, state, size * pen.Across), x - size / 2, y - size / 2, size, size);
        else
        {
            int t = RoadArt.Types.IndexOf(n.Type);
            if (n.Type == 'C') CrownStar(pen, x, y, size, taken, shut, z);
            if (n.Type == 'P') Thorns(pen, x, y, size, taken, z);
            bool dead = shut && !over;
            pen.Piece(_roads.IconOf(n, size * pen.Across), x - size / 2, y - size / 2, size, size, 1, dead ? 0x50504Eu : state == 2 ? 0xFFFFFFu : state == 1 ? 0xEAEAEAu : 0xCCCCCC);
            pen.Piece(_roads.FrameOf(RoadArt.Frames[t], dead ? 0 : state, size * pen.Across), x - size / 2, y - size / 2, size, size, 1, dead ? 0x8C8C8Cu : 0xFFFFFF);
        }
        if (over || _found?.Contains(i) == true) pen.Circle(x, y, size * (heart ? n.Type == 'C' ? .79f : .69f : n.Type == 'P' ? .64f : n.Type == 'C' ? .66f : .56f), 0xFFE2A4, 1, false, Math.Max(7 * z, 1.8f));
        if (n.Cost > 1 && z > .2f)
        {
            float cy = y + size * (n.Type == 'P' ? .56f : .5f), r = (n.Type == 'C' ? 40 : 29) * z;
            pen.Circle(x, cy, r, 0x0B0A0A, 1); pen.Circle(x, cy, r, taken ? Lit : n.Type == 'P' ? 0x8E3529 : Bronze, 1, false, Math.Max(5 * z, 1.2f));
            pen.Text(n.Cost.ToString(), x, cy, (n.Type == 'C' ? 50 : 36) * z, 0xFFE7AE, caps: true, place: 0, dark: 0);
        }
    }

    /// <summary>The crown's own sixteen points, under its frame.</summary>
    static void CrownStar(Pen pen, float x, float y, float size, bool taken, bool shut, float z)
    {
        uint edge = taken ? Lit : shut ? 0x5A4C33u : 0xC99A50, fill = pen.Ink(taken ? 0x16306Eu : 0x14100A, 1);
        float px = 0, py = 0;
        for (int pass = 0; pass < 2; pass++) for (int j = 0; j <= 16; j++)
        {
            float a = j * MathF.PI / 8, r = size * (j % 2 == 1 ? .505f : .63f), qx = x + r * MathF.Cos(a), qy = y + r * MathF.Sin(a);
            if (j > 0 && pass == 0) Triangle(pen, (x, y), (px, py), (qx, qy), fill);
            else if (j > 0) pen.Line(px, py, qx, qy, edge, 1, Math.Max(11 * z, 1.2f));
            (px, py) = (qx, qy);
        }
    }

    static void Triangle(Pen pen, (float X, float Y) a, (float X, float Y) b, (float X, float Y) c, uint ink) =>
        pen.Ui.CanvasTriangle(pen.Left + a.X * pen.Across, pen.Top + a.Y * pen.Down, pen.Left + b.X * pen.Across, pen.Top + b.Y * pen.Down, pen.Left + c.X * pen.Across, pen.Top + c.Y * pen.Down, ink);

    /// <summary>A bargain wears a red ring with four points.</summary>
    static void Thorns(Pen pen, float x, float y, float size, bool taken, float z)
    {
        float o = size * .56f; uint red = taken ? 0xD8614Fu : 0xA83E2F;
        for (int j = 0; j < 4; j++)
        {
            float t = MathF.PI / 4 + j * MathF.PI / 2;
            (float, float) On(float angle, float r) => (x + MathF.Cos(angle) * r, y + MathF.Sin(angle) * r);
            Triangle(pen, On(t - .26f, o), On(t, size * .7f), On(t + .26f, o), pen.Ink(red, 1));
        }
        pen.Circle(x, y, o * .95f, 0x0B0708, 1, false, Math.Max(16 * z, 1.9f));
        pen.Circle(x, y, o * .95f, red, 1, false, Math.Max(10 * z, 1.2f));
    }

    /// <summary>The ring round a heart has one tooth for each choice of its mastery, and the chosen one shines.</summary>
    void Teeth(Pen pen, RoadMastery mastery, float x, float y, float r, float thick)
    {
        int[] all = mastery.Choices;
        int chosen = Array.FindIndex(all, Has);
        bool near = chosen < 0 && Roads.Seated(Roads.Nodes[all[0]], Has);
        pen.Circle(x, y, r, 0x07070B, 1, false, thick * 1.94f);
        for (int j = 0; j < all.Length; j++)
        {
            float t = -MathF.PI / 2 + j * MathF.Tau / all.Length, s = MathF.PI / all.Length - .09f;
            if (j == chosen) Arc(pen, x, y, r, t - s, t + s, 0x5F9BFF, .35f, thick * 2.6f);
            Arc(pen, x, y, r, t - s, t + s, j == chosen ? 0xD9E9FFu : chosen >= 0 ? 0x33476Eu : near ? 0xD9AD5Eu : 0x6F5732, 1, thick);
        }
    }

    /// <summary>The name of a circle stands above or under it, with what the tree gives it.</summary>
    void Names(Pen pen, float z, int[] held)
    {
        _names.Clear();
        for (int i = 0; i < Roads.Plates.Length; i++)
        {
            RoadPlate p = Roads.Plates[i];
            bool aside = p.LabelTo != 0 || p.LabelX != 0 || p.LabelY != 0, top = p.Side == 't';
            float f = Math.Min(32, 21 + Math.Max(0, z - Home) * 55) * (aside ? .88f : 1);
            var (x, y) = aside ? OnPage(p.X + p.LabelX, p.Y + p.LabelY) : OnPage(p.X, p.Y + (top ? -p.Radius : p.Y > 3000 ? 931 : p.Radius));
            if (!aside) y += top ? -f * .62f : f * .74f;
            if (y < 80 || y > 1074 || x < -300 || x > 2220) continue;
            int points = p.Nodes.Sum(n => Has(n) && n != 0 ? Roads.Nodes[n].Cost + (ChosenIn(n) is null ? 0 : 1) : 0), chance = Roads.Chance(p, held);
            string sub = chance > 0 ? $"{chance}%" : points == 0 ? "" : aside ? points.ToString() : Points(points);
            float name = pen.Wide(p.Name, f, caps: true), more = sub == "" ? 0 : pen.Wide(sub, f * .8f) + f * .4f, all = name + more;
            if (aside) x += p.LabelTo * all / 2;
            pen.Text(p.Name, x - all / 2, y, f, i == _overPlate ? 0xFFF6DCu : Tone(p, _plateGlow[i] > .5f ? 84 : 72), caps: true, dark: 1.4f);
            if (sub != "") pen.Text(sub, x - all / 2 + name + f * .4f, y, f * .8f, 0xA9C3F5, dark: 1.4f);
            _names.Add((i, x, y, all, f));
        }
    }

    // ---- what stands over it

    const float StatsX = 1316, StatsY = 76, StatsW = 560, StatsH = 930, ToolsX = 758, ToolsW = 404, HomeX = 1702, HomeY = 972;
    float _statsHigh;
    bool Changes => _plan.Count + _drop.Count > 0;
    bool Zoomed => _aim.Z > Home * 1.06f;

    void Tools(Pen pen, bool live, int[] held, int free)
    {
        pen.Fill(0, 0, 1920, 60, Night, .97f); pen.Image("down", 0, 60, 1920, 16, .97f, Night);
        pen.Text("The Eight Roads", 214, 34, 33, Head, caps: true);
        string crowns = "Crowns "; float at = 214 + pen.Wide("The Eight Roads", 33, caps: true) + 34;
        pen.Text(crowns, at, 38, 19, Soft); pen.Text($"{held.Count(i => Roads.Nodes[i].Type == 'C')} of {Roads.Crowns}", at + pen.Wide(crowns, 19) + 10, 38, 19, 0xE8B75C);
        pen.Image("road Points", 795, 10, 330, 47);
        pen.Text($"{Points(free)} left", 960, 33, 24, free > 0 ? 0xFFE7AEu : 0xB8A67Eu, caps: true, place: 0);
        pen.Fill(SearchX, SearchY, SearchW, SearchH, 0x05060A, .94f); pen.Frame(SearchX, SearchY, SearchW, SearchH, 0x6D5630, 1, 1);
        if (_found is not null) pen.Text($"{_found.Count} found", SearchX - 12, 35, 17, Soft, place: 1);
        if (Button(pen, live && !_asked, "Refund all", 1510, 8, can: held.Length > 0)) { _plan.Clear(); _drop.Clear(); foreach (int i in _taken) _drop.Add(i); _heart = -1; Changed(); }
        if (Button(pen, live, _stats ? "Hide stats" : "Show stats", 1702, 8)) (_stats, _statsDown) = (!_stats, 0);
        if (Changes)
        {
            if (Button(pen, live && !_asked, _asked ? "Applying" : "Apply points", ToolsX, 58, 210, can: free >= 0, gold: true)) Apply();
            else if (Button(pen, live && !_asked, "Cancel", ToolsX + 224, 58)) { _plan.Clear(); _drop.Clear(); _heart = -1; Changed(); }
        }
        if (Zoomed && Button(pen, live, "Whole tree", HomeX, HomeY)) Fly(0, 0, Home);
        Legend(pen, Math.Clamp((Home * 1.5f - _view.Z) / (Home * .4f), 0, 1));
        if (_stats) Sums(pen, held);
    }

    static readonly (char Type, string Text, RoadNode Of)[] Signs = [.. new (char, string)[] { ('s', "Small"), ('N', "Notable"), ('M', "Mastery, a choice for the heart of a circle"), ('K', "Keystone, one for each mechanic"), ('P', "Bargain, a reward with a price"), ('C', "Crown, two at most") }
        .Select(s => (s.Item1, s.Item2, s.Item1 == 'M' ? Roads.Nodes[Roads.Masteries.Keys.Min()] : Roads.Nodes.First(n => n.Type == s.Item1)))];

    /// <summary>What the frames mean, and where points come from; only while nothing of the tree lies there.</summary>
    void Legend(Pen pen, float shows)
    {
        if (shows <= 0) return;
        pen = pen.Fade(shows);
        float x = 44; const float y = 1062;
        foreach (var (type, text, of) in Signs)
        {
            float size = type switch { 's' => 20, 'C' => 27, 'M' => 21, 'P' => 23, _ => 26 }, z = size / SizeOf(of), px = x + 16;
            if (type == 'M') Teeth(pen, Roads.Masteries[of.Index], px, y, size * .6f, Math.Max(17 * z, 2));
            if (type == 'C') CrownStar(pen, px, y, size, false, false, z);
            if (type == 'P') Thorns(pen, px, y, size, false, z);
            int t = RoadArt.Types.IndexOf(of.Type);
            pen.Piece(_roads.IconOf(of, size * pen.Across), px - size / 2, y - size / 2, size, size); pen.Piece(_roads.FrameOf(RoadArt.Frames[t], 1, size * pen.Across), px - size / 2, y - size / 2, size, size);
            pen.Text(text, x + 39, y, 16, 0xA99C80);
            x += 39 + pen.Wide(text, 16) + 24;
        }
        pen.Text("Three points for each completed map, one for each Voidstone", 1876, y, 16, 0x8C8068, place: 1);
    }

    /// <summary>What a passive takes instead of giving.</summary>
    static readonly Regex Price = new("increased Toughness|increased Damage|more Damage|increased Life\\b|more Life|cannot|can(no|')t|hold no|holds no|reduced (?!cost|Life\\b|size|Toughness)|three times as much Life|twice as much Life|3 Maps later|2 Maps later|You lose|Demons are Corrupted"
        + "|costs? \\d+% more|only one|lose|fewer|no Monsters|20% faster|40% faster|tougher|find no|No Breachlord|gain no|reduced size", RegexOptions.IgnoreCase);
    static uint InkOf(RoadNode n, string line, uint good = Blue) => n.Type != 's' && Price.IsMatch(line) && !(n.Type == 'M' && n.Arm == "Blight") ? Cost : good;

    static string Bare(string line) => Regex.Replace(line, @"\d+", "#");

    void Sums(Pen pen, int[] held)
    {
        List<(string Text, uint Rgb, float Size, bool Caps)> lines = [];
        foreach (RoadNode n in held.Select(i => Roads.Nodes[i]).Where(n => "CKPMN".Contains(n.Type)).OrderBy(n => "CKPMN".IndexOf(n.Type)))
        {
            lines.Add((n.Name, n.Type switch { 'C' or 'K' => 0xEF9A54, 'P' => 0xD0705C, 'M' => 0xE6CF8F, _ => 0xE8B75C }, 25, true));
            foreach (RoadLine l in n.Lines) foreach (string part in pen.Lines(l.Text, 19, StatsW - 52)) lines.Add((part, InkOf(n, l.Text), 19, false));
        }
        // Small passives that say the same are added up.
        var small = held.Select(i => Roads.Nodes[i]).Where(n => n.Type == 's').SelectMany(n => n.Lines).GroupBy(l => (Bare: Bare(l.Text), l.Own, l.Stat)).ToArray();
        if (small.Length > 0) lines.Add(("All small passives", 0xE8B75C, 25, true));
        foreach (var g in small)
        {
            int[] numbers = [.. g.Select(l => Regex.Match(l.Text, @"\d+")).Select(m => m.Success ? int.Parse(m.Value) : 0)];
            string text = numbers[0] == 0 ? g.First().Text : new Regex(@"\d+").Replace(g.First().Text, numbers.Sum().ToString(), 1);
            if (numbers.Sum() > 1) text = text.Replace(" second ", " seconds ");
            foreach (string part in pen.Lines(text, 19, StatsW - 52)) lines.Add((part, Blue, 19, false));
        }
        if (lines.Count == 0) lines.Add(("Allocate a passive to see what it changes.", Body, 19, false));
        float all = lines.Sum(l => l.Caps ? 40 : 26) + 30, high = _statsHigh = Math.Min(StatsH, all);
        _statsDown = Math.Clamp(_statsDown, 0, Math.Max(0, all - StatsH));
        pen.Fill(StatsX, StatsY, StatsW, high, 0x06070C, .97f); pen.Frame(StatsX, StatsY, StatsW, high, 0x6D5630, 1, 1);
        float y = StatsY + 16 - _statsDown;
        foreach (var (text, rgb, size, caps) in lines)
        {
            float step = caps ? 40 : 26;
            if (y >= StatsY + 6 && y + step <= StatsY + high - 4) pen.Text(text, StatsX + 26, y + step / 2 + (caps ? 4 : 0), size, rgb, caps: caps);
            y += step;
        }
        if (all > StatsH) pen.Fill(StatsX + StatsW - 7, StatsY + 4 + (StatsH - 8) * _statsDown / all, 4, (StatsH - 8) * StatsH / all, 0x6B5330);
    }

    // ---- a heart and its mastery

    const float PanelWide = 540, PanelIn = 474;
    (float X, float Y, float H) _heartAt;

    /// <summary>The window of a heart: the passive itself, and every choice of the mastery that sits in it, one of them lit.</summary>
    void Heart(Pen pen, bool live)
    {
        if (_heart < 0) return;
        RoadNode n = Roads.Nodes[_heart];
        RoadMastery m = Roads.Masteries[_heart];
        RoadNode? chosen = ChosenIn(_heart);
        bool has = Has(_heart), may = live && !_asked, open = Roads.Seated(Roads.Nodes[m.Choices[0]], Has);
        var (way, _, can, says) = Plan(_heart);
        List<(string Text, uint Rgb)> own = [];
        foreach (RoadLine l in n.Lines) foreach (string part in pen.Lines(l.Text, 19, PanelIn)) own.Add((part, has ? InkOf(n, l.Text) : InkOf(n, l.Text, 0x6F6FB8)));
        if (chosen is not null) foreach (RoadLine l in chosen.Lines) foreach (string part in pen.Lines(l.Text, 19, PanelIn)) own.Add((part, InkOf(chosen, l.Text, Added)));
        string[][] choices = [.. m.Choices.Select(c => Roads.Nodes[c].Lines.SelectMany(l => pen.Lines(l.Text, 19, PanelIn)).ToArray())];
        float h = 58 + own.Count * 26 + 12 + 40 + 14 + 38 + 32 + choices.Sum(c => 7 + 42 + c.Length * 25) + (chosen is null ? 0 : 52) + 16;
        var (cx, cy) = OnPage(n.X, n.Y);
        float o = Roads.Plates[n.Seat].Radius * _view.Z + 16;
        bool right = cx + o + PanelWide < 1900, left = cx - o - PanelWide > 20, go = cx <= 960 ? right || !left : !left;
        float x = Math.Clamp(go ? cx + o : cx - o - PanelWide, 20, 1360), y = Math.Clamp(cy - h / 2, 122, Math.Max(122, 1064 - h)), middle = x + PanelWide / 2;
        _heartAt = (x, y, h);
        pen.Fill(x, y, PanelWide, h, 0x05060A, .975f); pen.Frame(x, y, PanelWide, h, 0x6D5630, 1, 1);
        pen.Text(n.Name, middle, y + 29, 27, 0xF0DCAE, caps: true, place: 0);
        y += 58;
        foreach (var (text, rgb) in own) { pen.Text(text, middle, y + 13, 19, rgb, place: 0); y += 26; }
        y += 12;
        bool Row(float high, bool on, bool able, out bool over)
        {
            over = may && able && Over(x + 18, y, PanelWide - 36, high);
            pen.Fill(x + 18, y, PanelWide - 36, high, on ? 0x101A30u : over ? 0x17130Fu : 0x0D0C0E); pen.Frame(x + 18, y, PanelWide - 36, high, on ? 0x7FB0FFu : over ? Bronze : 0x3D3221, 1, 1);
            return able && Pressed(may, x + 18, y, PanelWide - 36, high);
        }
        int press = -1;
        if (Row(40, false, can, out _)) press = _heart;
        pen.Text(!can ? says : has ? $"Refund {Points(n.Cost)}" : $"Allocate ({Points(Roads.Price(way))})", middle, y + 20, 19, can ? 0xFFE7AEu : 0x9A7A5A, place: 0);
        y += 54;
        pen.Fill(x + 18, y, PanelWide - 36, 1, 0x3A3020);
        pen.Text(m.Name, middle, y + 24, 23, 0xE6CF8F, caps: true, place: 0);
        y += 38;
        pen.Text(!open ? $"Needs a notable or a keystone of {n.Arm} first" : chosen is not null ? "One choice at a time. Click another to change it" : "Add one to this passive. It costs 1 point", middle, y + 13, 17, 0xA99A7C, place: 0);
        y += 32;
        for (int k = 0; k < choices.Length; k++)
        {
            RoadNode c = Roads.Nodes[m.Choices[k]];
            bool on = c == chosen, able = !on && Plan(c.Index).Can;
            y += 7;
            float high = 42 + choices[k].Length * 25;
            if (Row(high, on, able, out _)) press = c.Index;
            Pen ink = pen.Fade(on || able ? 1 : .62f);
            ink.Text(c.Name, middle, y + 19, 22, on ? 0xFFFFFFu : 0xD8C08A, caps: true, place: 0);
            for (int l = 0; l < choices[k].Length; l++) ink.Text(choices[k][l], middle, y + 34 + 12 + l * 25, 19, InkOf(c, choices[k][l]), place: 0);
            y += high;
        }
        if (chosen is not null)
        {
            y += 12;
            if (Row(40, false, true, out _)) press = chosen.Index;
            pen.Text("Take the mastery out", middle, y + 20, 19, Cost, place: 0);
        }
        if (press > 0) Press(press);
    }

    /// <summary>What a node is and what a click on it does; drawn last, over everything.</summary>
    void NodeWords(Pen pen)
    {
        if (_stage != Stage.Tree || _overNode < 1 || _heart >= 0 || _dragged || !RoadsReady) return;
        RoadNode n = Roads.Nodes[_overNode];
        var (_, _, can, says) = Plan(_overNode);
        const float w = 520, inside = 476;
        List<(string Text, float Size, float Step, uint Rgb, bool Caps)> lines = [];
        void Add(string text, float size, float step, uint rgb, float gap = 0, bool caps = false) { bool first = true; foreach (string part in pen.Lines(text, size, inside)) { lines.Add((part, size, step + (first ? gap : 0), rgb, caps)); first = false; } }
        if (n.Type == 'H')
        {
            Threshold t = Thresholds.All[n.Land];
            Add(Set(n.Land) ? $"The {t.Stone} is set here." : $"An empty socket for the {t.Stone}.", 19, 26, Blue);
            Add(Set(n.Land) ? "The keystones of this land are open." : $"{t.StoneHow} to win it. It opens the keystones of this land.", 19, 26, Blue);
        }
        else
        {
            int ways = Roads.WaysOf(n).Length;
            Add(n.Type == 'K' && ways > 1 ? $"{n.Arm}, one of {ways} ways. Only one can be taken" : n.Type == 'C' ? $"{n.Arm}. A crown, {n.Cost} points, needs a keystone of {n.Arm}" : n.Type == 'P' ? $"{n.Arm}. A bargain, {n.Cost} points" : n.Type == 'J' ? $"Costs {n.Cost} points" : n.Arm, 17, 23, 0xA99A7C);
            if (Roads.Plates.FirstOrDefault(p => p.Name == n.Arm) is { } plate && Roads.Chance(plate, Held_) is >= 0 and var chance) Add($"Chance to appear from your tree: {chance}%", 17, 23, 0xA99A7C);
            for (int i = 0; i < n.Lines.Length; i++) Add(n.Lines[i].Text, 19, 26, InkOf(n, n.Lines[i].Text), i == 0 ? 6 : 0);
        }
        bool heart = Roads.Masteries.TryGetValue(n.Index, out RoadMastery? m);
        if (heart && ChosenIn(n.Index) is { } chosen)
        {
            Add(chosen.Name, 20, 26, 0xFFF0C4, 12, caps: true);
            foreach (RoadLine l in chosen.Lines) Add(l.Text, 19, 26, InkOf(chosen, l.Text, 0x9DB4FF));
        }
        else if (heart) { Add(m!.Name, 20, 26, 0xBDA878, 12, caps: true); Add($"Adds one of {m.Choices.Length} choices to this passive", 19, 26, 0x7F7FD0); }
        Add(heart ? "Click to open" : says, 18, 25, can || heart ? 0xC9B98Fu : 0xD2553C, 9);
        var (x, y) = OnPage(n.X, n.Y);
        float away = SizeOf(n) / 2 * _view.Z + 16, h = 62 + 10 + lines.Sum(l => l.Step) + 14, left = x > 1000 ? x - away - w : x + away, top = Math.Clamp(y - h / 2, 16, 1064 - h);
        pen.Fill(left, top + 30, w, h - 30, 0x05060A, .96f); pen.Frame(left, top + 30, w, h - 30, 0x54452B, 1, 1);
        int head = n.Type switch { 'K' or 'C' or 'J' or 'H' => 2, 's' => 0, _ => 1 };
        pen.Bar("road head" + head, left, top, w, 62, 50);
        pen.Text(n.Type == 'H' ? Thresholds.All[n.Land].Stone : n.Name, left + w / 2, top + 30, 25, 0xF0DCAE, caps: true, place: 0);
        float at = top + 72;
        foreach (var (text, size, step, rgb, caps) in lines) { pen.Text(text, left + w / 2, at + step - size * .62f, size, rgb, caps: caps, place: 0); at += step; }
    }

    // ---- the search

    const float SearchX = 1288, SearchY = 12, SearchW = 210, SearchH = 44;

    /// <summary>The overlay's own field to write in, laid over ours. A child window, so that the pointer is on it and not on the tree.</summary>
    void SearchField(IOverlayDraw ui, float left, float top, float scale)
    {
        if (_stage != Stage.Tree || !_shown || !RoadsReady) return;
        ui.SetCursorPosX(left + (SearchX + 4) * scale); ui.SetCursorPosY(top + (SearchY + 3) * scale);
        ui.BeginChild(Id + ".search", (SearchW - 8) * scale, (SearchH - 6) * scale, OverlayChildFlags.None, OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoBackground | OverlayWindowFlags.NoScrollWithMouse);
        ui.PushFont(_plain, 22 * scale / Math.Max(.1f, ui.Scale));
        ui.SetNextItemWidth((SearchW - 8) * scale);
        string text = _search;
        ui.InputText("##find", ref text, "Search", 40);
        ui.PopFont();
        ui.EndChild();
        if (text != _search) { _search = text; Seek(text); }
    }
}
