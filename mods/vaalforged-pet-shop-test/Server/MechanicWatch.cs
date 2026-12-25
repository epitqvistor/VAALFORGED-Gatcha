using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using Vaalytics.Mods.PetShopTest;

/// <summary>
/// Sees when a player starts a mechanic, for the plans that switch by themselves. It only looks: clicks are read and passed on, and nothing of
/// the mechanics is changed. A mechanic that starts with a click counts once the player has walked up to the clicked object, one that starts by
/// itself counts when the player comes as near as the game asks, and each object counts once in an instance.
/// </summary>
internal sealed class MechanicWatch(Action<Player, Trigger> onTrigger, Action<string> log)
{
    /// <summary>Seconds between two looks at the player's place, and between two lists of the area's objects.</summary>
    const double LookSeconds = 0.2, ListSeconds = 2;
    /// <summary>Cells at which a clicked object counts as reached (the game's own walk ends 4 to 15 cells away), how long the walk may take, and
    /// from where on a click cannot have been meant for the place read from the object.</summary>
    const double Reached = 25, WalkSeconds = 12, Beyond = 300;

    const string Leagues = "Metadata/Terrain/Leagues/", Misc = "Metadata/MiscellaneousObjects/", Mirror = Misc + "Affliction/AfflictionInitiator";

    /// <summary>Objects that start their mechanic when they are clicked.</summary>
    static readonly Dictionary<uint, Trigger> Clicked = new()
    {
        [Hash(Leagues + "Ritual/RitualRuneInteractable")] = Trigger.Ritual,
        [Hash(Leagues + "Incursion/Objects/IncursionPortal1")] = Trigger.Incursion,
        [Hash(Misc + "Expedition/ExpeditionDetonator")] = Trigger.Expedition,
        [Hash(Misc + "Monolith")] = Trigger.Essence,
    };

    /// <summary>Objects whose mechanic starts near them: the distance in cells (the game's own for the first three), and how far apart two of one encounter lie at most.</summary>
    static readonly Dictionary<uint, (Trigger Trigger, double Near, double Together)> Approached = new()
    {
        [Hash(Misc + "Brequel/BrequelInitiator")] = (Trigger.Breach, 15, 0),
        [Hash(Misc + "Abyss/AbyssCrack")] = (Trigger.Abyss, 20, 30),
        [Hash(Mirror)] = (Trigger.Delirium, 12, 0),
        [Hash(Misc + "Harvest/Extractor")] = (Trigger.Harvest, 60, 400),
        [Hash(Misc + "Harvest/Irrigator")] = (Trigger.Harvest, 60, 400),
    };

    /// <summary>The Ultimatum module's record of the area's trial, and the stages of its run from the first accepted round on.</summary>
    const string TrialKey = "Ultimatum/Trial";
    const int TrialStarted = 2;

    readonly record struct Spot(uint Id, Trigger Trigger, int X, int Y);

    sealed class State
    {
        internal double Look, List, Until;
        internal Spot? Walk;
        internal readonly HashSet<uint> Seen = [];
        internal readonly List<Spot> Spots = [], Done = [];
        internal string? Trial;
        internal bool TrialSeen;
    }

    readonly ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, State>> _states = new();
    HashSet<uint>? _strongboxes;
    bool _failed;

    static uint Hash(string type) => InstanceEntities.ObjectTypeHash(type);

    /// <summary>The trigger of entering the area itself.</summary>
    public static Trigger? OfArea(string area) =>
        area.StartsWith("Heist", StringComparison.Ordinal) ? area.StartsWith("HeistHub", StringComparison.Ordinal) || area == "HeistCinematic" ? null : Trigger.Heist
        : area.StartsWith("Delve", StringComparison.Ordinal) ? area == "Delve_Hub" ? null : Trigger.Delve
        : ServerLevels.IsMapArea(area) ? Trigger.Map : null;

    /// <summary>What this character has started in this instance; kept while the instance lives, so coming back to a map starts nothing twice.</summary>
    State Of(Player player) => _states.GetValue(player.Instance, _ => new()).GetOrAdd(Program.CharacterName(player), _ => new());

    public Task<bool> OnUseOnObject(Player player, byte[] message)
    {
        if (message.Length >= 12) Click(player, InstanceTransfer.ReadUseSkillOnObject(message).TargetId);
        return Task.FromResult(false);
    }

    public Task<bool> OnLockstepUseOnObject(Player player, byte[] message)
    {
        if (message.Length >= 11) Click(player, InstanceProtocol.ReadLockstepUseOnObject(message).ObjectId);
        return Task.FromResult(false);
    }

    void Click(Player player, uint id) => Safely(() =>
    {
        if (player.Closed || player.LeavingArea || !player.Area.Objects.Has(id)) return;
        State state = Of(player);
        Trigger? now = null;
        lock (state)
        {
            state.Walk = null; // another click ends the walk to the last one
            if (state.Seen.Contains(id)) return;
            foreach ((uint found, uint type, byte[] blob) in player.Area.Objects.SnapshotCreates())
            {
                if (found != id) continue;
                if (!Clicked.TryGetValue(type, out Trigger trigger))
                {
                    if (!Strongboxes().Contains(type)) return;
                    trigger = Trigger.Strongbox;
                }
                double time = Game.AreaTime(player);
                (int px, int py) = player.Walk.Position(time);
                if (PlaceOf(blob) is { } at && double.Hypot(at.X - px, at.Y - py) < Beyond)
                {
                    state.Walk = new(id, trigger, at.X, at.Y);
                    state.Until = time + WalkSeconds;
                    state.Look = 0;
                    return;
                }
                state.Seen.Add(id); // its place cannot be read, so the click itself has to do
                now = trigger;
                break;
            }
        }
        if (now is { } t) onTrigger(player, t);
    });

    public Task Tick(Player player, double seconds)
    {
        Safely(() =>
        {
            if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
            State state = Of(player);
            List<Trigger>? fired = null;
            lock (state)
            {
                state.List -= seconds;
                if ((state.Look -= seconds) > 0) return;
                state.Look = LookSeconds;
                double time = Game.AreaTime(player);
                (int px, int py) = player.Walk.Position(time);
                double Away(Spot s) => double.Hypot(s.X - px, s.Y - py);
                if (state.Walk is { } walk)
                {
                    if (time > state.Until) state.Walk = null;
                    else if (Away(walk) <= Reached) { state.Walk = null; state.Seen.Add(walk.Id); (fired ??= []).Add(walk.Trigger); }
                }
                if (state.List <= 0) { state.List = ListSeconds; List(player, state); }
                foreach (Spot spot in state.Spots)
                {
                    if (state.Seen.Contains(spot.Id) || Away(spot) > NearOf(spot.Trigger)) continue;
                    (fired ??= []).Add(spot.Trigger);
                    state.Seen.Add(spot.Id); state.Done.Add(spot);
                    Spread(state);
                }
                if (!state.TrialSeen && TrialRuns(player, state)) { state.TrialSeen = true; (fired ??= []).Add(Trigger.Ultimatum); }
            }
            if (fired is not null) foreach (Trigger t in fired) onTrigger(player, t);
        });
        return Task.CompletedTask;
    }

    static double NearOf(Trigger trigger) => Approached.Values.First(a => a.Trigger == trigger).Near;
    static double TogetherOf(Trigger trigger) => Approached.Values.First(a => a.Trigger == trigger).Together;

    /// <summary>The area's objects that start something when the player comes near.</summary>
    static void List(Player player, State state)
    {
        state.Spots.Clear();
        foreach ((uint id, uint type, byte[] blob) in player.Area.Objects.SnapshotCreates())
            if (Approached.TryGetValue(type, out var kind) && PlaceOf(blob) is { } at) state.Spots.Add(new(id, kind.Trigger, at.X, at.Y));
        // The Delirium mirror is a scene object, sent to each player on entry.
        foreach ((uint id, string type, QuestObject mirror) in player.Instance.World.SceneObjects.Values.ToArray())
            if (type == Mirror && state.Spots.All(s => s.Id != id)) state.Spots.Add(new(id, Trigger.Delirium, mirror.GridX, mirror.GridY));
        Spread(state);
    }

    /// <summary>Everything that belongs to an encounter which has counted already counts with it: the cracks of one Abyss, the plots of one grove.</summary>
    static void Spread(State state)
    {
        for (bool more = state.Done.Count > 0; more;)
        {
            more = false;
            foreach (Spot spot in state.Spots)
            {
                double together = TogetherOf(spot.Trigger);
                if (together <= 0 || state.Seen.Contains(spot.Id)
                    || !state.Done.Any(d => d.Trigger == spot.Trigger && double.Hypot(d.X - spot.X, d.Y - spot.Y) <= together)) continue;
                state.Seen.Add(spot.Id); state.Done.Add(spot);
                more = true;
            }
        }
    }

    /// <summary>The place in an object's create: Positioned comes first unless script variables precede it.</summary>
    static (int X, int Y)? PlaceOf(byte[] blob) => blob.Length < 10 || blob[1] != 0 ? null
        : (BinaryPrimitives.ReadInt32LittleEndian(blob.AsSpan(2)), BinaryPrimitives.ReadInt32LittleEndian(blob.AsSpan(6)));

    /// <summary>The Trialmaster's rounds start with an answer in his window, which the Ultimatum module takes, so its own record of the trial tells.</summary>
    static bool TrialRuns(Player player, State state)
    {
        if (!player.Instance.ContentState.TryGetValue(TrialKey, out string? json) || ReferenceEquals(json, state.Trial)) return false;
        state.Trial = json;
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("Run", out JsonElement run) && run.ValueKind == JsonValueKind.Object
            && run.TryGetProperty("Stage", out JsonElement stage) && stage.ValueKind == JsonValueKind.Number && stage.GetInt32() is >= TrialStarted and <= TrialStarted + 1;
    }

    /// <summary>Every strongbox of the client's Chests table (the object types lack some, such as the scarab one), without the campaign's gate that is filed among them.</summary>
    HashSet<uint> Strongboxes() => _strongboxes ??= [.. ClientTables.TableOrEmpty("Chests").Select(r => r.Text("Id") ?? "")
        .Where(t => t.StartsWith("Metadata/Chests/StrongBoxes/", StringComparison.Ordinal) && !t.EndsWith("/ChemistGrainGate", StringComparison.Ordinal)).Select(Hash)];

    /// <summary>An error here must never reach the game's own work with the click or the frame.</summary>
    void Safely(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            if (_failed) return;
            _failed = true;
            log($"mechanic watch: {ex}");
        }
    }
}
