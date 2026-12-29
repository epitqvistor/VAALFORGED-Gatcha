using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>What the upgrades change of the draws, the rewards and the wagers, and that tier 0 stays rare with every tree.</summary>
public static class TreeDrawTest
{
    static Action<bool, string> check = null!;
    static readonly Random Dice = new(21);
    static RewardSettings Set => (RewardSettings)CubeTest.Defaults(typeof(RewardSettings));
    static int SetOf(RewardRow row) => row.Group == "cards" ? 9 : 0;
    static RewardTable TableOf(UpgradeRules rules, bool calm = true) => RewardTable.Build(RewardRows.All, calm ? Set with { Skull = 0, Omen = 0 } : Set, _ => true, _ => { }, rules.OnlyCoin, SetOf, rules.OnlyCards, rules.CardShare);
    static UpgradeRules Rules(params string[] names) => TreeTest.Rules(names);
    static bool Is(double got, double want, double off) => Math.Abs(got - want) <= off;
    static readonly Pile Gate = new(CubeGame.Gate, 1), Skull = new(CubeGame.Skull, 1), Omen = new(CubeGame.Omen, 1);

    public static async Task Run(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish, Action<bool, string> to)
    {
        check = to;
        Table(); Draws(); Hand(); Amounts(); Wagers(); Odds();
        await CubeTest.InMap(player, () => Desk(player, make, mod, wish));
    }

    static void Table()
    {
        RewardTable plain = TableOf(UpgradeRules.None);
        double Zero(IEnumerable<Reward> all) => all.Where(r => r.Tier == 0).Sum(r => r.Chance);
        RewardTable coin = TableOf(Rules("Nothing but Coin"));
        check(coin.Plain.Concat(coin.Rare).All(r => r.Key.StartsWith("currency:")), $"Nothing but Coin: only currency, {coin.Plain.Count} and {coin.Rare.Count} kinds");
        check(Is(Zero(coin.Plain), Zero(plain.Plain), 1e-6) && Is(Zero(coin.Rare), Zero(plain.Rare), 1e-6) && Is(coin.Plain.Sum(r => r.Chance), 1, 1e-9), $"its tier 0 is as rare as before: {Zero(coin.Plain):0.000000}");
    }

    /// <summary>The cards: more of them, and Dead Man's Hand.</summary>
    static void Hand()
    {
        RewardTable plain = TableOf(UpgradeRules.None), more = TableOf(new() { CardShare = 2 });
        double Cards(IEnumerable<Reward> all) => all.Where(r => r.Kind == "Divination Card" && r.Tier != 0).Sum(r => r.Chance);
        double Zero(IEnumerable<Reward> all) => all.Where(r => r.Tier == 0).Sum(r => r.Chance);
        double was = Cards(plain.Plain); check(Is(Cards(more.Plain), 2 * was / (1 + was), 1e-3) && Is(Zero(more.Plain), Zero(plain.Plain), 1e-9) && Is(more.Plain.Sum(r => r.Chance), 1, 1e-9), $"more cards: {was:0.000} to {Cards(more.Plain):0.000} of all rewards, tier 0 as rare as before");
        check(Is(Cards(more.Rare), 2 * Cards(plain.Rare) / (1 + Cards(plain.Rare)), 2e-3), "among the rare offerings too");

        UpgradeRules rules = new() { OnlyCards = true }; RewardTable t = TableOf(rules);
        check(t.Plain.Concat(t.Rare).All(r => r.Kind == "Divination Card") && Is(Zero(t.Plain), Zero(plain.Plain), 1e-6), "Dead Man's Hand: only cards, tier 0 as rare as before");
        check(TableOf(new() { OnlyCards = true, OnlyCoin = true }).Plain.Select(r => r.Kind).Distinct().Order().SequenceEqual(["Currency", "Divination Card"]), "with Nothing but Coin: both, and nothing else");
        int[] ended = new int[9], begun = new int[9]; bool sound = true; double[] fine = new double[4], dealt = new double[4];
        for (int game = 0; game < 30_000; game++)
        {
            CubeSave s = New(t, rules); Pile[] before = s.Offers; sound &= !s.Offers.Contains(Skull) && s.Offers.Count(o => o == Gate) == 1;
            for (int n = 0; n < 8 && !s.Ended; n++)
            {
                if (n < 4) foreach (Pile p in s.Offers.Where(o => !CubeGame.Sign(o.Key))) { dealt[n]++; if (t.Find(p.Key)!.Tier <= 3) fine[n]++; }
                begun[n]++; CubeStep step = CubeGame.Draw(s, s.Turn, t, Dice, rules)!; if (step.Doomed) { ended[n]++; break; }
                bool gate = s.Offers.Contains(Gate) && step.Rare is null; Pile[] old = s.Offers; s = step.Save;
                sound &= s.Offers.Count(o => o == Skull) == Math.Min(n + 1, gate ? 7 : 8) && s.Offers.Count(o => o == Gate) == (gate ? 1 : 0) && Enumerable.Range(0, 8).All(i => old[i] != Skull || s.Offers[i] == Skull) && s.Offers.Where(o => o != Skull).Distinct().Count() == s.Offers.Count(o => o != Skull);
                if (n == 0) sound &= s.Offers.Where(o => !CubeGame.Sign(o.Key)).Count(o => old.Any(p => p.Key == o.Key)) <= 3;
            }
        }
        check(sound, "every draw adds one Red Skull that stays, deals the other cards anew and leaves the Waking tile");
        double Dies(int n) => ended[n] / (double)begun[n]; check(ended[0] == 0 && Is(Dies(1), 1 / 8.0, .01) && Is(Dies(2), 2 / 8.0, .015) && Is(Dies(3), 3 / 8.0, .02), $"the Skull takes {Dies(1):0.00}, {Dies(2):0.00} and {Dies(3):0.00} of the second, third and fourth draws");
        double[] share = [.. fine.Zip(dealt, (a, b) => a / b)]; check(share[0] is > .12 and < .18 && share[1] is > .40 and < .60 && share[2] > share[1] + .1 && share[3] > share[2], $"cards of the four best tiers: {string.Join(", ", share.Select(x => x.ToString("0.00")))} of all, from the first deal to the fourth");
        double First(UpgradeRules r) => Enumerable.Range(0, 20_000).Average(_ => New(t, r).Offers.Count(o => o != Gate && t.Find(o.Key)!.Tier <= 3) / 7.0); check(First(rules with { CardRarity = 1 }) > First(rules) + .07, "Dealt Cards make the first deal rarer already");
        check(New(t, rules) is var saved && CubeSave.Read(CubeGame.Draw(saved, saved.Turn, t, Dice, rules)!.Save.Write()) is { } read && read.Offers.Contains(Skull), "it is saved with its Skulls");
    }

    static CubeSave New(RewardTable t, UpgradeRules rules) => CubeGame.Open(null, "a", t, Dice, _ => { }, rules);

    static void Draws()
    {
        RewardTable t = TableOf(UpgradeRules.None);
        CubeSave s = New(t, UpgradeRules.None); int gate = Array.IndexOf(s.Offers, Gate);
        double Stops(UpgradeRules rules) => Enumerable.Range(0, 100_000).Count(_ => CubeGame.Draw(s, 0, t, Dice, rules)!.Hit == gate) / 100_000.0;
        check(Is(Stops(UpgradeRules.None), 1 / 8.0, .004) && Is(Stops(new() { Stirring = 2.1 }), 2.1 / 8, .005) && Is(Stops(Rules("The Torn Veil")), 2 / 8.0, .005), "Stirring: the light stops on the Waking tile more often");
        int[] others = new int[8]; for (int i = 0; i < 80_000; i++) others[CubeGame.Draw(s, 0, t, Dice, new() { Stirring = 2 })!.Hit]++;
        check(others.Where((_, i) => i != gate).All(n => Is(n, 80_000 * .75 / 7, 400)), "and on all others alike");

        UpgradeRules again = Rules("It Stirs Again"); CubeSave x = s; int wakes = 0; List<int> turns = [];
        for (int i = 0; i < 400; i++) { CubeStep step = CubeGame.Draw(x, x.Turn, t, Dice, again)!; if (step.Rare is not null) { wakes++; turns.Add(step.Hit); check(step.Save.Offers.Contains(Gate) == (wakes == 1), $"after Waking {wakes} its tile is {(wakes == 1 ? "there again" : "gone")}"); } x = step.Save with { Haul = [] }; }
        check(wakes == 2, "It Stirs Again: it wakes twice, never a third time");
        check(CubeSave.Read((x with { Drawn = 5 }).Write()) is { Wakes: 2, Drawn: 5 }, "saved with it");
        string old = s.Write(); old = old.Replace(",\"drawn\":0", "").Replace(",\"wakes\":0", ""); check(old != s.Write() && CubeSave.Read(old) is { Drawn: 0, Wakes: 0 } && CubeSave.Read(old.Replace("\"gateUsed\":false", "\"gateUsed\":true")) is { Wakes: 1 }, "a save of an older version is still read");

        RewardTable cursed = TableOf(UpgradeRules.None, calm: false); CubeSave plain = s with { Offers = [.. New(t, UpgradeRules.None).Offers.Select((o, i) => o == Gate ? new Pile(t.Plain.First(r => s.Offers.All(p => p.Key != r.Key)).Key, 1) : o)] };
        double Shows(Pile sign, UpgradeRules rules) => Enumerable.Range(0, 200_000).Count(_ => CubeGame.Draw(plain, plain.Turn, cursed, Dice, rules)!.Save.Offers.Contains(sign)) / 200_000.0;
        check(Shows(Skull, new() { Skull = 0 }) == 0 && Is(Shows(Skull, UpgradeRules.None), .01, .001) && Is(Shows(Skull, new() { Skull = .5 }), .005, .001), "the Red Skull is as much rarer as the nodes say");
        check(Is(Shows(Omen, UpgradeRules.None), .04, .003) && Is(Shows(Omen, new() { Omen = 1.5 }), .06, .003), "the Omen as much more common");

        UpgradeRules fast = Rules("The Long Fast"), seven = Rules("The Seventh Draw");
        check(CubeGame.CostOf(s, UpgradeRules.None, 6) == 8 && CubeGame.CostOf(s, seven, 6) == 0 && CubeGame.CostOf(s, seven, 7) == 8 && CubeGame.CostOf(s, seven, 13) == 0 && CubeGame.CostOf(s, fast, 0) == 0 && CubeGame.CostOf(s with { Drawn = 9 }, fast, 0) == 0 && CubeGame.CostOf(s with { Drawn = 10 }, fast, 0) == 8, "every seventh is free, and the first ten of The Long Fast");
        int empty = Enumerable.Range(0, 3000).Count(_ => New(t, Rules("Empty Promise")).Ended); check(Is(empty / 3000.0, 1 / 3.0, .03) && !New(t, UpgradeRules.None).Ended, $"Empty Promise: {empty} of 3000 are empty");
    }

    static void Amounts()
    {
        RewardTable t = TableOf(UpgradeRules.None), coin = TableOf(Rules("Nothing but Coin"));
        Reward Of(string kind, bool zero = false) => t.Plain.First(r => r.Kind == kind && r.Tier == 0 == zero);
        // What eight tiles of one reward give, drawn, by the Omen and as a rare offering.
        int[] Won(Reward r, UpgradeRules rules, int count = 3, int times = 400) => [.. Enumerable.Range(0, times).Select(_ => CubeGame.Draw(New(t, UpgradeRules.None) with { Turn = 0, Offers = [.. Enumerable.Repeat(new Pile(r.Key, count), 8)] }, 0, t, Dice, rules)!.Save.Haul[0].Count)];
        Reward chaos = Of("Currency"), scarab = Of("Scarab"), unique = Of("Unique"), card = Of("Divination Card");
        foreach (var (reward, rules) in new[] { (chaos, new UpgradeRules { TwiceCurrency = 1 }), (scarab, new() { TwiceScarab = 1 }), (unique, new() { TwiceUnique = 1 }) })
            check(Won(reward, rules).All(n => n == 6) && new[] { chaos, scarab, unique, card }.Where(o => o != reward).All(o => Won(o, rules, times: 9).All(n => n == 3)), $"{reward.Kind} rewards are doubled, and no others");
        check(Won(card, new() { FullSet = 1 }).All(n => n == 9) && Won(chaos, new() { FullSet = 1 }).All(n => n == 3), "The Missing Card: a full set, not three of them");
        UpgradeRules every = new() { TwiceCurrency = 1, TwiceScarab = 1, TwiceUnique = 1, FullSet = 1 };
        check(new[] { "Currency", "Unique", "Divination Card" }.All(k => Won(Of(k, zero: true), every, 1).All(n => n == 1)), "never tier 0"); check(Won(Of("Unique", zero: true), new() { TwiceAll = true }, 1).All(n => n == 2) && Won(chaos, new() { TwiceAll = true, TwiceCurrency = 1 }).All(n => n == 12), "Empty Promise doubles everything, tier 0 too, and what is doubled already");
        double part = Won(chaos, new() { TwiceCurrency = .15 }, 1, 40_000).Average(); check(Is(part, 1.15, .01), $"15% are doubled ({part:0.000} on average)");

        var gifts = CubeGame.Draw(New(t, UpgradeRules.None) with { Turn = 0, Offers = [.. Enumerable.Repeat(Omen, 8)] }, 0, t, Dice, new() { TwiceAll = true })!; check(gifts.Save.Haul.SequenceEqual(gifts.Gifts!) && gifts.Gifts!.All(g => g.Count % 2 == 0), "the Omen's gifts are doubled, and shown so");
        var rare = CubeGame.Draw(New(t, UpgradeRules.None) with { Turn = 0, Offers = [.. Enumerable.Repeat(Gate, 8)] }, 0, t, Dice, new() { TwiceAll = true })!; check(rare.Save.Haul[0].Count == 2 * rare.Rare![rare.RareHit].Count, "a rare offering too");

        // The twelve small nodes together: each kind gets what its three nodes say, and none takes from another.
        string[] small = ["Currency", "Scarabs", "Unique Items", "Divination Cards"];
        UpgradeRules offerings = UpgradeRules.Of(Enumerable.Range(0, Upgrades.All.Length).Where(i => small.Contains(Upgrades.All[i].Name)));
        foreach (Reward r in new[] { chaos, scarab, unique, card }) { double mean = Won(r, offerings, 1, 60_000).Average(); check(Is(mean, 1.09, .006), $"all twelve small Offerings: {r.Kind} {mean:0.000} times as many"); }
        check(new[] { "Currency", "Unique", "Divination Card" }.All(k => Won(Of(k, zero: true), offerings, 1).All(n => n == 1)), "but tier 0 never");

        UpgradeRules stacks = Rules("Nothing but Coin", "Scarabs"); double much = 0, usual = 0;
        for (int i = 0; i < 20_000; i++) foreach (Pile p in New(coin, stacks).Offers.Where(o => o != Gate)) if (coin.Find(p.Key)!.Tier != 0) { much += p.Count; usual += (coin.Find(p.Key)!.Least + coin.Find(p.Key)!.Most) / 2.0; } else check(p.Count == 1, "tier 0 is no larger stack");
        check(Is(much / usual, 1.545, .02), $"Nothing but Coin and a node of the Scarabs: stacks {much / usual:0.000} times as large, on the tile already");
    }

    static void Wagers()
    {
        RewardTable t = TableOf(UpgradeRules.None); CubeSave rich = New(t, UpgradeRules.None) with { Haul = [new(t.Plain[0].Key, 1)] };
        check(Is(Enumerable.Range(0, 100_000).Count(_ => CubeGame.Wager(rich, 0, Dice, new() { WagerWin = .6 })!.Won == true) / 100_000.0, .6, .01), "Wagers are won as often as the nodes say");
        UpgradeRules three = Rules("One More Time");
        check(CubeGame.Wager(rich with { Wagers = 2 }, 0, Dice, three) is not null && CubeGame.Wager(rich with { Wagers = 3 }, 0, Dice, three) is null && CubeGame.Wager(rich with { Wagers = 2 }, 0, Dice, UpgradeRules.None) is null, "One More Time: a third Wager, no fourth");
        check(CubeSave.Read((rich with { Wagers = 3 }).Write()) is { Wagers: 3 }, "and it is saved");
    }

    /// <summary>Tier 0 rewards for each map that is opened, played by the real rules: every map's monsters are slain, and all shards are drawn.</summary>
    static double PerMap(UpgradeRules rules, int maps, int seed)
    {
        RewardTable t = TableOf(rules, calm: false); var rng = new Random(seed); long zero = 0; int shards = 0, draws = 0, missed = 0;
        for (int m = 0; m < maps; m++)
        {
            if (rng.NextDouble() >= rules.ChanceOfMap(.25, missed)) { missed++; continue; }
            missed = 0; shards = Math.Min(shards, rules.Carried);
            for (int i = UpgradeRules.Round(60 * rules.Hollowed, rng); i > 0; i--) shards += Reliquary.Roll(Reliquary.RarityOf(rng), rng, rules);
            CubeSave s = CubeGame.Open(null, "a", t, rng, _ => { }, rules);
            while (!s.Ended)
            {
                int cost = CubeGame.CostOf(s, rules, draws); if (shards < cost || rules.OnlyCards && s.Drawn == 3) break; // nobody plays Dead Man's Hand to its end
                if (rng.NextDouble() >= rules.FreeDraw) shards -= cost;
                draws++; s = CubeGame.Draw(s, s.Turn, t, rng, rules)!.Save;
            }
            foreach (Pile p in s.Haul) if ((t.Find(p.Key) ?? t.FindRare(p.Key))!.Tier == 0) zero += p.Count;
        }
        return zero / (double)maps;
    }

    static void Odds()
    {
        int[] Grown(int most, params string[] first) // the ways to these, then whatever of the wished kinds can be reached
        {
            HashSet<int> got = []; foreach (string name in first) got.UnionWith(Upgrades.WayTo(got, Upgrades.Find(name) is >= 0 and int id ? id : TreeTest.Id(name)));
            foreach (string kind in new[] { "Stirring", "Free Draw", "Hollow Omen", "Hollow Shards", "Hollowed", "Reliquary Chance" })
                for (int i = 0; i < Upgrades.All.Length; i++) if (Upgrades.All[i].Name == kind && Upgrades.WayTo(got, i) is { Length: > 0 } way && got.Count(n => !Upgrades.All[n].Beneath) + way.Length <= most) got.UnionWith(way);
            if (!Upgrades.Sound(got, most, 6)) throw new InvalidOperationException("the test's tree is not sound"); return [.. got];
        }
        string[] always = ["A Foot in the Door", "door-7", "door-16"]; // the ways to these hold the whole chance of The Door: every map, four times as many as without it
        string[] beneath = ["Unpaid Debt", "The Torn Veil", "The Buried Host"];
        var trees = new (string Name, int[] Nodes, double Limit)[]
        {
            ("The Long Fast and The Omens", Grown(40, "The Long Fast", "It Stirs Again"), 5), ("The Hand", Grown(40, "Steady Hand", "The Seventh Draw"), 5),
            ("The Hollowed and The Hand", Grown(40, "They Gather", "Crowned in Ash", "Dragged in Chains", "Steady Hand"), 5), ("The Door and The Hollowed", Grown(40, "A Foot in the Door", "Patient Guest", "They Gather", "Crowned in Ash"), 5),
            ("The whole Door and The Hollowed", Grown(40, [.. always, "They Gather", "Crowned in Ash"]), 5), ("The whole Door and The Hand", Grown(40, [.. always, "Steady Hand", "The Seventh Draw"]), 5), ("The whole Door, reborn", Grown(40, [.. always, "They Gather", "Crowned in Ash", .. beneath]), 15),
            ("The Hollowed and The Hand, reborn", Grown(40, ["They Gather", "Crowned in Ash", "Dragged in Chains", "Steady Hand", .. beneath]), 15), ("Dead Man's Hand", Grown(40, "Dead Man's Hand"), 5), ("The whole Door and Dead Man's Hand", Grown(40, [.. always, "Dead Man's Hand"]), 5), ("Empty Promise, reborn", Grown(40, ["Empty Promise", "They Gather", "Crowned in Ash", .. beneath]), 15),
        };
        const int parts = 8, maps = 250_000;
        double Mean(UpgradeRules rules) => Enumerable.Range(0, parts).AsParallel().WithDegreeOfParallelism(parts).Select(p => PerMap(rules, maps / parts * (rules == UpgradeRules.None ? 4 : 1), 100 + p)).Average();
        double usual = Mean(UpgradeRules.None);
        Console.WriteLine($"      without upgrades tier 0 once in {1 / usual:0} opened maps");
        foreach (var (name, nodes, limit) in trees)
        {
            // The Door may bring the Reliquary to every map, so that there are four times as many; the limit is for what the tree adds to that.
            UpgradeRules rules = UpgradeRules.Of(nodes); double times = Mean(rules) / usual, maps4 = Math.Max(1, rules.ChanceOfMap(.25, 0) / .25);
            check(times <= limit * maps4, $"tier 0 stays rare: {name} ({nodes.Length} nodes) {times:0.0} times as often per map, once in {1 / usual / times:0}; {times / maps4:0.0} times beside the {maps4:0.0} times as many Reliquaries, at most {limit}");
        }
    }

    static async Task Desk(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish)
    {
        var reliquary = (Reliquary)typeof(PetShopTestMod).GetField("_reliquary", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mod)!; reliquary.Pause = 50;
        var wire = new CubeTest.Wire(); var outbox = player.Connection.Outbox; wire.Listen(player);
        async Task Say(Player who, string line) => await GameEvents.RunCommandsBuilding(who, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = _ => Task.CompletedTask }).RunAsync("/hollow " + line).WaitAsync(TimeSpan.FromSeconds(20));
        CubeSave Saved(Player who) => CubeSave.Read(CubeDesk.SaveOf(who))!;
        async Task<JsonElement> Wish(Player who, int kind) { wire.Take(""); await wish(who, "CubeWish", $$"""{"Turn":{{Saved(who).Turn}},"Kind":{{kind}}}"""); return wire.Take("CubeState").LastOrDefault(); }
        static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();
        async Task<JsonElement> Click(Player who)
        {
            var (_, at, id) = reliquary.CubeOf(who)!.Value; who.Walk.Teleport(at.X + 4, at.Y, Game.AreaTime(who)); wire.Take("");
            await GameEvents.AnyObjectUse(who, new(id, 0, 1, 0), Game.AreaTime(who)).WaitAsync(TimeSpan.FromSeconds(20)); return wire.Take("CubeState").LastOrDefault();
        }
        void Tree(Player who, params string[] names)
        {
            HashSet<int> taken = []; foreach (string name in names) taken.UnionWith(Upgrades.WayTo(taken, TreeTest.Id(name)));
            UpgradeBook.Change(who, _ => new(4000, 6, [.. taken.Select(i => Upgrades.All[i].Id)], 0, 0));
        }
        try
        {
            Tree(player, "The Long Fast"); await GameEvents.RunAreaPopulated(new(player, 83, 4711, [])); await Say(player, "cube"); wire.Take(""); await Say(player, "reset"); JsonElement counter = wire.Take("HollowState").Last();
            check(Int(counter, "free") == 10 && Int(counter, "cost") == 8 && new HollowState(0, 8, true, false, 0, 0, 10).Draws(0) == 10, "The Long Fast: the counter says ten draws without a shard");
            JsonElement s = await Click(player); check(Int(s, "event") == 1 && Int(s, "cost") == 0 && Int(s, "mostWagers") == 2, "The Long Fast: the first draw costs nothing");
            for (int i = 0; i < 10; i++) { s = await Wish(player, 1); if (Int(s, "event") != 2) check(false, $"draw {i + 1} without shards: {s}"); }
            check(Int(s, "haulCount") == 10 && Int(s, "cost") == 8 && UpgradeBook.Of(player).Draws == 10, "ten draws without a shard");
            s = await Wish(player, 1); check(Int(s, "event") == 0 && s.GetProperty("refused").GetString() == "Not enough Hollow Shards." && Saved(player).Haul.Length == 10, "the eleventh has its price");

            // Another map's Reliquary in between, and back: neither the free draws nor a Reliquary that is done begin anew.
            object run = typeof(Reliquary).GetMethod("RunOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(reliquary, [player])!;
            var key = run.GetType().GetProperty("Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!; string mapA = (string)key.GetValue(run)!;
            Pile[] seen = Saved(player).Offers; key.SetValue(run, "other"); s = await Click(player); check(Int(s, "cost") == 0 && Int(s, "haulCount") == 0, "The Long Fast in another map: free again");
            key.SetValue(run, mapA); s = await Click(player); check(Int(s, "event") == 1 && Int(s, "cost") == 8 && Int(s, "haulCount") == 0 && Saved(player).Offers.SequenceEqual(seen), "back in the first map its ten free draws are spent, what was left there is gone, and the tiles are the same");
            wire.Take(""); await Say(player, "give 8"); counter = wire.Take("HollowState").Last(); check(Int(counter, "free") == 0 && Int(counter, "shards") == 8 && new HollowState(9, 8, true, true, 0, 0).Draws(9) == 1, "the counter knows that they are used up"); await Wish(player, 1); await Wish(player, 3); check(Saved(player).Ended, "claimed there"); key.SetValue(run, "other"); s = await Click(player); check(Int(s, "event") == 1, "the other one is still open");
            string open = CubeDesk.SaveOf(player)!; key.SetValue(run, mapA); s = await Click(player); check(s.ValueKind == JsonValueKind.Undefined && CubeDesk.SaveOf(player) == open && CubeDesk.Ended(player, mapA), "the claimed one stays empty"); await Say(player, "reset");

            Tree(player, "The Seventh Draw"); await Say(player, "cube"); await Say(player, "reset"); await Say(player, "give 48"); await Click(player); UpgradeRules mine = reliquary.RulesOf(player); int price = mine.Cost;
            await Say(player, "reset"); await Say(player, "give " + 6 * price); UpgradeBook.Change(player, b => b with { Draws = 7 });
            for (int i = 0; i < 6; i++) s = await Wish(player, 1);
            check(Int(s, "cost") == 0 && Saved(player).Haul.Length == 6, "The Seventh Draw: after six the next is free"); s = await Wish(player, 1); check(Int(s, "event") == 2 && Int(s, "cost") == price && UpgradeBook.Of(player).Draws == 14, "and only that one");
            await Say(player, "give 9"); UpgradeBook.Change(player, b => b with { Draws = 20 }); await Say(player, "cube"); s = await Click(player); check(Int(s, "cost") == 0, "counted on into the next Reliquary");

            Player other = make(); other.Character.Name = "PetOther"; wire.Listen(other); other.Connection.PlayerSent = true; typeof(Player).GetProperty("Instance")!.SetValue(other, player.Instance); other.Use(player.Layout);
            Tree(player); Tree(other, "Steady Hand"); await Say(player, "cube"); foreach (Player who in new[] { player, other }) { await Say(who, "reset"); await Say(who, "give 40"); }
            JsonElement a = await Click(player), b = await Click(other); check(Int(a, "cost") == 8 && Int(b, "cost") == 7, "two trees: each pays by their own"); a = await Wish(player, 1); b = await Wish(other, 1);
            check(Int(a, "shards") == 32 && Int(b, "shards") is 33 or 40 && UpgradeBook.Of(other).Draws == 1, $"and has their own shards left: {Int(a, "shards")} and {Int(b, "shards")}");

            Tree(player, "Empty Promise"); int none = 0, kept = 0, taken = 0, left = 0;
            for (int i = 0; i < 60; i++) { await Say(player, "cube"); await Say(player, "reset"); await Say(player, "give 33"); string said = ""; player.Commands = new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = text => { said = text; return Task.CompletedTask; } }; s = await Click(player); if (s.ValueKind != JsonValueKind.Undefined) { if (Int(s, "shards") == 33) left++; continue; } none++; if (Reliquary.ShardsOf(player) == 0) taken++; bool told = said == "The Reliquary is empty. It took your 33 Hollow Shards."; await Say(player, "give 5"); if (told && Saved(player).Ended && (await Click(player)).ValueKind == JsonValueKind.Undefined && said == "The Reliquary is empty." && Reliquary.ShardsOf(player) == 5) kept++; }
            check(none is > 8 and < 34 && kept == none, $"Empty Promise: {none} of 60 are empty, say so, and stay so without taking anything more ({kept})"); check(taken == none && left == 60 - none, "an empty one takes all shards, a full one none");
            Tree(player); UpgradeBook.Change(player, _ => UpgradeSave.Empty); UpgradeBook.Change(other, _ => UpgradeSave.Empty);
        }
        finally { player.Connection.Outbox = outbox; }
    }
}
