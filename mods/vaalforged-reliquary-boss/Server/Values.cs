using GameServer.Core.World;

namespace Vaalytics.Mods.ReliquaryBoss;

internal enum Attack { None, Cuts, Rush, Doll, Face, Claws, Rain, Climax, Scream, Dance, Leash, Puppet, Web }

/// <summary>What he says: before every attack a line of its own, so that the line also tells which attack comes. Before her scream there is only the breath she draws.</summary>
internal enum Line { Start, Cuts, Rush, Doll, Face, Claws, Rain, Climax, Dance, Leash, Puppet, Web, Kneel, Exhausted, Death }

/// <summary>A blow, as a share of the life of a character with 5000 life, 75% elemental and 0% chaos resistance.</summary>
internal readonly record struct Blow(DamageType Type, double Share, bool Sure = false)
{
    internal const double Life = 5000;
    /// <summary>Damage before resistances.</summary>
    internal double Raw => Share * Life / (Type is DamageType.Fire or DamageType.Cold or DamageType.Lightning ? .25 : 1);
}

/// <summary>Every number of the fight. Metres, seconds, shares of life. The effects are built with the same times (art-src/attacks.py; servertest compares them).</summary>
internal static class Values
{
    // ---- the order of the fight
    internal const double SpeechEarly = .9, SpeechLate = .7, RestSeconds = .9, ClimaxByTime = 100, ResetSeconds = 10, SlowRate = .5, WalkToMelee = 2.0;
    internal const int AttacksInRow = 4;
    // ---- his life
    internal const int Level = 85, StepPercent = 5, MorePerPlayer = 60, ExhaustedTakesMore = 25;
    internal const double StepSeconds = 1.2, KneelsSeconds = 133 / 30.0;
    // ---- at half his life: the floor cracks, bursts, the second body comes in the fire, he stands, a breath
    internal const double ChangeCracks = .5, ChangeBursts = ChangeCracks + DollSecond, ChangeHidden = .1, ChangeSeconds = 3.4, ChangeBreath = .5;
    // ---- his run (the clip's own speed, art-src/moves.py); how near he comes; how often his way is laid anew, and how far ahead
    internal const double RunMetres = 5.2, StopsAt = 2.2, OrderEvery = .35, OrderSeconds = .8;
    // ---- near the player he circles: from this distance until that one, on this ring, at this share of his run
    internal const double CirclesFrom = 3.2, CirclesUntil = 5, CircleMetres = 3.6, CircleStep = .8, CirclePace = .75;
    internal static readonly int[] Steps = [.. Enumerable.Range(1, 19).Select(i => 100 - i * StepPercent)];
    // ---- 1. chain cuts
    internal const int Cuts = 3;
    internal const double CutWarning = 22 / 30.0, CutFirst = 31 / 30.0, CutEvery = 1.1, CutStep = .13, CutSlideSeconds = .5, CutsSeconds = 121 / 30.0, CutSlide = 2.5, CutStop = 2, CutMetres = 4, CutHalfDegrees = 30;
    internal static readonly Blow Cut = new(DamageType.Physical, .35);
    // ---- 2. rush
    internal const int Rushes = 3;
    internal const double RushWarning = 14 / 30.0, RushSeconds = 20 / 30.0, RushEvery = 1.6, RushesSeconds = 161 / 30.0, RushSkid = 1.2, RushSkidSeconds = .2, RushLands = 1.75, RushMetres = 16, RushPast = 3, RushHalfWidth = .8, RushBurst = .35, Tile = 2.4;
    internal static readonly Blow RushBody = new(DamageType.Physical, .40), RushFloor = new(DamageType.Fire, .40, true);
    // ---- 3. the doll
    internal const double DollAway = 9, DollWarning = 1.0, DollMetres = 2.5, DollSecond = 1.9, DollSecondMetres = 5.5, DollDrag = .5, ThrowSeconds = 104 / 30.0;
    internal static readonly Blow DollFirst = new(DamageType.Physical, .50), DollLast = new(DamageType.Fire, .80, true);
    // ---- 4. his own skull rams
    internal const double FaceRears = .9, FaceLunge = .4, FaceRam = 6, FaceStarts = 4, FaceHalfWidth = 1.2, FaceCrash = 2, FacePool = 1.4, FaceSeconds = 3, FaceCastSeconds = 52 / 30.0;
    internal static readonly double[] FaceTimes = [0, 1.5, 3, 4.7, 5.05, 5.4];   // three one after the other, then three at once from three sides
    internal static readonly Blow FaceRams = new(DamageType.Chaos, .35), FaceCrashes = new(DamageType.Physical, .40), FaceBurns = new(DamageType.Chaos, .25);
    // ---- 5. claws in the floor
    internal const int ClawLines = 6, ClawPieces = 4;
    internal const double ClawWarning = .8, ClawSecondWarning = .9, ClawSecondAfter = 1.3, ClawFrom = 3, ClawPiece = 2.75, ClawHalfWidth = .4, ClawFan = 90, ClawRun = .1, ClawsSeconds = 93 / 30.0;
    internal static readonly Blow Claw = new(DamageType.Physical, .45);
    // ---- 6. ember rain
    internal const int Pillars = 6;
    internal const double RainCast = .6, PillarEvery = .5, PillarWarning = .9, PillarMetres = 1.5, GlowSeconds = 3, RainSeconds = 46 / 30.0;
    internal static readonly Blow Pillar = new(DamageType.Fire, .50, true), Glow = new(DamageType.Fire, .20);
    // ---- 7. the Reliquary opens
    internal const double Calling = Proof.RiseSeconds, HeStandsAway = 2.4, LeapsBack = 2.2, RunsToTheMiddle = 1.8, CallSeconds = 58 / 30.0, HoldSeconds = 1.5, FreeSeconds = 2.5, StepOut = .5, BurnEvery = .4, FloorWarning = 3.0,
        IslandMetres = 3, IslandsAt = 11.5, FloorMetres = 21.5, ExhaustedSeconds = 4;
    internal const int Islands = 6;
    /// <summary>A beam that ends on somebody: the seconds its two halves open, how long they are shown before they are shown anew, the seconds they close, and the least time before
    /// they do. The models go from TouchNear to TouchMetres out.</summary>
    internal const double TouchOpens = .3, TouchShown = .5, TouchCloses = .2, TouchLeast = .3, TouchAside = 45;
    internal const int TouchNear = 2, TouchMetres = 23;
    internal static readonly Blow LightTouch = new(DamageType.Fire, .35, true), LightHold = new(DamageType.Fire, .15), LightBurn = new(DamageType.Fire, .45, true), FloorBreaks = new(DamageType.Fire, 20, true);

    // ---- second phase, 5. her scream: he runs to the middle, leaps onto it, digs his claws in; she draws breath and screams. Its way and width: ScreamPath
    internal const double ScreamLeap = 4.5, ScreamLeaps = 5 / 30.0, ScreamLands = 23 / 30.0, ScreamBreathes = 1, ScreamSeconds = 276 / 30.0, ScreamBeside = 90, ScreamEvery = .15, ScreamStep = 5.5, ScreamBurns = 3, ScreamBurnFrom = 1.5;
    /// <summary>So many other attacks at least between two of them.</summary>
    internal const int ScreamRest = 4;
    internal static readonly Blow Scream = new(DamageType.Fire, .60, true), ScreamFloor = new(DamageType.Fire, .25);

    // ---- second phase, 1. the dance: she jerks the chain, he rears; from each of three cuts a sickle of fire runs over the floor, the fourth is a whole turn with a ring of fire (art-src/dance_effects.py)
    internal static readonly double[] DanceCuts = [28 / 30.0, 54 / 30.0, 80 / 30.0];
    internal const double DanceWarning = .75, DanceRing = 114 / 30.0, DanceRingWarning = 1.1, DanceSeconds = 148 / 30.0, DanceMetres = 4, DanceHalfDegrees = 30, DanceNear = 2.2,
        SickleFirst = 1.5, SickleMetres = 14, SickleSpeed = 14, SickleHalf = 1.5, SickleShown = 1.2, RingMetres = 4, RingGrows = .3;
    internal static readonly Blow DanceCut = new(DamageType.Physical, .35), DanceFire = new(DamageType.Fire, .40, true);
    // ---- second phase, 2. the leash: the collar flies 14 m; whom it shuts round stands there until he comes down on them, whom it misses has him open
    internal const double LeashAims = .35, LeashLeaves = 26 / 30.0, LeashOut = 38 / 30.0, LeashLands = 68 / 30.0, LeashHauled = 79 / 30.0, LeashSeconds = 81 / 30.0, LeapEnds = 97 / 30.0, LeashNear = 1.1, LeashMetres = 14, LeashHalf = .5,
        LeashLeaps = 17 / 30.0, LeashFlies = 13.5 / 30, LeashStops = 1.5, LeashRound = 2.4, LeashBurnsAway = 81 / 30.0;
    /// <summary>The models: half metres at which it can catch, whole metres at which it can end.</summary>
    internal const int CatchNear = 3, CatchFar = 28, MissNear = 3, MissFar = 14;
    internal static readonly Blow LeashCatch = new(DamageType.Physical, .25), LeashLeap = new(DamageType.Physical, .55);
    /// <summary>How far out the collar is, so many seconds after it left his hand.</summary>
    internal static double Collar(double t) => LeashNear + 13.02 * (1 - Math.Pow(1 - Math.Clamp(t / (LeashOut - LeashLeaves), 0, 1), 1.25));

    // ---- second phase, 3. the puppet: chains go taut from wall to wall and tear him along; each next one goes taut through the player while he is still being torn along the last.
    // His way burns behind him; the fifth chain breaks, he is thrown down past the player and lies there, open (art-src/puppet_effects.py)
    internal const int PuppetChains = 5;
    internal const double PuppetFirst = .2, PuppetHolds = .7, PuppetTorn = .3, PuppetLast = .2, PuppetSlides = .32, PuppetSlideSeconds = .31, PuppetTurns = .38, PuppetHalf = 1.1, PuppetFar = 46, PuppetPast = 5.6, PuppetSkid = 1.5, PuppetSkidSeconds = .25,
        PuppetLands = 1.6, PuppetWayHalf = .35, PuppetWayBurns = 5, PuppetSeconds = 172 / 30.0;
    /// <summary>Degrees between two ways, the best first.</summary>
    internal static readonly double[] PuppetTurn = [63, 50, 76, 38, 90];
    internal static readonly Blow PuppetBody = new(DamageType.Physical, .60), PuppetWay = new(DamageType.Fire, .25);
    /// <summary>The models' lengths in metres; between them the server scales.</summary>
    internal static readonly int[] ChainLong = [4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 26, 30, 36, 42];
    internal static (int Model, double Scale) ChainOf(double metres)
    {
        int model = ChainLong.MinBy(n => Math.Abs(Math.Log(Math.Max(metres, .1) / n)));
        return (model, Math.Max(.8, metres / model));
    }

    // ---- second phase, 4. the web: four times three chains go out of his claws to the walls, and burst into beams of red fire. Where every claw is then: measured on the clip
    // (own-boss/puppet/tips2.py), metres ahead along the ray, metres to its left, and the model that starts at its height
    internal readonly record struct Ray(int Burst, double Degrees, double Ahead, double Left, char Claw);
    internal const double WebFirst = 36 / 30.0, WebEvery = 1, WebHangs = 26 / 30.0, WebLit = .5, WebHalf = .55, WebFar = 41.5, WebLeast = .93, WebSeconds = 172 / 30.0;
    internal const int WebBursts = 4;
    internal static readonly int[] WebLong = [2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 30, 42];
    internal static readonly Ray[] Web =
    [
        new(0, 0, .52, -.32, 'd'), new(0, -120, 1.64, -.12, 'c'), new(0, 120, 1.46, .38, 'a'),
        new(1, -60, 1.28, -.16, 'b'), new(1, 60, .86, .12, 'd'), new(1, 180, 1.94, -.03, 'd'),
        new(2, 30, .82, .02, 'd'), new(2, -90, 1.32, -.25, 'c'), new(2, 150, 1.58, .20, 'a'),
        new(3, -30, .34, -.56, 'e'), new(3, 90, 1.12, .13, 'c'), new(3, -150, 1.91, -.27, 'd'),
    ];
    internal static readonly Blow WebBeam = new(DamageType.Fire, .70, true);

    // ---- his lines
    internal static readonly IReadOnlyDictionary<Line, string[]> Lines = new Dictionary<Line, string[]>
    {
        [Line.Start] = ["You opened the gate. She has been waiting for you."],
        [Line.Cuts] = ["The chain remembers.", "Bleed for her.", "Hold still."],
        [Line.Rush] = ["Run.", "I am coming.", "There is no distance here."],
        [Line.Doll] = ["Go to them, little one.", "She wants to play.", "Catch her."],
        [Line.Face] = ["Look at it.", "It knows your face.", "Do not look away."],
        [Line.Claws] = ["The floor has teeth.", "From below.", "Stone, open."],
        [Line.Rain] = ["Let it burn.", "Embers, fall.", "Look up."],
        [Line.Climax] = ["Eight faces. Open them all.", "Hollow heart, open!"],
        [Line.Dance] = ["Dance for me.", "Again. Dance.", "Turn, my sweet beast."],                  // these two she says
        [Line.Leash] = ["Come back to us.", "You were not dismissed.", "Heel."],
        [Line.Puppet] = ["Run, my beast.", "I have the strings.", "Faster. Drag him faster."],   // and these
        [Line.Web] = ["Hold them still.", "Every thread leads to you.", "Do not move."],
        [Line.Kneel] = ["No... not yet. Hold me up."],
        [Line.Exhausted] = ["It takes... too much..."],
        [Line.Death] = ["She is... still here."],
    };

    /// <summary>What the choice of the next attack depends on.</summary>
    internal readonly record struct Now(Attack Last, double Distance, bool Late, bool Raining, bool FaceStands, bool LandingFree, bool Joined = false, bool ScreamRested = false);

    internal static bool May(Attack a, Now now) => a != now.Last && a switch
    {
        Attack.Cuts => true,
        _ when now.Raining => false,                       // during the rain only the chain
        Attack.Doll => now.LandingFree && !now.Joined,     // she sits on his shoulders then
        Attack.Scream => now.Joined && now.ScreamRested && !now.FaceStands,
        Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web => now.Joined && !now.FaceStands,   // always alone
        Attack.Face => !now.FaceStands,                    // one at a time
        Attack.Rain => now.Late && !now.FaceStands,        // never two lasting dangers at once
        Attack.Rush or Attack.Claws => true,
        _ => false,
    };

    /// <summary>The next attack, or None when nothing is allowed now (the rain still falls and the last one was the chain).</summary>
    internal static Attack Next(Now now, Random random)
    {
        double Weight(Attack a) => !May(a, now) ? 0 : a switch
        {
            Attack.Cuts => now.Distance <= 6 ? 3 : 1.2,
            Attack.Rush => now.Distance > 6 ? 3 : 1.5,
            Attack.Doll => now.Distance is > 5 and < 13 ? 2.4 : 1.2,
            Attack.Face => 1.6,
            Attack.Claws => now.Distance is > 3 and < 14 ? 2.4 : .8,
            Attack.Rain => 2,
            Attack.Scream => 5,
            Attack.Dance => 2.6,
            Attack.Leash => now.Distance > 4 ? 2.8 : 1.2,
            Attack.Puppet or Attack.Web => 2.6,
            _ => 0,
        };
        Attack[] all = [Attack.Cuts, Attack.Rush, Attack.Doll, Attack.Face, Attack.Claws, Attack.Rain, Attack.Scream, Attack.Dance, Attack.Leash, Attack.Puppet, Attack.Web];
        double pick = random.NextDouble() * all.Sum(Weight);
        foreach (var a in all)
        {
            double w = Weight(a);
            if (w > 0 && (pick -= w) < 0) return a;
        }
        return all.LastOrDefault(a => Weight(a) > 0);
    }

    internal static Line LineOf(Attack a) => Enum.Parse<Line>(a.ToString());
}
