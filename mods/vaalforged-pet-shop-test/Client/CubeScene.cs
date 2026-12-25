namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// What happens in the window of the Hollow Reliquary, and when: the light, the flight of a reward, the golden round, the skull, the wager
/// and the end. It knows no drawing and no messages. Seconds, and the places of the mockup's 1920 x 1080 picture.
/// </summary>
sealed class CubeScene(Random random)
{
    internal const float MidX = 960, MidY = 400, Gap = 166, ShelfX = 573, ShelfY = 684, Cell = 86;
    internal const int Places = 8, OnShelf = 9, MostSparks = 260, FlakesEach = 64, Turns = 144;
    /// <summary>The eight tiles around the cube in the order in which the light runs.</summary>
    static readonly (int X, int Y)[] Ring = [(-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)];

    internal struct Spark { internal float X, Y, Vx, Vy, Life, Age, Size, Fall; internal bool Warm; }
    internal struct Flake { internal float X, Y, ToX, ToY, Wait, Life, Age, Turn, Spin, Size, Swing, Up; internal int Kind; internal bool Hot; }
    internal sealed record Flight(CubeTile Tile, float FromX, float FromY, float ToX, float ToY) { internal float T; }
    internal struct Petal { internal float X, Y, Vx, Vy, Life, Age, Size, Turn, Spin, Sway; internal int Kind; }
    /// <summary>A gift of the Hollow Omen beside the tiles: how far it has come in, its burst, and whether its reward has left it.</summary>
    internal sealed class Card(CubeTile tile, float x, float y) { internal readonly CubeTile Tile = tile; internal readonly float X = x, Y = y; internal float In, Flash = 1, Gone; internal bool Taken; }
    /// <summary>A place around the cube: its offer, how far the new one has come in, the burst when the light stops on it, a passing glow.</summary>
    sealed class Spot { internal CubeTile Offer = Nothing; internal float In = 1, Flash = 1, Glow, Light, Burns; internal bool Taken, Kindles; }
    /// <summary>Something that changes over a time: it is told how far it is, from 0 to 1.</summary>
    sealed class Change(float wait, float time, Action<float> tell) { internal float Wait = wait, T; internal readonly float Time = time; internal readonly Action<float> Tell = tell; }

    static readonly CubeTile Nothing = new("", "", "c", "", 1, 3, 0, false);
    readonly Spot[] _spots = [.. Enumerable.Range(0, Places).Select(_ => new Spot())];
    readonly List<Change> _changes = [];
    readonly Spark[] _sparks = new Spark[MostSparks];
    readonly Petal[] _petals = new Petal[90];
    readonly Flake[] _flakes = new Flake[OnShelf * FlakesEach];
    readonly List<(float X, float Y)> _tail = [];
    IEnumerator<float>? _script;
    Action<string, float> _sound = (_, _) => { };
    float _wait, _step, _ember;
    bool _holds;

    internal bool Busy => _script is not null;
    /// <summary>The Reliquary is at its end and the window may close.</summary>
    internal bool Over { get; private set; }
    /// <summary>The clip that should play, and the one that is likely to follow.</summary>
    internal string Clip { get; private set; } = "idle";
    internal string? Next { get; private set; }
    internal float Time { get; private set; }
    /// <summary>The cube: how far it has turned and opened, and how brightly it glows.</summary>
    internal float Turned { get; private set; }
    internal float Heat { get; private set; } = 0.1f;
    internal int CubeFrame => (int)MathF.Round(Turned * 2) % Turns;
    /// <summary>How far the light's way is a circle rather than a square.</summary>
    float _round;
    internal IReadOnlyList<(float X, float Y)> Tail => _tail;
    internal float TailLight { get; private set; }
    internal (float X, float Y, float Size, float Alpha) Ball { get; private set; }
    internal float Beam { get; private set; }
    internal float Pop { get; private set; }
    /// <summary>The darkness over everything before the skull comes; how much of the tiles and buttons, of the shelf and of its rewards is seen.</summary>
    internal float Dark { get; private set; }
    internal float Board { get; private set; } = 1;
    internal float Tray { get; private set; } = 1;
    internal float Rewards { get; private set; } = 1;
    /// <summary>Seconds since the skull began to eat the rewards; below 0 it does not.</summary>
    internal float Eating { get; private set; } = -1;
    internal List<Flight> Flying { get; } = [];
    internal IReadOnlyList<Card> Cards { get; private set; } = [];
    /// <summary>Seconds since the veil began to tear for the Hollow Omen; below 0 it is whole.</summary>
    internal float Slit { get; private set; } = -1;
    internal CubeTile[] Haul { get; private set; } = [];
    internal int HaulCount { get; private set; }
    /// <summary>The newest reward on the shelf: how far it has bounced, and how far the shelf has still to move for it.</summary>
    internal float Landed { get; private set; } = 1;
    internal float Slide { get; private set; }
    /// <summary>The window with the haul: whether it is open, how much of it is seen, and the time since its rewards were doubled.</summary>
    internal bool PanelOpen { get; private set; }
    internal float Panel { get; private set; }
    internal float Doubled { get; private set; } = 9;
    /// <summary>The large line: 0 won, 1 lost, 2 the skull's, -1 none; and how far it is.</summary>
    internal int Word { get; private set; } = -1;
    internal float WordT { get; private set; }
    /// <summary>By what claimed rewards are multiplied, and the seconds since the Thornbound Bride's keeper began to look in; below 0 it does not.</summary>
    internal int Times { get; private set; } = 1;
    internal float Gaze { get; private set; } = -1;
    /// <summary>How far its eyes are open: now and then they close for a moment.</summary>
    internal float Blink { get; private set; } = 1;
    float _blinks = 5;
    /// <summary>The light that streams from a tile into the cube, the ring from the cube, the wisps where a reward has landed: how far each is.</summary>
    internal (float X, float Y, float K)[] Pulls { get; } = [(0, 0, 1), (0, 0, 1), (0, 0, 1)];
    int _pull;
    internal float Surge { get; private set; } = 1;
    internal (float X, float K) Wisp { get; private set; } = (0, 1);
    internal ReadOnlySpan<Petal> Petals => _petals;
    internal ReadOnlySpan<Spark> Sparks => _sparks;
    internal ReadOnlySpan<Flake> Flakes => _flakes;

    internal CubeTile Offer(int place) => _spots[place].Offer;
    internal float In(int place) => _spots[place].In;
    internal float Light(int place) => _spots[place].Light;
    internal float Flash(int place) => _spots[place].Flash;
    internal float Glow(int place) => _spots[place].Glow;
    /// <summary>How strongly the reward at a place burns with her flame.</summary>
    internal float Burns(int place) => Many(_spots[place].Offer) && !_spots[place].Taken ? _spots[place].Burns * _spots[place].In : 0;
    /// <summary>It only takes fire; the light has not stopped there.</summary>
    internal bool Lighting(int place) => _spots[place].Kindles;
    /// <summary>Rewards are multiplied; the golden tile and the signs are none.</summary>
    internal bool Many(CubeTile tile) => Times > 1 && tile.Look is not ("x" or "s" or "o");
    internal bool Taken(int place) => _spots[place].Taken;
    internal static (float X, float Y) At(int place) => (MidX + Ring[place].X * Gap, MidY + Ring[place].Y * Gap);
    internal static bool Hot(CubeTile t) => t.Tier < 2 || t.Look == "x";

    /// <summary>Shows a state as it is, without any play.</summary>
    internal void Show(CubeState s)
    {
        for (int i = 0; i < Places; i++) if (_spots[i].Offer != s.Offers[i]) Put(i, s.Offers[i]);
        (Haul, HaulCount, Times) = (s.Haul, s.HaulCount, Math.Max(1, s.Times));
    }

    /// <summary>The Thornbound Bride stirs: her keeper looks in, petals fall, and one reward after another takes fire. The player can draw meanwhile.</summary>
    internal void Stir(Action<string, float> sound)
    {
        if (Times < 2 || Gaze >= 0) return;
        Gaze = 0; sound("stir", 1);
        After(0.44f, () => { for (int i = 0; i < 62; i++) Fall(960 + Any(-150, 150), 120 + Any(-30, 30), Any(-520, 520), Any(-150, 210)); });
        for (int i = 0; i < Places; i++)
        {
            Spot p = _spots[i]; int place = i; float wait = 1.02f + 0.065f * i;
            After(wait, () => { if (Many(p.Offer) && p.Flash >= 1) { p.Kindles = true; p.Flash = 0.2f; Tween(0.48f, k => { if (p.Kindles) p.Flash = 0.2f + 0.8f * k; if (k >= 1) p.Kindles = false; }); var (x, y) = At(place); Burst(x, y, 7, 210, false, 60); } });
            Tween(0.5f, k => p.Burns = k < 0.35f ? 1.35f * Out(k / 0.35f) : 1.35f - 0.35f * InOut((k - 0.35f) / 0.65f), wait + 0.05f);
        }
    }

    void Fall(float x, float y, float vx, float vy)
    {
        int free = Array.FindIndex(_petals, p => p.Life <= 0);
        if (free >= 0) _petals[free] = new() { X = x, Y = y, Vx = vx, Vy = vy, Life = Any(2.4f, 5.2f), Size = Any(7, 17), Turn = Any(0, 8), Spin = Any(5, 15) * (random.Next(2) * 2 - 1), Sway = Any(0, MathF.Tau), Kind = random.Next(4) };
    }

    void StepHer(float dt)
    {
        if (Gaze < 0) return;
        Gaze += dt;
        if ((_blinks -= dt) < 0) { _blinks = Any(4, 9); Tween(0.24f, k => Blink = Math.Abs(k * 2 - 1)); }
        if (Gaze > 3 && Board > 0.5f && random.NextSingle() < dt * 0.9f) Fall(960 + Any(-560, 560), -20, Any(-30, 30), Any(30, 70));
        for (int i = 0; i < _petals.Length; i++)
        {
            ref Petal p = ref _petals[i];
            if (p.Life <= 0) continue;
            p.Age += dt; p.Vx *= 1 - 1.5f * dt; p.Vy += (78 - p.Vy) * 1.6f * dt; p.X += (p.Vx + 34 * MathF.Sin(p.Sway + p.Age * 2.3f)) * dt; p.Y += p.Vy * dt;
            if (p.Age >= p.Life) p = default;
        }
    }

    internal void OpenPanel(bool open) { if (!Busy) PanelOpen = open; }

    /// <summary>What comes if the player goes on; its first pictures can be made ready.</summary>
    internal void Expect(string? clip) { if (!Busy) Next = clip; }

    internal void Draw(CubeState answer, bool quick) => Begin(answer.Event == 6 ? Skull(answer, quick) : Drawn(answer, quick));
    internal void Wager(CubeState answer) => Begin(answer.Event == 3 ? Won(answer) : Lost());
    internal void End() => Begin(Finale());

    void Begin(IEnumerable<float> script) { _script = script.GetEnumerator(); _wait = 0; _holds = false; }

    /// <summary>Goes on by some seconds. While the wanted clip is not on the screen yet, the play waits for it.</summary>
    internal void Step(float seconds, bool clipRuns, Action<string, float> sound)
    {
        _sound = sound;
        seconds = Math.Clamp(seconds, 0, 0.25f);
        Time += seconds;
        Panel = Math.Clamp(Panel + (PanelOpen ? seconds : -seconds) / 0.22f, 0, 1);
        Doubled += seconds;
        StepSparks(seconds); StepHer(seconds);
        if (_holds && !clipRuns) return;
        _holds = false;
        while (_script is not null)
        {
            float part = Math.Min(_wait, seconds);
            Go(part); _wait -= part; seconds -= part;
            if (_wait > 1e-5f) return;
            if (!_script.MoveNext()) { _script = null; break; }
            _wait = _script.Current;
            if (_wait < 0) { _wait = 0; _holds = true; return; } // the clip has changed
        }
        Go(seconds);
    }

    const float Clips = -1; // yielded after the clip was changed

    void Go(float seconds)
    {
        if (seconds <= 0) return;
        _step = seconds;
        foreach (Change c in _changes.ToArray())
        {
            if (c.Wait > 0) { c.Wait -= seconds; if (c.Wait > 0) continue; c.T = -c.Wait; } else c.T += seconds;
            float k = c.Time <= 0 ? 1 : c.T / c.Time;
            if (k > 0.9999f) { k = 1; _changes.Remove(c); }
            c.Tell(k);
        }
    }

    void Tween(float time, Action<float> tell, float wait = 0) => _changes.Add(new(wait, time, tell));
    void After(float wait, Action act) => _changes.Add(new(wait, 0, _ => act()));
    /// <summary>Like Tween, but when the next of the same name begins, this one is silent: they would pull at the same thing.</summary>
    void Only(string name, float time, Action<float> tell, float wait = 0)
    {
        int mine = 0;
        Tween(time, k => { if (mine == 0) _newest[name] = mine = _newest.GetValueOrDefault(name) + 1; if (_newest[name] == mine) tell(k); }, wait);
    }
    readonly Dictionary<string, int> _newest = [];
    void Turn(float from, float to, float time) => Tween(time, k => Turned = from + (to - from) * k);

    void Put(int place, CubeTile offer)
    {
        Spot s = _spots[place];
        (s.Offer, s.Taken, s.In) = (offer, false, 0);
        Tween(0.38f, k => s.In = k);
    }

    // ---- the plays

    IEnumerable<float> Drawn(CubeState s, bool quick)
    {
        int k = s.Hit;
        bool gate = s.Rare.Length > 0;
        if (gate) Next = "rift_open"; Cards = [];
        foreach (float w in Run(k, quick)) yield return w;
        if (s.Gifts.Length > 0) foreach (float w in Omen(k, s, quick)) yield return w;
        else if (!gate)
        {
            Stop(k); Turn(34, 50, 0.533f); Tween(0.533f, t => Heat = 0.5f + 0.5f * t); Feed(k);
            Fly(k, s);
            yield return 0.533f;
            Put(k, s.Offers[k]);
            float rest = quick ? 0.42f : 0.733f;
            Turn(50, 72, rest); Tween(rest, t => Heat = 1 - 0.9f * t);
            yield return rest;
        }
        else foreach (float w in Golden(k, s)) yield return w;
        Turned = 0; Heat = 0.1f;
        Show(s);
    }

    /// <summary>The cube turns while the light runs round the tiles and stops on one.</summary>
    IEnumerable<float> Run(int place, bool quick, int laps = 0)
    {
        float t = quick ? 0.72f : 1;
        _sound(quick ? "turning_fast" : "turning", 1);
        Turn(0, 34, 1.133f * t);
        if (laps == 0) Tween(1.133f * t, k => Heat = 0.15f + 0.35f * k); else laps = 3;
        int from = random.Next(Places), way = (laps == 0 ? quick ? 3 : 2 : laps) * Places + ((place - from) % Places + Places) % Places;
        float before = -1;
        _tail.Clear(); TailLight = 1;
        Tween(1.25f * t, k =>
        {
            float at = from + way * (1 - MathF.Pow(1 - k, 2.35f)), last = before < 0 ? at : before;
            _round = 0.8f * Smooth(1, 0.72f, k);
            int points = Math.Max(1, (int)MathF.Round(_step * 480)), keep = (int)(20 + 130 * (1 - k));
            for (int i = 1; i <= points; i++) _tail.Add(Way(last + (at - last) * i / points));
            before = at;
            if (_tail.Count > keep) _tail.RemoveRange(0, _tail.Count - keep);
            for (int i = 0; i < Places; i++) _spots[i].Light = Math.Max(0, 1 - Math.Abs(((at - i) % Places + 12) % Places - 4) * 1.15f) * (0.3f + 0.5f * k);
        });
        yield return 1.25f * t;
        for (int i = 0; i < Places; i++) if (i != place) _spots[i].Light = 0;
        Tween(0.24f, k => { TailLight = 1 - k; _tail.RemoveRange(0, Math.Min(_tail.Count, (int)MathF.Round(_step * 120))); if (k >= 1) _tail.Clear(); });
    }

    /// <summary>The light's place: from tile to tile, in a curve while it is fast.</summary>
    (float X, float Y) Way(float u)
    {
        u = (u % Places + Places) % Places;
        int i = Math.Min((int)u, Places - 1); float k = u - i;
        var (a, b) = (Ring[i], Ring[(i + 1) % Places]);
        float x = a.X + (b.X - a.X) * k, y = a.Y + (b.Y - a.Y) * k, m = 1.16f / MathF.Sqrt(x * x + y * y);
        return (MidX + (x + (x * m - x) * _round) * Gap, MidY + (y + (y * m - y) * _round) * Gap);
    }

    void Stop(int place, string? sound = null)
    {
        Spot s = _spots[place];
        bool hot = Hot(s.Offer);
        _sound(sound ?? (hot ? "hit_rare" : "hit"), 1);
        var (x, y) = At(place);
        Burst(x, y, hot ? 64 : 26, hot ? 620 : 380, hot, 240);
        s.Light = 0; s.Flash = 0.001f; s.Kindles = false;
        Tween(0.6f, k => s.Flash = k);
    }

    /// <summary>The light of the burst tile streams into the cube, which takes it in and throws off a ring and splinters.</summary>
    void Feed(int place) { var (x, y) = At(place); Feed(x, y); }

    void Feed(float x, float y)
    {
        int n = _pull++ % Pulls.Length;
        if (Math.Abs(x - MidX) > 1) Tween(0.5f, k => Pulls[n] = (x, y, k), 0.05f);
        Only("surge", 0.8f, k => Surge = k, 0.33f);
        After(0.35f, () => Burst(MidX, MidY, 22, 460, false, 200));
    }

    /// <summary>The reward leaves its tile for the shelf, which shows it once it has landed.</summary>
    void Fly(int place, CubeState s)
    {
        var (x, y) = At(place);
        _spots[place].Taken = true;
        Fly(_spots[place].Offer, x, y, s.Haul, s.HaulCount);
    }

    void Fly(CubeTile tile, float x, float y, CubeTile[] haul, int count)
    {
        Flight f = new(tile, x, y, ShelfX + Math.Min(Haul.Length + Flying.Count, OnShelf - 1) * Cell + Cell / 2, 725);
        Flying.Add(f);
        bool hot = Hot(f.Tile);
        Tween(0.47f, k =>
        {
            f.T = k;
            if (k < 1) return;
            Flying.Remove(f);
            bool full = Haul.Length >= OnShelf;
            (Haul, HaulCount, Landed) = (haul, count, 0);
            Only("landed", 0.56f, t => Landed = t);
            if (full) { Slide = 1; Only("slide", 0.26f, t => Slide = MathF.Pow(1 - t, 2)); }
            After(0.17f, () => { _sound(hot ? "land_rare" : "land", 1); Splash(f.ToX, 750, hot); Only("wisp", 0.8f, t => Wisp = (f.ToX, t)); });
        });
    }

    /// <summary>The golden tile: its light tears the veil open, eight rare offerings come through it, and the light chooses among them.</summary>
    IEnumerable<float> Golden(int k, CubeState s)
    {
        CubeTile[] kept = [.. _spots.Select(p => p.Offer)];
        Stop(k);
        var (x, y) = At(k);
        float tx = x + (x >= MidX ? 150 : -150), ty = y - 40;
        Clip = "rift_open"; Next = "rift"; yield return Clips;
        _sound("rift", 1);
        Tween(0.7f, q => Ball = (x + (tx - x) * Out(q), y + (ty - y) * Out(q), 20 + 34 * Out(q), Math.Min(1, q * 2)));
        Turn(34, 50, 0.9f); Tween(0.98f, q => Heat = 0.5f + 0.5f * q);
        yield return 0.98f;
        Clip = "rift"; Next = "rift_close"; yield return Clips;
        Tween(0.62f, q => Ball = (tx + MathF.Sin(q * MathF.Tau) * 18, ty + MathF.Cos(q * MathF.Tau) * 12 - 12, 54 + MathF.Sin(q * 2 * MathF.Tau) * 5, 1));
        yield return 0.62f;
        Tween(0.43f, q => { float w = q * q * q, side = MathF.Sin(q * MathF.PI); Ball = (tx + (MidX - tx) * w + side * 60, ty + (MidY - ty) * w - side * 70, 54 * (1 - 0.45f * w), 1); });
        yield return 0.43f;
        Ball = default;
        Burst(MidX, MidY, 130, 980, true, 120);
        Tween(0.9f, q => Beam = MathF.Pow(1 - q, 1.5f)); Flare(0.62f, 1);
        for (int i = 0; i < Places; i++) { Spot p = _spots[i]; Put(i, s.Rare[i]); Tween(0.7f + i * 0.06f, q => p.Glow = MathF.Pow(1 - q, 2)); }
        yield return 0.95f;
        Turn(50, 72, 0.6f);
        yield return 0.64f;
        foreach (float w in Run(s.RareHit, false, 3)) yield return w;
        Stop(s.RareHit, "rift_hit"); Feed(s.RareHit); Turn(34, 50, 0.533f); Tween(0.7f, q => Beam = 0.7f * MathF.Pow(1 - q, 1.5f));
        Fly(s.RareHit, s);
        yield return 0.73f;
        Clip = "rift_close"; Next = "idle"; yield return Clips;
        _sound("rift_close", 1);
        Turn(50, 72, 0.72f); Tween(0.72f, q => Heat = 1 - 0.9f * q);
        yield return 0.72f;
        Clip = "idle"; Next = null; yield return Clips;
        for (int i = 0; i < Places; i++) Put(i, i == k ? s.Offers[k] : kept[i]);
        yield return 0.3f;
    }

    /// <summary>The Hollow Omen: its sign breaks, the veil tears through the cube, two or three rewards come out of it and all of them are won.</summary>
    IEnumerable<float> Omen(int place, CubeState s, bool quick)
    {
        const float torn = 0.30f, shown = 0.68f, apart = 0.21f;
        Stop(place, "omen"); _spots[place].Taken = true; Feed(place);
        Turn(34, 50, 0.533f); Tween(0.533f, t => Heat = 0.5f + 0.5f * t);
        Tween(1.8f, k => Slit = k < 1 ? 1.8f * k : -1, torn);
        After(torn + 0.16f, () => { Burst(MidX, MidY, 70, 900, true, 60); Flare(0.5f, 0.55f); });
        int n = s.Gifts.Length;
        (float X, float Y)[] at = [(MidX + 2 * Gap + 14, MidY - Gap - 12), (MidX - 2 * Gap - 14, MidY - Gap - 12), (MidX, MidY)];
        Card[] cards = [.. s.Gifts.Select((g, i) => new Card(g, at[i].X, at[i].Y))];
        Cards = cards;
        float burst = shown + (quick ? 0.55f : 0.85f);
        for (int i = 0; i < n; i++)
        {
            Card c = cards[i]; int left = n - 1 - i; // so many come after it
            Tween(0.42f, k => c.In = k, shown + i * 0.09f);
            After(shown + i * 0.09f, () => Burst(c.X, c.Y, 16, 260, true, 60));
            After(burst + i * apart, () =>
            {
                bool hot = Hot(c.Tile);
                _sound(hot ? "hit_rare" : "hit", 0.85f); Burst(c.X, c.Y, hot ? 64 : 26, hot ? 620 : 380, hot, 240);
                c.Taken = true; Feed(c.X, c.Y);
                Fly(c.Tile, c.X, c.Y, s.Haul[..^left], s.HaulCount - left);
            });
            Tween(0.6f, k => c.Flash = k, burst + i * apart); Tween(0.45f, k => c.Gone = k, burst + i * apart + 0.12f);
        }
        yield return burst + (n - 1) * apart + 0.62f;
        Put(place, s.Offers[place]);
        float rest = quick ? 0.42f : 0.733f;
        Turn(50, 72, rest); Tween(rest, t => Heat = 1 - 0.9f * t);
        yield return rest;
        Cards = []; Slit = -1;
    }

    /// <summary>The Red Skull: the light goes out, it comes out of its tile, eats what was won and sinks into the cube.</summary>
    IEnumerable<float> Skull(CubeState s, bool quick)
    {
        Next = "doom";
        foreach (float w in Run(s.Hit, quick)) yield return w;
        float heat = Heat;
        Tween(0.33f, k => Dark = 0.62f * Out(k)); Tween(0.3f, k => Heat = heat * (1 - k));
        yield return 0.4f;
        Clip = "doom"; Next = null; yield return Clips;
        _sound("doom", 1);
        // The clip begins as dark as the picture before it, so the darkness gives way as the clip comes in.
        Spot tile = _spots[s.Hit];
        Tween(0.15f, k => { Dark = 0.62f * (1 - k); Board = 1 - 0.62f * k; Tray = 1 - 0.6f * k; Rewards = 1 - 0.6f * k; tile.Light = Math.Min(tile.Light, 1 - k); if (k > 0.8f) tile.Taken = true; });
        Tween(0.9f, k => Board = 0.38f * (1 - k), 0.15f); Tween(0.6f, k => Rewards = 0.4f + 0.6f * k, 0.15f); Tween(0.7f, k => Tray = 0.4f * (1 - k), 1.8f);
        After(0.767f, () => { Eating = 0; Burn(); Tween(1.7f, k => Eating = 1.7f * k); });
        yield return 2.5f;
        (Haul, HaulCount, Eating) = ([], 0, -1);
        Say(2);
        yield return 1.75f;
        Over = true;
    }

    IEnumerable<float> Won(CubeState s)
    {
        foreach (float w in Charge("won")) yield return w;
        _sound("won", 1); Say(0);
        yield return 1.95f;
        (Haul, HaulCount, Doubled, PanelOpen) = (s.Haul, s.HaulCount, 0, true);
        yield return 0.55f;
        Clip = "idle"; Next = null; yield return Clips;
        Tween(0.15f, k => Board = k);
        yield return 0.15f;
    }

    IEnumerable<float> Lost()
    {
        foreach (float w in Charge("lost")) yield return w;
        _sound("lost", 1); Say(1);
        (Haul, HaulCount) = ([], 0);
        yield return 2.1f;
        Over = true;
    }

    IEnumerable<float> Charge(string end)
    {
        PanelOpen = false;
        Clip = "wager"; Next = end; yield return Clips;
        _sound("wager", 1);
        Tween(0.15f, k => Board = 1 - k);
        yield return 1.05f;
        Clip = end; Next = end == "won" ? "idle" : null; yield return Clips;
    }

    /// <summary>The hands close round the cube and break it. The clip's last picture is white; the window fades from it into the game.</summary>
    IEnumerable<float> Finale()
    {
        PanelOpen = false;
        Clip = "end"; Next = null; yield return Clips;
        _sound("end", 1);
        Tween(0.3f, k => Board = 1 - k);
        yield return 226 / 60f;
        Over = true;
    }

    void Say(int word) { Word = word; Tween(1.9f, k => { WordT = k; if (k >= 1) Word = -1; }); }

    void Flare(float time, float most) => Tween(time, k => Pop = most * (k < 0.12f ? k / 0.12f : 1 - (k - 0.12f) / 0.88f));

    // ---- sparks and ash

    float Any(float from, float to) => from + (to - from) * random.NextSingle();

    void Emit(Spark s)
    {
        int free = Array.FindIndex(_sparks, p => p.Life <= 0);
        if (free >= 0) _sparks[free] = s;
    }

    void Burst(float x, float y, int count, float speed, bool warm, float fall)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Any(0, MathF.Tau), v = speed * MathF.Pow(random.NextSingle(), 0.6f);
            Emit(new() { X = x, Y = y, Vx = MathF.Cos(a) * v, Vy = MathF.Sin(a) * v * 0.8f, Life = Any(0.4f, 1.3f), Size = Any(1.2f, 3.4f), Fall = fall, Warm = warm });
        }
    }

    /// <summary>Sparks thrown up where a reward lands.</summary>
    void Splash(float x, float y, bool hot)
    {
        for (int i = 0; i < (hot ? 46 : 16); i++)
        {
            float a = Any(-MathF.PI, 0), v = Any(40, hot ? 300 : 130);
            Emit(new() { X = x + Any(-22, 22), Y = y, Vx = MathF.Cos(a) * v, Vy = MathF.Sin(a) * v * 0.8f, Life = Any(0.35f, hot ? 1.5f : 0.8f), Size = Any(0.8f, hot ? 2.8f : 1.7f), Fall = 260, Warm = hot });
        }
    }

    void StepSparks(float dt)
    {
        // Embers rise by themselves; the clips have their own, so here only those of the heat.
        for (_ember += Board > 0.5f ? dt * Math.Max(0, Heat - 0.1f) * 50 : 0; _ember > 1; _ember--)
            Emit(new() { X = MidX + Any(-560, 560), Y = MidY + Any(40, 420), Vx = Any(-12, 12), Vy = Any(-70, -24), Life = Any(1.6f, 3.4f), Size = Any(0.8f, 1.9f), Fall = -6 });
        for (int i = 0; i < _sparks.Length; i++)
        {
            ref Spark p = ref _sparks[i];
            if (p.Life <= 0) continue;
            p.Age += dt; p.Vy += p.Fall * dt; p.Vx *= 1 - dt * 0.9f; p.Vy *= 1 - dt * 0.5f; p.X += p.Vx * dt; p.Y += p.Vy * dt;
            if (p.Age >= p.Life) p = default;
        }
        for (int i = 0; i < _flakes.Length; i++) { ref Flake f = ref _flakes[i]; if (f.Life > 0 && (f.Age += dt) >= f.Wait + f.Life) f = default; }
    }

    /// <summary>When the reward at this place of the shelf burns, in seconds from the first.</summary>
    internal static float BurnsAt(int cell) => cell * 0.048f;

    /// <summary>One after another the rewards on the shelf come apart, and what is left of them is drawn into the skull's mouth.</summary>
    void Burn()
    {
        for (int cell = 0; cell < Math.Min(Haul.Length, OnShelf); cell++)
            for (int j = 0; j < FlakesEach; j++)
            {
                float a = Any(0, MathF.Tau), r = 28 * MathF.Sqrt(random.NextSingle());
                _flakes[cell * FlakesEach + j] = new()
                {
                    X = ShelfX + cell * Cell + Cell / 2 + MathF.Cos(a) * r, Y = 726 + MathF.Sin(a) * r, ToX = MidX + Any(-26, 26), ToY = 448 + Any(-26, 22), Wait = BurnsAt(cell) + Any(0.1f, 0.34f), Life = Any(0.36f, 0.56f),
                    Turn = Any(0, MathF.Tau), Spin = Any(-9, 9), Size = Any(3, 10.5f), Swing = Any(6, 34), Up = Any(-10, 60), Kind = j % 5, Hot = j % 5 == 0,
                };
            }
    }

    internal static float Out(float t) => 1 - MathF.Pow(1 - t, 3);
    internal static float InOut(float t) => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;
    internal static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
}
