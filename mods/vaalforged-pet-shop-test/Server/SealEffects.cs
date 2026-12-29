using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>The three modifiers of the Seals whose stat LocalExile reads from worn items only, before a mod's own stats are added. What they say is
/// done here with LocalExile's own Elusive, Onslaught and Tailwind.</summary>
sealed class SealEffects(Func<Player, IReadOnlyDictionary<uint, int>> statsOf) : IDisposable
{
    const int TailwindSpeed = -8; // LocalExile's own Tailwind: 8% increased action speed
    static readonly IReadOnlyDictionary<uint, int> Onslaught = new Dictionary<uint, int> { [Stat.BaseShouldHaveOnslaughtFromStat] = 1 };

    readonly object _onslaughtOwner = new();
    readonly ConditionalWeakTable<GameArea, ConcurrentDictionary<EntityId, bool>> _onslaughts = new(); // where it lies, to take it off when the mod unloads

    internal IEnumerable<IDisposable> Hooks(string owner)
    {
        yield return GameEvents.PlayerStatSources.Add(owner, AddTailwind);
        yield return GameEvents.Combat.Add(owner, OnCombat);
        yield return GameEvents.AreaTick.Add(owner, GameEvents.Always(Tick));
        yield return this;
    }

    public void Dispose()
    {
        foreach (var (area, characters) in _onslaughts)
            foreach (var id in characters.Keys) area.RemoveStatBuff(id, _onslaughtOwner);
    }

    /// <summary>GameEvents.PlayerStatSources. The stats are built again when a Critical Strike becomes recent and when it no longer is.</summary>
    Dictionary<uint, int> AddTailwind(Player player, Dictionary<uint, int> sources)
    {
        if (statsOf(player).GetValueOrDefault(Stat.TailwindIfHaveCritRecently) == 0 || sources.GetValueOrDefault(Stat.HasTailwind) != 0
            || !player.RecentEvents.Happened(StatConditions.Crit, Game.AreaTime(player))) return sources;
        sources[Stat.HasTailwind] = 1;
        sources[Stat.ShouldHaveTailwindFromStat] = 1; // shows the buff
        sources[Stat.ActionSpeedMinusPct] = sources.GetValueOrDefault(Stat.ActionSpeedMinusPct) + TailwindSpeed;
        return sources;
    }

    /// <summary>GameEvents.Combat: a Critical Strike of the character itself may give Elusive, unless it already has it.</summary>
    void OnCombat(Player player, CombatEvent e)
    {
        if (e is not HitLanded { Critical: true, Who: CombatActors.Self } hit || player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        int chance = statsOf(player).GetValueOrDefault(Stat.GainElusiveOnCritPctChance);
        if (chance <= 0) return;
        double now = Game.AreaTime(player);
        if (Game.ElusiveOf(player).Effect(now) > 0 || Game.AreaRng(player).Next(100) >= chance) return;
        var stats = hit.PlayerStats ?? Game.CharacterPlayerStats(player);
        double effect = 100 + stats.GetValueOrDefault(Stat.ElusiveEffectPlusPct) + stats.GetValueOrDefault(Stat.ElusiveEffectOnSelfPlusPct) + stats.GetValueOrDefault(Stat.BuffEffectOnSelfPlusPct);
        double fade = 20 * Math.Max(.01, 1 + stats.GetValueOrDefault(Stat.ElusiveLossRatePlusPct) / 100d);
        // "From a use" is LocalExile's name for an Elusive that no worn item is the source of: it runs out by itself.
        Game.RestoreElusive(player, new("", 0, Math.Max(0, effect), fade, Math.Max(0, stats.GetValueOrDefault(Stat.ElusiveMinimumEffectPct)), 0) { FromVaalUse = true }, now);
        player.ElusiveUntil = now + Game.ElusiveOf(player).Remaining(now);
        Game.MarkPlayerStats(player, PlayerStatStep.Sources);
        Game.ElusivePresentation(player);
    }

    /// <summary>GameEvents.AreaTick: Onslaught lies on the character as long as its Mana is not low.</summary>
    Task Tick(Player player, double seconds)
    {
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;
        bool wanted = statsOf(player).GetValueOrDefault(Stat.GainOnslaughtWhileNotOnLowMana) != 0 && player.PlayerLife > 0
            && (player.Pools.Mana == 0 || (long)player.PlayerMana * 2 > player.Pools.Mana);
        var id = new EntityId(player.Id);
        if (wanted == player.Area.StatBuff(id, _onslaughtOwner) is not null) return Task.CompletedTask;
        var here = _onslaughts.GetOrCreateValue(player.Area);
        if (wanted) { here[id] = true; player.Area.SetStatBuff(id, _onslaughtOwner, Onslaught); }
        else { here.TryRemove(id, out _); player.Area.RemoveStatBuff(id, _onslaughtOwner); }
        return Task.CompletedTask;
    }
}
