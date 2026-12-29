using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The Pact Seals without the game: orbs, places, bonuses, saving and destroying.</summary>
public static class SealTest
{
    const string Items = "Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/", Orb = "Metadata/Items/Currency/";

    public static async Task Run(Player player, Func<string, Task> send, Func<string, string, Task> wish, Action<bool, string> check)
    {
        string said = "";
        var commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } });
        player.Commands = commands;
        async Task<string> Say(string line) { said = ""; await commands.RunAsync("/seals " + line).WaitAsync(TimeSpan.FromSeconds(10)); return said; }
        var catalog = Game.ItemsFor(player); var mods = catalog.Mods; var items = Game.ItemsOf(player); var random = new Random(7);
        uint Hash(string id) => ItemCatalog.ComputeHash32(id);
        uint lesser = Hash(Items + "LesserDrakeSeal"), gate = Hash(Items + "GreaterTortoiseSeal"), codicil = Hash(Items + "Codicil"), drake = Hash(Items + "DrakeSeal"), lion = Hash(Items + "LionSeal");
        int S(uint stat) => Game.CharacterPlayerStats(player).GetValueOrDefault(stat);
        int Bag(uint type) => items.Items(0).Count(i => i.Item.TypeHash == type);
        int Page() => items.Items(90).Count + items.Items(91).Count;
        Task Drake(int points, int place = 0) { int[] slots = [-1, -1, -1, -1, -1, -1], levels = [1, 1, 1, 1, 1, 1], path = new int[6]; slots[3 + place] = 12; path[3 + place] = points;
            return send($$"""{"Slots":[{{string.Join(',', slots)}}],"Levels":[{{string.Join(',', levels)}}],"Points":[{{string.Join(',', path)}}]}"""); }
        string Name(uint stat) => global::Program.Stats.Name(stat);
        Item? Use(Item on, string orb) => Game.CurrencyResult(player, on, Hash(Orb + orb), random);
        string[] Ids(Item i) => [.. i.Mods.Select(m => mods.ByHash(m.Hash)?.Id ?? "?")];

        // The old Lesser Seals, which the characters that have them keep: they work and take orbs as before.
        var type = catalog.ById(Items + "LesserDrakeSeal"); check(type is { Supported: true, Unmodifiable: false }, "the Lesser Seal is a base the server knows");
        var plain = ItemCatalog.Create(type!) with { ItemLevel = 83 };
        var magic = Use(plain, "CurrencyUpgradeToMagic"); check(magic is { Rarity: ItemRarity.Magic } && magic.Mods.Count is 1 or 2, "a Transmutation makes it magic");
        var ours = new HashSet<string>(); int least = 9, most = 0, prefixes = 0, suffixes = 0; Item rare = plain;
        for (int i = 0; i < 400; i++)
        {
            if (Use(plain, "CurrencyUpgradeToRare") is not { Rarity: ItemRarity.Rare } made) { check(false, "an Alchemy makes it rare"); return; }
            rare = i % 2 == 0 ? made : Use(made, "CurrencyRerollRare") ?? made;
            foreach (string id in Ids(rare)) ours.Add(id);
            least = Math.Min(least, rare.Mods.Count); most = Math.Max(most, rare.Mods.Count);
            prefixes = Math.Max(prefixes, rare.Mods.Count(m => mods.ByHash(m.Hash)!.GenerationType == 1)); suffixes = Math.Max(suffixes, rare.Mods.Count(m => mods.ByHash(m.Hash)!.GenerationType == 2));
        }
        check(ours.Count == 18 && ours.All(o => o.StartsWith("PetShopTestSeal")), $"Alchemy and Chaos roll all of our 18 modifiers and nothing else ({ours.Count})");
        check(prefixes == 2 && suffixes == 2 && least >= 3 && most == 4, $"a rare one has {least} to {most} modifiers, at most {prefixes} prefixes and {suffixes} suffixes");
        var low = Enumerable.Range(0, 100).SelectMany(_ => Ids(Use(plain with { ItemLevel = 10 }, "CurrencyUpgradeToRare")!)).ToHashSet(); check(low.Count == 6, $"at item level 10 only the lowest tiers roll ({low.Count})");
        Item three = rare; for (int i = 0; i < 300 && three.Mods.Count != 3; i++) three = Use(plain, "CurrencyUpgradeToRare")!;
        check(three.Mods.Count == 3 && Use(three, "CurrencyAddModToRare") is { Mods.Count: 4 } full && Use(full, "CurrencyAddModToRare") is null, "an Exalted Orb adds the fourth, and no fifth");
        var values = Enumerable.Range(0, 30).Select(_ => string.Join(',', Use(rare, "CurrencyModValues")?.Mods.SelectMany(m => m.Values) ?? [])).ToHashSet(); check(values.Count > 1, "a Divine Orb rolls its values again");
        var relic = catalog.ById("Metadata/Items/Jewels/JewelInt")!; bool leaked = Enumerable.Range(0, 200).Any(_ => Use(ItemCatalog.Create(relic) with { ItemLevel = 83 }, "CurrencyUpgradeToRare") is { } j && Ids(j).Any(o => o.StartsWith("PetShopTestSeal")));
        check(!leaked, "stock jewels never roll ours");

        // Handing out.
        var old = player.Layout;
        check((await Say("give")).Contains("town") && Page() + items.Items(0).Count(i => i.Item.TypeHash == drake) == 0, "outside a town nothing is handed out");
        player.Use(old with { Hash = (ushort)Enumerable.Range(0, 65536).First(h => WaypointCatalog.Areas.IsTown((ushort)h)) }); // the command asks only for the area
        try
        {
            string given = await Say("give"); check(Bag(drake) == 2 && Bag(lion) == 2 && Bag(gate) == 2 && Bag(codicil) == 1 && Bag(lesser) == 0, "two Drake Seals, two Lion Seals, two Twin Oaths and a Codicil, and none of the old Lesser Seals: " + given);
            Saves.Atomically(() => { foreach (var o in items.Items(0).Where(i => i.Item.TypeHash == drake || i.Item.TypeHash == lion).ToArray()) { items.Remove(0, o.Id); if (o.Item.TypeHash == drake) items.Put(0, o with { Item = rare }); } });
            var book = items.Items(0).First(i => i.Item.TypeHash == codicil).Item; check(!book.Identified && Use(book, "CurrencyModValues") is null && Use(book, "CurrencyCorrupt") is null && Use(book, "CurrencyUpgradeToRare") is null, "no orb changes a Codicil");
            check((await Say("put 1 codicil")).Contains("Identify"), "an unidentified Codicil does not go in");
            var known = Use(book, "CurrencyIdentification"); check(known is { Identified: true }, "a Scroll of Wisdom identifies it");
            void Swap(uint t, Item to) { var had = items.Items(0).First(i => i.Item.TypeHash == t); Saves.Atomically(() => { items.Remove(0, had.Id); items.Put(0, had with { Item = to }); }); }
            Swap(codicil, known!);

            // Places and bonuses.
            await Drake(9); int immune = S(Stat.ImmuneToElementalAilments), res = S(Stat.BaseChaosDamageResistancePct);
            var bare = Game.CharacterPlayerStats(player).ToDictionary();
            check((await Say("put 1 3")).StartsWith("Placed") && Bag(gate) == 1 && Page() == 1, "a Twin Oath goes on a notable passive: " + said);
            check((await Say("put 1 3")).Contains("already") && Bag(gate) == 1, "two do not fit in one place");
            check(S(Stat.ImmuneToElementalAilments) == immune, "one Twin Oath gives nothing");
            check((await Say("list")).Contains("until two"), "and the list says so");
            check((await Say("put 1 6")).StartsWith("Placed") && S(Stat.ImmuneToElementalAilments) == immune + 1, "two of it work: immune to Elemental Ailments");
            await Drake(5); check(S(Stat.ImmuneToElementalAilments) == immune && Page() == 2 && (await Say("list")).Contains("(off"), "with too few passives one is off, and it stays");
            await Drake(9); check(S(Stat.ImmuneToElementalAilments) == immune + 1, "with the passives back it works again");
            await Drake(9, 1); check(S(Stat.ImmuneToElementalAilments) == immune, "a pet in another slot does not use them"); await Drake(9);
            string took = await Say("take 1 6"); check(took.StartsWith("Taken") && Bag(gate) == 1 && S(Stat.ImmuneToElementalAilments) == immune, "taken out, it stops: " + took);
            await Say("take 1 3"); var again = Game.CharacterPlayerStats(player); check(Page() == 0 && bare.All(b => again.GetValueOrDefault(b.Key) == b.Value) && again.All(a => bare.GetValueOrDefault(a.Key) == a.Value), "with all out every stat is as before");

            // Mythic Seals: nothing with one or two, Headhunter's theft with three.
            {
                uint crown = Hash(Items + "MythicSeal"); string mythic = await Say("give mythic"); uint flame = Hash(Items + "FlameSeal"); check(Bag(crown) == 3 && Bag(flame) == 3 && Bag(gate) == 2, "three of each Mythic Seal and nothing else: " + mythic);
                var seal = items.Items(0).First(i => i.Item.TypeHash == crown).Item; check(seal is { Rarity: ItemRarity.Unique, Identified: true } && Ids(seal).SequenceEqual(["PetShopTestSealStolenCrown"]), "it is a unique with its one line");
                string Whole(Item? i) => i is null ? "" : System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(i, mods)); Console.WriteLine($"  divine {(Use(seal, "CurrencyModValues") is null ? "refused" : "used")}");
                check(Whole(Use(seal, "CurrencyModValues") ?? seal) == Whole(seal) && Use(seal, "CurrencyUpgradeToRare") is null && Use(seal, "CurrencyRerollRare") is null && Use(seal, "CurrencyAddModToRare") is null, "no orb changes it");
                long[] Free(uint t) => [.. items.Items(0).Where(i => i.Item.TypeHash == t).Select(i => i.Id)];
                Task Set(int place, long id) => wish("SealPut", $$"""{"Place":{{place}},"Id":{{id}}}"""); Task Out(int place) => wish("SealTake", $$"""{"Place":{{place}}}""");
                var affixes = mods.All.Where(m => m.Domain == 3 && m.GenerationType is 1 or 2 && m.Domain == 3 && m.Name.Length > 0 && m.Stats.Count > 0 && m.Name is not ("Fractured" or "Inner Treasure" or "Soul Conduit")).Take(3).ToArray();
                var steal = typeof(GameServer.Modules.M_uniquebelts.UniqueBeltsModule).Assembly.GetTypes().Single(t => t.Name == "UniqueBeltsFeature").GetMethod("StealMonsterMods", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
                int Kill(MonsterRarity rarity = MonsterRarity.Rare)
                {
                    var set = new MonsterModSet([.. affixes.Select(m => new ItemMod(ModSection.Explicit, m.Hash, m.MaxValues()))], [], MonsterModEffects.None);
                    steal.Invoke(null, [player, new SpawnedMonster("rare@1", new GameServer.Core.World.PlayerWalk(100, 100, 1), 40, 10, 500) { ObjectId = 4242, Rarity = rarity, Mods = set }]); return player.StolenMods.Count;
                }
                int source = S(StolenMods.SourceStat); check(source == 0 && player.PlayerLife != 0 && affixes.Length == 3, "without them the character has no such effect, and the monster has 3 modifiers");
                long[] three3 = Free(crown); await Set(0, three3[0]); check(Page() == 0, "it does not go on a small passive");
                await Set(2, three3[0]); check(Page() == 1 && S(StolenMods.SourceStat) == 0 && Kill() == 0, "one of them steals nothing");
                await Set(5, three3[1]); check(Page() == 2 && S(StolenMods.SourceStat) == 0 && Kill() == 0 && (await Say("list")).Contains("until three"), "two steal nothing, and the list says so");
                await Set(8, three3[2]); check(Page() == 3 && S(StolenMods.SourceStat) == 60_000, "three work"); var whole3 = Game.CharacterPlayerStats(player);
                check(!whole3.ContainsKey(Stat.OldDoNotUseLifeLeechFromAttackDamagePermyriadVsChilledEnemies), "the line's own stat stays out of the character's");
                check(Kill(MonsterRarity.Magic) == 0, "a Magic monster gives nothing"); check(Kill() == 3, $"a slain Rare monster gives its modifiers: {string.Join(", ", affixes.Select(a => a.Name))}");
                double t0 = Game.AreaTime(player); var left = player.StolenMods.Step(t0, false); check(left is { Stacks: 3, Remaining: > 59 and <= 60.1 }, $"for 60 seconds ({left?.Remaining:0.0})");
                check(player.StolenMods.Step(t0 + 61, false) is null or { Stacks: 0 } && player.StolenMods.Count == 0, "and then they are gone");
                await Drake(8); check(S(StolenMods.SourceStat) == 0 && Page() == 3, "with the third passive not allocated it stops"); await Drake(9); check(S(StolenMods.SourceStat) == 60_000, "and works again with it");
                await Say("give mythic"); await Set(11, Free(crown)[0]); check(Page() == 3, "a fourth of the same does not fit"); await Set(11, Free(gate)[0]); await Set(14, Free(gate)[0]); check(Page() == 4, "with one Twin Oath the limit of 4 Greater Seals is full");
                await Out(11); await Out(8); check(S(StolenMods.SourceStat) == 0 && Page() == 2, "taken out, it stops");
                int Adds(Item c) => ItemModStats.Sum([c], mods).GetValueOrDefault(Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies); Item big = known!;
                for (int i = 0; i < 200 && Adds(big) == 0; i++) big = Use((Item)typeof(PetShopTestMod).Assembly.GetTypes().Single(t => t.Name == "SealItems").GetMethod("MakeCodicil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, [player, random])!, "CurrencyIdentification")!;
                var closed = items.Items(0).First(i => i.Item.TypeHash == codicil); Saves.Atomically(() => { items.Remove(0, closed.Id); items.Put(0, closed with { Item = big }); });
                await Set(27, Free(codicil)[0]); await Set(30, Free(crown)[0]); check(S(StolenMods.SourceStat) == 0, "in a slot of a Codicil it needs the main buff, too"); await Drake(10);
                check(Adds(big) > 0 && Page() == 4 && S(StolenMods.SourceStat) == 60_000, "it goes in a Codicil's Greater slot, and counts as the third");
                foreach (int p in new[] { 30, 27, 2, 5 }) await Out(p); await Drake(9); check(Page() == 0 && S(StolenMods.SourceStat) == 0, "all out again");
                // The second one: +1 to the most Charges of each kind, with three of it, and never with two and one of the first.
                var lit = items.Items(0).First(i => i.Item.TypeHash == flame).Item; check(lit is { Rarity: ItemRarity.Unique, Identified: true } && Ids(lit).SequenceEqual(["PetShopTestSealThreefoldFlame_2"]), "the Threefold Flame is a unique with its one line");
                (int, int, int) Most() => (S(Stat.MaxEnduranceCharges), S(Stat.MaxFrenzyCharges), S(Stat.MaxPowerCharges)); var usual = Most(); var one = (usual.Item1 + 1, usual.Item2 + 1, usual.Item3 + 1); long[] flames = Free(flame);
                await Set(0, flames[0]); check(Page() == 0, "it does not go on a small passive"); await Set(2, flames[0]); await Set(5, flames[1]); check(Page() == 2 && Most() == usual && (await Say("list")).Contains("Threefold Flame gives nothing until three"), "two of it give nothing, and the list says so");
                await Set(8, Free(crown)[0]); check(Page() == 3 && Most() == usual && S(StolenMods.SourceStat) == 0, "a Stolen Crown does not count as the third"); await Out(8);
                await Set(8, flames[2]); check(Page() == 3 && Most() == one && S(StolenMods.SourceStat) == 0, $"three give +1 to each: {usual} to {Most()}, and steal nothing"); check(!(await Say("list")).Contains("gives nothing"), "the list is content");
                check(!Game.CharacterPlayerStats(player).ContainsKey(Stat.OldDoNotUseManaLeechFromPhysicalDamageWithClawPct), "its line's own stat stays out of the character's");
                await Set(11, Free(flame)[0]); check(Page() == 3, "a fourth of the same does not fit"); await Drake(8); check(Most() == usual, "with the third passive not allocated it stops"); await Drake(9); check(Most() == one, "and works again with it");
                foreach (int p in new[] { 2, 5, 8 }) await Out(p); check(Page() == 0 && Most() == usual, "all out again");
                Saves.Atomically(() => { foreach (var o in items.Items(0).Where(i => i.Item.TypeHash == flame).ToArray()) items.Remove(0, o.Id); });
                string Text3(Item i) => System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(i, mods)); check(Text3(CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(Text3(lit))!, catalog)) == Text3(lit), "it is saved and read back whole");
                Saves.Atomically(() => { foreach (var o in items.Items(0).Where(i => i.Item.TypeHash == crown).ToArray()) items.Remove(0, o.Id); var c = items.Items(0).First(i => i.Item.TypeHash == codicil); items.Remove(0, c.Id); items.Put(0, c with { Item = known! }); });
                string Text2(Item i) => System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(i, mods)); check(Text2(CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(Text2(seal))!, catalog)) == Text2(seal), "it is saved and read back whole");
            }

            // The bonuses of a Lesser Seal, and the passive it replaces.
            check((await Say("put 1 1")).StartsWith("Placed"), "a Lesser Seal goes on a small passive: " + said); var on = Game.CharacterPlayerStats(player).ToDictionary();
            var changed = on.Keys.Union(bare.Keys).Where(k => on.GetValueOrDefault(k) != bare.GetValueOrDefault(k)).ToDictionary(k => k, k => on.GetValueOrDefault(k) - bare.GetValueOrDefault(k));
            Console.WriteLine("  changed: " + string.Join(", ", changed.Select(c => $"{Name(c.Key)} {c.Value:+0;-0}"))); check(changed.Count > 0, "its bonuses count and its passive does not");
            check((await Say("put 1 2")).StartsWith("Placed") && (await Say("put 1 3")).StartsWith("Placed") && (await Say("put 1 4")).Contains("none in your inventory"), "a kind that is not in the inventory is refused");
            check((await Say("put 1 codicil")).StartsWith("Placed") && Bag(codicil) == 0, "the identified Codicil goes in: " + said);
            var (greater, small) = (ItemModStats.Sum([known!], mods).GetValueOrDefault(Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies), ItemModStats.Sum([known!], mods).GetValueOrDefault(Stat.OldDoNotUseLifeLeechPermyriadVsShockedEnemies));
            check(greater + small is >= 1 and <= 5, $"it adds {greater} Greater and {small} Lesser slots");
            if (greater + small < 5) check((await Say("put 1 slot 5")).Contains("no such slot"), "a slot it does not add is refused");
            await Say(greater > 0 ? "take 1 3" : "take 1 1"); check((await Say("put 1 slot 1")).StartsWith("Placed"), "a Seal goes in its first slot: " + said);
            check((await Say("take 1 codicil")).Contains("first"), "a Codicil with Seals in its slots stays");
            foreach (string bad in new[] { "", "put", "put 0 1", "put 4 1", "put 1 0", "put 1 10", "put 1 slot", "put 1 slot 6", "put 1 slot 0", "take x y", "nonsense", "put 1 -1" }) { int held = Page(); if (!(await Say(bad)).Contains("/seals give") || Page() != held) check(false, "bad command: " + bad); }

            // The client is not told, and nothing else puts items there.
            check(GameEvents.ResolveInventoryItems(player, 90) is { Count: 0 } && GameEvents.ResolveInventoryItems(player, 91) is { Count: 0 } && GameEvents.ResolveInventoryItems(player, 0) is null, "the client is not told of the two inventories");
            check(GameEvents.FirstInventoryRefusal(player, 90, rare) is not null && GameEvents.FirstInventoryRefusal(player, 91, rare) is not null && GameEvents.FirstInventoryRefusal(player, 0, rare) is null, "only the page puts items there");

            // The window: the same through its messages, with the item's number.
            {
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
                var assembly = typeof(PetShopTestMod).Assembly; var subscribed = GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player).Select(s => s.Item2.Target).First(t => t?.GetType().Name == "PetBridge")!;
                var onSeals = (Delegate)subscribed.GetType().GetFields(any).Select(f => f.GetValue(subscribed)).First(v => v is Func<Player, object, Task>)!; // leads to the mod, and so to its board
                var mod = onSeals.Target as PetShopTestMod ?? onSeals.Target!.GetType().GetFields(any).Select(f => f.GetValue(onSeals.Target)).OfType<PetShopTestMod>().First();
                object board = typeof(PetShopTestMod).GetField("_seals", any)!.GetValue(mod)!; var stateOf = board.GetType().GetMethod("StateOf", any)!;
                SealsState State() => (SealsState)stateOf.Invoke(board, [player, ""])!;
                Task Put(int place, long id) => wish("SealPut", $$"""{"Place":{{place}},"Id":{{id}}}"""); Task Take(int place) => wish("SealTake", $$"""{"Place":{{place}}}""");
                long On(int place) => State().Items.FirstOrDefault(i => i.Place == place)?.Id ?? 0;
                foreach (var i in State().Items) Console.WriteLine($"  {i.Place}: {i.Name} | {i.Base} | {string.Join("; ", i.Lines)}");
                var shown = State(); check(shown.Free && shown.Greater[0] == greater && shown.Lesser[0] == small && shown.Items.Length == Page() + Bag(lesser) + Bag(gate) + Bag(codicil), "the window is told of every Seal and slot");
                check(shown.Items.All(i => i.Lines.All(l => !l.Contains('{')) && i.Name.Length > 0), "each with its name and lines");
                string written = (string)assembly.GetType("Vaalytics.Mods.PetShopTest.PetBridge")!.GetMethod("Write", any, [typeof(SealsState)])!.Invoke(null, [shown])!; var read = System.Text.Json.JsonSerializer.Deserialize<SealsState>(written, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
                check(read.Items.Length == shown.Items.Length && read.Items.Zip(shown.Items).All(p => p.First.Id == p.Second.Id && p.First.Name == p.Second.Name && p.First.Lines.SequenceEqual(p.Second.Lines)) && read.Greater.SequenceEqual(shown.Greater), $"the message reads back whole ({written.Length} letters)");
                await wish("SealsAsk", "{}");

                foreach (int p in Enumerable.Range(0, SealsState.Places).Reverse()) if (On(p) != 0) await Take(p); check(Page() == 0 && State().Greater.Sum() + State().Lesser.Sum() == 0, "all taken out through the window");
                Saves.Atomically(() => { for (int i = 0; i < 10; i++) { var c = items.FreeCell(0, 1, 1, Game.ShapeOf)!.Value; items.Add(0, c.X, c.Y, rare); } for (int i = 0; i < 4; i++) { var c = items.FreeCell(0, 1, 1, Game.ShapeOf)!.Value; items.Add(0, c.X, c.Y, items.Items(0).First(o => o.Item.TypeHash == gate).Item); } });
                long[] small10 = [.. State().Items.Where(i => i.Kind == 1).Select(i => i.Id)], twins = [.. State().Items.Where(i => i.Kind == 2).Select(i => i.Id)]; long book2 = State().Items.First(i => i.Kind == 3 && i.Known).Id; int total = State().Items.Length;
                await Put(0, small10[0]); await Put(1, small10[1]); check(On(0) == small10[0] && On(1) == small10[1], "exactly the clicked one is placed");
                var cell = items.Items(0).First(i => i.Id == small10[2]); await Put(0, small10[2]); var came = items.Items(0).FirstOrDefault(i => i.Id == small10[0]);
                check(On(0) == small10[2] && came is not null && (came.X, came.Y) == (cell.X, cell.Y) && State().Items.Length == total, "over another one they change places");
                await Put(2, small10[3]); await Put(3, twins[0]); await Put(27, small10[3]); await Put(30, small10[3]); await Put(4, 987654321); await Put(1, small10[2]); check(On(2) + On(3) + On(27) + On(30) + On(4) == 0 && On(1) == small10[1] && State().Items.Length == total, "a wrong kind, a missing slot, an unknown number and one that is on the page are refused");
                await Put(2, twins[0]); await Put(5, twins[1]); await Put(8, twins[2]); check(On(2) != 0 && On(5) != 0 && On(8) == 0, "at most two of the same Twin Oath"); await Put(5, twins[2]); check(On(5) == twins[2], "one of the two can be swapped for a third");
                foreach (var (p, id) in new[] { 3, 4, 6, 7, 9, 10, 12, 13 }.Zip(small10.Where(s => s != small10[2] && s != small10[1]))) await Put(p, id); check(Enumerable.Range(0, 27).Count(p => p % 3 != 2 && On(p) != 0) == 9, "at most nine Lesser Seals");
                await Put(27, book2); check(On(27) == book2, "a Codicil goes in its slot"); int first = 30, wants = State().Greater[0] > 0 ? 2 : 1;
                if (wants == 2) { await Take(2); await Put(first, twins[0]); } else await Put(first, State().Items.First(i => i.Place < 0 && i.Kind == 1).Id);
                check(On(first) != 0, "and a Seal in the slot it adds, above the limit of the passives"); await Take(27); check(On(27) == book2, "then the Codicil stays"); int others = items.Items(0).Count(i => i.Item.TypeHash == codicil && i.Item.Identified);
                if (others > 0) { await Put(27, State().Items.First(i => i.Place < 0 && i.Kind == 3 && i.Known).Id); check(On(27) == book2, "and cannot be swapped"); }
                string whole = System.Text.Json.JsonSerializer.Serialize(State());
                foreach (var (type2, bad) in new[] { ("SealPut", "{"), ("SealPut", "[]"), ("SealPut", "{}"), ("SealPut", "null"), ("SealPut", "{\"Place\":0}"), ("SealPut", "{\"Place\":45,\"Id\":1}"), ("SealPut", "{\"Place\":-1,\"Id\":1}"), ("SealPut", "{\"Place\":0,\"Id\":-5}"), ("SealPut", "{\"Place\":0,\"Id\":1e40}"), ("SealPut", "{\"Place\":\"0\",\"Id\":1}"), ("SealTake", "{\"Place\":1.5}"), ("SealTake", "{\"Place\":4294967296}"), ("SealTake", "{\"Place\":44}"), ("SealTake", "[0]") }) await wish(type2, bad);
                check(System.Text.Json.JsonSerializer.Serialize(State()) == whole, "unsound wishes change nothing");
                var town = player.Layout; player.Use(old); long at0 = On(0); await Take(0); await Put(0, State().Items.First(i => i.Place < 0 && i.Kind == 1).Id); check(On(0) == at0 && !State().Free, "outside a town nothing changes, and the window is told so"); player.Use(town);
                await Task.WhenAll(Enumerable.Range(0, 20).Select(i => i % 2 == 0 ? Take(0) : Put(0, at0))); check(State().Items.Length == System.Text.Json.JsonSerializer.Deserialize<SealsState>(whole)!.Items.Length && State().Items.Select(i => i.Id).Distinct().Count() == State().Items.Length, "twenty wishes at once lose and double nothing");
            }

            // Saving.
            foreach (var item in new[] { rare, known!, book, items.Items(90).First(i => i.Item.TypeHash == gate).Item })
            {
                string Text(Item i) => System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(i, mods)); string text = Text(item);
                var back = CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(text)!, catalog); check(Text(back) == text && Ids(back).SequenceEqual(Ids(item)), $"{string.Join('+', Ids(item))} is saved and read back whole");
            }
            var seen = new Dictionary<int, int>(); for (int i = 0; i < 40; i++) { Saves.Atomically(() => { foreach (var o in items.Items(0).ToArray()) items.Remove(0, o.Id); }); await Say("give"); var sums = ItemModStats.Sum([items.Items(0).First(o => o.Item.TypeHash == codicil).Item with { Identified = true }], mods); int n = sums.GetValueOrDefault(Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies) + sums.GetValueOrDefault(Stat.OldDoNotUseLifeLeechPermyriadVsShockedEnemies); seen[n] = seen.GetValueOrDefault(n) + 1; }
            check(seen.Keys.All(k => k is >= 1 and <= 5) && seen.Count >= 3, "40 Codicils: " + string.Join(", ", seen.OrderBy(k => k.Key).Select(k => $"{k.Value} with {k.Key}")));

            // A full inventory loses nothing.
            while (items.FreeCell(0, 1, 1, Game.ShapeOf) is { } cell) Saves.Atomically(() => items.Add(0, cell.X, cell.Y, plain));
            int before = Page(); check((await Say("take 1 1")).Contains("full") && Page() == before, "a full inventory: it stays on the page"); check((await Say("give")).Contains("only 0"), "and nothing is handed out");

            // Destroying.
            var stash = Game.PersonalStashOf(player); Console.WriteLine($"  stash tabs {stash.Count}");
            int all = Page() + items.Items(0).Count; check((await Say("destroy")).Contains($"{all} ") && Page() == before, "destroying asks first: " + said);
            string destroyed = await Say("destroy confirm"); check(Page() == 0 && items.Items(0).Count == 0 && destroyed.StartsWith($"Destroyed: {all}"), "and destroys all: " + destroyed);
            check((await Say("destroy confirm")).Contains("no Seals"), "with none left it says so");
            var end = Game.CharacterPlayerStats(player); check(bare.All(b => end.GetValueOrDefault(b.Key) == b.Value), "and the bonuses are gone");

            // The found Seals: a Drake Seal is magic with one modifier, a Lion Seal rare with two of another list, and no orb changes them.
            {
                Item[] drakes = [.. Enumerable.Range(0, 1200).Select(_ => SealItems.MakeDrake(player, random)!)], lions = [.. Enumerable.Range(0, 1200).Select(_ => SealItems.MakeLion(player, random)!)];
                bool InRange(Item i) => i.Mods.All(m => mods.ByHash(m.Hash)!.Stats.Zip(m.Values).All(v => v.Second >= v.First.Min && v.Second <= v.First.Max));
                check(drakes.All(i => i is { Rarity: ItemRarity.Magic, Identified: true, Mods.Count: 1 } && InRange(i)) && drakes.SelectMany(Ids).ToHashSet().SetEquals(SealRows.Magic) && SealRows.Magic.Length == 12, "a Drake Seal has one of its 12 modifiers, and all of them occur");
                check(lions.All(i => i is { Rarity: ItemRarity.Rare, Identified: true, Mods.Count: 2 } && Ids(i).Distinct().Count() == 2 && InRange(i)) && lions.SelectMany(Ids).ToHashSet().SetEquals(SealRows.Rare) && SealRows.Rare.Length == 12, "a Lion Seal has two different ones of its 12, and all of them occur");
                bool Charge(string id) => id.EndsWith("Charge") || id.Contains("Charge_"); double charged = lions.Count(i => Ids(i).Any(Charge)) / 1200.0;
                check(SealRows.Rare.Count(Charge) == 3 && lions.All(i => Ids(i).Count(Charge) <= 1 && !Ids(i).Any(id => id.Contains("RareCharges"))) && Math.Abs(charged - .2) < .045, $"never two kinds of Charges on one, and never all three; {charged:0.0%} have one kind");
                var often = drakes.SelectMany(Ids).CountBy(i => i).Select(c => c.Value).ToArray(); check(often.Min() > 60 && often.Max() < 145, $"each about as often ({often.Min()} to {often.Max()} of 1200)");
                string[] orbs = ["CurrencyUpgradeToMagic", "CurrencyRerollMagic", "CurrencyAddModToMagic", "CurrencyUpgradeMagicToRare", "CurrencyUpgradeToRare", "CurrencyRerollRare", "CurrencyAddModToRare", "CurrencyModValues", "CurrencyRemoveMod", "CurrencyConvertToNormal", "CurrencyCorrupt", "CurrencyImplicitMod", "CurrencyUpgradeRandomly"];
                string[] real = [.. orbs.Where(o => catalog.ByHash(Hash(Orb + o)) is not null)], took2 = [.. real.Where(o => Use(drakes[0], o) is not null || Use(lions[0], o) is not null)];
                check(real.Length >= 11 && took2.Length == 0, $"none of {real.Length} orbs changes one{(took2.Length > 0 ? ", but " + string.Join(", ", took2) : "")}");
                foreach (var one in new[] { drakes[0], lions[0] }) { string text = System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(one, mods)); var read = CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(text)!, catalog); check(System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(read, mods)) == text && Ids(read).SequenceEqual(Ids(one)), $"{string.Join('+', Ids(one))} is saved and read back whole"); }

                async Task Empty() { foreach (int p in Enumerable.Range(0, SealsState.Places).Reverse()) await wish("SealTake", $$"""{"Place":{{p}}}"""); Saves.Atomically(() => { foreach (var o in items.Items(0).ToArray()) items.Remove(0, o.Id); }); }
                async Task<bool> Lay(int place, Item what) { long id = 0; int held = Page(); Saves.Atomically(() => id = items.Add(0, 0, 0, what).Id); await wish("SealPut", $$"""{"Place":{{place}},"Id":{{id}}}"""); bool lies = items.Items(90).Concat(items.Items(91)).Any(i => i.Id == id); Saves.Atomically(() => { foreach (var o in items.Items(0).ToArray()) items.Remove(0, o.Id); }); return lies; }
                Item With(Item[] of, params string[] ids) => of.First(i => ids.All(Ids(i).Contains));
                await Drake(9); check(!await Lay(2, drakes[0]) && !await Lay(0, lions[0]) && Page() == 0, "a Drake Seal does not go on a notable passive, a Lion Seal not on a small one");
                string m0 = SealRows.Magic[0], r0 = SealRows.Rare[0];
                check(await Lay(0, With(drakes, m0)) && await Lay(1, With(drakes, m0)) && !await Lay(3, With(drakes, m0)) && await Lay(3, With(drakes, SealRows.Magic[1])), "two with the same modifier fit, a third does not, one with another does");
                uint stat = mods.ById(m0)!.Stats[0].Id; check(S(stat) == items.Items(90).Where(i => Ids(i.Item)[0] == m0).Sum(i => i.Item.Mods[0].Values[0]), "the two add up");
                check(await Lay(2, With(lions, r0, SealRows.Rare[1])) && await Lay(5, With(lions, r0, SealRows.Rare[2])) && !await Lay(8, With(lions, r0, SealRows.Rare[3])) && await Lay(8, With(lions, SealRows.Rare[1], SealRows.Rare[2])), "of a Lion Seal's two modifiers each counts for that limit");
                Item wide = known!; for (int i = 0; i < 2000 && ItemModStats.Sum([wide], mods) is var a && (a.GetValueOrDefault(Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies) == 0 || a.GetValueOrDefault(Stat.OldDoNotUseLifeLeechPermyriadVsShockedEnemies) == 0); i++) wide = SealItems.MakeCodicil(player, random)! with { Identified = true };
                int greaterSlots = ItemModStats.Sum([wide], mods).GetValueOrDefault(Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies); check(await Lay(27, wide) && !await Lay(30 + greaterSlots, With(drakes, m0)) && await Lay(30 + greaterSlots, With(drakes, SealRows.Magic[2])) && !await Lay(30, With(lions, r0, SealRows.Rare[4])) && await Lay(30, With(lions, SealRows.Rare[5], SealRows.Rare[6])), "the slots of a Codicil take them, and count for that limit");
                await Empty(); check(Page() == 0, "all out again");
                // Limited to: 1, whatever the kind of Charges, on a passive or in a Codicil, and the one no longer made counts, too.
                string[] kinds = [.. SealRows.Rare.Where(Charge)]; string[] calm = [.. SealRows.Rare.Where(r => !Charge(r))]; Item[] raise = [.. kinds.Select((k, n) => With(lions, k, calm[n]))];
                Item former = raise[0] with { Mods = [mods.ById(SealRows.Affixes.First(a => a.Id.Contains("RareCharges")).Id)!.With(ModSection.Explicit, [1, 1, 1], random)] };
                check(raise.Append(former).All(SealItems.HasCharges) && !lions.Any(i => SealItems.HasCharges(i) != Ids(i).Any(Charge)) && !drakes.Any(SealItems.HasCharges), "a Seal with any kind of Charges is limited, no other is");
                check(await Lay(2, raise[0]) && !await Lay(5, raise[1]) && !await Lay(5, raise[2]) && !await Lay(5, raise[0]) && !await Lay(5, former) && Page() == 1, "one Seal with Charges fits, a second of any kind does not");
                check(await Lay(5, With(lions, calm[4], calm[5])), "one without Charges still does"); check(await Lay(2, raise[1]), "in the place of the one that lies there another kind fits"); await Empty();
                check(await Lay(2, former) && !await Lay(5, raise[2]), "the older Seal with all three counts as the one"); await Empty();
                int small3 = 0; foreach (var (place, n) in Enumerable.Range(0, 27).Where(p => p % 3 != 2).Take(12).Select((p, n) => (p, n))) if (await Lay(place, With(drakes, SealRows.Magic[n]))) small3++;
                int large = 0; foreach (var (place, n) in new[] { 2, 5, 8, 11, 14 }.Select((p, n) => (p, n))) if (await Lay(place, With(lions, SealRows.Rare[n * 2], SealRows.Rare[n * 2 + 1]))) large++;
                check(small3 == 9 && large == 4, $"nine small and four notable ones at most ({small3} and {large})");
                await Empty(); string all12 = await Say("give magic"); check(items.Items(0).Count == 12 && items.Items(0).SelectMany(i => Ids(i.Item)).Distinct().Count() == 12, "/seals give magic: " + all12);
                Saves.Atomically(() => { foreach (var o in items.Items(0).ToArray()) items.Remove(0, o.Id); }); string all10 = await Say("give rare"); check(items.Items(0).Count == 12 && items.Items(0).SelectMany(i => Ids(i.Item)).Distinct().Count() == 12, "/seals give rare: " + all10);
                foreach (var i in items.Items(0).Take(3).Append(new(0, 0, 0, With(drakes, m0)))) Console.WriteLine($"  {SealItems.Title(i.Item, mods)}: {string.Join(" | ", SealItems.Lines(i.Item, mods))}");
                await Empty(); var last = Game.CharacterPlayerStats(player); check(bare.All(b => last.GetValueOrDefault(b.Key) == b.Value), "and every stat is as at first");
            }
        }
        finally { player.Use(old); }
        await send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); // as it was before
    }
}
