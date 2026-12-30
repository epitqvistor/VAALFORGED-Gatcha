using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryHall;

/// <summary>
/// The living Reliquary in the hall and the gate in the ring behind it. Opened, the Reliquary parts and its heart flies into the ring; there the
/// gate stands for <see cref="Uses"/> entries, all into one arena, whose own gate leads back. The four fragments of the Cube open it
/// (HollowGate.Offering.cs), and /hall open for tests.
/// </summary>
internal sealed partial class HollowGate(string id, Action<string> log, CancellationToken stopping)
{
    readonly HallChannel _channel = new(id, log);

    internal const string HallId = "VaalforgedReliquaryHall", ArenaId = "VaalforgedReliquaryArena";
    const string Types = "Metadata/MiscellaneousObjects/Mods/vaalforged-reliquary-hall/", Altar = Types + "HollowReliquary", Gate = Types + "HollowGate", Stage = Types + "HollowStage", Light = "Light";   // each has a light of its own, which the mouse does not find
    const int Uses = 6, AltarSize = 8, GateSize = 6;   // the sizes are object_size of the two .ot files
    /// <summary>Seconds from the Reliquary's opening until its heart has reached the ring, and those the gate takes to close.</summary>
    const double HeartFlies = 3.15, GateCloses = 1.0;
    /// <summary>Seconds from the gate's opening until the one behind it speaks.</summary>
    const double Speaks = 1.5;
    static readonly string[] Parts = ["Positioned", "BaseEvents", "Animated", "StateMachine", "InteractionAction"];
    static readonly string[] LightParts = Parts[..^1];
    const byte StatePart = 3;

    /// <summary>One instance of the hall or of the arena. All of it is in <paramref name="kept"/>, which outlives a reload of the mod.</summary>
    sealed class Room(ConcurrentDictionary<string, object> kept)
    {
        internal SemaphoreSlim Turn => (SemaphoreSlim)kept.GetOrAdd("turn", _ => new SemaphoreSlim(1, 1));
        internal uint Altar { get => Get("altar", 0u); set => kept["altar"] = value; }
        internal uint Gate { get => Get("gate", 0u); set => kept["gate"] = value; }
        internal uint AltarLight { get => Get("altar light", 0u); set => kept["altar light"] = value; }
        internal uint GateLight { get => Get("gate light", 0u); set => kept["gate light"] = value; }
        /// <summary>The arena's dais with the ring. It is down while the boss is there and not dead.</summary>
        internal uint Stage { get => Get("stage", 0u); set => kept["stage"] = value; }
        internal bool Down { get => Get("down", false); set => kept["down"] = value; }
        /// <summary>The Reliquary in the hall was told to part.</summary>
        internal bool Parted { get => Get("parted", false); set => kept["parted"] = value; }
        internal bool Open { get => Get("open", false); set => kept["open"] = value; }
        internal int Left { get => Get("left", 0); set => kept["left"] = value; }
        /// <summary>The arena this gate leads to, once somebody has gone through.</summary>
        internal ulong Arena { get => Get("arena", 0ul); set => kept["arena"] = value; }
        /// <summary>The boss of this arena, once called; 0 before.</summary>
        internal uint Boss { get => Get("boss", 0u); set => kept["boss"] = value; }
        T Get<T>(string name, T without) where T : struct => kept.TryGetValue(name, out object? value) ? (T)value : without;
    }

    // Both hold types of .NET and LocalExile only, nothing of this assembly, which can therefore be unloaded.
    static readonly ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>> Kept = Shared<ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>>>("rooms");
    /// <summary>The hall from which each arena was entered.</summary>
    static readonly ConcurrentDictionary<ulong, ulong> HallOf = Shared<ConcurrentDictionary<ulong, ulong>>("halls");

    static T Shared<T>(string name) where T : class, new()
    {
        name = "vaalforged-reliquary-hall." + name;
        if (AppContext.GetData(name) is T found) return found;
        var made = new T();
        AppContext.SetData(name, made);
        return made;
    }

    internal void Hook()
    {
        ObjectTypes.RegisterOverlay(id, new(Altar, Parts, State("open", 0), ObjectSize: AltarSize));
        ObjectTypes.RegisterOverlay(id, new(Gate, Parts, State("closing", 0), ObjectSize: GateSize));
        ObjectTypes.RegisterOverlay(id, new(Altar + Light, LightParts, State("open", 0), ObjectSize: 1));
        ObjectTypes.RegisterOverlay(id, new(Gate + Light, LightParts, State("closing", 0), ObjectSize: 1));
        ObjectTypes.RegisterOverlay(id, new(Stage, LightParts, State("sunk", 0), ObjectSize: 1));
        GameEvents.ClientReady.Add(id, ReadyAsync);
        GameEvents.ObjectUse.Add(id, UseAsync);
        _channel.Hook(HearAsync, LookAsync, OfferAsync);
    }

    static StateMachineData State(string name, int value) => new([value], 0, [name]);
    static bool In(Player player, string area) => AreaTransitionCatalog.HashOf(area) is { } hash && player.Layout.Hash == hash;
    static bool Here(Player player) => !player.Closed && !player.LeavingArea && player.PendingTransfer is null;
    static Room? RoomOf(InstanceState? instance) => instance is null ? null : new Room(Kept.GetOrCreateValue(instance));
    static Player? Anyone(InstanceState instance) => instance.PlayersExcept(0).FirstOrDefault(Here);
    static IPlayerWorld World(Player player) => Program.WorldOf(Program.PlayerOf(player));
    static Task Set(Player player, uint what, string state, int value) =>
        Game.SendWorldRecord(player, what, InstanceEntities.StateMachineUpdate(what, StatePart, State(state, value)), $"{state} = {value} on 0x{what:x}");

    static async Task SetBoth(Player player, uint thing, uint light, string state, int value)
    {
        await Set(player, thing, state, value);
        if (light != 0) await Set(player, light, state, value);
    }

    static HallSounds Sounds(Room room, bool hall, string play = "") => new(play, hall && room.Altar != 0 ? Places.Altar.X : 0, hall && room.Altar != 0 ? Places.Altar.Y : 0,
        room.Gate == 0 ? 0 : hall ? Places.Gate.X : Places.ArenaGate.X, room.Gate == 0 ? 0 : hall ? Places.Gate.Y : Places.ArenaGate.Y);

    /// <summary>A player's client is in and asks: tells it what hums here. In the arena the boss comes.</summary>
    async Task HearAsync(Player player)
    {
        bool hall = In(player, HallId);
        if (!hall && !In(player, ArenaId) || player.Instance is not { } instance || RoomOf(instance) is not { } room) return;
        await _channel.SendAsync(player, Sounds(room, hall));
        if (hall) await TellAsync(player, room);
        if (!hall) await CallAsync(instance, room);   // the loading screen has gone
    }

    /// <summary>Everybody in the hall hears what happens.</summary>
    async Task PlayAsync(InstanceState instance, Room room, string sound)
    {
        foreach (Player player in instance.PlayersExcept(0)) await _channel.SendAsync(player, Sounds(room, true, sound));
    }

    /// <summary>A player is in: the first one finds the place prepared, and a later one finds what was left undone when everybody had gone.</summary>
    async Task ReadyAsync(Player player)
    {
        bool hall = In(player, HallId);
        if (!hall && !In(player, ArenaId) || player.Instance is not { } instance || RoomOf(instance) is not { } room) return;
        await room.Turn.WaitAsync(stopping);
        try
        {
            if (!hall)
            {
                if (room.Stage != 0 && room.Down)    // whoever comes in during the fight, for that one alone
                    await Game.SendOwnWorldRecord(player, InstanceEntities.StateMachineUpdate(room.Stage, StatePart, State("sunk", 1)), $"sunk = 1 on 0x{room.Stage:x}");
                if (room.Stage == 0)
                {
                    room.Stage = await Place(player, Stage, Places.ArenaGate);
                    if (room.Down && room.Stage != 0) await Set(player, room.Stage, "sunk", 1);
                }
                if (room.Down) Watch(instance, room);
                if (room is { Gate: 0, Down: false }) (room.Gate, room.GateLight) = await PlaceLit(player, Gate, Places.ArenaGate);
                return;
            }
            if (room.Altar == 0) (room.Altar, room.AltarLight) = await PlaceLit(player, Altar, Places.Altar);
            if (room.Open && room.Left <= 0) await Close(player, room);
            else if (room.Open) await PartAsync(player, room);
            if (room.Open && room.Gate == 0) (room.Gate, room.GateLight) = await PlaceLit(player, Gate, Places.Gate);
        }
        finally { room.Turn.Release(); }
        await HearAsync(player);
    }

    async Task<(uint Thing, uint Light)> PlaceLit(Player player, string type, (int X, int Y) at) => (await Place(player, type, at), await Place(player, type + Light, at));

    async Task<uint> Place(Player player, string type, (int X, int Y) at)
    {
        // Height 0, as the hall's own models: on the ground the dais would lift them a second time.
        uint made = await World(player).SpawnWorldObjectAsync(type, at.X, at.Y, new(Height: 0)) ?? 0;
        log(made == 0 ? $"{type} could not be placed." : $"{type[(type.LastIndexOf('/') + 1)..]} 0x{made:x} placed at {at} in {player.Layout.Id}.");
        return made;
    }

    /// <summary>Opens the Reliquary; the answer is for the player.</summary>
    internal async Task<string> OpenAsync(Player player)
    {
        if (!In(player, HallId) || player.Instance is not { } instance || RoomOf(instance) is not { } room) return "The Reliquary stands in its hall. Go there with /hall.";
        return await BeginAsync(player, instance, room, 0, null) ?? "The Reliquary opens.";
    }

    /// <summary>Opens the Reliquary after <paramref name="wait"/> seconds, once <paramref name="price"/> is paid; the reason when it stays closed.</summary>
    /// <param name="price">Takes what it costs, or says why it cannot. Nobody else can open the gate meanwhile.</param>
    async Task<string?> BeginAsync(Player player, InstanceState instance, Room room, double wait, Func<Task<string?>>? price)
    {
        await room.Turn.WaitAsync(stopping);
        try
        {
            if (room.Altar == 0) return "The Reliquary is not here.";
            if (room.Open) return "The gate is already open.";
            if (price is not null && await price() is { } refused) return refused;
            (room.Open, room.Left, room.Arena) = (true, Uses, 0);
        }
        finally { room.Turn.Release(); }
        _ = LaterAsync(instance, room, wait);
        foreach (Player other in instance.PlayersExcept(0))
            if (!ReferenceEquals(other, player)) await TellAsync(other, room);   // whoever has the window open sees that the gate is
        return null;
    }

    async Task PartAsync(Player player, Room room)   // in the room's turn
    {
        if (room.Parted || room.Altar == 0) return;
        room.Parted = true;
        await SetBoth(player, room.Altar, room.AltarLight, "open", 1);
    }

    async Task LaterAsync(InstanceState instance, Room room, double wait)
    {
        try
        {
            uint gate;
            if (wait > 0) await Task.Delay(TimeSpan.FromSeconds(wait), stopping);
            await room.Turn.WaitAsync(stopping);
            try
            {
                if (room is not { Open: true, Gate: 0 } || Anyone(instance) is not { } first) return;
                await PartAsync(first, room);
                await PlayAsync(instance, room, "reliquary_open");
            }
            finally { room.Turn.Release(); }
            await Task.Delay(TimeSpan.FromSeconds(HeartFlies), stopping);
            await room.Turn.WaitAsync(stopping);
            try
            {
                if (room is not { Open: true, Gate: 0 } || Anyone(instance) is not { } player) return;
                (room.Gate, room.GateLight) = await PlaceLit(player, Gate, Places.Gate);
                gate = room.Gate;
                await PlayAsync(instance, room, "gate_open");
            }
            finally { room.Turn.Release(); }
            await Task.Delay(TimeSpan.FromSeconds(Speaks), stopping);
            if (gate != 0 && room.Gate == gate) await PlayAsync(instance, room, "gate_voice");
        }
        catch (OperationCanceledException) { }   // the mod was unloaded: a click on the Reliquary makes the gate
        catch (Exception ex) { log(ex.ToString()); }
    }

    /// <summary>Closes the gate and the Reliquary; the answer is for the player.</summary>
    internal async Task<string> CloseAsync(Player player)
    {
        if (!In(player, HallId) || RoomOf(player.Instance) is not { } room) return "The gate stands in the hall. Go there with /hall.";
        await room.Turn.WaitAsync(stopping);
        try
        {
            if (!room.Open) return "The gate is closed.";
            await Close(player, room);
            return "The gate closes.";
        }
        finally { room.Turn.Release(); }
    }

    async Task Close(Player player, Room room)   // in the room's turn
    {
        (uint gate, uint light) = (room.Gate, room.GateLight);
        (room.Open, room.Parted, room.Left, room.Gate, room.GateLight) = (false, false, 0, 0, 0);
        if (gate != 0) await SetBoth(player, gate, light, "closing", 1);
        if (player.Instance is { } instance) await PlayAsync(instance, room, "gate_close");
        await Task.Delay(TimeSpan.FromSeconds(GateCloses), stopping);   // the sound counts on it: the halves meet after the gate
        if (player.Instance is { } later && Anyone(later) is { } still)
            foreach (uint gone in (uint[])[gate, light])
                if (gone != 0) await World(still).RemoveWorldObjectAsync(gone, "the Hollow Gate has closed");
        if (room.Altar != 0) await SetBoth(player, room.Altar, room.AltarLight, "open", 0);
    }

    async Task<bool> UseAsync(Player player, InstanceTransfer.UseSkillOnObject use, double at)
    {
        bool hall = In(player, HallId);
        if (use.TargetId == 0 || !hall && !In(player, ArenaId) || RoomOf(player.Instance) is not { } room) return false;
        if (use.TargetId == room.Altar)
        {
            if (player.PlayerLife == 0 || !await World(player).WalkUpTo(Places.Altar.X, Places.Altar.Y, AltarSize, at) || !Here(player)) return true;
            if (room is { Open: true, Gate: 0 }) await ReadyAsync(player);
            if (room.Open) await Program.PlayerOf(player).Tell($"The Reliquary is open. {Entries(room.Left)} left.");
            else await TellAsync(player, room, "window");
            return true;
        }
        if (use.TargetId != room.Gate) return false;
        var gate = hall ? Places.Gate : Places.ArenaGate;
        if (player.PlayerLife == 0 || !await World(player).WalkUpTo(gate.X, gate.Y, GateSize, at) || !Here(player)) return true;
        if (hall) await EnterAsync(player, room); else await LeaveAsync(player);
        return true;
    }

    static string Entries(int n) => n == 1 ? "1 entry" : $"{n} entries";

    async Task EnterAsync(Player player, Room room)
    {
        if (AreaTransitionCatalog.HashOf(ArenaId) is not { } arena || player.Instance is not { } instance) return;
        ulong hall = player.InstanceNumber;
        await room.Turn.WaitAsync(stopping);   // the first one through makes the arena, the others follow into the same
        try
        {
            if (!Here(player) || room.Left <= 0) return;
            ulong to = room.Arena;
            if (to != 0 && await AreaInstances.Gone(player, arena, to)) to = 0;
            await Game.ChangeArea(player, new PendingTransfer(arena, to, to == 0, AtSpawn: true)
            {
                TransitionType = InstanceTransfer.TransitionMapPortal,
                Done = answer =>
                {
                    if (!answer.Ok || answer.Instance == 0) return;
                    (room.Arena, room.Left) = (answer.Instance, room.Left - 1);
                    if (HallOf.Count > 500) HallOf.Clear();
                    HallOf[answer.Instance] = hall;
                },
            }, "through the Hollow Gate");
            if (room.Left <= 0 && Anyone(instance) is { } still) await Close(still, room);
        }
        finally { room.Turn.Release(); }
    }

    static async Task LeaveAsync(Player player)
    {
        if (AreaTransitionCatalog.HashOf(HallId) is not { } hall) return;
        ulong to = HallOf.GetValueOrDefault(player.InstanceNumber);
        if (to != 0 && await AreaInstances.Gone(player, hall, to)) to = 0;
        if (Here(player))
            await Game.ChangeArea(player, new PendingTransfer(hall, to, false, ArriveAt: Places.BeforeAltar) { TransitionType = InstanceTransfer.TransitionMapPortal }, "back through the Hollow Gate");
    }
}
