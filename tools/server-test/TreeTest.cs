using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The upgrades of the Reliquary: the nodes, what they change, what a character saves, and the answers to their window.</summary>
public static class TreeTest
{
    static Action<bool, string> check = null!;

    internal static int Id(string name) => Array.FindIndex(Upgrades.All, n => n.Name == name) is >= 0 and int at ? at : throw new ArgumentException(name);

    public static async Task Run(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish, Action<bool, string> to)
    {
        check = to;
        Nodes();
        Values();
        Book(player);
        await Desk(player, wish);
    }

    static void Nodes()
    {
        var all = Upgrades.All;
        check(all.Length == 131 && all.Count(n => n.Beneath) == 9 && all.Count(n => n.Kind == 'K') == 25, "131 nodes, 9 beneath, 25 keystones");
        check(all.Select(n => n.Id).Distinct().Count() == 131 && Upgrades.Built.Count == 38 && Upgrades.Built.All(b => all.Any(n => n.Name == b)), "ids differ; every built name is on the tree");
        check(all.Select((n, i) => n.Links.All(l => l == -1 || all[l].Links.Contains(i))).All(x => x) && all.All(n => n.Links.Length > 0 && n.Lines.Length > 0), "links go both ways; no node without a link or a line");
        check(Upgrades.Points(99) == 0 && Upgrades.Points(100) == 1 && Upgrades.Points(1_000_000) == 40, "a point for every 100 shards, 40 at most");
        check(Enumerable.Range(0, Upgrades.All.Length).Where(i => all[i].Arm == "The Hoard").All(i => !Upgrades.Open(i)), "the Hoard is closed until its chests are built");
        check(Upgrades.Open(Id("The Open Palm")) && !Upgrades.Open(Id("The Second Hunger")) && !Upgrades.Open(Id("The Open Door")), "what is not built is open only as a way");

        int[] way = Upgrades.WayTo(new HashSet<int>(), Id("The Long Fast"));
        check(way.Length > 3 && way[^1] == Id("The Long Fast") && all[way[0]].Links.Contains(-1), $"the way to The Long Fast has {way.Length} nodes");
        check(Upgrades.Sound(way.ToHashSet(), way.Length, 0) && !Upgrades.Sound(way.ToHashSet(), way.Length - 1, 0) && !Upgrades.Sound(new HashSet<int> { way[^1] }, 40, 0), "a whole way; not beyond the points; none hanging alone");
        check(Upgrades.WayTo(way[..2].ToHashSet(), way[^1]).SequenceEqual(way[2..]) && Upgrades.WayTo(new HashSet<int>(), Id("The Open Door")).Length == 0, "a way goes on from what is taken, and never to what is closed");
        check(!Upgrades.MayRemove(way.ToHashSet(), way[0]) && Upgrades.MayRemove(way.ToHashSet(), way[^1]), "a needed node stays");
        int host = Id("The Buried Host");
        check(!Upgrades.Sound(new HashSet<int> { host }, 40, 0) && Upgrades.Sound(new HashSet<int> { host }, 0, 1), "beneath costs Hollow Points only");
        check(!Upgrades.Sound(new HashSet<int> { Upgrades.All.Length }, 40, 6) && !Upgrades.Sound(new HashSet<int> { -1 }, 40, 6), "no node that is not there");

        check(Upgrades.Mend([.. way.Skip(1).Select(i => all[i].Id), "door-99", ""], 40, 0).Count == 0, "mended: what hangs alone or is unknown is left out");
        check(Upgrades.Mend(way.Select(i => all[i].Id), 3, 0).SetEquals(way[..3]), "mended: no more than the points");
        check(Upgrades.Mend(way.Reverse().Select(i => all[i].Id), 40, 0).SetEquals(way), "mended: in whatever order they were saved");
    }

    internal static UpgradeRules Rules(params string[] names) => UpgradeRules.Of(names.Select(Id));
    static bool Is(double got, double want, double off = 1e-9) => Math.Abs(got - want) <= off;

    static void Values()
    {
        check(UpgradeRules.Of([]) == UpgradeRules.None, "no nodes: today's mechanic");
        foreach (string name in Upgrades.All.Select(n => n.Name).Distinct())
            check(UpgradeRules.Of([Id(name)]) != UpgradeRules.None == Upgrades.Built.Contains(name), $"{name} {(Upgrades.Built.Contains(name) ? "does something" : "is not built and does nothing")}");
        check(Rules("The Long Fast") is { Cost: 8, FirstFree: 10, Skull: 2 }, "The Long Fast: ten free Draws, then the usual price, and the Red Skull twice as likely");
        check(Is(Rules("The Long Fast", "Red Skull").Skull, 1.84), "which the nodes against the Red Skull soften");
        check(Rules("Empty Promise").Cost == 10 && Rules("Empty Promise", "Unpaid Debt", "Steady Hand").Cost == 4 && Rules("Empty Promise", "The Long Fast").Cost == 10, "Empty Promise: a draw costs 2 more, before it is halved");
        check(Rules("Steady Hand", "Unpaid Debt").Cost == 3 && Rules("Unpaid Debt").Cost == 4 && Rules("Steady Hand").Cost == 7, "the order of the cost");
        check(Is(UpgradeRules.None.ChanceOfMap(.25, 9), .25) && Is(Rules("Patient Guest", "The Long Fast").ChanceOfMap(.25, 3), .185) && Is(Rules("The Long Fast").ChanceOfMap(.25, 0), .125) && Rules("Patient Guest").ChanceOfMap(.25, 99) == 1, "the chance of a map");
        check(Is(Rules("Reliquary Chance", "A Foot in the Door").ChanceOfMap(.25, 0), .5), "+5% and +20% of a map");
        HashSet<int> door = []; foreach (int i in Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Name is "Reliquary Chance" or "A Foot in the Door")) door.UnionWith(Upgrades.WayTo(door, i));
        check(Upgrades.Sound(door, 40, 0) && UpgradeRules.Of(door).ChanceOfMap(.25, 0) == 1, $"The Door, {door.Count} nodes without a keystone: the Reliquary is in every map");
        check(door.All(i => Upgrades.All[i].Kind != 'K') && Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Name == "Reliquary Chance").All(i => UpgradeRules.Of(door.Where(n => n != i)).ChanceOfMap(.25, 0) < 1), "and none of them is too many");
        check(Is(Rules("Stirring", "The Torn Veil").Stirring, 2.10), "Stirring first, then the Torn Veil");
        check(Rules("Hollowed", "They Gather", "The Buried Host") is var host && Is(host.Hollowed, 1.63) && Is(host.Shards, 1.5), "more Hollowed are added up");
        UpgradeRules coin = Rules("Nothing but Coin", "Golden Shell", "Fine Steel", "The Missing Card", "Counted Twice", "Scarabs");
        check(Is(coin.TwiceCurrency, .48) && coin is { TwiceScarab: 0, TwiceUnique: 0, FullSet: 0, TwiceCard: 0, OnlyCoin: true } && Is(coin.CoinStack, 1.545), "Nothing but Coin turns the other kinds' nodes into stacks");
        check(Is(Rules("Dealt Cards", "A Thicker Deck").CardShare, 1.55) && Rules("Dealt Cards") is { OnlyCards: false, CardRarity: 0 }, "more cards among the rewards");
        UpgradeRules hand = Rules("Dead Man's Hand", "Dealt Cards", "A Thicker Deck", "Counted Twice", "Golden Shell", "Fine Steel", "Scarabs", "Divination Cards", "The Missing Card");
        check(hand is { OnlyCards: true, OnlyCoin: false, CardShare: 1 } && Is(hand.CardRarity, .55) && Is(hand.TwiceCard, .86) && Is(hand.FullSet, .08), "Dead Man's Hand: what helps other kinds doubles cards, what brings cards makes them rarer");
        UpgradeRules both = Rules("Dead Man's Hand", "Nothing but Coin", "Golden Shell", "The Missing Card", "Dealt Cards");
        check(both is { OnlyCards: true, OnlyCoin: true } && Is(both.TwiceCard, .40) && Is(both.TwiceCurrency, .15) && Is(both.FullSet, .08) && Is(Rules("Nothing but Coin", "Dealt Cards").CoinStack, 1.545), "with Nothing but Coin each keeps its own; there too no node does nothing");
        check(Rules("Loaded Bones", "Wager", "One More Time") is { Wagers: 3 } bones && Is(bones.WagerWin, .55), "Wagers are won more often, and one more is allowed");
        check(Rules("Empty Promise") is { TwiceAll: true } none && Is(none.Empty, 1 / 3.0), "Empty Promise");
        int[] skulls = [.. Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Name == "Red Skull")];
        check(Is(UpgradeRules.Of(skulls).Skull, Math.Max(0, 1 - .08 * skulls.Length)), $"{skulls.Length} nodes against the Red Skull");
        var rng = new Random(1);
        check(Is(Enumerable.Range(0, 200_000).Average(_ => UpgradeRules.Round(1.03, rng)), 1.03, .003) && UpgradeRules.Round(4, rng) == 4 && UpgradeRules.Round(0, rng) == 0, "small shares are rounded by chance");
    }

    /// <summary>Any sound set of so many nodes above, without some.</summary>
    internal static int[] Grow(int many, params int[] not)
    {
        List<int> got = [];
        while (got.Count < many)
            got.Add(Enumerable.Range(0, Upgrades.All.Length).First(i => Upgrades.Open(i) && !Upgrades.All[i].Beneath && !got.Contains(i) && !not.Contains(i) && Upgrades.All[i].Links.Any(l => l == -1 || got.Contains(l))));
        return [.. got];
    }

    /// <summary>Puts so many Voidstones into the Atlas.</summary>
    static void Stones(Player player, int count) => MapBossFights.UpdateCachedVoidstoneMask(Game.PersonalStashOf(player), [.. MapBossFights.Current.Stones.OrderBy(s => s.Slot).Take(count).Select((s, i) => new InventoryItem((uint)i + 1, 0, 0, new Item(ItemCatalog.ComputeHash32(s.ItemId), [], 0)))], Game.ItemsFor(player));

    internal static void Fresh(Player player, int points = 0, int reborn = 0) => UpgradeBook.Change(player, _ => new(points * 100, reborn, [], 0, 0));

    static void Book(Player player)
    {
        Fresh(player);
        UpgradeBook.Gather(player, 2750);
        check(UpgradeBook.Of(player).Total == 2750 && UpgradeBook.Points(player) == 27, "gathered shards are counted");
        check(UpgradeBook.Take(player, [Id("The Long Fast")]) == "That upgrade cannot be reached.", "no jumping");
        check(UpgradeBook.Take(player, [Id("Something Remains")]) == "That upgrade is not built yet." && UpgradeBook.Take(player, [999]) == "That upgrade is not built yet.", "nothing unbuilt, nothing unknown");
        check(UpgradeBook.Rebirth(player) == "Allocate 20 points first.", "no rebirth without nodes");
        check(UpgradeBook.Take(player, Grow(28)) == "Not enough points." && UpgradeBook.Of(player).Taken.Length == 0, "28 nodes are too many");
        int[] some = Grow(19); UpgradeBook.Take(player, some); check(UpgradeBook.Rebirth(player) == "Allocate 20 points first.", "nor with nineteen");
        int[] twenty = Grow(20);
        check(UpgradeBook.Take(player, twenty) == "" && UpgradeBook.Taken(player).SetEquals(twenty) && UpgradeBook.Now(player) == UpgradeRules.Of(twenty), "twenty taken");
        UpgradeRules first = UpgradeBook.For(player, "map-a");
        check(first == UpgradeRules.Of(twenty) && first != UpgradeRules.None, "a map takes the tree as it is");
        UpgradeBook.Change(player, s => s with { Missed = 3, Draws = 12 }); Stones(player, 4);
        check(UpgradeBook.Of(player).Gathered == 2750 && UpgradeBook.Rebirth(player) == "Gather 10,000 Hollow Shards first.", "no rebirth before 10,000 shards");
        UpgradeBook.Change(player, s => s with { Gathered = 9_999 }); check(UpgradeBook.Rebirth(player) == "Gather 10,000 Hollow Shards first.", "nor with one too few");
        UpgradeBook.Change(player, s => s with { Gathered = 10_000 }); Stones(player, 3); check(UpgradeBook.Stones(player) == 3 && UpgradeBook.Rebirth(player) == "Socket 4 Voidstones first." && UpgradeBook.Of(player) is { Total: 2750, Reborn: 0 }, "nor with three Voidstones; nothing is taken"); Stones(player, 4);
        check(UpgradeBook.Rebirth(player) == "" && UpgradeBook.Of(player) is { Total: 750, Reborn: 1, Taken.Length: 0, Missed: 3, Draws: 12, Gathered: 10_000 }, "a rebirth: the tree empty, 20 points spent, the surplus stays");
        check(UpgradeBook.For(player, "map-a") == first && UpgradeBook.For(player, "map-b") == UpgradeRules.None, "fixed for a map: the next one takes the tree of now");
        check(UpgradeBook.For(player, "map-a") == first && UpgradeBook.For(player, "map-b") == UpgradeRules.None, "and back in the first map it is still the first tree");
        int host = Id("The Buried Host");
        check(UpgradeBook.Take(player, [host, Id("The Open Palm")]) == "Not enough points." && UpgradeBook.Take(player, [host]) == "", "one Hollow Point, one node");
        check(UpgradeSave.Read(UpgradeBook.Of(player).Write()) is var again && again.Write() == UpgradeBook.Of(player).Write() && again.Taken.SequenceEqual(["beneath-0"]), "written and read again it is the same");

        for (int i = 2; i <= 6; i++) { UpgradeBook.Gather(player, 2000); UpgradeBook.Take(player, [.. Grow(20), host]); if (UpgradeBook.Rebirth(player) != "") check(false, $"rebirth {i}"); }
        check(UpgradeBook.Of(player) is { Reborn: 6, Total: 750 } && UpgradeBook.Taken(player).SetEquals([host]), "six rebirths; what is taken beneath stays");
        UpgradeBook.Gather(player, 2000); UpgradeBook.Take(player, [.. Grow(20), host]);
        check(UpgradeBook.Rebirth(player) == "The Reliquary has nothing deeper to show." && UpgradeBook.Of(player).Total == 2750, "no seventh");
        UpgradeBook.Gather(player, int.MaxValue); UpgradeBook.Gather(player, int.MaxValue); check(UpgradeBook.Of(player).Total == 1_000_000_000 && UpgradeBook.Points(player) == 40, "it never overflows");
        check(UpgradeSave.Read("""{"total":750,"reborn":2,"taken":[],"missed":0,"draws":0}""") is { Total: 750, Gathered: 4750 }, "a save of 0.29 counts what its rebirths have spent");
        foreach (string? bad in new[] { null, "", "{", "[]", "null", "{\"total\":-5}", "{\"total\":1e99}", "{\"total\":5,\"reborn\":7,\"taken\":[],\"missed\":0,\"draws\":0}" })
            check(UpgradeSave.Read(bad) is { Total: 0, Reborn: 0, Taken.Length: 0 }, $"an unsound save is an empty one: {bad ?? "none"}");
        Fresh(player);
    }

    /// <summary>What the window asks, through real packets.</summary>
    static async Task Desk(Player player, Func<Player, string, string, Task> wish)
    {
        var wire = new CubeTest.Wire(); var outbox = player.Connection.Outbox; wire.Listen(player);
        async Task<JsonElement> Ask(string type, string json) { wire.Take(""); await wish(player, type, json); return wire.Take("UpgradesState").LastOrDefault(); }
        string said = "";
        async Task Say(string line) { said = ""; player.Commands = new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } }; await GameEvents.RunCommandsBuilding(player, player.Commands).RunAsync("/hollow " + line).WaitAsync(TimeSpan.FromSeconds(20)); }
        static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();
        static string Told(JsonElement e) => e.GetProperty("refused").GetString()!;
        static string[] Taken(JsonElement e) => [.. e.GetProperty("taken").EnumerateArray().Select(t => t.GetString()!)];
        static string Wished(IEnumerable<string> ids) => JsonSerializer.Serialize(new { Taken = ids });
        static string[] Ids(IEnumerable<int> nodes) => [.. nodes.Select(i => Upgrades.All[i].Id)];
        try
        {
            Fresh(player, 25, 1);
            foreach (string type in new[] { "UpgradesAsk", "UpgradesTake", "UpgradesRebirth" }) { wire.Take(""); await wish(player, type, """{"Taken":[],"Reborn":1}"""); check(wire.Take("ShopShut").Length == 1, $"{type} without a Reliquary closes the window"); }
            await Say("shop"); JsonElement s = await Ask("UpgradesAsk", "{}");
            check(Int(s, "event") == 0 && Int(s, "total") == 2500 && Int(s, "reborn") == 1 && Taken(s).Length == 0 && Told(s) == "", "asked: shards, rebirths and nodes");

            string[] some = Ids(Grow(5)); s = await Ask("UpgradesTake", Wished(some));
            check(Int(s, "event") == 1 && Taken(s).ToHashSet().SetEquals(some) && Taken(await Ask("UpgradesAsk", "{}")).Length == 5 && UpgradeBook.Taken(player).Count == 5, "a sound tree is applied and saved");
            foreach (var (ids, why) in new[] { (Ids([Id("The Long Fast")]), "That upgrade cannot be reached."), (Ids(Grow(26)), "Not enough points."), (["nothing"], "That upgrade is not built yet.") })
            { s = await Ask("UpgradesTake", Wished(ids)); check(Int(s, "event") == 0 && Told(s) == why && Taken(s).ToHashSet().SetEquals(some), $"refused, and the old tree stays: {why}"); }
            s = await Ask("UpgradesTake", Wished([.. some, .. some])); check(Int(s, "event") == 1 && Taken(s).Length == 5, "the same node twice is one");
            foreach (string bad in new[] { "{", "[]", "{}", """{"Taken":null}""", """{"Taken":5}""", """{"Taken":[1,null]}""", Wished(Enumerable.Range(0, 10_000).Select(i => "n" + i)) })
            { s = await Ask("UpgradesTake", bad); check(s.ValueKind == JsonValueKind.Undefined && UpgradeBook.Taken(player).Count == 5, $"rubbish changes nothing: {bad[..Math.Min(20, bad.Length)]}"); }
            foreach (string bad in new[] { "{", "[]", "{}", """{"Reborn":"1"}""", """{"Reborn":-1}""", """{"Reborn":1e99}""" }) await Ask("UpgradesRebirth", bad);
            check(UpgradeBook.Of(player).Reborn == 1, "nor does it rebirth");

            s = await Ask("UpgradesRebirth", """{"Reborn":1}"""); check(Int(s, "event") == 0 && Told(s) == "Allocate 20 points first.", "too few nodes for a rebirth");
            await Ask("UpgradesTake", Wished(Ids(Grow(20)))); Stones(player, 2); s = await Ask("UpgradesRebirth", """{"Reborn":1}"""); check(Int(s, "event") == 0 && Told(s) == "Gather 10,000 Hollow Shards first." && Int(s, "stones") == 2 && Int(s, "gathered") == UpgradeBook.Of(player).Gathered && Int(s, "reborn") == 1, "the window is told what a rebirth still needs");
            await Say("gathered 10000"); Stones(player, 4); s = await Ask("UpgradesRebirth", """{"Reborn":1}"""); check(Int(s, "event") == 2 && Int(s, "reborn") == 2 && Int(s, "total") == 500 && Taken(s).Length == 0, "reborn");
            UpgradeBook.Gather(player, 2000); await Ask("UpgradesTake", Wished(Ids(Grow(20)))); s = await Ask("UpgradesRebirth", """{"Reborn":1}"""); check(Int(s, "event") == 0 && Int(s, "reborn") == 2 && Int(s, "total") == 2500 && Taken(s).Length == 20, "the same wish again does nothing");

            uint life = player.PlayerLife; player.PlayerLife = 0; s = await Ask("UpgradesTake", Wished([])); player.PlayerLife = life; check(Int(s, "event") == 0 && Told(s).Length > 0 && Taken(s).Length == 20, "not the dead");

            // For tests in the game.
            Fresh(player); await Say("points 12"); check(UpgradeBook.Points(player) == 12, "/hollow points"); await Say("points 41"); check(UpgradeBook.Points(player) == 12, "at most 40");
            await Say("tree Kept Warm"); check(UpgradeBook.Taken(player).Contains(Id("Kept Warm")) && UpgradeBook.Of(player).Total == 1200, "/hollow tree takes the way to a node"); int way = UpgradeBook.Taken(player).Count;
            await Say("points 0"); await Say("tree the long fast"); check(UpgradeBook.Taken(player).Contains(Id("The Long Fast")) && UpgradeBook.Points(player) == UpgradeBook.Taken(player).Count(n => !Upgrades.All[n].Beneath), "and gives the points for it");
            await Say("tree The Torn Veil"); check(UpgradeBook.Taken(player).Contains(Id("The Torn Veil")) && UpgradeBook.Of(player).Reborn is > 0 and <= 6, "the rebirths, too");
            await Say("tree Nonsense"); check(said == "No such upgrade.", "a wrong name says so"); await Say("tree The Open Door"); check(said == "That upgrade is not built yet.", "and one that is not built");
            await Say("reborn 6"); check(UpgradeBook.Of(player).Reborn == 6, "/hollow reborn"); await Say("reborn 7"); check(UpgradeBook.Of(player).Reborn == 6 && said.StartsWith("/hollow"), "at most 6"); Fresh(player);
        }
        finally { player.Connection.Outbox = outbox; }
    }
}
