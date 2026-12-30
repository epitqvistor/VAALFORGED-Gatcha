using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The Hollow Reliquary without the game: its groups, whose deaths give shards, the count, and the object after the boss.</summary>
public static class HollowTest
{
    public static async Task Run(Player first, Func<Player> make, PetShopTestMod mod, Func<string, string, Task> wish, Action<bool, string> check)
    {
        Player player = first; Check = check;
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
        object reliquary = typeof(PetShopTestMod).GetField("_reliquary", any)!.GetValue(mod)!;
        Type type = reliquary.GetType();
        type.GetField("Pause", any)!.SetValue(reliquary, 50);
        object? RunNow() { object?[] a = [player.Instance, null]; object table = type.GetField("_runs", any)!.GetValue(reliquary)!; return (bool)table.GetType().GetMethod("TryGetValue")!.Invoke(table, a)! ? a[1] : null; }
        T Of<T>(string name) => (T)(RunNow()!.GetType().GetField(name, any)?.GetValue(RunNow()) ?? RunNow()!.GetType().GetProperty(name, any)!.GetValue(RunNow()))!;
        int Shards() => (int)type.GetMethod("ShardsOf", any)!.Invoke(null, [player])!;
        string said = "";
        var commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } });
        async Task Say(string line) => await commands.RunAsync("/hollow " + line).WaitAsync(TimeSpan.FromSeconds(20));

        // The rolls.
        var rng = new Random(3);
        // What our own atlas tree writes on a map.
        Reliquary.RoadGift gift = Reliquary.RoadGift.Read("40;100;-30"), none = Reliquary.RoadGift.None;
        check(gift == new Reliquary.RoadGift(.4, 2, .7), "the tree's note is read: +40% chance, twice the shards, 30% fewer Hollowed");
        check(((string?[])[null, "", "1;2", "a;b;c", "1;2;3;4", "5000;0;0", "0;-100;0"]).All(n => Reliquary.RoadGift.Read(n) == none), "a missing or broken note changes nothing");
        { Random one = new(5), two = new(5); double once = Enumerable.Range(0, 20000).Average(_ => Reliquary.Roll(MonsterRarity.Rare, one, UpgradeRules.None)), twice = Enumerable.Range(0, 20000).Average(_ => Reliquary.Roll(MonsterRarity.Rare, two, UpgradeRules.None, gift.Shards)); check(Math.Abs(twice / once - 2) < .02, $"twice the shards: {once:0.00} becomes {twice:0.00}"); }
        double Average(MonsterRarity r, out int least, out int most) { int[] n = [.. Enumerable.Range(0, 20000).Select(_ => Reliquary.Roll(r, rng, UpgradeRules.None))]; (least, most) = (n.Min(), n.Max()); return n.Average(); }
        double normal = Average(MonsterRarity.Normal, out int n0, out int n1), magic = Average(MonsterRarity.Magic, out int m0, out int m1), rare = Average(MonsterRarity.Rare, out int r0, out int r1);
        check(normal < magic && magic < rare && (n0, n1, m0, m1, r0, r1) == (0, 1, 0, 2, 4, 6), $"shards by rarity: {normal:0.00}, {magic:0.00}, {rare:0.00} on average");
        check(Average(MonsterRarity.Unique, out _, out _) == 0, "a unique monster gives none");
        double map = 60 * (.67 * normal + .25 * magic + .08 * rare); check(map is > 45 and < 52, $"a whole map gives {map:0.0} on average");

        // A map.
        var old = player.Layout; var instance = player.Instance;
        ushort hash = (ushort)Enumerable.Range(0, 65536).First(h => global::Game.MapDevices.IsMapArea((ushort)h) && global::Game.MapDevices.IsRandomLeagueMapArea((ushort)h));
        AreaPopulated Area(params (int, int)[] taken) => new(player, 83, 4711, taken);
        bool Walk(int x, int y) => x is > 4 and < 595 && y is > 4 and < 595;
        void Put(InstanceState? to) => typeof(Player).GetProperty("Instance")!.SetValue(player, to);
        void Enter(ushort h, string id) { Put(new InstanceState()); player.Use(old with { Hash = h, Id = id, GridW = 600, GridH = 600, SpawnX = 40, SpawnY = 40, Walkable = Walk }); player.Connection.PlayerSent = true; }
        try
        {
            await GameEvents.RunAreaPopulated(Area()); check(RunNow() is null, "nothing in a hideout");
            Enter(hash, "MapWorldsStrand");
            check(global::Game.AllowsRandomLeagueEncounters(player), "the test map allows league monsters");
            await GameEvents.RunAreaPopulated(Area((300, 300)));
            check(RunNow() is not null, "the mechanic is in a map"); if (RunNow() is null) return;
            uint[] ids = [.. Of<HashSet<uint>>("Alive")];
            var ours = ids.Select(i => player.Area.Monsters[i]).ToArray();
            int Count(MonsterRarity r) => ours.Count(m => m.Rarity == r);
            check(ids.Length == 60 && Count(MonsterRarity.Normal) > Count(MonsterRarity.Magic) && Count(MonsterRarity.Magic) > Count(MonsterRarity.Rare) && Count(MonsterRarity.Rare) > 0, $"sixty, by chance: {Count(MonsterRarity.Normal)} normal, {Count(MonsterRarity.Magic)} magic, {Count(MonsterRarity.Rare)} rare");
            var spots = ours.Select(m => m.Walk.Position(0)).ToArray(); check(spots.All(p => Walk(p.X, p.Y)), "all stand on free ground");
            double closest = spots.SelectMany((a, i) => spots.Skip(i + 1).Select(b => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)))).Min(); check(closest >= 25, $"no two closer than {closest:0} cells");
            int[] quarters = [.. spots.GroupBy(p => (p.X < 300, p.Y < 300)).Select(g => g.Count())]; check(quarters.Length == 4 && quarters.Min() >= 7, $"all over the map: {string.Join(", ", quarters)} in its quarters");
            var order = ours.Select(m => m.Rarity).ToArray(); check(Enumerable.Range(1, 59).Count(i => order[i] != order[i - 1]) > 15, "the rarities are mixed");
            check(ours.All(m => global::Game.MonsterNoticeRange(m) == 70 && m.AggroRange == 135), "all notice at 70 cells and follow to 135");
            await Alive(player, ours, ids);
            await GameEvents.RunAreaPopulated(Area()); check(Of<HashSet<uint>>("Alive").Count == 60, "not twice in one map");

            // Shards.
            Task Kill(uint id, MonsterRarity r, int x = 100, int y = 100) => GameEvents.RunMonsterKilled(new(player, new("x", "x", 83, r, x, y) { ObjectId = id }));
            uint Id(MonsterRarity r) => ids.First(i => player.Area.Monsters[i].Rarity == r && Of<HashSet<uint>>("Alive").Contains(i));
            await Say("reset"); await Kill(999999, MonsterRarity.Rare); check(Shards() == 0, "another monster of the map gives none");
            uint big = Id(MonsterRarity.Rare); await Kill(big, MonsterRarity.Rare); int one = Shards(); check(one is >= 4 and <= 6, $"a rare one gives {one}");
            await Kill(big, MonsterRarity.Rare); check(Shards() == one, "never twice for the same monster");
            foreach (uint id in ids) await Kill(id, player.Area.Monsters[id].Rarity); int all = Shards(); check(all is >= 20 and <= 100, $"all sixty give {all}");
            check(Of<uint>("Cube") == 0, "no Reliquary before the boss");
            await Say("");

            // The boss, told in the order LocalExile may tell it.
            Task done = GameEvents.RunMapCompleted(player); await Kill(777777, MonsterRarity.Unique, 420, 380); await done; await GameEvents.RunMapCompleted(player);
            check(Shards() == all, "the boss gives none"); for (int i = 0; i < 60 && Of<uint>("Cube") == 0; i++) await Task.Delay(50);
            uint cube = Of<uint>("Cube"); check(cube != 0, "the Reliquary appears after the boss"); var at = Of<(int X, int Y)>("CubeAt");
            double away = Math.Sqrt(Math.Pow(at.X - 420, 2) + Math.Pow(at.Y - 380, 2)); check(away is >= 9 and <= 25 && Walk(at.X, at.Y), $"{away:0} cells from the boss, on free ground");
            const string own = "Metadata/MiscellaneousObjects/Mods/vaalforged-pet-shop-test/HollowReliquary", stock = "Metadata/MapDevices/PuzzleCubeMapDevice/PuzzleCubeMapDeviceButtonMagma";
            check(Of<string>("Kind") == own, $"it is the mod's own object ({Of<string>("Kind")})");
            check(QuestObjectTypes.Find(own)?.Components.SequenceEqual(QuestObjectTypes.Find(stock)!.Components) == true, "the client reads the same parts of it as of the stock object it took the place of");
            await wish("PetsAsk", "{}"); check(Of<uint>("Cube") == cube && Shards() == all, "entering the map again changes nothing");

            // Using it.
            async Task<bool> Use(uint id) => await GameEvents.AnyObjectUse(player, new(id, 0, 1, 0), global::Game.AreaTime(player)).WaitAsync(TimeSpan.FromSeconds(20));
            player.Walk.Teleport(at.X + 4, at.Y, global::Game.AreaTime(player)); check(await Use(cube), "a click on it is ours"); check(!await Use(cube + 500000), "a click on something else is not"); check(Shards() == all, "it takes nothing yet");

            // The next map: at most forty come along.
            await Say("give 100"); check(Shards() == all + 100, "/hollow give"); player = make(); Enter(hash, "MapWorldsStrand"); await GameEvents.RunAreaPopulated(Area()); check(Shards() == 40, $"forty come along to the next map ({Shards()})");
            // Nobody is there when the Reliquary should appear.
            player.LeavingArea = true; await GameEvents.RunMapCompleted(player); await Task.Delay(300); check(Of<uint>("Cube") == 0, "it waits while nobody is there"); player.LeavingArea = false;
            await ((Task)type.GetMethod("ArrivedAsync", any)!.Invoke(reliquary, [player])!); check(Of<uint>("Cube") != 0, "and appears when someone comes back");

            // ---- the upgrades
            var mechanic = (Reliquary)reliquary; var dice = new Random(9);
            int Missed() => UpgradeBook.Of(player).Missed;
            void Tree(params string[] names) // these nodes with the ways to them
            {
                HashSet<int> taken = []; foreach (string name in names) taken.UnionWith(Upgrades.WayTo(taken, TreeTest.Id(name)));
                UpgradeBook.Change(player, _ => new(4000, 6, [.. taken.Select(i => Upgrades.All[i].Id)], 0, 0));
                if (UpgradeBook.Taken(player).Count != taken.Count) throw new InvalidOperationException("the test's tree is not sound");
            }
            async Task Map(int seed = 4711) { player = make(); Enter(hash, "MapWorldsStrand"); await GameEvents.RunAreaPopulated(Area() with { Seed = seed }); commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } }); }
            int Total() => UpgradeBook.Of(player).Total;
            uint[] Of3(MonsterRarity r) => [.. Of<HashSet<uint>>("Alive").Where(i => player.Area.Monsters[i].Rarity == r)];

            // The chance of a map.
            mechanic.Always = false;
            double Share(UpgradeRules rules, int missed = 0) => Enumerable.Range(0, 20000).Count(i => mechanic.Lands(Area() with { Seed = i * 7919 }, rules, missed)) / 20000.0;
            check(Math.Abs(Share(UpgradeRules.None) - .25) < .01, "without upgrades a quarter of all maps");
            check(Math.Abs(Share(TreeTest.Rules("The Long Fast")) - .125) < .01, "with The Long Fast an eighth"); check(Math.Abs(Share(TreeTest.Rules("Patient Guest"), 3) - .37) < .01, "Patient Guest after three maps without it: 37%");
            Tree(); int miss = Enumerable.Range(0, 99).First(i => !mechanic.Lands(Area() with { Seed = i }, UpgradeRules.None, 0)), hit = Enumerable.Range(0, 99).First(i => mechanic.Lands(Area() with { Seed = i }, UpgradeRules.None, 0));
            await Map(miss); check(RunNow() is null && Missed() == 1, "a map without it is counted"); await Map(miss); check(Missed() == 2, "and the next"); await Map(hit); check(RunNow() is not null && Missed() == 0, "until it appears");
            mechanic.Always = true; await Map(miss); check(RunNow() is not null, "the setting: in every map");

            // More Hollowed, and more of their shards.
            check(Of<int>("Placed") == 60, "without upgrades sixty of them");
            Tree("They Gather"); double more = 60 * UpgradeBook.Now(player).Hollowed; await Map(); check(Of<int>("Placed") == (int)more || Of<int>("Placed") == (int)more + 1, $"They Gather: {Of<int>("Placed")} for {more:0.0}");
            UpgradeRules chains = TreeTest.Rules("Dragged in Chains"), ash = TreeTest.Rules("Crowned in Ash");
            int[] rolls = [.. Enumerable.Range(0, 20000).Select(_ => Reliquary.Roll(MonsterRarity.Magic, dice, chains))]; check(rolls.Min() == 1 && rolls.Max() == 2 && Math.Abs(rolls.Average() - 1.5) < .02, "Dragged in Chains: Magic ones always give one or two");
            rolls = [.. Enumerable.Range(0, 20000).Select(_ => Reliquary.Roll(MonsterRarity.Rare, dice, ash))]; check(rolls.Min() == 6 && rolls.Max() == 8, "Crowned in Ash: Rare ones give six to eight");
            rolls = [.. Enumerable.Range(0, 20000).Select(_ => Reliquary.Roll(MonsterRarity.Rare, dice, TreeTest.Rules("The Buried Host")))]; check(Math.Abs(rolls.Average() - 7.5) < .05, $"The Buried Host: half as many again ({rolls.Average():0.00})");

            // Every shard counts for the points, and a map keeps its tree.
            Tree(); await Map(); await Say("reset"); int had = Total(); foreach (uint id in Of3(MonsterRarity.Rare)) await Kill(id, MonsterRarity.Rare);
            check(Shards() > 0 && Total() == had + Shards(), $"all {Shards()} are counted for the points"); int won = Shards(); await Say("give 200"); check(Total() == had + won + 200, "those of /hollow give too"); await Say("reset"); check(Total() == had + won + 200, "/hollow reset takes none of them");
            Tree("Crowned in Ash"); await Say("start"); foreach (uint id in Of3(MonsterRarity.Magic)) await Kill(id, MonsterRarity.Magic); check(UpgradeBook.For(player, Of<string>("Key")) == UpgradeRules.None, "changed meanwhile, this map keeps the tree it was entered with");
            Tree("Kept Warm"); await Say("give 200"); await Map(); check(Shards() == 60, $"Kept Warm: {Shards()} come along"); Tree(); await Map(); check(Shards() == 40, "without it forty again");

            // Come to Hand.
            Tree("Come to Hand"); await Map(); UpgradeRules hand = UpgradeBook.For(player, Of<string>("Key"));
            foreach (uint id in Of3(MonsterRarity.Normal).Concat(Of3(MonsterRarity.Magic)).Concat(Of3(MonsterRarity.Rare).Skip(4))) await Kill(id, MonsterRarity.Normal);
            uint[] left = Of3(MonsterRarity.Rare); await Say("reset"); had = Total(); await GameEvents.RunMapCompleted(player);
            double least = left.Length * (4 + hand.RareMore) * .3, most = left.Length * (6 + hand.RareMore) * hand.Shards * .3 + 2;
            check(left.Length > 0 && Shards() >= (int)least && Shards() <= most && Total() == had + Shards(), $"Come to Hand: {Shards()} from {left.Length} Rare ones that still live");
            int given = Shards(); await Kill(left[0], MonsterRarity.Rare); check(Shards() == given, "slain afterwards they give nothing more");
            Player two = make(); two.Character.Name = "PetOther"; typeof(Player).GetProperty("Instance")!.SetValue(two, player.Instance); two.Use(player.Layout); two.Connection.PlayerSent = true;
            await GameEvents.RunMonsterKilled(new(two, new("x", "x", 83, MonsterRarity.Rare, 100, 100) { ObjectId = left[1] })); check(Reliquary.ShardsOf(two) >= 4, "to another player without the upgrade they still do");
            Tree(); UpgradeBook.Change(player, _ => UpgradeSave.Empty);

            // ---- the rest of our own atlas tree's words
            check(Reliquary.RoadPact.Read("1;10;1;5;4;60;40") == new Reliquary.RoadPact(1, 10, true, 5, 4, 60, 40) && ((string?[])[null, "", "1;2;3", "1;2;3;4;5;6;x", "1;2;3;4;5;6;7;8", "-1;10;1;5;4;60;40", "1;10;1;5;4;5000;40"]).All(n => Reliquary.RoadPact.Read(n) == default), "the tree's second note is read, and a missing or broken one changes nothing");
            MapDevice.MapArea area = (MapDevice.MapArea)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(MapDevice.MapArea)); area = area with { Hash16 = hash };
            void Noted(string hollow, string more) { player = make(); Enter(hash, "MapWorldsStrand"); player.Instance!.OpenedWith(new MapDevice.Run(player.Character.Name, area, MapMods.None) { ContentData = new Dictionary<string, string> { [Reliquary.RoadGift.Note] = hollow, [Reliquary.RoadPact.Note] = more } }); }
            HashSet<uint> Living() => Of<HashSet<uint>>("Alive"); int Stat_(uint id, uint stat) => player.Area.Monsters[id].Mods.Effects[stat];
            mechanic.Always = false; Noted("0;0;0", "1;10;0;0;0;0;0");
            check(Math.Abs(Share(UpgradeRules.None, 0) - .25) < .01 && Math.Abs(Share(UpgradeRules.None, 6) - .31) < .01 && Math.Abs(Share(UpgradeRules.None, 40) - .35) < .01, "each map without it gives the next 1% more, up to 10%");
            Noted("-90;0;0", "1;10;0;0;0;0;0"); check(Share(UpgradeRules.None, 40) == 0, "Straight to the Throne: never");
            mechanic.Always = true; Noted("0;0;0", "0;0;1;5;4;60;40"); await GameEvents.RunAreaPopulated(Area()); int stood = Living().Count;
            check(stood == 60 && Living().All(i => Stat_(i, Stat.MonsterDifficultyTankinessPlusPct) == 60 && Stat_(i, Stat.MonsterDamagePlusPctFinalFromAzmeriDust) == 40), "every Hollowed has 60% Toughness and 40% more Damage"); { uint other = await global::Game.SpawnMonster(player, global::Game.Monsters.Find(Reliquary.Common)!, 83, MonsterRarity.Normal, 300, 300, log: false, alone: false, bulk: true); check(Stat_(other, Stat.MonsterDifficultyTankinessPlusPct) == 0, "a monster of the same kind that is none of them has not"); player.Area.Monsters.Remove(other); }
            async Task Fell(uint id, MonsterRarity r) { var where = player.Area.Monsters[id].Walk.Position(0); await GameEvents.RunMonsterKilled(new(player, new("x", "x", 83, r, where.X, where.Y) { ObjectId = id })); }
            HashSet<uint> first60 = [.. Living()]; foreach (uint id in first60.Take(4)) await Fell(id, MonsterRarity.Normal); check(Living().Count == 56, "four slain call nobody"); await Fell(first60.ElementAt(4), MonsterRarity.Normal); uint called = Living().Except(first60).SingleOrDefault();
            check(Living().Count == 56 && called != 0 && Stat_(called, Stat.MonsterDifficultyTankinessPlusPct) == 60 && Walk(player.Area.Monsters[called].Walk.Position(0).X, player.Area.Monsters[called].Walk.Position(0).Y), "the fifth calls another, as tough as they");
            int slain = 5; List<int> sums = []; while (Living().Count > 1) { await Fell(Living().First(), MonsterRarity.Normal); slain++; } slain++; await Say("reset"); await Fell(Living().Single(), MonsterRarity.Rare); int lastOne = Shards();
            check(slain == 64 && Living().Count == 0 && Of<int>("Called") == 4, $"four are called in a map, {slain} slain"); check(lastOne is >= 8 and <= 12, $"the last one, a Rare one, drops twice as many: {lastOne}");
            Noted("0;0;0", "0;0;0;0;0;0;0"); await GameEvents.RunAreaPopulated(Area()); check(Living().All(i => Stat_(i, Stat.MonsterDifficultyTankinessPlusPct) == 0 && Stat_(i, Stat.MonsterDamagePlusPctFinalFromAzmeriDust) == 0), "without those passives they are as they were");
            foreach (uint id in Living().Skip(1).ToArray()) await Fell(id, MonsterRarity.Normal); await Say("reset"); await Fell(Living().Single(), MonsterRarity.Rare); check(Shards() is >= 4 and <= 6 && Living().Count == 0, "and the last one drops as any other");
        }
        finally { player = first; player.Use(old); Put(instance); }
    }

    /// <summary>Strolling, and LocalExile's own AI over them: the player far away, then sixty cells from one of them.</summary>
    static async Task Alive(Player player, SpawnedMonster[] ours, uint[] ids)
    {
        double Now() => global::Game.AreaTime(player);
        static double Far((int X, int Y) a, (int X, int Y) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
        var tick = new GameEvents.AreaTickRunner(player);
        // As in the game: those more than seven tiles from the player are created asleep, and the area wakes them when the player comes.
        bool Close(SpawnedMonster m) => global::Game.InWakeZone(m.Walk.Position(Now()), player.Walk.Position(Now()));
        Check(ours.All(m => m.Asleep != Close(m)), $"{ours.Count(m => m.Asleep)} far ones are created asleep, the near ones awake");
        foreach (var m in ours) m.Asleep = false;
        ours[0].Asleep = true; ours[1].Aggro = true;
        var start = ours.Select(m => m.Walk.Position(Now())).ToArray(); double farthest = 0; bool ground = true; var moved = new HashSet<int>();
        for (int i = 0; i < 100; i++)
        {
            await tick.Run(.1).WaitAsync(TimeSpan.FromSeconds(10)); await Task.Delay(100);
            for (int k = 0; k < ours.Length; k++)
            {
                var at = ours[k].Walk.Position(Now()); double d = Far(at, start[k]); farthest = Math.Max(farthest, d); if (d > 5) moved.Add(k);
                ground &= player.Layout.WalkableFor(at.X, at.Y, 0);
            }
        }
        Check(moved.Count >= 50, $"{moved.Count} of 60 walked about within ten seconds"); Check(!moved.Contains(0) && !moved.Contains(1), "not the sleeping one, nor the one that has noticed somebody");
        Check(farthest <= 47 && ground, $"never farther than {farthest:0} cells from their place, always on free ground");
        ours[0].Asleep = false; ours[1].Aggro = false;

        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        var pass = typeof(global::Game).GetNestedType("MonsterAiPass", any)!.GetMethods(any).First(m => m.Name == "Run" && m.GetParameters().Length == 5);
        var cadence = new MonsterAiCadence(); var back = player.Walk.Position(Now());
        bool Notices(SpawnedMonster m, int away)
        {
            foreach (var o in ours) o.Aggro = false;
            var at = m.Walk.Position(Now()); int side = at.X > 300 ? -1 : 1;
            player.Walk.Teleport(at.X + side * away, at.Y, Now());
            pass.Invoke(null, [player, cadence, Now(), false, null]); return m.Aggro;
        }
        foreach (MonsterRarity r in new[] { MonsterRarity.Normal, MonsterRarity.Magic, MonsterRarity.Rare })
        {
            var m = ours.First(o => o.Rarity == r); m.Walk.StopAt(Now());
            bool far = Notices(m, 90), near = Notices(m, 60);
            Check(!far && near, $"LocalExile's AI: a {r} one ignores a player at 90 cells ({far}) and goes for them at 60 ({near})");
        }
        var stock = global::Game.Monsters.Find("Metadata/Monsters/LeagueDelve/ProtoVaalWarrior")!;
        uint id = await global::Game.SpawnMonster(player, stock, 83, MonsterRarity.Normal, 300, 300, log: false, alone: false, bulk: true); var plain = player.Area.Monsters[id]; plain.Walk.StopAt(Now());
        Check(!Notices(plain, 60), "the stock one stood still at 60 cells: the fault in 0.18.0"); player.Area.Monsters.Remove(id);
        foreach (var o in ours) o.Aggro = false;
        player.Walk.Teleport(back.X, back.Y, Now());
    }
    static Action<bool, string> Check = (_, _) => { };
}
