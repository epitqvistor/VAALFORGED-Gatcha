using GameServer.Core.World;
using Vaalytics.Mods.ReliquaryBoss;

/// <summary>A stand-in for the arena: a round floor with its columns, one character who walks at the plain speed and reacts late, and his life.</summary>
internal sealed class SimStage : IStage
{
    internal readonly Spot Middle = new(356, 356);
    internal Spot BossAt = new(314, 313), Player = new(341, 341);
    internal double Clock, PlayerLife = 5000, Life = 60e6, Rate;       // Rate: the player's damage a second
    internal const double MaxLife = 60e6;
    internal bool Dodges = true, Here = true, NeverDies = true, Untouched, Weak, Over;
    internal readonly LifePhaseGate Gate = new(Values.Steps);
    internal readonly List<(double At, string What)> Log = [];
    internal readonly Dictionary<int, (string Art, double Ends)> Objects = [];
    internal readonly Dictionary<string, double> Hurt = [];
    internal readonly Dictionary<double, (int Steps, double Lost)> Held = [];
    internal readonly List<(double At, Clip Clip)> Clips = [];
    internal double Stood, LongestStood, _stands;
    internal int Deaths, Shows, MostShown;
    internal double First;
    internal Fight Fight = null!;
    internal readonly Random Random;
    readonly List<(Shape Shape, double At)> _warned = [];
    (Spot From, Spot To, double Start, double Seconds)? _slide;
    double _heldUntil;
    int _ids;
    Spot _aim;
    double _thinks;

    internal SimStage(int seed, double rate, bool climax = true) { Random = new(seed); Rate = rate; Fight = new(this, new Random(seed + 1), Middle, climax); }

    public Spot Boss => BossAt;
    public IReadOnlyList<Target> Targets => Here ? [new(7, Player)] : [];
    public bool Free(Spot at)
    {
        if (Middle.Metres(at) > 20) return false;
        for (int i = 0; i < 16; i++) if (Middle.Along(i * Math.Tau / 16, 18).Metres(at) < 1.3) return false;
        return true;
    }
    public int? Reached => Gate.CanBegin((uint)Life, (uint)MaxLife) ? Gate.NextPercent : null;
    public void HoldLife() { Gate.Begin((uint)Life, (uint)MaxLife); Note($"hold {Gate.NextPercent}"); }
    public void ReleaseLife() { Note($"release {Gate.NextPercent}"); Gate.Finish(); }
    public void Untouchable(bool on) { Untouched = on; Note(on ? "untouchable" : "touchable"); }
    public void Exhausted(bool on) { Weak = on; Note(on ? "exhausted" : "recovered"); }
    public void Say(Line line, string words) { if (line == Line.Kneel) ChangeFrom = Clock; Note("say " + line); }
    void Note(string what) => Log.Add((Clock, what));
    internal static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> Arts = new();
    public int Show(string art, Spot at, double angle, double seconds, double scale = 1) { Shows++; Arts.TryAdd(art, true); Seen.Add((Clock, art, at, angle, scale)); if (!art.StartsWith("reliquary_") && scale is < .55 or > 1.3 || !double.IsFinite(angle)) Note($"BAD size {scale:0.00} of {art}"); if (art.StartsWith("split_")) { Note(art); SplitAt = angle; } if (art.StartsWith("trail_")) Note(art); if (art == "reliquary_opens") First = angle; Objects[++_ids] = (art, Clock + seconds); MostShown = Math.Max(MostShown, Objects.Count); return _ids; }
    public void Move(int shown, Spot to, double seconds) { if (!Objects.ContainsKey(shown)) Note("BAD moved a thing that is gone"); }
    public void Hide(int shown) { if (!Objects.Remove(shown)) Note("BAD hid a thing twice"); }
    public void Play(Clip clip, double angle, double speed) { Clips.Add((Clock, clip)); if (!double.IsFinite(angle) || speed <= 0) Note("BAD clip"); }
    public void Turn(double angle) { if (!double.IsFinite(angle)) Note("BAD turn"); }
    public void Slide(Spot to, double seconds) { _slide = (BossAt, to, Clock, seconds); if (!Free(to)) Note($"BAD slides into a wall in {Fight.Last}, from {(Free(BossAt) ? "a free" : "a blocked")} place"); }
    public void Coming(Shape shape, double seconds) { _warned.Add((shape, Clock + seconds)); Note("warn"); }
    internal double SplitAt; internal readonly List<(double At, double Angle)> Turned = [], Grew = [];
    public void Turn(int shown, double angle) { Check(Objects.TryGetValue(shown, out var o) && (o.Item1.StartsWith("split_") || o.Item1.StartsWith("trail_grows_"))); (o.Item1.StartsWith("split_") ? Turned : Grew).Add((Clock, angle)); }
    internal double ChangeFrom = double.NaN, HurtInChange;
    internal int Joins; public void Join() { Joins++; Note("joins"); }
    public void Sink(int shown, Spot at, bool under) { Check(Objects.TryGetValue(shown, out var o) && o.Item1 is "light_ray" or "light_trail"); Note((o.Item1 == "light_ray" ? "" : "trail ") + (under ? "sink" : "rise")); }
    void Check(bool ok) { if (!ok) Note("BAD: a beam broken in the wrong way"); }
    public void LightSound(Spot at, double direction) => Note(at.X == 0 ? "light off" : "light on");
    internal readonly List<(double At, double Angle)> Faced = []; internal double HurtBefore;
    public void Face(double angle) { if (!double.IsFinite(angle)) Note("BAD face"); Faced.Add((Clock, angle)); if (Boss.Metres(Middle) > .2) Note("BAD: he screams beside the middle"); }
    public void ScreamSound(Spot at, double direction, int side) => Note(side == 0 ? "scream cut" : "scream");
    internal readonly List<(double At, Cue Cue)> Sounds = []; internal readonly List<(double At, string Art, Spot From, double Angle, double Scale)> Seen = [];
    public void Sound(Cue cue, Spot at) { Sounds.Add((Clock, cue)); if (!Enum.IsDefined(cue)) Note("BAD sound"); }
    public void Reset() { Over = true; Note("reset"); }
    public void Hold(uint target, double seconds) { _heldUntil = Clock + seconds; Note("held"); }

    void Lose(double share, string by)
    {
        if (Clock >= ChangeFrom && Clock < ChangeFrom + Values.ChangeSeconds) HurtInChange += share;
        Hurt[by] = Hurt.GetValueOrDefault(by) + share;
        PlayerLife -= share * 5000;
        if (PlayerLife > 0) return;
        Deaths++;
        Note($"DIED of {by}; held until {_heldUntil - Clock:0.0}, {Middle.Metres(Player):0.0} m from the middle, {Player.Metres(_aim):0.0} m from its goal");
        PlayerLife = 5000;
    }

    public void Hit(Shape shape, Blow blow, uint? only = null)
    {
        Note("hit");
        if (Here && shape.Has(Player)) Lose(blow.Share, $"{Fight.Last} {blow.Type} {blow.Share}");
    }

    bool Bad(Spot at, double soon)
    {
        foreach (var (shape, when) in _warned) if (when > Clock - .3 && when <= Clock + 3.2 && shape.Has(at)) return true;
        foreach (var burn in Fight.Burns()) if (burn.Only is null && (burn.Where.Has(at) || burn.Where is Cone c && c.From.Metres(at) < c.Metres + 1.5)) return true;
        return Fight.LightIn(soon) is { } light && light.Has(at);
    }

    /// <summary>A step towards a place, round what is in the way.</summary>
    Spot Way(Spot from, Spot to, double metres)
    {
        metres = Math.Min(metres, from.Metres(to));
        foreach (double turn in (double[])[0, .5, -.5, 1, -1, 1.5, -1.5])
            if (from.Along(from.Angle(to) + turn, metres) is var next && Free(next)) return next;
        return from;
    }

    /// <summary>Four times a second the character looks for the nearest place where nothing will hit, and walks there.</summary>
    void Think()
    {
        if (Clock < _thinks) return;
        _thinks = Clock + .25;
        if (Fight.LightIn(.4) is { } light)
        {
            // Between two beams, 8 m out, with the light.
            double angle = Middle.Angle(Player), gap = Math.Tau / Beams.Count;
            double inside = Math.IEEERemainder(angle - light.First - gap / 2, gap);
            _aim = Middle.Along(angle - inside, 8);
            return;
        }
        if (Fight.ScreamIn(.1) is { } scream)
        {
            // Ahead of the beam, near him.
            double ahead = Math.IEEERemainder(Middle.Angle(Player) - scream.Angle, Math.Tau) * scream.Side;
            _aim = Middle.Along(scream.Angle + scream.Side * Math.Clamp(ahead, 1.1, 2.2), 4);
            return;
        }
        _aim = Player;
        if (!Bad(Player, .3)) { if (BossAt.Metres(Player) > 6) _aim = Player.Along(Player.Angle(BossAt), 1); if (Bad(_aim, .3) || !Free(_aim)) _aim = Player; return; }
        double best = double.MaxValue;
        for (int r = 1; r <= 24; r++)
            for (int a = 0; a < 16; a++)
            {
                var at = Player.Along(a * Math.Tau / 16, r * .5);
                double cost = r;
                if (cost >= best || !Free(at) || Bad(at, .5)) continue;
                (best, _aim) = (cost, at);
            }
    }

    internal void Run(double seconds, double frame, Func<bool>? until = null)
    {
        double end = Clock + seconds;
        while (Clock < end && !Over && Life > 0 && until?.Invoke() != true)
        {
            double dt = frame * (.5 + Random.NextDouble());
            Clock += dt;
            if (_slide is { } s)
            {
                double t = Math.Clamp((Clock - s.Start) / s.Seconds, 0, 1);
                BossAt = new(s.From.X + (s.To.X - s.From.X) * t, s.From.Y + (s.To.Y - s.From.Y) * t);
                if (t >= 1) _slide = null;
            }
            if (Here && Dodges)
            {
                Think();
                if (Clock >= _heldUntil && Player.Metres(_aim) > .05)
                {
                    Player = Way(Player, _aim, 37 / Spot.Cells * dt);
                }
            }
            Fight.Step(dt);
            if (Here && Fight.Stands) { Stood += dt; LongestStood = Math.Max(LongestStood, _stands += dt); if (_stands > .2 && _stands - dt <= .2) Note($"longest stand after {Fight.Last}, he {(Free(BossAt) ? "is free" : "is in a wall")}, {BossAt.Metres(Player):0.0} m from the player, {Middle.Metres(BossAt):0.0} m from the middle"); } else _stands = 0;
            if (Here) foreach (var blow in Fight.On(Fight.Burns(), Player, 7).ToArray()) Lose(blow.Share * dt, "over time " + blow.Share);
            PlayerLife = Math.Min(5000, PlayerLife + 5000 * .12 * dt);      // flasks and leech of a plain character
            if (!Untouched) Life = Gate.Damage((uint)Life, (uint)MaxLife, (int)Math.Min(int.MaxValue, Rate * dt * (Weak ? 1.25 : 1)));
            foreach (var (id, o) in Objects) if (Clock > o.Ends + .5) { Note($"BAD {o.Art} stays on the floor"); Objects.Remove(id); }
            _warned.RemoveAll(w => w.At < Clock - 1);
        }
    }
}

internal static class SimTest
{
    internal static void Run(Action<bool, string> check)
    {
        // ---- areas
        var o = new Spot(100, 100);
        Spot At(double degrees, double metres) => o.Along(degrees * Math.PI / 180, metres);
        var cone = new Cone(o, 0, 30, 4);
        check(cone.Has(At(0, 3.9)) && cone.Has(At(29, 3)) && !cone.Has(At(31, 3)) && !cone.Has(At(0, 4.1)) && !cone.Has(At(180, 1)) && cone.Has(o), "the cone: 4 m, 30 degrees to each side");
        var back = new Cone(o, Math.PI, 30, 4);
        check(back.Has(At(-175, 3)) && back.Has(At(175, 3)) && !back.Has(At(0, 3)), "a cone across the half turn");
        var a = new Strip(o, .7, 2.4, .8); var b = new Strip(o.Along(.7, 2.4), .7, 2.4, .8);
        check(Enumerable.Range(0, 480).All(i => { var p = o.Along(.7, i * .01 + .005); return a.Has(p) != b.Has(p); }), "pieces in a row never hit twice and leave no gap");
        var beams = new Beams(o, .3, 24);
        int Lit(double metres) => Enumerable.Range(0, 36000).Count(i => beams.Has(o.Along(i * Math.Tau / 36000, metres)));
        check(new[] { 5.0, 12, 21 }.All(m => Math.Abs(Lit(m) * Math.Tau * m / 36000 / Beams.Count - 2 * LightPath.HalfMetres) < .03) && Lit(24.5) == 0, "four beams, each as wide 21 m out as 5 m out");
        var islands = Enumerable.Range(0, 6).Select(i => (Shape)Cone.Circle(o.Along(i * Math.Tau / 6, 11.5), 3)).ToArray();
        var all = new AllBut(o, 21.5, islands);
        check(!all.Has(o.Along(0, 11.5)) && all.Has(o) && all.Has(o.Along(Math.PI / 6, 11.5)) && !all.Has(o.Along(0, 22)), "everything but the islands");
        double far = 0;
        for (int i = 0; i < 4000; i++) { var p = o.Along(i * .37, 20 * Math.Sqrt(i / 4000.0)); far = Math.Max(far, islands.Cast<Cone>().Min(c => p.Metres(c.From) - 3)); }
        check(far / (37 / Spot.Cells) < Values.FloorWarning - .5, $"from everywhere an island is at most {far:0.0} m away: {far / (37 / Spot.Cells):0.0} s of running, {Values.FloorWarning} s of warning");
        check(Math.Abs(Values.Cut.Raw - 1750) < 1e-9 && Math.Abs(Values.Pillar.Raw - 10000) < 1e-9, "damage before resistances");

        // ---- the order
        var random = new Random(5);
        bool rules = true;
        var counts = new Dictionary<Attack, int>();
        var last = Attack.None;
        for (int i = 0; i < 20000; i++)
        {
            var now = new Values.Now(last, random.NextDouble() * 18, i % 2 == 0, random.Next(4) == 0, random.Next(3) == 0, random.Next(2) == 0);
            var next = Values.Next(now, random);
            if (next == Attack.None) { rules &= now.Raining && last == Attack.Cuts; last = Attack.None; continue; }
            rules &= next != last && next != Attack.Climax && (!now.Raining || next == Attack.Cuts) && (next != Attack.Rain || now.Late) && !(now.FaceStands && next is Attack.Face or Attack.Rain && now.FaceStands);
            counts[next] = counts.GetValueOrDefault(next) + 1; last = next;
        }
        check(rules && counts.Count == 6, "20000 choices keep the rules: " + string.Join(", ", counts.OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}")));
        check(Values.Lines.Count == Enum.GetValues<Line>().Length && Enum.GetValues<Attack>().Skip(1).Where(x => x != Attack.Scream).All(x => Values.Lines[Values.LineOf(x)].Length > 0), "every attack has lines of its own");

        var after = new Dictionary<Attack, int>(); last = Attack.None; rules = true;
        for (int i = 0; i < 20000; i++)
        {
            var now = new Values.Now(last, random.NextDouble() * 18, true, random.Next(4) == 0, random.Next(3) == 0, true, true, random.Next(3) == 0);
            var next = Values.Next(now, random);
            if (next == Attack.None) { last = next; continue; }
            rules &= next != last && next is not (Attack.Climax or Attack.Doll) && !(next is Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web && (now.Raining || now.FaceStands));
            after[next] = after.GetValueOrDefault(next) + 1; last = next;
        }
        check(rules && after.Count == 10 && !counts.Keys.Any(k => k is Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web), "the dance, the leash, the puppet and the web come only with the second body and never into the rain or beside a skull: " + string.Join(", ", after.OrderBy(c => c.Key).Select(c => $"{c.Key} {c.Value}")));

        // ---- whole fights
        foreach (var (name, frame) in new[] { ("60 frames", 1 / 60.0), ("8 frames", 1 / 8.0) })
        {
            double shortest = 9999, longest = 0; int deaths = 0, bad = 0, most = 0; bool order = true, steps = true, clean = true;
            var hurt = new Dictionary<string, double>();
            var fights = Enumerable.Range(0, 25).AsParallel().AsOrdered().WithDegreeOfParallelism(8).Select(seed => { var s = new SimStage(seed * 7, 400_000); s.Run(900, frame); return s; }).ToArray();
            foreach (string line in fights.SelectMany(f => f.Log).Where(l => l.What.StartsWith("DIED of Climax Fire 20")).Select(l => l.What).Take(4)) Console.WriteLine("  " + line);
            foreach (var s in fights)
            {
                (shortest, longest, deaths, most) = (Math.Min(shortest, s.Clock), Math.Max(longest, s.Clock), deaths + s.Deaths, Math.Max(most, s.MostShown));
                foreach (var (k, v) in s.Hurt) hurt[k] = hurt.GetValueOrDefault(k) + v / 25;
                bad += s.Log.Count(l => l.What.StartsWith("BAD"));
                foreach (string line in s.Log.Where(l => l.What.StartsWith("BAD")).Select(l => l.What).Distinct().Take(3)) Console.WriteLine("  " + line);
                // Every blow has a line before it, and lines are never two at once.
                var says = s.Log.Where(l => l.What.StartsWith("say")).ToArray();
                for (int i = 1; i < says.Length; i++) order &= says[i].At - says[i - 1].At > .69 && (says[i].What != says[i - 1].What);
                order &= says.Length > 0 && says[0].What == "say Start" && s.Log.First(l => l.What == "warn").At > says[1].At;
                steps &= s.Life == 0 && Values.Steps.All(p => s.Log.Any(l => l.What == $"hold {p}") && s.Log.Any(l => l.What == $"release {p}"))
                    && says.Count(l => l.What == "say Climax") is 2 or 3 && says.Count(l => l.What == "say Kneel") == 1;
                s.Fight.Clear();
                clean &= s.Objects.Count == 0;
            }
            check(bad == 0, $"{name}: 25 fights without a step wrong ({bad})");
            check(order, $"{name}: he speaks before every attack, never the same attack twice in a row");
            check(steps, $"{name}: all nineteen steps, the Reliquary at 75% and 25%, the kneeling once, then he dies");
            foreach (string line in fights.SelectMany(f => f.Log).Where(l => l.What.StartsWith("longest stand")).Select(l => l.What).Take(6)) Console.WriteLine("  " + line);
            check(fights.Max(f => f.LongestStood) < .2, $"{name}: he never just stands (longest {fights.Max(f => f.LongestStood):0.00} s, {fights.Average(f => f.Stood):0.0} s in a whole fight)");
            check(fights.All(f => f.Clips.Any(c => c.Clip == Clip.Run) && f.Clips.Zip(f.Clips.Skip(1)).Count(p => p.First.Clip == Clip.Run && p.Second.Clip == Clip.Run) < f.Clips.Count / 4), $"{name}: his run is one clip while he runs, not begun anew at every turn");
            var gaps = fights.SelectMany(f => f.Clips.Where(c => c.Clip is Clip.Cuts or Clip.Rush or Clip.Throw or Clip.Face or Clip.Claws or Clip.Rain or Clip.WDance or Clip.WLeash or Clip.WPuppet or Clip.WWeb).Select(c => c.At).ToArray() is var at ? at.Zip(at.Skip(1), (a, b) => b - a) : []).Order().ToArray();
            Console.WriteLine($"  {name}: from one attack to the next {gaps[gaps.Length / 2]:0.0} s in the middle");
            check(clean, $"{name}: nothing stays on the floor; at most {most} effects at once");
            Console.WriteLine($"  {name}: 400 000 damage a second: {shortest:0} to {longest:0} s; a plain character that dodges late dies {deaths / 25.0:0.0} times; hurt per fight: {string.Join(", ", hurt.OrderByDescending(h => h.Value).Take(12).Select(h => $"{h.Key}={h.Value:0.0}"))}");
        }
        var strong = new SimStage(3, 1e12);
        strong.Run(900, 1 / 60.0);
        check(strong.Life == 0 && strong.Clock > 60, $"with any damage at all he stands {strong.Clock:0} s: no one-shot");
        var idle = new SimStage(4, 0) { Dodges = false };
        idle.Run(140, 1 / 60.0);
        check(idle.Deaths > 5 && idle.Log.Any(l => l.What == "say Climax"), $"who stands still dies ({idle.Deaths} times in 140 s); without damage the Reliquary opens after {Values.ClimaxByTime} s");
        double first = idle.Log.First(l => l.What == "say Climax").At;
        check(first > Values.ClimaxByTime && first < Values.ClimaxByTime + 8, $"it came at {first:0.0} s");
        var gone = new SimStage(5, 400_000);
        gone.Run(20, 1 / 60.0); gone.Here = false; gone.Run(30, 1 / 60.0);
        check(gone.Over && gone.Clock is > 29.9 and < 30.5 && gone.Objects.Count == 0, $"left alone he goes back after 10 s: {gone.Clock:0.0}");
        var plain = new SimStage(6, 400_000, climax: false);
        plain.Run(900, 1 / 60.0);
        check(plain.Life == 0 && plain.Log.All(l => l.What != "say Climax"), "outside the arena the fight goes on without the Reliquary");

        // ---- the change at half his life, in the fight itself
        check(Enumerable.Range(0, 24).AsParallel().WithDegreeOfParallelism(8).All(seed =>
        {
            var s = new SimStage(40 + seed, 400_000, climax: seed % 3 != 0);
            s.Run(900, 1 / 60.0);
            double began = s.Log.First(l => l.What == "say Kneel").At, joins = s.Log.First(l => l.What == "joins").At - began, freed = s.Log.First(l => l.What == "release 50").At - began;
            double next = s.Log.First(l => l.What is "warn" or "hit" or "scream" && l.At > began).At - began;
            bool ok = s.Log.Count(l => l.What == "say Kneel") == 1 && s.Joins == 1 && s.Life == 0 && s.HurtInChange == 0 && !double.IsNaN(s.ChangeFrom) && s.Log.All(l => !l.What.StartsWith("BAD"))
                && Math.Abs(joins - Values.ChangeBursts - Values.ChangeHidden) < .05 && Math.Abs(freed - Values.ChangeSeconds) < .05 && next >= Values.ChangeSeconds + Values.ChangeBreath - .05 && next < Values.ChangeSeconds + 6;
            if (!ok) Console.WriteLine($"  change {seed}: joins {joins:0.00}, freed {freed:0.00}, next {next:0.00}, hurt {s.HurtInChange:0.00}, life {s.Life}, bad {s.Log.FirstOrDefault(l => l.What.StartsWith("BAD")).What}");
            return ok;
        }), $"at half his life he changes bodies once, in the burst's fire; {Values.ChangeSeconds} s, nobody is hurt meanwhile, then he fights on to his death");
        var left = new SimStage(60, 0) { Dodges = false };
        left.Fight.Passive = true; left.Fight.ChangeNow(); left.Run(1.5, 1 / 60.0); left.Here = false; left.Run(14, 1 / 60.0);
        check(left.Over && left.Objects.Count == 0, "everybody leaves while he changes: he goes back to his place");
        check(plain.Joins == 1, "outside the arena he changes too");
        var asked = new SimStage(61, 400_000, climax: false); asked.Run(3, 1 / 60.0); asked.Fight.Join(); asked.Fight.Join(); asked.Run(900, 1 / 60.0);
        check(asked.Joins == 1 && asked.Life == 0 && asked.Log.All(l => !l.What.StartsWith("BAD")), "/bearer joined: he changes once and fights on to his death");

        // ---- the light: touched once, held 1.5 s, half a second to step out, then it burns
        var lit = new SimStage(8, 0) { Dodges = false };
        lit.Fight.Passive = true;
        lit.Fight.Begin(Attack.Climax);
        lit.Player = lit.Middle.Along(1, 8);
        lit.Run(Values.Calling + LightPath.Shuts + .2, 1 / 60.0);
        var held = lit.Log.Where(l => l.What == "held").Select(l => l.At).ToArray();
        check(held.Length >= 2 && held.Zip(held.Skip(1)).All(p => p.Second - p.First >= Values.HoldSeconds + Values.FreeSeconds - .05), $"the light holds a standing character {held.Length} times, at least {Values.HoldSeconds + Values.FreeSeconds} s apart");
        // ---- a beam ends on whoever stands in it and two leave from there; when they are out it is one again. Reckoned apart from the fight
        var log = lit.Log.Where(l => l.What is "sink" or "rise" || l.What.StartsWith("split_")).ToArray();
        double lightCame = Values.Calling;
        double LightTurn(double at) => lit.First + LightPath.Angle(at - lightCame) * Math.PI / 180;
        bool In(double at) => at >= lightCame + LightPath.Opens && at < lightCame + LightPath.Shuts && new Beams(lit.Middle, LightTurn(at), LightPath.FarMetres).Has(lit.Player);
        double[] Of(string what) => [.. log.Where(l => l.What.StartsWith(what)).Select(l => l.At)];
        var ins = Enumerable.Range(0, 20000).Select(i => i * .001).Where(In).ToArray();
        int touches = ins.Where((t, i) => i == 0 || t - ins[i - 1] > .0015).Count();
        var (sinks, rises, opens, closes, open) = (Of("sink"), Of("rise"), Of("split_opens"), Of("split_closes"), Of("split_held"));
        check(touches >= 3 && new[] { sinks, rises, opens, closes }.All(x => x.Length == touches), $"each of {touches} touches takes the beam away once, opens it, closes it and brings it back once ({sinks.Length}, {opens.Length}, {closes.Length}, {rises.Length})");
        check(sinks.Zip(opens).All(p => p.First == p.Second && In(p.First)) && closes.Zip(opens).All(p => p.First - p.Second >= Values.TouchLeast - .02 && !In(p.First) && (In(p.First - .018) || p.First - p.Second < Values.TouchLeast + .02)), $"it opens as it touches and closes in the frame after, 0.3 s at least: {string.Join(", ", opens.Zip(closes).Select(p => $"{p.Second - p.First:0.00} s"))}");
        check(rises.Zip(closes).All(p => p.First - p.Second is > .19 and < .24), $"the beam comes back when the two have closed to one: {string.Join(", ", rises.Zip(closes).Select(p => $"{p.First - p.Second:0.000} s"))}");
        // the floor behind a beam: it cools where it is when the beam is put away, grows when it is back, and the running one is never away for longer
        var (tSinks, tRises, cools, grown) = (lit.Log.Where(l => l.What == "trail sink").ToArray(), lit.Log.Where(l => l.What == "trail rise").ToArray(), lit.Log.Where(l => l.What.StartsWith("trail_cools_")).ToArray(), lit.Log.Where(l => l.What.StartsWith("trail_grows_")).ToArray());
        double Way(double at) => LightPath.Angle(at - lightCame) - LightPath.Angle(Math.Max(at - lightCame - LightPath.Glows, Math.Min(at - lightCame, LightPath.Opens)));
        static double Wide(string art) => (art[12] == 'l' ? 1 : -1) * double.Parse(art[13..]);
        check(tSinks.Length > 0 && tSinks.Length == tRises.Length && tSinks.Zip(tRises).All(p => p.Second.At > p.First.At) && cools.All(c => sinks.Contains(c.At)) && grown.All(g => rises.Contains(g.At)), $"the glow behind the beam cools at a touch and grows when the beam is back ({cools.Length} and {grown.Length} times, away {tSinks.Length}, back {tRises.Length})");
        check(grown.All(g => Math.Abs(Wide(g.What) - Way(g.At + LightPath.Glows)) < 2.6) && cools.All(c => Math.Abs(Wide(c.What)) < Math.Abs(Way(c.At)) + 1.6 && Wide(c.What) * Way(c.At) > 0), $"it is as wide as the beam was fast, on the side it came from: {string.Join(", ", cools.Select(c => $"{Wide(c.What)} of {Way(c.At):0.0}"))}; grows to {string.Join(", ", grown.Select(g => $"{Wide(g.What)} of {Way(g.At + LightPath.Glows):0.0}"))}");
        check(lit.Grew.Count > 0 && lit.Grew.All(t => Math.Abs(Math.IEEERemainder(t.Angle - LightTurn(t.At), Math.PI / 2)) < 1e-6), "while it grows it turns with the light");
        double worst = lit.Turned.Max(t => Math.Abs(Math.IEEERemainder(t.Angle - LightTurn(t.At), Math.PI / 2)));
        check(worst < 1e-6 && lit.Turned.Count > 40, $"what is shown turns with the light in every frame ({lit.Turned.Count} turns, at most {worst:0.0000000} off)");
        double[] whole = [.. opens.Concat(open).Concat(closes).Concat(lit.Turned.Select(t => t.At)).Distinct().Order()];
        double stood = opens.Zip(rises).Max(p => { double[] seen = [.. whole.Where(t => t >= p.First && t < p.Second), p.Second]; return seen.Zip(seen.Skip(1)).Max(x => x.Second - x.First); });
        check(stood < .035, $"no frame of a touch stands still: at most {stood:0.000} s between two of them");
        check(new[] { 0.1, 1.7, 3.1, 4.6, 6 }.All(a => Enumerable.Range(0, 4).All(k => new Beams(lit.Middle, a, 24).Index(lit.Middle.Along(a + k * Math.PI / 2 + .03, 9)) == k)), "the right one of the four");
        lit.Run(5, 1 / 60.0);
        check(lit.Log.Any(l => l.What == "exhausted") && lit.Log.Any(l => l.What == "light off"), "after the floor breaks he is exhausted");
        // ---- her scream
        var firsts = Enumerable.Range(0, 12).AsParallel().AsOrdered().WithDegreeOfParallelism(8).Select(seed => { var s = new SimStage(200 + seed, 400_000); s.Run(900, 1 / 60.0); return s; }).ToArray();
        static bool Wail(Clip c) => c is Clip.WailL or Clip.WailR;
        check(firsts.All(s => s.Log.All(l => !l.What.StartsWith("BAD")) && s.Life == 0 && s.Clips.Any(c => Wail(c.Clip))), "with the second body he still fights to his death, and she screams");
        check(firsts.All(s => { double film = s.Log.First(l => l.What == "joins").At; var after = s.Clips.First(c => c.At > film && c.Clip is not (Clip.Idle or Clip.Run or Clip.Kneel)); return Wail(after.Clip) && s.Clips.All(c => !Wail(c.Clip) || c.At > film); }), "the scream is the first thing after the change, and never comes before it");
        static bool Hits(Clip c) => Wail(c) || c is Clip.WDance or Clip.WLeash or Clip.WPuppet or Clip.WWeb or Clip.Cuts or Clip.Rush or Clip.Throw or Clip.Face or Clip.Claws or Clip.Rain;
        int least = firsts.Min(s => { var list = s.Clips.Select(c => c.Clip).Where(Hits).ToArray(); var at = list.Select((c, i) => (c, i)).Where(x => Wail(x.c)).Select(x => x.i).ToArray(); return at.Length < 2 ? 99 : at.Zip(at.Skip(1), (a, b) => b - a).Min(); });
        double many = firsts.Average(s => s.Clips.Count(c => Wail(c.Clip)));
        check(least >= Values.ScreamRest + 1 && many is > 1.5 and < 8, $"every {least}th attack at the earliest, {many:0.0} times in a fight");
        check(firsts.All(s => { double film = s.Log.First(l => l.What == "joins").At; return s.Clips.All(c => c.Clip != Clip.Throw || c.At < film); }), "he does not throw the doll that sits on his shoulders");
        check(firsts.Max(s => s.LongestStood) < .2, "and he never just stands");
        var stands = new SimStage(300, 0) { Dodges = false }; stands.Fight.Passive = true; stands.Fight.Join(); stands.Player = stands.Middle.Along(2, 7); stands.Fight.Begin(Attack.Scream);
        stands.Run(16, 1 / 60.0);
        double came = stands.Log.First(l => l.What == "scream").At, hits = stands.Log.Where(l => l.What == "hit").Select(l => l.At).DefaultIfEmpty(-1).First();
        check(stands.Deaths > 0 && hits - came > ScreamPath.Moves + 1.5 && hits - came < ScreamPath.Moves + 2.1, $"it starts beside the player and reaches who stands still {hits - came:0.0} s after the breath; they die");
        check(stands.Faced.Zip(stands.Faced.Skip(1)).All(p => Math.Abs(p.Second.Angle - p.First.Angle) < 1.6 * Math.PI / 180) && Math.Abs(Math.Abs(stands.Faced[^1].Angle - stands.Faced[0].Angle) - ScreamPath.Total * Math.PI / 180) < .01, $"he turns with it in every frame, {ScreamPath.Total} degrees in all");
        var runs = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(8).Select(seed => { var s = new SimStage(400 + seed, 0); s.Fight.Passive = true; s.Fight.Join(); s.Player = s.Middle.Along(seed, 2 + seed % 15); s.BossAt = s.Middle.Along(seed * 2.4, 3 + seed % 13); s.Fight.Begin(Attack.Scream); s.Run(20, 1 / 60.0); return s; }).ToArray();
        check(runs.All(s => s.Log.All(l => !l.What.StartsWith("BAD")) && s.Objects.Count == 0) && runs.Sum(s => s.Deaths) == 0, $"a plain character that runs ahead of it near him lives: {runs.Sum(s => s.Deaths)} deaths in 60 screams, {runs.Count(s => s.Hurt.Count > 0)} were touched");
        var behind = new SimStage(301, 0) { Dodges = false }; behind.Fight.Passive = true; behind.Fight.Join(); behind.Fight.Begin(Attack.Scream); behind.Run(14, 1 / 60.0);
        int most5 = 0; { var s = new SimStage(302, 0) { Dodges = false, Here = true }; s.Fight.Passive = true; s.Fight.Join(); s.Fight.Begin(Attack.Scream); for (int i = 0; i < 160; i++) { s.Run(.1, 1 / 60.0); most5 = Math.Max(most5, s.Fight.Burns().Count()); } check(!s.Fight.Burns().Any(), "the floor cools down"); }
        check(most5 is > 24 and < 31, $"the floor burns {Values.ScreamBurns} s behind it: at most {most5} strips");
        var cut = new SimStage(303, 0); cut.Fight.Passive = true; cut.Fight.Join(); cut.Fight.Begin(Attack.Scream); cut.Run(6, 1 / 60.0); cut.Fight.Clear();
        check(cut.Log.Any(l => l.What == "scream cut") && cut.Objects.Count == 0 && cut.Fight.ScreamIn(0) is null, "broken off, the beam and its sound are gone");
        var first1 = new SimStage(304, 0); first1.Fight.Passive = true; first1.Fight.Begin(Attack.Scream); first1.Run(3, 1 / 60.0);
        check(first1.Clips.All(c => !Wail(c.Clip)), "his first body cannot scream");
        // ---- the dance and the leash
        static SimStage Second(int seed, Attack attack, double angle, double metres, Action<SimStage>? each = null, bool dodges = false, double seconds = 7)
        {
            var s = new SimStage(seed, 0) { Dodges = dodges };
            s.Fight.Passive = true; s.Fight.Join(); s.Player = s.BossAt.Along(angle, metres); s.Fight.Begin(attack);
            for (double t = 0; t < seconds; t += 1 / 60.0) { s.Run(1e-6, 1 / 60.0); each?.Invoke(s); }
            s.Run(3, 1 / 60.0);
            return s;
        }
        double Took(SimStage s, string what) => s.Hurt.Where(h => h.Key.Contains(what)).Sum(h => h.Value);
        double clear = Enumerable.Range(0, 64).Select(i => i * Math.Tau / 64).First(a => Enumerable.Range(0, 180).All(i => new SimStage(1, 0) is var s && s.Free(s.BossAt.Along(a, i * .1))) );
        var stood1 = Second(500, Attack.Dance, clear, 8);
        check(Math.Abs(Took(stood1, "Fire") - 3 * .40) < 1e-9 && Took(stood1, "Physical") == 0 && stood1.Clips.Count(c => c.Clip == Clip.WDance) == 1, $"dance: who stands 8 m away takes three sickles, once each, and not the ring ({string.Join(", ", stood1.Hurt.Select(h => $"{h.Key}={h.Value:0.00}"))})");
        var close = Second(501, Attack.Dance, clear, 1.9);
        check(Math.Abs(Took(close, "Physical") - 4 * .35) < 1e-9 && Took(close, "Fire") == 0, "dance: who stands beside him takes the four cuts, and no sickle on top of its cut");
        var rim = Second(502, Attack.Dance, clear, 3.6);
        check(Math.Abs(Took(rim, "Fire") - .40) < 1e-9, "dance: 3.6 m away the ring's fire reaches them, once");
        double[] sickles = [.. stood1.Log.Where(l => l.What == "hit").Select(l => l.At)];
        check(sickles.Zip(Values.DanceCuts).All(p => p.First - p.Second is > .40 and < .56), $"dance: a sickle needs its time to come, 6.5 m at 14 m a second ({string.Join(", ", sickles.Zip(Values.DanceCuts).Select(p => $"{p.First - p.Second:0.00} s"))})");
        var towards = Second(503, Attack.Dance, clear, 14, s => { if (s.Player.Metres(s.BossAt) > 4.4) s.Player = s.Player.Along(s.Player.Angle(s.BossAt), 4 / 60.0); });
        check(Math.Abs(Took(towards, "Fire") - 1.20) < 1e-9, "dance: who runs towards them does not slip through between two pieces");
        var danced = Enumerable.Range(0, 60).AsParallel().WithDegreeOfParallelism(8).Select(i => Second(600 + i, Attack.Dance, i, 3 + i % 11, dodges: true)).ToArray();
        check(danced.All(s => s.Log.All(l => !l.What.StartsWith("BAD"))) && danced.Average(s => s.Hurt.Values.Sum()) < .5, $"dance: a plain character that steps aside takes {danced.Average(s => s.Hurt.Values.Sum()):0.00} of its life on average, {danced.Count(s => s.Hurt.Count == 0)} of 60 nothing");

        foreach (double metres in new[] { 1.8, 5, 9.3, 13.6 })
        {
            var caught = Second(510, Attack.Leash, clear, metres);
            var at = caught.Log.Where(l => l.What == "hit").Select(l => l.At).ToArray();
            double held1 = caught.Log.First(l => l.What == "held").At;
            check(at.Length == 2 && Math.Abs(at[1] - Values.LeashLands) < .04 && Math.Abs(caught.Hurt.Values.Sum() - .80) < 1e-9 && at[0] >= Values.LeashLeaves && at[0] <= Values.LeashOut + .03 && at[1] - held1 >= .98 && caught.Clips.Select(c => c.Clip).SequenceEqual([Clip.WLeash, Clip.WPounce, Clip.Idle]) && caught.Clips[^1].At > 3.2
                && Math.Abs(caught.BossAt.Metres(caught.Player) - Math.Min(metres, Values.LeashStops)) < .35, $"leash: {metres} m away it catches after {at[0] - Values.LeashLeaves:0.00} s, he lands {at[^1] - at[0]:0.00} s later, {caught.BossAt.Metres(caught.Player):0.0} m from them; 25% and 55%");
        }
        var past = Second(511, Attack.Leash, clear, 9, s => { if (s.Clock is > .60 and < .95) s.Player = s.Player.Along(clear + Math.PI / 2, 4 / 60.0); });
        check(past.Hurt.Count == 0 && past.Clips.All(c => c.Clip != Clip.WPounce), "leash: one step to the side after he has aimed, and it passes");
        check(Values.LeashSeconds - Values.LeashOut is >= 1.2 and < 1.5 && past.Clips[^1].Clip == Clip.Idle && past.Clips[^1].At is > 2.6 and < 2.8 && Math.Abs(Values.Collar(Values.LeashOut - Values.LeashLeaves) - 14.12) < 1e-9, $"leash: when it has missed he stands open for {Values.LeashSeconds - Values.LeashOut:0.0} s");
        var leashed = Enumerable.Range(0, 60).AsParallel().WithDegreeOfParallelism(8).Select(i => Second(700 + i, Attack.Leash, i, 3 + i % 11, dodges: true)).ToArray();
        check(leashed.All(s => s.Log.All(l => !l.What.StartsWith("BAD"))) && leashed.Count(s => s.Hurt.Count > 0) < 20, $"leash: it catches {leashed.Count(s => s.Hurt.Count > 0)} of 60 plain characters that dodge");
        foreach (var attack in new[] { Attack.Dance, Attack.Leash, Attack.Puppet, Attack.Web }) { var one1 = new SimStage(512, 0); one1.Fight.Passive = true; one1.Fight.Begin(attack); one1.Run(4, 1 / 60.0); check(one1.Clips.All(c => c.Clip < Clip.WailL) && one1.Hurt.Count == 0, $"his first body cannot do the {attack}".ToLowerInvariant()); }
        check(firsts.All(s => { double film = s.Log.First(l => l.What == "joins").At; return s.Clips.All(c => c.Clip < Clip.WDance || c.At > film); }) && firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WDance)) > 6 && firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WLeash)) > 6, $"in 12 whole fights {firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WDance))} dances and {firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WLeash))} leashes, all in the second phase");
        // ---- the puppet: five ways, each through the player's place when its chain goes taut
        const double Frame = 1 / 60.0;
        var spots = Enumerable.Range(0, 200).Select(i => new Spot(356, 356).Along(i * 2.399, 16 * Math.Sqrt((i + .5) / 200))).ToArray();
        static SimStage Alone(int seed, Attack attack, Spot boss, Spot player, bool dodges, Action<SimStage>? each = null)
        {
            var s = new SimStage(seed, 0) { Dodges = dodges, BossAt = boss, Player = player };
            s.Fight.Passive = true; s.Fight.Join(); s.Fight.Begin(attack);
            for (double t = 0; t < 7; t += Frame) { s.Run(1e-6, Frame); each?.Invoke(s); }
            s.Run(5, Frame);
            return s;
        }
        int good = 0, heard = 0, quiet = 0; double least1 = 99, most1 = 0; List<string> odd = [];
        for (int i = 0; i < 200; i++)
        {
            var s = Alone(900 + i, Attack.Puppet, spots[i], spots[(i * 7 + 3) % 200], false);
            var taut = s.Seen.Where(x => x.Art.StartsWith("taut_r") || x.Art.StartsWith("taut_l")).ToArray(); var ways = s.Seen.Where(x => x.Art.StartsWith("way_")).ToArray(); var struck = s.Log.Count(l => l.What == "hit");
            double Long((double At, string Art, Spot From, double Angle, double Scale) x) => int.Parse(x.Art[(x.Art.LastIndexOfAny(['r', 'l']) + 1)..]) * x.Scale;
            bool through = taut.All(x => new Strip(x.From, x.Angle, Long(x) + .5, Values.PuppetHalf).Has(s.Player) || x.From.Metres(s.Player) < .3), together = taut.Skip(1).Zip(ways).All(p => Math.Abs(p.First.At - p.Second.At) < 1e-9), same = taut.Zip(ways).All(p => p.First.From == p.Second.From && p.First.Angle == p.Second.Angle && p.First.Scale == p.Second.Scale);
            foreach (var x in ways) { least1 = Math.Min(least1, Long(x)); most1 = Math.Max(most1, Long(x)); }
            bool ok = taut.Length == 5 && ways.Length == 5 && through && together && same && struck == 5 && Math.Abs(s.Hurt.Where(h => h.Key.Contains("Physical")).Sum(h => h.Value) - 3) < 1e-9;
            if (ok) good++; else if (odd.Count < 4) odd.Add($"{i}: {taut.Length} chains, {ways.Length} ways, through {through}, struck {struck}, scales {string.Join(" ", taut.Select(x => $"{x.Art}*{x.Scale:0.00}"))}");
            if (s.Log.All(l => !l.What.StartsWith("BAD")) && s.Objects.Count == 0) quiet++; else if (odd.Count < 8) odd.Add($"{i}: " + string.Join("; ", s.Log.Where(l => l.What.StartsWith("BAD")).Select(l => l.What).Distinct()));
            if (s.Sounds.Count(x => x.Cue == Cue.ChainTaut) == 5 && s.Sounds.Count(x => x.Cue == Cue.ChainTears) == 5 && s.Sounds.Count(x => x.Cue == Cue.ChainSnaps) == 1) heard++;
        }
        check(good == 200 && quiet == 200 && heard == 200, $"puppet: from 200 places five chains through a standing player, each hits once for 60%, the next goes taut the moment the last tears him; ways {least1:0.0} to {most1:0.0} m. {good}, {quiet}, {heard} of 200 {string.Join(" | ", odd)}");
        var ran = Enumerable.Range(0, 200).AsParallel().WithDegreeOfParallelism(8).Select(i => Alone(1200 + i, Attack.Puppet, spots[i], spots[(i * 7 + 3) % 200], true)).ToArray();
        check(ran.All(s => s.Log.All(l => !l.What.StartsWith("BAD"))) && ran.Count(s => s.Hurt.Any(h => h.Key.Contains("Physical"))) <= 30, $"puppet: of 200 plain characters that step aside at 3.4 m a second he struck {ran.Count(s => s.Hurt.Any(h => h.Key.Contains("Physical")))}; {ran.Count(s => s.Hurt.Count == 0)} lose nothing, {ran.Average(s => s.Hurt.Values.Sum()):0.00} of a life on average");
        var burnt = Alone(1500, Attack.Puppet, new(356, 356), new Spot(356, 356).Along(clear, 8), false); double fire5 = burnt.Hurt.Where(h => h.Key.Contains("over time")).Sum(h => h.Value);
        check(fire5 is > .9 and < 2.6, $"puppet: who stays standing in his ways burns for {fire5:0.00} of a life; it is gone 5 s later");
        // ---- the web
        int fair = 0, tidy = 0; odd.Clear(); int[] times = new int[5];
        for (int i = 0; i < 200; i++)
        {
            var s = Alone(1600 + i, Attack.Web, spots[i], spots[(i * 7 + 3) % 200], false);
            var rays = s.Seen.Where(x => x.Art.StartsWith("web_")).ToArray(); double facing = spots[i].Angle(spots[(i * 7 + 3) % 200]); int due = 0;
            foreach (var burst in rays.GroupBy(r => r.At)) if (burst.Any(r => new Strip(r.From, r.Angle, r.From.Metres(s.Player) + 1, Values.WebHalf).Has(s.Player) && Enumerable.Range(1, (int)(r.From.Metres(s.Player) * 10)).All(k => s.Free(r.From.Along(r.Angle, k * .1))))) due++;
            int struck = s.Log.Count(l => l.What == "hit"); times[struck]++;
            bool ends = rays.All(r => { double free = 0; while (free < 45 && s.Free(r.From.Along(r.Angle, free + .1))) free += .1; double over = int.Parse(r.Art[5..]) * r.Scale - free; return over > .2 && (over < 2.05 || free > 22); });
            if (rays.Length is > 8 and <= 12 && struck >= due && struck <= due + 1 && ends && rays.Select(r => Math.Round(r.At, 3)).Distinct().Count() == 4) fair++; else if (odd.Count < 4) odd.Add($"{i}: {rays.Length} rays, {struck} struck, {due} due, ends {ends}");
            if (s.Log.All(l => !l.What.StartsWith("BAD")) && s.Objects.Count == 0 && s.Sounds.Count(x => x.Cue == Cue.WebBursts) == 4) tidy++; else if (odd.Count < 8) odd.Add($"{i}: " + string.Join("; ", s.Log.Where(l => l.What.StartsWith("BAD")).Select(l => l.What).Distinct()));
        }
        check(fair == 200 && tidy == 200 && times[1] > 100, $"web: from 200 places four times three beams, each ends in a wall or a column, no farther than 2 m in, and hits whoever stands in it once; hit 0-4 times: {string.Join(" ", times)}. {fair}, {tidy} of 200 {string.Join(" | ", odd)}");
        var webbed = Enumerable.Range(0, 200).AsParallel().WithDegreeOfParallelism(8).Select(i => Alone(1900 + i, Attack.Web, spots[i], spots[(i * 7 + 3) % 200], true)).ToArray();
        check(webbed.All(s => s.Log.All(l => !l.What.StartsWith("BAD"))) && webbed.Count(s => s.Hurt.Count > 0) <= 30, $"web: it struck {webbed.Count(s => s.Hurt.Count > 0)} of 200 plain characters that step aside at 3.4 m a second");
        var walksIn = Alone(2200, Attack.Web, new(356, 356), new Spot(356, 356).Along(clear, 8), false, s => s.Player = new Spot(356, 356).Along(clear, 8).Along(clear + Math.PI / 2, s.Clock is > .4 and < 1.35 ? 1.6 : s.Clock < 1.6 ? 0 : 1.6));
        check(walksIn.Log.Count(l => l.What == "hit") == 1, "web: who walks into a beam while it still burns is hit too, once");
        foreach (var attack in new[] { Attack.Puppet, Attack.Web })
            foreach (double when in new[] { .5, 1.0, 1.35, 2.2, 4.0 })
            {
                var broken = new SimStage(2300, 0) { Dodges = false, BossAt = new(356, 356) }; broken.Fight.Passive = true; broken.Fight.Join(); broken.Player = broken.BossAt.Along(clear, 7); broken.Fight.Begin(attack); broken.Run(when, Frame); broken.Fight.Clear(); double had = broken.Hurt.Values.Sum(); int seen = broken.Shows, moved = broken.Clips.Count; broken.Run(4, Frame);
                check(broken.Objects.Count == 0 && broken.Hurt.Values.Sum() == had && broken.Shows == seen && broken.Log.All(l => !l.What.StartsWith("BAD")), $"{attack} broken off after {when} s leaves nothing behind, nothing burns".ToLowerInvariant());
            }
        check(firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WPuppet)) > 5 && firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WWeb)) > 5, $"in 12 whole fights {firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WPuppet))} puppets and {firsts.Sum(s => s.Clips.Count(c => c.Clip == Clip.WWeb))} webs");
        foreach (var attack in Enum.GetValues<Attack>().Skip(1))
        {
            var one = new SimStage(20 + (int)attack, 0) { Dodges = false };
            one.Fight.Passive = true; if (attack is Attack.Scream or Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web) one.Fight.Join(); one.Fight.Begin(attack); one.Run(45, 1 / 60.0);
            check(one.Hurt.Count > 0 && one.Objects.Count == 0 && one.Log.All(l => !l.What.StartsWith("BAD")), $"{attack}: {one.Shows} effects, hits a standing character for {string.Join(" + ", one.Hurt.Select(h => $"{h.Value:0.00}"))} of its life");
        }
    }
}
