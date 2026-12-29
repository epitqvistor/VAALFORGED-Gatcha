using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The Reliquary's rewards without the game: the table, the rules, the items and the answers to the client half.</summary>
public static partial class CubeTest
{
    static Action<bool, string> check = null!;

    /// <summary>What LocalExile's Settings&lt;T&gt; gives for an untouched settings.json.</summary>
    public static object Defaults(Type type)
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "mods", "vaalforged-pet-shop-test", "settings.json"))) folder = Path.GetDirectoryName(folder);
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder!, "mods", "vaalforged-pet-shop-test", "settings.json")));
        var made = type.GetConstructors()[0];
        return made.Invoke([.. made.GetParameters().Select(p => Value(file.RootElement.GetProperty("settings").EnumerateObject()
            .Single(s => s.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase)).Value.GetProperty("default")))]);
        static object Value(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : e.GetBoolean();
    }

    public static object Calm(Type type) => Defaults(type) is RewardSettings rewards ? rewards with { Skull = 0, Omen = 0 } : Defaults(type) is WorldSettings world ? world with { AlwaysReliquary = true } : Defaults(type);

    static RewardSettings Plain => (RewardSettings)Defaults(typeof(RewardSettings)) with { Skull = 0, Omen = 0 };
    static RewardTable TableOf(RewardSettings s, Func<RewardRow, bool>? known = null, List<string>? log = null) =>
        RewardTable.Build(RewardRows.All, s, known ?? (_ => true), line => log?.Add(line));

    public static async Task Run(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish, Action<bool, string> to)
    {
        check = to;
        Table(player);
        Rules();
        Few();
        await InMap(player, () => Items(player));
        await InMap(player, () => Desk(player, make, mod, wish));
    }

    /// <summary>Settings that leave fewer rewards than there are places.</summary>
    static void Few()
    {
        RewardTable t = TableOf(Plain with { Currency = 0, Uniques = 0, Scarabs = 0, Cards = 0, Special = 0 });
        var rng = new Random(3); CubeSave s = null!, fresh = null!;
        bool done = Task.Run(() => { s = fresh = CubeGame.Open(null, "m", t, rng, _ => { }); for (int i = 0; i < 200; i++) s = CubeGame.Draw(s, s.Turn, t, rng)!.Save; }).Wait(TimeSpan.FromSeconds(5));
        check(done && s.Haul.Length == 200, "Seals alone: a Reliquary and 200 draws, no endless search");
        check(done && t.Plain.All(r => fresh.Offers.Any(o => o.Key == r.Key)), "a reward comes twice only when there is no other");
    }

    static bool Near(double got, double want, double off) => Math.Abs(got / want - 1) <= off;

    static void Table(Player player)
    {
        RewardTable t = TableOf(Plain);
        double Of(string name) => t.Plain.Single(r => r.Name == name).Chance;
        check(Math.Abs(t.Plain.Sum(r => r.Chance) - 1) < 1e-9 && Math.Abs(t.Rare.Sum(r => r.Chance) - 1) < 1e-9, $"both tables add up to 100% ({t.Plain.Count} and {t.Rare.Count} rewards)");
        check(t.Plain.Select(r => r.Key).Distinct().Count() == t.Plain.Count && t.Plain.All(r => t.Find(r.Key) == r) && t.Rare.All(r => t.Find(r.Key) is not null), "every reward has its own key");
        string[] unknown = [.. RewardRows.All.Where(r => !RewardItems.Known(player, r)).Select(r => r.Id)];
        check(unknown.Length == 0, $"no unknown ids{(unknown.Length > 0 ? ": " + string.Join(", ", unknown.Take(20)) : "")}");

        foreach (var (kind, share) in new[] { ("Currency", .43), ("Unique", .17), ("Scarab", .23), ("Divination Card", .14) })
            check(Near(t.Plain.Where(r => r.Kind == kind).Sum(r => r.Chance), share, .02), $"{kind} is {t.Plain.Where(r => r.Kind == kind).Sum(r => r.Chance):0.000} of all");
        check(Of("Mirror of Kalandra") < t.Plain.Where(r => r is { Kind: "Unique", Tier: 0 }).Min(r => r.Chance), "the Mirror is rarer than every T0 unique");
        check(t.Rare.All(r => r.Kind != "Magic Seal") && t.Rare.Any(r => r.Kind == "Rare Seal") && t.Plain.All(r => r.Kind != "Lesser Seal") && t.Rare.Where(r => r.Kind is "Unique" or "Divination Card").All(r => r.Tier <= 2) && t.Rare.Any(r => r.Name == "Mirror of Kalandra"), "rare offerings have Lion Seals but no Drake Seal, and nothing below tier 2");
        check(Of("Rigwald's Charge") > 0, "what the mockup lacked is there");
        check(t.Find(t.Plain.Single(r => r.Name == "Chaos Orb").Key) is { Most: > 1 } && t.Plain.Single(r => r.Name == "Divine Orb") is { Least: 1, Most: 1 }, "common currency comes in stacks, a Divine Orb alone");
        check(t.Plain.All(r => (r.Art.Length > 0 || r.Name == "Rigwald's Charge") && r.Name.Length > 0 && r.Least >= 1 && r.Most >= r.Least), "every reward has a name, an amount and, but for Rigwald's Charge, a picture");

        // By the rules of the design: seven rewards and the golden tile, six draws a map.
        const int maps = 300_000;
        var rng = new Random(5); Dictionary<string, int> got = []; int zero = 0, seals = 0;
        void Take(Reward r) { got[r.Name] = got.GetValueOrDefault(r.Name) + 1; if (r.Tier == 0) zero++; if (r.Kind == "Codicil" || r.Kind.EndsWith(" Seal")) seals++; }
        for (int m = 0; m < maps; m++)
        {
            Reward?[] eight = new Reward?[8];
            for (int i = 1; i < 8; i++) eight[i] = t.Pick(rng, Keys(eight), false).Reward;
            for (int d = 0; d < 6; d++)
            {
                int at = rng.Next(8);
                if (eight[at] is { } hit) Take(hit); else Take(t.Pick(rng, new HashSet<string>(), true).Reward);
                eight[at] = null; eight[at] = t.Pick(rng, Keys(eight), false).Reward;
            }
        }
        double Per(string name) => maps / (double)Math.Max(1, got.GetValueOrDefault(name));
        check(Near(Per("Divine Orb"), 51, .10), $"a Divine Orb once in {Per("Divine Orb"):0} maps");
        check(Near(maps / (double)zero, 330, .15), $"anything T0 once in {maps / (double)zero:0} maps");
        check(Near(maps / (double)seals, 6, .15), $"any Seal or Codicil once in {maps / (double)seals:0.0} maps");
        check(Near(Per(SealRows.CrownName), 310, .15), $"the Stolen Crown once in {Per(SealRows.CrownName):0} maps");
        check(Near(Per(SealRows.FlameName), 310, .15), $"the Threefold Flame once in {Per(SealRows.FlameName):0} maps");

        bool same = false;
        for (int n = 0; n < 1000; n++) { HashSet<string> eight = []; for (int i = 0; i < 8; i++) same |= !eight.Add(t.Pick(rng, eight, n % 2 == 0).Reward.Key); }
        check(!same, "never the same twice among the eight");
        var stacks = Enumerable.Range(0, 200_000).Select(_ => t.Pick(rng, new HashSet<string>(), false)).ToArray();
        check(stacks.All(s => s.Count >= s.Reward.Least && s.Count <= s.Reward.Most) && stacks.Any(s => s.Count == 12) && stacks.Any(s => s.Count == 1), "amounts stay in their limits");

        List<string> log = [];
        RewardTable less = TableOf(Plain, r => r.Name != "Divine Orb", log);
        check(Math.Abs(less.Plain.Sum(r => r.Chance) - 1) < 1e-9 && less.Plain.All(r => r.Name != "Divine Orb") && log.Any(l => l.Contains("Divine Orb") || l.Contains("CurrencyModValues")), "an unknown item is left out and logged");
        check(TableOf(Plain with { Uniques = 0 }).Plain.All(r => r.Kind != "Unique"), "a share of 0 turns a kind off");
    }

    static HashSet<string> Keys(IEnumerable<Reward?> eight) => [.. eight.Where(r => r is not null).Select(r => r!.Key)];

    static readonly Pile Golden = new(CubeGame.Gate, 1), Skull = new(CubeGame.Skull, 1);
    static CubeSave At(CubeSave s, params Pile[] offers) => s with { Offers = offers };
    static bool Same(CubeSave a, CubeSave b) => a.Write() == b.Write();
    static string Name(CubeSave s) => string.Join(' ', s.Offers.Select(o => o.Key.Split('/')[^1] + "x" + o.Count));

    static void Rules()
    {
        RewardTable t = TableOf(Plain), cursed = TableOf(Plain with { Skull = .01 });
        var rng = new Random(11); List<string> log = [];
        CubeSave New(string map = "a", CubeSave? before = null, RewardTable? of = null) => CubeGame.Open(before, map, of ?? t, rng, log.Add);
        static int Different(CubeSave s) => s.Offers.Select(o => o.Key).Distinct().Count();

        CubeSave s = New();
        check(s is { Turn: 0, Wagers: 0, GateUsed: false, Ended: false, Haul.Length: 0 } && s.Offers.Length == 8 && Different(s) == 8 && s.Offers.Count(o => o == Golden) == 1, "eight different offers, one of them golden");
        check(Enumerable.Range(0, 400).Select(_ => Array.IndexOf(New().Offers, Golden)).Distinct().Count() == 8, "the golden one at any place");
        check(Same(New("a", s), s), "the same Reliquary opened again is unchanged");

        // A draw.
        Pile[] none = [.. s.Offers.Select((o, i) => o == Golden ? new Pile(t.Plain.First(r => s.Offers.All(x => x.Key != r.Key)).Key, 1) : o)];
        CubeSave usual = At(s, none); CubeStep d = CubeGame.Draw(usual, 0, t, rng)!;
        check(d.Save.Turn == 1 && d.Save.Haul.SequenceEqual([none[d.Hit]]) && Different(d.Save) == 8 && Enumerable.Range(0, 8).All(i => d.Save.Offers[i] == none[i] != (i == d.Hit)), "a draw gives the reward it stops on, and only that place has a new one");
        int[] places = new int[8]; for (int i = 0; i < 80_000; i++) places[CubeGame.Draw(usual, 0, t, rng)!.Hit]++;
        check(places.All(n => Near(n, 10_000, .04)), $"each place alike: {string.Join(' ', places)}");
        check(CubeGame.Draw(d.Save, 0, t, rng) is null && CubeGame.Wager(d.Save, 0, rng) is null && CubeGame.End(d.Save, 0) is null && CubeGame.Draw(d.Save, 2, t, rng) is null, "old turn changes nothing");

        // The golden tile.
        CubeStep g; do g = CubeGame.Draw(s, 0, t, rng)!; while (s.Offers[g.Hit] != Golden);
        check(g.Rare is { Length: 8 } && g.Rare.Select(r => r.Key).Distinct().Count() == 8 && g.Rare.All(r => t.Rare.Any(x => x.Key == r.Key)) && g.Save.Haul.SequenceEqual([g.Rare[g.RareHit]]), "the golden tile gives one of eight rare offerings");
        check(g.Save.GateUsed && Enumerable.Range(0, 8).All(i => i == g.Hit || g.Save.Offers[i] == s.Offers[i]) && g.Save.Offers.All(o => o != Golden), "then the old ones are back, and it does not come twice");
        int golden = 0, seen = 0, doomed = 0, two = 0, rareSkull = 0; const int maps = 100_000;
        for (int m = 0; m < maps; m++) { CubeSave x = New(); for (int i = 0; i < 6; i++) x = CubeGame.Draw(x, x.Turn, t, rng)!.Save; if (x.GateUsed) golden++; }
        check(Math.Abs(golden / (double)maps - .55) < .01, $"it is hit in {golden * 100.0 / maps:0.0}% of maps");

        // The Red Skull.
        CubeSave dread = At(usual, [Skull, .. none[1..]]) with { Haul = [none[1], none[2]] };
        CubeStep k; do k = CubeGame.Draw(dread, 0, t, rng)!; while (k.Hit != 0);
        check(k is { Doomed: true, Save: { Ended: true, Haul.Length: 0, Turn: 1 } }, "the skull takes everything and ends it");
        check(CubeGame.Draw(k.Save, 1, t, rng) is null && CubeGame.Wager(k.Save, 1, rng) is null && CubeGame.End(k.Save, 1) is null, "after the skull nothing works any more");
        for (int m = 0; m < 200_000; m++)
        {
            CubeSave x = New(of: cursed); bool saw = x.Offers.Contains(Skull);
            for (int i = 0; i < 6 && !x.Ended; i++) { CubeStep step = CubeGame.Draw(x, x.Turn, cursed, rng)!; x = step.Save; saw |= x.Offers.Contains(Skull); if (x.Offers.Count(o => o == Skull) > 1) two++; if (step.Rare?.Contains(Skull) == true) rareSkull++; if (step.Doomed) doomed++; }
            if (saw) seen++;
        }
        check(Math.Abs(seen / 2000.0 - 12.3) < .5 && Math.Abs(doomed / 2000.0 - 5.3) < .4, $"it turns up in {seen / 2000.0:0.0}% of maps and is hit in {doomed / 2000.0:0.0}%");
        check(two == 0 && rareSkull == 0, "never two skulls, never among the rare offerings");

        // The Hollow Omen.
        Pile sign = new(CubeGame.Omen, 1); RewardTable marked = TableOf(Plain with { Omen = .04 });
        CubeSave asks = At(usual, [sign, .. none[1..]]) with { Haul = [none[1]] }; int[] gifts = new int[5]; bool sane = true;
        for (int i = 0; i < 80_000; i++)
        {
            CubeStep o = CubeGame.Draw(asks, 0, t, rng)!; if (o.Hit != 0) { sane &= o.Gifts is null; continue; }
            gifts[o.Gifts!.Length]++; sane &= o is { Doomed: false, Rare: null, Save: { Ended: false, Turn: 1 } } && o.Save.Haul.SequenceEqual([none[1], .. o.Gifts]) && o.Gifts.Select(p => p.Key).Distinct().Count() == o.Gifts.Length
                && o.Gifts.All(p => t.Plain.Any(r => r.Key == p.Key) && asks.Offers.All(x => x.Key != p.Key)) && o.Save.Offers[0] != sign && o.Save.Offers.Skip(1).SequenceEqual(asks.Offers.Skip(1));
        }
        check(sane, "the omen gives other rewards of the same pool, all at once, and its place gets a new offer"); check(gifts[2] + gifts[3] == gifts.Sum() && Near(gifts[2], gifts[3], .06), $"two or three, equally often: {string.Join(' ', gifts)}");
        int shown = 0, more = 0, many = 0; for (int m = 0; m < maps; m++) { CubeSave x = New(of: marked); bool saw = x.Offers.Contains(sign); for (int i = 0; i < 6; i++) { CubeStep o = CubeGame.Draw(x, x.Turn, marked, rng)!; x = o.Save; saw |= x.Offers.Contains(sign); many += x.Offers.Count(p => p == sign) > 1 || o.Rare?.Contains(sign) == true || x.Haul.Contains(sign) ? 1 : 0; if (o.Gifts is { } g3) more += g3.Length - 1; } if (saw) shown++; }
        Console.WriteLine($"      the omen shows in {shown * 100.0 / maps:0.0}% of maps with six draws and gives {more / (double)maps:0.000} more rewards a map"); check(many == 0 && shown > maps / 4, "never two of it, never won itself, never among the rare offerings");
        check(Same(CubeSave.Read(asks.Write())!, asks) && New("a", asks).Offers[0] == sign, "saved with it, it is there again");

        // The wager.
        CubeSave rich = usual with { Haul = [new(none[0].Key, 3), new(none[1].Key, 1)] };
        int won = 0; bool right = true;
        for (int i = 0; i < 100_000; i++)
        {
            CubeStep w = CubeGame.Wager(rich, 0, rng)!;
            if (w.Won == true) { won++; right &= w.Save is { Ended: false, Wagers: 1, Turn: 1 } && w.Save.Haul.Select(p => p.Count).SequenceEqual([6, 2]); }
            else right &= w.Save is { Ended: true, Haul.Length: 0, Turn: 1 };
        }
        check(right, "a won wager doubles every number, a lost one takes everything and ends it"); check(Math.Abs(won / 100_000.0 - .5) < .01, $"won {won / 1000.0:0.0}% of them");
        check(CubeGame.Wager(rich with { Wagers = 2 }, 0, rng) is null && CubeGame.Wager(usual, 0, rng) is null, "no third wager, none about nothing");

        // The end, and the next map.
        check(CubeGame.End(rich, 0) is { Ended: true, Haul.Length: 0, Turn: 1 } && CubeGame.End(usual, 0) is null, "claiming ends it; there must be something to claim");
        CubeSave after = New("b", rich with { Wagers = 2, GateUsed = true });
        check(after is { Map: "b", Haul.Length: 0, Wagers: 0, GateUsed: false, Ended: false } && after.Offers.Contains(Golden) && !Same(after, rich), "the next map: what was not claimed is gone, all is new");
        check(after.Turn > rich.Turn, "a message meant for the last map's Reliquary fits no turn of this one");

        // What is saved.
        check(Same(CubeSave.Read(g.Save.Write())!, g.Save) && Same(CubeSave.Read(k.Save.Write())!, k.Save), "saved and read again it is the same");
        string text = rich.Write();
        check(new[] { null, "", "{", "[]", "{}", "null", text.Replace(":3", ":-3"), text[..^4] }.All(x => CubeSave.Read(x) is null), "an unsound save is none");
        log.Clear();
        CubeSave old = New("a", At(rich with { Haul = [new("cards:gone", 1), .. rich.Haul] }, [new("uniques:Nobody", 1), .. none[1..]]));
        check(old.Haul.SequenceEqual(rich.Haul) && old.Offers[0].Key != "uniques:Nobody" && Different(old) == 8 && old.Offers.Skip(1).SequenceEqual(none.Skip(1)) && log.Any(l => l.Contains("cards:gone")), "unknown saved reward: left out and logged, the others stay");
    }

    /// <summary>Puts the player into an empty map of 600 by 600 cells and back again afterwards.</summary>
    internal static async Task InMap(Player player, Func<Task> test)
    {
        var old = player.Layout; var instance = player.Instance;
        try { Enter(player, new InstanceState(), old); await test(); }
        finally { player.Use(old); Put(player, instance); }
    }

    static void Put(Player player, InstanceState? to) => typeof(Player).GetProperty("Instance")!.SetValue(player, to);

    static void Enter(Player player, InstanceState instance, AreaLayout like)
    {
        ushort hash = (ushort)Enumerable.Range(0, 65536).First(h => Game.MapDevices.IsMapArea((ushort)h) && Game.MapDevices.IsRandomLeagueMapArea((ushort)h));
        Put(player, instance);
        player.Use(like with { Hash = hash, Id = "MapWorldsStrand", GridW = 600, GridH = 600, SpawnX = 40, SpawnY = 40, Walkable = (x, y) => x is > 4 and < 595 && y is > 4 and < 595 });
        player.Connection.PlayerSent = true;
    }

    static async Task Items(Player player)
    {
        RewardTable t = TableOf(Plain); var rng = new Random(3); List<string> log = [];
        var items = Game.ItemsFor(player); var uniques = Game.UniquesFor(player);
        Reward Of(string name) => t.Plain.Single(r => r.Name == name);
        List<string> wrong = [];
        foreach (Reward r in t.Plain.Concat(t.Rare).DistinctBy(r => r.Key))
            try
            {
                Item made = RewardItems.Make(player, r, 1, 83, rng).Single();
                uint want = r.Key.StartsWith("uniques:") ? items.Find(uniques.Find(r.Id)!.BaseTypeId)!.Hash : items.ById(r.Id)!.Hash;
                if (made.TypeHash != want || made.StackSize != 1 || r.Key.StartsWith("uniques:") && made.Rarity != ItemRarity.Unique || made.Payload().Length == 0) wrong.Add(r.Name);
            }
            catch (Exception e) { wrong.Add($"{r.Name}: {e.GetType().Name} {e.Message}"); }
        check(wrong.Count == 0, $"everything can be made{(wrong.Count > 0 ? ": " + string.Join(" | ", wrong.Take(12)) : "")}");

        Reward chaos = Of("Chaos Orb"); int most = items.ById(chaos.Id)!.MaxStack;
        check(RewardItems.Make(player, chaos, 2 * most + 5, 83, rng).Select(i => (int)i.StackSize).SequenceEqual([most, most, 5]), $"stacks of at most {most}");
        Item[] pair = [.. RewardItems.Make(player, t.Plain.First(r => r is { Kind: "Unique", Tier: 5 }), 2, 83, rng)];
        check(pair.Length == 2 && RewardItems.Make(player, Of("Drake Seal"), 2, 83, rng).Count == 2, "two uniques and two Seals are two items");
        var many = RewardItems.Make(player, Of("Headhunter"), 12, 83, rng);
        check(many.Select(i => Convert.ToHexString(i.Payload())).Distinct().Count() > 1, "each unique is rolled by itself");
        bool refused = false; try { RewardItems.Make(player, chaos with { Id = "Nothing" }, 1, 83, rng); } catch (InvalidOperationException) { refused = true; }
        check(refused, "what cannot be made says so");

        var ground = player.Instance.Ground; (int X, int Y) at = (300, 300);
        player.Walk.Teleport(at.X, at.Y, Game.AreaTime(player));
        int lie = await RewardItems.DropAsync(player, at, many, rng, log.Add).WaitAsync(TimeSpan.FromSeconds(10));
        var there = ground.All();
        check(lie == 12 && there.Count == 12 && there.All(i => Math.Sqrt(Math.Pow(i.Item.GridX - at.X, 2) + Math.Pow(i.Item.GridY - at.Y, 2)) <= 12), "on the ground: twelve items within twelve cells");
        check(there.All(i => ground.Origin(i.Id) is { Shared: false } o && ReferenceEquals(o.By, player)), "only this player sees them");
        check(there.Select(i => (i.Item.GridX, i.Item.GridY)).Distinct().Count() >= 9, "not all in one heap");
        await RewardItems.DropAsync(player, (6, 6), many, rng, log.Add).WaitAsync(TimeSpan.FromSeconds(10));
        check(ground.All().Skip(12).All(i => player.Layout.Walkable!(i.Item.GridX, i.Item.GridY)), "in a corner they still lie on free ground");

        int before = ground.All().Count, asked = 0;
        using (GameEvents.GroundItemClaiming.Add("vaalforged-pet-shop-test", (_, _) => ++asked == 3))
            lie = await RewardItems.DropAsync(player, at, many, rng, log.Add).WaitAsync(TimeSpan.FromSeconds(10));
        check(lie == 11 && ground.All().Count == before + 11, "another mod may take one: eleven lie there");
    }

    /// <summary>What the server sent to the client half of a player.</summary>
    internal sealed class Wire
    {
        readonly List<(string Type, JsonElement Json)> _heard = [];
        internal string Chat = "";
        /// <summary>How many items on the ground clients were shown. They do not go through the outbox, but the server logs each one it sends.</summary>
        internal int Items { get => _shown.Items; set => _shown.Items = value; }
        readonly Shown _shown = new(Console.Out);
        internal Wire() => Console.SetOut(_shown);
        sealed class Shown(TextWriter to) : TextWriter
        {
            internal int Items;
            public override System.Text.Encoding Encoding => to.Encoding;
            public override void Write(char c) => to.Write(c);
            public override void Write(string? text) { Count(text); to.Write(text); }
            public override void WriteLine(string? text) { Count(text); to.WriteLine(text); }
            void Count(string? text) { if (text?.Contains("=> 0x02bb create world item") == true) Interlocked.Increment(ref Items); }
        }
        internal void Listen(Player player) => player.Connection.Outbox = (sent, _) =>
        {
            Chat = System.Text.Encoding.BigEndianUnicode.GetString(sent) + System.Text.Encoding.BigEndianUnicode.GetString(sent.AsSpan(1)) + System.Text.Encoding.Unicode.GetString(sent) + System.Text.Encoding.Unicode.GetString(sent.AsSpan(1)) + System.Text.Encoding.UTF8.GetString(sent);
            int at = sent.AsSpan().IndexOf("NMOD"u8);
            if (at >= 0 && NmodEnvelope.TryDecode(sent.AsSpan(at), out string _, out string type, out string json)) lock (_heard) _heard.Add((type, JsonDocument.Parse(json).RootElement.Clone()));
            return Task.CompletedTask;
        };
        internal JsonElement[] Take(string type) { lock (_heard) { JsonElement[] all = [.. _heard.Where(h => h.Type == type).Select(h => h.Json)]; _heard.Clear(); return all; } }
    }

    static async Task Desk(Player player, Func<Player> make, PetShopTestMod mod, Func<Player, string, string, Task> wish)
    {
        var reliquary = (Reliquary)typeof(PetShopTestMod).GetField("_reliquary", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mod)!;
        reliquary.Pause = 50;
        var wire = new Wire(); var outbox = player.Connection.Outbox; wire.Listen(player);
                async Task Say(Player who, string line) => await GameEvents.RunCommandsBuilding(who, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = _ => Task.CompletedTask }).RunAsync("/hollow " + line).WaitAsync(TimeSpan.FromSeconds(20));
        CubeSave Saved(Player who) => CubeSave.Read(CubeDesk.SaveOf(who))!;
        async Task<JsonElement> Ask(Player who, string json, string type = "CubeWish") { wire.Take(""); await wish(who, type, json); return wire.Take("CubeState").LastOrDefault(); }
        Task<JsonElement> Wish(Player who, int kind) => Ask(who, $$"""{"Turn":{{Saved(who).Turn}},"Kind":{{kind}}}""");
        static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();
        async Task Shards(Player who, int n) { await Say(who, "reset"); if (n > 0) await Say(who, "give " + n); }
        async Task<JsonElement> Click(Player who)
        {
            var (_, at, id) = reliquary.CubeOf(who)!.Value; who.Walk.Teleport(at.X + 4, at.Y, Game.AreaTime(who)); wire.Take("");
            check(await GameEvents.AnyObjectUse(who, new(id, 0, 1, 0), Game.AreaTime(who)).WaitAsync(TimeSpan.FromSeconds(20)), "the click is ours"); return wire.Take("CubeState").LastOrDefault();
        }
        try
        {
            await GameEvents.RunAreaPopulated(new(player, 83, 4711, []));
            await Ask(player, """{"Turn":0,"Kind":1}"""); check(CubeDesk.SaveOf(player) is null, "without a Reliquary in the area a wish does nothing");
            await Say(player, "cube"); await Shards(player, 7);
            JsonElement s = await Click(player);
            check(s.ValueKind == JsonValueKind.Object && Int(s, "event") == 1 && s.GetProperty("offers").GetArrayLength() == 8 && Int(s, "shards") == 7 && Int(s, "cost") == 8, "a click opens it: eight offers and the shards"); if (s.ValueKind != JsonValueKind.Object) return;
            var tiles = s.GetProperty("offers").EnumerateArray().ToArray();
            check(tiles.Count(o => o.GetProperty("name").GetString() == "The Reliquary Wakes") == 1 && tiles.All(o => o.GetProperty("name").GetString()!.Length > 0 && o.GetProperty("kind").GetString()!.Length > 0 && o.GetProperty("look").GetString()!.Length == 1), "each offer has a name, a kind and a look");
            check(tiles.Count(o => o.GetProperty("chance").GetDouble() > 0) == 7, "and its chance");

            string before = CubeDesk.SaveOf(player)!;
            s = await Wish(player, 1); check(Int(s, "event") == 0 && s.GetProperty("refused").GetString()!.Length > 0 && Reliquary.ShardsOf(player) == 7 && CubeDesk.SaveOf(player) == before, "seven shards: refused, nothing changes");
            await Shards(player, 24); int turn = Saved(player).Turn; string once = $$"""{"Turn":{{turn}},"Kind":1}""";
            s = await Ask(player, once); check(Int(s, "event") == 2 && Int(s, "shards") == 16 && Int(s, "haulCount") == 1 && Int(s, "hit") is >= 0 and < 8 && Reliquary.ShardsOf(player) == 16, "a draw: eight shards, one reward");
            s = await Ask(player, once); check(Int(s, "event") == 0 && Reliquary.ShardsOf(player) == 16 && Saved(player).Haul.Length == 1, "the same wish twice: one draw");
            await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Ask(player, $$"""{"Turn":{{turn + 1}},"Kind":1}"""))); check(Reliquary.ShardsOf(player) == 8 && Saved(player).Haul.Length == 2, "six at once: one draw");

            // Both or nothing.
            before = CubeDesk.SaveOf(player)!; int writes = 0; Saves.FailWrite = _ => ++writes == 2;
            try { s = await Wish(player, 1); } finally { Saves.FailWrite = null; }
            check(writes >= 2 && Reliquary.ShardsOf(player) == 8 && CubeDesk.SaveOf(player) == before && Int(s, "event") == 0, "both or nothing: a failed save takes no shards and gives nothing");

            // What must be refused.
            await Shards(player, 40); before = CubeDesk.SaveOf(player)!; int now = Saved(player).Turn;
            foreach (string bad in new[] { "{", "[]", "{}", $$"""{"Turn":{{now}},"Kind":0}""", $$"""{"Turn":{{now}},"Kind":5}""", $$"""{"Turn":{{now}},"Kind":1e99}""", $$"""{"Turn":"{{now}}","Kind":1}""", $$"""{"Turn":{{now + 1}},"Kind":1}""", $$"""{"Turn":-1,"Kind":3}""" }) await wish(player, "CubeWish", bad);
            check(CubeDesk.SaveOf(player) == before && Reliquary.ShardsOf(player) == 40, "unsound wishes change nothing");
            var cube = reliquary.CubeOf(player)!.Value.At; player.Walk.Teleport(cube.X > 300 ? cube.X - 70 : cube.X + 70, cube.Y, Game.AreaTime(player));
            await Wish(player, 1); check(CubeDesk.SaveOf(player) == before, "seventy cells away nothing works"); player.Walk.Teleport(cube.X + 4, cube.Y, Game.AreaTime(player));
            uint life = player.PlayerLife; player.PlayerLife = 0; await Wish(player, 1); await Wish(player, 3); player.PlayerLife = life; check(CubeDesk.SaveOf(player) == before, "the dead draw and claim nothing");

            // Another connection of the same character.
            Player again = make(); wire.Listen(again); Enter(again, player.Instance, player.Layout); s = await Click(again);
            check(CubeDesk.SaveOf(again) == before && Int(s, "event") == 1 && Int(s, "haulCount") == 2, "relog between draw and claim: all as it was");
            // Another character in the same map.
            Player other = make(); other.Character.Name = "PetOther"; wire.Listen(other); other.Connection.PlayerSent = true; Enter(other, player.Instance, player.Layout);
            s = await Click(other); check(Int(s, "event") == 1 && Int(s, "haulCount") == 0 && CubeDesk.SaveOf(other) != before, "another player has a Reliquary of their own");
            await Shards(other, 8); await Wish(other, 1);

            // The end.
            int lay = player.Instance.Ground.All().Count; int due = Saved(again).Haul.Length; string late = $$"""{"Turn":{{Saved(again).Turn}},"Kind":3}""";
            s = await Ask(again, late); int fell = player.Instance.Ground.All().Count - lay;
            check(Int(s, "event") == 5 && fell >= due && Saved(again) is { Ended: true, Haul.Length: 0 }, $"claimed: {fell} items for {due} rewards");
            check(wire.Items == 0, $"while the window plays its end nothing falls: {wire.Items} shown"); await Wish(again, 3); check(wire.Items == 0, "nor after a second claim");
            await Ask(again, """{"Turn":0,"Kind":4}"""); for (int i = 0; i < 100 && wire.Items < fell; i++) await Task.Delay(20); /* they are sent one after another */ check(wire.Items == fell, $"the window is gone: {wire.Items} of {fell} items fall"); await Ask(again, """{"Turn":0,"Kind":4}"""); check(wire.Items == fell, "and only once");
            check(player.Instance.Ground.All().Skip(lay).All(i => Math.Sqrt(Math.Pow(i.Item.GridX - cube.X, 2) + Math.Pow(i.Item.GridY - cube.Y, 2)) <= 25), "they lie round the Reliquary");
            await Ask(again, late); await Wish(again, 3); await Wish(again, 1); check(player.Instance.Ground.All().Count == lay + fell && Reliquary.ShardsOf(again) == 40, "a second claim gives nothing, and there is no further draw");
            s = await Click(again); check(s.ValueKind == JsonValueKind.Undefined && wire.Chat.Contains("The Reliquary is empty."), "a click after that opens nothing and says why");
            wire.Take(""); await Say(again, "give 1"); check(!wire.Take("HollowState").Last().GetProperty("waiting").GetBoolean(), "the counter no longer says that it waits");
            reliquary.Desk.Late = TimeSpan.FromMilliseconds(400); wire.Items = 0; s = await Wish(other, 3); check(Int(s, "event") == 5 && wire.Items == 0, "the other player goes on and claims");
            await Task.Delay(1000); check(wire.Items > 0, $"without a word from the window they fall by themselves: {wire.Items}"); reliquary.Desk.Late = TimeSpan.FromSeconds(12);

            // The Thornbound Bride: what is claimed comes three times, and the player is told.
            var roll = reliquary.Desk.Multiply; int asked = -1;
            Player worn = make(); worn.Character.Name = "PetBride"; string said = ""; worn.Commands = new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = text => { said = text; return Task.CompletedTask; } }; wire.Listen(worn); Enter(worn, new InstanceState(), player.Layout); await GameEvents.RunAreaPopulated(new(worn, 83, 4711, []));
            try
            {
                int[] piles = new int[2];
                foreach (int times in new[] { 1, 3 })
                {
                    reliquary.Desk.Multiply = level => { asked = level; return times; };
                    await Say(worn, "cube"); s = await Click(worn);
                    check(Int(s, "times") == times && Saved(worn).Times == times, $"the window is told x{times} as it opens, and it is saved");
                    reliquary.Desk.Multiply = _ => 2; s = await Click(worn); check(Int(s, "times") == times, "opened again it is still the same: no second roll");
                    if (times == 1) { await Say(worn, "times 3"); check(Saved(worn).Times == 3, "/hollow times 3, for the test"); await Say(worn, "times 7"); await Say(worn, "times 1"); check(Saved(worn).Times == 1, "and back; 7 is refused"); }
                    CubeSave known = Saved(worn); string stack = known.Offers.First(o => o.Key is not (CubeGame.Gate or CubeGame.Skull or CubeGame.Omen)).Key;
                    global::Program.WorldOf(global::Program.PlayerOf(worn)).CharacterData.Change("vaalforged-pet-shop-test.hollow-cube", _ => (known with { Haul = [new(stack, 1)] }).Write());
                    lay = worn.Instance.Ground.All().Count; said = ""; s = await Wish(worn, 3);
                    piles[times / 3] = worn.Instance.Ground.All().Skip(lay).Sum(i => Math.Max(1, (int)i.Item.Item.StackSize));
                    check(Int(s, "event") == 5 && said == "", "nothing is told while the window still ends"); await Wish(worn, 4);
                    check(said == (times == 3 ? "The Thornbound Bride triples your rewards." : ""), $"claimed {times} times: {said}");
                }
                check(asked == 0 && piles[0] >= 1 && piles[1] == piles[0] * 3, $"{piles[0]} becomes {piles[1]}");
            }
            finally { reliquary.Desk.Multiply = roll; }

            // The Hollow Omen: two or three rewards for one draw's shards.
            await Say(player, "cube"); await Click(player); await Say(player, "omen"); check(Saved(player).Offers.Count(o => o.Key == CubeGame.Omen) == 1, "/hollow omen puts it among the eight");
            for (int i = 0; i < 300; i++)
            {
                await Shards(player, 24); int was = Saved(player).Haul.Length, paid = Reliquary.ShardsOf(player); bool mark = Saved(player).Offers.Any(o => o.Key == CubeGame.Omen); s = await Wish(player, 1); int n = s.GetProperty("gifts").GetArrayLength();
                if (n == 0) { if (mark && i == 299) check(false, "the omen is hit"); continue; }
                check(n is 2 or 3 && Int(s, "event") == 2 && Int(s, "haulCount") == was + n && Saved(player).Haul.Length == was + n && Reliquary.ShardsOf(player) == paid - 8, $"the omen: {n} rewards for eight shards"); break;
            }

            // Shards after the boss, the skull, the next map.
            await Say(player, "cube"); await Click(player); check(Saved(player) is { Ended: false, Haul.Length: 0 }, "/hollow cube begins a new one");
            uint left = player.Area.Monsters.Values.First(m => m.Rarity == MonsterRarity.Rare).ObjectId; int had = Reliquary.ShardsOf(player);
            await GameEvents.RunMonsterKilled(new(player, new("x", "x", 83, MonsterRarity.Rare, 100, 100) { ObjectId = left })); check(Reliquary.ShardsOf(player) > had, "one of the Hollowed killed after the boss still gives shards");
            await Say(player, "skull"); check(Saved(player).Offers.Count(o => o.Key == CubeGame.Skull) == 1, "/hollow skull puts it among the eight");
            for (int i = 0; i < 300 && !Saved(player).Ended; i++) { await Shards(player, 24); s = await Wish(player, 1); }
            check(Saved(player).Ended && Int(s, "event") == 6 && Int(s, "haulCount") == 0 && s.GetProperty("offers")[Int(s, "hit")].GetProperty("name").GetString() == "The Red Skull" && Reliquary.ShardsOf(player) == 16, "the skull: all is lost, the other shards stay");
            await Say(player, "cube"); await Click(player); await Shards(player, 100); await Wish(player, 1); check(Saved(player).Haul.Length == 1, "drawn and not claimed");
            Player next = make(); wire.Listen(next); Enter(next, new InstanceState(), player.Layout); await GameEvents.RunAreaPopulated(new(next, 83, 4711, [])); check(Reliquary.ShardsOf(next) == 40, "forty shards come along to the next map");
            await Say(next, "cube"); await Click(next); check(Saved(next) is { Haul.Length: 0, Ended: false }, "the next map: what was not claimed is lost");

            // The wager.
            for (int i = 0; i < 40; i++)
            {
                await Say(next, "cube"); await Click(next); await Shards(next, 8); await Wish(next, 1); int one = Saved(next).Haul[0].Count; s = await Wish(next, 2);
                if (Int(s, "event") == 3 ? Saved(next).Haul[0].Count != one * 2 || Int(s, "wagers") != 1 : Int(s, "event") != 4 || !Saved(next).Ended) { check(false, "a wager"); break; }
            }
            check(true, "wagers double or end it");
        }
        finally { player.Connection.Outbox = outbox; Saves.FailWrite = null; }

        // The player dies, or the Reliquary is not there: the window is told to close.
        player.Connection.Outbox = outbox; wire.Listen(player);
        try
        {
            wire.Take(""); await GameEvents.RunPlayerDied(player, 0); check(wire.Take("CubeShut").Length == 1, "after a death the window is told to close");
            Player far = make(); wire.Listen(far); Enter(far, new InstanceState(), player.Layout); wire.Take(""); await wish(far, "CubeWish", """{"Turn":0,"Kind":1}"""); check(wire.Take("CubeShut").Length == 1, "a wish without a Reliquary: the window is told to close");

            // The mod is reloaded in an open map, as each change of it does.
            await Say(player, "cube"); await Click(player); await Shards(player, 24); await Wish(player, 1); await Wish(player, 1); string kept = CubeDesk.SaveOf(player)!; var place = reliquary.CubeOf(player);
            uint alive = player.Area.Monsters.Values.Last(m => m.Rarity == MonsterRarity.Rare).ObjectId;
            mod.Dispose(); var again = new PetShopTestMod(); again.Load(System.Reflection.DispatchProxy.Create<IModContext, FakeContext>());
            try
            {
                reliquary = (Reliquary)typeof(PetShopTestMod).GetField("_reliquary", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(again)!;
                check(reliquary.CubeOf(player) == place && place is not null, "after a reload of the mod the Reliquary is known");
                if (reliquary.CubeOf(player) is null) return;
                JsonElement s = await Click(player); check(Int(s, "event") == 1 && Int(s, "haulCount") == 2 && CubeDesk.SaveOf(player) == kept, "and holds what was drawn");
                s = await Wish(player, 1); check(Int(s, "event") == 2 && Int(s, "haulCount") == 3, "and draws go on");
                int had = Reliquary.ShardsOf(player); await GameEvents.RunMonsterKilled(new(player, new("x", "x", 83, MonsterRarity.Rare, 100, 100) { ObjectId = alive })); check(Reliquary.ShardsOf(player) > had, "its monsters still give shards");
                Player last = make(); wire.Listen(last); Enter(last, player.Instance, player.Layout); await Click(last); // its connection has seen no item yet
                wire.Items = 0; s = await Wish(last, 3); check(Int(s, "event") == 5 && wire.Items == 0, "claimed"); again.Dispose(); check(wire.Items > 0, $"the mod is unloaded before the end: they fall at once: {wire.Items}");
            }
            finally { again.Dispose(); }
        }
        finally { player.Connection.Outbox = outbox; }
    }
}
