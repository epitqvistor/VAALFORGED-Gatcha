using System.Reflection;
using GameServer.Core.Projectiles;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using Vaalytics.Mods.ReliquaryItems;

/// <summary>The builds' Faces, on a character with real weapons and gems.</summary>
public static partial class ItemsTest
{
    static Item Weapon(Player player, string id, params string[] gems)
    {
        var catalog = Game.ItemsFor(player);
        return ItemCatalog.Create(catalog.ById(id)!, [.. gems.Select(g => new ItemSocket(SocketColour.Red, ItemCatalog.Create(catalog.ById("Metadata/Items/Gems/SkillGem" + g)!)))], [(byte)gems.Length]) with { Identified = true };
    }

    /// <summary>The server changes an area only in its frames, on one thread. This is that thread for the test: all that waits goes on here.</summary>
    sealed class OneThread : SynchronizationContext
    {
        readonly System.Collections.Concurrent.BlockingCollection<(SendOrPostCallback Do, object? With)> _work = [];
        public override void Post(SendOrPostCallback d, object? state) { try { _work.Add((d, state)); } catch (InvalidOperationException) { } }
        public override void Send(SendOrPostCallback d, object? state) => d(state);
        public static void Run(Func<Task> what)
        {
            var before = Current; var here = new OneThread(); SetSynchronizationContext(here);
            try { var all = what(); all.ContinueWith(_ => here._work.CompleteAdding(), TaskScheduler.Default); foreach (var (work, with) in here._work.GetConsumingEnumerable()) work(with); all.GetAwaiter().GetResult(); }
            finally { SetSynchronizationContext(before); }
        }
    }

    static async Task Builds(Player player, ReliquaryItemsMod mod, string part)
    {
        var items = Game.ItemsOf(player);
        void Refresh() { Game.MarkPlayerStats(player, PlayerStatStep.Sources); player.Pools = Game.PoolsFor(player, player.Pools.Level); }
        uint Put(byte row, Item item)
        {
            uint id = 0;
            Saves.Atomically(() => { foreach (var old in items.Items(row).ToArray()) items.Remove(row, old.Id); id = items.Put(row, new InventoryItem(items.NewItemId(), 0, 0, item)).Id; });
            Refresh(); return id;
        }
        async Task Look(double seconds) { await mod.Faces.Tick(player, seconds); player.Pools = Game.PoolsFor(player, player.Pools.Level); await Game.SendTimedBuffs(player); }
        async Task Turn(params int[] faces) { mod.Faces.Want(player, faces); await Look(0.2); await Look(0.2); }
        // LocalExile's own module adds these as it starts, which this test does not run.
        using var mana = GameEvents.PlayerStatSources.Add(Id, global::Hierophant.PlayerStats); using var poison = GameEvents.Kill.Add(Id, Game.SpreadPoisonOnKill);
        player.Pools = Game.PoolsFor(player, 90); player.PlayerLife = (uint)player.Pools.Life; player.EnergyShield.SetMaximum(0);
        Put(PlayerInventories.Belt, Girdle.Make(player, new Random(1), 1, FaceId.Meteor)! with { Identified = true });

        if (part == "belt") { await Belts(player, mod, items, Put, Look, Turn); return; }

        // Leap Slam and the Slam beside it in the main hand.
        Put(PlayerInventories.Weapon1, Weapon(player, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1", "LeapSlam", "GroundSlam"));
        var gems = Game.GemSkillEffects(player).ToArray(); Console.WriteLine("  skills: " + string.Join(", ", gems.Select(g => $"{g.Id:x} {g.Name}")));
        var leap = gems.First(g => Game.IsLeapSlam(player, g.Effect)); Check(BuildFaces.MainHandSlam(player).Name == "Ground Slam", "the main hand's Slam: " + BuildFaces.MainHandSlam(player).Name);
        await Look(0.2); Check(mod.Faces.Of(player)!.Constant is [{ Face: FaceId.Meteor }] && mod.Faces.Looking(player) is null && Shown(player, Row(ItemRows.Faces[FaceId.Meteor].Buff)!.Value), "a Hollow Face is awake at once, with its icon and without a pulse");
        var wolf = new SpawnedMonster("Metadata/Monsters/Zombies/Zombie@1", new PlayerWalk(100, 100, 1), 40, 1000, 1000) { ObjectId = 4242, Hostile = true };
        player.Area.Monsters[4242] = wolf;
        var session = Game.ProjectilesFor(player);
        async Task<int> Leap(bool cast)
        {
            player.PlayerMana = player.Pools.Mana; uint before = wolf.Life; double at = Game.AreaTime(player);
            var use = Game.PlanLeapSlam(player, leap.Id, leap.Effect, (102, 100), at);
            if (use is null) { Console.WriteLine("  no leap"); return -1; }
            Game.CommitLeapSlam(player, use);
            bool done = await Game.CastGemSkill(player, leap.Id, use.From, use.Landing, leap: use);
            Console.WriteLine($"  cast {done}, lands in {use.Timing.Land:0.000}, at {player.Walk.Position(Game.ProjectileWorldTime(player))}");
            for (int i = 0; i < 40; i++) { await Task.Delay(25); session.Advance(); }
            return (int)before - (int)wolf.Life;
        }
        if (part == "leap")
        {
        await Leap(true); int with = await Leap(true); await Turn(FaceId.Talent); await Task.Delay(600); int without = await Leap(true);
        Check(with > without && without > 0, $"Meteor: a leap takes {with} of a monster's Life, {without} without the Face");
        await Turn(FaceId.Meteor); int struck = 0; for (int i = 0; i < 3; i++) if (Slam()) struck++; Check(struck == 1, "never twice within 0.2 seconds"); await Task.Delay(260); session.Advance(); Check(Slam(), "and again after them");
        bool Slam() => (bool)typeof(EightFaces).GetMethod("Meteor", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [player, mod.Faces.Of(player)])!;

        }

        // Every Face of the builds, by what the server's own functions make of the character with it and without it.
        object given = new(); object? on = null;
        void Gear(params (string Stat, int Value)[] stats) { var mine = new object(); on = mine; Game.GainStandingStats(player, [.. stats.Select(s => (Stat.Of(s.Stat), s.Value))], () => ReferenceEquals(on, mine)); Refresh(); }
        int S(string stat) => Game.CharacterPlayerStats(player).GetValueOrDefault(Stat.Of(stat));
        ushort Skill(string name) => Game.GemSkillEffects(player).First(g => g.Name == name).Id; int Effect(string name) => Game.GemSkillEffects(player).First(g => g.Name == name).Effect;
        double Average(string skill) => Game.SupportedHit(player, Skill(skill)).AverageTotal;
        double Rolls(string skill) { var roll = HitRollModifiers.From(k => Game.CharacterPlayerStats(player).GetValueOrDefault(k)).ForSkill(k => Game.SupportedSkill(player, Skill(skill)).Stats.GetValueOrDefault(k), skill == "Fireball"); var dice = new Random(5); double sum = 0;
            var method = typeof(HitRollModifiers).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).First(m => m.Name == "RollBeforeCritical" && m.GetParameters().Length == 3); for (int i = 0; i < 6000; i++) sum += ((DamagePacket)method.Invoke(roll, [DamagePacket.Of(DamageType.Fire, 0, 100), dice, 0L])!).AverageTotal; return Math.Round(sum / 6000 / 10) * 10; }
        ProjectileProfile Shot(string skill, bool attack) { var own = Game.SupportedSkill(player, Skill(skill)).Stats; var all = Game.CharacterPlayerStats(player);
            return GatewayProjectileModifiers.Resolve(new ProjectileProfile("test"), k => all.GetValueOrDefault(k) + own.GetValueOrDefault(k), attack, arrows: attack); }
        MonsterIgnites.Settings Ignite() => MonsterIgnites.Settings.From([(Stat.Of("base_chance_to_ignite_%"), 100)], "main_hand", k => k == Stat.Of("base_chance_to_ignite_%") ? 100 : Game.CharacterPlayerStats(player).GetValueOrDefault(k));
        async Task Face(int face, string what, Func<double> measure, Func<double, double> expected, double by = 0.011)
        {
            await Turn(FaceId.Wanderer); double before = measure(); await Turn(face); double now = measure(); await Turn(FaceId.Wanderer); double after = measure();
            double due = expected(before); Check(Math.Abs(now - due) <= Math.Max(0.011, Math.Abs(due) * by) && Math.Abs(after - before) < 0.011, $"{ItemRows.Faces[face].Build} {ItemRows.Faces[face].Rarity}, {ItemRows.Faces[face].Text}: {what} {before:0.###} -> {now:0.###} -> {after:0.###}" + (Math.Abs(now - due) <= Math.Max(0.011, Math.Abs(due) * by) ? "" : $", should be {due:0.###}"));
        }
        const string maul = "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1", bow = "Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow1";
        if (part == "measure")
        {
        // Caster
        Put(PlayerInventories.Weapon1, Weapon(player, maul, "Fireball", "GroundSlam", "LeapSlam", "DoubleStrike")); Gear(("base_cast_speed_+%", 40), ("attack_and_cast_speed_+%", 20), ("number_of_additional_arrows", 2), ("base_projectile_speed_+%", 30));
        await Face(FaceId.Incantation, "Fireball's cast time in ms", () => Game.CastMs(player, Effect("Fireball"), Skill("Fireball"))!.Value, b => b * 1.6 / 1.85);
        await Face(FaceId.Current, "increased Projectile Speed", () => S("base_projectile_speed_+%"), b => b + 30);
        await Face(FaceId.Omens, "average of a Fireball's roll of 0 to 100", () => Rolls("Fireball"), b => 70); await Face(FaceId.Omens, "of Ground Slam's", () => Rolls("Ground Slam"), b => b);
        await Face(FaceId.Quiver, "Fireballs at once", () => Shot("Fireball", false).Count, b => b + 2);
        // Slam and Strike
        await Face(FaceId.Quake, "Ground Slam's radius", () => Game.SkillRadius(player, Game.SupportedSkill(player, Skill("Ground Slam")).Stats, spell: false, effect: Effect("Ground Slam")), b => Math.Floor(b * Math.Sqrt(1.5)), 0.09); await Face(FaceId.Quake, "Fireball's radius", () => Game.SkillRadius(player, Game.SupportedSkill(player, Skill("Fireball")).Stats, spell: true, effect: Effect("Fireball")), b => b);
        await Face(FaceId.Longarm, "Double Strike's reach in cells", () => Game.HandMeleeSkillReach(player, Effect("Double Strike"), AttackHand.Main, 0, Game.SupportedSkill(player, Skill("Double Strike")).Stats, Game.WeaponFor(player)), b => b + 10);
        await Face(FaceId.Ripple, "radius of its splash", () => MeleeSplash.Settings(k => Game.CharacterPlayerStats(player).GetValueOrDefault(k))?.Radius ?? 0, b => 14);
        await Face(FaceId.Phantoms, "additional targets", () => StrikeTargets.SpiritStrikes(k => Game.CharacterPlayerStats(player).GetValueOrDefault(k), true, false, true), b => b + 2); await Face(FaceId.Phantoms, "their range in cells", () => StrikeTargets.Range(S("extra_target_targeting_distance_+%")), b => 39);
        await Face(FaceId.Rage, "Rage of a Melee Hit", () => S("gain_x_rage_on_melee_hit"), b => 3);
        Put(PlayerInventories.Weapon1, Weapon(player, maul, "EnduringCry", "GroundSlam", "Fireball")); Gear();
        await Face(FaceId.Warhorn, "seconds of a Warcry", () => Game.WarcryCastSeconds(player, Effect("Enduring Cry"), Game.CharacterPlayerStats(player), Game.SupportedSkill(player, Skill("Enduring Cry")).Stats), b => b / 1.4);
        await Face(FaceId.Exertion, "increased Damage of an Exerted Attack", () => (long)typeof(Game).GetMethod("ExertedAttackIncreasedDamage", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [Game.CharacterPlayerStats(player), null, 1, false, false])!, b => b + 60);
        // Bow
        Put(PlayerInventories.Weapon1, Weapon(player, bow, "BurningArrow", "Fireball")); Gear(("spell_damage_+%", 100));
        await Face(FaceId.Lance, "Pierces (-1 is all)", () => Shot("Burning Arrow", true).Pierce, b => -1);
        await Face(FaceId.Volley, "arrows", () => Shot("Burning Arrow", true).Count, b => b + 1);
        await Face(FaceId.Return, "returns", () => Shot("Burning Arrow", true).Returns ? 1 : 0, b => 1);
        await Face(FaceId.Spellbow, "Burning Arrow's Hit", () => Average("Burning Arrow"), b => b * 2, 0.02); Put(PlayerInventories.Weapon1, Weapon(player, maul, "GroundSlam", "Fireball")); await Face(FaceId.Spellbow, "Ground Slam's Hit without a bow", () => Average("Ground Slam"), b => b);
        // Attributes
        Gear(("additional_strength", 1000), ("strength_+%", 20), ("dexterity_+%", 50)); int top = BuildFaces.HighestAttribute(player); Console.WriteLine($"  attributes {player.Pools.Strength}/{player.Pools.Dexterity}/{player.Pools.Intelligence}");
        await Face(FaceId.Talent, "increased Damage", () => S("damage_+%"), b => b + top / 20);
        await Face(FaceId.Discipline, "increased Attack and Cast Speed", () => S("attack_and_cast_speed_+%"), b => b + top / 100);
        await Face(FaceId.Precision, "increased Critical Strike Chance", () => S("critical_strike_chance_+%"), b => b + top / 10);
        await Face(FaceId.Balance, "Dexterity", () => player.Pools.Dexterity, b => (top + 1) / 2, 0.002); await Face(FaceId.Balance, "Intelligence", () => player.Pools.Intelligence, b => (top + 1) / 2, 0.002); await Face(FaceId.Balance, "Strength", () => player.Pools.Strength, b => top);
        await Turn(FaceId.Balance); Gear(("additional_strength", 2000)); for (int i = 0; i < 4; i++) await Look(0.1); Check(player.Pools.Dexterity == (player.Pools.Strength + 1) / 2 && player.Pools.Intelligence == player.Pools.Dexterity, $"other gear, and it follows: {player.Pools.Strength}/{player.Pools.Dexterity}/{player.Pools.Intelligence}"); await Turn(FaceId.Talent, FaceId.Balance); Check(S("damage_+%") >= player.Pools.Strength / 20, "Talent beside it");
        // Pools
        Gear(("base_maximum_mana", 6000), ("maximum_mana_+%", 100)); await Look(0.1); int pool = BuildFaces.HighestPool(player); Console.WriteLine($"  life {player.Pools.Life}, mana {player.Pools.Mana}, highest {pool}");
        double PerSecond() { Game.MarkPlayerStats(player, PlayerStatStep.Sources); Game.CharacterPlayerStatsCore(player, out double life); return life; }
        await Face(FaceId.Wellspring, "% of Life regenerated per second", () => PerSecond() / player.Pools.Life * 100, b => b + 3, 0.02); await Face(FaceId.Wellspring, "% of Mana per minute", () => S("mana_regeneration_rate_per_minute_%"), b => b + 180); await Face(FaceId.Wellspring, "% of Energy Shield per minute", () => S("base_energy_shield_regeneration_rate_per_minute_%"), b => b + 180);
        await Face(FaceId.Abundance, "increased Damage", () => S("damage_+%"), b => b + pool / 100);
        await Face(FaceId.Bulwark, "what a Hit of 1000 takes", () => GameEvents.AdjustIncomingDamage(player, 1000), b => 1000 - pool / 50); await Face(FaceId.Bulwark, "what a Hit of 5 takes", () => GameEvents.AdjustIncomingDamage(player, 5), b => 0);
        await Face(FaceId.Mindforce, "Ground Slam's Hit", () => Average("Ground Slam"), b => b + 0.3 * 18.575 / 1.08, 0.01);
        // Ailments
        Gear();
        await Face(FaceId.Rot, "Damage over Time Multiplier", () => S("dot_multiplier_+"), b => b + 20); await Face(FaceId.Plague, "Damage over Time Multiplier", () => S("dot_multiplier_+"), b => b + 60);
        await Face(FaceId.Fever, "speed of an Ignite", () => MonsterIgnites.Faster(k => Game.CharacterPlayerStats(player).GetValueOrDefault(k)), b => b * 1.3);
        // Minions
        await Face(FaceId.Herd, "increased maximum Life of Minions", () => S("minion_maximum_life_+%"), b => b + 40); await Face(FaceId.Frenzy, "their Attack and Cast Speed", () => S("minion_attack_and_cast_speed_+%"), b => b + 25); await Face(FaceId.Legion, "their Damage", () => S("minion_damage_+%"), b => b + 80);
        Gear(("additional_all_attributes", 300)); Put(PlayerInventories.Weapon1, Weapon(player, maul, "SummonRockGolem", "GroundSlam", "LeapSlam", "Fireball")); 
        // A Stone Golem's own numbers, worked out as the server does when it is summoned and whenever its owner changes.
        (double Life, int Speed, int Damage) Golem()
        {
            ushort source = Skill("Summon Stone Golem"); var gem = Game.SupportedSkill(player, source); var mine = Game.CharacterPlayerStats(player);
            var definition = Game.GolemData.Find(Game.SkillsFor(player).EffectId(gem.Effect))!;
            var probe = new GolemState.Golem(0, null!, definition, source, null) { GemLevel = gem.Level, Quality = gem.Quality, Own = new(gem.Stats), Player = new(mine), Limit = 1, SummonedAt = 0 };
            var effects = Game.GolemModifiers(player, probe, mine, 1d).Effects; var kind = Game.Monsters.Find(definition.Variety)!;
            return (Game.GolemPools.Calculate(Game.Monsters, kind, 60, probe, mine, effects).MaximumLife, effects[Stat.Of("attack_and_cast_speed_+%")], effects[Stat.Of("damage_+%")]);
        }
        await Face(FaceId.Herd, "a Stone Golem's Life", () => Golem().Life, b => b * 1.4); await Face(FaceId.Frenzy, "its increased Attack and Cast Speed", () => Golem().Speed, b => b + 25); await Face(FaceId.Legion, "its increased Damage", () => Golem().Damage, b => b + 80);
        Put(PlayerInventories.Weapon1, Weapon(player, maul, "GroundSlam", "Fireball"));
        Gear(("minion_damage_+%", 100), ("minion_attack_speed_+%", 40), ("minion_cast_speed_+%", 30));
        await Face(FaceId.Kinship, "Ground Slam's Hit", () => Average("Ground Slam"), b => b + 18.575 / 1.08, 0.01); await Face(FaceId.Kinship, "seconds of an attack", () => Game.SupportedAttackSeconds(player, Skill("Ground Slam")), b => b / 1.4, 0.03); await Face(FaceId.Kinship, "Fireball's cast time in ms", () => Game.CastMs(player, Effect("Fireball"), Skill("Fireball"))!.Value, b => b / 1.3);
        // Totems, Traps and Mines
        Put(PlayerInventories.Weapon1, Weapon(player, maul, "FireTrap", "FlameTotem", "Fireball")); Gear(("additional_all_attributes", 300), ("base_cast_speed_+%", 50));
        Console.WriteLine("  skills: " + string.Join(", ", Game.GemSkillEffects(player).Select(g => g.Name)));
        string totem = Game.GemSkillEffects(player).Skip(1).First().Name;
        double Placing() => (double)typeof(Game).GetMethod("TotemPlacementSeconds", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [player, Skill(totem), Effect(totem)])!;
        double Throwing() { var all = Game.SupportedStats(player, Skill("Fire Trap")); return (double)typeof(Game).GetMethod("PlacedThrowActionSeconds", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [player, Effect("Fire Trap"), (Func<uint, int>)(k => all.GetValueOrDefault(k)), false, 1])!; }
        await Face(FaceId.Tinker, "seconds to place a Totem", Placing, b => b / 1.3, 0.02); await Face(FaceId.Tinker, "to throw a Trap", Throwing, b => b / 1.3, 0.02);
        await Face(FaceId.Blast, "Fire Trap's Hit", () => Average("Fire Trap"), b => b * 1.6, 0.02); await Face(FaceId.Blast, "increased Totem Damage", () => S("totem_damage_+%"), b => b + 60);
        await Face(FaceId.Workshop, "Totems", () => Game.TotemLimit(player, Skill(totem)), b => b + 1); await Face(FaceId.Workshop, "Traps", () => Game.PlacedSkillCount(player, Game.SupportedSkill(player, Skill("Fire Trap")), false), b => b + 1); await Face(FaceId.Workshop, "Mines", () => Game.PlacedSkillCount(player, Game.SupportedSkill(player, Skill("Fire Trap")), true), b => b + 1);
        await Face(FaceId.Clockwork, "seconds to throw a Trap", Throwing, b => b / 1.5, 0.02);
        }
        // Faces of different builds, which work on one another.
        if (part == "measure")
        {
            async Task Mix(string what, Func<double> measure, double due, params int[] faces) { await Turn(FaceId.Wanderer); double before = measure(); await Turn(faces); double now = measure(); await Turn(FaceId.Wanderer); double after = measure(); Check(Math.Abs(now - due) < 0.011 && Math.Abs(after - before) < 0.011, $"{string.Join(" + ", faces.Select(f => $"{ItemRows.Faces[f].Build} {ItemRows.Faces[f].Rarity}"))}: {what} {before:0.###} -> {now:0.###} -> {after:0.###}" + (Math.Abs(now - due) < 0.011 ? "" : $", should be {due:0.###}")); }
            double ProjectileSpeed() => S("base_projectile_speed_+%"); Console.WriteLine($"  projectile speed stats {S("base_projectile_speed_+%")}/{S("projectile_speed_+%")}"); Gear(("base_projectile_speed_+%", 30)); Console.WriteLine($"  with 30 of gear {S("base_projectile_speed_+%")}/{S("projectile_speed_+%")}");
            Put(PlayerInventories.Weapon1, Weapon(player, maul, "Fireball", "GroundSlam", "LeapSlam", "DoubleStrike")); Gear(("base_cast_speed_+%", 40), ("number_of_additional_arrows", 2), ("additional_strength", 1000)); int per100 = BuildFaces.HighestAttribute(player) / 100;
            await Mix("Fireballs at once", () => Shot("Fireball", false).Count, 4, FaceId.Volley, FaceId.Quiver);
            await Mix("additional Strike targets", () => StrikeTargets.SpiritStrikes(k => Game.CharacterPlayerStats(player).GetValueOrDefault(k), true, false, true), 3, FaceId.Volley, FaceId.Phantoms);
            await Mix("Projectile Speed", ProjectileSpeed, (40 + 25) / 2, FaceId.Incantation, FaceId.Current);
            await Mix("Projectile Speed", ProjectileSpeed, (40 + per100) / 2, FaceId.Discipline, FaceId.Current);
            await Mix("range of Strikes", () => S("extra_target_targeting_distance_+%"), (40 + 25) / 2, FaceId.Incantation, FaceId.Current, FaceId.Phantoms);
            await Mix("Trap and Mine Throwing Speed", () => S("trap_and_mine_throwing_speed_+%"), 40 + 25 + 30, FaceId.Incantation, FaceId.Tinker, FaceId.Clockwork);
            await Mix("Projectile Speed", ProjectileSpeed, (40 + 25) / 2, FaceId.Frenzy, FaceId.Kinship, FaceId.Current);
            await Mix("Trap and Mine Throwing Speed", () => S("trap_and_mine_throwing_speed_+%"), 40 + 25, FaceId.Frenzy, FaceId.Kinship, FaceId.Clockwork);
            Gear(); await Turn(FaceId.Wanderer); double bare = Average("Ground Slam"); await Turn(FaceId.Legion, FaceId.Kinship); double kin = Average("Ground Slam"); Check(kin > bare * 1.6, $"Minions Radiant + Hollow: Ground Slam's Hit {bare:0.##} -> {kin:0.##}");
            await Turn(FaceId.Balance, FaceId.Mindforce, FaceId.Quiver); Check(mod.Faces.Of(player)!.Constant.Length == 3 && player.Pools.Intelligence >= player.Pools.Strength / 2 && S("additive_mana_modifiers_apply_to_damage_at_30%_value") == 1, "three Hollow Faces, each with its own"); await Turn(FaceId.Quiver); Check(S("additive_mana_modifiers_apply_to_damage_at_30%_value") == 0 && player.Pools.Intelligence < 100, "and two of them gone");
        }
        if (part != "kill") return;
        // A kill, with all three Ailments on the dead.
        Put(PlayerInventories.Weapon1, Weapon(player, maul, "LeapSlam", "GroundSlam")); Gear(("additional_all_attributes", 300));
        async Task<string> Dies(int face)
        {
            player.Pools = Game.PoolsFor(player, 90); Refresh(); await Turn(face); await Task.Delay(700); player.Area.Monsters.Clear(); double now = Game.ProjectileWorldTime(player); var at = player.Walk.Position(now);
            var dead = new SpawnedMonster("Metadata/Monsters/Zombies/Zombie@1", new PlayerWalk(at.X, at.Y, 1), 40, 1000, 1000) { ObjectId = 5001, Hostile = true, Variety = Game.Monsters.Find("Metadata/Monsters/Zombies/Zombie") }; var near = new SpawnedMonster("Metadata/Monsters/Zombies/Zombie@1", new PlayerWalk(at.X + 19, at.Y, 1), 40, 1000, 1000) { ObjectId = 5002, Hostile = true, Variety = Game.Monsters.Find("Metadata/Monsters/Zombies/Zombie") };
            var far = new SpawnedMonster("Metadata/Monsters/Zombies/Zombie@1", new PlayerWalk(at.X + 45, at.Y, 1), 40, 1000, 1000) { ObjectId = 5003, Hostile = true, Variety = Game.Monsters.Find("Metadata/Monsters/Zombies/Zombie") };
            foreach (var m in new[] { dead, near, far }) player.Area.Monsters[m.ObjectId] = m;
            dead.Bleeds.Add(now, 7, 5, default, player); dead.Ignites.Add(now, 9, 5, default, player); dead.Poisons.Add(now, 11, 5, default, player);
            dead.Life = 1; double when = Game.AreaTime(player); var use = Game.PlanLeapSlam(player, leapSkill(), Effect("Leap Slam"), (at.X, at.Y), when)!; Game.CommitLeapSlam(player, use); player.PlayerMana = 100000; await Game.CastGemSkill(player, leapSkill(), use.From, use.Landing, leap: use);
            for (int i = 0; i < 40 && !dead.Dead; i++) { await Task.Delay(25); session.Advance(); } for (int i = 0; i < 6; i++) { await Task.Delay(25); session.Advance(); }
            now = Game.ProjectileWorldTime(player); string Has(SpawnedMonster m) => $"bleed {m.Bleeds.StrongestDamagePerSecond(now):0}, ignite {m.Ignites.StrongestDamagePerSecond(now):0}, poison {m.Poisons.Strongest(now)?.Item1 ?? 0:0}";
            return $"dead {dead.Dead}; near {Has(near)}; far {Has(far)}";
        }
        // The character is of level 90 in the saves too: a kill that changed the level would make the server ask LocalExile's account server, which is no part of this test, and hold back what comes after.
        CharacterSaves.SetExperience(player.Character.Name, CharacterStats.ExperienceFor(90)); player.Character.Experience = CharacterStats.ExperienceFor(90);
        ushort leapSkill() => Skill("Leap Slam"); player.Pools = Game.PoolsFor(player, 90);
        string clean = await Dies(FaceId.Talent), spread = await Dies(FaceId.Contagion);
        Check(clean == "dead True; near bleed 0, ignite 0, poison 0; far bleed 0, ignite 0, poison 0" && spread == "dead True; near bleed 7, ignite 9, poison 11; far bleed 0, ignite 0, poison 0", $"Contagion: without it {clean} | with it {spread}");
        // The Hollow Bearer, slain by the wearer as any monster is.
        player.Pools = Game.PoolsFor(player, 90); Put(PlayerInventories.Belt, Girdle.Make(player, new Random(1), 1, FaceId.Incantation)! with { Identified = true }); mod.Faces.Want(player); await Look(0.2);
        async Task<string> Slay(string id)
        {
            player.Pools = Game.PoolsFor(player, 90); Refresh(); await Task.Delay(700); player.Area.Monsters.Clear(); var at = player.Walk.Position(Game.ProjectileWorldTime(player));
            var boss = new SpawnedMonster("Metadata/Monsters/Zombies/Zombie@1", new PlayerWalk(at.X, at.Y, 1), 40, 1, 1000) { ObjectId = 5009, Hostile = true, Variety = Game.Monsters.Find("Metadata/Monsters/Zombies/Zombie")! with { Id = id } }; player.Area.Monsters[5009] = boss; boss.Life = 1;
            var use = Game.PlanLeapSlam(player, leapSkill(), Effect("Leap Slam"), (at.X, at.Y), Game.AreaTime(player))!; Game.CommitLeapSlam(player, use); player.PlayerMana = 100000; await Game.CastGemSkill(player, leapSkill(), use.From, use.Landing, leap: use);
            for (int i = 0; i < 40 && !boss.Dead; i++) { await Task.Delay(25); session.Advance(); } for (int i = 0; i < 6; i++) { await Task.Delay(25); session.Advance(); }
            return $"{boss.Dead} " + string.Join('+', Girdle.FacesOf(items.Items(PlayerInventories.Belt).First().Item).Select(f => ItemRows.Faces[f].Key));
        }
        string zombie = await Slay("Metadata/Monsters/Zombies/Zombie"), bearer = await Slay(ItemRows.Keeper); Check(zombie == "True Incantation" && bearer == "True Current", $"slain, a zombie leaves {zombie}, The Hollow Bearer {bearer}");
    }

    /// <summary>The belt itself: how it is drawn, what a Divine Orb changes, how it awakens, and that nothing it has begun is cut short.</summary>
    static async Task Belts(Player player, ReliquaryItemsMod mod, PlayerInventories items, Func<byte, Item, uint> put, Func<double, Task> look, Func<int[], Task> turn)
    {
        const byte belt = PlayerInventories.Belt; var mods = Game.ItemsFor(player).Mods; var divine = ItemCatalog.ComputeHash32(CurrencyEffects.DivineOrb);
        string Names(IEnumerable<int> faces) => string.Join('+', faces.Select(f => ItemRows.Faces[f].Key));
        string Active() => string.Join('+', ItemRows.Faces.Where(f => Row(f.Buff) is { } r && Shown(player, r)).Select(f => f.Key));
        int Value(Item item, string stat) => item.Mods.Where(m => mods.ByHash(m.Hash)?.Id is { } id && ItemRows.Lines.Any(l => l.Id == id && l.Stats[0].Stat == stat)).Select(m => m.Values[0]).Single();
        const string life = "base_maximum_life", resist = "base_resist_all_elements_%";
        var made = Enumerable.Range(0, 6000).Select(n => Girdle.Make(player, new Random(n * 7919))!).ToArray();
        Check((made.Min(b => Value(b, life)), made.Max(b => Value(b, life)), made.Min(b => Value(b, resist)), made.Max(b => Value(b, resist))) == (40, 120, 1, 30) && made.Select(b => Value(b, resist)).Distinct().Count() == 30, "belts have 40 to 120 maximum Life and 1 to 30% Resistances");
        var mix = new Random(9); var pairs = new HashSet<(int, int)>(); for (int i = 0; i < 400_000; i++) { int[] f = Girdle.Draw(mix, 2); pairs.Add((Math.Min(f[0], f[1]), Math.Max(f[0], f[1]))); } var groups = pairs.Select(p => (ItemRows.Faces[p.Item1].Build, ItemRows.Faces[p.Item2].Build)).Distinct().Count();
        Check(pairs.All(p => p.Item1 != p.Item2) && groups == 45 && pairs.Any(p => ItemRows.Faces[p.Item1].Rarity == ItemRows.Faces[p.Item2].Rarity), $"every build mixes with every other: {pairs.Count} different pairs of Faces");
        // The server's own Divine Orb.
        var before = made.First(b => Girdle.FacesOf(b).Length == 3) with { Identified = true }; var dice = new Random(4); var after = Enumerable.Range(0, 2000).Select(_ => GameEvents.ResolveCurrencyCrafted(player, before, Game.RollsFor(player).Reforge(before, dice, Game.UniquesFor(player).RollsOf(before))!, divine, dice, null)).ToArray();
        var fixedMods = before.Mods.Where(m => mods.ByHash(m.Hash)?.Id is { } id && ItemRows.Lines.Any(l => l.Id == id && l.Stats[0].Stat is not (life or resist))).ToArray();
        Check((after.Min(b => Value(b, life)), after.Max(b => Value(b, life)), after.Min(b => Value(b, resist)), after.Max(b => Value(b, resist))) == (40, 120, 1, 30) && after.All(b => b.Mods.Count == before.Mods.Count && fixedMods.Length == 4 && fixedMods.All(m => b.Mods.Any(x => x.Hash == m.Hash && x.Values.SequenceEqual(m.Values)))), "2000 Divine Orbs: Life 40 to 120, Resistances 1 to 30%, and the Faces and their time stay");

        // Awakening, for every build and every belt there can be.
        bool all = true; foreach (string build in Girdle.Builds)
        {
            int[] f = [.. Girdle.OfBuild(build)]; string Up(params int[] have) => Girdle.Awakened([.. have.Select(n => f[n])]) is { } s ? string.Concat(s.Faces.Select(x => Array.IndexOf(f, x))) : "-";
            all &= f.Select(x => ItemRows.Faces[x].Rarity).SequenceEqual(["Faint", "Bright", "Radiant", "Hollow"]) && string.Join(' ', Up(0), Up(1), Up(2), Up(3), Up(0, 1), Up(0, 2), Up(0, 3), Up(1, 2), Up(1, 3), Up(2, 3), Up(0, 1, 2), Up(0, 1, 3), Up(0, 2, 3), Up(1, 2, 3)) == "1 2 3 - 12 12 13 23 23 - 123 123 123 -"; // of one build
        }
        Check(all, "the weakest Face rises to the next rarity that the belt has not, up to the highest, in all 9 builds"); string Rise(params int[] have) { var path = new List<string>(); while (Girdle.Awakened(have) is { } s) path.Add(Names(have = s.Faces)); return string.Join(" > ", path); }
        Check(Rise(FaceId.Incantation, FaceId.Volley, FaceId.Quake) == "Current+Volley+Quake > Volley+Omens+Quake > Return+Omens+Quake > Omens+Quake+Spellbow > Quake+Quiver+Spellbow > Meteor+Quiver+Spellbow", "a mixed belt, boss by boss: " + Rise(FaceId.Incantation, FaceId.Volley, FaceId.Quake));
        Check(Rise(FaceId.Quiver, FaceId.Omens, FaceId.Lance) == "Volley+Omens+Quiver > Return+Omens+Quiver > Omens+Spellbow+Quiver" && Girdle.Awakened([FaceId.Omens, FaceId.Quiver]) is null, "a Face whose next one is there already does not hold back the others: " + Rise(FaceId.Quiver, FaceId.Omens, FaceId.Lance)); Check(Girdle.Awakened([FaceId.Malice]) is null && Girdle.Awakened([FaceId.Echo]) is null, "Faces of older belts stay as they are");

        // In time. A caster's belt with all but the Hollow Face, in a character's hands.
        Item Belt(params int[] faces) => Girdle.Make(player, new Random(1), faces.Length, faces)! with { Identified = true };
        async Task For(double seconds) { for (int i = 0; i < seconds * 10 - 0.5; i++) await look(0.1); }
        Task Boss() => GameEvents.RunMonsterKilled(new(player, new(ItemRows.Keeper, "The Hollow Bearer", 80, MonsterRarity.Unique, 0, 0))); string Now() => Names(Girdle.FacesOf(items.Items(belt).First().Item));
        put(belt, Belt(FaceId.Incantation, FaceId.Current, FaceId.Omens)); await turn([]); Check(Active() == "Incantation+Current+Omens", "a belt with three Faces: " + Active());
        await For(3); await Boss(); await For(0.3); Check(Now() == "Current+Omens+Quiver" && Active() == "Incantation+Current+Omens", $"the boss dies after 3 seconds: the belt is {Now()}, and what looks stays: {Active()}");
        await For(4); Check(Active() == "Incantation+Current+Omens", "to its 8th second"); await For(0.6); Check(Active() == "Quiver", "then the new Hollow Face is there: " + Active()); await For(8.2); Check(Active() == "Current+Omens+Quiver", "and with the next waking all of it: " + Active());
        await Boss(); Check(Now() == "Current+Omens+Quiver", "another boss: nothing is left to awaken");
        // Three Hollow Faces, reached one by one.
        put(belt, Belt(FaceId.Balance, FaceId.Kinship, FaceId.Quake)); await For(17); Check(Active() == "Quake+Balance+Kinship" && mod.Faces.Of(player)!.Constant.Length == 2, "two Hollow Faces and one that rests: " + Active()); await Boss(); await For(0.3); Check(Active() == "Quake+Balance+Kinship", "the boss: the third waits"); await For(8); Check(Active() == "Meteor+Balance+Kinship" && mod.Faces.Of(player)!.Constant.Length == 3, "then three Hollow Faces: " + Active()); await For(20); Check(Active() == "Meteor+Balance+Kinship", "which never rest");
        put(belt, Belt(FaceId.Balance)); await For(0.3); Check(Active() == "Balance", "with another belt only the one it has too: " + Active()); put(belt, Belt(FaceId.Current, FaceId.Omens, FaceId.Quiver)); await For(0.3); Check(Active() == "Current+Omens+Quiver", "and back: " + Active());
        // Another belt, and none.
        await For(2); put(belt, Belt(FaceId.Longarm, FaceId.Phantoms)); await For(0.3); Check(Active() == "Current+Omens+Quiver", "another belt after 2 seconds: " + Active()); await For(6); Check(Active() == "Phantoms", "when their time is over, its Hollow Face: " + Active()); await For(8); Check(Active() == "Longarm+Phantoms", "and at the next waking its others: " + Active());
        void Off() { Saves.Atomically(() => items.Remove(belt, items.Items(belt).First().Id)); Game.MarkPlayerStats(player, PlayerStatStep.Sources); player.Pools = Game.PoolsFor(player, player.Pools.Level); }
        await For(2); Off(); await For(0.3); Check(Active() == "Longarm", "taken off: the Hollow Face goes with the belt, the other keeps its time: " + Active()); await For(4); Check(Active() == "Longarm", "still"); await For(2.5); Check(Active() == "", "until it is over"); await For(20); Check(Active() == "", "and nothing comes back");
        put(belt, Belt(FaceId.Longarm, FaceId.Phantoms)); await For(0.3); Check(Active() == "Longarm+Phantoms", "put on after a long time: " + Active()); await For(4); Off(); await For(0.2); put(belt, Belt(FaceId.Longarm, FaceId.Phantoms)); await For(0.2); Check(Active() == "Longarm+Phantoms", "off and on again in a moment"); await For(4); Check(Active() == "Phantoms", "gives no new time: " + Active());
        // Town, death, a new area.
        await For(8); var home = player.Layout; player.Use(home with { Hash = (ushort)Enumerable.Range(0, 65536).First(h => WaypointCatalog.Areas.IsTown((ushort)h)) }); mod.Faces.Enter(player); Game.RemoveTimedBuffLocked(player, ItemRows.Faces[FaceId.Longarm].Buff);
        await For(0.3); Check(mod.Faces.Looking(player) is null && mod.Faces.Of(player)!.Constant is [{ Face: FaceId.Phantoms }] && Shown(player, Row(ItemRows.Faces[FaceId.Phantoms].Buff)!.Value), "in a town only the Hollow Face looks"); player.Use(home); await For(0.3); Check(Active() == "Longarm+Phantoms", "outside it they wake: " + Active());
        uint had = player.PlayerLife; player.PlayerLife = 0; await For(0.2); Check(Active() == "" && !mod.Faces.Of(player)!.Any, "death ends all"); player.PlayerLife = had; await For(0.2); Check(Active() == "Longarm+Phantoms", "alive again, all is back");
        // An unidentified belt does not awaken, nor one from before.
        put(belt, Belt(FaceId.Incantation) with { Identified = false }); await Boss(); Check(Now() == "Incantation", "an unidentified belt does not awaken"); put(belt, Belt(FaceId.Malice)); await Boss(); Check(Now() == "Malice", "nor one from before 0.4.0");
        string said = ""; player.Commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } });
        put(belt, Belt(FaceId.Quake)); await player.Commands.RunAsync("/girdle awaken"); Check(Now() == "Meteor" && said.Contains("Hollow"), "/girdle awaken: " + said); await player.Commands.RunAsync("/girdle awaken"); Check(said.StartsWith("There is nothing"), "once more: " + said);
        foreach (string build in Girdle.Builds) { await player.Commands.RunAsync($"/girdle {build.ToLowerInvariant()} 3"); Check(said.Contains("feet"), $"/girdle {build} 3"); }
        mod.Dispose(); await Game.SendTimedBuffs(player); Check(Active() == "", "unloaded, no icon is left");
    }
}
