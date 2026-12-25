using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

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
        var roll = type.GetMethod("Roll", any)!; var rng = new Random(3);
        double Average(MonsterRarity r, out int least, out int most) { int[] n = [.. Enumerable.Range(0, 20000).Select(_ => (int)roll.Invoke(null, [r, rng])!)]; (least, most) = (n.Min(), n.Max()); return n.Average(); }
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
