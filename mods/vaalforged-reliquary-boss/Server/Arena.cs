using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>The fight's place on the server, one for each area: the monster, his walking, his clips, the effects, the hits. Every frame of every
/// player there asks for a step; the first one takes it. What the fight orders is gathered during its step and sent after it, in order.</summary>
internal sealed class Arena : IStage
{
    const string Art = "Metadata/Effects/Mods/vaalforged-reliquary-boss/", HallArena = "VaalforgedReliquaryArena", Takes = "vaalforged_bearer_exhausted";
    const ushort GodMode = 7, Slot = 0x4000;    // the "Invulnerability" buff's row; his first skill
    static readonly Spot HallMiddle = new(356, 356), HallStand = new(314, 313), HallDoor = new(341, 341);
    static readonly ConditionalWeakTable<InstanceState, Arena> Arenas = new();

    internal static BearerChannel? Channel;
    internal static Action<string> Log = _ => { };
    internal static uint Life = 60_000_000;

    readonly SemaphoreSlim _gate = new(1, 1);
    readonly List<Func<Task>> _orders = [];
    readonly Dictionary<int, uint> _objects = [];
    readonly Dictionary<Player, ArenaHazards.Exposure> _exposures = [];
    readonly HashSet<Player> _bars = [];
    Player _runner = null!;
    SpawnedMonster? _boss;
    Fight? _fight;
    uint _id;
    double _now, _last = double.NaN;
    int _shown;
    Spot _home;
    float _homeFacing;
    List<Target> _targets = [];
    bool _again;
    const double TurnSeconds = .22;
    double _faces, _turnsFrom, _turnsTo, _turnStart = double.NaN;    // his facing as an angle of the floor; NaN: he is not turning

    internal bool Slow;
    double Rate => Slow ? Values.SlowRate : 1;

    // ------------------------------------------------------------------ the server's side
    internal static Func<Player, double, Task>? Work(Player player) =>
        player.Layout.Id == HallArena || player.Instance is { } i && Arenas.TryGetValue(i, out _) ? (p, _) => Tick(p) : null;

    static async Task Tick(Player player)
    {
        if (player.Closed || player.LeavingArea || player.Paused || !player.Connection.PlayerSent || player.Instance is not { } instance) return;
        var arena = Arenas.GetOrCreateValue(instance);
        if (!arena._gate.Wait(0)) return;
        try { await arena.Step(player); }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException) { }
        catch (Exception e) { Log($"the fight stopped: {e}"); arena._fight = null; }
        finally { arena._gate.Release(); }
    }

    async Task Step(Player player)
    {
        _runner = player;
        _now = Game.AreaTime(player);
        if (_fight is null)
        {
            // The hall mod calls him in the ordinary way, and an area that was left alone comes back with him in it: he is taken over.
            foreach (var (id, monster) in player.Area.Monsters)
                if (monster.Variety?.Id is ReliquaryBossMod.BearerId or ReliquaryBossMod.JoinedId && monster is { Dead: false, Life: > 0 })
                {
                    var at = monster.Walk.Position(_now);
                    if (_home == default) (_home, _homeFacing) = player.Layout.Id == HallArena ? (HallStand, Facing(HallStand.Angle(HallDoor))) : (new(at.X, at.Y), 0);
                    await Remove(id);
                    await Spawn(at, _homeFacing);
                    break;
                }
            return;
        }
        if (_boss is null || !player.Area.Monsters.TryGetValue(_id, out var now) || !ReferenceEquals(now, _boss) || _boss.Dead || _boss.Life == 0)
        {
            bool died = _boss is { Dead: true } or { Life: 0 };
            _fight.Clear();
            if (died) Say(Line.Death, Values.Lines[Line.Death][0]);
            (_fight, _boss) = (null, null);
            await Send();
            return;
        }
        double seconds = double.IsNaN(_last) ? 0 : _now - _last;
        _last = _now;
        _targets = [.. Members().Where(p => p.PlayerLife > 0 && !p.Paused && !Game.InGracePeriod(p)).Select(p => new Target(p.Id, SpotOf(p.Walk.Position(_now))))];
        if (!player.AiEnabled) return;
        await Bars();
        _fight.Step(seconds * Rate);
        StepTurn();
        await Send();
        await Burns();
        if (_again) await Return();
    }

    static Spot SpotOf((int X, int Y) at) => new(at.X, at.Y);

    /// <summary>The game measures a monster's facing from the bottom of the cells, clockwise.</summary>
    static float Facing(double angle) => MathF.Atan2((float)Math.Cos(angle), -(float)Math.Sin(angle));

    static double Angle(float facing) => Math.Atan2(-Math.Cos(facing), Math.Sin(facing));

    Player[] Members() => [.. _runner.Frames.Players().Where(p => !p.Closed && !p.LeavingArea && p.Connection.PlayerSent && ReferenceEquals(p.Instance, _runner.Instance))];

    async Task Send()
    {
        for (int i = 0; i < _orders.Count; i++) await _orders[i]();
        _orders.Clear();
    }

    Task Everyone(Func<Player, Task> send) => Game.SendToAreaMembers(Members(), send);

    async Task Bars()
    {
        foreach (var p in Members())
        {
            if (_bars.Contains(p) || !Game.MonsterShown(p, _id) || Game.MonsterAsleep(p, _id)) continue;
            _bars.Add(p);
            _boss!.BossBarShown = true;
            await Game.ShowBossLifeBar(_id, _boss, p);
        }
        _bars.RemoveWhere(p => p.Closed || !ReferenceEquals(p.Instance, _runner.Instance));
    }

    async Task Burns()
    {
        if (_fight is not { } fight || _boss is not { } boss) return;
        var burns = fight.Burns().ToArray();
        if (burns.Length == 0) { _exposures.Clear(); return; }     // a new exposure counts from its first frame
        foreach (var p in Members())
        {
            if (!_exposures.TryGetValue(p, out var exposure)) _exposures[p] = exposure = new();
            uint id = p.Id;
            await ArenaHazards.Ground(p, exposure, _now, (at, minion) =>
            {
                var sum = DamagePacket.Empty;
                foreach (var blow in Fight.On(burns, SpotOf(at), minion ? null : id)) sum = sum.Add(blow.Type, new(blow.Raw, blow.Raw));
                return sum;
            }, () => ReferenceEquals(_boss, boss) && !boss.Dead);
        }
    }

    // ------------------------------------------------------------------ calling and sending away
    static readonly (uint, int)[] Never = [(Stat.BaseCannotBeFrozen, 1), (Stat.CannotBeKnockedBack, 1), (Stat.ActionSpeedCannotBeReducedBelowBase, 1)];

    async Task Spawn((int X, int Y) at, float facing)
    {
        if (Game.Monsters.Find(ReliquaryBossMod.BearerId) is not { } bearer || bearer.Id != ReliquaryBossMod.BearerId) return;
        int players = Math.Max(1, Members().Length);
        uint life = (uint)Math.Min(uint.MaxValue, Life * (100L + (players - 1) * Values.MorePerPlayer) / 100);
        uint id = await Game.SpawnMonster(_runner, bearer, Values.Level, MonsterRarity.Unique, at.X, at.Y, name: bearer.Name, alone: false, unrisen: false, rotation: facing,
            extraStats: Never,
            ownedMaximumLife: life, scripted: true, placement: Game.MonsterPlacement.Established, instanceOwned: true,
            owned: (_, monster) => { monster.LifePhases = new LifePhaseGate(Values.Steps); monster.Aggro = true; });
        if (id == 0 || !_runner.Area.Monsters.TryGetValue(id, out var boss)) { Log("the Hollow Bearer could not be called."); return; }
        (_id, _boss, _last, _again, _exhausted) = (id, boss, double.NaN, false, false);
        _bars.Clear(); _exposures.Clear(); _objects.Clear();
        (_faces, _turnStart) = (Angle(facing), double.NaN);
        bool hall = _runner.Layout.Id == HallArena;
        _fight = new(this, new Random(), hall ? HallMiddle : _home, hall);
        Log($"the fight begins: 0x{id:x}, {boss.MaxLife} life, {players} player(s).");
    }

    public void Join() => _orders.Add(JoinAsync);

    /// <summary>The second body comes first and the first goes after it, so that he is never missing. The client learns his greatest life when he
    /// comes, so he comes whole and has the life of the first body right after. Should he not come, the fight goes on with the first.</summary>
    async Task JoinAsync()
    {
        if (_boss is not { Dead: false, Life: > 0 } old || Game.Monsters.Find(ReliquaryBossMod.JoinedId) is not { } joined || joined.Id != ReliquaryBossMod.JoinedId) return;
        uint before = _id;
        var at = old.Walk.Position(Game.AreaTime(_runner));
        uint id = await Game.SpawnMonster(_runner, joined, Values.Level, MonsterRarity.Unique, at.X, at.Y, name: joined.Name, alone: false, unrisen: false, rotation: Facing(_faces),
            extraStats: Never, ownedMaximumLife: old.MaxLife, scripted: true, placement: Game.MonsterPlacement.Established, instanceOwned: true,
            owned: (_, monster) => { monster.LifePhases = old.LifePhases; monster.DamageImmune = old.DamageImmune; monster.Aggro = true; });
        if (id == 0 || !_runner.Area.Monsters.TryGetValue(id, out var boss)) { Log("his second body could not come; he keeps the first."); return; }
        boss.Life = old.Life;
        (_id, _boss) = (id, boss);
        if (boss.DamageImmune) _runner.Area.Buffs.Set(id, new(GodMode, id));
        if (_exhausted) boss.SetTemporaryStats(Takes, new Dictionary<uint, int> { [Stat.BaseDamageTakenPlusPct] = Values.ExhaustedTakesMore });
        _bars.Clear();
        await Remove(before);
        Log($"his second body: 0x{id:x} for 0x{before:x}, {boss.Life} of {boss.MaxLife} life.");
    }

    async Task Remove(uint id)
    {
        if (_runner.Area.Monsters.Remove(id, out var monster)) { monster.NoRewards = true; monster.Dead = true; monster.Life = 0; monster.ActionGeneration++; }
        _runner.Instance.World.MonsterOrigins.TryRemove(id, out _);
        await Everyone(p => Game.SendWorldRemoval(p, id));
    }

    async Task Return()
    {
        _again = false;
        uint old = _id;
        (_fight, _boss) = (null, null);
        await Remove(old);
        await Spawn(_home.Cell, _homeFacing);
    }

    /// <summary>/bearer: calls him, or answers why not.</summary>
    internal static async Task<string> Call(Player player, (int X, int Y) at)
    {
        var arena = Arenas.GetOrCreateValue(player.Instance);
        await arena._gate.WaitAsync();
        try
        {
            arena._runner = player;
            arena._now = Game.AreaTime(player);
            if (arena._fight is not null) return "He is here already. /bearer stop sends him away.";
            var here = SpotOf(player.Walk.Position(arena._now));
            (arena._home, arena._homeFacing) = (SpotOf(at), Facing(SpotOf(at).Angle(here)));
            await arena.Spawn(at, arena._homeFacing);
            return arena._fight is null ? "He could not be called here." : "The Hollow Bearer has come.";
        }
        finally { arena._gate.Release(); }
    }

    internal static async Task<string> Command(Player player, Func<Arena, Fight, string> act)
    {
        if (player.Instance is not { } instance || !Arenas.TryGetValue(instance, out var arena)) return "He is not here. Call him with /bearer.";
        await arena._gate.WaitAsync();
        try
        {
            if (arena._fight is not { } fight) return "He is not here. Call him with /bearer.";
            (arena._runner, arena._now) = (player, Game.AreaTime(player));
            string answer = act(arena, fight);
            await arena.Send();
            return answer;
        }
        finally { arena._gate.Release(); }
    }

    internal static async Task<string> Stop(Player player)
    {
        if (player.Instance is not { } instance || !Arenas.TryGetValue(instance, out var arena)) return "He is not here.";
        await arena._gate.WaitAsync();
        try
        {
            if (arena._fight is not { } fight) return "He is not here.";
            (arena._runner, arena._now) = (player, Game.AreaTime(player));
            fight.Clear();
            await arena.Send();
            uint id = arena._id;
            (arena._fight, arena._boss) = (null, null);
            await arena.Remove(id);
            return "He is gone.";
        }
        finally { arena._gate.Release(); }
    }

    internal string SetLife(uint life)
    {
        if (_boss is not { } boss) return "He is not here.";
        Life = life;
        _again = true;    // the client learns a monster's greatest life only when he comes
        return "He comes anew with that life.";
    }

    /// <summary>The mod stops: nothing of the fight stays on the floor. He himself waits and is taken over when it starts again.</summary>
    internal static void Unload()
    {
        foreach (var (_, arena) in Arenas) _ = arena.Leave();
        Arenas.Clear();
        Channel = null;
    }

    async Task Leave()
    {
        try
        {
            await _gate.WaitAsync();   // never released: no step comes after it
            if (_fight is not { } fight || _boss is not { } boss) return;
            fight.Clear();
            (_fight, _boss) = (null, null);
            boss.LifePhases = null;
            boss.DamageImmune = false;
            boss.RemoveTemporaryStats(Takes);
            _runner.Area.Buffs.Clear(_id, GodMode, _id);
            await Send();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException or InvalidOperationException) { }
    }

    // ------------------------------------------------------------------ what the fight orders
    public Spot Boss => SpotOf(_boss!.Walk.Position(_now));
    public IReadOnlyList<Target> Targets => _targets;
    public bool Free(Spot at) { var c = at.Cell; return _runner.Layout.WalkableFor(c.X, c.Y, 2) && !_runner.Barrier.Contains(c); }
    public int? Reached => _boss is { LifePhases: { } gate } boss && gate.CanBegin(boss.Life, boss.MaxLife) ? gate.NextPercent : null;
    public void HoldLife() => _boss!.LifePhases!.Begin(_boss.Life, _boss.MaxLife);
    public void ReleaseLife() => _boss?.LifePhases?.Finish();

    public void Untouchable(bool on)
    {
        if (_boss is not { } boss) return;
        boss.DamageImmune = on;
        if (on) _runner.Area.Buffs.Set(_id, new(GodMode, _id));
        else _runner.Area.Buffs.Clear(_id, GodMode, _id);
    }

    bool _exhausted;
    public void Exhausted(bool on)
    {
        _exhausted = on;
        if (on) _boss?.SetTemporaryStats(Takes, new Dictionary<uint, int> { [Stat.BaseDamageTakenPlusPct] = Values.ExhaustedTakesMore });
        else _boss?.RemoveTemporaryStats(Takes);
    }

    public void Say(Line line, string words) => _orders.Add(async () =>
    {
        foreach (var p in Members())
            if (p.Commands is { } chat) await chat.Reply($"{(line is Line.Dance or Line.Leash or Line.Puppet or Line.Web ? "The Doll" : "The Hollow Bearer")}: {words}");
    });

    public int Show(string art, Spot at, double angle, double seconds, double scale = 1)
    {
        int shown = ++_shown;
        var cell = at.Cell;
        uint id = _objects[shown] = _runner.Instance.World.TakeObjectId();
        var effect = new EffectObject(cell.X, cell.Y, Art + art + ".ao") { Rotation = (float)Math.IEEERemainder(angle + Math.PI / 4, Math.Tau), Scale = (float)scale, Flags0 = art.StartsWith("split_") ? (byte)0 : EffectObject.FixedRotation };   // the client does not turn what is fixed
        byte[] blob = effect.Blob();
        _orders.Add(() => Everyone(p => Game.SendWorldCreate(p, id, () => InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(EffectObject.TypePath), blob), wake: true, awaitBirth: false)));
        if (Slow) _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.AnimatedSpeed(id, (float)Rate), null)));
        return shown;
    }

    public void Move(int shown, Spot to, double seconds)
    {
        if (!_objects.TryGetValue(shown, out uint id)) return;
        var c = to.Cell;
        _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.MoveTo(id, c.X, c.Y, (float)(seconds / Rate), InstanceProtocol.FollowTerrain), null)));
    }

    public void Turn(int shown, double angle)
    {
        if (!_objects.TryGetValue(shown, out uint id)) return;
        float turned = (float)Math.IEEERemainder(angle + Math.PI / 4, Math.Tau);
        _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.Orientation(id, turned), null)));
    }

    /// <summary>Sixty metres down, by the fixed height a teleport can set (world z points down); back means on the terrain again.</summary>
    public void Sink(int shown, Spot at, bool under)
    {
        const float Deep = 6000;
        if (!_objects.TryGetValue(shown, out uint id)) return;
        var c = at.Cell;
        byte[] moved = under ? InstanceProtocol.Teleport(id, c.X, c.Y, unchecked((uint)(int)MathF.Round(-Deep / 7.8125f)), Deep)
            : InstanceProtocol.Teleport(id, c.X, c.Y, InstanceProtocol.FollowTerrain, InstanceProtocol.FollowTerrainZ);
        _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, moved, null)));
    }

    public void Hide(int shown)
    {
        if (_objects.Remove(shown, out uint id)) _orders.Add(() => Everyone(p => Game.SendWorldRemoval(p, id)));
    }

    void Act(Func<SpawnedMonster, double, byte[]> bytes, Action first)
    {
        if (_boss is not { } boss) return;
        first();
        int action = ++boss.ActionGeneration;
        boss.SwingGeneration = null;
        uint id = _id;
        _orders.Add(() => Game.SendMonsterAction(_runner, id, boss, action, () => bytes(boss, Game.AreaTime(_runner))));
    }

    /// <summary>He stands and one of his clips begins, in the way the game's own Brine King plays one: the movement ends, he turns, the clip starts.</summary>
    public void Play(Clip clip, double angle, double speed) => Act((boss, at) =>
    {
        if (boss.Walk.Moving(at)) boss.Walk.Cancel(at);
        return [.. InstanceProtocol.StopMovement(_id), .. InstanceProtocol.Orientation(_id, Facing(_faces)), .. InstanceProtocol.AnimationUpdate(_id, 0, (uint)clip, (float)(speed * Rate))];
    }, () => { Turn(angle); Log($"{clip} begins at {_now:0.00}"); });

    /// <summary>He turns over a few frames; nobody with his weight looks elsewhere from one frame to the next.</summary>
    public void Turn(double angle) => (_turnsFrom, _turnsTo, _turnStart) = (_faces, _faces + Math.IEEERemainder(angle - _faces, Math.Tau), _now);

    /// <summary>He looks this way now: for a movement that turns him in every frame by itself.</summary>
    public void Face(double angle)
    {
        if (_boss is null) return;
        (_faces, _turnStart) = (_faces + Math.IEEERemainder(angle - _faces, Math.Tau), double.NaN);
        uint id = _id;
        float facing = Facing(_faces);
        _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.Orientation(id, facing), null)));
    }

    void StepTurn()
    {
        if (double.IsNaN(_turnStart) || _boss is null) return;
        double t = Math.Clamp((_now - _turnStart) * Rate / TurnSeconds, 0, 1);
        _faces = _turnsFrom + (_turnsTo - _turnsFrom) * t * t * (3 - 2 * t);
        if (t >= 1) _turnStart = double.NaN;
        uint id = _id;
        float facing = Facing(_faces);
        _orders.Add(() => Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.Orientation(id, facing), null)));
    }

    /// <summary>He is carried in a straight line. The orders before it (a clip, an end of a walk) go out first.</summary>
    public void Slide(Spot to, double seconds)
    {
        if (_boss is not { } boss) return;
        var goal = to.Cell;
        double real = seconds / Rate;
        uint id = _id;
        _orders.Add(() =>
        {
            double at = Game.AreaTime(_runner);
            boss.Walk.Cancel(at);
            boss.Walk.Slide(goal.X, goal.Y, real, at);
            return Everyone(p => Game.SendWorldRecord(p, id, InstanceProtocol.MoveTo(id, goal.X, goal.Y, (float)real, InstanceProtocol.FollowTerrain), null));
        });
    }

    public void Coming(Shape shape, double seconds) { }     // told by his line, his movement and the blow itself, never by marks on the floor

    public void Hit(Shape shape, Blow blow, uint? only = null)
    {
        if (_boss is not { } boss) return;
        uint id = _id;
        var attack = new MonsterAttack(Slot, 1, Values.FloorMetres * Spot.Cells, DamagePacket.Of(blow.Type, blow.Raw, blow.Raw))
        {
            Scripted = true, Spell = blow.Type != DamageType.Physical, CannotBeBlockedDodgedOrSuppressed = blow.Sure, CannotStun = blow.Type == DamageType.Fire,
        };
        _orders.Add(async () =>
        {
            foreach (var p in Members())
                if (only is null || p.Id == only)
                    await ArenaHazards.Hit(p, id, boss, attack, at => shape.Has(SpotOf(at)), () => ReferenceEquals(_boss, boss) && !boss.Dead);
        });
    }

    public void Hold(uint target, double seconds)
    {
        if (Members().FirstOrDefault(p => p.Id == target) is not { } p) return;
        double real = seconds / Rate;
        uint holder = _id;
        _orders.Add(() => Game.SendWorldRecord(p, p.Id, [], null, atGate: () =>
        {
            double now = Game.AreaTime(p), before = p.ElementalAilments.ActionFactor(now);
            p.ElementalAilments.HoldActionStop(holder, now + real, now);
            Game.PlayerAilmentsChangedLocked(p, before, now);
            return null;
        }));
    }

    public void LightSound(Spot at, double direction)
    {
        if (Channel is not { } channel) return;
        var c = at.Cell;
        _orders.Add(async () => { foreach (var p in Members()) await channel.SendAsync(p, new BearerLight(c.X, c.Y, direction, Beams.Count)); });
    }

    public void ScreamSound(Spot at, double direction, int side)
    {
        if (Channel is not { } channel) return;
        var c = at.Cell;
        _orders.Add(async () => { foreach (var p in Members()) await channel.SendAsync(p, new BearerScream(c.X, c.Y, direction, side)); });
    }

    public void Sound(Cue cue, Spot at)
    {
        if (Channel is not { } channel) return;
        var c = at.Cell;
        _orders.Add(async () => { foreach (var p in Members()) await channel.SendAsync(p, new BearerSound(c.X, c.Y, cue)); });
    }

    public void Reset() => _again = true;
}
