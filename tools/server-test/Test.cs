using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

public class FakeContext : DispatchProxy
{
    public static ModManifest Manifest = null!;
    protected override object? Invoke(MethodInfo? m, object?[]? a)
    {
        if (m!.Name == "get_Manifest") return Manifest;
        if (m.Name == "Log") Console.WriteLine("  log: " + a![0]);
        return null;
    }
}

public static class PetServerTest
{
    static int _failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _failed++; }

    static byte[] Packet(string json, string channel = "vaalforged-pet-shop-test", string type = "PetsWorn")
    {
        byte[] c = Encoding.UTF8.GetBytes(channel), t = Encoding.UTF8.GetBytes(type), p = Encoding.UTF8.GetBytes(json);
        var b = new List<byte>(); void U16(int v) { b.Add((byte)(v >> 8)); b.Add((byte)v); } void U32(uint v) { U16((int)(v >> 16)); U16((int)(v & 0xffff)); }
        U32(0x4E4D4F44); U16(1); U16(c.Length); b.AddRange(c); U16(t.Length); b.AddRange(t); U32((uint)p.Length); b.AddRange(p); b.AddRange(new byte[8]);
        int n = b.Count; byte[] head = n < 0x80 ? [(byte)n] : [(byte)(0x80 | n >> 8), (byte)n];
        return [(byte)(InstanceRulesets.ActionId >> 8), (byte)(InstanceRulesets.ActionId & 0xff), 0xA0, .. head, .. b];
    }

    public static async Task<int> Main(string[] args)
    {
        Environment.SetEnvironmentVariable("Game_CLIENT_DB", args[0]);
        Environment.SetEnvironmentVariable("Game_SQL_DIR", args[1]);
        Environment.SetEnvironmentVariable("Game_START_ITEMS", "0");
        ClientTables.LoadAll();
        // The order of LocalExile's own start, as far as the Game module needs it.
        string folder = Path.Combine(Path.GetDirectoryName(args[0])!, "servertest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        global::Program.Stats = new();
        GameData.Open(Path.Combine(folder, "world.db"));
        WaypointCatalog.LoadGameData(); HideoutCatalog.LoadGameData();
        ClusterJewels.LoadGameData(); RadiusJewelCatalogue.LoadGameData(); TimelessJewelCatalog.LoadGameData(); CurrencyEffects.LoadGameData();
        var items = global::Program.Items = new ItemCatalog("data"); var rolls = global::Program.Rolls = new ItemRolls(items);
        global::Program.Skills = new(); global::Program.Bench = new(items, rolls);
        // Only active game rules let anything into the world.
        var lifetime = new ModuleLifetime("Game");
        typeof(Game).GetProperty("CombatLifetime", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, lifetime);
        typeof(Game).GetField("CombatLifetime", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, lifetime);
        global::Program.SetGameLogic(new GameServer.Modules.Game.GameLogic(lifetime));
        Saves.Open(Path.Combine(folder, "characters.db"));
        FakeContext.Manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(FakeContext.Manifest, "vaalforged-pet-shop-test");
        var context = DispatchProxy.Create<IModContext, FakeContext>();
        var player = new Player(new(1, "Hideout", 100, 100, 10, 10, null, []), 1, 1)
        {
            PlayerLife = 100,
            LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>(["vaalforged-pet-shop-test"])),
            Character = { Name = "PetTester", Account = "PetTester", League = "Standard" },
        };
        global::Program.DriveByServer(player, "PetTester");
        player.Connection.PlayerSent = true;
        var mod = new PetShopTestMod(); mod.Load(context);
        async Task Send(string json) { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json)).WaitAsync(TimeSpan.FromSeconds(5)); }
        string Now() { lock (player.Pets) return string.Join(' ', player.Pets.OrderBy(p => p.Key).Select(p => $"{p.Key:x}:{p.Value.Side}")); }
        int Count() { lock (player.Pets) return player.Pets.Count; }

        await Send("""{"Slots":[2,3,0,-1,-1,-1]}"""); Console.WriteLine("  " + Now());
        Check(Count() == 3, "three pets walk after the first message");
        Check(player.Pets.Values.Select(p => p.Side).Order().SequenceEqual([-1, 1, 2]), "each has its own place");
        string before = Now(); await Send("""{"slots":[2,3,0,-1,-1,-1]}"""); Check(Now() == before, "the same choice again changes nothing");
        await Send("""{"Slots":[2,-1,0,-1,-1,-1]}"""); Check(Count() == 2, "an unequipped pet leaves");
        await Send("""{"Slots":[2,3,1,-1,-1,-1]}"""); Check(Count() == 2, "a pet without a walking model is skipped");
        await Send("""{"Slots":[2,3,0,-1,-1,-1]}"""); Check(Count() == 3, "back to three");
        foreach (string bad in new[] { "{", "[]", "{}", """{"Slots":[1]}""", """{"Slots":[2,3,0]}""", """{"Slots":["a",1,2,-1,-1,-1]}""", """{"Slots":[1e99,1,2,-1,-1,-1]}""", """{"Slots":null}""" }) await Send(bad);
        Check(Count() == 3, "unreadable messages change nothing");
        await Send("""{"Slots":[2,2,2,-1,-1,-1]}"""); Check(Count() == 1, "one pet cannot walk three times");
        await Send("""{"Slots":[99,-7,2147483647,-1,-1,-1]}"""); Check(Count() == 0, "unknown pets are nothing");
        await Send("""{"Slots":[2,3,0,-1,-1,-1]}""");

        await Send("""{"Slots":[2,3,0,12,-1,-1]}"""); Check(Count() == 4, "a battle pet walks beside three drop pets"); Check(player.Pets.Values.Select(p => p.Side).Distinct().Count() == 4, "all four have their own place");
        await Send("""{"Slots":[2,3,0,-1,12,-1]}"""); Check(Count() == 4, "a battle pet moved to another slot still walks");
        await Send("""{"Slots":[2,3,0,-1,-1,-1]}"""); Check(Count() == 3, "the battle pet leaves alone");

        lock (player.Pets) player.Pets.Clear(); // as Cosmetics' SpawnPets does
        await GameEvents.RunCosmeticChanged(new(player, 18, 0, 0)); Check(Count() == 3, "they return after a change of a worn cosmetic pet");
        lock (player.Pets) player.Pets.Clear();
        await GameEvents.RunClientReady(player); Check(Count() == 3, "they return when an area was entered");

        // The stock follow code walks them.
        var step = typeof(GameServer.Modules.CosmeticsAndPets.CosmeticsFeature).GetMethod("StepPetFollow", BindingFlags.NonPublic | BindingFlags.Static)!;
        double t = player.Clock.Elapsed.TotalSeconds; var start = player.Walk.Position(t);
        player.Walk.Teleport(start.X + 40, start.Y + 10, t);
        for (int i = 0; i < 25; i++) { await ((Task)step.Invoke(null, [player])!).WaitAsync(TimeSpan.FromSeconds(5)); await Task.Delay(100); }
        t = player.Clock.Elapsed.TotalSeconds; var at = player.Walk.Position(t);
        foreach (var pet in player.Pets.Values) { var p = pet.Walk.Position(t); double d = Math.Sqrt(Math.Pow(p.X - at.X, 2) + Math.Pow(p.Y - at.Y, 2)); Check(d <= 14, $"side {pet.Side}: {d:0.0} cells from the player after the player moved 41 cells"); }

        player.LeavingArea = true; await Send("""{"Slots":[-1,-1,-1,-1,-1,-1]}"""); Check(Count() == 3, "nothing is changed while the player leaves"); player.LeavingArea = false;
        await Send("""{"Slots":[2,3,0,-1,-1,-1]}""");
        mod.Dispose(); Check(Count() == 0, "unloading the mod removes them");
        await Send("""{"Slots":[2,3,0,-1,-1,-1]}"""); Check(Count() == 0, "an unloaded mod makes none");
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        return _failed;
    }
}
