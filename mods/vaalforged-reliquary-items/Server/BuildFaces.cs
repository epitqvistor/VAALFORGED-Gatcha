using GameServer.Core.Projectiles;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.ReliquaryItems;

/// <summary>
/// The rules of the builds' Faces that no single stat of the game gives. EightFaces asks them from the server's events, always with the
/// Faces that are awake on the wearer.
/// </summary>
internal static class BuildFaces
{
    internal const int CurrentPercent = 50, QuakeArea = 50, TalentPer = 20, DisciplinePer = 100, PrecisionPer = 10, AbundancePer = 100, BulwarkPercent = 2, BalancePercent = 50,
        ContagionRadius = 30;
    internal const double ContagionSeconds = 4, MeteorCooldown = 0.2, AfterLanding = 0.03;

    static readonly uint[] CastSpeed = [Stat.Of("base_cast_speed_+%"), Stat.Of("cast_speed_+%"), Stat.Of("attack_and_cast_speed_+%")];
    static readonly uint[] MinionCastSpeed = [Stat.Of("minion_cast_speed_+%"), Stat.Of("minion_attack_and_cast_speed_+%")];
    static readonly uint MinionCastSpeedIsYours = Stat.Of("additive_modifiers_to_minion_cast_speed_also_affect_you");
    static readonly uint[] ProjectileSpeed = [Stat.Of("base_projectile_speed_+%"), Stat.Of("projectile_speed_+%")];
    static readonly uint Arrows = Stat.Of("number_of_additional_arrows"), SpellProjectiles = Stat.Of("spells_number_of_additional_projectiles"),
        SpellDamageForAttacks = Stat.Of("additive_spell_damage_modifiers_apply_to_attack_damage"), StrikeTargets = Stat.Of("melee_attack_number_of_spirit_strikes"),
        StrikeReach = Stat.Of("extra_target_targeting_distance_+%"), Damage = Stat.Of("damage_+%"), Speed = Stat.Of("attack_and_cast_speed_+%"),
        CriticalChance = Stat.Of("critical_strike_chance_+%"), DeviceSpeed = Stat.Of("trap_and_mine_throwing_speed_+%"), ExtraRolls = Stat.Of("base_extra_damage_rolls"),
        SkillArea = Stat.Of("base_skill_area_of_effect_+%"), Awake = Stat.Of(ItemRows.Slots[^1]);

    static int Sum(Dictionary<uint, int> stats, uint[] keys) => keys.Sum(k => stats.GetValueOrDefault(k));

    /// <summary>With the minions' own, when something makes it count for the character: the server adds that only after this.</summary>
    static int IncreasedCastSpeed(Dictionary<uint, int> stats) => Sum(stats, CastSpeed) + (stats.GetValueOrDefault(MinionCastSpeedIsYours) != 0 ? Sum(stats, MinionCastSpeed) : 0);

    internal static int HighestAttribute(Player player) => Math.Max(player.Pools.Strength, Math.Max(player.Pools.Dexterity, player.Pools.Intelligence));

    internal static int HighestPool(Player player) => (int)Math.Min(int.MaxValue, Math.Max(player.Pools.Life, Math.Max(player.Pools.Mana, player.EnergyShield.Maximum)));

    /// <summary>What the Faces read of the character: when it changes, its stats are worked out anew.</summary>
    internal static (int, int, bool) Reads(Player player) => (HighestAttribute(player), HighestPool(player), Game.BowWorn(player));

    /// <summary>Adds the stats of the awake Faces to those of the character's gear, passives and buffs.</summary>
    internal static void AddStats(Player player, Dictionary<uint, int> stats, Func<int, bool> awake)
    {
        void Add(uint stat, int value) { if (value != 0) stats[stat] = stats.GetValueOrDefault(stat) + value; }
        // What gives speed or arrows comes before what counts them: the Faces of a belt work on one another.
        if (awake(FaceId.Discipline)) Add(Speed, HighestAttribute(player) / DisciplinePer);
        if (awake(FaceId.Current)) Add(ProjectileSpeed[0], Math.Max(0, IncreasedCastSpeed(stats)) * CurrentPercent / 100);
        if (awake(FaceId.Quiver)) Add(SpellProjectiles, Math.Max(0, stats.GetValueOrDefault(Arrows)));
        if (awake(FaceId.Spellbow) && Game.BowWorn(player)) Add(SpellDamageForAttacks, 1);
        if (awake(FaceId.Phantoms))
        {
            Add(StrikeTargets, Math.Max(0, stats.GetValueOrDefault(Arrows)));
            Add(StrikeReach, Math.Max(0, Sum(stats, ProjectileSpeed)));
        }
        if (awake(FaceId.Talent)) Add(Damage, HighestAttribute(player) / TalentPer);
        if (awake(FaceId.Precision)) Add(CriticalChance, HighestAttribute(player) / PrecisionPer);
        if (awake(FaceId.Abundance)) Add(Damage, HighestPool(player) / AbundancePer);
        if (awake(FaceId.Clockwork)) Add(DeviceSpeed, Math.Max(0, IncreasedCastSpeed(stats)));
        // These two change skills and not the character. The server works out skills again only after a stat of the character changed: this one, which nothing reads.
        Add(Awake, (awake(FaceId.Omens) ? 1 : 0) + (awake(FaceId.Quake) ? 2 : 0));
    }

    /// <summary>GameHooks.SkillStats: the stats of one skill, after its supports.</summary>
    internal static void AddSkillStats(Player player, int effect, Dictionary<uint, int> own, Func<int, bool> awake)
    {
        if (awake(FaceId.Omens) && Game.SkillsFor(player).HasType(effect, "Spell")) own[ExtraRolls] = own.GetValueOrDefault(ExtraRolls) + 1;
        if (awake(FaceId.Quake) && Game.SkillsFor(player).HasType(effect, "Slam")) own[SkillArea] = own.GetValueOrDefault(SkillArea) + QuakeArea;
    }

    /// <summary>
    /// The flat attributes that lift the wearer's two lower ones to half of the highest. <paramref name="now"/> is worked out with
    /// <paramref name="given"/>, what the Face gave last.
    /// </summary>
    internal static (int Strength, int Dexterity, int Intelligence) Balance(AttributeModifiers now, (int Strength, int Dexterity, int Intelligence) born, (int Strength, int Dexterity, int Intelligence) given)
    {
        AttributeModifiers bare = now with { Strength = now.Strength - given.Strength, Dexterity = now.Dexterity - given.Dexterity, Intelligence = now.Intelligence - given.Intelligence };
        var final = bare.Apply(born.Strength, born.Dexterity, born.Intelligence);
        int half = (Math.Max(final.Strength, Math.Max(final.Dexterity, final.Intelligence)) * BalancePercent + 99) / 100;
        static int Lift(int has, int half, long flat, long increased) => has >= half || increased <= -100 ? 0 : (int)Math.Clamp((long)Math.Ceiling(half * 100m / (100 + increased)) - flat, 0, 1_000_000);
        return (Lift(final.Strength, half, bare.Strength + born.Strength, bare.StrengthPct), Lift(final.Dexterity, half, bare.Dexterity + born.Dexterity, bare.DexterityPct),
            now.ZeroIntelligence ? 0 : Lift(final.Intelligence, half, bare.Intelligence + born.Intelligence, bare.IntelligencePct));
    }

    /// <summary>GameEvents.Kill: Contagion. The game itself spreads the slain enemy's Poison and Ignite, by the Face's stats; this is its Bleeding.</summary>
    internal static void SpreadBleeding(KillContext kill)
    {
        Player player = kill.Player; double now = Game.ProjectileWorldTime(player);
        double damage = kill.Monster.Bleeds.StrongestDamagePerSecond(now);
        if (damage <= 0) return;
        foreach (var (id, near) in player.Area.Monsters)
        {
            if (ReferenceEquals(near, kill.Monster) || near.Dead || near.Life == 0 || !near.Hostile) continue;
            var at = near.Walk.Position(now);
            double x = at.X - kill.At.X, y = at.Y - kill.At.Y;
            if (x * x + y * y > ContagionRadius * ContagionRadius || !near.Bleeds.Add(now, damage, ContagionSeconds, default, player)) continue;
            player.Area.ActiveBleedMonsters.Add(id);
            Game.InflictedLocked(player, near, Game.AilmentType.Bleed, now + ContagionSeconds);
        }
    }

    /// <summary>The Slam in the wearer's main hand weapon that a Leap Slam brings down; its skill id is 0 when there is none.</summary>
    internal static (ushort Id, int Effect, string Name, int Level, int Quality, uint Gem) MainHandSlam(Player player)
    {
        uint weapon = Game.ItemsOf(player).Items(PlayerInventories.Weapon1).FirstOrDefault()?.Id ?? 0;
        if (weapon == 0) return default;
        SkillCatalog skills = Game.SkillsFor(player);
        return Game.GemSkillEffects(player).FirstOrDefault(g => skills.HasType(g.Effect, "Slam") && skills.IsAttack(g.Effect) && !skills.IsVaal(g.Effect) && !Game.IsLeapSlam(player, g.Effect)
            && Game.SupportedSkill(player, g.Id) is { RequirementsMet: true } gem && gem.Host == weapon && !Game.IsTotemSkill(player, g.Id) && Game.GemSkillInstanceDisabled(player, g.Effect, g.Id, triggered: true) is null);
    }

    /// <summary>GameEvents.SkillCast: Meteor. The landing is worked out as the server does for the Leap Slam itself.</summary>
    internal static void Leapt(Player player, ushort skill, Func<bool> current, Func<bool> ready)
    {
        SkillCatalog skills = Game.SkillsFor(player);
        int effect = Game.GemSkillEffects(player).FirstOrDefault(g => g.Id == skill) is { Name: not null } leap ? leap.Effect : -1;
        if (effect < 0 || !Game.IsLeapSlam(player, effect) || Game.IsTotemSkill(player, skill)) return;
        var session = Game.ProjectilesFor(player);
        double lands = Game.LeapSlamTiming(player, skill, effect, Game.SupportedAttackSeconds(player, skill)).Land;
        // A little after the Leap Slam's own hit, which the server plans for that very moment only when this event is over.
        session.Runtime.Schedule(Math.Max(session.Runtime.Now, ProjectileRuntime.Time(Game.AreaTime(player) + lands + AfterLanding)), () =>
        {
            if (session.Active && player.PlayerLife > 0 && !player.Closed && !player.LeavingArea && ready()) Strike(player, session);
        });
    }

    /// <summary>The main hand's Slam, where the wearer stands, at no cost. True when there is one.</summary>
    internal static bool Strike(Player player, Game.ProjectileSession session)
    {
        var slam = MainHandSlam(player);
        if (slam.Name is null) return false;
        bool Lasts() => session.Active && player.PlayerLife > 0 && !player.Closed && !player.LeavingArea;
        var at = player.Walk.Position(Game.ProjectileWorldTime(player));
        bool lockstep = player.Connection.LockstepClient;
        ushort sequence = player.LockstepSequence = (ushort)((player.LockstepSequence + 1) & 0x7fff);
        if (lockstep) sequence |= 0x8000;
        session.World(player.Id, InstanceProtocol.InstantAction(player.Id, slam.Id, at.X, at.Y, sequence: sequence, flags: lockstep ? (ushort)0x101 : (ushort)0, triggered: true),
            $"0x01ce {slam.Name} by the Face of the Meteor at ({at.X}, {at.Y})");
        Task hit = Game.AreaSkillHit(player, slam.Id, slam, (at.X, at.Y), (at.X, at.Y), immediate: true, sequence: sequence, criticalRoll: Game.CaptureSkillCriticalRoll(player, slam.Id),
            triggeredCurrent: Lasts, scheduledSession: session);
        if (hit.IsFaulted) hit.GetAwaiter().GetResult();
        return true;
    }
}
