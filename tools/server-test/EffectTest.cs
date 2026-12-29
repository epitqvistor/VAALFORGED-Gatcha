using System.Reflection;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>Every modifier of the found Seals: a Seal with that one alone goes on the page through the window's message, and LocalExile's own code
/// must then do for the character what the line says, and not do it without the Seal. A chance is set to 100 for that, except where the odds are measured.</summary>
public static class EffectTest
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

    static object? Call(string name, object?[] args, params Type[] types) => (typeof(Game).GetMethod(name, Any, types) ?? throw new MissingMethodException(name)).Invoke(null, args);

    public static async Task Run(Player player, Func<string, Task> send, Func<string, string, Task> wish, Action<bool, string> check)
    {
        var catalog = Game.ItemsFor(player); var mods = catalog.Mods; var items = Game.ItemsOf(player); var random = new Random(11);
        var old = player.Layout; player.Use(old with { Hash = (ushort)Enumerable.Range(0, 65536).First(h => WaypointCatalog.Areas.IsTown((ushort)h)) });
        await send("""{"Slots":[-1,-1,-1,12,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,9,0,0]}""");
        IReadOnlyDictionary<uint, int> Sheet() => Game.CharacterPlayerStats(player);
        int S(uint stat) => Sheet().GetValueOrDefault(stat);
        string Id(string name) => SealRows.Affixes.Select(a => a.Id).Single(i => i.StartsWith("PetShopTestSeal" + name));
        SealRows.Affix Row(string name) => SealRows.Affixes.Single(a => a.Id == Id(name));
        Item Made(string name, int? value) => ItemCatalog.Create(catalog.ById(SealRows.Bases[name.StartsWith("Magic") ? 4 : 5].Id)!) with
        {
            ItemLevel = 83, Identified = true, Rarity = name.StartsWith("Magic") ? ItemRarity.Magic : ItemRarity.Rare,
            Mods = [mods.ById(Id(name))!.With(ModSection.Explicit, [.. Row(name).Stats.Select(s => value ?? s.Max)], random)],
        };
        var tried = new HashSet<string>();
        // What a frame of the area does after the stats changed: the states that follow them are set up again.
        void Frame()
        {
            foreach (var tick in GameEvents.AreaTick.For(player)) if (tick(player) is { } step) step(player, 1).Wait(5000);
            var asked = (System.Collections.Concurrent.ConcurrentQueue<Action<GameArea>>)typeof(GameArea).GetField("deferred", Any)!.GetValue(player.Area)!;
            while (asked.TryDequeue(out var work)) work(player.Area);
        }
        void Settle() { for (int i = 0; i < 2; i++) { Game.MarkPlayerStats(player, PlayerStatStep.Sources); Call("PlayerStatsUpdated", [player, Sheet()], typeof(Player), typeof(IReadOnlyDictionary<uint, int>)); } }
        // Runs the look at the world without the Seal, with it, and after it was taken out.
        async Task<(T Without, T With, T After)> Try<T>(string name, int? value, Func<T> look)
        {
            tried.Add(Id(name)); Settle(); T without = look(); long id = 0; int place = name.StartsWith("Magic") ? 0 : 2;
            Saves.Atomically(() => id = items.Add(0, 0, 0, Made(name, value)).Id);
            await wish("SealPut", $$"""{"Place":{{place}},"Id":{{id}}}"""); if (items.Items(90).Count != 1) check(false, name + " could not be placed");
            Settle(); T with = look();
            await wish("SealTake", $$"""{"Place":{{place}}}"""); Saves.Atomically(() => { foreach (var i in items.Items(0).ToArray()) items.Remove(0, i.Id); });
            Settle(); return (without, with, look());
        }
        void Only<T>((T Without, T With, T After) r, T without, T with, string what, bool lasts = false) => // lasts: what it gave has not run out yet
            check(Equals(r.Without, without) && Equals(r.With, with) && (lasts || Equals(r.After, without)), $"{what}: {r.Without} without, {r.With} with the Seal, {r.After} after");
        double later = 1000; double Later() => later += 100;

        try
        {
            // ---- magic
            Only(await Try("MagicOnslaught", 100, () => (bool)Call("OnslaughtOnKill", [player, Later(), false, null], typeof(Player), typeof(double), typeof(bool), typeof(SpawnedMonster))!), false, true, "a kill gives Onslaught");
            Only(await Try("MagicPhasing", 100, () => { player.PhasingUntil = double.NegativeInfinity; Game.GainPhasingOnKill(player); return Math.Round(player.PhasingUntil - Game.AreaTime(player)); }), double.NegativeInfinity, 4.0, "a kill gives Phasing for so many seconds");
            Only(await Try("MagicElusive", 100, () => { bool crit = Struck(true); Game.RetireElusive(player); return $"{crit} {Struck(false)}"; }), "False False", "True False", "a Critical Strike gives Elusive, another hit does not");
            Only(await Try("MagicArcaneSurge", 100, () => { double at = Later(); Game.ArcaneSurgeOnSpellHitLocked(player, Sheet(), at, random); return Game.ArcaneSurgeActive(player, at + 3.9) && !Game.ArcaneSurgeActive(player, at + 4.2); }), false, true, "a hit with a Spell gives Arcane Surge for 4 seconds");
            Only(await Try("MagicDoubleDamage", null, () => HitRollModifiers.From(Sheet().GetValueOrDefault).ForSkill(_ => 0, spell: false).DoubleDamageChance), 0, 6, "chance to deal Double Damage");
            Only(await Try("MagicImpale", null, () => $"{ImpaleStats.From(Sheet(), global::Program.Stats, attack: true).Chance}/{ImpaleStats.From(Sheet(), global::Program.Stats, attack: false).Chance}"), "0/0", "15/0", "chance to Impale with Attacks/Spells");
            Only(await Try("MagicWithered", 100, () => { var m = Zombie(); double at = Game.AreaTime(player); Game.WitherOnHitLocked(m, Sheet().GetValueOrDefault, at, random, player.Id); return m.Withered.Count == 1 && Math.Abs(m.Withered[0].Until - at - 2) < .01; }), false, true, "a hit inflicts Withered for 2 seconds", lasts: false);
            Only(await Try("MagicLifeOnKill", null, () => { player.PlayerLife = player.PlayerMaxLife / 2; uint had = player.PlayerLife; Recover(); return player.PlayerLife - had; }), 0u, (uint)Math.Floor(player.PlayerMaxLife * .02), $"Life recovered by a kill, of {player.PlayerMaxLife}");
            player.PlayerLife = player.PlayerMaxLife;
            Only(await Try("MagicManaOnKill", 50, () => { player.PlayerMana = 0; Recover(); return player.PlayerMana; }), 0u, (uint)Math.Floor(player.Pools.Mana * .5), $"Mana recovered by a kill at 50%, of {player.Pools.Mana}");
            Only(await Try("MagicRecoup", null, () => Math.Round(LifeRecoup(1000), 3)), 0.0, 80.0, "Life recouped from 1000 damage");
            Only(await Try("MagicFlasks", null, () => FlaskCharges.PerThreeSeconds(Sheet().GetValueOrDefault, life: true, mana: false, utility: false, lowLife: false) * 10 + FlaskCharges.PerThreeSeconds(Sheet().GetValueOrDefault, life: false, mana: false, utility: true, lowLife: false)), 0, 11, "charges every 3 seconds, Life Flask and Utility Flask");

            // ---- rare
            Only(await Try("RareExplosion", null, () =>
            {
                var dead = Zombie(0x5100001, 105); var near = Zombie(0x5100002, 110); var far = Zombie(0x5100003, 400); dead.Life = 0; uint had = near.Life, away = far.Life;
                Game.ExplodeOnKill(player, dead.ObjectId, dead, (105, 100)).Wait(5000); for (int i = 0; i < 20 && near.Life == had; i++) Thread.Sleep(20);
                string took = $"{had - near.Life}/{away - far.Life}"; foreach (uint i in new[] { dead.ObjectId, near.ObjectId, far.ObjectId }) player.Area.Monsters.Remove(i); return took;
            }), "0/0", "25/0", "a slain enemy with 500 Life hurts one beside it / one far away");
            var arrow = new GameServer.Core.Projectiles.ProjectileProfile("test");
            string Shot(bool attack) { var p = GatewayProjectileModifiers.Resolve(arrow, Sheet().GetValueOrDefault, attack); return $"{p.Count}:{p.Chain}"; }
            Only(await Try("RareAttackProjectile", null, () => $"{Shot(true)} {Shot(false)}"), "1:0 1:0", "2:0 1:0", "projectiles:chains of an Attack, of a Spell");
            Only(await Try("RareSpellProjectile", null, () => $"{Shot(true)} {Shot(false)}"), "1:0 1:0", "1:0 2:0", "projectiles:chains of an Attack, of a Spell");
            Only(await Try("RareChain", null, () => $"{Shot(true)} {Shot(false)}"), "1:0 1:0", "1:1 1:1", "projectiles:chains of an Attack, of a Spell");
            Only(await Try("RareCurse", null, () => (int)Call("CurseLimit", [player, Sheet()], typeof(Player), typeof(IReadOnlyDictionary<uint, int>))!), 1, 2, "Curses on an enemy");
            Only(await Try("RareEnduranceCharge", null, () => string.Join('/', new[] { ChargeType.Endurance, ChargeType.Frenzy, ChargeType.Power }.Select(t => ChargeMaxima.Of(t, Sheet().GetValueOrDefault)))), "3/3/3", "4/3/3", "maximum Endurance/Frenzy/Power Charges");
            Only(await Try("RareFrenzyCharge", null, () => string.Join('/', new[] { ChargeType.Endurance, ChargeType.Frenzy, ChargeType.Power }.Select(t => ChargeMaxima.Of(t, Sheet().GetValueOrDefault)))), "3/3/3", "3/4/3", "maximum Endurance/Frenzy/Power Charges");
            Only(await Try("RarePowerCharge", null, () => string.Join('/', new[] { ChargeType.Endurance, ChargeType.Frenzy, ChargeType.Power }.Select(t => ChargeMaxima.Of(t, Sheet().GetValueOrDefault)))), "3/3/3", "3/3/4", "maximum Endurance/Frenzy/Power Charges");
            Only(await Try("RareCharges", null, () => string.Join('/', new[] { ChargeType.Endurance, ChargeType.Frenzy, ChargeType.Power }.Select(t => ChargeMaxima.Of(t, Sheet().GetValueOrDefault)))), "3/3/3", "4/4/4", "maximum Endurance/Frenzy/Power Charges");
            Only(await Try("RareExtraChaos", null, () => { var d = DamageStats.Conversion(Sheet(), global::Program.Stats, attack: true).Apply(DamagePacket.Of(DamageType.Fire, 100, 100)); return $"{d[DamageType.Fire].Min}/{d[DamageType.Chaos].Min}"; }), "100/0", "100/12", "Fire/Chaos of a hit for 100 Fire Damage");
            player.PlayerMana = player.Pools.Mana;
            Only(await Try("RareLastingOnslaught", null, () => { player.PlayerMana = player.Pools.Mana; Frame(); Settle(); return Game.ChargeOnslaughtActive(player); }), false, true, "Onslaught with full Mana");
            Only(await Try("RareLastingOnslaught", null, () => { player.PlayerMana = 1; Frame(); Settle(); return Game.ChargeOnslaughtActive(player); }), false, false, "Onslaught on Low Mana");
            player.PlayerMana = player.Pools.Mana;
            Only(await Try("RareTailwind", null, () => S(Stat.HasTailwind)), 0, 0, "Tailwind without a Critical Strike");
            player.RecentEvents.Record(StatConditions.Crit, Game.AreaTime(player));
            Only(await Try("RareTailwind", null, () => $"{S(Stat.HasTailwind)} {Math.Round(Game.PlayerActionFactorFrom(player, Sheet().GetValueOrDefault) * 100)}"), "0 100", "1 108", "Tailwind and action speed in % after a Critical Strike");
            Only(await Try("RareActionSpeed", null, () => { var slowed = Sheet().ToDictionary(); slowed[Stat.ActionSpeedMinusPct] = 30; return Math.Round(Game.PlayerActionFactorFrom(player, slowed.GetValueOrDefault), 3); }), .7, 1.0, "action speed when slowed by 30%");

            Only(await Try("MagicUnholyMight", 100, () => { bool got = Game.TryGrantUnholyMight3SecondsOnKillLocked(player, Sheet(), Game.AreaTime(player), random); Settle(); return $"{got} {S(Stat.HasUnholyMight)}"; }), "False 0", "True 1", "a kill gives Unholy Might, and the character has it", lasts: true);
            check(SealRows.Magic.Concat(SealRows.Rare).All(tried.Contains) && tried.Count == 25, $"all {tried.Count} modifiers were tried, the retired one of older Seals among them");

            // The odds with the values the items really have: Onslaught at 20%.
            {
                const int kills = 20_000; int Got() => Enumerable.Range(0, kills).Count(_ => (bool)Call("OnslaughtOnKill", [player, Later(), false, null], typeof(Player), typeof(double), typeof(bool), typeof(SpawnedMonster))!);
                var odds = await Try("MagicOnslaught", null, Got); check(odds is { Without: 0, After: 0 } && Math.Abs(odds.With / (double)kills - .20) < .015, $"at 20% it comes in {odds.With / (double)kills:0.0%} of the kills");
            }

            // A real kill through LocalExile's whole kill: Onslaught, Phasing and Life with three Seals at once.
            {
                long[] ids = new long[3]; string[] names = ["MagicOnslaught", "MagicPhasing", "MagicLifeOnKill"];
                Saves.Atomically(() => { for (int i = 0; i < 3; i++) ids[i] = items.Add(0, (byte)i, 0, Made(names[i], i < 2 ? 100 : null)).Id; });
                foreach (var (place, id) in new[] { 0, 1, 3 }.Zip(ids)) await wish("SealPut", $$"""{"Place":{{place}},"Id":{{id}}}""");
                Settle();
                player.PhasingUntil = double.NegativeInfinity; player.PlayerLife = player.PlayerMaxLife / 2; uint had = player.PlayerLife; double at = Game.AreaTime(player);
                var m = Zombie(0x5100009, 105); m.Life = 0; Call("OnslaughtOnKill", [player, at, false, null], typeof(Player), typeof(double), typeof(bool), typeof(SpawnedMonster));
                await ((Task)typeof(Game).GetMethod("MonsterKilledBy", Any)!.Invoke(null, [player, m.ObjectId, m, true, true, null, false, 0u])!).WaitAsync(TimeSpan.FromSeconds(20));
                check(player.PhasingUntil - at is > 3.5 and < 4.6 && player.PlayerLife > had, $"a whole kill gives Phasing for {player.PhasingUntil - at:0.0} s and {player.PlayerLife - had} Life");
                player.Area.Monsters.Remove(m.ObjectId); foreach (int place in new[] { 0, 1, 3 }) await wish("SealTake", $$"""{"Place":{{place}}}""");
                Saves.Atomically(() => { foreach (var i in items.Items(0).ToArray()) items.Remove(0, i.Id); }); player.PlayerLife = player.PlayerMaxLife;
            }
        }
        finally { player.Use(old); await send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); }

        SpawnedMonster Zombie(uint id = 0x5100000, int x = 105)
        {
            var m = new SpawnedMonster("zombie@1", new PlayerWalk(x, 100, 1), 40, 10, 500) { ObjectId = id, Hostile = true, Variety = Game.Monsters.Find("Metadata/Monsters/Zombies/ZombieCauldron") };
            player.Area.Monsters[id] = m; return m;
        }
        // The hit goes through LocalExile's own report of it; then the character must have Elusive, its stat and its speed.
        bool Struck(bool critical)
        {
            int speed = S(Stat.BaseMovementVelocityPlusPct); var m = Zombie();
            Game.HitLandedLocked(player, m, critical, spell: false, skill: null, CombatActors.Self); Settle();
            return S(Stat.AffectedByElusive) == 1 && S(Stat.BaseMovementVelocityPlusPct) - speed is 29 or 30 && player.ElusiveUntil - Game.AreaTime(player) is > 4.9 and < 5.1;
        }
        void Recover() { S(1); Game.ConfigureLeech(player, k => S(k), false); Game.RecoverOnKill(player, Zombie()); }
        double LifeRecoup(int damage) => (double)typeof(Game).Assembly.GetTypes().Concat(typeof(Player).Assembly.GetTypes()).Select(t => t.GetMethod("LifeRecoupOf", Any)).First(m => m is not null)!.Invoke(null, [(Func<uint, int>)(k => S(k)), DamagePacket.Of(DamageType.Physical, damage, damage)])!;
    }
}
