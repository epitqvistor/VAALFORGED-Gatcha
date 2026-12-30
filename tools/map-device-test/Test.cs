using Vaalytics.Mods.MapDevice;
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

public class FakeContext : DispatchProxy
{
    public static readonly List<string> Log = []; public static string Settings = "{\"ReplaceMapDevice\":true}";
    ModManifest _manifest = null!; ModuleLifetime _lifetime = null!;
    public static IModContext Of(string id) { var made = DispatchProxy.Create<IModContext, FakeContext>(); ((FakeContext)(object)made).Name(id); return made; }
    protected void Name(string id)
    {
        _manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_manifest, id);
        _lifetime = new(id);
    }
    protected override object? Invoke(MethodInfo? m, object?[]? a)
    {
        switch (m!.Name)
        {
            case "get_Manifest": return _manifest;
            case "get_Lifetime": return _lifetime;
            case "Settings": return JsonSerializer.Deserialize(Settings, m.ReturnType);
            case "SaveSettings": Settings = JsonSerializer.Serialize(a![0], a[0]!.GetType()); return null;
            case "Log": lock (Log) Log.Add((string)a![0]!); Console.WriteLine("  log: " + a![0]); return null;
            default: return null;
        }
    }
}

/// <summary>Counts what the server says it sends: its world records do not go through the outbox, but each is logged.</summary>
sealed class Packets(TextWriter to) : TextWriter
{
    static readonly List<string> Lines = [];
    public override Encoding Encoding => to.Encoding;
    public override void Write(char c) => to.Write(c);
    public override void Write(string? text) { Keep(text); to.Write(text); }
    public override void WriteLine(string? text) { Keep(text); to.WriteLine(text); }
    static void Keep(string? text) { if (text?.Contains(" => ") == true) lock (Lines) Lines.Add(text); }
    internal static int Count(string what) { lock (Lines) return Lines.Count(l => l.Contains(" => ") && l.Contains(what)); }
}

/// <summary>Our own messages, as the server sends them to one player.</summary>
sealed class Wire
{
    readonly List<(string Type, JsonElement Json, DateTime At)> _heard = [];
    internal Wire(Player player) => player.Connection.Outbox = (sent, log) =>
    {
        lock (_heard)
        {
            int at = sent.AsSpan().IndexOf("NMOD"u8);
            if (at < 0) return Task.CompletedTask;
            int p = at + 6; string Next() { int n = BinaryPrimitives.ReadUInt16BigEndian(sent.AsSpan(p)); p += 2 + n; return Encoding.UTF8.GetString(sent, p - n, n); }
            Next(); string type = Next(); int size = (int)BinaryPrimitives.ReadUInt32BigEndian(sent.AsSpan(p));
            _heard.Add((type, JsonDocument.Parse(Encoding.UTF8.GetString(sent, p + 4, size)).RootElement.Clone(), DateTime.UtcNow));
        }
        return Task.CompletedTask;
    };
    internal JsonElement[] Take(string type) { lock (_heard) { JsonElement[] all = [.. _heard.Where(h => h.Type == type).Select(h => h.Json)]; _heard.RemoveAll(h => h.Type == type); return all; } }
}

public static class DeviceServerTest
{
    const string Id = "vaalforged-map-device";
    static int _failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _failed++; }

    public static async Task<int> Main(string[] args)
    {
        // The league as this test's server has it: the map device works there.
        string leagues = Path.Combine(args[4], "Leagues", "Standard"); Directory.CreateDirectory(Path.Combine(leagues, "Source")); File.WriteAllText(Path.Combine(leagues, "league.json"), "{\"name\":\"Standard\",\"parent\":null,\"base\":\"Standard\",\"hardcore\":false,\"ssf\":false}"); File.WriteAllText(Path.Combine(leagues, "modules.json"), "{\"modules\":[\"Core/"+Id+"\"]}");
        Environment.SetEnvironmentVariable("Game_LEAGUES_FOLDER", Path.Combine(args[4], "Leagues")); Directory.CreateDirectory(Path.Combine(args[4], "Modules", "Core", Id)); File.WriteAllText(Path.Combine(args[4], "Modules", "Core", Id, "module.json"), "{}"); Environment.SetEnvironmentVariable("Game_MODULES_FOLDER", Path.Combine(args[4], "Modules"));
        Environment.SetEnvironmentVariable("Game_CLIENT_DB", args[0]); Environment.SetEnvironmentVariable("Game_SQL_DIR", args[1]); Environment.SetEnvironmentVariable("Game_START_ITEMS", "0");
        Environment.CurrentDirectory = args[4]; Check(GameServer.Core.Accounts.ModAreas.On.Any(a => a.Id == "VaalforgedLinearMap"), "the linear map is among the server's mods"); GameServer.Storage.ModAreaRows.Update(args[0], GameServer.Core.Accounts.ModAreas.On);
        ClientTables.LoadAll();
        MergedContentLoader.Load(args[2], Path.Combine(args[1], "..", "data", "schema", "schema.min.json"), areas: GameServer.Core.Accounts.ModAreas.On)!.Apply();
        string folder = args[3]; if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        GameData.Open(Path.Combine(folder, "world.db")); Environment.CurrentDirectory = args[4];
        using (var db = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + Path.Combine(folder, "world.db"))) { db.Open(); using var sql = db.CreateCommand(); sql.CommandText = File.ReadAllText(args[5]); sql.ExecuteNonQuery(); }   // as the server runs the sql of the linear map
        WorldLoader.Load(); GameServer.Modules.Game.GameModule.LoadData();
        var lifetime = new ModuleLifetime("Game"); const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        typeof(Game).GetProperty("CombatLifetime", any)?.SetValue(null, lifetime); typeof(Game).GetField("CombatLifetime", any)?.SetValue(null, lifetime);
        global::Program.SetGameLogic(new GameServer.Modules.Game.GameLogic(lifetime));
        Saves.Open(Path.Combine(folder, "characters.db")); Environment.CurrentDirectory = args[4];
        Console.SetOut(new Packets(Console.Out));
        if (args.Length > 6 && args[6] == "probe") { Probe.Run((name, layout, seed) => Make(name, layout, true, seed: seed), args[7..]); return 0; }
        try { await Run(); } catch (Exception ex) { Check(false, ex.ToString()); }
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED"); return _failed;
    }

    static uint _instances = 100;
    static Player Make(string name, AreaLayout layout, bool kitava, string? owner = null, InstanceState? inside = null, uint seed = 0)
    {
        var instance = inside ?? new InstanceState();
        var player = new Player(layout, 1, seed != 0 ? seed : ++_instances) { PlayerLife = 100, Instance = instance, InstanceNumber = _instances, InstanceOwner = owner ?? name, Character = { Name = name, Account = name, League = "Standard" },
            LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>([Id, "Portals"])) };
        if (kitava) player.Character.QuestFlags.Add(Quests.EndGameAvailable);
        global::Program.DriveByServer(player, name); player.Connection.PlayerSent = true; instance.AddPlayer(player); return player;
    }

    static Task<bool> Say(Player player, string type, string json)
    {
        byte[] c = Encoding.UTF8.GetBytes(Id), t = Encoding.UTF8.GetBytes(type), j = Encoding.UTF8.GetBytes(json); var frame = new MemoryStream();
        void Put(uint v, int bytes) { for (int i = bytes - 1; i >= 0; i--) frame.WriteByte((byte)(v >> 8 * i)); }
        Put(0x4E4D4F44, 4); Put(1, 2); Put((uint)c.Length, 2); frame.Write(c); Put((uint)t.Length, 2); frame.Write(t); Put((uint)j.Length, 4); frame.Write(j); Put(0, 4); Put(1, 4);
        byte[] body = frame.ToArray(), size = body.Length < 0x80 ? [(byte)body.Length] : [(byte)(0x80 | body.Length >> 8), (byte)body.Length];
        ushort id = InstanceRulesets.ActionId; return Client.DispatchRulesetAsync(player, (byte[])[(byte)(id >> 8), (byte)id, 0xA0, .. size, .. body]);
    }

    static (uint Id, HideoutCatalog.Doodad D)? Device(Player p) { lock (p.HideoutDoodads) foreach (var (id, d) in p.HideoutDoodads) if (HideoutCatalog.IsPlaced(d)) return (id, d); return null; }
    /// <summary>The way into a hideout, as the server goes it.</summary>
    static async Task Enter(Player p) { await Game.RemoveHideoutDevice(p); p.Furniture = null; await GameEvents.RunHideoutReady(p); await GameEvents.RunPlayerEntered(p); }
    static int Stock() => Packets.Count("0x007b open the map device window");
    static string? Word(Wire wire) => wire.Take("DeviceMenu").LastOrDefault() is { ValueKind: JsonValueKind.Object } e ? e.GetProperty("Say").GetString() : null;

    static MapDeviceMod _mod = null!;
    /// <summary>The cheapest sound set of nodes that has this one: a crown with a keystone of its mechanic, a mastery's choice with a notable of its circle.</summary>
    static int[] Reach(int goal, int stones = 15)
    {
        var node = Roads.Nodes[goal]; HashSet<int> has = [0];
        int[] first = node.Type == 'C' ? [.. Roads.Nodes.Where(k => k.Type == 'K' && k.Arm == node.Arm).Select(k => k.Index)] : node.Type == 'M' ? [.. Roads.Plates[node.Seat].Nodes.Where(i => Roads.Nodes[i].Type is 'N' or 'K' or 'P' && Roads.Nodes[i].Arm == node.Arm)] : [];
        if (first.Length > 0) has.UnionWith(first.Select(i => Roads.Way(i, k => k == 0, stones)).Where(w => w.Length > 0).MinBy(Roads.Price)!);
        has.UnionWith(Roads.Way(goal, has.Contains, stones)); has.Remove(0); return [.. has];
    }

    /// <summary>The Eight Roads: its rules, its points, and what a map gets from it.</summary>
    static async Task Tree(Player one, Wire wire, Func<string, int, int, string[]?, int, int[]?, Task<DeviceMenu?>> ask, Func<string, Player, MapDevice.OpenMap, Player> enter)
    {
        Task<DeviceMenu?> Do(string what, int a = 0, int b = 0, int[]? tree = null) => ask(what, a, b, null, 0, tree);
        Dictionary<uint, int> StatsIn(MapDevice.OpenMap map, bool noted = true) { var run = MapDevice.Run.Of("DeviceOne", map); return new(Game.MapAreaStats(new AreaStatsRequest("DeviceOne", "Standard", AreaTransitionCatalog.HashOf(run.Area.Id)!.Value, noted ? run : run with { ContentData = null }))!); }
        MapDevice.OpenMap Open() => MapDevice.AtEntrance(one.Layout.Hash, one.InstanceNumber)!;
        Player Into() { var map = Open(); return enter(map.Area.Id, one, map); }
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        Progress mine = ((ProgressFiles)typeof(MapDeviceMod).GetField("_files", hidden)!.GetValue(_mod)!).Of("DeviceOne|Standard", () => throw new Exception("began anew"));
        // Its rules.
        var nodes = Roads.Nodes; Check(nodes.Length == 1031 && nodes[0].Type == 'S' && Roads.Most == 145 && Roads.Masteries.Count == 32 && Roads.Plates.Length >= 32, $"{nodes.Length} nodes, {Roads.Most} points at most, {Roads.Masteries.Count} masteries");
        List<string> odd = []; int farthest = 0; foreach (var n in nodes[1..]) { var way = Reach(n.Index); if (!way.Contains(n.Index) || !Roads.Sound(way)) odd.Add($"{n.Index} {n.Name}: {way.Length}"); farthest = Math.Max(farthest, Roads.Price(way)); } Check(odd.Count == 0 && farthest <= 60, $"every node can be reached from the middle, the farthest for {farthest} points " + string.Join("; ", odd.Take(4)));
        foreach (var n in nodes.Where(n => n.Locked && n.Type != 'M')) if (Roads.Way(n.Index, i => i == 0, 15 & ~(1 << n.Land)).Length > 0) odd.Add(n.Name); Check(odd.Count == 0 && nodes.Any(n => n.Locked), $"{nodes.Count(n => n.Locked)} nodes are closed until their land's Voidstone is set " + string.Join("; ", odd.Take(4)));
        var blight = nodes.Where(n => n.Type == 'K' && n.Arm == "Blight").ToArray(); int[] first = Roads.Way(blight[0].Index, i => i == 0, 15); Check(blight.Length >= 3 && Roads.Rival(blight[1], first.Contains) == blight[0].Index && Roads.Way(blight[1].Index, i => i == 0 || first.Contains(i), 15).Length == 0, "one of a mechanic's ways closes the others");
        Check(!Roads.Sound([first[^1]]) && !Roads.Sound([first[0], first[0]]) && !Roads.Sound([0]) && !Roads.Sound([-3]) && !Roads.Sound([9999]) && Roads.Sound([]) && Roads.Sound(first), "a node alone, twice, the middle and none that is there are refused");
        var crowns = nodes.Where(n => n.Type == 'C').ToArray(); int[] three = [.. crowns.Take(3).SelectMany(c => Reach(c.Index)).Distinct()], two = [.. crowns.Take(2).SelectMany(c => Reach(c.Index)).Distinct()]; Check(Roads.Sound(two) && !Roads.Sound(three), "two crowns can be worn, and no third"); foreach (var c in crowns) if (nodes.Any(k => k.Type == 'K' && k.Arm == c.Arm) && Roads.Sound(Roads.Way(c.Index, i => i == 0, 15))) odd.Add(c.Name); Check(odd.Count == 0, $"none of the {crowns.Length} crowns without a keystone of its mechanic " + string.Join("; ", odd));
        foreach (var m in Roads.Masteries.Values) { int[] seat = Reach(m.Choices[0]); if (Roads.Sound([.. seat, m.Choices[1]]) || Roads.Sound([m.Choices[0]]) || Roads.Way(m.Choices[1], i => i == 0 || seat.Contains(i), 15).Length > 0) odd.Add(m.Name); } Check(odd.Count == 0, "a mastery holds one choice, and none before a notable of its circle " + string.Join("; ", odd));
        int mechanics = 0; foreach (var plate in Roads.Plates.Where(p => p.Chance != 0)) { mechanics++; int Gives(int i) => Roads.Chance(plate, [i]); int sum = nodes.Where(n => n.Type is not ('K' or 'M' or 'P')).Sum(n => n.Lines.Where(l => l.Stat == plate.Chance).Sum(l => l.Value)) + nodes.Where(n => n.Type == 'K' && n.Arm == plate.Name).Select(n => Gives(n.Index)).DefaultIfEmpty().Max() + nodes.Where(n => n.Type == 'M' && n.Arm == plate.Name).Select(n => Gives(n.Index)).DefaultIfEmpty().Max(); if (sum < 100) odd.Add($"{plate.Name} {sum}%"); } Check(odd.Count == 0 && mechanics >= 16, $"each of the {mechanics} mechanics can come to every map " + string.Join("; ", odd));
        // Every word of ours is one that some code obeys.
        string[] known = ["swap", "plain", "plaincap", "alter", "blind", "burn", "once", "lie", "every", "rare", "hold", "use0", "use3", "mute", "pair", "double", "eff", "eff0", "eff1", "eff2", "eighth", "mythic", "keep", "hwait", "hwaitcap", "hlast", "hcall", "hcallcap", "htough", "hmight", "hcard", "hmythic", "hshards", "hchance", "hollowed", "gchain", "gchaincap", "gretry", "gpair", "call", "gquant", "gcoin", "gkeep", "faces", .. (string[])typeof(Hunt).GetField("Words", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!];
        string[] words = [.. nodes.SelectMany(n => n.Lines).Select(l => l.Own).Where(o => o != "").Distinct()]; Check(words.All(known.Contains), $"{words.Length} words of our own, each of them obeyed; not known: {string.Join(", ", words.Except(known))}; not used: {string.Join(", ", known.Except(words))}");
        Check(nodes.SelectMany(n => n.Lines).Select(l => l.Stat).Where(s => s != 0).Distinct().All(s => ClientTables.Table("Stats").Count > (int)s), "every other line is a stat of the game");

        // Points: three for each map.
        var now = (await Do("seen"))!; Check(now is { Points: 36, Tree.Length: 0, Here: true }, $"twelve maps are {now.Points} points"); Check(Roads.Earned([12, 12, 12, 12], 15) == 145 && Roads.Earned([12, 12, 12, 11], 0) == 141, "all four lands and a Voidstone are all of them");
        int[] cheap = Roads.Way(nodes.Where(n => n.Type == 'N' && !n.Locked && n.Arm == "Blight").OrderBy(n => Roads.Price(Roads.Way(n.Index, i => i == 0, 0))).First().Index, i => i == 0, 0);
        var took = (await Do("take", tree: cheap))!; Check(took.Say == "state" && took.Tree.Order().SequenceEqual(cheap.Order()), $"{cheap.Length} nodes for {Roads.Price(cheap)} points are taken: {took.Say}");
        HashSet<int> much = [0]; foreach (var n in nodes.Where(n => !n.Locked && n.Type is 's' or 'N')) { if (Roads.Price(much) > 36) break; much.UnionWith(Roads.Way(n.Index, much.Contains, 0)); } int[] dear = [.. much.Where(i => i != 0)]; Check(Roads.Price(dear) > 36 && (await Do("take", tree: dear))!.Say == "There are not enough points.", $"{Roads.Price(dear)} points cannot be spent");
        Check((await Do("take", tree: [cheap[^1]]))!.Say == "These passives cannot be taken together.", "nor a node without its way"); var shut = nodes.First(n => n.Locked); Check((await Do("take", tree: Roads.Way(shut.Index, i => i == 0, 15)))!.Say is "A Voidstone is missing for one of them.", "nor one behind a Voidstone");

        // What a map gets, in the place of the game's own tree.
        var stock = new AtlasPassives().Nodes.Where(n => n.Id.Contains("alva") || n.Id.Contains("harvest")).Select(n => n.GraphId).Take(12).ToList(); global::Program.InGame[one] = 0; one.Character.AtlasPassives[0] = stock; one.Character.AtlasPassives[1] = [.. stock]; one.Character.AtlasPassives[2] = [.. stock];
        await Do("open", 13, 16); var map = Open(); var ours = StatsIn(map); var theirs = StatsIn(map, false);
        Check(theirs.GetValueOrDefault(Stat.MapIncursionLeague) > 0, $"without our note the game's own tree would work here ({stock.Count} nodes, {theirs.Count} stats)"); Check(ours.GetValueOrDefault(Stat.MapIncursionLeague) == 0 && ours.GetValueOrDefault(Stat.MapHarvestSeedsAreTier1) == 0, "in our map it does not");
        var want = Roads.StatsOf(cheap, 1); Check(want.Count > 0 && want.All(w => ours.GetValueOrDefault(w.Key) >= w.Value) && ours.GetValueOrDefault(Stat.BlightPathPieceLengthModifierPct) == 20, $"but our nodes do: {want.Count} stats");
        await Do("take", tree: []); Check(StatsIn(map).GetValueOrDefault(want.First().Key) == ours[want.First().Key] && (await Do("seen"))!.Tree.Length == 0, "nodes are given back for nothing, and an open map keeps what it was opened with");
        await Do("open", 13, 16); var bare = StatsIn(Open()); Check(bare.GetValueOrDefault(Stat.BlightPathPieceLengthModifierPct) == 0 && bare.GetValueOrDefault(Stat.MapIncursionLeague) == 0, "a map without nodes has neither tree"); foreach (var list in one.Character.AtlasPassives) list.Clear();
        // Every node's stats arrive in a map, one node at a time from here on set by hand.
        void Wear(params int[] tree) { lock (mine) (mine.Tree, mine.Shape) = ([.. tree.Order()], Roads.Shape); }
        int With(string own) => nodes.Where(n => n.Lines.Any(l => l.Own == own)).OrderBy(n => Roads.Price(Reach(n.Index))).First().Index;

        // Straight to the Throne.
        int throne = nodes.First(n => n.Lines.Any(l => l.Stat == Stat.AtlasKeystoneNoExtraContent)).Index; Wear(Reach(throne)); await Do("open", 14, 16); { var got = StatsIn(Open()); Check(got.GetValueOrDefault(Stat.AtlasKeystoneNoExtraContent) > 0 && got.GetValueOrDefault(Stat.MapNoExiles) == 1 && Open().Mods.Fragments.GetValueOrDefault(Stat.MapNoExiles) == 1 && Open().ContentData!["vaalforged-map-device/hollow"] == "-90;0;0", "Straight to the Throne: no other content, no Exiles, no Reliquary"); }
        // What the Reliquary is told.
        int[] hollow = [.. new[] { "hwait", "hlast", "hcall" }.SelectMany(w => Reach(With(w))).Distinct()]; Wear(hollow); await Do("open", 14, 16); { string text = Open().ContentData!["vaalforged-map-device/hollow-more"]; int[] said = [.. text.Split(';').Select(int.Parse)]; Check(said.Length == 7 && said[0] == Roads.Sum(hollow, "hwait") && said[2] > 0 && said[3] == Roads.Sum(hollow, "hcall"), "the Reliquary is told what the tree gives it: " + text); }

        // Harder monsters.
        const string plainOne = "Metadata/Monsters/Skeletons/SkeletonMelee1";
        foreach (string word in (string[])["might", "btough", "bmight", "brtough", "brmight", "etough", "emight", "atough"])
        {
            int[] tree = Reach(With(word)); Wear(tree); await Do("open", 15, 16); var p = Into(); int tough = Roads.StatsOf(tree, 1).GetValueOrDefault(Stat.MapMonsterDifficultyTankinessPlusPct), might = Roads.Sum(tree, "might");
            string boss = Game.Monsters.Find(Game.Packs.For(p.Layout.Id)!.Bosses.First().ToString())!.Id;
            (int, int) On(string variety, MonsterRarity rarity) { var s = GameEvents.SpawnStatsOf(p, variety, rarity); return (s?.GetValueOrDefault(Stat.MonsterDifficultyTankinessPlusPct) ?? 0, s?.GetValueOrDefault(Stat.MonsterDamagePlusPctFinalFromAzmeriDust) ?? 0); }
            int S(string w) => Roads.Sum(tree, w);
            bool good = On(plainOne, MonsterRarity.Normal) == (tough, might) && On(boss, MonsterRarity.Unique) == (tough + S("btough"), might + S("bmight")) && On("Metadata/Monsters/LeagueBreach/BreachFireBrute", MonsterRarity.Magic) == (tough + S("brtough"), might + S("brmight"))
                && On("Metadata/Monsters/Exiles/ExileRanger1", MonsterRarity.Unique) == (tough + S("etough"), might + S("emight")) && On("Metadata/Monsters/LeagueAbyss/AbyssMelee", MonsterRarity.Rare) == (tough + S("atough"), might);
            Check(good && S(word) != 0, $"{nodes[With(word)].Name}: {word} {S(word)} reaches its monsters alone (all of them: Toughness {tough}, Damage {might}; the boss {On(boss, MonsterRarity.Unique)})");
        }
        Wear(); await Do("open", 15, 16); Check(GameEvents.SpawnStatsOf(Into(), plainOne, MonsterRarity.Rare) is null, "without a tree monsters are as they were"); Check(GameEvents.SpawnStatsOf(Make("Outside", one.Layout, true), plainOne, MonsterRarity.Rare) is null, "and so they are outside of our maps");
        var kinds = Enumerable.Range(0, ClientTables.Table("MonsterVarieties").Count).Select(r => Game.Monsters.Find(r.ToString())?.Id).OfType<string>().ToArray(); string Names(Func<string, bool> of) => $"{kinds.Count(of)}, in {string.Join(", ", kinds.Where(of).Select(k => k.Split('/')[2]).Distinct().Take(14))}"; Console.WriteLine($"      from the Abyss {Names(Hunt.FromAbyss)}; from Breaches {Names(Hunt.FromBreach)}; Exiles {Names(Hunt.AnExile)}");
        Check(kinds.Count(Hunt.FromAbyss) > 20 && kinds.Count(Hunt.FromBreach) > 20 && kinds.Count(Hunt.AnExile) > 20, "their monsters are known by name"); Check(Hunt.Scraps.Count is > 8 and < 60 && Hunt.Scraps.All(s => Game.ItemsFor(one).ByHash(ItemCatalog.ComputeHash32(s)) is not null), $"{Hunt.Scraps.Count} scrolls and shards");

        // What the Abyss gives back.
        string abyss = kinds.First(Hunt.FromAbyss); uint objects = 50000;
        (int Made, DropRoll? Roll) Falls(Player p, MonsterRarity rarity, bool award = true) { var roll = GameEvents.RunDrops(p, new MonsterInfo(abyss, "x", 83, rarity, 0, 0) { ObjectId = ++objects }); if (award) roll?.Award(); return (roll?.Made.Count ?? 0, roll); }
        async Task<Player> Hole(string word) { Wear(Reach(With(word))); await Do("open", 16, 16); return Into(); }
        { var p = await Hole("afeed"); int each = Roads.Sum(mine.Tree, "afeed"), drop = Roads.Sum(mine.Tree, "afeeddrop"), early = 0; for (int i = 0; i < each; i++) early += Falls(p, MonsterRarity.Normal).Made; for (int i = 0; i < 5; i++) Falls(p, MonsterRarity.Rare, award: false); int fed = Falls(p, MonsterRarity.Rare).Made, next = Falls(p, MonsterRarity.Rare).Made; Check(early == 0 && fed >= drop && drop > 0 && next < fed, $"after {each} slain the next Rare monster of the Abyss drops {drop} more ({fed}, then {next}); one only looked at counts nothing"); }
        { var p = await Hole("aevery"); int each = Roads.Sum(mine.Tree, "aevery"), cap = Roads.Sum(mine.Tree, "aeverycap"), sum = 0; for (int i = 0; i < each * (cap + 3); i++) sum += Falls(p, MonsterRarity.Normal).Made; int angry = GameEvents.SpawnStatsOf(p, abyss, MonsterRarity.Normal)?.GetValueOrDefault(Stat.MonsterDamagePlusPctFinalFromAzmeriDust) ?? 0; Check(sum == cap && angry == Math.Min(30, cap * Roads.Sum(mine.Tree, "aanger")) + Roads.Sum(mine.Tree, "might"), $"every {each}th gives something, {cap} times a map: {sum}; and those left deal {angry}% more Damage"); }
        { var p = await Hole("afrenzy"); int each = Roads.Sum(mine.Tree, "afrenzy"), cap = Roads.Sum(mine.Tree, "afrenzycap"), drop = Roads.Sum(mine.Tree, "afrenzydrop"), got = 0; for (int k = 0; k < cap + 2; k++) { for (int i = 0; i < each; i++) Falls(p, MonsterRarity.Normal); got += Falls(p, MonsterRarity.Magic).Made; } Check(got >= cap * drop && got <= (cap + 2) * drop, $"{each} slain within four seconds: {got} more items, {cap} times a map"); }
        { var p = await Hole("aglut"); int each = Roads.Sum(mine.Tree, "aglut"), drop = Roads.Sum(mine.Tree, "aglutdrop"); for (int i = 0; i < each; i++) Falls(p, MonsterRarity.Normal); int got = Falls(p, MonsterRarity.Rare).Made; Check(got >= drop && drop > 0, $"after {each} slain a Rare one drops {got}"); }
        { var p = await Hole("aonly"); var roll = Falls(p, MonsterRarity.Rare).Roll!; List<ItemDrops.Drop> drops = []; for (int i = 0; i < 3000 && drops.Count < 200; i++) drops.AddRange(Game.DropsFor(p).Roll(83, MonsterRarity.Rare, Random.Shared)); int before = drops.Count(d => d.Type.Id.Contains("/Armours/") || d.Type.Id.Contains("/Weapons/")); roll.ApplyTransforms(drops); Check(before > 0 && !drops.Any(d => d.Type.Id.Contains("/Armours/") || d.Type.Id.Contains("/Weapons/")), $"Rare monsters of the Abyss drop no equipment: {before} pieces taken away, {drops.Count} other items stay"); }
        { var p = await Hole("aold"); int each = Roads.Sum(mine.Tree, "aold"); bool early = Falls(p, MonsterRarity.Normal).Roll!.Weights.Items.ContainsKey(Hunt.Scraps[0]); for (int i = 0; i < each; i++) Falls(p, MonsterRarity.Normal); var late = Falls(p, MonsterRarity.Normal).Roll!; Check(!early && Hunt.Scraps.All(s => late.Weights.Items.TryGetValue(s, out var w) && w == 0), $"from the {each}th on no scrolls and no shards drop"); }
        { var p = await Hole("arare"); int per = Roads.Sum(mine.Tree, "arare"), got = 0; for (int i = 0; i < 4000; i++) got += Falls(p, MonsterRarity.Rare).Made; double seen = got / 40.0; Check(Math.Abs(seen - per) < 4, $"Rare ones have {per}% chance for one more: {seen:0.0}%"); }

        // The Guardians.
        int land = Array.FindIndex(Thresholds.All, t => t.Ways.Any(w => w.Guards)), guard = Array.FindIndex(Thresholds.All[land].Ways, w => w.Guards); string code = Thresholds.All[land].Ways[guard].Code; int[] had; lock (mine) had = [.. mine.Calls];
        void Give(int calls) { lock (mine) (mine.Calls[land], mine.Lent, mine.Chain) = (calls, "", 0); } int Calls() { lock (mine) return mine.Calls[land]; }
        MonsterInfo? Lord(Player p) => Game.Packs.For(p.Layout.Id)?.Bosses is [var row, ..] ? new(Game.Monsters.Find(row.ToString())!.Id, "x", 83, MonsterRarity.Unique, 0, 0) { ObjectId = ++objects } : null;
        Wear(Reach(With("gretry"))); Give(1); await Do("way", land, guard); { var p = Into(); int zero = Calls(); await GameEvents.RunPlayerDeath(new(p, 0, 1, false)); await GameEvents.RunPlayerDeath(new(p, 0, 2, false)); Check(zero == 0 && Calls() == 1 && mine.Lent == code, "struck down by a Guardian: it may be called once more, for one death"); await Do("way", land, guard); var q = Into(); await GameEvents.RunPlayerDeath(new(q, 0, 1, false)); Check(Calls() == 0 && mine.Lent == "", "but not a third time"); }
        Give(1); await Do("way", land, guard); { var p = Into(); await GameEvents.RunPlayerDeath(new(p, 0, 1, false)); await GameEvents.RunMonsterKilled(new(p, Lord(p)!)); Check(Calls() == 0 && mine.Lent == "" && mine.Chain == 1, "slain after all in the same arena: nothing is owed"); }
        Wear(Reach(With("gchain"))); Give(9); int per1 = Roads.Sum(mine.Tree, "gchain"), top = Roads.Sum(mine.Tree, "gchaincap"), plainQuantity = Roads.Sum(mine.Tree, "gquant"); List<int> trail = []; for (int k = 0; k < 7; k++) { await Do("way", land, guard); trail.Add(Open().Mods.Fragments.GetValueOrDefault(Stat.MapBossDroppedItemQuantityPlusPct) - plainQuantity); var p = Into(); var lord = Lord(p)!; await GameEvents.RunMonsterKilled(new(p, lord)); await GameEvents.RunMonsterKilled(new(p, lord)); }
        Check(trail.Select((t, k) => t == Math.Min(top, k * per1)).All(x => x), $"each Guardian slain in a row makes the next give more: {string.Join(", ", trail)}%"); { await Do("way", land, guard); var p = Into(); await GameEvents.RunPlayerDeath(new(p, 0, 1, false)); Check(mine.Chain == 0, "a death ends the row"); }
        Wear(Reach(With("gpair"))); Give(3); await Do("way", land, guard); { var p = Into(); int chain = mine.Chain; Check(Open().Mods.Fragments.GetValueOrDefault(Stat.MapSpawnTwoBosses) > 0, "Guardians come in pairs"); foreach (int _ in (int[])[1, 2, 3]) await GameEvents.RunMonsterKilled(new(p, Lord(p)!)); Check(mine.Chain == chain + 2, "and both count"); Check(GameEvents.SpawnStatsOf(p, Lord(p)!.VarietyId, MonsterRarity.Unique)?.GetValueOrDefault(Stat.MonsterDifficultyTankinessPlusPct) is var t && (t ?? 0) == Roads.Sum(mine.Tree, "gtough") + Roads.Sum(mine.Tree, "btough") + Roads.StatsOf(mine.Tree, -1).GetValueOrDefault(Stat.MapMonsterDifficultyTankinessPlusPct), $"a Guardian of the tree has {t ?? 0}% Toughness"); }
        lock (mine) { mine.Calls = had; (mine.Lent, mine.Chain) = ("", 0); } Wear();

        // The cards' rules, away from the server.
        var random = new Random(9); Progress Of(string own, Func<RoadNode, bool>? which = null) { var p = new Progress(); foreach (var f in p.Faces) Array.Fill(f.Have, 12); string? no = p.Take(Reach(nodes.Where(n => n.Lines.Any(l => l.Own == own) && (which?.Invoke(n) ?? true)).OrderBy(n => Roads.Price(Reach(n.Index))).First().Index), 15); if (no is not null) Check(false, $"{own}: {no}"); p.Wear(5, random); return p; }
        foreach (string own in words) { var p = Of(own); for (int k = 0; k < 60; k++) { p.Deal(k % 4, random, true); for (int i = k % 4 * 12; i < k % 4 * 12 + 12; i++) if (p.CardOn(i) is not null) { p.Swap(i, random); p.Spend(i, random, p.PairOf(i, random)); break; } p.Complete(5, k % 48, false, k % 2 == 0); if (!p.Sound()) { Check(false, own + " breaks the cards"); break; } } }
        var every = Of("once"); Check(every.Faces[5].Cards.Select((c, i) => c == "" || every.Faces[5].Uses[i] == 1).All(x => x), "every card lasts one map"); var four = Of("lie"); Check(four.Rules.Dealt > 3 && four.Faces[5].Cards.Take(12).Count(c => c != "") == four.Rules.Dealt, $"{four.Rules.Dealt} cards lie on a land"); var eighth = Of("eighth"); int before1 = 0; for (int k = 1; k <= 8; k++) { if (k == 8) before1 = eighth.Faces[5].Cards.Take(12).Count(c => Realm.CardOf(c) is { Rarity: 3 }); eighth.Deal(0, random, true); } Check(before1 >= 3 || eighth.Faces[5].Cards.Take(12).Count(c => Realm.CardOf(c) is { Rarity: 3 }) > before1, "the eighth deal brings a Mythic card");
        { var p = Of("swap"); var page = p.Faces[5]; int at = Array.FindIndex(page.Cards, c => Realm.CardOf(c) is { Rarity: < 3 }), other = Array.FindIndex(page.Cards, at + 1, c => Realm.CardOf(c) is { Rarity: < 3 }); string old = page.Cards[at]; int lying = page.Cards.Count(c => c != ""); string? one1 = p.Swap(at, random), two2 = p.Swap(other, random); Check(one1 is null && page.Cards[at] != old && page.Cards[at] != "" && page.Cards.Count(c => c != "") == lying && (two2 is not null || other / 12 != at / 12) && new Progress().Swap(at, random) is not null, "one card of a land can be exchanged, once, and only with its passive"); p.Deal(at / 12, random); int fresh = Enumerable.Range(at / 12 * 12, 12).First(i => Realm.CardOf(page.Cards[i]) is { Rarity: < 3 }); Check(p.Swap(fresh, random) is null, "and again when new ones are dealt"); }
        { var p = Of("plain"); int cap = p.Rules.Plain; int[] steps = [.. Enumerable.Range(0, cap + 1).Select(k => { int was = p.Steps; p.Complete(5, k, false, true); return p.Steps - was; })]; Check(cap > 0 && steps[..cap].All(s => s == 2) && steps[cap] == 1, $"{cap} maps without a card count twice towards a deal: {string.Join(", ", steps)}"); int with = p.Steps; p.Complete(5, 9, false, false); Check(p.Steps == with + 1, "one with a card counts once"); }
        { var p = Of("alter"); int at = Array.FindIndex(p.Faces[5].Cards, c => c != ""); int add = Roads.Sum(p.Tree, "alter"); bool none = p.Last == -1; int start = p.Rules.EffectOf(0, 1, p.Last); p.Spend(at, random); Check(none && p.Last == at / 12 && p.Rules.EffectOf(0, at / 12, p.Last) == start && p.Rules.EffectOf(0, at / 12 + 1, p.Last) == start + add && add > 0, $"a card played after one of another land has {add}% more effect"); }
        { var p = Of("burn"); int at = Array.FindIndex(p.Faces[5].Cards, c => Realm.CardOf(c) is { Uses: > 1 }); if (p.Rules.UsesOf(p.CardOn(at)!) > 1) p.Faces[5].Uses[at] = 1; int used = p.Faces[5].Cards.Where((c, i) => c != "" && p.Faces[5].Uses[i] < p.Rules.UsesOf(Realm.CardOf(c)!)).Count(); for (int k = 0; k < 40 && !p.Complete(5, k); k++) { } Check(p.Faces[5].Cards.Count(c => c != "") == used, $"a deal earned burns what was not played; {used} begun card stays"); }
        { var p = new Progress { Tree = cheap, Shape = 0 }; Check(p.Grown().Tree.Length == 0 && new Progress { Tree = cheap, Shape = Roads.Shape }.Grown().Tree.Length == cheap.Length, "a tree of the shape before this one is given back, and one of this shape is kept"); }
        foreach (var c in Realm.Cards) { var plain = CardStats.Given(c, 6).ToDictionary(); var more = CardStats.Given(c, 6, 60).ToDictionary(); if (plain.Keys.Except(more.Keys).Any() || !c.LinesOn(6, 60).SequenceEqual(c.LinesOn(6)) && more.All(m => m.Value == plain[m.Key]) || more.Any(m => m.Value != plain[m.Key]) && c.LinesOn(6, 60).SequenceEqual(c.LinesOn(6))) odd.Add(c.Key); foreach (int seen in Regex.Matches(string.Join(" ", c.LinesOn(6, 60).Except(c.LinesOn(6))), @"\d+").Select(x => int.Parse(x.Value)).Where(x => x > 1)) if (!more.Any(m => m.Value == seen || m.Value == seen * 1000 || Math.Abs(m.Value - seen) <= 1)) odd.Add($"{c.Key}: {seen}"); } Check(odd.Count == 0, "a card made stronger says what it gives " + string.Join("; ", odd));
        await Do("seen"); wire.Take("DeviceMenu");
    }

    static async Task Run()
    {
        new GameServer.Modules.M_portals.PortalsModule().Load(ModuleContext.Of("Portals"));
        if (Directory.Exists(Path.Combine("data", "mods", Id))) Directory.Delete(Path.Combine("data", "mods", Id), true);   // the test's own folder
        (_mod = new MapDeviceMod()).Load(FakeContext.Of(Id));
        var hash = MapDeviceMod.Hash; Check(HideoutCatalog.DoodadByHash(hash) is ({ } type, [{ } model]) && HideoutCatalog.IsMapDevice(type) && model.EndsWith("/MapDevice.ao"), $"the skin 0x{hash:x8} is in the server's tables, as a map device");

        // Every hideout: our device takes the ordinary one's cell and leaves the portals their room.
        int same = 0, bare = 0, unknown = 0, blocked = 0, stockBlocked = 0, n = 0; List<string> odd = [], shifted = [];
        foreach (var h in HideoutCatalog.Hideouts.DistinctBy(h => h.AreaHash16))
        {
            AreaLayout layout; try { layout = AreaLayouts.For(h.AreaHash16, 1); } catch (Exception e) { odd.Add($"{h.AreaId}: {e.GetType().Name}"); continue; }
            var p = Make("Walk" + ++n, layout, true); if (Game.HideoutFurniture(p) is not { } scene) { bare++; continue; }
            if (layout.Walkable is null) unknown++;
            int Bad(HideoutCatalog.Doodad d) => layout.Walkable is null ? 0 : Enumerable.Range(0, 6).Count(i => Game.HideoutPortalPlace(d, i) is var at && !layout.Walkable(at.X, at.Y));
            var stock = scene.Device; await Enter(p); var ours = Device(p);
            if (ours is { } o && o.D.Hash == hash && Math.Max(Math.Abs(o.D.X - stock.X), Math.Abs(o.D.Y - stock.Y)) <= 8) { same++; if ((o.D.X, o.D.Y) != (stock.X, stock.Y)) shifted.Add($"{h.AreaId} by {o.D.X - stock.X},{o.D.Y - stock.Y}"); } else odd.Add($"{h.AreaId}: {ours?.D.Name} 0x{ours?.D.Hash:x} at {ours?.D.X},{ours?.D.Y}, the ordinary one at {stock.X},{stock.Y}");
            if (ours is { } q && Bad(q.D) > 0) { blocked++; Console.WriteLine($"where {h.AreaId}: {Bad(q.D)} portals of ours, device {q.D.X},{q.D.Y} turned {q.D.Rotation:0.00}, floor under it {layout.Walkable!(q.D.X, q.D.Y)}, ring18 {Enumerable.Range(0, 6).Count(i => Game.HideoutPortalPlace(stock, i) is var at && !layout.Walkable(at.X, at.Y))}"); for (int dy = -26; dy <= 26; dy += 2) Console.WriteLine("where " + string.Concat(Enumerable.Range(-26, 53).Select(dx => layout.Walkable!(q.D.X + dx, q.D.Y + dy) ? "." : "#"))); } if (Bad(stock) > 0) stockBlocked++;
        }
        Check(odd.Count == 0 && same > 50, $"{same} of {n} hideouts have our device where the ordinary one stands; a little beside it in {shifted.Count}: {string.Join(", ", shifted)} {string.Join("; ", odd.Take(4))}");
        Check(blocked <= stockBlocked, $"hideouts with a portal on a blocked cell: {blocked} with ours, {stockBlocked} with the ordinary device; {unknown} of {n} have no map of their floor here");

        // Before and after Kitava.
        var lush = AreaLayouts.For(HideoutCatalog.Default!.AreaHash16, 1); var one = Make("DeviceOne", lush, false); var wire = new Wire(one); await Enter(one);
        Check(Device(one) is null, "before Kitava has fallen no map device stands"); one.Character.QuestFlags.Add(Quests.EndGameAvailable); await GameEvents.RunPlayerEntered(one);
        Check(Device(one)?.D.Hash == hash && one.Character.LeagueQuestFlags.Contains(Quests.League.UnlockedMapDevice), "after it, it stands at once in the same hideout");
        var (id, dev) = Device(one)!.Value; one.Walk.Teleport(dev.X + 9, dev.Y, Game.AreaTime(one));

        // The click.
        var use = new InstanceTransfer.UseSkillOnObject(id, 0, 1, 0); int stockBefore = Stock(); wire.Take("DeviceMenu");
        bool taken = await GameEvents.AnyObjectUse(one, use, Game.AreaTime(one)); var said = wire.Take("DeviceMenu");
Check(taken && said is [var w] && w.GetProperty("Say").GetString() == "window" && w.GetProperty("Cards").GetArrayLength() == 48 && w.GetProperty("Face").GetInt32() == 0, "a click: our menu; a character of the first level wears the First Face");
        DeviceMenu? last = null; DeviceMenu? Heard(Wire? from = null) { if ((from ?? wire).Take("DeviceMenu").LastOrDefault() is { ValueKind: JsonValueKind.Object } e) last = e.Deserialize<DeviceMenu>(); else last = null; return last; }
        async Task<DeviceMenu?> Do(string what, int a = 0, int b = 0, string[]? deck = null, int c = 0, int[]? tree = null) { await Say(one, "DeviceAsk", JsonSerializer.Serialize(new DeviceAsk(what, a, b, c, deck ?? [], tree ?? []))); return Heard(); }
        await GameEvents.AnyObjectUse(one, use, Game.AreaTime(one)); var first = Heard()!; Check(Enumerable.Range(0, 4).All(l => first.Cards.Skip(l * 12).Take(12).Count(c => c != "") == 3), "three cards lie on each land"); Check(first.Cards.Where(c => c != "").All(c => Realm.CardOf(c)!.Face <= 0), "and none whose Face is not reached");
        Check(Stock() == stockBefore, "and the ordinary window does not come");
        await Say(one, "DeviceAsk", "{\"Do\":\"stock\"}"); Check(Stock() == stockBefore + 1 && Word(wire) == "stock", "the ordinary window comes when it is asked for");
        await GameEvents.AnyObjectUse(one, use, Game.AreaTime(one)); Check(Stock() == stockBefore + 1 && Word(wire) == "window", "and the next click is ours again");

        // The maps.
        MapDevice.OpenMap? Run_() => MapDevice.AtEntrance(one.Layout.Hash, one.InstanceNumber);
        int Asleep() => Packets.Count("map device asleep");
        int slept = Asleep(); await GameEvents.RunClientReady(one); await Task.Delay(1100); Check(Asleep() == slept + 1, "no portals: the device is put to sleep once the client is there");
        List<string> wrong = []; int none = 0;
        for (int m = 0; m <= Realm.Road; m++)
        {
            string card = m < 48 ? first.Cards[m] : ""; var word = await Do("open", m, 3); var run = Run_(); string area = m == 48 ? Realm.RoadArea : Realm.MapAt(m).Area;
            if (word?.Say != "opened" || run is not { PortalsLeft: 6 } || run.Area.Id != area || run.Area.Level != 70 || run.Area.Tier != 3 || run.Area.UsesAtlas != (m < 48) || run.PortalVariation != 411) wrong.Add($"{area}: {word?.Say}, {run?.Area.Id}, level {run?.Area.Level}");
            if (card == "") none++; else if (CardStats.Of[card].Any(c => c.Stat != Stat.MapExtraContentWeighting && run!.Mods.Fragments.GetValueOrDefault(c.Stat) < c.Low)) wrong.Add($"{area}: the card {card} is not in the map");
            if (m < 48 && card != "" && Realm.CardOf(card)!.Uses is var full && word is { } after && after.Cards[m] == card && after.Uses[m] != full - 1 && first.Uses[m] == full) wrong.Add($"{area}: {card} was not used up by one");
        }
        Check(wrong.Count == 0, $"49 maps open six portals each, at the tier asked for, with the card that lies on them ({none} without one) {string.Join("; ", wrong.Take(4))}");
        await Do("open", 0, 3); slept = Asleep(); await GameEvents.RunClientReady(one); await Task.Delay(1100); Check(Run_() is { PortalsLeft: > 0 } && Asleep() == slept, "portals stand: the device stays awake");
        Check(Realm.Cards.Length == CardStats.Of.Count && Realm.Cards.All(c => CardStats.Of.ContainsKey(c.Key)) && Realm.FirstDeck.All(k => Realm.CardOf(k) is { Rarity: < 3 }), $"each of the {Realm.Cards.Length} cards has its stats");
        // The number a card shows is the number the map gets (those named below stand in the name of the stat, and two repeats of a Blight chest are three times).
        List<string> lies = []; foreach (var c in Realm.Cards) for (int f = c.Face; f <= 6; f++) { var numbers = Regex.Matches(string.Join(" ", c.LinesOn(f)), @"\d+").Select(x => int.Parse(x.Value)).Where(x => x > 1).ToList(); var given = CardStats.Given(c, f).Select(x => x.Stat == Stat.MapBossChanceToDropAdditionalUniquePermillage ? x.Value / 1000 : x.Value).ToList(); foreach (int seen in numbers) if (!given.Contains(seen) && (c.Key, seen) is not (("bre", 2) or ("bre2", 10) or ("leg2", 2) or ("del2", 3) or ("har3", 4) or ("bli2", 3) or ("hei2", 6))) lies.Add($"{c.Key} on {f}: {seen}"); }
        Check(lies.Count == 0, "every number on the cards is among the card's stats " + string.Join("; ", lies.Distinct()));
        Check(CardStats.Mods(5).Fragments is { } plain && plain[Stat.MapUnscaledItemDropQuantityPlusPct] == 45 && plain[Stat.MapUnscaledItemDropRarityPlusPct] == 28 && plain[Stat.MapUnscaledPackSizePlusPct] == 20 && CardStats.Mods(5, [(Realm.CardOf("all")!, 0)]).Fragments[Stat.MapUnscaledItemDropQuantityPlusPct] == 245, "a Face gives what it says, and a card adds to it");
        foreach (var (m, t, why) in ((int, int, string)[])[(49, 3, "There is no such map."), (-1, 3, "There is no such map."), (0, 4, "This Face has no maps of that tier."), (0, 0, "This Face has no maps of that tier.")]) Check((await Do("open", m, t))?.Say == why, $"refused: map {m}, tier {t}");
        foreach (string bad in (string[])["", "[]", "{", "{\"Do\":5}", "{\"Do\":\"open\",\"A\":\"0\"}", "{\"Do\":\"open\",\"A\":1e99}", "null", "{\"Do\":\"deck\",\"Deck\":[1]}", new string(' ', 3000)]) await Say(one, "DeviceAsk", bad); Check(wire.Take("DeviceMenu").Length == 0, "broken messages do nothing");
        Check((await Do("dance"))!.Say == "The map device does not know that." && (await Do("face", 8))!.Say != "state" && (await Do("face", -1))!.Say != "state", "unknown wishes and a ninth Face are refused");

        // Faces, deals and the deck.
        var sixth = (await Do("face", 5))!; Check(sixth is { Say: "state", Face: 5 } && sixth.Cards.Count(c => c != "") is >= 12, "the Sixth Face is put on, with cards of its own"); var back1 = (await Do("face", 0))!; var again = (await Do("face", 5))!; Check(again.Cards.SequenceEqual(sixth.Cards) && again.Uses.SequenceEqual(sixth.Uses), "and keeps them while another is worn");
        Check(sixth.Deals == 1, "one deal at the beginning"); var dealt = (await Do("deal", 1))!; Check(dealt.Deals == 0 && dealt.Cards.Where((_, i) => i / 12 != 1).SequenceEqual(sixth.Cards.Where((_, i) => i / 12 != 1)) && !dealt.Cards.SequenceEqual(sixth.Cards), "a deal lays new cards on that land alone"); Check((await Do("deal", 1))!.Say == "There is no deal ready.", "and there is no second one");
        Check((await Do("deck", deck: ["drop"]))!.Say == "This deck cannot be played." && (await Do("deck", deck: ["drop", "drop", "coins", "aby", "bre", "leg"]))!.Say != "state" && (await Do("deck", deck: ["drop", "coins", "aby", "bre", "leg", "roads"]))!.Say != "state" && (await Do("deck", deck: ["drop", "hunt", "exile", "coins", "div", "sbox"]))! is { Say: "state", Deck.Length: 6 }, "a deck too small, with a card twice or with a Mythic card is refused; a sound one is kept");

        // Maps completed: once a map, for the one who opened it.
        Player In(string area, Player owner, MapDevice.OpenMap from) { AreaTransitionCatalog.HashOf(area); var p = Make(owner.Character.Name, AreaLayouts.For(AreaTransitionCatalog.HashOf(area)!.Value, 1), true); p.Instance!.OpenedWith(MapDevice.Run.Of(owner.Character.Name, from)); return p; }
        await Do("open", 24, 16); var inside = In("MapWorldsDunes", one, Run_()!); var insideWire = new Wire(inside); await GameEvents.RunMapCompleted(inside); await GameEvents.RunMapCompleted(inside); var count = (await Do("seen", 0))!;
        Check(count.Have[2] == 1 && count.Done[2] == 1 && count.Steps == 1, $"a map completed counts once, even with two bosses: {count.Have[2]} of 12, {count.Steps} of 10");
        var friend = Make("Friend", inside.Layout, true, inside: inside.Instance); await GameEvents.RunMapCompleted(friend); Check((await Do("seen", 0))!.Steps == 1, "a guest in it counts nothing");
        for (int k = 0; k < 9; k++) { await Do("open", 25 + k, 15); var run = Run_()!; await GameEvents.RunMapCompleted(In(run.Area.Id, one, run)); } var ten = (await Do("seen", 0))!; Check(ten is { Deals: 1, Steps: 0 } && ten.Have[2] == 10, "ten maps earn a deal");
        for (int k = 0; k < 4; k++) { await Do("open", 34 + k % 2, 15); var run = Run_()!; await GameEvents.RunMapCompleted(In(run.Area.Id, one, run)); } var land = (await Do("seen", 0))!; Check(land.Have[2] == 12 && land.Done[2] == 0xFFF && !land.Beaten[5], "a land stops at twelve; the Face is not beaten by one land");

        // Mythic cards, over many deals.
        var random = new Random(5); int came = 0, many = 20000, most = 0; Progress p1 = new(); p1.Wear(6, random); for (int k = 0; k < many; k++) { int before = p1.Faces[6].Cards.Take(12).Count(c => Realm.CardOf(c) is { Rarity: 3 }); if (before > 1) { foreach (int i in Enumerable.Range(0, 12)) if (Realm.CardOf(p1.Faces[6].Cards[i]) is { Rarity: 3 }) p1.Spend(i, random); before = p1.Faces[6].Cards.Take(12).Count(c => Realm.CardOf(c) is { Rarity: 3 }); } p1.Deal(0, random); int after = p1.Faces[6].Cards.Take(12).Count(c => Realm.CardOf(c) is { Rarity: 3 }); came += after - before; most = Math.Max(most, p1.Faces[6].Cards.Take(12).Count(c => c != "")); if (!p1.Sound() || after < before) { Check(false, "a deal broke the land"); break; } }
        Check(came / (double)many is > .017 and < .023 && most == 3, $"a Mythic card in {came * 100.0 / many:0.00}% of the deals, one that lies there stays, never more than {most} cards on a land");

        // Saved and read again; a broken file is set aside.
        string saves = Path.Combine("data", "mods", Id); string[] files = Directory.GetFiles(Path.Combine(saves, "progress"), "*.json"); List<string> said1 = []; var fromFile = new ProgressFiles(saves, said1.Add).Of("DeviceOne|Standard", () => throw new Exception("began anew")); Check(files.Length == 1 && fromFile.Tell("seen", land.Road, DeviceKeys.None) is var read && read.Cards.SequenceEqual(land.Cards) && read.Deck.SequenceEqual(land.Deck) && read.Have.SequenceEqual(land.Have) && read.Deals == land.Deals, "the progress is read from its file as it was");
        string spoilt = Path.Combine(saves, "test"); Directory.CreateDirectory(Path.Combine(spoilt, "progress")); string copy = Path.Combine(spoilt, "progress", Path.GetFileName(files[0])); foreach (string text in (string[])["", "{", "{\"Face\":99}", "null", File.ReadAllText(files[0]).Replace("\"Steps\":", "\"Steps\":77")]) { File.WriteAllText(copy, text); bool anew = false; new ProgressFiles(spoilt, said1.Add).Of("DeviceOne|Standard", () => { anew = true; return new(); }); if (!anew || !File.Exists(copy + ".unreadable") || File.Exists(copy)) Check(false, "a broken file: " + text[..Math.Min(20, text.Length)]); } Check(said1.Count >= 5, "broken files are set aside, not written over"); Directory.Delete(spoilt, true);

        // An older save had seven pages: the eighth is added and nothing is lost.
        string aged = Path.Combine(saves, "aged"); Directory.CreateDirectory(Path.Combine(aged, "progress")); var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(files[0]))!.AsObject(); node["Faces"]!.AsArray().RemoveAt(7); foreach (string newer in (string[])["Calls", "CallSteps", "Synthetes", "Night"]) node.Remove(newer);
        File.WriteAllText(Path.Combine(aged, "progress", Path.GetFileName(files[0])), node.ToJsonString()); var grown = new ProgressFiles(aged, said1.Add).Of("DeviceOne|Standard", () => throw new Exception("began anew")).Tell("x", true, DeviceKeys.None); Check(grown.Beaten.Length == 8 && grown.Have.SequenceEqual(land.Have) && grown.Cards.SequenceEqual(land.Cards), "a save of 0.2.1 is read, with a page for the Eighth Face"); Directory.Delete(aged, true);

        await Tree(one, wire, (what, a, b, deck, c, tree) => Do(what, a, b, deck, c, tree), In);

        // The Thresholds.
        uint HashOf(string item) => ItemCatalog.ComputeHash32(item); int Held(string code) => last!.Keys.Bag[Thresholds.IndexOf(code)];
        async Task Give(string code, int amount) { var items = Thresholds.Keys[Thresholds.IndexOf(code)].Items; if (items.Length > 0) await global::Program.WorldOf(one).ReceiveCurrency(HashOf(items[^1]), amount, _ => true, "test"); }
        var unknownItems = Thresholds.Keys.SelectMany(k => k.Items).Where(i => Game.ItemsFor(one).ByHash(HashOf(i)) is null).ToArray(); Check(unknownItems.Length == 0, "every key is an item of the server " + string.Join(", ", unknownItems));
        var noArea = Thresholds.All.SelectMany(t => t.Ways).SelectMany(w => w.Areas).Concat(Thresholds.Night.Select(n => n.Area)).Where(i => AreaTransitionCatalog.HashOf(i) is null).ToArray(); Check(noArea.Length == 0, "every area is known " + string.Join(", ", noArea));
        await Do("face", 5); Check((await Do("way", 0, 2))!.Say == "No call is ready." && (await Do("way", 0, 0))!.Say == "A part of the way in is missing." && (await Do("way", 1, 1, c: 1))!.Say == "There is no such way." && (await Do("way", 4, 0))!.Say == "There is no such way." && (await Do("way", 0, 99))!.Say == "There is no such way.", "without calls and keys nothing opens, and what is not there is refused");
        await Do("open", 0, 15); { var run = Run_()!; var p = In(run.Area.Id, one, run); await GameEvents.RunMapCompleted(p); } Check((await Do("seen", 0))!.Keys is { } k0 && k0.Calls[0] + k0.Steps[0] == 0, "a Tier 15 map gives no part of a call");
        async Task Calls(int where, int calls) { for (int k = 0; k < calls * 3; k++) { await Do("open", where * 12 + k % 12, 16); var run = Run_()!; await GameEvents.RunMapCompleted(In(run.Area.Id, one, run)); } await Do("seen", 0); }
        // The four Synthetes, each called and slain in its own arena.
        async Task Slay(int where) { await Calls(where, 4); foreach (Way g in Thresholds.All[where].Ways.Where(w => w.Code[0] == 'y')) { await Do("way", where, Array.IndexOf(Thresholds.All[where].Ways, g)); var run = Run_()!; var p = In(run.Area.Id, one, run); await Fell(p); await Fell(p); } await Do("seen", 0); Check(Enumerable.Range(1, 4).All(k => Held("y" + k) == 1), "each Synthete slain is written down"); }
        Task Fell(Player p) { var info = (MonsterInfo)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(MonsterInfo)); typeof(MonsterInfo).GetField("<VarietyId>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(info, "Metadata/Monsters/LeagueSynthesis/SynthesisSoulstealerGuardian1"); return GameEvents.RunMonsterKilled(new(p, info)); }
        foreach (int where in (int[])[0, 1, 2]) { int guards = Thresholds.All[where].Ways.Count(w => w.Guards), had = last!.Keys.Calls[where]; await Calls(where, guards); Check(last!.Keys.Calls[where] - had is var got && got >= guards && got <= guards + 1, $"{guards * 3} Tier 16 maps in {Realm.Lands[where].Name} give {last.Keys.Calls[where] - had} calls"); }
        for (int where = 0; where < 4; where++) for (int i = 0; i < Thresholds.All[where].Ways.Length; i++)
        {
            Way way = Thresholds.All[where].Ways[i];
            if (way.Guards)
            {
                int calls = last!.Keys.Calls[where]; var word = await Do("way", where, i); var run = Run_(); Check(word?.Say == "opened" && run is { PortalsLeft: 6 } && way.Areas.Contains(run.Area.Id) && run.Area.Level == 83 && word.Keys.Calls[where] == calls - 1, $"{way.Name}: {word?.Say}, {run?.Area.Id}, level {run?.Area.Level}, a call spent");
                if (way.Code[0] == 'y') { var p = In(run!.Area.Id, one, run); await GameEvents.RunMapCompleted(p); }
                continue;
            }
            foreach (bool uber in way.Uber == "" ? (bool[])[false] : [false, true])
            {
                string name = way.Name + (uber ? ", uber" : ""); (string Code, int Need)[] cost = uber ? [(way.Uber, 4)] : [.. way.Cost.Select(c => (c, Thresholds.Need(c, false)))];
                if (way.Code == "cor" && !uber) { Check((await Do("way", where, i))!.Say == "A part of the way in is missing.", "the Cortex is closed while a Synthete lives"); await Slay(where); }
                foreach (var (code, need) in cost) await Give(code, need); await Do("seen", 0); int[] before = [.. cost.Select(c => Held(c.Code))]; if (before.Zip(cost).Any(z => z.First < z.Second.Need)) { Check(false, $"{name}: the keys did not arrive ({string.Join(",", before)})"); continue; }
                var word = await Do("way", where, i, c: uber ? 1 : 0); var run = Run_(); Check(word?.Say == "opened" && run is { PortalsLeft: 6 } && cost.Select((c, k) => before[k] - Held(c.Code) == c.Need || way.Code == "cor" && Held(c.Code) == 0).All(x => x), $"{name}: {word?.Say}, {run?.Area.Id}, level {run?.Area.Level}, keys paid");
                Check((await Do("way", where, i, c: uber ? 1 : 0))!.Say == "A part of the way in is missing.", $"{name}: closed again without them");
            }
        }

        // The Eighth Face.
        var night = (await Do("face", 7))!; Check(night is { Say: "state", Face: 7 } && night.Cards.All(c => c == ""), "the Eighth Face is put on, and no card lies there"); Check((await Do("open", 0, 17))!.Say == "Only Nightmare Maps are left on this Face." && (await Do("deal", 0))!.Say == "There is no deal ready." && (await Do("night", 0))!.Say == "You have no Nightmare Map." && (await Do("night", 5))!.Say == "There is no such map.", "there are no lands, no deals, and nothing without a Nightmare Map");
        await Give("night", 6); await Do("seen", 0); Check(Held("night") == 6, $"six Nightmare Maps are held: {Held("night")}");
        for (int i = 0; i < 5; i++) { var word = await Do("night", i); var run = Run_(); Check(word?.Say == "opened" && run?.Area.Id == Thresholds.Night[i].Area && run.Area.Level == 84 && run.Area.Tier == 17 && Held("night") == 5 - i && run.Mods.Fragments.GetValueOrDefault(Stat.MapUnscaledItemDropQuantityPlusPct) >= 110, $"{Thresholds.Night[i].Name}: {word?.Say}, {run?.Area.Id}, tier {run?.Area.Tier}, level {run?.Area.Level}, one Nightmare Map paid"); var p = In(run!.Area.Id, one, run); await GameEvents.RunMapCompleted(p); await GameEvents.RunMapCompleted(p); await Do("seen", 0); Check(System.Numerics.BitOperations.PopCount((uint)last!.Keys.Night) == i + 1 && last.Beaten[7] == (i == 4), $"and it counts once: {i + 1} of 5"); }
        await Do("face", 5); Check((await Do("night", 0))!.Say == "Nightmare Maps are opened on the Eighth Face.", "and only there");

        // Who watches.
        Check((await Do("open", 0, 16, c: 1))!.Say == "The Maven does not know you yet." && (await Do("open", 0, 16, c: 4))!.Say == "Nobody of that name watches.", "a watcher who has not met the player does not come");
        foreach (int flag in (int[])[225, 351, 352]) one.Character.LeagueQuestFlags.Add(flag); await Do("seen", 0); Check(last!.Keys.Eyes == 7, "three watchers know the player");
        for (int who = 1; who <= 3; who++) { var word = await Do("open", who, 16, c: who); var run = Run_(); Check(word?.Say == "opened" && run?.Area.Id == Realm.MapAt(who).Area && run.BossOption == who, $"{Thresholds.WatchersFull[who - 1]} watches: {word?.Say}, option {run?.BossOption}"); }
        await Do("face", 1); Check((await Do("open", 0, 5, c: 2))!.Say.Contains("from Tier 9 on"), "a map of a low tier is not watched"); await Do("face", 0);
        one.Walk.Teleport(dev.X + 90, dev.Y, Game.AreaTime(one)); await Say(one, "DeviceAsk", "{\"Do\":\"open\",\"A\":0,\"B\":1}"); Check(Word(wire) == "Stand before the map device.", "refused from far away"); one.Walk.Teleport(dev.X + 9, dev.Y, Game.AreaTime(one));
        one.PlayerLife = 0; await Say(one, "DeviceAsk", "{\"Do\":\"open\",\"A\":0,\"B\":1}"); Check(Word(wire) == "The dead open no maps.", "refused to the dead"); one.PlayerLife = 100;
        var guest = Make("Guest", lush, true, "DeviceOne"); var guestWire = new Wire(guest); await Enter(guest); await Say(guest, "DeviceAsk", "{\"Do\":\"open\",\"A\":0,\"B\":1}"); Check(guestWire.Take("DeviceMenu").LastOrDefault().GetProperty("Say").GetString() == "Maps are opened in your own hideout.", "a guest opens nothing in somebody else's hideout");
        int made = 0; for (int i = 0; i < 12; i++) if (ServerLevels.For("VaalforgedLinearMap", (uint)Random.Shared.NextInt64(1, 1L << 32)) is not null) made++; Check(made == 12, $"the linear map is made for any seed the portals choose: {made} of 12");

        // Moved, given up, chosen otherwise, and the mod gone.
        Game.SetAccountMapDevice(one, new(Game.MapDeviceKey, hash, dev.X + 12, dev.Y - 7, 1.5f), new(dev.X + 12, dev.Y - 7, 1.5f)); await Enter(one); Check(Device(one)?.D is { } moved && (moved.X, moved.Y) == (dev.X + 12, dev.Y - 7) && moved.Hash == hash, "moved by the player: it stays where they put it");
        FakeContext.Settings = "{\"ReplaceMapDevice\":false}"; await Enter(one); Check(Device(one)?.D is { } back && back.Hash != hash && (back.X, back.Y) == (dev.X + 12, dev.Y - 7), $"the setting off: the ordinary device is back on that cell (0x{Device(one)?.D.Hash:x})"); uint stockHash = Device(one)!.Value.D.Hash;
        await GameEvents.AnyObjectUse(one, use with { TargetId = Device(one)!.Value.Id }, Game.AreaTime(one)); Check(wire.Take("DeviceMenu").Length == 0, "whose click is not ours");
        FakeContext.Settings = "{\"ReplaceMapDevice\":true}"; uint skin = ClientTables.Table("MtxTypes").First(r => r.Text("Id") == "Metadata/Items/Hideout/HideoutMiracleMapDevice").UInt("HASH32");
        Game.SetAccountMapDevice(one, new(Game.MapDeviceKey, skin, dev.X, dev.Y, 0), new(dev.X, dev.Y, 0)); await Enter(one); Check(Device(one)?.D.Hash == skin, "a skin the player has chosen is left alone");
        MapDevice.Close("DeviceOne"); await Say(one, "DeviceAsk", "{\"Do\":\"lands\"}"); Check(Word(wire) == "lands", "the lands open by their key, with a skin too"); await Say(one, "DeviceAsk", "{\"Do\":\"tree\"}"); Check(Word(wire) == "tree", "and the tree by its own");
        one.Commands = GameEvents.RunCommandsBuilding(one, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = text => { Console.WriteLine("  reply: " + text); return Task.CompletedTask; } }); await one.Commands.RunAsync("/mapdevice on"); Check(Device(one)?.D.Hash == hash, "/mapdevice on takes the skin off and puts ours there");
        Game.SetAccountMapDevice(one, new(Game.MapDeviceKey, 0x12345678, dev.X, dev.Y, 0), new(dev.X, dev.Y, 0)); await Enter(one); Check(Device(one)?.D.Hash == stockHash, "a skin the server does not know (the mod was removed): the ordinary device");
    }
}

/// <summary>The same stand-in for the server's own modules.</summary>
public class ModuleContext : FakeContext { public static new IModuleContext Of(string id) { var made = DispatchProxy.Create<IModuleContext, ModuleContext>(); ((ModuleContext)(object)made).Name(id); return made; } }
