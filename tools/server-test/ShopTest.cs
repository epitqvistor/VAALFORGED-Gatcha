using System.Reflection;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The Reliquary of the hideout without the game: LocalExile's own decoration code with the merged tables, the click, the prices and what is bought.</summary>
public static class ShopTest
{
    public static async Task Run(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish, Action<bool, string> check)
    {
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        var items = Game.ItemsOf(player); var stash = Game.PersonalStashOf(player); var catalog = Game.ItemsFor(player);
        var wire = new CubeTest.Wire(); wire.Listen(player);
        uint chaos = SealShop.Chaos, divine = SealShop.Divine;
        static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();
        async Task<JsonElement> Ask(string type, string json) { wire.Take(""); await wish(player, type, json); return wire.Take("ShopState").LastOrDefault(); }
        // Places 0-3 are magic, 4 and 5 rare, 6 mythical.
        Task<JsonElement> Buy(int place) => Ask("ShopBuy", $$"""{"Place":{{place}}}""");
        static string Told(JsonElement e) => e.GetProperty("refused").GetString()!;
        int Bag(uint type) => items.Count(0, type);
        InventoryItem[] Seals() => [.. items.Items(0).Where(i => SealItems.KindOf(i.Item) != SealItems.Kind.None)];
        void Clear() { foreach (var i in items.Items(0).ToArray()) items.Remove(0, i.Id); }
        void Put(uint orb, int n) { int left = n; while (left > 0) { int some = Math.Min(left, 10); var at = items.FreeCell(0, 1, 1, Game.ShapeOf)!.Value; items.Add(0, at.X, at.Y, ItemCatalog.Create(catalog.ByHash(orb)!) with { StackSize = (ushort)some }); left -= some; } }

        // The decoration, as LocalExile sees it.
        uint hash = SealShop.DecorationHash;
        var found = HideoutCatalog.DoodadByHash(hash);
        check(found is { Type: "Metadata/Terrain/Doodads/Mtx/KaruiWell/KaruiWell", Models: ["Metadata/MiscellaneousObjects/Mods/vaalforged-pet-shop-test/HollowReliquaryDecoration.ao"] }, $"the merged tables hold the decoration ({found?.Type}, {string.Join(' ', found?.Models ?? [])})");
        check(Game.Mtx.ByHash(hash) is { } record && Game.OwnedRecord(player, record.Id)?.MtxTypeHash == hash, "every account owns it");
        var feature = Assembly.Load("HideoutEditing").GetTypes().Single(t => t.GetMethod("CanPlaceDecoration", any) is not null);
        check((bool)feature.GetMethod("CanPlaceDecoration", any)!.Invoke(null, [hash])!, "Hideout Editing lets it be placed");
        check(!(bool)feature.GetMethod("CanPlaceDecoration", any)!.Invoke(null, [0x12345678u])!, "and nothing that is not in the tables");
        var spawn = (Task<uint?>)feature.GetMethod("SpawnDecorationObject", any)!.Invoke(null, [player, new Game.SavedHideoutDecoration("deco:test", hash, 110, 100, 0f, 0, false), "test", null])!;
        uint? id = await spawn.WaitAsync(TimeSpan.FromSeconds(10));
        check(id is not null && player.HideoutDoodads.ContainsKey(id.Value), "it stands in the hideout");
        if (id is null) return;

        // The click.
        async Task<bool> Use(uint target) => await GameEvents.AnyObjectUse(player, new(target, 0, 1, 0), Game.AreaTime(player)).WaitAsync(TimeSpan.FromSeconds(20));
        wire.Take(""); await wish(player, "ShopBuy", """{"Place":0}"""); await wish(player, "ShopRefresh", "{}"); check(wire.Take("ShopShut").Length == 2, "nothing is sold before it was used");
        player.Walk.Teleport(104, 100, Game.AreaTime(player)); wire.Take("");
        check(!await Use(id.Value + 999), "a click on something else is not ours"); check(await Use(id.Value), "a click on it is ours");
        JsonElement s = wire.Take("ShopState").LastOrDefault();
        check(s.ValueKind == JsonValueKind.Object && Int(s, "event") == 1 && s.GetProperty("costs").EnumerateArray().Select(c => c.GetInt32()).SequenceEqual([10, 30, 5]) && Int(s, "chaos") == 0, "it speaks: 10 and 30 Chaos, 5 Divine Orbs");
        check(s.GetProperty("shelf").EnumerateArray().Select(c => c.GetInt32()).SequenceEqual([0, 0, 0, 0, 1, 1, 2]) && Int(s, "sold") == 0 && Int(s, "refresh") == 2, "seven Seals lie on the shelf, none is sold, a full one costs 2 Divine Orbs");

        // Buying.
        Saves.Atomically(() => { Clear(); Put(chaos, 9); });
        s = await Buy(0); check(Int(s, "event") == 0 && s.GetProperty("refused").GetString()!.Contains("Chaos") && Bag(chaos) == 9 && Seals().Length == 0, "9 Chaos Orbs are too few, and stay");
        Saves.Atomically(() => Put(chaos, 1));
        s = await Buy(0); check(Int(s, "event") == 2 && Bag(chaos) == 0 && Int(s, "chaos") == 0, "a Magic Seal costs 10 Chaos Orbs");
        check(Int(s, "sold") == 1 && Int(s, "place") == 0 && SealShop.SoldTo(player) == 1, "its place is out of stock, and that is saved");
        Saves.Atomically(() => Put(chaos, 20)); JsonElement gone = await Buy(0); check(Int(gone, "event") == 0 && Told(gone).Contains("out of stock") && Bag(chaos) == 20, "it is not sold a second time");
        gone = await Buy(3); check(Int(gone, "event") == 2 && Int(gone, "sold") == 9 && Bag(chaos) == 10, "another Magic Seal still is");
        var second = Seals()[^1]; Saves.Atomically(() => items.Remove(0, second.Id));
        check(Seals() is [{ Item.Rarity: ItemRarity.Magic } one] && SealItems.KindOf(one.Item) == SealItems.Kind.Drake && s.GetProperty("bought").GetProperty("id").GetInt64() == one.Id && s.GetProperty("bought").GetProperty("lines").GetArrayLength() == 1, "it is a Drake Seal, lies in the inventory and is shown as it is");
        Saves.Atomically(() => { Clear(); Put(divine, 4); }); s = await Buy(6); check(Int(s, "event") == 0 && Bag(divine) == 4, "4 Divine Orbs are too few");
        Saves.Atomically(() => Put(divine, 1)); s = await Buy(6); check(Int(s, "event") == 2 && Bag(divine) == 0 && Seals() is [{ } crown] && SealItems.IsMythic(SealItems.KindOf(crown.Item)), "a Mythical Seal costs 5 Divine Orbs");
        JsonElement told = s.GetProperty("bought");
        bool flame = SealItems.KindOf(Seals()[0].Item) == SealItems.Kind.Flame; string[] itsLines = flame ? ["+1 to Maximum Endurance Charges", "+1 to Maximum Frenzy Charges", "+1 to Maximum Power Charges"] : ["When you Kill a Rare monster, you gain its Modifiers for 60 seconds"];
        check(Int(told, "kind") == (flame ? 7 : 4) && told.GetProperty("name").GetString() == (flame ? "Triune Oath: The Threefold Flame" : "Triune Oath: The Stolen Crown") && told.GetProperty("lines").EnumerateArray().Select(l => l.GetString()).SequenceEqual(["While three of this Seal are on your Pact Page:", .. itsLines]), "it is one of the two, with its own text");
        int flames = Enumerable.Range(0, 400).Count(_ => SealItems.KindOf(SealShop.Roll(player, 2, new(), Random.Shared)!) == SealItems.Kind.Flame); check(flames is > 140 and < 260, $"each of the two comes as often: {flames} of 400 are the Threefold Flame");
        Saves.Atomically(() => Put(divine, 9)); s = await Buy(6); check(Int(s, "event") == 0 && Told(s).Contains("out of stock") && Bag(divine) == 9 && Seals().Length == 1, "the Mythical Seal is sold once, too");

        Saves.Atomically(() => { Clear(); Put(chaos, 10); });
        check(Int(await Buy(4), "event") == 0 && Bag(chaos) == 10, "10 Chaos Orbs are too few for a Rare Seal");
        Saves.Atomically(() => { for (int i = 0; i < 6; i++) Put(chaos, 10); });
        JsonElement[] two = await Two(); check(two.Count(t => Int(t, "event") == 2) == 1 && Bag(chaos) == 40 && Seals().Length == 1, "two wishes at once for one Seal are one purchase, paid once");
        s = await Buy(5); check(Int(s, "event") == 2 && Bag(chaos) == 10 && Int(s, "sold") == 0b1111001, "the second Rare Seal is sold on its own");
        async Task<JsonElement[]> Two() { wire.Take(""); await Task.WhenAll(wish(player, "ShopBuy", """{"Place":4}"""), wish(player, "ShopBuy", """{"place":4}""")); return wire.Take("ShopState"); }

        // A full shelf.
        Task<JsonElement> Refresh() => Ask("ShopRefresh", "{}");
        int was = SealShop.SoldTo(player); Saves.Atomically(() => { Clear(); Put(divine, 1); }); s = await Refresh();
        check(Int(s, "event") == 0 && Told(s).Contains("Divine") && Bag(divine) == 1 && Int(s, "sold") == was, "1 Divine Orb is too few for a full shelf");
        Saves.Atomically(() => Put(divine, 9)); wire.Take(""); await Task.WhenAll(wish(player, "ShopRefresh", "{}"), wish(player, "ShopRefresh", "{}")); two = wire.Take("ShopState");
        check(two.Count(t => Int(t, "event") == 3) == 1 && Bag(divine) == 8 && SealShop.SoldTo(player) == 0, "a full shelf costs 2 Divine Orbs, and two wishes at once pay once");
        s = await Refresh(); check(Int(s, "event") == 0 && Told(s).Contains("Nothing") && Bag(divine) == 8, "a full shelf is not paid for again");

        string why = ""; Saves.Atomically(() => { Clear(); Put(chaos, 4); if (stash.AddStacked(0, ItemCatalog.Create(catalog.ByHash(chaos)!) with { StackSize = 7 }, Game.ShapeOf, out why) is null) throw new InvalidOperationException(why); });
        s = await Ask("ShopAsk", "{}"); check(Int(s, "chaos") == 11, "orbs in the stash count as well");
        s = await Buy(0); check(Int(s, "event") == 2 && Bag(chaos) == 0 && stash.CountOf(chaos) == 1 && Int(s, "chaos") == 1, "the inventory pays first, then the stash");
        Saves.Atomically(() => { Clear(); for (int i = 0; i < 60; i++) Put(chaos, 10); });
        s = await Buy(4); check(Int(s, "event") == 0 && s.GetProperty("refused").GetString()!.Contains("full") && Bag(chaos) == 600 && Int(s, "sold") == 1, "with a full inventory nothing is taken, and the Seal stays on the shelf");
        foreach (Item? sample in new[] { SealShop.Roll(player, 0, new(), new Random(3)), SealShop.Roll(player, 1, new(TwinOath: 0, Codicil: 0), new Random(4)) }) Console.WriteLine($"  sample {SealItems.Title(sample!, catalog.Mods)}: {string.Join(" | ", SealItems.Lines(sample!, catalog.Mods))}");
        foreach (string bad in new[] { "{", "[]", "{}", """{"Place":7}""", """{"Place":-1}""", """{"Place":"1"}""", """{"Place":1e30}""", """{"Place":null}""", """{"Tier":1}""" }) await wish(player, "ShopBuy", bad);
        check(Bag(chaos) == 600, "unreadable wishes buy nothing");

        // Away, dead, another area.
        Saves.Atomically(() => { Clear(); Put(chaos, 50); });
        player.Walk.Teleport(300, 300, Game.AreaTime(player)); s = await Buy(1); check(s.GetProperty("refused").GetString()!.Contains("far") && Bag(chaos) == 50, "too far away");
        player.Walk.Teleport(104, 100, Game.AreaTime(player)); var life = player.PlayerLife; player.PlayerLife = 0; s = await Buy(1); player.PlayerLife = life; check(s.GetProperty("refused").GetString()!.Contains("dead"), "not for the dead");
        var place = typeof(Player).GetProperty("Instance")!; var there = player.Instance; place.SetValue(player, new InstanceState()); wire.Take(""); await wish(player, "ShopBuy", """{"Place":1}"""); check(wire.Take("ShopShut").Length == 1 && Bag(chaos) == 50, "in another area the window closes"); place.SetValue(player, there);
        s = await Ask("ShopAsk", "{}"); check(Int(s, "event") == 0 && Int(s, "chaos") == 51, "a question tells what the character has");

        // What the tiers hold.
        var random = new Random(5); var settings = new ShopSettings(); const int many = 6000;
        Item?[] magic = [.. Enumerable.Range(0, 300).Select(_ => SealShop.Roll(player, 0, settings, random))], rare = [.. Enumerable.Range(0, many).Select(_ => SealShop.Roll(player, 1, settings, random))];
        check(magic.All(i => i is { Rarity: ItemRarity.Magic, Mods.Count: 1 } && SealItems.KindOf(i) == SealItems.Kind.Drake), "every Magic Seal is a Drake Seal with one modifier");
        double Share(SealItems.Kind kind) => rare.Count(i => SealItems.KindOf(i!) == kind) / (double)many;
        check(rare.All(i => i is not null) && Math.Abs(Share(SealItems.Kind.Greater) - .12) < .02 && Math.Abs(Share(SealItems.Kind.Codicil) - .08) < .015, $"a Rare Seal is a Twin Oath in {Share(SealItems.Kind.Greater):0.0%} and a Codicil in {Share(SealItems.Kind.Codicil):0.0%}");
        check(rare.Where(i => SealItems.KindOf(i!) is not (SealItems.Kind.Greater or SealItems.Kind.Codicil)).All(i => i is { Rarity: ItemRarity.Rare, Mods.Count: 2 } && SealItems.KindOf(i) == SealItems.Kind.Lion), "the others are Lion Seals with two modifiers");

        var commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = _ => Task.CompletedTask });
        wire.Take(""); await commands.RunAsync("/hollow shop").WaitAsync(TimeSpan.FromSeconds(10)); check(wire.Take("ShopState").LastOrDefault() is { ValueKind: JsonValueKind.Object } state && Int(state, "event") == 1, "/hollow shop opens it anywhere");
        Saves.Atomically(Clear);
    }
}
