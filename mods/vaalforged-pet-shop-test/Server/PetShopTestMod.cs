using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>
/// Server half of the Pet Shop test: it hears which pets are equipped in the My Pets window. They have no model in the world.
/// The bonuses of the Withering Drake (DrakeEffects, DrakeDespair) and of the Thornbound Bride (BrideEffects) work; no other pet gives one yet. The choice is kept until the server
/// stops; only the plans of the drop pets are saved (PlanFile), and MechanicWatch tells the client when one of their triggers happens. The
/// pets, levels and points are what the client says, because this test has no owned pets.
/// </summary>
public sealed class PetShopTestMod : IMod, IDisposable
{
    sealed record Choice(DrakePower? Drake, int Bride);

    readonly List<IDisposable> _handles = [];
    readonly ConditionalWeakTable<Player, object> _players = new(); // those whose stats are built anew when the mod is unloaded
    readonly ConcurrentDictionary<string, Choice> _worn = new(); // by character, so that a new area does not wait for the client
    IModContext _mod = null!;
    PetBridge _bridge = null!;
    SealBoard _seals = null!;
    PlanFile _plans = null!;
    Reliquary _reliquary = null!;
    SealShop _shop = null!;
    UpgradeDesk _upgrades = null!;
    volatile bool _closed;

    public void Load(IModContext mod)
    {
        _mod = mod;
        string owner = mod.Manifest.Id;
        _plans = new PlanFile(Path.Combine("data", "mods", owner), mod.Log);
        _bridge = new PetBridge(OnWornAsync, OnAskAsync, (player, plans) => _plans.Save(Key(player), plans),
            (player, wish) => Here(player) ? _seals.AnswerAsync(player, wish) : Task.CompletedTask,
            (player, wish) => _reliquary.Desk.AnswerAsync(player, wish), (player, wish) => _shop.AnswerAsync(player, wish), (player, wish) => _upgrades.AnswerAsync(player, wish), mod.Log);
        _handles.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(owner, _bridge.HandleAsync));

        _handles.AddRange(SealItems.Register(owner, mod.Lifetime));
        _seals = new SealBoard(Key, RefreshAsync, (player, seals) => Here(player) ? _bridge.TellAsync(player, seals) : Task.CompletedTask, line => mod.Log($"[{owner}] {line}"));
        _handles.AddRange(_seals.Hooks(owner));
        _handles.AddRange(new SealEffects(_seals.StatsOf).Hooks(owner)); // after the board: it reads what the Seals give
        var world = mod.Settings<WorldSettings>();
        _reliquary = new Reliquary(Key, Here, (player, state) => _bridge.TellAsync(player, state), line => mod.Log($"[{owner}] {line}")) { OwnObject = world.OwnReliquary, Always = world.AlwaysReliquary, MapChance = world.MapChance, BrideOf = BrideOf };
        RewardSettings settings = mod.Settings<RewardSettings>();
        var tables = new ConcurrentDictionary<(string League, bool OnlyCoin, bool OnlyCards, double CardShare), RewardTable>(); // a league may have other items than the next, and the upgrades other chances
        _reliquary.Desk = new CubeDesk(player => _reliquary.RulesOf(player) is var rules ? tables.GetOrAdd((player.Character.League ?? "", rules.OnlyCoin, rules.OnlyCards, rules.CardShare), key => RewardTable.Build(RewardRows.All, settings, row => RewardItems.Known(player, row), line => mod.Log($"[{owner}] {line}"), key.OnlyCoin, row => Game.ItemsFor(player).ById(row.Id)?.MaxStack ?? 0, key.OnlyCards, key.CardShare)) : null!,
            _reliquary.RulesOf,
            _reliquary.CubeOf, Key, Here, (player, state) => _bridge.TellAsync(player, state), player => _bridge.TellAsync(player, new CubeShut()), player => _reliquary.ShowAsync(player), line => mod.Log($"[{owner}] {line}")) { BrideOf = BrideOf };
        _shop = new SealShop(mod.Settings<ShopSettings>(), Key, Here, (player, state) => _bridge.TellAsync(player, state), player => _bridge.TellAsync(player, new ShopShut()), line => mod.Log($"[{owner}] {line}"));
        _upgrades = new UpgradeDesk(Key, Here, _shop.Barred, (player, state) => _bridge.TellAsync(player, state), player => _bridge.TellAsync(player, new ShopShut()), line => mod.Log($"[{owner}] {line}"));
        _reliquary.Trade = player => _shop.OpenAsync(player, null);
        _handles.AddRange(_shop.Hooks(owner));
        _handles.AddRange(_reliquary.Hooks(owner));
        _handles.Add(GameEvents.Drops.Add(owner, roll => BrideEffects.OnDrops(roll, BrideOf(roll.Player))));
        _handles.Add(GameEvents.PlayerDied.Add(owner, (player, _) => Here(player) ? _bridge.TellAsync(player, new CubeShut()) : Task.CompletedTask)); // its window must not lie over the choice where to resurrect
        var effects = new DrakeEffects(PowerOf, _seals.Covers);
        _handles.Add(GameEvents.PlayerStatSources.Add(owner, effects.AddStats));
        _handles.Add(GameHooks.SkillStats.Add(owner, (player, _, effect, _, _, _, _, own) => effects.AddSkillStats(player, effect, own)));
        _handles.Add(GameEvents.AreaTick.Add(owner, GameEvents.Always(effects.Tick)));
        var watch = new MechanicWatch(OnTrigger, mod.Log);
        _handles.Add(GameEvents.AreaTick.Add(owner, GameEvents.Always(watch.Tick)));
        _handles.Add(GameEvents.Packet(InstanceTransfer.UseSkillOnObjectId).Add(owner, watch.OnUseOnObject));
        _handles.Add(GameEvents.Packet(InstanceProtocol.LockstepUseOnObjectId).Add(owner, watch.OnLockstepUseOnObject));
        var despair = new DrakeDespair(PowerOf, Key, mod.Log);
        _handles.Add(GameEvents.GrantedSkills.Add(owner, despair.Skills));
        _handles.Add(GameEvents.SkillBarBuilding.Add(owner, despair.OnBar));
        _handles.Add(GameEvents.Packet(InstanceProtocol.BindSkillId).Add(owner, despair.OnBindAsync));
        _handles.Add(GameEvents.Packet(InstanceProtocol.UseSkillAtLocationId).Add(owner, despair.OnUseAtLocation));
        _handles.Add(GameEvents.Packet(InstanceTransfer.UseSkillOnObjectId).Add(owner, despair.OnUseOnObject));
        _handles.Add(GameEvents.Packet(InstanceProtocol.LockstepUseOnObjectId).Add(owner, despair.OnLockstepUseOnObject));
        mod.Log($"[{owner}] loaded (window test; the bonuses of the Withering Drake and the Thornbound Bride work).");
    }

    public void Dispose()
    {
        _closed = true;
        _reliquary?.Desk?.FallAll();
        foreach (IDisposable handle in _handles) handle.Dispose();
        _handles.Clear();
        foreach ((Player player, _) in _players)
            if (PowerOf(player) is not null && !player.Closed && !player.LeavingArea) _ = RefreshAsync(player, "mod unloaded"); // the hooks are gone, so without the bonuses
    }

    static string Key(Player player) => string.Join('|', player.Character.Account, player.Character.League, Program.CharacterName(player));

    bool Here(Player player) => !_closed && !player.Closed && !player.LeavingArea && player.Connection.PlayerSent;

    DrakePower? PowerOf(Player player) => _worn.IsEmpty ? null : _worn.GetValueOrDefault(Key(player))?.Drake;

    /// <summary>The level of the Thornbound Bride the player wears, 0 without it.</summary>
    int BrideOf(Player player) => _worn.IsEmpty ? 0 : _worn.GetValueOrDefault(Key(player))?.Bride ?? 0;

    async Task OnWornAsync(Player player, PetsWorn worn)
    {
        DrakePower? before = PowerOf(player), drake = DrakePower.Of(worn);
        _players.GetValue(player, _ => new());
        _worn[Key(player)] = new(drake, BrideEffects.LevelOf(worn));
        if (_seals.SetWorn(player, worn) | before != drake) await RefreshAsync(player, "pets");
        if (Here(player)) await _bridge.TellAsync(player, new PetBuffs(drake is { Withering: true } ? drake.Level : 0));
    }

    /// <summary>The client entered an area: its character's plans, then the area's own trigger, so that the plans are there when it arrives.</summary>
    async Task OnAskAsync(Player player)
    {
        if (!Here(player)) return;
        await _bridge.TellAsync(player, _plans.Load(Key(player)));
        if (MechanicWatch.OfArea(player.Layout.Id) is { } trigger) OnTrigger(player, trigger);
        await _reliquary.ArrivedAsync(player);
    }

    void OnTrigger(Player player, Trigger trigger)
    {
        if (!Here(player)) return;
        _mod.Log($"[{_mod.Manifest.Id}] {Program.CharacterName(player)}: trigger {trigger} in {player.Layout.Id}.");
        _ = _bridge.TellAsync(player, trigger);
    }

    /// <summary>Builds the character's stats, pools and skills again and shows them to the client.</summary>
    async Task RefreshAsync(Player player, string why)
    {
        try
        {
            Game.MarkPlayerStats(player, PlayerStatStep.Sources);
            player.Pools = Game.PoolsFor(player, player.Pools.Level);
            player.ApplyMovementSpeed();
            player.PlayerSkillsCache = null; // each skill keeps its own stats, the more Chaos Damage among them
            await Game.SendCharacterStats(player, PlayerStatChange.Sources);
        }
        catch (Exception ex) { _mod.Log($"[{_mod.Manifest.Id}] stats ({why}): {ex}"); }
    }
}
