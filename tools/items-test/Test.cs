using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryItems;

public class FakeContext : DispatchProxy
{
    public static ModManifest Manifest = null!;
    public static readonly ModuleLifetime Lifetime = new(ItemsTest.Id);
    protected override object? Invoke(MethodInfo? m, object?[]? a) => m!.Name switch
    {
        "get_Manifest" => Manifest, "get_Lifetime" => Lifetime, "Settings" => new ReliquaryItemsMod.Choices(true),
        "Log" => Say(a![0]), _ => null,
    };
    static object? Say(object? line) { Console.WriteLine("  log: " + line); return null; }
}

/// <summary>The league items on LocalExile's own code, without the game: what each Face changes is read where the server uses it.</summary>
public static partial class ItemsTest
{
    public const string Id = "vaalforged-reliquary-items";
    static int _failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _failed++; }

    public static async Task<int> Main(string[] args)
    {
        Environment.SetEnvironmentVariable("Game_CLIENT_DB", args[0]);
        Environment.SetEnvironmentVariable("Game_SQL_DIR", args[1]);
        Environment.SetEnvironmentVariable("Game_START_ITEMS", "0");
        ClientTables.LoadAll();
        MergedContentLoader.Load(args[2], Path.Combine(args[1], "..", "data", "schema", "schema.min.json"))!.Apply(); // as LocalExile's own start does it
        string folder = Path.Combine(Path.GetDirectoryName(args[0])!, "run-" + (args.Length > 3 ? args[3] : "run")); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        GameData.Open(Path.Combine(folder, "world.db"));
        WorldLoader.Load(); GameServer.Modules.Game.GameModule.LoadData();
        var lifetime = new ModuleLifetime("Game");
        const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        typeof(Game).GetProperty("CombatLifetime", any)?.SetValue(null, lifetime); typeof(Game).GetField("CombatLifetime", any)?.SetValue(null, lifetime);
        global::Program.SetGameLogic(new GameServer.Modules.Game.GameLogic(lifetime));
        Saves.Open(Path.Combine(folder, "characters.db")); Environment.CurrentDirectory = folder;
        FakeContext.Manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(FakeContext.Manifest, Id);
        var player = new Player(new(1, "Hideout", 100, 100, 10, 10, null, []), 1, 1)
        {
            PlayerLife = 100, Instance = new(),
            LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>([Id])),
            Character = { Name = "BeltTester", Account = "BeltTester", League = "Standard" },
        };
        global::Program.DriveByServer(player, "BeltTester");
        player.Connection.PlayerSent = true;
        var mod = new ReliquaryItemsMod(); mod.Load(DispatchProxy.Create<IModContext, FakeContext>());
        string part = args.Length > 3 ? args[3] : "run"; try { if (part == "run") await Run(player, mod); else OneThread.Run(() => Builds(player, mod, part)); }
        catch (Exception ex) { Check(false, ex.ToString()); }
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        return _failed;
    }

    static async Task Run(Player player, ReliquaryItemsMod mod)
    {
        // The wheel alone.
        var draws = new Random(7); int[] many = new int[4], drawn = new int[ItemRows.FaceCount]; int hollow = 0, best = 0, wrong = 0; const int belts = 400_000;
        for (int i = 0; i < belts; i++)
        {
            int[] f = Girdle.Draw(draws); foreach (int x in f) drawn[x]++; many[f.Length]++;
            if (f.Distinct().Count() != f.Length) wrong++; bool h = f.Any(x => ItemRows.Faces[x].Rarity == "Hollow"); if (h) hollow++; if (h && f.Length == 3) best++;
        }
        double Per(int n) => 100d * n / belts;
        Console.WriteLine($"  belts: one Face {Per(many[1]):0.0}%, two {Per(many[2]):0.0}%, three {Per(many[3]):0.00}%; a Hollow {Per(hollow):0.00}%, three with a Hollow 1 in {belts / Math.Max(1, best)}; most common Face {Per(drawn.Max()):0.0}%, rarest {Per(drawn.Skip(ItemRows.OldFaces).Min()):0.00}%");
        Check(wrong == 0 && many[0] == 0 && Math.Abs(Per(many[1]) - 85) < 0.5 && Math.Abs(Per(many[2]) - 13) < 0.5 && Math.Abs(Per(many[3]) - 2) < 0.2 && Math.Abs(Per(hollow) - 1) < 0.35 && drawn.Take(ItemRows.OldFaces).All(n => n == 0) && drawn.Skip(ItemRows.OldFaces).All(n => n > 0), "85% have one Face, 13% two, 2% three, never the same twice, every Face of the builds can come and no older one, a Hollow on one of a hundred");
        Check(ItemRows.Faces.Length == 66 && ItemRows.Faces.Skip(30).GroupBy(f => f.Rarity).All(g => g.Count() == 9) && ItemRows.Faces.Take(30).GroupBy(f => f.Rarity).Select(g => $"{g.Key} {g.Count()}").SequenceEqual(["Faint 12", "Bright 9", "Radiant 6", "Hollow 3"]), "the 30 Faces of older belts and 36 of the builds");

        // The item.
        var catalog = Game.ItemsFor(player); var mods = catalog.Mods; var items = Game.ItemsOf(player);
        Item belt = Girdle.Make(player, new Random(1), 3)!; Item one = Girdle.Make(player, new Random(1), 1)!;
        Check(belt is { Rarity: ItemRarity.Unique, Identified: false, VisualIdentity: ItemRows.VisualHash } && belt.NameWords.SequenceEqual([ItemCatalog.ComputeHash32(ItemRows.Name)]), "the server makes the belt unidentified, with its own name and picture");
        Check(belt.Mods.Select(m => mods.ByHash(m.Hash)?.Id).SequenceEqual([ItemRows.Implicit, .. ItemRows.Lines.Take(6).Select(l => l.Id)]) && one.Mods.Count == 5, "its modifiers: " + string.Join(", ", belt.Mods.Select(m => mods.ByHash(m.Hash)?.Id)));
        var type = catalog.ById(ItemRows.Base)!; var heavy = catalog.ById("Metadata/Items/Belts/Belt4")!;
        Check(type.Supported && type.Class == heavy.Class && type.ClassRow == heavy.ClassRow && type.Width == heavy.Width && type.Height == heavy.Height && type.GroundSize == heavy.GroundSize && type.ModDomain == heavy.ModDomain
            && (type.CanBeFractured, type.CanHaveVeiledMods, type.CanBeMirrored, type.CanBeCorrupted) == (heavy.CanBeFractured, heavy.CanHaveVeiledMods, heavy.CanBeMirrored, heavy.CanBeCorrupted), "its base is as the Heavy Belt");
        Check(type.Components.Order().SequenceEqual(heavy.Components.Order()), $"with the same components ({string.Join(' ', type.Components)} / {string.Join(' ', heavy.Components)})");
        Check(type.Tags.SetEquals(heavy.Tags), $"and the same tags ({string.Join(' ', type.Tags)} / {string.Join(' ', heavy.Tags)})");
        Console.WriteLine($"  requires level {ItemModStats.LevelRequirement(belt, type.DropLevel, mods)}");
        string Text(Item i) => System.Text.Json.JsonSerializer.Serialize(CharacterSaves.ToSaved(i, mods));
        Check(Text(CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(Text(belt))!, catalog)!) == Text(belt), "it is saved and read back the same");

        Check(Enumerable.Range(0, 300).Select(n => string.Join(',', Girdle.FacesOf(Girdle.Make(player, new Random(n))!))).Distinct().Count() > 30, "belts have different Faces");
        // Identified as the server does it: the same modifiers, now shown. Then a Divine Orb.
        Item shown = belt with { Identified = true }; Check(shown.Mods.SequenceEqual(belt.Mods) && Girdle.FacesOf(shown).Distinct().Count() == 3, "identified, it has its Faces: " + string.Join(", ", Girdle.FacesOf(shown).Select(f => ItemRows.Faces[f].Name)));
        Item other = shown with { Mods = [.. shown.Mods.Select((m, i) => i < 4 ? m : m with { Values = [m.Values[0] % 60 + 1] })] };
        Check(!Girdle.FacesOf(other).SequenceEqual(Girdle.FacesOf(shown)) && Girdle.FacesOf(GameEvents.ResolveCurrencyCrafted(player, shown, other, ItemCatalog.ComputeHash32("Metadata/Items/Currency/CurrencyModValues"), new Random(1), null)).SequenceEqual(Girdle.FacesOf(shown)), "a Divine Orb leaves its Faces");

        // The rows of the client, as LECE merged them.
        var buffs = ClientTables.Table("BuffDefinitions"); var visuals = ClientTables.Table("BuffVisuals");
        Check(ItemRows.Faces.All(f => buffs.First("Id", f.Buff) is { } b && b.Text("Name") == f.Name && visuals.Row((int)b.Long("BuffVisualsKey"))?.Text("BuffDDSFile")?.EndsWith($"/{f.Key}.dds") == true), "all 66 buffs are in the merged tables, each with its icon");
        Check(ItemRows.Lines.All(l => ClientTables.Table("Mods").First("Id", l.Id)?.Int("HASH16") == mods.ById(l.Id)?.Hash) && ItemRows.Lines.Select(l => mods.ById(l.Id)!.Hash).Distinct().Count() == ItemRows.Lines.Length, "and the modifiers, with the server's hashes; moved by another mod: " + string.Join(", ", ItemRows.Lines.Where(l => mods.ById(l.Id)?.Hash != l.Hash).Select(l => l.Id)));

        ushort quote = (ushort)typeof(Item).GetMethod("LookupUniqueFlavourTextHash", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [belt.VisualIdentity])!;
        var flavour = Enumerable.Range(0, ClientTables.Table("FlavourText").Count).Select(i => ClientTables.Table("FlavourText").Row(i)!.Value).Where(r => (ushort)r.Long("__col1") == quote).ToArray();
        Check(quote != 0 && flavour is [var line] && line.Text("Text")!.StartsWith("It does not choose."), "the server sends the hash of its flavour text, and only that row has it");
        Check(ClientTables.Table("Words").First("Text", ItemRows.Name) is not null && ClientTables.Table("BaseItemTypes").First("Id", ItemRows.Base) is { } b2 && b2.Text("Name") == "Heavy Belt", "its name and base are in the client's tables");

        // Worn.
        int S(uint stat) => Game.CharacterPlayerStats(player).GetValueOrDefault(stat);
        async Task Look(double seconds) { await mod.Faces.Tick(player, seconds); player.Pools = Game.PoolsFor(player, player.Pools.Level); await Game.SendTimedBuffs(player); } // the second is a step of every frame of the server
        ushort hideout = player.Layout.Hash; long id = 0;
        void Refresh() { Game.MarkPlayerStats(player, PlayerStatStep.Sources); player.Pools = Game.PoolsFor(player, player.Pools.Level); }
        player.Pools = Game.PoolsFor(player, 90); player.PlayerLife = (uint)player.Pools.Life;
        await Look(1); Check(!EightFaces.Worn(player) && mod.Faces.Looking(player) is null, "without the belt nothing happens");
        int life = (int)player.Pools.Life, fire = S(Stat.BaseFireDamageResistancePct) + S(Stat.BaseResistAllElementsPct);
        Saves.Atomically(() => id = items.Put(PlayerInventories.Belt, new InventoryItem(0, 0, 0, belt)).Id); Refresh();
        Check(EightFaces.Worn(player), "worn, the server knows it by its line"); 
        int rolledLife = belt.Mods.First(m => mods.ByHash(m.Hash)!.Id == ItemRows.Lines[0].Id).Values[0], rolledResist = belt.Mods.First(m => mods.ByHash(m.Hash)!.Id == ItemRows.Lines[1].Id).Values[0]; Check(S(Stat.BaseFireDamageResistancePct) + S(Stat.BaseResistAllElementsPct) - fire == rolledResist, $"{rolledResist}% to all Elemental Resistances"); Console.WriteLine($"  life {life} -> {(int)player.Pools.Life} ({rolledLife} and the Strength of the implicit)");
        Check((int)player.Pools.Life - life >= rolledLife + 25 / 2, "its maximum Life and the implicit's Strength");

        // Every Face, measured with the functions the server's combat uses.
        Func<uint, int> get = k => Game.CharacterPlayerStats(player).GetValueOrDefault(k);
        double Hit() => PlayerHit(get); double Dot() => DamageStats.SkillDotMore(DamageType.Fire, get); double Taken() => IncomingResourceDefences.FinalTakenFactor(get); double Action() => player.ElementalAilments.TotalActionFactor(Game.AreaTime(player), get(Stat.ActionSpeedMinusPct));
        double Regen() { Game.MarkPlayerStats(player, PlayerStatStep.Sources); Game.CharacterPlayerStatsCore(player, out double perSecond); return perSecond / player.Pools.Life * 100; }
        bool Explodes() => (bool)typeof(Game).GetMethod("MayExplodeOnKill", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [player, null, null, null, null])!;
        string Active() => string.Join('+', ItemRows.Faces.Where(f => Row(f.Buff) is { } r && Shown(player, r)).Select(f => f.Key));
        async Task Turn(params int[] faces) { mod.Faces.Want(player, faces); await Look(0.2); }
        bool Near(double x, double y, double by = 0.01) => Math.Abs(x - y) <= by;
        // Every measure in one line, so that a Face is seen to change its own and no other.
        Dictionary<string, double> Measure()
        {
            var roll = HitRollModifiers.From(get); var p = player.Pools; double full = 0; var dice = new Random(11);
            var method = typeof(HitRollModifiers).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).First(m => m.Name == "RollBeforeCritical" && m.GetParameters().Length == 3);
            for (int i = 0; i < 4000; i++) full += ((DamagePacket)method.Invoke(roll, [DamagePacket.Of(DamageType.Fire, 100, 100), dice, 0L])!).AverageTotal;
            return new()
            {
                ["damage"] = PlayerHitDamage.Resolve(DamagePacket.Of(DamageType.Fire, 100, 100), k => k == Stat.DamagePlusPct || k == Stat.WeaponTreeDamagePlusPctFinalInMainHand ? get(k) : 0, new DamageConversion(), spell: true).AverageTotal / 100,
                ["rolls"] = Math.Round(full / 4000 / 100, 1), ["attack speed"] = p.AttackSpeedPct, ["cast speed"] = get(Stat.AttackAndCastSpeedPlusPct), ["movement"] = p.MovementVelocityPct,
                ["physical"] = DamageModel.MitigatePhysical(1000, 0, get(Stat.BaseAdditionalPhysicalDamageReductionPct)), ["rarity"] = Rarity(player), ["crit chance"] = p.CriticalStrikeChancePct, ["multiplier"] = p.CriticalStrikeMultiplier,
                ["area"] = SkillArea.Increased(k => k == SkillArea.BaseIncreased ? 0 : get(k), true), ["stun"] = PlayerHitRecovery.Chance(1_000_000, 1000, get), ["cooldown"] = get(Stat.BaseCooldownSpeedPlusPct), ["leech"] = Leech(get), ["cull"] = Game.Cull.Of(Game.CharacterPlayerStats(player), null, false, true).Threshold,
                ["penetration"] = Penetration.Of(Game.CharacterPlayerStats(player), global::Program.Stats, false, null) is var pen ? Math.Min(pen.Fire, Math.Min(pen.Cold, pen.Lightning)) : 0, ["taken"] = Taken(), ["action"] = Action(), ["regen"] = Math.Round(Regen(), 1), ["explodes"] = Explodes() ? 1 : 0, ["always crits"] = get(Stat.AlwaysCrit),
            };
        }
        await Turn(FaceId.Wanderer); var none = Measure(); Check(Active() == "Wanderer", "only its icon"); // which has no stats
        Console.WriteLine("  without a Face: " + string.Join(", ", none.Select(m => $"{m.Key} {m.Value:0.##}")));
        async Task Face(int face, params (string What, double Value)[] expected)
        {
            await Turn(face); var now = Measure(); var changed = now.Where(m => !Near(m.Value, none[m.Key], m.Key == "regen" ? 0.2 : 0.004)).Select(m => $"{m.Key} {none[m.Key]:0.##} -> {m.Value:0.##}");
            Check(Active() == ItemRows.Faces[face].Key && now.All(m => Near(m.Value, expected.FirstOrDefault(e => e.What == m.Key) is { What: not null } e ? e.Value : none[m.Key], m.Key == "regen" ? 0.3 : 0.06)), $"{ItemRows.Faces[face].Name} ({ItemRows.Faces[face].Text}): {string.Join(", ", changed)}");
        }
        await Face(FaceId.Malice, ("damage", none["damage"] + 0.4));
        await Face(FaceId.Fervour, ("cast speed", 15), ("attack speed", Math.Floor((100 + none["attack speed"]) * 1.15 - 100)));
        await Face(FaceId.Road, ("movement", none["movement"] + 20));
        await Face(FaceId.Iron, ("physical", 900));
        await Face(FaceId.Fortune, ("rarity", none["rarity"] + 30));
        await Face(FaceId.Needles, ("crit chance", none["crit chance"] + 60));
        await Face(FaceId.Cruelty, ("multiplier", none["multiplier"] + 30));
        await Face(FaceId.Reach, ("area", none["area"] + 20));
        await Face(FaceId.Resolve, ("stun", 0));
        await Face(FaceId.Hours, ("cooldown", 25));
        await Face(FaceId.Slaughter, ("rolls", 1.3));
        await Face(FaceId.Haste, ("action", 1.3));
        await Face(FaceId.Blood, ("regen", none["regen"] + 10));
        await Face(FaceId.Thirst, ("leech", none["leech"] + 200));
        await Face(FaceId.Scythe, ("cull", 10));
        await Face(FaceId.Unmaking, ("penetration", 20));
        await Face(FaceId.Ruin, ("damage", none["damage"] * 1.6));
        await Face(FaceId.Stone, ("taken", 0.6));
        await Face(FaceId.Embers, ("explodes", 1));
        await Face(FaceId.Annihilation, ("always crits", 1), ("rolls", 2));

        // Our own rules, through the server's events, as its combat calls them.
        var wolf = new SpawnedMonster("zombie@1", new PlayerWalk(100, 100, 1), 40, 10, 500) { ObjectId = 42 }; var bear = new SpawnedMonster("zombie@1", new PlayerWalk(120, 100, 1), 40, 10, 500) { ObjectId = 43 };
        var rolled = DamagePacket.Of(DamageType.Fire, 1000, 1000); var stats = Game.CharacterPlayerStats(player);
        double Out(SpawnedMonster? at = null) => GameEvents.WithOutgoingDamage(player, stats, at ?? wolf, rolled).AverageTotal / 1000;
        int In(int damage) => GameEvents.AdjustIncomingDamage(player, damage);
        void Dealt(int damage) { var h = new MonsterHitDealt(player, 42, wolf, damage, damage, 0, 0, damage, 0, 0, 0, false, true, false, false, 1); GameEvents.RunMonsterHitDealt(in h); }
        Task Kill() => GameEvents.RunMonsterKilled(new(player, new("zombie", "Zombie", 80, MonsterRarity.Normal, 0, 0)));
        OwnFaces rules = mod.Faces.Of(player)!.Own; await Turn(FaceId.Malice); Check(Out() == 1 && In(500) == 500, "a Face without own rules changes no hit");

        await Turn(FaceId.Wanderer); Check(Out() == 1, "the Wanderer, standing: a hit x1"); System.Threading.Thread.Sleep(150); await Turn(FaceId.Wanderer); rules.Tick(0, (100, 100)); for (int i = 0; i <= 10; i++) rules.Tick(0.03, (100 + i * 5, 100)); double walked = Out(); Check(Near(walked, 1.5, 0.09) && Out(bear) == walked, $"after 50 steps x{walked:0.00}, all that the swing hits"); 
        System.Threading.Thread.Sleep(150); Check(Out() == 1, "the next hit x1 again"); for (int i = 0; i <= 100; i++) rules.Tick(0.03, (i * 5, 100)); System.Threading.Thread.Sleep(150); Check(Near(Out(), 2), "never more than x2");
        await Turn(FaceId.Avarice); for (int i = 0; i < 5; i++) await Kill(); Check(Rarity(player) == none["rarity"] + 50, $"Avarice: 5 kills, rarity of drops +{Rarity(player) - none["rarity"]}%"); for (int i = 0; i < 40; i++) await Kill(); Check(Rarity(player) == none["rarity"] + 300, "at most +300%");
        GameEvents.RunMonsterHitPlayer(player, 42, wolf, 1); Check(Rarity(player) == none["rarity"], "one hit taken and it is gone");
        await Turn(FaceId.Grudge); GameEvents.RunMonsterHitPlayer(player, 43, bear, 1); Check(Near(Out(bear), 2.2) && Near(Out(wolf), 0.8), $"the Grudge: x{Out(bear):0.00} to the one that hit last, x{Out(wolf):0.00} to others");
        await Turn(FaceId.Hourglass, FaceId.Stone); var sand = mod.Faces.Looking(player); for (int i = 0; i < 6; i++) { await Kill(); await Look(0.1); } Check(Near(Hit(), 1.18), $"the Hourglass: 6 kills, damage x{Hit():0.00}"); for (int i = 0; i < 120; i++) await Look(0.1); Check(ReferenceEquals(sand, mod.Faces.Looking(player)) && Active() == "Hourglass+Stone" && Near(Taken(), 0.6), "after 12 seconds it is still here, with the Face beside it and both icons");
        for (int i = 0; i < 40; i++) await Kill(); Check(Near(Hit(), 1.6), "at most x1.6"); for (int i = 0; i < 70; i++) await Look(0.1); Check(ReferenceEquals(sand, mod.Faces.Looking(player)), "still here after 19.8"); for (int i = 0; i < 6; i++) await Look(0.1); Check(mod.Faces.Looking(player) is null && Active() == "" && Hit() == 1, "gone after 20 seconds, whatever dies");
        for (int i = 0; i < 70; i++) await Look(0.1); Check(mod.Faces.Looking(player) is null, "and it rests its 8 seconds all the same");
        await Turn(FaceId.Pendulum); string swings = ""; for (int i = 0; i < 40; i++) { if (i % 10 == 5) swings += $" x{Hit():0.0}/x{Taken():0.0}".Replace(',', '.'); await Look(0.1); } Check(swings.Split(' ').Skip(1).Distinct().Order().SequenceEqual(["x1.0/x0.5", "x1.8/x1.0"]) && swings.Split(' ').Skip(1).Zip(swings.Split(' ').Skip(2)).All(s => s.First != s.Second), "the Pendulum, dealt/taken each second:" + swings);
        await Turn(FaceId.Die); int[] thrown = new int[7]; for (int i = 0; i < 6000; i++) thrown[(int)Math.Round(Out())]++; Check(thrown[0] is > 850 and < 1150 && thrown[6] is > 850 and < 1150 && thrown[1] == 6000 - thrown[0] - thrown[6], $"the Die, 6000 hits: {thrown[0]} nothing, {thrown[1]} as they are, {thrown[6]} sixfold");
        uint lifeNow = player.PlayerLife = player.PlayerUnreservedLife; await Turn(FaceId.Debt); Check(In(700) == 0 && In(300) == 0, "the Debt: hits of 700 and 300 take nothing"); await Turn(FaceId.Malice); Check(In(300) == 300 && Near(rules.Owed, 500, 60), $"it turns away: {rules.Owed + (lifeNow - player.PlayerLife):0} is owed");
        double owed = rules.Owed; await Kill(); Check(Near(rules.Owed, owed * 0.9, 1), "a kill forgives a tenth"); for (int i = 0; i < 60; i++) await Look(0.1); Check(rules.Owed == 0 && player.PlayerLife is var paid && Near(lifeNow - paid, 453, 25), $"after 6 seconds all is paid, {lifeNow - player.PlayerLife} Life of {lifeNow}");
        player.PlayerLife = 200; await Turn(FaceId.Debt); In(100_000); await Turn(FaceId.Malice); for (int i = 0; i < 60; i++) await Look(0.1); Check(player.PlayerLife == 1, "a debt larger than Life leaves 1"); player.PlayerLife = lifeNow;
        await Turn(FaceId.Debt); In(1000); await Turn(FaceId.Malice); Saves.Atomically(() => items.Remove(PlayerInventories.Belt, (uint)id)); Refresh(); for (int i = 0; i < 90; i++) await Look(0.1); Check(mod.Faces.Looking(player) is null && player.PlayerLife < lifeNow - 400, "taking the belt off does not save from paying"); player.PlayerLife = lifeNow; Saves.Atomically(() => id = items.Put(PlayerInventories.Belt, new InventoryItem(0, 0, 0, belt)).Id); Refresh();
        await Turn(FaceId.Twin); string pairs = ""; for (int i = 0; i < 6; i++) { double first = Out(); pairs += $" x{first:0.0}".Replace(',', '.'); if (Out(bear) != first) pairs += "!"; System.Threading.Thread.Sleep(130); } Check(pairs == " x1.0 x2.5 x1.0 x2.5 x1.0 x2.5", "the Twin, hit by hit, the same for all that one swing hits:" + pairs);
        await Turn(FaceId.Echo); Dealt(3000); Dealt(2000); Check(Out() == 1, "the Echo listens"); await Turn(FaceId.Malice); double loud = Out(); Check(Near(loud, 2.5) && Out() == 1, $"it heard 5000: the next hit of 1000 is x{loud:0.0}, the one after it x1"); await Turn(FaceId.Echo); Dealt(1_000_000); await Turn(FaceId.Malice); Check(Near(Out(), 11), "never more than ten times the hit besides itself");
        player.EnergyShield.SetMaximum(0); player.PlayerLife = 300; await Turn(FaceId.Breath); Check(In(299) == 299 && player.PlayerLife == 300, "the Last Breath: a hit that does not kill is a hit"); int spared = In(5000); Check(spared == 0 && player.PlayerLife == player.PlayerUnreservedLife, "one that would kill takes nothing, Life is full"); await Turn(FaceId.Breath); Check(In(5_000_000) == 5_000_000, "but not twice in a minute");

        // Together, and in time.
        await Turn(FaceId.Ruin, FaceId.Annihilation, FaceId.Haste); Check(Active() == "Haste+Ruin+Annihilation" && Near(Hit(), 1.6) && Near(Action(), 1.3) && S(Stat.AlwaysCrit) == 1, "three at once: " + Active());
        await Turn(FaceId.Die, FaceId.Grudge); GameEvents.RunMonsterHitPlayer(player, 43, bear, 1); Check(Enumerable.Range(0, 300).Max(_ => Out(bear)) is var most && Near(most, 13.2), $"the Die and the Grudge: at most x{most:0.0}");
        int[] own = Girdle.FacesOf(belt); await Turn(); Check(mod.Faces.Looking(player)!.SequenceEqual(own) && Active().Split('+').Length == 3, "the belt's own, all together: " + Active());
        for (int i = 0; i < 76; i++) await Look(0.1); Check(Active().Split('+').Length == 3, "they look for 8 seconds"); for (int i = 0; i < 6; i++) await Look(0.1); Check(Active() == "" && mod.Faces.Looking(player) is null, "then they go, icons and all");
        for (int i = 0; i < 74; i++) await Look(0.1); Check(Active() == "", "and rest for 8"); for (int i = 0; i < 8; i++) await Look(0.1); Check(mod.Faces.Looking(player)!.SequenceEqual(own) && Active().Split('+').Length == 3, "16 seconds after the first time they are back, the same ones");
        Item before031 = shown with { Mods = [.. shown.Mods.Select(m => m.Hash == mods.ById(ItemRows.Lines[2].Id)!.Hash ? m with { Values = [16000, 8000, 1] } : m)] }; Item after031 = shown with { Mods = [.. shown.Mods.Select(m => m.Hash == mods.ById(ItemRows.Lines[2].Id)!.Hash ? m with { Values = [16000, 8000] } : m)] };
        Check(Text(CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(Text(before031))!, catalog)!) == Text(after031), "a belt of 0.3.1 loads as one of now, with its Faces");
        Check(Enumerable.Range(0, 3000).Select(n => Girdle.Draw(new Random(n), 3).Select(f => ItemRows.Faces[f].Weight).ToArray()).All(w => w.SequenceEqual(w.OrderDescending())), "the rarest Face is the last line");
        // Another belt, and one of version 0.2.0.
        void Wear(Item what) { Saves.Atomically(() => { items.Remove(PlayerInventories.Belt, (uint)id); id = items.Put(PlayerInventories.Belt, new InventoryItem(0, 0, 0, what)).Id; }); Refresh(); }
        string looked = Active(); Wear(one); await Look(0.2); Check(looked != "" && Active() == looked, "changing belts cuts nothing"); for (int i = 0; i < 162; i++) await Look(0.1); Check(mod.Faces.Looking(player)!.SequenceEqual(Girdle.FacesOf(one)) && Active().Split('+').Length == 1, "a belt with one Face: " + Active());
        var full = mods.ById(ItemRows.Lines[2].Id)!; Item old = shown with { Mods = [.. shown.Mods.Select(m => m.Hash == full.Hash ? m with { Values = [8000, 1, 1] } : m), .. ItemRows.Lines.Skip(6).Select((l, i) => shown.Mods[^1] with { Hash = mods.ById(l.Id)!.Hash, Values = [i + 20] })] };
        string saved = Text(old); Check(CharacterSaves.FromSaved(System.Text.Json.JsonSerializer.Deserialize<CharacterSaves.SavedItem>(saved)!, catalog) is { } back && back.Mods.Count == old.Mods.Count && back.Mods.First(x => x.Hash == full.Hash).Values.SequenceEqual([8000, 1]) && Girdle.FacesOf(back).SequenceEqual(Girdle.FacesOf(old)), "a belt of 0.2.0 with its six lines still loads, its third number cut off"); Wear(old); for (int i = 0; i < 90; i++) await Look(0.1); Check(Active() == "" && !EightFaces.Worn(player), "and does nothing");
        Wear(belt); await Look(0.2);

        // Ends: town, death, taken off, new area, unloaded.
        await Turn(FaceId.Stone); var hideoutLayout = player.Layout; player.Use(hideoutLayout with { Hash = (ushort)Enumerable.Range(0, 65536).First(h => WaypointCatalog.Areas.IsTown((ushort)h)) }); foreach (var f in ItemRows.Faces) Game.RemoveTimedBuffLocked(player, f.Buff); mod.Faces.Enter(player); Refresh(); await Look(0.2);
        Check(mod.Faces.Looking(player) is null && Taken() == 1 && Active() == "", "in a town the Reliquary rests"); player.Use(hideoutLayout); await Turn(FaceId.Stone); Check(Taken() < 1, "and wakes outside it");
        uint alive = player.PlayerLife; player.PlayerLife = 0; await Look(0.2); Check(mod.Faces.Looking(player) is null && Active() == "", "death ends it"); player.PlayerLife = alive; await Look(0.2); Check(mod.Faces.Looking(player) is not null, "alive again, it turns at once");
        await Turn(FaceId.Stone); Saves.Atomically(() => items.Remove(PlayerInventories.Belt, (uint)id)); Refresh(); for (int i = 0; i < 82; i++) await Look(0.1); Check(mod.Faces.Looking(player) is null && Taken() == 1 && Active() == "" && !EightFaces.Worn(player), "taken off, nothing stays after its time");
        Saves.Atomically(() => id = items.Put(PlayerInventories.Belt, new InventoryItem(0, 0, 0, belt)).Id); Refresh(); await Look(0.2); Check(mod.Faces.Looking(player) is null, "put on again, it rests first"); for (int i = 0; i < 82; i++) await Look(0.1); Check(mod.Faces.Looking(player) is not null, "and wakes");
        // The command.
        string said = ""; player.Commands = GameEvents.RunCommandsBuilding(player, new ChatCommands { Send = (_, _) => Task.CompletedTask, Reply = t => { said = t; return Task.CompletedTask; } });
        await player.Commands.RunAsync("/girdle turn stone"); await Look(0.2); Check(said.Contains("Face of Stone") && Taken() < 1, "/girdle turn stone: " + said);
        await player.Commands.RunAsync("/girdle nonsense"); Check(said.StartsWith("Usage"), "/girdle nonsense: " + said);
        await player.Commands.RunAsync("/girdle"); Check(said.Contains("feet"), "/girdle: " + said); await player.Commands.RunAsync("/girdle echo die"); Check(said.Contains("feet"), "/girdle echo die: " + said); await player.Commands.RunAsync("/girdle 3"); Check(said.Contains("feet"), "/girdle 3: " + said); await player.Commands.RunAsync("/girdle 4"); Check(said.StartsWith("Usage"), "/girdle 4 is refused"); await player.Commands.RunAsync("/girdle turn"); Check(said.Contains("wake"), "/girdle turn: " + said); await player.Commands.RunAsync("/girdle faces"); Check(said.StartsWith("Devices: tinker, blast, workshop, clockwork"), "/girdle faces: " + said);
        Check(Girdle.FacesOf(Girdle.Make(player, new Random(2), 0, FaceId.Echo, FaceId.Die)!) is var asked && asked.Contains(FaceId.Echo) && asked.Contains(FaceId.Die) && asked.Length == 2, "with the Faces asked for");
        // What other content can hand out.
        var random = new Random(3); var drops = 0; foreach (var u in Game.UniquesFor(player).All) if (u.Name == ItemRows.Name) { drops++; Check(u.EncounterOnly, "it is only for its own encounter"); } Check(drops == 1, "it is in the catalog once");
        await Turn(FaceId.Stone); mod.Dispose(); await Game.SendTimedBuffs(player); Check(Taken() == 1 && Active() == "" && Girdle.Make(player, random) is null, "the mod unloaded, its effects and the belt's recipe are gone");
    }

    static double Rarity(Player player) => Game.CharacterPlayerStats(player).GetValueOrDefault(Stat.BaseItemFoundRarityPlusPct);
    static double Leech(Func<uint, int> get) => ((DamagePacket)typeof(LeechSources).GetMethod("Coefficients", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, ["life", get, null, null])!)[DamageType.Fire].Min;

    static ushort? Row(string buff) => (ushort?)ClientTables.Table("BuffDefinitions").First("Id", buff)?.Index;

    static bool Shown(Player player, ushort row) { var rows = new HashSet<ushort>(); player.Area.Buffs.CopyActiveRows(player.Id, rows); return rows.Contains(row); }

    static double PlayerHit(Func<uint, int> get) => DamageStats.WeaponTreeDamageMore(get); // PlayerHitDamage.Resolve multiplies every hit by it
}
