namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>His movements, by their number in the .amd files, which is the order of their names. The last seven only the second body has: her scream with a growing angle and with a falling one, the dance, the leash, the leap on whom it caught, the puppet and the web.</summary>
internal enum Clip { Broken, Call, Channel, Claws, Cuts, Death, Face, Flinch, Idle, Kneel, Rain, Run, Rush, Throw, WailL, WailR, WDance, WLeash, WPounce, WPuppet, WWeb }

internal readonly record struct Target(uint Id, Spot At);

/// <summary>Where a fight takes place: the server in the game, a stand-in in servertest. Every time is in the fight's own seconds.</summary>
internal interface IStage
{
    Spot Boss { get; }
    IReadOnlyList<Target> Targets { get; }
    bool Free(Spot at);
    /// <summary>The share of life he has just been stopped at, or null.</summary>
    int? Reached { get; }
    void HoldLife();
    void ReleaseLife();
    void Untouchable(bool on);
    void Exhausted(bool on);
    void Say(Line line, string words);
    int Show(string art, Spot at, double angle, double seconds, double scale = 1);
    void Move(int shown, Spot to, double seconds);
    void Hide(int shown);
    /// <summary>Turned where it stands; its clip runs on.</summary>
    void Turn(int shown, double angle);
    /// <summary>What stands here goes deep under the floor, or comes back; its clip runs on meanwhile.</summary>
    void Sink(int shown, Spot at, bool under);
    /// <summary>His second body, with the doll on his shoulders, takes the place of the first: same spot, same life.</summary>
    void Join();
    void Play(Clip clip, double angle, double speed);
    /// <summary>He turns while his clip goes on.</summary>
    void Turn(double angle);
    /// <summary>He looks this way at once: his clip steps round with it, frame by frame.</summary>
    void Face(double angle);
    void Slide(Spot to, double seconds);
    /// <summary>This area will be hit in so many seconds. The game shows nothing of it, as no boss of Path of Exile marks the floor; the test's character runs by it.</summary>
    void Coming(Shape shape, double seconds);
    void Hit(Shape shape, Blow blow, uint? only = null);
    void Hold(uint target, double seconds);
    void LightSound(Spot at, double direction);
    /// <summary>She draws breath now, and her beam will start this way and go round to this side; side 0: it is over.</summary>
    void ScreamSound(Spot at, double direction, int side);
    /// <summary>One of our own sounds, from this place.</summary>
    void Sound(Cue cue, Spot at);
    /// <summary>Everybody is dead or gone: he goes back to his place, whole again. This fight is over.</summary>
    void Reset();
}

/// <summary>Damage over time that lies on the floor now, or on one player.</summary>
internal readonly record struct Burn(Shape Where, Blow Blow, uint? Only);

/// <summary>
/// The fight: what he does and when. It knows no server types. <see cref="Step"/> is called every frame. An attack sets down all it will do
/// as a list of moments when it starts; its direction is fixed when he draws back. Every effect begins with its blow.
/// </summary>
internal sealed class Fight(IStage stage, Random random, Spot middle, bool climaxHere)
{
    /// <summary>Tidy: what has been shown already is carried through, whatever happens; the others can be called off.</summary>
    enum Part { Attack, Lasting, Life, Tidy }
    readonly record struct Moment(double At, long Order, Part Part, Action Do);
    sealed class Held { internal double Until, FreeFrom, SafeUntil, NextBurn; internal bool Touched; }

    readonly List<Moment> _moments = [];
    readonly List<(Burn Burn, double From, double Until)> _burns = [];
    readonly Dictionary<uint, Held> _held = [];
    readonly int[] _rays = new int[Beams.Count];
    readonly Broken?[] _broken = new Broken?[Beams.Count];
    readonly int[] _trails = new int[Beams.Count];                       // the floor that cools behind each beam
    readonly (int Id, double Since)?[] _grows = new (int, double)?[Beams.Count];
    readonly Dictionary<Line, int> _said = [];
    readonly HashSet<int> _shown = [];
    long _order;
    double _busy, _alone, _rainUntil, _faceUntil, _lightFrom = double.NaN, _nextOrder, _started, _clipEnds;
    Spot _lightAt;
    double _lightAngle, _heading = DownTheScreen;
    Attack _last, _beforeScream, _spoken, _wanted;
    double _speechEnds, _runUntil;
    int _inRow, _holding, _side = 1, _sinceScream, _screamSide, _screamSteps;
    double _screamFrom = double.NaN, _screamAngle;
    readonly Dictionary<uint, double> _screamed = [];
    bool _first, _late, _climaxed, _kneeling, _running, _circles, _spared, _joined, _everScreamed;

    internal double Clock { get; private set; }
    internal Attack Last => _last;
    internal bool Late => _late;
    /// <summary>He has nothing to do and does not move either.</summary>
    internal bool Stands => _first && !_running && Clock >= _clipEnds;
    internal bool Passive { get; set; }          // /bearer stop: stands, does nothing
    internal bool Over { get; private set; }

    // ------------------------------------------------------------------ time
    void In(double seconds, Action act, Part part = Part.Attack) => _moments.Add(new(Clock + seconds, _order++, part, act));
    void Drop(params Part[] parts) => _moments.RemoveAll(m => parts.Contains(m.Part));

    internal void Step(double seconds)
    {
        if (Over) return;
        double until = Clock + Math.Clamp(seconds, 0, .25);
        while (NextBefore(until) is { } m)
        {
            _moments.Remove(m);
            Clock = Math.Max(Clock, m.At);
            m.Do();
            if (Over) return;
        }
        Clock = until;
        _burns.RemoveAll(b => b.Until <= Clock);
        StepLight();
        StepScream();
        StepLife();
        if (_running && (Passive || stage.Targets.Count == 0)) { Stand(); _running = false; }
        if (stage.Targets.Count == 0)
        {
            _alone += seconds;
            if (_alone >= Values.ResetSeconds) { Clear(); Over = true; stage.Reset(); }
            return;
        }
        _alone = 0;
        if (!Passive) Think();
    }

    Moment? NextBefore(double until)
    {
        Moment? next = null;
        foreach (var m in _moments)
            if (m.At <= until && (next is not { } n || m.At < n.At || m.At == n.At && m.Order < n.Order)) next = m;
        return next;
    }

    /// <summary>What burns at this moment.</summary>
    internal IEnumerable<Burn> Burns()
    {
        if (_spared) yield break;
        foreach (var (burn, from, _) in _burns) if (from <= Clock) yield return burn;
        foreach (var (id, held) in _held) if (held.Touched && Clock < held.Until) yield return new(Cone.Circle(middle, 9999), Values.LightHold, id);
    }

    /// <summary>What burns somebody at a place: glows that lie over each other burn like one.</summary>
    internal static IEnumerable<Blow> On(IEnumerable<Burn> burns, Spot at, uint? id) =>
        burns.Where(b => (b.Only is null || b.Only == id) && b.Where.Has(at)).Select(b => b.Blow).Distinct();

    /// <summary>Everything of the fight that is on the floor goes away at once.</summary>
    internal void Clear()
    {
        _moments.Clear(); _burns.Clear(); _held.Clear(); Array.Clear(_broken); Array.Clear(_grows);
        foreach (int id in _shown) stage.Hide(id);
        _shown.Clear();
        (_faceUntil, _rainUntil, _spoken, _busy, _clipEnds, _nextOrder, _running, _spared) = (0, 0, Attack.None, 0, 0, 0, false, false);
        if (!double.IsNaN(_lightFrom)) { _lightFrom = double.NaN; stage.LightSound(new(0, 0), 0); }
        Hush();
    }

    int Show(string art, Spot at, double angle, double seconds, double scale = 1)
    {
        int id = stage.Show(art, at, angle, seconds, scale);
        _shown.Add(id);
        In(seconds, () => { if (_shown.Remove(id)) stage.Hide(id); }, Part.Tidy);
        return id;
    }

    void Speak(Line line)
    {
        var words = Values.Lines[line];
        int before = _said.GetValueOrDefault(line, -1), pick = random.Next(words.Length);
        if (words.Length > 1 && pick == before) pick = (pick + 1) % words.Length;   // never the same one twice in a row
        _said[line] = pick;
        stage.Say(line, words[pick]);
    }

    // ------------------------------------------------------------------ the order
    Target Nearest(Spot from) => stage.Targets.MinBy(t => from.Metres(t.At));

    void Think()
    {
        if (!_first)
        {
            _first = true; _started = Clock; _clipEnds = Clock + .8; _busy = Clock + 2.5;
            Speak(Line.Start);
            return;
        }
        if (climaxHere && !_climaxed && !_late && _wanted == Attack.None && Clock - _started >= Values.ClimaxByTime) { _wanted = Attack.Climax; }
        if (_spoken == Attack.None && Clock >= _busy)
        {
            if (_wanted == Attack.Climax) { _wanted = Attack.None; Climax(); return; }
            if (_kneeling) { Change(); return; }
        }
        var target = Nearest(stage.Boss);
        double far = stage.Boss.Metres(target.At), speech = _late ? Values.SpeechLate : Values.SpeechEarly;
        // He says the next line while the last blow still rings, so the next attack begins the moment he is free.
        if (_spoken == Attack.None && _wanted == Attack.None && !_kneeling && Clock >= _busy - speech)
        {
            Spot landing = Landing(target.At);
            bool raining = Clock < _rainUntil;
            var next = _joined && !_everScreamed && !raining ? Attack.Scream       // the first thing of the second phase
                : Values.Next(new(_last == Attack.Scream ? _beforeScream : _last, far, _late, raining, Clock < _faceUntil, stage.Boss.Metres(landing) >= Values.DollAway - .3,
                    _joined, _sinceScream >= Values.ScreamRest), random);
            if (next != Attack.None)
            {
                _spoken = next;
                if (next != Attack.Scream) Speak(Values.LineOf(next));
                _speechEnds = next == Attack.Scream ? _busy : Math.Max(_busy, Clock + speech);
                _runUntil = _speechEnds + (next == Attack.Cuts ? Values.WalkToMelee : 0);
            }
        }
        if (Clock < _clipEnds) return;
        if (_spoken == Attack.None || Clock < _speechEnds || Clock < _runUntil && far > Values.CutMetres + Values.CutSlide - 1) { Stalk(target.At, far); return; }
        Begin(_spoken);
    }

    /// <summary>
    /// He never just stands: he runs to the player, and near them he circles. He is carried while his own run plays; the game's order to walk is not used,
    /// because its end puts the resting pose over an attack that begins out of a run.
    /// </summary>
    void Stalk(Spot to, double far)
    {
        if (Clock < _nextOrder) return;
        bool circles = far <= (_circles ? Values.CirclesUntil : Values.CirclesFrom);
        double pace = circles ? Values.CirclePace : 1, metres = Values.RunMetres * pace * Values.OrderSeconds;
        if (!circles) metres = Math.Min(metres, far - Values.StopsAt);
        double Round(int side) => stage.Boss.Angle(to.Along(to.Angle(stage.Boss) + side * Values.CircleStep, Values.CircleMetres));
        double straight = stage.Boss.Angle(to), inside = stage.Boss.Angle(middle);
        // Round the player one way or the other; past a column or along the wall when the straight way is closed.
        double[] ways = circles ? [Round(_side), Round(-_side), inside, inside + .8, inside - .8, inside + 1.5, inside - 1.5] : [straight, straight + .5, straight - .5, straight + 1, straight - 1, straight + 1.6, straight - 1.6, inside, inside + 1.2, inside - 1.2];
        for (int i = 0; i < ways.Length; i++)
        {
            double angle = ways[i];
            var goal = Reach(stage.Boss, angle, metres);
            double way = stage.Boss.Metres(goal);
            if (way < Math.Min(metres, .6) - .11) continue;
            if (circles && i == 1) _side = -_side;
            if (!_running || circles != _circles) stage.Play(Clip.Run, angle, pace);
            else stage.Turn(angle);
            double lasts = way / (Values.RunMetres * pace);
            stage.Slide(goal, lasts);
            _nextOrder = Clock + Math.Min(Values.OrderEvery, lasts);     // never on the spot at the end of a short way
            (_running, _circles, _heading) = (true, circles, angle);
            return;
        }
        if (_running) Stand();
        (_running, _nextOrder) = (false, Clock + Values.OrderEvery);
    }

    /// <summary>Starts an attack now. Also /bearer's way in.</summary>
    internal void Begin(Attack attack)
    {
        if (stage.Targets.Count == 0) return;
        if (attack == Attack.Scream)
        {
            if (!_joined) return;
            if (_last != Attack.Scream) _beforeScream = _last;
            _sinceScream = 0;
        }
        else if (attack is Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web && !_joined) return;
        else _sinceScream++;
        Hush();
        (_spoken, _last, _running, _nextOrder) = (Attack.None, attack, false, 0);
        _side = random.Next(2) * 2 - 1;
        double seconds = attack switch
        {
            Attack.Cuts => ChainCuts(), Attack.Rush => Rush(), Attack.Doll => Doll(), Attack.Face => Skulls(), Attack.Claws => Claws(), Attack.Rain => Rain(), Attack.Scream => Scream(), Attack.Dance => Dance(), Attack.Leash => Leash(), Attack.Puppet => Puppet(), Attack.Web => Web(), _ => 0,
        };
        if (attack == Attack.Climax) { Climax(); return; }
        In(seconds, () => { if (Passive && Clock >= _clipEnds - 1e-6) Stand(); });          // otherwise the next thing he does begins in this frame
        _clipEnds = _busy = Clock + seconds;
        if (++_inRow >= Values.AttacksInRow) { _inRow = 0; _busy += Values.RestSeconds; }
    }

    void Stand()
    {
        stage.Play(Clip.Idle, stage.Targets.Count > 0 ? stage.Boss.Angle(Nearest(stage.Boss).At) : _heading, 1);
    }

    // ------------------------------------------------------------------ ways over the floor
    /// <summary>The last free place on the way, at most so many metres off.</summary>
    Spot Reach(Spot from, double angle, double metres)
    {
        double free = 0;
        for (int i = 1; i * .1 <= metres + 1e-9; i++)
        {
            if (!stage.Free(from.Along(angle, i * .1))) break;
            free = i * .1;
        }
        return from.Along(angle, free);
    }

    Spot Landing(Spot target) => Reach(stage.Boss, stage.Boss.Angle(target), Values.DollAway);

    // ------------------------------------------------------------------ 1. chain cuts: one movement, three cuts, a step into each
    double ChainCuts()
    {
        stage.Play(Clip.Cuts, stage.Boss.Angle(Nearest(stage.Boss).At), 1);
        for (int i = 0; i < Values.Cuts; i++)
            In(Values.CutFirst + i * Values.CutEvery - Values.CutWarning, () =>
            {
                if (stage.Targets.Count == 0) return;
                var target = Nearest(stage.Boss);
                double angle = stage.Boss.Angle(target.At), slide = Math.Clamp(stage.Boss.Metres(target.At) - Values.CutStop, 0, Values.CutSlide);
                var from = slide > .3 ? Reach(stage.Boss, angle, slide) : stage.Boss;
                stage.Turn(angle);
                if (slide > .3) In(Values.CutStep, () => stage.Slide(from, Values.CutSlideSeconds));
                Blow(new Cone(from, angle, Values.CutHalfDegrees, Values.CutMetres), Values.Cut, Values.CutWarning, seen: () => Show("cut", from, angle, 2.6));
            });
        return Values.CutsSeconds;
    }

    /// <summary>Every blow of the fight goes through here: while he changes bodies none lands, not even that of a rock that was already falling.</summary>
    void Strike(Shape shape, Blow blow, uint? only = null) { if (!_spared) stage.Hit(shape, blow, only); }

    void Blow(Shape shape, Blow blow, double seconds, Part part = Part.Attack, Action? seen = null)
    {
        stage.Coming(shape, seconds);
        In(seconds, () => { seen?.Invoke(); Strike(shape, blow); }, part);
    }

    // ------------------------------------------------------------------ 2. rush: one movement of three leaps; the floor breaks under him as he passes
    double Rush()
    {
        stage.Play(Clip.Rush, stage.Boss.Angle(Nearest(stage.Boss).At), 1);
        for (int i = 0; i < Values.Rushes; i++)
            In(i * Values.RushEvery, () =>
            {
                if (stage.Targets.Count == 0) return;
                var from = stage.Boss;
                var target = Nearest(from).At;
                double angle = from.Angle(target), wish = Math.Clamp(from.Metres(target) + Values.RushPast, 2 * Values.Tile, Values.RushMetres);
                int tiles = (int)Math.Floor(from.Metres(Reach(from, angle, Math.Ceiling(wish / Values.Tile) * Values.Tile)) / Values.Tile + 1e-6);
                tiles = Math.Min(tiles, (int)(Values.RushMetres / Values.Tile));
                stage.Turn(angle);
                if (tiles == 0) return;
                double length = tiles * Values.Tile;
                double lands = length - Values.RushSkid;
                Spot down = from.Along(angle, lands), stops = from.Along(angle, length);
                In(Values.RushWarning, () => stage.Slide(down, Values.RushSeconds));
                // He comes down with all his weight, then his claws drag him to a stop.
                Shape under = Cone.Circle(down, Values.RushLands), way = new Strip(from, angle, length, Values.RushHalfWidth);
                stage.Coming(under, Values.RushWarning + Values.RushSeconds);
                In(Values.RushWarning + Values.RushSeconds, () =>
                {
                    stage.Slide(stops, Values.RushSkidSeconds);
                    Show("slam", down, angle, 2.6);
                    foreach (var t in stage.Targets) if (under.Has(t.At) && !way.Has(t.At)) Strike(under, Values.RushBody, t.Id);   // on the way it has hit already
                });
                stage.Coming(new Strip(from, angle, length, Values.RushHalfWidth), Values.RushWarning);
                for (int k = 0; k < tiles; k++)
                {
                    int piece = k;
                    var at = from.Along(angle, k * Values.Tile);
                    var part = new Strip(at, angle, Values.Tile, Values.RushHalfWidth);
                    double passes = Values.RushWarning + Values.RushSeconds * (k + .5) / tiles;
                    stage.Coming(part, passes + Values.RushBurst);
                    In(passes, () =>
                    {
                        Strike(part, Values.RushBody);
                        Show(piece % 2 == 0 ? "crack_a" : "crack_b", at, angle, Proof.TileSeconds);
                        In(Values.RushBurst, () => { Show("flames", at, angle, 2.2); Strike(part, Values.RushFloor); }, Part.Tidy);
                    });
                }
            });
        return Values.RushesSeconds;
    }

    // ------------------------------------------------------------------ 3. the doll
    double Doll()
    {
        var from = stage.Boss;
        var at = Landing(Nearest(from).At);
        double angle = from.Angle(at), last = Values.DollWarning + Values.DollSecond;
        stage.Play(Clip.Throw, angle, 1);
        Blow(Cone.Circle(at, Values.DollMetres), Values.DollFirst, Values.DollWarning, seen: () =>
        {
            Show("doll_lands", at, angle, 2.6);
            Show("doll_bursts", at, angle, Values.DollSecond + 3.1);                    // it bursts by itself, so its hit comes too, whatever he does by then
            Blow(Cone.Circle(at, Values.DollSecondMetres), Values.DollLast, Values.DollSecond, Part.Tidy);
        });
        In(last - Values.DollDrag, () => stage.Slide(from.Along(angle, Math.Max(0, from.Metres(at) - 1.2)), Values.DollDrag));
        return Values.ThrowSeconds;
    }

    // ------------------------------------------------------------------ 4. his own skull breaks out of the floor beside somebody, rears back and rams
    const double DownTheScreen = -3 * Math.PI / 4;
    double Skulls()
    {
        stage.Play(Clip.Face, stage.Boss.Angle(Nearest(stage.Boss).At), 1);
        double turn = random.NextDouble() * Math.Tau;
        for (int i = 0; i < Values.FaceTimes.Length; i++)
        {
            int n = i;
            In(Values.FaceTimes[i], () => Skull(n, turn + n * Math.Tau / 3), Part.Lasting);
        }
        _faceUntil = Clock + Values.FaceTimes[^1] + Values.FaceSeconds;
        return Values.FaceCastSeconds;
    }

    void Skull(int n, double wish)
    {
        var targets = stage.Targets;
        if (targets.Count == 0) return;
        var target = targets[n % targets.Count].At;
        const double Fan = Math.PI / 4;
        foreach (int k in (int[])[0, 1, -1, 2, -2, 3, -3, 4])       // the first side with room for it
        {
            double side = wish + k * Fan;
            var from = Reach(target, side, Values.FaceStarts);
            if (from.Metres(target) < Values.FaceStarts - .05) continue;
            double angle = side + Math.PI;
            var end = from.Along(angle, Values.FaceRam);
            if (Reach(from, angle, Values.FaceRam).Metres(end) > .05) continue;
            Show("face", from, angle, Values.FaceSeconds);
            const int Pieces = 3;
            double piece = Values.FaceRam / Pieces;
            for (int i = 0; i < Pieces; i++)
                Blow(new Strip(from.Along(angle, i * piece), angle, piece, Values.FaceHalfWidth), Values.FaceRams, Values.FaceRears + Values.FaceLunge * Math.Pow((i + .5) / Pieces, 1 / 1.7), Part.Tidy);
            var crash = Cone.Circle(end, Values.FaceCrash);
            Blow(crash, Values.FaceCrashes, Values.FaceRears + Values.FaceLunge, Part.Tidy);
            In(Values.FaceRears + Values.FaceLunge, () => _burns.Add((new(crash, Values.FaceBurns, null), Clock, Clock + Values.FacePool)), Part.Tidy);
            return;
        }
    }

    // ------------------------------------------------------------------ 5. claws in the floor
    double Claws()
    {
        var from = stage.Boss;
        double angle = from.Angle(Nearest(from).At), gap = Values.ClawFan / (Values.ClawLines - 1);
        void Row(int lines, double warning)
        {
            for (int k = 0; k < Values.ClawPieces; k++)
            {
                int piece = k;
                In(piece * Values.ClawRun, () =>
                {
                    var parts = new List<Strip>();
                    for (int i = 0; i < lines; i++)
                    {
                        double a = angle + (i - (lines - 1) / 2.0) * gap * Math.PI / 180, r = Values.ClawFrom + piece * Values.ClawPiece;
                        if (from.Metres(Reach(from, a, r + Values.ClawPiece)) < r + Values.ClawPiece - .3) continue;    // a wall or a column cuts the line
                        parts.Add(new Strip(from.Along(a, r), a, Values.ClawPiece, Values.ClawHalfWidth));
                    }
                    if (parts.Count > 0) Blow(new Any(parts), Values.Claw, warning, seen: () => { foreach (var p in parts) Show("claw", p.From, p.Angle, 2.4); });
                });
            }
        }
        stage.Play(Clip.Claws, angle, 1);
        Row(Values.ClawLines, Values.ClawWarning);
        In(Values.ClawSecondAfter, () => Row(Values.ClawLines - 1, Values.ClawSecondWarning));
        return Values.ClawsSeconds;
    }

    // ------------------------------------------------------------------ 6. ember rain
    double Rain()
    {
        double angle = stage.Boss.Angle(Nearest(stage.Boss).At);
        stage.Play(Clip.Rain, angle, 1);
        _rainUntil = Clock + Values.RainCast + (Values.Pillars - 1) * Values.PillarEvery + Values.PillarWarning;
        for (int i = 0; i < Values.Pillars; i++)
        {
            int n = i;
            In(Values.RainCast + n * Values.PillarEvery, () =>
            {
                var targets = stage.Targets;
                if (targets.Count == 0) return;
                var at = targets[n % targets.Count].At;
                var circle = Cone.Circle(at, Values.PillarMetres);
                Show("pillar", at, 0, Values.PillarWarning + Values.GlowSeconds + 2.6);
                Blow(circle, Values.Pillar, Values.PillarWarning, Part.Tidy);
                In(Values.PillarWarning, () => _burns.Add((new(circle, Values.Glow, null), Clock, Clock + Values.GlowSeconds)), Part.Tidy);
            }, Part.Lasting);
        }
        return Values.RainSeconds;
    }

    // ------------------------------------------------------------------ 7. the Reliquary opens
    void Climax()
    {
        Calm();
        (_rainUntil, _spoken, _climaxed, _inRow, _last, _running) = (0, Attack.None, true, 0, Attack.Climax, false);
        Speak(Line.Climax);
        stage.Untouchable(true);
        const double down = DownTheScreen;
        var stand = middle.Along(down, Values.HeStandsAway);
        // He runs to the middle, leaps back before the Reliquary that comes up there and opens himself to it.
        var before = middle.Along(down, Values.HeStandsAway + Values.LeapsBack);
        double way = stage.Boss.Metres(before), run = Math.Min(Values.RunsToTheMiddle, way / Values.RunMetres);
        if (run > .15)
        {
            stage.Play(Clip.Run, stage.Boss.Angle(before), way / run / Values.RunMetres);
            stage.Slide(before, run);
        }
        else run = 0;
        In(run, () => { stage.Play(Clip.Call, down, 1); In(.07, () => stage.Slide(stand, .43)); });
        In(run + Values.CallSeconds, () => stage.Play(Clip.Channel, down, 1));
        double first = random.NextDouble() * Math.Tau;                       // where the light points first
        Show("reliquary_rises", middle, first, Values.Calling + .1, Proof.ReliquaryScale);
        double broken = Values.Calling + LightPath.Shuts + Values.FloorWarning;
        In(Values.Calling, () =>
        {
            Show("reliquary_opens", middle, first, LightPath.Seconds + .1, Proof.ReliquaryScale);
            for (int k = 0; k < Beams.Count; k++)
            {
                _rays[k] = Show("light_ray", middle, first + k * Math.Tau / Beams.Count, LightPath.Seconds);
                _trails[k] = Show("light_trail", middle, first + k * Math.Tau / Beams.Count, LightPath.Seconds);
            }
            (_lightFrom, _lightAt, _lightAngle) = (Clock, middle, first);
            stage.LightSound(middle, first);
        });
        In(Values.Calling + LightPath.Shuts, () =>
        {
            for (int k = 0; k < Beams.Count; k++) { Mend(k, LightAt(LightPath.Shuts).First + k * Math.Tau / Beams.Count); Grown(k); }
            _lightFrom = double.NaN;
            _held.Clear();
            double turn = Math.PI / 4 + Math.PI / 6 + (random.NextDouble() - .5) * Math.PI / 12;   // none of them lies in the gate's frame, up the screen
            Shape[] islands = [.. Enumerable.Range(0, Values.Islands).Select(i => Cone.Circle(middle.Along(turn + i * Math.Tau / Values.Islands, Values.IslandsAt), Values.IslandMetres))];
            Show("floor_break", middle, turn, Values.FloorWarning + 3);
            Blow(new AllBut(middle, Values.FloorMetres, islands), Values.FloorBreaks, Values.FloorWarning, seen: () => Show("floor_bursts", middle, turn, 3.4));
        });
        In(Values.Calling + LightPath.Seconds, () => { stage.LightSound(new(0, 0), 0); Show("reliquary_sinks", middle, first, Proof.SinkSeconds, Proof.ReliquaryScale); });
        In(broken + .2, () =>
        {
            Speak(Line.Exhausted);
            stage.Untouchable(false);
            Release();
            stage.Exhausted(true);
            stage.Play(Clip.Broken, down, 1);
        });
        In(broken + .2 + Values.ExhaustedSeconds, () => stage.Exhausted(false));
        In(broken + .2 + Values.KneelsSeconds, Stand);
        _late = true;
        _clipEnds = _busy = Clock + broken + .2 + Values.KneelsSeconds;
        _nextOrder = 0;
    }

    /// <summary>Whoever the light touches is held for a moment and burns; after it there is a moment to step out.</summary>
    void StepLight()
    {
        if (double.IsNaN(_lightFrom)) return;
        double t = Clock - _lightFrom;
        if (t < LightPath.Opens || t >= LightPath.Shuts) return;
        var light = LightAt(t);
        for (int k = 0; k < Beams.Count; k++) Split(k, light);
        foreach (var target in stage.Targets)
        {
            if (!_held.TryGetValue(target.Id, out var held)) _held[target.Id] = held = new();
            bool inside = light.Has(target.At);
            // Whoever stands behind another in the same beam is sheltered: it ends on the first.
            if (inside && _broken[light.Index(target.At)] is { Whole: double.PositiveInfinity } broken && broken.Id != target.Id) inside = false;
            if (Clock < held.Until || !inside) continue;
            if (Clock >= held.FreeFrom)
            {
                // Never longer than the light itself: when the floor starts to break everybody can run.
                double hold = Math.Min(Values.HoldSeconds, LightPath.Shuts - t);
                (held.Touched, held.Until, held.SafeUntil, held.FreeFrom) = (true, Clock + hold, Clock + hold + Values.StepOut, Clock + hold + Values.FreeSeconds);
                held.NextBurn = held.SafeUntil;
                Strike(light, Values.LightTouch, target.Id);
                stage.Hold(target.Id, hold);
            }
            else if (Clock >= held.NextBurn)
            {
                held.NextBurn = Clock + Values.BurnEvery;
                Strike(light, Values.LightBurn, target.Id);
            }
        }
    }

    /// <summary>One of the four beams while it ends on somebody: who, how far out (half metres), what is shown of it, when that must be shown anew, and when it is one beam again.</summary>
    sealed class Broken { internal uint Id; internal int Far, Shown; internal double Next, Until, Whole = double.PositiveInfinity; }

    /// <summary>
    /// A beam ends on the first who stands in it, and two of the same leave from there, half a right angle to either side, as far as the wall. What is shown is the beam itself
    /// that opens there like a pair of scissors, turned with the light in every frame; the beam is under the floor for that time and its clip runs on. When nobody
    /// stands in it any more the two close to one, and the beam comes back in the same place.
    /// </summary>
    void Split(int beam, Beams light)
    {
        double angle = light.First + beam * Math.Tau / Beams.Count;
        Target? first = null;
        foreach (var t in stage.Targets)
            if (light.Has(t.At) && light.Index(t.At) == beam && (first is not { } f || middle.Metres(t.At) < middle.Metres(f.At))) first = t;
        var now = _broken[beam];
        if (now is not null && Clock >= now.Whole) { Mend(beam, angle); now = null; }
        if (_grows[beam] is { } grows) { if (Clock >= grows.Since + LightPath.Glows) Grown(beam); else stage.Turn(grows.Id, angle); }
        if (now is null)
        {
            if (first is not { } touched) return;
            _broken[beam] = now = new() { Id = touched.Id, Far = Far(touched.At, angle), Until = Clock + Values.TouchLeast, Next = Clock + Values.TouchOpens - .02 };
            now.Shown = Show($"split_opens_{now.Far}", _lightAt, angle, Values.TouchOpens);
            stage.Sink(_rays[beam], _lightAt, true);
            Cools(beam, angle);
            return;
        }
        if (now.Whole < double.PositiveInfinity) { stage.Turn(now.Shown, angle); return; }
        int far = first is { } on ? Far(on.At, angle) : now.Far;
        if (first is { } still) now.Id = still.Id;
        else if (Clock >= now.Until)
        {
            now.Whole = Clock + Values.TouchCloses;
            Instead(now, "split_closes", angle, Values.TouchCloses + .1);
            return;
        }
        if (Clock >= now.Next || far != now.Far && Clock >= now.Until)
        {
            (now.Far, now.Next) = (far, Clock + Values.TouchShown - .03);
            Instead(now, "split_held", angle, Values.TouchShown);
        }
        else stage.Turn(now.Shown, angle);
    }

    void Instead(Broken now, string art, double angle, double seconds)
    {
        int before = now.Shown;
        now.Shown = Show($"{art}_{now.Far}", _lightAt, angle, seconds);
        Gone(before);
    }

    /// <summary>How far along a beam somebody stands, in half metres, as the models are.</summary>
    int Far(Spot at, double angle) => Math.Clamp((int)Math.Round(2 * _lightAt.Metres(at) * Math.Cos(_lightAt.Angle(at) - angle)), 2 * Values.TouchNear, 2 * Values.TouchMetres);

    /// <summary>The glow a beam has left behind stays where it is and goes dark, while the beam itself is put away.</summary>
    void Cools(int beam, double angle)
    {
        double part = 1;
        if (_grows[beam] is { } grows) { part = Math.Clamp((Clock - grows.Since) / LightPath.Glows, 0, 1); _grows[beam] = null; Gone(grows.Id); }
        else stage.Sink(_trails[beam], _lightAt, true);
        if (Trail(LightPath.Trail(Clock - _lightFrom) * part) is { } art) Show("trail_cools_" + art, _lightAt, angle, LightPath.Glows);
    }

    /// <summary>The glow that has grown behind a beam that came back gives way to the one that runs with the light.</summary>
    void Grown(int beam)
    {
        if (_grows[beam] is not { } grows) return;
        _grows[beam] = null;
        stage.Sink(_trails[beam], _lightAt, false);
        Gone(grows.Id);
    }

    /// <summary>The model for a glow so many degrees wide: every third degree, l with the light's first way, r back. Null: too narrow to be seen.</summary>
    static string? Trail(double degrees) => Math.Min(8, (int)Math.Round(Math.Abs(degrees) / 3)) is > 0 and var w ? (degrees > 0 ? "l" : "r") + 3 * w : null;

    void Mend(int beam, double angle)
    {
        if (_broken[beam] is not { } was) return;
        _broken[beam] = null;
        stage.Sink(_rays[beam], _lightAt, false);
        Gone(was.Shown);
        // as wide as it will be once it has grown, so nothing jumps where the running one takes over
        if (Trail(LightPath.Trail(Clock - _lightFrom + LightPath.Glows)) is { } art) _grows[beam] = (Show("trail_grows_" + art, _lightAt, angle, LightPath.Glows + .1), Clock);
        else stage.Sink(_trails[beam], _lightAt, false);
    }

    void Gone(int id) { if (_shown.Remove(id)) stage.Hide(id); }

    Beams LightAt(double t) => new(_lightAt, _lightAngle + LightPath.Angle(t) * Math.PI / 180, LightPath.FarMetres);

    /// <summary>The light so many seconds from now, or null: for the test's character, which walks with a gap.</summary>
    internal Beams? LightIn(double seconds)
    {
        double t = Clock + seconds - _lightFrom;
        return t >= 0 && t < LightPath.Shuts ? LightAt(t) : null;
    }

    // ------------------------------------------------------------------ second phase, 1. the dance
    double Dance()
    {
        stage.Play(Clip.WDance, stage.Boss.Angle(Nearest(stage.Boss).At), 1);
        foreach (double cut in Values.DanceCuts)
            In(cut - Values.DanceWarning, () =>
            {
                if (stage.Targets.Count == 0) return;
                var from = stage.Boss;
                double angle = from.Angle(Nearest(from).At);
                stage.Turn(angle);
                stage.Coming(new Strip(from, angle, Values.SickleFirst + Values.SickleMetres, Values.SickleHalf), Values.DanceWarning);
                Shape near = new Cone(from, angle, Values.DanceHalfDegrees, Values.DanceMetres);
                stage.Coming(near, Values.DanceWarning);
                In(Values.DanceWarning, () => Sickle(from, angle, Once(near, Values.DanceCut, [])));
            });
        In(Values.DanceRing - Values.DanceRingWarning, () =>
        {
            var from = stage.Boss;
            stage.Coming(Cone.Circle(from, Values.RingMetres), Values.DanceRingWarning);
            In(Values.DanceRingWarning, () =>
            {
                Show("dance_ring", from, 0, 1.6);
                var hit = Once(Cone.Circle(from, Values.DanceNear), Values.DanceCut, []);
                const int Steps = 6;
                for (int i = 1; i <= Steps; i++)
                {
                    double u = i / (double)Steps;
                    var ring = Cone.Circle(from, Values.SickleFirst + (Values.RingMetres - Values.SickleFirst) * (1 - Math.Pow(1 - u, 2.2)));
                    In(u * Values.RingGrows, () => Once(ring, Values.DanceFire, hit), Part.Tidy);
                }
            });
        });
        return Values.DanceSeconds;
    }

    /// <summary>It runs over the floor until a wall or a column; whom the cut itself has hit it passes over.</summary>
    void Sickle(Spot from, double angle, HashSet<uint> hit)
    {
        double runs = Math.Min(Values.SickleMetres, from.Metres(Reach(from, angle, Values.SickleFirst + Values.SickleMetres)) - Values.SickleFirst);
        if (runs <= .2) return;
        Show("sickle", from, angle, runs < Values.SickleMetres - .2 ? runs / Values.SickleSpeed + .03 : Values.SickleShown);
        const double Step = .5, Over = .3;       // the pieces lie over each other, so nobody who runs towards it slips between two of them
        for (double r = 0; r < runs - 1e-6; r += Step)
        {
            double long_ = Math.Min(Step, runs - r);
            var piece = new Strip(from.Along(angle, Values.SickleFirst + r - Over), angle, long_ + 2 * Over, Values.SickleHalf);
            In((r + long_ / 2) / Values.SickleSpeed, () => Once(piece, Values.DanceFire, hit), Part.Tidy);
        }
    }

    /// <summary>Hits everybody in the area who has not been hit yet, and remembers them.</summary>
    HashSet<uint> Once(Shape shape, Blow blow, HashSet<uint> hit)
    {
        foreach (var t in stage.Targets) if (shape.Has(t.At) && hit.Add(t.Id)) Strike(shape, blow, t.Id);
        return hit;
    }

    // ------------------------------------------------------------------ second phase, 2. the leash
    double Leash()
    {
        stage.Play(Clip.WLeash, stage.Boss.Angle(Nearest(stage.Boss).At), 1);
        double began = Clock;
        In(Values.LeashLeaves - Values.LeashAims, () =>
        {
            if (stage.Targets.Count == 0) return;
            var from = stage.Boss;
            double angle = from.Angle(Nearest(from).At), free = from.Metres(Reach(from, angle, Values.LeashMetres));
            stage.Turn(angle);
            stage.Coming(new Strip(from, angle, free, Values.LeashHalf), Values.LeashAims);
            In(Values.LeashAims, () =>
            {
                int ends = Math.Clamp((int)Math.Round(free), Values.MissNear, Values.MissFar);
                int chain = Show($"leash_miss_{ends}", from, angle, Values.LeashHauled - Values.LeashLeaves + .1);
                bool caught = false;
                const int Steps = 24;
                double flight = Values.LeashOut - Values.LeashLeaves, before = 0;
                for (int i = 1; i <= Steps; i++)
                {
                    double near = before, far = Math.Min(free, Values.Collar(flight * i / Steps));
                    before = Math.Max(0, far - .3);
                    if (far <= near) break;
                    In(flight * i / Steps, () =>
                    {
                        if (caught) return;
                        var piece = new Strip(from.Along(angle, near), angle, far - near, Values.LeashHalf);
                        Target? first = null;
                        foreach (var t in stage.Targets) if (piece.Has(t.At) && (first is not { } f || from.Metres(t.At) < from.Metres(f.At))) first = t;
                        if (first is not { } who) return;
                        caught = true;
                        Caught(who, from, began, chain, piece);
                    });
                }
            });
        });
        return Values.LeashSeconds;
    }

    /// <summary>The collar has shut round somebody: they stand until he comes down on them.</summary>
    void Caught(Target who, Spot from, double began, int chain, Shape piece)
    {
        double angle = from.Angle(who.At), far = from.Metres(who.At), lands = began + Values.LeashLands - Clock, leaps = began + Values.LeashOut - Clock;
        Show($"leash_catch_{Math.Clamp((int)Math.Round(2 * far), Values.CatchNear, Values.CatchFar)}", from, angle, began + Values.LeashBurnsAway - Clock);
        Gone(chain);
        Strike(piece, Values.LeashCatch, who.Id);
        stage.Hold(who.Id, lands);
        stage.Turn(angle);
        double ends = began + Values.LeapEnds;                    // the leap lasts longer than the hauling in
        (_busy, _clipEnds) = (_busy + ends - _clipEnds, ends);
        In(ends - Clock, () => { if (Passive) Stand(); });
        In(leaps, () => stage.Play(Clip.WPounce, angle, 1));
        if (far > Values.LeashStops + .1) In(leaps + Values.LeashLeaps, () => stage.Slide(Reach(from, angle, far - Values.LeashStops), Values.LeashFlies));
        In(lands, () =>
        {
            Show("leash_lands", who.At, angle, 1.8, Values.LeashRound / Values.RingMetres);
            Strike(Cone.Circle(who.At, Values.LeashRound), Values.LeashLeap);
        });
    }

    // ------------------------------------------------------------------ second phase, 3. the puppet
    /// <summary>One chain: where he is torn from, which way, how far, and the free floor beyond that up to the wall.</summary>
    readonly record struct Way(Spot From, double Angle, double Metres, double Beyond)
    {
        internal Spot To => From.Along(Angle, Metres);
    }

    double Puppet()
    {
        var at = stage.Boss;
        double first = at.Angle(Nearest(at).At);
        stage.Play(Clip.WPuppet, first, 1);
        In(Values.PuppetFirst, () => Chain(0, new(at, first, at.Metres(Reach(at, first, Values.PuppetFar)), 0)));
        return Values.PuppetSeconds;
    }

    /// <summary>The chain is taut from now; when it has glowed long enough it tears him along, and in that moment the next one goes taut.</summary>
    void Chain(int n, Way way)
    {
        bool last = n == Values.PuppetChains - 1;
        double torn = last ? Values.PuppetLast : Values.PuppetTorn;
        var (model, scale) = Values.ChainOf(way.Metres);
        Show($"taut_{(last ? 'l' : 'r')}{model}", way.From, way.Angle, Values.PuppetHolds + torn, scale);
        if (way.Beyond > 1.5) { var (rest, size) = Values.ChainOf(way.Beyond); Show($"taut_t{rest}", way.To, way.Angle, Values.PuppetHolds + torn + .15, size); }
        stage.Sound(Cue.ChainTaut, stage.Targets.Count > 0 ? Nearest(way.From).At : way.From);
        stage.Coming(new Strip(way.From, way.Angle, way.Metres, Values.PuppetHalf), Values.PuppetHolds);
        In(Values.PuppetHolds, () =>
        {
            Show($"way_{(last ? 'l' : 'r')}{model}", way.From, way.Angle, Values.PuppetWayBurns + .4, scale);
            stage.Sound(Cue.ChainTears, way.From.Along(way.Angle, way.Metres / 2));
            stage.Slide(way.To, torn);
            Torn(way, torn, last);
            if (last) return;
            var next = Next(way, n + 1 == Values.PuppetChains - 1);
            Chain(n + 1, next);
            In(Values.PuppetSlides, () => stage.Slide(next.From, Values.PuppetSlideSeconds));
            In(Values.PuppetTurns, () => stage.Turn(next.Angle));
        });
    }

    /// <summary>He hits everybody on his way once, in the moment he passes them, and the floor burns behind him.</summary>
    void Torn(Way way, double seconds, bool last)
    {
        HashSet<uint> hit = [];
        const int Steps = 12;
        double piece = way.Metres / Steps;
        for (int i = 0; i < Steps; i++)
        {
            var body = new Strip(way.From.Along(way.Angle, i * piece - .3), way.Angle, piece + .6, Values.PuppetHalf);
            var floor = new Strip(way.From.Along(way.Angle, i * piece), way.Angle, piece, Values.PuppetWayHalf);
            In(seconds * (i + .5) / Steps, () =>
            {
                Once(body, Values.PuppetBody, hit);
                _burns.Add((new(floor, Values.PuppetWay, null), Clock + .1, Clock + Values.PuppetWayBurns - .5));
            });
        }
        if (!last) return;
        In(seconds, () =>                              // the chain breaks: he falls, slides on a little and lies there
        {
            Show("puppet_lands", way.To, way.Angle, 2.8);
            stage.Sound(Cue.ChainSnaps, way.To);
            Once(Cone.Circle(way.To, Values.PuppetLands), Values.PuppetBody, hit);
            stage.Slide(Reach(way.To, way.Angle, Values.PuppetSkid), Values.PuppetSkidSeconds);
        });
    }

    /// <summary>The next way goes through the nearest player's place and starts near the end of this one; the last ends a little past them.</summary>
    Way Next(Way before, bool last)
    {
        var end = before.To;
        var goal = stage.Targets.Count > 0 ? Nearest(end).At : middle;
        if (!stage.Free(goal)) goal = Reach(end, end.Angle(goal), end.Metres(goal));     // pressed against a wall or a column
        Way best = default;
        double least = double.MaxValue;
        for (int i = 0; i < Values.PuppetTurn.Length; i++)
            foreach (int side in (int[])[_side, -_side])
            {
                double angle = before.Angle + Math.PI + side * Values.PuppetTurn[i] * Math.PI / 180;
                Spot from = Reach(goal, angle + Math.PI, Values.PuppetFar), to = Reach(goal, angle, Values.PuppetFar);
                double long_ = from.Metres(to), cost = end.Metres(from) + 3 * i + (long_ < 14 ? 3 * (14 - long_) : 0);
                if (cost < least) (best, least) = (new(from, Math.IEEERemainder(angle, Math.Tau), long_, 0), cost);
            }
        if (!last) return best;
        double falls = Math.Min(best.Metres, best.From.Metres(goal) + Values.PuppetPast - Values.PuppetSkid);
        return best with { Metres = falls, Beyond = best.Metres - falls };
    }

    // ------------------------------------------------------------------ second phase, 4. the web
    double Web()
    {
        double facing = stage.Boss.Angle(Nearest(stage.Boss).At);
        var from = stage.Boss;
        stage.Play(Clip.WWeb, facing, 1);
        for (int b = 0; b < Values.WebBursts; b++)
        {
            int burst = b;
            In(Values.WebFirst + b * Values.WebEvery - Values.WebHangs, () =>
            {
                List<Shape> beams = [];
                foreach (var ray in Values.Web)
                {
                    if (ray.Burst != burst) continue;
                    double angle = facing + ray.Degrees * Math.PI / 180;
                    var claw = from.Along(angle, ray.Ahead).Along(angle + Math.PI / 2, ray.Left);
                    if (!stage.Free(claw)) continue;            // this claw is in the wall
                    double free = claw.Metres(Reach(claw, angle, Values.WebFar));
                    int model = Values.WebLong.First(n => n >= Math.Min(free + .3, Values.WebLong[^1]));      // it ends inside the wall or the column, not behind it
                    Show($"web_{ray.Claw}{model}", claw, angle, Values.WebHangs + Values.WebLit + .25, Math.Clamp((free + .4) / model, Values.WebLeast, 1));
                    beams.Add(new Strip(claw, angle, free + .3, Values.WebHalf));
                }
                if (beams.Count == 0) return;
                var all = new Any(beams);
                stage.Sound(Cue.WebOut, from);
                stage.Coming(all, Values.WebHangs);
                stage.Coming(all, Values.WebHangs + Values.WebLit);
                In(Values.WebHangs, () =>
                {
                    stage.Sound(Cue.WebBursts, from);
                    HashSet<uint> hit = [];
                    for (int i = 0; i * .05 <= Values.WebLit + 1e-9; i++) In(i * .05, () => Once(all, Values.WebBeam, hit));
                });
            });
        }
        return Values.WebSeconds;
    }

    // ------------------------------------------------------------------ second phase, 5. her scream
    /// <summary>
    /// He leaps onto the middle and holds her with every claw; she draws all light in, and one beam goes from her mouth to the wall. It starts a right angle beside
    /// the nearest player and comes round over them, 220 degrees in all; the floor burns where it has been. Nothing tells of it but the breath.
    /// </summary>
    double Scream()
    {
        _everScreamed = true;
        int side = _side;
        double way = stage.Boss.Metres(middle), run = way > Values.ScreamLeap ? (way - Values.ScreamLeap) / Values.RunMetres : 0, pace = 1;
        if (run > Values.RunsToTheMiddle) (pace, run) = (run / Values.RunsToTheMiddle, Values.RunsToTheMiddle);
        if (run > .15)
        {
            double there = stage.Boss.Angle(middle);
            stage.Play(Clip.Run, there, pace);
            stage.Slide(middle.Along(there + Math.PI, Values.ScreamLeap), run);
        }
        else run = 0;
        In(run, () =>
        {
            var first = stage.Targets.Count > 0 ? Nearest(middle).At : middle.Along(_heading, 5);
            double angle = middle.Angle(first) - side * Values.ScreamBeside * Math.PI / 180;
            stage.Play(side > 0 ? Clip.WailL : Clip.WailR, angle, 1);
            In(Values.ScreamLeaps, () => stage.Slide(middle, Values.ScreamLands - Values.ScreamLeaps));
            In(Values.ScreamLands, () => Show("slam", middle, angle, 2.6));
            In(Values.ScreamBreathes, () =>
            {
                Show(side > 0 ? "scream_l" : "scream_r", middle, angle, ScreamPath.Seconds);
                (_screamFrom, _screamAngle, _screamSide, _screamSteps) = (Clock, angle, side, 0);
                _screamed.Clear();
                stage.ScreamSound(middle, angle, side);
            });
        });
        return run + Values.ScreamSeconds;
    }

    double ScreamAngle(double t) => _screamAngle + _screamSide * ScreamPath.Angle(t) * Math.PI / 180;

    Any ScreamAt(double t)
    {
        double angle = ScreamAngle(t);
        return new([new Strip(middle.Along(angle, .5), angle, ScreamPath.NearMetres - .5, ScreamPath.NearHalf), new Strip(middle.Along(angle, ScreamPath.NearMetres), angle, ScreamPath.FarMetres - ScreamPath.NearMetres, ScreamPath.HalfMetres)]);
    }

    void StepScream()
    {
        if (double.IsNaN(_screamFrom)) return;
        double t = Clock - _screamFrom;
        if (t < ScreamPath.Opens) return;
        if (t >= ScreamPath.Seconds - 1.5) { _screamFrom = double.NaN; return; }      // the sound runs out by itself
        if (t >= ScreamPath.Shuts + .3) return;
        stage.Face(ScreamAngle(t));
        // the floor behind it: one piece after the other, as the cracks open
        while (_screamSteps * Values.ScreamStep < ScreamPath.Total && ScreamPath.Angle(t) >= (_screamSteps + .5) * Values.ScreamStep)
        {
            double at = _screamAngle + _screamSide * (_screamSteps++ + .5) * Values.ScreamStep * Math.PI / 180;
            _burns.Add((new(new Strip(middle.Along(at, Values.ScreamBurnFrom), at, ScreamPath.FarMetres - Values.ScreamBurnFrom, ScreamPath.HalfMetres), Values.ScreamFloor, null), Clock, Clock + Values.ScreamBurns));
        }
        if (t >= ScreamPath.Shuts) return;
        var beam = ScreamAt(t);
        foreach (var target in stage.Targets)
        {
            if (!beam.Has(target.At) || Clock < _screamed.GetValueOrDefault(target.Id)) continue;
            _screamed[target.Id] = Clock + Values.ScreamEvery;
            Strike(beam, Values.Scream, target.Id);
        }
    }

    /// <summary>The scream is broken off: by his death, the change of his body, another order.</summary>
    void Hush()
    {
        if (double.IsNaN(_screamFrom)) return;
        _screamFrom = double.NaN;
        stage.ScreamSound(new(0, 0), 0, 0);
    }

    /// <summary>For the test's character: where the beam points so many seconds from now and which way it goes; null when there is none.</summary>
    internal (double Angle, int Side)? ScreamIn(double seconds)
    {
        double t = Clock + seconds - _screamFrom;
        return t >= 0 && t < ScreamPath.Shuts ? (ScreamAngle(t), _screamSide) : null;
    }

    // ------------------------------------------------------------------ his life
    void Release()
    {
        if (_holding == 0) return;
        _holding = 0;
        stage.ReleaseLife();
    }

    void StepLife()
    {
        if (_holding != 0 || stage.Reached is not { } percent) return;
        _holding = percent;
        stage.HoldLife();
        if (percent <= 75) _late = true;
        bool byTime = percent == 75 && _climaxed;
        if (climaxHere && percent is 75 or 25 && !byTime) _wanted = Attack.Climax;
        else if (percent == 50) _kneeling = true;
        else
        {
            Show("skin", stage.Boss, 0, 1.7);
            In(Values.StepSeconds, Release, Part.Life);
        }
    }

    /// <summary>The lasting dangers end before a great moment.</summary>
    void Calm()
    {
        Drop(Part.Attack, Part.Lasting);
        Hush();
        (_faceUntil, _rainUntil) = (0, 0);
    }

    /// <summary>Half his life is gone: he falls to his knees, the floor cracks and glows under him, bursts, and in its fire the second body takes the place
    /// of the first. The burst itself hurts nobody. The doll screams as soon as he stands.</summary>
    void Change()
    {
        (_kneeling, _running, _nextOrder) = (false, false, 0);
        Calm();
        double angle = stage.Boss.Angle(Nearest(stage.Boss).At);
        Speak(Line.Kneel);
        stage.Play(Clip.Kneel, angle, 1);
        _spared = true;
        _clipEnds = _busy = double.PositiveInfinity;          // no line and no attack until he has risen
        In(Values.ChangeCracks, () => { Show("doll_bursts", stage.Boss, angle, Values.DollSecond + 3.1); Show("skin", stage.Boss, 0, 1.7); });
        In(Values.ChangeBursts, () =>
        {
            Show("slam", stage.Boss, angle, 2.6);
            Show("flames", stage.Boss, angle, 2.2);
            for (int i = 0; i < 3; i++) Show("flames", stage.Boss.Along(angle + i * Math.Tau / 3, .9), angle + i, 2.2);
        });
        In(Values.ChangeBursts + Values.ChangeHidden, Join);      // the fire is at its thickest
        In(Values.ChangeSeconds, Risen);
    }

    /// <summary>From now on he has his second body.</summary>
    internal void Join()
    {
        if (_joined) return;
        _joined = true;
        stage.Join();
    }

    /// <summary>He stands in his second body, and after a breath the fight goes on.</summary>
    void Risen()
    {
        _spared = false;
        _burns.Clear();
        Release();
        Stand();
        _clipEnds = _busy = Clock + Values.ChangeBreath;
    }

    /// <summary>/bearer change: he falls to his knees now, wherever he is, and takes his second body.</summary>
    internal void ChangeNow() { Clear(); stage.Untouchable(false); stage.Exhausted(false); Change(); }
}
