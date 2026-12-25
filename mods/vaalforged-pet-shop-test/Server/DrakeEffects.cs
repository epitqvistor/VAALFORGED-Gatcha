using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>How strong an equipped Withering Drake is: its level, how many passives of its path are allocated, and its battle slot (0 to 2).</summary>
internal sealed record DrakePower(int Level, int Points, int Place)
{
    /// <summary>The last passive is the main buff, Withering.</summary>
    public bool Withering => Points >= Companions.PathLength;
    public bool Last => Withering && Level >= Companions.MaxLevel;

    /// <summary>The drake of the battle slots, null when it is not equipped.</summary>
    public static DrakePower? Of(PetsWorn worn)
    {
        int slot = Array.IndexOf(worn.Slots, Companions.WitheringDrake, Companions.Slots - Companions.BattleSlots);
        return slot < 0 ? null : new(worn.Levels[slot], worn.Points[slot], slot - (Companions.Slots - Companions.BattleSlots));
    }
}

/// <summary>
/// What the Withering Drake does: its passives are stats of the character, and its main buff adds stacks of Withered, more Chaos Damage
/// and, at the last level, a skill (DrakeDespair). The numbers are those of the window's texts.
/// </summary>
internal sealed class DrakeEffects(Func<Player, DrakePower?> powerOf, Func<Player, int, int, bool> covered)
{
    const int ExtraStacks = 15, ExtraStacksLast = 20, Limit = 15, LimitLast = 20;
    const double ScanSeconds = 0.05, Same = 1e-6;

    /// <summary>The path's passives in the order of the Pact Page; the tenth is the main buff.</summary>
    static readonly (uint Stat, int Value)[][] Passives =
    [
        [(Stat.ChaosDamagePlusPct, 6)],
        [(Stat.ChaosDamagePlusPct, 6)],
        [(Stat.ChaosDamagePlusPct, 10), (Stat.BaseChaosDamageResistancePct, 8)],
        [(Stat.ChaosDamageOverTimePlusPct, 8)],
        [(Stat.ChaosDamageOverTimePlusPct, 8)],
        [(Stat.WitheredOnHitFor2SecondsPctChance, 8), (Stat.SkillEffectDurationPlusPct, 10)],
        [(Stat.BaseChaosDamageResistancePct, 4)],
        [(Stat.BaseChaosDamageResistancePct, 4)],
        [(Stat.BaseLifeLeechFromChaosDamagePermyriad, 30), (Stat.MaximumLifePlusPct, 5)],
    ];

    sealed class Seen { public double[] Ends = []; }

    sealed class State
    {
        public double Wait;
        public readonly ConditionalWeakTable<SpawnedMonster, Seen> Monsters = new();
    }

    readonly ConditionalWeakTable<Player, State> _states = new();

    /// <summary>GameEvents.PlayerStatSources: runs in every build of the character's stats.</summary>
    public Dictionary<uint, int> AddStats(Player player, Dictionary<uint, int> sources)
    {
        if (powerOf(player) is not { } power) return sources;
        void Add(uint stat, int value) => sources[stat] = sources.GetValueOrDefault(stat) + value;
        for (int i = 0; i < Math.Min(power.Points, Passives.Length); i++)
            if (!covered(player, power.Place, i)) // a Seal replaces its passive
                foreach ((uint stat, int value) in Passives[i]) Add(stat, value);
        if (!power.Withering) return sources;
        if (power.Level >= 2) Add(Stat.WitheredEffectPlusPct, power.Level >= 5 ? 10 : 5);
        if (power.Level >= 4) Add(Stat.ReduceEnemyChaosResistancePct, 5);
        return sources;
    }

    /// <summary>
    /// GameHooks.SkillStats: the more Chaos Damage goes to every socketed skill, as Void Manipulation's does, because LocalExile reads that
    /// stat for hits, ailments and damage over time alike; a multiplier on the character would leave out the damage over time of skills.
    /// Minions deal their own damage and get nothing.
    /// </summary>
    public void AddSkillStats(Player player, int effect, Dictionary<uint, int> own)
    {
        if (powerOf(player) is not { Withering: true, Level: >= 3 } power || Game.SkillsFor(player).HasType(effect, "Minion")) return;
        const uint stat = Stat.SupportVoidManipulationChaosDamagePlusPctFinal;
        double more = 1.25 * (power.Last ? 1.10 : 1);
        own[stat] = (int)Math.Round(((1 + own.GetValueOrDefault(stat) / 100d) * more - 1) * 100, MidpointRounding.AwayFromZero);
    }

    /// <summary>GameEvents.AreaTick: finds what the player has withered since the last look and adds the buff's stacks to it.</summary>
    public Task Tick(Player player, double seconds)
    {
        State state = _states.GetOrCreateValue(player);
        state.Wait -= seconds;
        if (state.Wait > 0) return Task.CompletedTask;
        state.Wait = ScanSeconds;
        if (player.Closed || player.LeavingArea || powerOf(player) is not { Withering: true } power) return Task.CompletedTask;
        using (Game.ProjectileMutation(player))
        {
            double now = Game.AreaTime(player);
            foreach (SpawnedMonster monster in player.Area.Monsters.Values)
                if (monster.Withered.Count > 0 && !monster.Dead) Spread(state, player.Id, monster, power, now);
        }
        return Task.CompletedTask;
    }

    /// <summary>LocalExile has no event for an inflicted Withered, so a new one is told by its end: a stack of this player that was not there
    /// before. When every stack moved by the same time, something only made them last longer or shorter.</summary>
    static void Spread(State state, uint player, SpawnedMonster monster, DrakePower power, double now)
    {
        Seen seen = state.Monsters.GetOrCreateValue(monster);
        double[] Ends() => [.. monster.Withered.Where(s => s.Source == player && s.Until > now).Select(s => s.Until).Order()];
        double[] ends = Ends();
        if (Inflicted(seen.Ends, ends))
        {
            var newest = monster.Withered.Where(s => s.Source == player).MaxBy(s => s.Until);
            int limit = power.Last ? LimitLast : Limit;
            for (int i = 0; i < (power.Last ? ExtraStacksLast : ExtraStacks); i++)
            {
                if (monster.Withered.Count >= limit)
                {
                    var first = monster.Withered.MinBy(s => s.Until);
                    if (first.Until >= newest.Until) break; // full of stacks that last as long
                    monster.Withered.Remove(first);
                }
                monster.Withered.Add(newest);
            }
            monster.PresentationChanged?.Invoke();
            ends = Ends();
        }
        seen.Ends = ends;
    }

    internal static bool Inflicted(double[] before, double[] now)
    {
        bool Was(double end) => before.Any(b => Math.Abs(b - end) < Same);
        int fresh = now.Count(end => !Was(end));
        if (fresh == 0) return false;
        if (before.Length == 0 || now.Length < 2 || fresh < now.Length) return true;
        double moved = now[^1] - before[^1];
        return !now.All(end => Was(end - moved));
    }
}
