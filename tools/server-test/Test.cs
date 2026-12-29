using GameServer.Core.Protocol.Login;
using GameServer.Core.World;
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

public class FakeContext : DispatchProxy
{
    public static ModManifest Manifest = null!;
    public static readonly ModuleLifetime Lifetime = new("vaalforged-pet-shop-test");
    protected override object? Invoke(MethodInfo? m, object?[]? a)
    {
        if (m!.Name == "get_Manifest") return Manifest;
        if (m.Name == "Log") Console.WriteLine("  log: " + a![0]);
        if (m.Name == "get_Lifetime") return Lifetime;
        if (m.Name == "Settings") return CubeTest.Calm(m.ReturnType); // the defaults of the mod's own settings.json, without the Red Skull, which would upset a test in a hundred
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
        // As LocalExile's own start does it: the tables that LECE merged, here from this mod's patch alone (merge-dat-patches). Only the shop needs them.
        if (args.Length > 3 && args[2] == "shop") MergedContentLoader.Load(args[3], Path.Combine(args[1], "..", "data", "schema", "schema.min.json"))!.Apply();
        // The order of LocalExile's own start, as far as the Game module needs it.
        string folder = Path.Combine(Path.GetDirectoryName(args[0])!, "servertest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        GameData.Open(Path.Combine(folder, "world.db"));
        WorldLoader.Load(); GameServer.Modules.Game.GameModule.LoadData();
        // Only active game rules let anything into the world.
        var lifetime = new ModuleLifetime("Game");
        typeof(Game).GetProperty("CombatLifetime", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, lifetime);
        typeof(Game).GetField("CombatLifetime", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, lifetime);
        global::Program.SetGameLogic(new GameServer.Modules.Game.GameLogic(lifetime));
        if (args.Length > 2 && args[2] == "types") // lists object types the server can place, whose name holds one of the words
        {
            foreach (var (type, row) in ObjectTypes.All())
                if (args[3].Split('|').Any(w => type.Contains(w, StringComparison.OrdinalIgnoreCase)) && QuestObjectTypes.Find(type) is { } info && QuestObject.CanSerialize(info.Components, false))
                    Console.WriteLine($"{type} [{string.Join(' ', info.Components)}] size {info.Size} model {info.AnimatedModel ?? info.Model}");
            return 0;
        }
        Saves.Open(Path.Combine(folder, "characters.db")); Environment.CurrentDirectory = folder; // the mod saves in data/mods
        FakeContext.Manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(FakeContext.Manifest, "vaalforged-pet-shop-test");
        var context = DispatchProxy.Create<IModContext, FakeContext>();
        Player Make()
        {
            var player = new Player(new(1, "Hideout", 100, 100, 10, 10, null, []), 1, 1)
            {
                PlayerLife = 100, Instance = new(),
                LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>(["vaalforged-pet-shop-test"])),
                Character = { Name = "PetTester", Account = "PetTester", League = "Standard" },
            };
            global::Program.DriveByServer(player, "PetTester");
            player.Connection.PlayerSent = true;
            return player;
        }
        var player = Make();
        var mod = new PetShopTestMod(); mod.Load(context);
        string part = args.Length > 2 ? args[2] : ""; // "pets" and "hollow" do not depend on each other and may run side by side; without a word all runs
        async Task Send(string json) { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json)).WaitAsync(TimeSpan.FromSeconds(5)); }
        string Now() { lock (player.Pets) return string.Join(' ', player.Pets.OrderBy(p => p.Key).Select(p => $"{p.Key:x}:{p.Value.Side}")); }
        int Count() { lock (player.Pets) return player.Pets.Count; }

        if (part == "cube")
        {
            await CubeTest.Run(player, Make, mod, async (who, type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(who)) await run(who, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "tree")
        {
            await TreeTest.Run(player, Make, mod, async (who, type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(who)) await run(who, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "draws")
        {
            await TreeDrawTest.Run(player, Make, mod, async (who, type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(who)) await run(who, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "shop")
        {
            await ShopTest.Run(player, Make, mod, async (who, type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(who)) await run(who, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(20)); }, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "effects")
        {
            async Task Say(string type, string json) { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }
            await EffectTest.Run(player, Send, Say, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "bride")
        {
            await BrideTest.Run(player, mod, Send, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        if (part == "hollow")
        {
            await HollowTest.Run(player, Make, mod, async (type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);
            mod.Dispose();
            Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
            return _failed;
        }
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Console.WriteLine("  " + Now());
        Check(Count() == 3, "three pets walk after the first message");
        Check(player.Pets.Values.Select(p => p.Side).Order().SequenceEqual([-1, 1, 2]), "each has its own place");
        string before = Now(); await Send("""{"slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Now() == before, "the same choice again changes nothing");
        await Send("""{"Slots":[2,-1,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 2, "an unequipped pet leaves");
        await Send("""{"Slots":[2,3,1,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 2, "a pet without a walking model is skipped");
        await Send("""{"Slots":[2,3,0,12,13,14],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 6, "all three battle pets walk beside three drop pets");
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 3, "back to three");
        foreach (string bad in new[] { "{", "[]", "{}", """{"Slots":[1]}""", """{"Slots":[2,3,0]}""", """{"Slots":["a",1,2,-1,-1,-1]}""", """{"Slots":[1e99,1,2,-1,-1,-1]}""", """{"Slots":null}""", """{"Slots":[2,-1,0,-1,-1,-1]}""", """{"Slots":[2,-1,0,-1,-1,-1],"Levels":[1,1,1,7,1,1],"Points":[0,0,0,0,0,0]}""", """{"Slots":[2,-1,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,11,0,0]}""" }) await Send(bad);
        Check(Count() == 3, "unreadable messages change nothing");
        await Send("""{"Slots":[2,2,2,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 1, "one pet cannot walk three times");
        await Send("""{"Slots":[99,-7,2147483647,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 0, "unknown pets are nothing");
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}""");

        await Send("""{"Slots":[2,3,0,12,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 4, "a battle pet walks beside three drop pets"); Check(player.Pets.Values.Select(p => p.Side).Distinct().Count() == 4, "all four have their own place");
        await Send("""{"Slots":[2,3,0,-1,12,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 4, "a battle pet moved to another slot still walks");
        await Send("""{"Slots":[2,3,0,12,13,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 5, "both battle pets walk beside three drop pets");
        await Send("""{"Slots":[2,3,-1,12,13,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,10,10,0]}"""); Check(Count() == 4, "both battle pets can have their whole path");
        await Send("""{"Slots":[-1,-1,-1,13,-1,-1],"Levels":[1,1,1,6,1,1],"Points":[0,0,0,10,0,0]}"""); Check(Count() == 1, "the lion walks alone, with its whole path allocated");
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 3, "the battle pet leaves alone");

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

        await Effects(player, Send);
        await SealTest.Run(player, Send, async (type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);
        await Plans(player, folder);
        if (part != "pets") await HollowTest.Run(player, Make, mod, async (type, json) => { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }, Check);

        player.LeavingArea = true; await Send("""{"Slots":[-1,-1,-1,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 3, "nothing is changed while the player leaves"); player.LeavingArea = false;
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}""");
        await Drake(Send, 6, 10); mod.Dispose(); Check(Count() == 0, "unloading the mod removes them");
        Check(Game.CharacterPlayerStats(player).GetValueOrDefault(Stat.WitheredEffectPlusPct) == 0 && GameEvents.ExtraSkills(player).Count == 0, "unloading the mod takes the drake's bonuses away");
        await Send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Count() == 0, "an unloaded mod makes none");
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        return _failed;
    }

    static async Task Plans(Player player, string folder)
    {
        const string owner = "vaalforged-pet-shop-test";
        var assembly = typeof(PetShopTestMod).Assembly; const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
        // What is saved.
        async Task Say(string type, string json) { foreach (var (_, run) in GameEvents.Packet(InstanceRulesets.ActionId).Subscribers(player)) await run(player, Packet(json, type: type)).WaitAsync(TimeSpan.FromSeconds(5)); }
        string[] Files() => Directory.Exists(Path.Combine(folder, "data")) ? Directory.GetFiles(Path.Combine(folder, "data"), "*", SearchOption.AllDirectories) : [];
        string Json(string names = "\"Zażółć <&> Ł14\"", string drops = "[2,3,3]", int active = 4, int auto = 11, string display = "true") =>
            $$"""{"Active":{{active}},"Names":[{{names}},{{string.Join(',', Enumerable.Range(2, 11).Select(i => $"\"Plan {i}\""))}}],"Drops":[{{drops}},{{string.Join(',', Enumerable.Repeat("[-1,11,0]", 11))}}],"Auto":[{{auto}},{{string.Join(',', Enumerable.Repeat("-1", 12))}}],"Display":{{display}}}""";
        foreach (string bad in new[] { "{", "[]", "{}", "null", Json(active: 12), Json(active: -1), Json(auto: 12), Json(auto: -2), Json(drops: "[2,3]"), Json(drops: "[2,3,12]"), Json(drops: "[2,3,-2]"), Json(drops: "null"), Json(names: "\"\""), Json(names: "\"fifteen letters\""),
            Json(names: "7"), Json(names: "\"a\\nb\""), Json(names: "\"\\ud800\""), Json(names: "\"a\",\"b\""), Json(display: "1") }) await Say("PetsPlans", bad);
        Check(Files().Length == 0, "unsound plans are not saved");
        await Say("PetsPlans", Json()); string[] files = Files(); Check(files.Length == 1 && files[0].Contains(Path.Combine("data", "mods", owner, "plans")), "sound plans are saved in " + string.Join(' ', files.Select(f => Path.GetRelativePath(folder, f))));
        var file = assembly.GetType("PlanFile")!; var read = file.GetMethod("Read", any)!; var saved = (Vaalytics.Mods.PetShopTest.PetsPlans)read.Invoke(null, [File.ReadAllText(files[0])])!;
        Check(saved.Names[0] == "Zażółć <&> Ł14" && saved.Active == 4 && saved.Auto[0] == 11 && saved.Display && saved.Drops[0].SequenceEqual([2, 3, -1]) && saved.Drops[5].SequenceEqual([-1, 11, 0]), $"and read back whole: {saved.Names[0]}, a pet once: {string.Join(',', saved.Drops[0])}");
        object store = Activator.CreateInstance(file, Path.Combine(folder, "data", "mods", owner), (Action<string>)(l => Console.WriteLine("  log: " + l)))!;
        var load = file.GetMethod("Load")!; var fresh = (Vaalytics.Mods.PetShopTest.PetsPlans)load.Invoke(store, ["a|b|Another"])!;
        Check(fresh.Names[11] == "Plan 12" && fresh.Active == 0 && fresh.Drops[0].SequenceEqual([2, 3, 0]), "another character starts with new plans"); 
        File.WriteAllText(files[0], "{ half"); await Say("PetsAsk", "{}"); Check(true, "a broken file and the client's question are survived"); await Say("PetsPlans", Json());

        // What switches them.
        var seen = new List<string>(); var kind = assembly.GetType("MechanicWatch")!; Type trigger = typeof(Vaalytics.Mods.PetShopTest.Trigger);
        object Watch() => Activator.CreateInstance(kind, (Action<Player, Vaalytics.Mods.PetShopTest.Trigger>)((_, t) => seen.Add(t.ToString())), (Action<string>)(l => { Console.WriteLine("  log: " + l); _failed++; }))!;
        object watch = Watch(); var tick = kind.GetMethod("Tick")!; var press = kind.GetMethod("OnUseOnObject")!; var lockstep = kind.GetMethod("OnLockstepUseOnObject")!; var area = kind.GetMethod("OfArea")!;
        string Of(string id) => area.Invoke(null, [id])?.ToString() ?? "-";
        string areas = string.Join(' ', new[] { "MapWorldsStrand", "1_1_town", "1_1_2", "HeistHub", "HeistHubEndless", "HeistMines3", "Delve_Hub", "Delve_Main", "HideoutBackstreet" }.Select(Of)); Check(areas == "Map - - - - Heist - Delve -", "areas: " + areas);
        double time = Game.AreaTime(player); player.Walk.Teleport(2000, 2000, time);
        void Stand(int x, int y) => player.Walk.Teleport(x, y, Game.AreaTime(player));
        string Ticks(int n = 12) { seen.Clear(); for (int i = 0; i < n; i++) tick.Invoke(watch, [player, 0.25]); return string.Join(' ', seen); }
        uint next = 0x6000000;
        uint Put(string type, int x, int y)
        {
            var (found, row) = ObjectTypes.All().FirstOrDefault(t => t.Type == type); uint id = next++; var parts = found is null ? null : ObjectTypes.Components(row); var states = found is null ? null : ObjectTypes.StateMachine(row, ObjectTypes.SharedStates());
            if (found is null && !ClientTables.TableOrEmpty("Chests").Any(c => c.Text("Id") == type)) throw new Exception("the client has no " + type);
            byte[] blob;
            if (parts is not null && QuestObject.CanSerialize(parts, states is not null)) blob = new QuestObject(x, y, parts) { StateMachine = states }.Blob();
            else { blob = new byte[40]; blob[0] = 2; BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(2), x); BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(6), y); } // Positioned first, as every module writes it
            player.Area.Objects.RecordDirect(id, InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(type), blob), AreaDelta.Kind.Create, player); return id;
        }
        bool Press(uint id) => ((Task<bool>)press.Invoke(watch, [player, new LoginWriter().U16(InstanceTransfer.UseSkillOnObjectId).U32(id).U16(0x266).U16(1).U16(0x408).ToArray()])!).Result;
        bool Hold(uint id) => ((Task<bool>)lockstep.Invoke(watch, [player, new LoginWriter().U16(InstanceProtocol.LockstepUseOnObjectId).U32(id).U16(0x266).U16(0).U8(0).ToArray()])!).Result;
        const string leagues = "Metadata/Terrain/Leagues/", misc = "Metadata/MiscellaneousObjects/"; int at = 2100;
        foreach (var (type, what) in new[] { (leagues + "Ritual/RitualRuneInteractable", "Ritual"), (leagues + "Incursion/Objects/IncursionPortal1", "Incursion"), (misc + "Expedition/ExpeditionDetonator", "Expedition"), (misc + "Monolith", "Essence"),
            ("Metadata/Chests/StrongBoxes/Arcanist", "Strongbox"), ("Metadata/Chests/StrongBoxes/StrongboxScarab", "Strongbox"), ("Metadata/Chests/StrongBoxes/StrongboxJewels", "Strongbox") })
        {
            uint id = Put(type, at, 2000); Stand(at - 100, 2000); string idle = Ticks(); bool taken = at % 200 == 0 ? Press(id) : Hold(id); string walking = Ticks(); Stand(at - 10, 2000); string there = Ticks(); Press(id); string again = Ticks();
            Check(idle == "" && !taken && walking == "" && there == what && again == "", $"{type}: near without a click [{idle}], on the way [{walking}], there [{there}], again [{again}]"); at += 300;
        }
        { uint id = Put(misc + "Monolith", at, 2000), gate = Put("Metadata/Chests/StrongBoxes/ChemistGrainGate", at + 40, 2000), other = Put("Metadata/MiscellaneousObjects/Stash", at + 50, 2000); Stand(at - 100, 2000); Press(id); Press(other); Stand(at + 30, 2000); Check(Ticks() == "", "a click elsewhere ends the walk"); Press(gate); Press(other); Press(0x7777777); Check(Ticks() == "", "gates, stashes and unknown objects are nothing"); at += 400; }
        foreach (var (type, what, near, far) in new[] { (misc + "Brequel/BrequelInitiator", "Breach", 14, 17), (misc + "Affliction/AfflictionInitiator", "Delirium", 11, 14) })
        {
            Put(type, at, 2000); Put(type, at + 60, 2000); Stand(at - far, 2000); string away = Ticks(); Stand(at - near, 2000); string there = Ticks(), again = Ticks(); Stand(at + 60, 2000 + near); string second = Ticks();
            Check(away == "" && there == what && again == "" && second == what, $"{what}: at {far} cells [{away}], at {near} [{there}], again [{again}], the next one [{second}]"); at += 300;
        }
        for (int i = 0; i < 14; i++) Put(misc + "Abyss/AbyssCrack", at + 12 * i, 2000); Put(misc + "Abyss/AbyssCrack", at + 600, 2000);
        Stand(at, 2025); string off = Ticks(); Stand(at, 2015); string abyss = Ticks(); Put(misc + "Abyss/AbyssCrack", at + 12 * 14, 2000); string along = ""; for (int i = 0; i < 16; i++) { Stand(at + 12 * i, 2002); along += Ticks(); } Stand(at + 600, 2000); string nextOne = Ticks();
        Check(off == "" && abyss == "Abyss" && along == "" && nextOne == "Abyss", $"Abyss: beside [{off}], reached [{abyss}], along its cracks [{along}], another one [{nextOne}]"); at += 900;
        uint tank = Put(misc + "Harvest/Extractor", at, 2000); Put(misc + "Harvest/Irrigator", at + 70, 2000); Put(misc + "Harvest/Irrigator", at + 220, 2000); Stand(at - 80, 2000); string gateway = Ticks(); Stand(at - 50, 2000); string grove = Ticks(); Stand(at + 220, 2000); string rest = Ticks();
        Check(gateway == "" && grove == "Harvest" && rest == "", $"Harvest: at the gate [{gateway}], at the first plot [{grove}], at the others [{rest}]");
        string Trial(int stage) => $$$"""{"Owner":"x","Run":{"Version":1,"Seed":5,"Stage":{{{stage}}}},"Preview":{}}"""; string stages = "";
        foreach (int stage in new[] { 0, 1, 2, 3, 4, 1, 3 }) { player.Instance.ContentState["Ultimatum/Trial"] = Trial(stage); stages += $"{stage}:{Ticks()} "; } Check(stages == "0: 1: 2:Ultimatum 3: 4: 1: 3: ", "Ultimatum by stage: " + stages);
        var run = Type.GetType("UltimatumRun, Ultimatum") ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UltimatumRun")).FirstOrDefault(t => t is not null); Console.WriteLine(run is null ? "  (the Ultimatum module is not loaded here; its stages are read from its source)" : "  " + string.Join(' ', Enum.GetNames(run.GetNestedType("Stage")!)));
        player.LeavingArea = true; uint last = Put(misc + "Monolith", at + 230, 2000); Press(last); Check(Ticks() == "", "nothing while the player leaves"); player.LeavingArea = false; player.Walk.Teleport(100, 100, Game.AreaTime(player));
    }

    static Task Drake(Func<string, Task> send, int level, int points) => send($$"""{"Slots":[2,3,0,-1,12,-1],"Levels":[1,1,1,1,{{level}},1],"Points":[0,0,0,0,{{points}},0]}""");

    static async Task Effects(Player player, Func<string, Task> send)
    {
        int S(uint stat) => Game.CharacterPlayerStats(player).GetValueOrDefault(stat);
        int[] Now() => [S(Stat.ChaosDamagePlusPct), S(Stat.BaseChaosDamageResistancePct), S(Stat.ChaosDamageOverTimePlusPct), S(Stat.WitheredOnHitFor2SecondsPctChance), S(Stat.SkillEffectDurationPlusPct),
            S(Stat.BaseLifeLeechFromChaosDamagePermyriad), S(Stat.MaximumLifePlusPct), S(Stat.WitheredEffectPlusPct), S(Stat.ReduceEnemyChaosResistancePct)];
        await send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}""");
        int[] none = Now(); uint life = player.Pools.Life;
        async Task Is(int level, int points, int[] want)
        {
            await Drake(send, level, points); int[] got = [.. Now().Zip(none, (a, b) => a - b)];
            Check(got.SequenceEqual(want), $"level {level}, {points} passives: {string.Join(' ', got)}");
        }
        await Is(1, 0, [0, 0, 0, 0, 0, 0, 0, 0, 0]);
        await Is(6, 3, [22, 8, 0, 0, 0, 0, 0, 0, 0]);
        await Is(1, 9, [22, 16, 16, 8, 10, 30, 5, 0, 0]);
        Check(player.Pools.Life > life, $"5% more life from the passives: {life} -> {player.Pools.Life}");
        await Is(1, 10, [22, 16, 16, 8, 10, 30, 5, 0, 0]);
        await Is(2, 10, [22, 16, 16, 8, 10, 30, 5, 5, 0]);
        await Is(4, 10, [22, 16, 16, 8, 10, 30, 5, 5, 5]);
        await Is(6, 10, [22, 16, 16, 8, 10, 30, 5, 10, 5]);

        // The more Chaos Damage of a skill's own stats.
        int row = Game.SkillsFor(player).EffectRow("Fireball"), minion = Game.SkillsFor(player).EffectRow("RaiseZombie");
        int More(int effect, int had)
        {
            var own = new Dictionary<uint, int>(); if (had != 0) own[Stat.SupportVoidManipulationChaosDamagePlusPctFinal] = had;
            foreach (var (_, run) in GameHooks.SkillStats.Subscribers(player)) run(player, 0x200, effect, 20, 0, null!, null!, own);
            return own.GetValueOrDefault(Stat.SupportVoidManipulationChaosDamagePlusPctFinal);
        }
        Check(row >= 0 && minion >= 0 && More(row, 0) == 38 && More(row, 39) == 91 && More(minion, 0) == 0, $"level 6: {More(row, 0)}% more Chaos Damage, {More(row, 39)}% with Void Manipulation, minions {More(minion, 0)}");
        await Drake(send, 3, 10); Check(More(row, 0) == 25, "level 3: 25% more"); await Drake(send, 2, 10); Check(More(row, 0) == 0, "level 2: none"); await Drake(send, 6, 9); Check(More(row, 0) == 0, "without the main buff: none");

        // Withered.
        var ticks = GameEvents.AreaTickWork(player).Where(w => w.Owner == "vaalforged-pet-shop-test").Select(w => w.Run).ToArray();
        async Task tick(Player p, double seconds) { foreach (var run in ticks) await run(p, seconds); }
        SpawnedMonster Monster(uint id, int x) { var m = new SpawnedMonster("zombie@1", new PlayerWalk(x, 100, 1), 40, 10, 500) { ObjectId = id, Hostile = true }; player.Area.Monsters[id] = m; return m; }
        async Task<int> After(SpawnedMonster m) { await tick(player, 1); return m.Withered.Count; }
        var a = Monster(0x5000001, 105); double t = Game.AreaTime(player);
        void Hit(SpawnedMonster m, double seconds, uint? source) => Game.ApplyWitherStacksLocked(m, 1, seconds, Game.CharacterPlayerStats(player).GetValueOrDefault, Game.AreaTime(player), source);
        await Drake(send, 1, 9); Hit(a, 2, player.Id); Check(await After(a) == 1, "without the main buff a hit gives one stack");
        await Drake(send, 1, 10); Check(await After(a) == 15, "with it 15 stacks, the limit"); // the stack from before counts as the first
        Check(a.Withered.All(s => s.Source == player.Id && s.Pct == 6), $"each {a.Withered[0].Pct}% and the player's own");
        double end = a.Withered.Max(s => s.Until); Hit(a, 5, player.Id); await After(a);
        Check(a.Withered.Count == 15 && a.Withered.All(s => s.Until > end + 1), "the next hit renews all of them");
        var stacks = a.Withered.ToArray(); for (int i = 0; i < a.Withered.Count; i++) a.Withered[i] = a.Withered[i] with { Until = a.Withered[i].Until + 3 };
        var b = Monster(0x5000002, 110); Hit(b, 3, 0x77u); Check(await After(b) == 1, "another's Withered gets no stacks");
        Hit(b, 2, player.Id); Check(await After(b) == 15 && b.Withered.Count(s => s.Source == 0x77u) == 1, "the other's longer stack stays among the 15");
        await Drake(send, 6, 10); var c = Monster(0x5000003, 115); Hit(c, 2, player.Id); Check(await After(c) == 20 && Math.Abs(c.Withered[0].Pct - 6.6) < 1e-9, $"level 6: {c.Withered.Count} stacks of {c.Withered[0].Pct}%");
        Hit(c, 4, player.Id); Check(await After(c) == 20 && Math.Abs(Game.WitheredTaken(c, Game.AreaTime(player)) - 132) < 1e-6, $"{Game.WitheredTaken(c, Game.AreaTime(player))}% increased Chaos Damage taken in all");
        var d = Monster(0x5000004, 120); Hit(d, 5, player.Id); for (int i = 0; i < 6; i++) d.Withered.Add(d.Withered[0]); await After(d);

        // Told apart from stacks that only last longer.
        var inflicted = typeof(PetShopTestMod).Assembly.GetType("Vaalytics.Mods.PetShopTest.DrakeEffects")!.GetMethod("Inflicted", BindingFlags.NonPublic | BindingFlags.Static)!;
        bool New(double[] was, double[] now) => (bool)inflicted.Invoke(null, [was, now])!;
        Check(New([], [5]) && New([5], [5, 6]) && New([5, 5, 5], [5, 5, 7]) && !New([5, 5, 6], [5, 6]) && !New([5, 5, 6], [8, 8, 9]) && !New([5, 5], [5, 5]) && !New([5, 6], [6]), "new, renewed, ended and prolonged stacks are told apart");

        // Despair.
        var skills = GameEvents.ExtraSkills(player); Check(skills.Count == 1, "level 6 grants one skill"); ushort id = skills[0].Id;
        Check(skills[0].EffectsPerLevelRow == 53319, $"Despair at level 21 (row {skills[0].EffectsPerLevelRow}), id 0x{id:x}");
        ushort[] Bar() { var ids = new ushort[InstanceProtocol.SkillBarSlots]; ids[0] = 1; ids[3] = 9; foreach (var (_, run) in GameEvents.SkillBarBuilding.Subscribers(player)) run(player, ids); return ids; }
        Check(Array.IndexOf(Bar(), id) == 4, "it takes the first free slot");
        async Task<bool> Raw(ushort op, byte[] m) { bool taken = false; foreach (var (_, run) in GameEvents.Packet(op).Subscribers(player)) taken |= await run(player, m).WaitAsync(TimeSpan.FromSeconds(5)); return taken; }
        byte[] Bind(byte slot, ushort skill) => [(byte)(InstanceProtocol.BindSkillId >> 8), (byte)InstanceProtocol.BindSkillId, slot, (byte)(skill >> 8), (byte)skill];
        Check(await Raw(InstanceProtocol.BindSkillId, Bind(7, id)) && Array.IndexOf(Bar(), id) == 7, "it stays where the player puts it");
        Check(!await Raw(InstanceProtocol.BindSkillId, Bind(7, 0x155)) && Array.IndexOf(Bar(), id) == 4, "another skill can take its slot");
        byte[] Use(ushort skill, int x, int y) => new LoginWriter().U16(InstanceProtocol.UseSkillAtLocationId).U32((uint)x).U32((uint)y).U16(skill).U16(5).U16(0).ToArray();
        Check(!await Raw(InstanceProtocol.UseSkillAtLocationId, Use(0x101, 105, 100)), "other skills are left to the game");
        player.PlayerMana = 40; Check(await Raw(InstanceProtocol.UseSkillAtLocationId, Use(id, 105, 100)), "its use is taken");
        await Task.Delay(1200); Console.WriteLine($"  town {Game.InTown(player)}, mana {player.PlayerMana}, curses {a.HasCurses} {b.HasCurses} {c.HasCurses}, chaos resistance curse radius {Game.CurseRadius(player, id, false, new Game.SupportedGem(Game.SkillsFor(player).EffectRow("Despair"), 21, 0, [], new Dictionary<uint, int>(), Granted: true))}");
        Check(player.PlayerMana == 6 && a.HasCurses && c.HasCurses, "34 mana paid and the monsters in the area cursed");
        var e = Monster(0x5000005, 105); await Raw(InstanceProtocol.UseSkillAtLocationId, Use(id, 105, 100)); await Task.Delay(900); Check(player.PlayerMana == 6 && !e.HasCurses, "without the mana nothing happens");
        byte[] On(uint target, ushort skill) => new LoginWriter().U16(InstanceProtocol.LockstepUseOnObjectId).U32(target).U16(skill).U16(0).U8(0).ToArray();
        Check(await Raw(InstanceProtocol.LockstepUseOnObjectId, On(0x5000001, id)) && player.LockstepUse is null && !await Raw(InstanceProtocol.LockstepUseOnObjectId, On(0x5000001, 0x101)), "a press on a monster is taken, of other skills it is not");
        await Drake(send, 5, 10); Check(GameEvents.ExtraSkills(player).Count == 0 && Array.IndexOf(Bar(), id) < 0, "level 5 has no Despair");
        player.PlayerMana = 40; await Raw(InstanceProtocol.UseSkillAtLocationId, Use(id, 105, 100)); await Task.Delay(900); Check(player.PlayerMana == 40 && !e.HasCurses, "and cannot use it");
        foreach (uint m in new uint[] { 0x5000001, 0x5000002, 0x5000003, 0x5000004, 0x5000005 }) player.Area.Monsters.Remove(m);
        await send("""{"Slots":[2,3,0,12,-1,-1],"Levels":[1,1,1,6,1,1],"Points":[0,0,0,10,0,0]}"""); Check(S(Stat.WitheredEffectPlusPct) == 10, "any battle slot will do");
        await send("""{"Slots":[12,3,0,-1,-1,-1],"Levels":[6,1,1,1,1,1],"Points":[10,0,0,0,0,0]}"""); Check(Now().SequenceEqual(none), "a drop slot will not"); 
        await send("""{"Slots":[2,3,0,-1,-1,-1],"Levels":[1,1,1,1,1,1],"Points":[0,0,0,0,0,0]}"""); Check(Now().SequenceEqual(none) && player.Pools.Life == life, "without the drake everything is as before");
    }
}
