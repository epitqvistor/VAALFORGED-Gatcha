using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// The Hollow Reliquary, first test: its own monsters all over a map, marked green on the minimap. Only they give Hollow Shards, which
/// are counted for the character; when the map is completed the Reliquary appears near its boss. The monsters and the object are the game's
/// own ones for now. What the Reliquary gives is CubeDesk's.
/// </summary>
internal sealed class Reliquary(Func<Player, string> keyOf, Func<Player, bool> here, Func<Player, HollowState, Task> tell, Action<string> log)
{
    /// <summary>The Reliquary itself (tools/make_reliquary.py), and the stock object that stands in for it when the setting ownReliquary is off.</summary>
    internal const string Own = "Metadata/MiscellaneousObjects/Mods/vaalforged-pet-shop-test/HollowReliquary", Stock = "Metadata/MapDevices/PuzzleCubeMapDevice/PuzzleCubeMapDeviceButtonMagma";
    internal const string Common = "Metadata/Monsters/LeagueDelve/ProtoVaalWarrior", Magic = "Metadata/Monsters/LeagueDelve/ProtoVaalWarriorElite",
        Rare = "Metadata/Monsters/RockGolem/RockGolemDelveMagma";
    internal const int Monsters = 60, Apart = 30, DrawCost = 8;
    /// <summary>Cells from which they notice a player, and to which they follow one. The stock Stoneskins notice at 20 cells only, so
    /// that they stand still until they are walked into.</summary>
    internal const int Notice = 70, Follow = 135;
    /// <summary>How far from its own place a monster that has not noticed anyone strolls, in cells.</summary>
    internal const int Stroll = 45;
    /// <summary>MinimapIcons row + 1: the small, medium and large green diamond of the loot filters (LootFilter…GreenDiamond).</summary>
    const int SmallMark = 70, MediumMark = 69, LargeMark = 68;
    const string SaveKey = "vaalforged-pet-shop-test.hollow-shards";
    const string Usage = "/hollow | start | cube | skull | omen | times <1-3> | give <1-200> | reset | shop | points <0-40> | tree <upgrade> | reborn <0-6> | gathered <0-10000>";

    /// <summary>The mechanic in one instance. What must outlive a reload of the mod is in <paramref name="kept"/>.</summary>
    sealed class Run(ConcurrentDictionary<string, object> kept)
    {
        internal readonly HashSet<uint> Alive = (HashSet<uint>)kept.GetOrAdd("alive", _ => new HashSet<uint>());
        internal readonly HashSet<string> Characters = (HashSet<string>)kept.GetOrAdd("characters", _ => new HashSet<string>());
        internal readonly SemaphoreSlim Gate = new(1, 1);
        /// <summary>Who has the shards of the living Hollowed already (Come to Hand): their later deaths give that character none.</summary>
        internal readonly HashSet<string> Handed = (HashSet<string>)kept.GetOrAdd("handed", _ => new HashSet<string>());
        internal int Placed { get => Get("placed", 0); set => kept["placed"] = value; }
        internal readonly Dictionary<uint, double> Rests = [];   // until when a strolling monster stands
        internal double NextStroll;
        /// <summary>Where the last unique monster fell.</summary>
        internal (int X, int Y)? Boss { get => kept.TryGetValue("boss", out object? at) ? ((int, int))at : null; set { if (value is { } at) kept["boss"] = at; } }
        internal bool Completed { get => Get("completed", false); set => kept["completed"] = value; }
        internal uint Cube { get => Get("cube", 0u); set => kept["cube"] = value; }
        internal (int X, int Y) CubeAt { get => Get("cubeAt", (0, 0)); set => kept["cubeAt"] = value; }
        /// <summary>How many Hollowed were slain, how many of those called another, and whether the last one has fallen.</summary>
        internal int Slain { get => Get("slain", 0); set => kept["slain"] = value; }
        internal int Called { get => Get("called", 0); set => kept["called"] = value; }
        internal bool LastFell { get => Get("lastFell", false); set => kept["lastFell"] = value; }
        internal string Kind { get => (string)kept.GetOrAdd("kind", ""); set => kept["kind"] = value; }
        /// <summary>This Reliquary, for what a character saves about it.</summary>
        internal string Key { get => (string)kept.GetOrAdd("key", _ => Guid.NewGuid().ToString("N")); set => kept["key"] = value; }

        T Get<T>(string name, T without) where T : struct => kept.TryGetValue(name, out object? value) ? (T)value : without;
    }

    readonly ConditionalWeakTable<InstanceState, Run> _runs = new();
    /// <summary>What the runs keep, by instance. A reloaded mod starts anew, but the map with its Reliquary and what lies in it is still open; so
    /// this stays with the process. It holds types of .NET and LocalExile only, nothing of this assembly, which can therefore be unloaded.</summary>
    static readonly ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>> Kept = Shared();

    static ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>> Shared()
    {
        const string name = "vaalforged-pet-shop-test.reliquaries";
        if (AppContext.GetData(name) is ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>> found) return found;
        ConditionalWeakTable<InstanceState, ConcurrentDictionary<string, object>> made = new();
        AppContext.SetData(name, made);
        return made;
    }

    /// <summary>Milliseconds from the completed map to the Reliquary: the boss falls first.</summary>
    internal int Pause = 1500;
    internal CubeDesk Desk = null!;
    /// <summary>The level of a player's Thornbound Bride, which finds more shards.</summary>
    internal Func<Player, int> BrideOf = _ => 0;
    internal bool OwnObject = true;
    /// <summary>Whether the mechanic is in every map, and its chance if it is not.</summary>
    internal bool Always;
    internal double MapChance = .25;

    /// <summary>What the opener's own atlas tree (The Eight Roads of vaalforged-map-device) gives this map: more chance for the mechanic, more shards, more Hollowed. That mod writes it
    /// on the map as "chance;shards;hollowed" in per cent; without the note, or with one that cannot be read, nothing changes.</summary>
    internal readonly record struct RoadGift(double Chance, double Shards, double Hollowed)
    {
        internal const string Note = "vaalforged-map-device/hollow";
        internal static readonly RoadGift None = new(0, 1, 1);
        internal static RoadGift Read(string? note)
        {
            if (note?.Split(';') is not { Length: 3 } parts) return None;
            int[] n = new int[3];
            for (int i = 0; i < 3; i++) if (!int.TryParse(parts[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n[i]) || n[i] is < -90 or > 1000) return None;
            return new(n[0] / 100.0, 1 + n[1] / 100.0, 1 + n[2] / 100.0);
        }
        internal static RoadGift Of(Player player) => Read(Game.MapRunOf(player)?.ContentData?.GetValueOrDefault(Note));
    }

    /// <summary>The rest of what that tree does here, written beside the first note: more chance for each map without the mechanic and at most how much, whether the last Hollowed drops
    /// twice, how many slain call another and how many times in a map, more Toughness and more Damage of the Hollowed.</summary>
    internal readonly record struct RoadPact(int Wait, int WaitMost, bool Last, int Call, int CallMost, int Tough, int Might)
    {
        internal const string Note = "vaalforged-map-device/hollow-more";
        internal static RoadPact Read(string? note)
        {
            if (note?.Split(';') is not { Length: 7 } parts) return default;
            int[] n = new int[7];
            for (int i = 0; i < 7; i++) if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i]) || n[i] > 1000) return default;
            return new(n[0], n[1], n[2] > 0, n[3], n[4], n[5], n[6]);
        }
        internal static RoadPact Of(Player player) => Read(Game.MapRunOf(player)?.ContentData?.GetValueOrDefault(Note));
        /// <summary>More chance after so many maps without the mechanic.</summary>
        internal double Waited(int missed) => Math.Min(WaitMost, (long)Wait * missed) / 100.0;
    }

    /// <summary>For /hollow shop: the trade of the hideout's Reliquary, without one.</summary>
    internal Func<Player, Task> Trade = _ => Task.CompletedTask;

    internal IEnumerable<IDisposable> Hooks(string owner)
    {
        // What the client reads of the type: the parts of its .ot that are not only for the client.
        yield return ObjectTypes.RegisterOverlay(owner, new(Own, ["Positioned", "BaseEvents", "Animated", "InteractionAction"], ObjectSize: 4));
        yield return GameEvents.AreaPopulated.Add(owner, PopulateAsync);
        yield return GameEvents.MonsterSpawnStats.Add(owner, Harder);
        yield return GameEvents.MonsterKilled.Add(owner, KilledAsync);
        yield return GameEvents.AreaTick.Add(owner, GameEvents.Always((player, _) => StrollAsync(player)));
        yield return GameEvents.MapCompleted.Add(owner, CompletedAsync);
        yield return GameEvents.ObjectUse.Add(owner, UseAsync);
        yield return GameEvents.Command(owner, "hollow", Usage, CommandAsync);
    }

    Run? RunOf(Player player)
    {
        if (player.Instance is not { } instance) return null;
        if (_runs.TryGetValue(instance, out Run? run)) return run;
        if (!Kept.TryGetValue(instance, out ConcurrentDictionary<string, object>? kept)) return null;
        var known = new Run(kept); // begun before the mod was reloaded
        if (!_runs.TryAdd(instance, known)) return _runs.TryGetValue(instance, out run) ? run : null;
        if (known is { Completed: true, Cube: 0 }) _ = LaterAsync(player, known);
        return known;
    }

    /// <summary>The Reliquary that stands in the player's area.</summary>
    internal (string Map, (int X, int Y) At, uint Id)? CubeOf(Player player) => RunOf(player) is { Cube: not 0 } run ? (run.Key, run.CubeAt, run.Cube) : null;

    static List<Player> Clients(Player player) => player.Instance is { } instance ? [.. instance.PlayersExcept(player.Id).Prepend(player)] : [player];

    // ---- the shards of a character

    static ISavedData Saved(Player player) => Program.WorldOf(Program.PlayerOf(player)).CharacterData;

    static int Parse(string? text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : 0;

    internal static int ShardsOf(Player player) => Parse(Saved(player).Get(SaveKey));

    static int Change(Player player, Func<int, int> change)
    {
        int now = 0;
        Saved(player).Change(SaveKey, text => (now = Math.Clamp(change(Parse(text)), 0, 9999)).ToString(CultureInfo.InvariantCulture));
        return now;
    }

    /// <summary>Takes the shards of a draw; false, and none taken, when there are not enough.</summary>
    internal static bool Pay(Player player, int cost)
    {
        bool paid = false;
        Change(player, n => (paid = n >= cost) ? n - cost : n);
        return paid;
    }

    /// <summary>The upgrades that count for a player in this map: those it was entered with.</summary>
    static UpgradeRules RulesOf(Player player, Run run) => UpgradeBook.For(player, run.Key);

    /// <summary>The upgrades that count where the player is.</summary>
    internal UpgradeRules RulesOf(Player player) => RunOf(player) is { } run ? RulesOf(player, run) : UpgradeBook.Now(player);

    /// <summary>A character that comes to a new Reliquary brings only so many shards along.</summary>
    void Enter(Player player, Run run)
    {
        bool first;
        lock (run) first = run.Characters.Add(keyOf(player));
        if (!first) return;
        int carried = RulesOf(player, run).Carried;
        if (ShardsOf(player) > carried) Change(player, n => Math.Min(n, carried));
    }

    /// <summary>Gives shards, which count for the points of the upgrades too.</summary>
    async Task GainAsync(Player player, int gain, uint from = 0)
    {
        if (gain <= 0) return;
        Change(player, n => n + gain);
        UpgradeBook.Gather(player, gain);
        await ShowAsync(player, gain, from);
    }

    /// <summary>What the client half shows; without the mechanic in this area, nothing.</summary>
    internal async Task ShowAsync(Player player, int gain = 0, uint from = 0)
    {
        if (!here(player)) return;
        Run? run = RunOf(player);
        if (run is null) { await tell(player, new(0, DrawCost, false, false, 0, 0)); return; }
        Enter(player, run);
        UpgradeRules rules = RulesOf(player, run);
        int free = rules.FirstFree > 0 ? Math.Max(0, rules.FirstFree - CubeDesk.Drawn(player, run.Key)) : 0;
        await tell(player, new(ShardsOf(player), rules.Cost, true, run.Cube != 0 && !CubeDesk.Ended(player, run.Key), gain, from, free));
    }

    /// <summary>The client entered an area. The Reliquary that nobody was there to see appear appears now.</summary>
    internal async Task ArrivedAsync(Player player)
    {
        await ShowAsync(player);
        if (RunOf(player) is { Completed: true, Cube: 0 } run) await AppearAsync(player, run);
    }

    // ---- the monsters

    async Task PopulateAsync(AreaPopulated area)
    {
        Player player = area.Player;
        if (!ServerLevels.IsMapArea(player.Layout.Id) || !Game.AllowsRandomLeagueEncounters(player) || RunOf(player) is not null) return;
        UpgradeSave save = UpgradeBook.Of(player);
        bool lands = Lands(area, UpgradeBook.Now(player), save.Missed);
        int missed = lands ? 0 : save.Missed + 1;
        if (missed != save.Missed) UpgradeBook.Change(player, s => s with { Missed = missed });
        if (lands) await StartAsync(area);
    }

    /// <summary>Whether this map has the mechanic, by the upgrades of the player who opened it and how many maps before had none.</summary>
    internal bool Lands(AreaPopulated area, UpgradeRules opener, int missed) => Always || new Random(area.Seed ^ 0x446f6f72).NextDouble() < opener.ChanceOfMap(MapChance, missed) + RoadGift.Of(area.Player).Chance + RoadPact.Of(area.Player).Waited(missed);

    async Task<bool> StartAsync(AreaPopulated area)
    {
        Player player = area.Player;
        if (player.Instance is not { } instance || player.Layout.Walkable is null || RunOf(player) is not null) return false;
        if (new[] { Common, Magic, Rare }.Any(kind => Game.Monsters.Find(kind) is not { Supported: true })) { log("Hollow Reliquary: its monsters are not in this game version."); return false; }
        ConcurrentDictionary<string, object> kept = new();
        var run = new Run(kept);
        if (!_runs.TryAdd(instance, run)) return false;
        Kept.AddOrUpdate(instance, kept);
        var rng = new Random(area.Seed ^ 0x486f6c6c);
        List<(int X, int Y)> taken = [];
        int monsters = UpgradeRules.Round(Monsters * UpgradeBook.Now(player).Hollowed * RoadGift.Of(player).Hollowed, rng);
        for (int i = 0; i < monsters; i++)
        {
            // Anywhere in the map, among its own monsters too; only not on top of each other.
            if (AreaPopulation.EncounterSpot(area, taken, rng, Apart) is not { } at) break;
            taken.Add(at);
            await SpawnAsync(player, run, area.Level, RarityOf(rng), at);
        }
        log($"Hollow Reliquary: {run.Placed} monsters all over {player.Layout.Id}.");
        if (run.Placed == 0) { _runs.Remove(instance); Kept.Remove(instance); return false; }
        foreach (Player client in Clients(player)) await ShowAsync(client);
        return true;
    }

    /// <summary>Each monster's rarity is its own roll.</summary>
    internal static MonsterRarity RarityOf(Random rng) => rng.Next(100) switch { < 8 => MonsterRarity.Rare, < 33 => MonsterRarity.Magic, _ => MonsterRarity.Normal };

    /// <summary>What the Hollowed that is being made now gets from the opener's tree. Extra stats of a spawn are only shown to the client; those that count in a fight are asked for by event.</summary>
    static readonly AsyncLocal<RoadPact> Spawning = new();
    static Dictionary<uint, int>? Harder(Player player, string variety, MonsterRarity rarity)
    {
        RoadPact pact = Spawning.Value;
        if (pact.Tough == 0 && pact.Might == 0) return null;
        Dictionary<uint, int> stats = [];
        if (pact.Tough > 0) stats[Stat.MonsterDifficultyTankinessPlusPct] = pact.Tough;
        if (pact.Might > 0) stats[Stat.MonsterDamagePlusPctFinalFromAzmeriDust] = pact.Might;
        return stats;
    }

    static async Task SpawnAsync(Player player, Run run, byte level, MonsterRarity rarity, (int X, int Y) at)
    {
        (string kind, int mark) = rarity switch { MonsterRarity.Rare => (Rare, LargeMark), MonsterRarity.Magic => (Magic, MediumMark), _ => (Common, SmallMark) };
        if (Game.Monsters.Find(kind) is not { } variety) return;
        Spawning.Value = RoadPact.Of(player); // lasts for this call alone, see Harder
        uint id = await Game.SpawnMonster(player, variety with { MinAgroRange = Notice, AggroRange = Follow }, level, rarity, at.X, at.Y, log: false, alone: false,
            extraStats: [(Stat.MonsterMinimapIcon, mark)], bulk: true);
        if (id == 0) return;
        lock (run) { run.Alive.Add(id); run.Placed++; }
    }

    /// <summary>A few times a second: the monsters that have noticed nobody walk about near their place. Those far from every player stand,
    /// as all of the map's do, because the client does not move them there. LocalExile's own AI does the rest: once one notices a player
    /// it follows and attacks.</summary>
    async Task StrollAsync(Player player)
    {
        if (RunOf(player) is not { } run || !here(player) || player.Paused || player.PlayerLife == 0) return;
        double now = Game.AreaTime(player);
        List<(uint Id, SpawnedMonster Monster, (int X, int Y) To)> walks = [];
        lock (run)
        {
            if (now < run.NextStroll) return;   // one pass for all players of the instance
            run.NextStroll = now + .25;
            foreach (uint id in run.Alive)
            {
                if (!player.Area.Monsters.TryGetValue(id, out SpawnedMonster? m) || !MayStroll(m, now)) continue;
                if (!run.Rests.TryGetValue(id, out double until)) { run.Rests[id] = now + Random.Shared.NextDouble() * 2; continue; }
                if (now < until) continue;
                if (PlaceToStroll(player, m, now, Random.Shared) is { } to) walks.Add((id, m, to));
                run.Rests[id] = now + 2.5 + Random.Shared.NextDouble() * 3.5;
            }
        }
        foreach (var (id, m, to) in walks)
        {
            int action = ++m.ActionGeneration;
            await Game.SendMonsterAction(player, id, m, action, () => MayStroll(m, Game.AreaTime(player)) ? Game.GolemMoveAtGate(player, id, m, to) : null);
        }
    }

    static bool MayStroll(SpawnedMonster m, double now) => !m.Asleep && !m.Aggro && !m.Dead && m.Life > 0 && !m.ReturningHome && !m.Fleeing && !m.WorldHidden
        && now >= m.BusyUntil && now >= m.FlinchUntil && now >= m.Walk.ArrivesAt && !m.Walk.MovementBlocked(now);

    /// <summary>A place 12 to 30 cells away with nothing but open ground on the way, or none this time.</summary>
    static (int X, int Y)? PlaceToStroll(Player player, SpawnedMonster m, double now, Random rng)
    {
        if (player.Layout.Walkable is null) return null;
        int size = Math.Max(0, m.Variety?.ObjectSize ?? 3);
        (int X, int Y) from = m.Walk.Position(now), home = m.SpawnAnchor == default ? from : m.SpawnAnchor;
        for (int i = 0; i < 8; i++)
        {
            double angle = rng.NextDouble() * Math.Tau, far = 12 + rng.NextDouble() * 18;
            (int X, int Y) to = (from.X + (int)Math.Round(Math.Cos(angle) * far), from.Y + (int)Math.Round(Math.Sin(angle) * far));
            if (Math.Pow(to.X - home.X, 2) + Math.Pow(to.Y - home.Y, 2) > Stroll * Stroll) continue;
            if (ClientPathfinder.Line(from, to).All(c => player.Layout.WalkableFor(c.X, c.Y, size) && !player.Barrier.Contains(c))) return to;
        }
        return null;
    }

    /// <summary>Rare monsters give most, Magic ones more often than Normal ones.</summary>
    internal static int Roll(MonsterRarity rarity, Random rng, UpgradeRules rules, double more = 1) => UpgradeRules.Round(more * rules.Shards * rarity switch
    {
        MonsterRarity.Rare => rng.Next(4, 7) + rules.RareMore,
        MonsterRarity.Magic => rules.MagicAlways || rng.Next(100) < 60 ? rng.Next(1, 3) : 0,
        MonsterRarity.Normal => rng.Next(100) < 25 ? 1 : 0,
        _ => 0,
    }, rng);

    async Task KilledAsync(MonsterKill kill)
    {
        if (RunOf(kill.Player) is not { } run) return;
        bool ours, calls = false, last = false;
        RoadPact pact = RoadPact.Of(kill.Player);
        lock (run)
        {
            // The event comes once for each player who shares the kill; the first one counts, for everyone.
            ours = run.Alive.Remove(kill.Monster.ObjectId);
            run.Rests.Remove(kill.Monster.ObjectId);
            // The map's completion may be told before its boss's death, so the last one counts until the Reliquary stands.
            if (!ours && kill.Monster.Rarity == MonsterRarity.Unique && run.Cube == 0) run.Boss = (kill.Monster.X, kill.Monster.Y);
            if (ours)
            {
                run.Slain++;
                if (calls = pact.Call > 0 && run.Called < pact.CallMost && run.Slain % pact.Call == 0) run.Called++;
                if (last = pact.Last && !calls && run.Alive.Count == 0 && !run.LastFell) run.LastFell = true;
            }
        }
        if (!ours) return;
        foreach (Player player in Clients(kill.Player)) // each by their own upgrades and luck
        {
            Enter(player, run);
            lock (run) if (run.Handed.Contains(keyOf(player))) continue;
            if (Roll(kill.Monster.Rarity, Random.Shared, RulesOf(player, run), RoadGift.Of(kill.Player).Shards * (last ? 2 : 1)) is > 0 and int gain)
                await GainAsync(player, BrideEffects.MoreShards(gain, BrideOf(player), Random.Shared), kill.Monster.ObjectId);
        }
        if (calls && Program.WorldOf(Program.PlayerOf(kill.Player)).FindOpenSpot((kill.Monster.X, kill.Monster.Y), minRadius: 12, maxRadius: 30) is { } near)
            await SpawnAsync(kill.Player, run, (byte)Math.Clamp((int)kill.Monster.Level, 1, 100), RarityOf(Random.Shared), near);
    }

    /// <summary>Come to Hand: the map is completed, and a part of what the living Hollowed hold comes to whoever has the upgrade.</summary>
    async Task HandAsync(Player player, Run run)
    {
        MonsterRarity[] living;
        lock (run) living = [.. run.Alive.Select(id => player.Area.Monsters.GetValueOrDefault(id)).OfType<SpawnedMonster>().Where(m => !m.Dead).Select(m => m.Rarity)];
        foreach (Player client in Clients(player))
        {
            Enter(client, run);
            UpgradeRules rules = RulesOf(client, run);
            if (rules.AtHand <= 0) continue;
            lock (run) if (!run.Handed.Add(keyOf(client))) continue;
            int held = living.Sum(rarity => Roll(rarity, Random.Shared, rules));
            await GainAsync(client, UpgradeRules.Round(held * rules.AtHand, Random.Shared));
        }
    }

    // ---- the Reliquary

    async Task CompletedAsync(Player player)
    {
        if (RunOf(player) is not { } run) return;
        lock (run)
        {
            if (run.Completed) return; // told once for each player
            run.Completed = true;
        }
        _ = LaterAsync(player, run); // the rest of the map's completion does not wait for it
        try { await HandAsync(player, run); }
        catch (Exception ex) { log($"Hollow Reliquary: {ex}"); }
    }

    async Task LaterAsync(Player player, Run run)
    {
        await Task.Delay(Pause);
        if (Clients(player).FirstOrDefault(p => here(p) && RunOf(p) == run) is { } witness) await AppearAsync(witness, run);
    }

    /// <summary>The spark of its entrance comes from the model's +x: turned so, it flies from where the boss fell.</summary>
    static float Toward((int X, int Y) at, (int X, int Y) boss) => at == boss ? 0 : MathF.Atan2(boss.Y - at.Y, boss.X - at.X);

    async Task AppearAsync(Player player, Run run)
    {
        await run.Gate.WaitAsync();
        try
        {
            if (run.Cube != 0 || !here(player) || RunOf(player) != run) return;
            IPlayerWorld world = Program.WorldOf(Program.PlayerOf(player));
            (int X, int Y) near = run.Boss ?? player.Walk.Position(Game.AreaTime(player));
            (int X, int Y) at = world.FindOpenSpot(near, minRadius: 10, maxRadius: 24) ?? near;
            string kind = OwnObject ? Own : Stock;
            if (await world.SpawnWorldObjectAsync(kind, at.X, at.Y, new(Rotation: OwnObject ? Toward(at, near) : 0)) is not { } id) { log($"Hollow Reliquary: {kind} could not be placed."); return; }
            (run.CubeAt, run.Cube, run.Kind) = (at, id, kind);
            log($"Hollow Reliquary: appeared at {at} in {player.Layout.Id}, {(run.Boss is { } boss ? $"the boss fell at {boss}" : "beside the player")}.");
        }
        catch (Exception ex) { log($"Hollow Reliquary: {ex}"); return; }
        finally { run.Gate.Release(); }
        foreach (Player client in Clients(player)) await ShowAsync(client);
    }

    async Task<bool> UseAsync(Player player, InstanceTransfer.UseSkillOnObject use, double at)
    {
        if (RunOf(player) is not { } run || run.Cube == 0 || use.TargetId != run.Cube) return false;
        if (player.PlayerLife == 0) return true;
        int reach = Math.Max(3, player.StationaryInteractionSize(run.Cube));
        if (!await Program.WorldOf(Program.PlayerOf(player)).WalkUpTo(run.CubeAt.X, run.CubeAt.Y, reach, at) || !here(player)) return true;
        int before = ShardsOf(player);
        log($"Hollow Reliquary: {keyOf(player).Split('|')[^1]} used it with {before} shards.");
        if (!await Desk.OpenAsync(player))
            await Program.PlayerOf(player).Tell(before - ShardsOf(player) is > 0 and var lost ? $"The Reliquary is empty. It took your {lost} Hollow Shard{(lost == 1 ? "" : "s")}." : "The Reliquary is empty.");
        return true;
    }

    // ---- /hollow, for the test

    async Task CommandAsync(Player player, string[] args)
    {
        IPlayer to = Program.PlayerOf(player);
        Run? run = RunOf(player);
        switch (args.Length > 0 ? args[0].ToLowerInvariant() : "")
        {
            case "":
                int alive = 0;
                if (run is not null) lock (run) alive = run.Alive.Count;
                await to.Tell($"Hollow Shards: {ShardsOf(player)}. " + (run is null ? "The mechanic is not in this area." : $"Monsters left: {alive} of {run.Placed}. The Reliquary {(run.Cube != 0 ? "is here." : "waits for the boss.")}"));
                break;
            case "start" when run is not null: await to.Tell("The mechanic is in this area already."); break;
            case "start":
                if (!Game.AllowsRandomLeagueEncounters(player)) { await to.Tell("Not here: go to a map or to an area with monsters."); break; }
                double now = Game.AreaTime(player);
                bool started = await StartAsync(new(player, (byte)Math.Clamp((int)ServerLevels.AreaLevel(player.Layout.Id), 1, 100), Random.Shared.Next(), [.. player.Area.Monsters.Values.Select(m => m.Walk.Position(now))]));
                await to.Tell(started ? "The Hollowed are here." : "No place was found for them.");
                break;
            case "cube" when run is null: await to.Tell("The mechanic is not in this area."); break;
            case "cube":
                lock (run) { run.Completed = true; run.Key = Guid.NewGuid().ToString("N"); if (run.Cube == 0) run.Boss = player.Walk.Position(Game.AreaTime(player)); }
                if (run.Cube == 0) await AppearAsync(player, run); else await ShowAsync(player);
                break;
            case "skull": await to.Tell(await Desk.SignAsync(player, CubeGame.Skull) ? "The Red Skull is among the offers." : "Open the Reliquary first."); break;
            case "omen": await to.Tell(await Desk.SignAsync(player, CubeGame.Omen) ? "The Hollow Omen is among the offers." : "Open the Reliquary first."); break;
            case "times" when args.Length == 2 && Parse(args[1]) is >= 1 and <= 3 and int times: await to.Tell(await Desk.TimesAsync(player, times) ? $"Its rewards are multiplied by {times}. Open it again." : "Open the Reliquary first."); break;
            case "give" when args.Length == 2 && Parse(args[1]) is >= 1 and <= 200 and int more: await GainAsync(player, more); break;
            case "shop": await Trade(player); break;
            case "reset": Change(player, _ => 0); await ShowAsync(player); break;
            case "points" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int points) && points <= Upgrades.MostPoints:
                UpgradeBook.Change(player, s => s with { Total = points * Upgrades.ShardsEach });
                await to.Tell($"Upgrade points: {points}."); break;
            case "reborn" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int reborn) && reborn <= Upgrades.MostReborn:
                UpgradeBook.Change(player, s => s with { Reborn = reborn });
                await to.Tell($"Hollow Points: {reborn}."); break;
            case "gathered" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int gathered) && gathered <= Upgrades.RebirthShards:
                UpgradeBook.Change(player, s => s with { Gathered = gathered });
                await to.Tell($"Hollow Shards gathered for a rebirth: {gathered}."); break;
            case "tree" when args.Length > 1: await to.Tell(TakeWay(player, string.Join(' ', args[1..]))); break;
            default: await to.Tell(Usage); break;
        }
    }

    /// <summary>For /hollow tree: takes the shortest way to an upgrade and gives the points it lacks.</summary>
    static string TakeWay(Player player, string name)
    {
        int[] named = [.. Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Name.Equals(name, StringComparison.OrdinalIgnoreCase))];
        if (named.Length == 0) return "No such upgrade.";
        if (!named.Any(Upgrades.Open)) return "That upgrade is not built yet.";
        HashSet<int> taken = UpgradeBook.Taken(player);
        if (named.Select(i => Upgrades.WayTo(taken, i)).Where(w => w.Length > 0).MinBy(w => w.Length) is not { } way) return "You have it already.";
        taken.UnionWith(way);
        int beneath = taken.Count(i => Upgrades.All[i].Beneath), above = taken.Count - beneath;
        if (above > Upgrades.MostPoints || beneath > Upgrades.MostReborn) return "Not enough points.";
        UpgradeBook.Change(player, s => s with { Total = Math.Max(s.Total, above * Upgrades.ShardsEach), Reborn = Math.Max(s.Reborn, beneath) });
        string refused = UpgradeBook.Take(player, taken);
        return refused.Length > 0 ? refused : $"{Upgrades.All[way[^1]].Name}: {way.Length} nodes taken. They count from the next map on.";
    }
}
