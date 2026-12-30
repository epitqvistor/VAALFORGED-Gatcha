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
    public static readonly List<string> Log = [];
    ModManifest _manifest = null!; ModuleLifetime _lifetime = null!;
    public static IModContext Of(string id)
    {
        var made = DispatchProxy.Create<IModContext, FakeContext>(); var fake = (FakeContext)(object)made;
        fake._manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(fake._manifest, id);
        fake._lifetime = new(id); return made;
    }
    protected override object? Invoke(MethodInfo? m, object?[]? a)
    {
        switch (m!.Name)
        {
            case "get_Manifest": return _manifest;
            case "get_Lifetime": return _lifetime;
            case "Settings": return JsonSerializer.Deserialize("{\"TestCommand\":true}", m.ReturnType);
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

public static class HallServerTest
{
    const string Hall = "vaalforged-reliquary-hall", Items = "vaalforged-reliquary-items";
    static int _failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _failed++; }

    public static async Task<int> Main(string[] args)
    {
        Environment.SetEnvironmentVariable("Game_CLIENT_DB", args[0]); Environment.SetEnvironmentVariable("Game_SQL_DIR", args[1]); Environment.SetEnvironmentVariable("Game_START_ITEMS", "0");
        ClientTables.LoadAll();
        MergedContentLoader.Load(args[2], Path.Combine(args[1], "..", "data", "schema", "schema.min.json"))!.Apply();
        string folder = args[3]; if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        GameData.Open(Path.Combine(folder, "world.db")); WorldLoader.Load(); GameServer.Modules.Game.GameModule.LoadData();
        var lifetime = new ModuleLifetime("Game"); const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        typeof(Game).GetProperty("CombatLifetime", any)?.SetValue(null, lifetime); typeof(Game).GetField("CombatLifetime", any)?.SetValue(null, lifetime);
        global::Program.SetGameLogic(new GameServer.Modules.Game.GameLogic(lifetime));
        Saves.Open(Path.Combine(folder, "characters.db")); Environment.CurrentDirectory = folder;
        Console.SetOut(new Packets(Console.Out));
        try { await Run(); } catch (Exception ex) { Check(false, ex.ToString()); }
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED"); return _failed;
    }

    static readonly string[] Ids = [.. ((string[])["UpperLeft", "UpperRight", "LowerLeft", "LowerRight"]).Select(n => $"Metadata/Items/Currency/Mods/{Items}/Fragment{n}")];
    static readonly uint[] Types = [.. Ids.Select(ItemCatalog.ComputeHash32)];
    const byte Bag = PlayerInventories.MainInventory;

    static Player Make(string name, AreaLayout layout, InstanceState instance)
    {
        var player = new Player(layout, 1, 1) { PlayerLife = 100, Instance = instance, Character = { Name = name, Account = name, League = "Standard" },
            LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>([Hall, Items])) };
        global::Program.DriveByServer(player, name); player.Connection.PlayerSent = true; instance.AddPlayer(player);
        player.Walk.Teleport(367, 334, Game.AreaTime(player)); return player;
    }

    /// <summary>A message as the client half sends it.</summary>
    static Task<bool> Say(Player player, string type, string json)
    {
        byte[] c = Encoding.UTF8.GetBytes(Hall), t = Encoding.UTF8.GetBytes(type), j = Encoding.UTF8.GetBytes(json); var frame = new MemoryStream();
        void Put(uint v, int bytes) { for (int i = bytes - 1; i >= 0; i--) frame.WriteByte((byte)(v >> 8 * i)); }
        Put(0x4E4D4F44, 4); Put(1, 2); Put((uint)c.Length, 2); frame.Write(c); Put((uint)t.Length, 2); frame.Write(t); Put((uint)j.Length, 4); frame.Write(j); Put(0, 4); Put(1, 4);
        byte[] body = frame.ToArray(), size = body.Length < 0x80 ? [(byte)body.Length] : [(byte)(0x80 | body.Length >> 8), (byte)body.Length];
        ushort id = InstanceRulesets.ActionId; return Client.DispatchRulesetAsync(player, (byte[])[(byte)(id >> 8), (byte)id, 0xA0, .. size, .. body]);
    }
    static Task<bool> Offer(Player player, int a = 0, int b = 1, int c = 2, int d = 3) => Say(player, "HallOffer", $$"""{"UpperLeft":{{a}},"UpperRight":{{b}},"LowerLeft":{{c}},"LowerRight":{{d}}}""");
    static int[] Has(Player player) => [.. Types.Select(t => Game.ItemsOf(player).Count(Bag, t))];
    static string Text(JsonElement e) => $"{e.GetProperty("Say").GetString()}|{e.GetProperty("Left").GetInt32()}|{string.Join(",", ((string[])["UpperLeft", "UpperRight", "LowerLeft", "LowerRight"]).Select(n => e.GetProperty(n).GetInt32()))}";
    static async Task Command(Player player, string line, List<string> replies) => await (player.Commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = r => { replies.Add(r); return Task.CompletedTask; } })).RunAsync(line).WaitAsync(TimeSpan.FromSeconds(20));

    static async Task Run()
    {
        var items = new ReliquaryItemsMod(); items.Load(FakeContext.Of(Items));
        new ReliquaryHallMod().Load(FakeContext.Of(Hall));
        ushort hash = AreaTransitionCatalog.HashOf("VaalforgedReliquaryHall") ?? 0; Check(hash != 0, "the hall is in the server's list of areas");
        var hall = new AreaLayout(hash, "VaalforgedReliquaryHall", 600, 600, 367, 340, (x, y) => x is > 4 and < 595 && y is > 4 and < 595, []);
        var instance = new InstanceState(); Player one = Make("OfferOne", hall, instance); var wire = new Wire(one); List<string> replies = [];

        // The four items.
        var catalog = Game.ItemsFor(one);
        for (int i = 0; i < 4; i++)
        {
            var type = catalog.ByHash(Types[i]);
            Check(type is { Width: 1, Height: 1, MaxStack: 10, Class: "StackableCurrency", ClassRow: 30 } && type.Name.EndsWith("Reliquary Fragment"), $"{type?.Name}: one cell, a stack of {type?.MaxStack}");
        }
        var stock = catalog.ById("Metadata/Items/Currency/CurrencyBreachFireShard")!; Check(stock.Components.Order().SequenceEqual(catalog.ByHash(Types[0])!.Components.Order()), $"built as the game's own splinter: {string.Join(" ", stock.Components)}");
        await Command(one, "/fragments", replies); Check(Has(one).SequenceEqual([1, 1, 1, 1]) && replies[^1].StartsWith("4 "), "/fragments gives one of each: " + replies[^1]);
        await Command(one, "/fragments 3", replies); Check(Has(one).SequenceEqual([4, 4, 4, 4]) && Game.ItemsOf(one).Items(Bag).Count == 4, "/fragments 3 lays them onto the same four stacks");
        foreach (string wrong in (string[])["/fragments 0", "/fragments 11", "/fragments x", "/fragments 1 2"]) await Command(one, wrong, replies);
        Check(Has(one).Sum() == 16 && replies.TakeLast(4).All(r => r.StartsWith("Usage")), "wrong numbers give nothing");
        byte[] saved = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Game.ItemsOf(one).Items(Bag).Select(i => (i.Item.TypeHash, i.Item.StackSize)).Select(x => $"{x.TypeHash}:{x.StackSize}"))); Check(saved.Length > 10, "they are in the inventory's list");

        // The hall.
        await GameEvents.RunClientReady(one); uint altar = Placed("HollowReliquary "); Check(altar != 0, $"the Reliquary stands: 0x{altar:x}"); wire.Take("HallOffering");
        await Say(one, "HallAsk", "{}"); Check(wire.Take("HallOffering") is [var first] && Text(first) == "|0|4,4,4,4", "on arrival the client hears what the player has");
        await Say(one, "HallLook", "{}"); Check(wire.Take("HallOffering") is [var look] && Text(look) == "|0|4,4,4,4", "and again when the mouse comes upon the Reliquary");
        bool taken = await Use(one, altar); Check(taken && wire.Take("HallOffering") is [var window] && Text(window) == "window|0|4,4,4,4", "a click on it opens the window");
        int opens() => Packets.Count("open = 1");

        // What does not open it.
        foreach (int[] o in (int[][])[[1, 0, 2, 3], [3, 2, 1, 0], [0, 0, 0, 0], [0, 1, 2, 4], [-1, 1, 2, 3]]) { await Offer(one, o[0], o[1], o[2], o[3]); var said = wire.Take("HallOffering"); Check(said.Length == 1 && Text(said[0]) == "The seams do not meet.|0|4,4,4,4", $"order {string.Join(" ", o)} is refused and takes nothing"); }
        foreach (string broken in (string[])["", "[]", "{", "{\"UpperLeft\":\"0\"}", "{\"UpperLeft\":1e99}", "null"]) await Say(one, "HallOffer", broken);
        Check(Has(one).Sum() == 16 && wire.Take("HallOffering").Length == 0, "broken messages do nothing");
        one.Walk.Teleport(500, 500, Game.AreaTime(one)); await Offer(one); Check(Text(wire.Take("HallOffering").Single()) == "Stand before the Reliquary.|0|4,4,4,4", "from far away: refused"); one.Walk.Teleport(367, 334, Game.AreaTime(one));
        one.PlayerLife = 0; await Offer(one); Check(Text(wire.Take("HallOffering").Single()).StartsWith("The dead"), "the dead: refused"); one.PlayerLife = 100;
        Player poor = Make("OfferPoor", hall, instance); var poorWire = new Wire(poor); await Offer(poor); Check(Text(poorWire.Take("HallOffering").Single()) == "A fragment is missing.|0|0,0,0,0", "without fragments: refused");
        await GiveOne(poor, 0); await GiveOne(poor, 1); await GiveOne(poor, 2); await Offer(poor); Check(Text(poorWire.Take("HallOffering").Single()) == "A fragment is missing.|0|1,1,1,0" && Has(poor).SequenceEqual([1, 1, 1, 0]), "three of four: refused, and none is taken");
        Check(opens() == 0, "the Reliquary has not moved");

        // Two players and a double click at the same moment.
        await GiveOne(poor, 3); int before = Packets.Count("0x00bf the four fragments"); wire.Take("HallOffering"); poorWire.Take("HallOffering");
        await Task.WhenAll(Task.Run(() => Offer(one)), Task.Run(() => Offer(one)), Task.Run(() => Offer(poor)), Task.Run(() => Offer(poor)));
        int gone = 16 + 4 - Has(one).Sum() - Has(poor).Sum(); Check(gone == 4 && (Has(one).SequenceEqual([3, 3, 3, 3]) ^ Has(poor).SequenceEqual([0, 0, 0, 0])), $"both press twice at once: one set is used ({gone} fragments), by one of them");
        Check(Packets.Count("0x00bf the four fragments") - before == 1, "the inventory change was sent once");
        string[] all = [.. wire.Take("HallOffering").Concat(poorWire.Take("HallOffering")).Select(Text)]; Check(all.Count(a => a.StartsWith("opened|6|")) == 1 && all.Count(a => a.StartsWith("The gate is already open.|6|")) == 3 && all.Count(a => a.StartsWith("|6|")) == 1, "one is told that it opened, the rest that it is open, the other player's window hears it: " + string.Join(" / ", all));
        Check(opens() == 0, "the window blazes first"); await Task.Delay(1500); Check(opens() == 2 && wire.Take("HallSounds").Any(s => s.GetProperty("Play").GetString() == "reliquary_open"), "then the Reliquary parts, with its sound");
        await Task.Delay(3600); uint gate = Placed("HollowGate "); Check(gate != 0 && wire.Take("HallSounds").Any(s => s.GetProperty("Play").GetString() == "gate_open"), $"and the gate stands in the ring: 0x{gate:x}");
        await Use(one, altar); Check(wire.Take("HallOffering").Length == 0, "while it is open a click opens no window"); int[] now = Has(one); await Offer(one); Check(Has(one).SequenceEqual(now), "and an offer takes nothing");
        await Say(one, "HallLook", "{}"); Check(Text(wire.Take("HallOffering").Last()).StartsWith("|6|"), "the sign tells the entries left");
        await Command(one, "/hall close", replies); await Say(one, "HallLook", "{}"); Check(Text(wire.Take("HallOffering").Last()).StartsWith("|0|"), "closed again: " + replies[^1]);

        // A second round, from the last fragments of the stacks, and one that fails while it is saved.
        while (Has(one)[0] > 0) { var spent = Game.ItemsOf(one).Pay(Bag, Types[0], 1); if (spent is null) break; } await GiveOne(one, 0); int[] had = Has(one);
        Saves.FailWrite = _ => true; try { await Offer(one); } catch { } finally { Saves.FailWrite = null; }
        Check(Has(one).SequenceEqual(had) && wire.Take("HallOffering").All(o => !Text(o).StartsWith("opened")), $"the disk is full: nothing is taken and nothing opens ({string.Join(",", Has(one))})");
        await Offer(one); Check(Has(one).SequenceEqual([.. had.Select(n => n - 1)]) && Text(wire.Take("HallOffering").Last()).StartsWith("opened|6|"), "the second opening takes one of each again");
        int parted = opens(); instance.RemovePlayer(one.Id); instance.RemovePlayer(poor.Id); await Task.Delay(1500); Check(opens() == parted, "everybody left while the window blazed: nothing breaks");
        instance.AddPlayer(one); await GameEvents.RunClientReady(one); Check(opens() == parted + 2, "back in the hall the Reliquary is open"); await Command(one, "/hall close", replies);
        await Command(one, "/hall open", replies); await Task.Delay(300); Check(replies[^1] == "The Reliquary opens." && opens() == parted + 4, "/hall open still opens it, at once and for nothing");
        Check(!FakeContext.Log.Any(l => l.Contains("Exception")), "no error in the log");
        items.Dispose();
    }

    static Task GiveOne(Player player, int fragment) => global::Program.WorldOf(player).ReceiveCurrency(Types[fragment], 1, _ => true, "test");
    static uint Placed(string what) { lock (FakeContext.Log) return FakeContext.Log.Select(l => Regex.Match(l, what + "0x([0-9a-f]+) placed")).Where(m => m.Success).Select(m => Convert.ToUInt32(m.Groups[1].Value, 16)).LastOrDefault(); }
    static async Task<bool> Use(Player player, uint thing)
    {
        foreach (var (owner, run) in GameEvents.ObjectUse.Subscribers(player)) if (await run(player, new InstanceTransfer.UseSkillOnObject(thing, 0, 0, 0), Game.AreaTime(player)).WaitAsync(TimeSpan.FromSeconds(10))) return true;
        return false;
    }
}
