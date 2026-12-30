using Vaalytics.Mods.ReliquaryBoss;
using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

public class FakeContext : DispatchProxy
{
    public static ModManifest Manifest = null!;
    public static readonly ModuleLifetime Lifetime = new(BossTest.Id);
    protected override object? Invoke(MethodInfo? m, object?[]? a) => m!.Name switch
    {
        "get_Manifest" => Manifest, "get_Lifetime" => Lifetime, "Log" => Say(a![0]), _ => null,
    };
    static object? Say(object? line) { Console.WriteLine("  log: " + line); return null; }
}

/// <summary>The boss's server half on LocalExile's own code, without the game. Arguments: a copy of client.db, the release's sql folder, a merged cache with this mod's row, effects.json from art-src/effects.py.</summary>
public static class BossTest
{
    public const string Id = "vaalforged-reliquary-boss";
    static int _failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) _failed++; }

    static void Effects(string? effectsJson)
    {
        const double Step = Proof.TileMetres * Proof.CellsPerMetre;
        var open = Proof.Crack((100, 100), (100 + 8 * Step, 100), (_, _) => true);
        Check(open.Count == 8, $"a free line of 19.2 m is 8 pieces: {open.Count}");
        Check(open.Zip(open.Skip(1)).All(p => Math.Abs(p.Second.X - p.First.X - Step) <= 1 && p.Second.Y == p.First.Y), "the pieces stand 2.4 m apart, in line");
        Check(open.Select((t, i) => Math.Abs(t.At - i * .06) < 1e-9 && t.Odd == (i % 2 == 1)).All(x => x), "60 ms apart, the two kinds in turn");
        Check(Math.Abs(open[0].Rotation - Math.PI / 4) < 1e-5, $"along the cells' x axis they are turned by 45 degrees: {open[0].Rotation}");
        Check(Math.Abs(Proof.Crack((0, 0), (90, -90), (_, _) => true)[0].Rotation) < 1e-5, "to the right on the screen they are not turned");
        Check(Proof.Crack((100, 100), (100 + 8 * Step, 100), (x, _) => x < 170).Count == 3, "a wall cuts the crack before the piece that would touch it");
        var late = Proof.Crack((100, 100), (100 + 8 * Step, 100), (x, _) => x > 110);
        Check(late.Count == 7 && late[0].At == 0, "a line that starts in a wall begins at the first free piece");
        Check(Proof.Crack((100, 100), (100 + 8 * Step, 100), (_, _) => false).Count == 0 && Proof.Crack((5, 5), (5, 5), (_, _) => true).Count == 0, "no room or no length: no pieces, no error");
        Check(Proof.Crack((0, 0), (9999, 0), (_, _) => true).Count == 16, "never more than 16 pieces");
        Check(Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(0) == 0 && Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(1.8) == 0 && Math.Abs(Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(9.3) - Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(8.8)) < 1e-9 && Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(5) > 40, "the light waits, turns, stands still");
        double Pace(double t) => (Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(t + .005) - Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(t - .005)) / .01;
        var paces = Enumerable.Range(0, 1700).Select(i => Pace(i * .01)).ToArray();
        int tops = Enumerable.Range(1, 1698).Count(i => Math.Abs(paces[i]) > 39 && Math.Abs(paces[i]) >= Math.Abs(paces[i - 1]) && Math.Abs(paces[i]) > Math.Abs(paces[i + 1]));
        Check(tops == 4 && paces.Max(Math.Abs) < 40.1 && paces.Zip(paces.Skip(1), (a, b) => Math.Abs(b - a)).Max() < .7, $"it speeds up and slows down four times, from 8 to 40 degrees a second, with no jerk (tops {tops})");
        if (effectsJson is null) { Check(false, "effects.json was not given"); return; }
        var light = System.Text.Json.JsonDocument.Parse(File.ReadAllText(effectsJson)).RootElement;
        double off = light.GetProperty("light").GetProperty("angles").EnumerateArray().Max(a => Math.Abs(a[1].GetDouble() - Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(a[0].GetDouble())));
        Check(off < .001, $"the server's angle is the clip's: at most {off:0.#####} degrees apart");
        var scream = light.GetProperty("scream");
        double wrong = scream.GetProperty("angles").EnumerateArray().Max(a => Math.Abs(a[1].GetDouble() - Vaalytics.Mods.ReliquaryBoss.ScreamPath.Angle(a[0].GetDouble())));
        Check(wrong < .001 && scream.GetProperty("opens").GetDouble() == Vaalytics.Mods.ReliquaryBoss.ScreamPath.Opens && scream.GetProperty("shuts").GetDouble() == Vaalytics.Mods.ReliquaryBoss.ScreamPath.Shuts && scream.GetProperty("seconds").GetDouble() == Vaalytics.Mods.ReliquaryBoss.ScreamPath.Seconds
            && scream.GetProperty("half").GetDouble() == Vaalytics.Mods.ReliquaryBoss.ScreamPath.HalfMetres && scream.GetProperty("far").GetDouble() == Vaalytics.Mods.ReliquaryBoss.ScreamPath.FarMetres, $"her beam is the picture's: at most {wrong:0.#####} degrees apart, same times, as wide and as long");
        double ScreamAway(int side, double t, double metres, double degrees) => Vaalytics.Mods.ReliquaryBoss.ScreamPath.Away(new(300, 300, .5, side), t, 300 + metres * 9.2 * Math.Cos(.5 + degrees * Math.PI / 180), 300 + metres * 9.2 * Math.Sin(.5 + degrees * Math.PI / 180));
        Check(ScreamAway(1, 1, 8, 0) == 0 && ScreamAway(1, 5, 8, Vaalytics.Mods.ReliquaryBoss.ScreamPath.Angle(5)) == 0 && ScreamAway(-1, 5, 8, -Vaalytics.Mods.ReliquaryBoss.ScreamPath.Angle(5)) == 0 && ScreamAway(1, 5, 8, 0) > 5 && Math.Abs(ScreamAway(1, 6.78, 8, 40) - 8) < 1e-6, "the distance to her beam, both ways round");
        var touch = light.GetProperty("touch");
        Check(touch.GetProperty("seconds").GetDouble() == Values.TouchShown && touch.GetProperty("opens").GetDouble() == Values.TouchOpens && touch.GetProperty("closes").GetDouble() == Values.TouchCloses && touch.GetProperty("near").GetInt32() == Values.TouchNear && touch.GetProperty("aside").GetDouble() == Values.TouchAside && touch.GetProperty("metres").GetInt32() == Values.TouchMetres, "the broken beam is as the models have it");
        var beam = new Vaalytics.Mods.ReliquaryBoss.BearerLight(300, 300, 0);
        double Away(double t, double metres, double degrees) => Vaalytics.Mods.ReliquaryBoss.LightPath.Away(beam, t, 300 + metres * 9.2 * Math.Cos(degrees * Math.PI / 180), 300 + metres * 9.2 * Math.Sin(degrees * Math.PI / 180));
        Check(Away(0, 8, 0) == 0 && Away(0, 8, 4) == 0 && Away(0, 21, 1.6) == 0 && Away(0, 21, 6) > 1 && Math.Abs(Away(0, 8, 30) - 4 + .6) < 1e-6 && Math.Abs(Away(0, 8, 180) - 8) < 1e-6 && Math.Abs(Away(0, 27, 0) - 3) < 1e-6, "the distance to the light: none inside, across to its edge, from behind to the Reliquary, beyond its end");
        Check(Math.Abs(light.GetProperty("light").GetProperty("half").GetDouble() - Vaalytics.Mods.ReliquaryBoss.LightPath.HalfMetres) < 1e-9, "the light hits as wide as it is drawn");
        Check(Away(5, 8, Vaalytics.Mods.ReliquaryBoss.LightPath.Angle(5)) == 0 && Away(5, 8, 0) > 2, "it turns with the light");
        var attacks = light.GetProperty("attacks");
        double Of(string attack, string what) => attacks.GetProperty(attack).GetProperty(what).GetDouble();
        foreach (var (what, art, ours) in new (string, double, double)[]
        {
            ("claw length", Of("claw", "long"), Values.ClawPiece), ("doll's landing", Of("doll_lands", "radius"), Values.DollMetres), ("doll's burst", Of("doll_bursts", "radius"), Values.DollSecondMetres),
            ("doll's burst time", Of("doll_bursts", "burst"), Values.DollSecond), ("falling rock", Of("pillar", "radius"), Values.PillarMetres), ("falling rock's time", Of("pillar", "burst"), Values.PillarWarning),
            ("breaking floor's time", Of("floor_break", "burst"), Values.FloorWarning), ("islands", Of("floor_break", "islands"), Values.Islands), ("skull's way", Of("face", "ram"), Values.FaceRam), ("skull rears", Of("face", "rears"), Values.FaceRears), ("skull's lunge", Of("face", "lunge"), Values.FaceLunge), ("skull's time", Of("face", "seconds"), Values.FaceSeconds),
            ("landing of the leap", Of("slam", "radius"), Values.RushLands), ("islands' place", Of("floor_break", "at"), Values.IslandsAt), ("islands' size", Of("floor_break", "radius"), Values.IslandMetres),
        }) Check(Math.Abs(art - ours) < 1e-6, $"{what}: picture {art}, fight {ours}");
        Check(light.GetProperty("crack").GetProperty("long").GetDouble() == Proof.TileMetres && light.GetProperty("crack").GetProperty("seconds").GetDouble() == Proof.TileSeconds
            && light.GetProperty("light").GetProperty("seconds").GetDouble() == Proof.LightSeconds && (float)light.GetProperty("light").GetProperty("cube").GetDouble() == Proof.ReliquaryScale, "lengths and times are the models'");
    }

    public static int Main(string[] args)
    {
        Environment.SetEnvironmentVariable("Game_CLIENT_DB", args[0]);
        Environment.SetEnvironmentVariable("Game_SQL_DIR", args[1]);
        Environment.SetEnvironmentVariable("Game_START_ITEMS", "0");
        Environment.SetEnvironmentVariable("Game_MERGED_CACHE", args[2]);
        ClientTables.LoadAll();
        MergedContentLoader.Load(args[2], Path.Combine(args[1], "..", "data", "schema", "schema.min.json"))!.Apply(); // as LocalExile's own start does it
        string folder = Path.Combine(Path.GetDirectoryName(args[0])!, "run-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        GameData.Open(Path.Combine(folder, "world.db"));
        WorldLoader.Load(); GameServer.Modules.Game.GameModule.LoadData();
        FakeContext.Manifest = (ModManifest)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ModManifest));
        typeof(ModManifest).GetField("<Id>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(FakeContext.Manifest, Id);

        // The row the client gets, read by the server's own table reader.
        var row = Game.Monsters.Find(ReliquaryBossMod.BearerId);
        Console.WriteLine(row is null ? "  merged row: the catalogue does not list it by itself" : $"  merged row: {row}");

        string? problem = null;
        try { problem = ReliquaryBossMod.Register(Id); } catch (Exception e) { problem = e.ToString(); }
        Check(problem is null, "he registers" + (problem is null ? "" : ": " + problem));
        MonsterCatalog.Variety? v = null;
        foreach (var body in new[] { ReliquaryBossMod.JoinedId, ReliquaryBossMod.BearerId })
        {
            v = Game.Monsters.Find(body); var stock = Game.Monsters.Find(ReliquaryBossMod.StockId);
            Check(v?.Id == body && v.Name == "The Hollow Bearer", "the server finds him by his Id");
            Check(v is not null && stock is not null && v.Row != stock.Row && v.Hash16 != stock.Hash16, $"row {v?.Row} hash {v?.Hash16}, not the stock monster's ({stock?.Row}, {stock?.Hash16})");
            Check(stock?.Name != v?.Name && stock?.MovementSpeed != v?.MovementSpeed, "the stock monster is untouched");
            Console.WriteLine($"  speed {v?.MovementSpeed}, reach {v?.AttackRange}, attack {v?.AttackMs} ms, size {v?.ObjectSize}, bar {v?.BossHealthBar}, effects {string.Join(",", v?.GrantedEffects ?? [])}, damage {v?.DamageMultiplier}, life {v?.LifeMultiplier}");
            Check(v is { BossHealthBar: true, Supported: true, StateMachineComponentIndex: 11 } && v.StateMachine!.IndexOf("boss_life_bar") == 0, "the large life bar: his type has it where the client reads it");
            var ot = File.ReadAllText(Path.Combine(args[4], "client-assets", body + ".ot"), System.Text.Encoding.Unicode);
            Check(ot.Contains("Metadata/Monsters/BossLifeBar"), $"{Path.GetFileName(body)}.ot extends the game's BossLifeBar");
            var skills = global::Program.Skills;
            for (ushort s = 0; s < 4; s++)
            {
                var c = skills.MeleeClock(body, s);
                Check(c is { Animation: "cuts", Index: (int)Clip.Cuts, LengthMs: 4000, ContactMs: 1033 }, $"swing {s} is the chain cuts: {c}");
            }
        }
        Check(Game.Monsters.Find(ReliquaryBossMod.JoinedId)!.Hash16 != v!.Hash16, "the two bodies are two rows");
        SimTest.Run(Check);
        string modFolder = args[4];
        foreach (var model in new[] { "HollowBearer", "HollowBearerJoined" })
        {
            var amd = File.ReadAllText(Path.Combine(modFolder, "client-assets", "Art", "Models", "Mods", Id, model + ".amd"), System.Text.Encoding.Unicode);
            var clips = System.Text.RegularExpressions.Regex.Matches(amd, "(?m)^\\s*\"?([a-z_]+)\"?\\s").Select(m => m.Groups[1].Value).Where(n => Enum.GetNames<Clip>().Any(c => c.ToLowerInvariant() == n)).ToArray();
            Check(clips.SequenceEqual(Enum.GetNames<Clip>().Select(c => c.ToLowerInvariant()).Take(model == "HollowBearer" ? (int)Clip.WailL : 99)), $"the fight's clips are those of {model}, in its order: {string.Join(" ", clips)}");
        }
        Check(v?.TakeHitClips is { Count: 0 }, "no blow breaks into his movements");
        var settings = global::ModSettings.Parse(File.ReadAllText(Path.Combine(modFolder, "settings.json")));
        Check(settings.Settings.ContainsKey("lifeMillions"), "LocalExile reads settings.json");
        string effects = Path.Combine(modFolder, "client-assets", "Metadata", "Effects", "Mods", "vaalforged-reliquary-boss");
        string flame = File.ReadAllText(Path.Combine(effects, "live_flame.ao"), System.Text.Encoding.Unicode), live = File.ReadAllText(Path.Combine(effects, "live", "flame.pet"), System.Text.Encoding.Unicode);
        Check(flame.Contains("live/flame.pet") && flame.Contains("live/baked.pet") && live.StartsWith("version 4") && System.Text.RegularExpressions.Regex.Matches(live, "\"(Metadata/[^\"]+\\.mat)\"").All(m => File.Exists(Path.Combine(modFolder, "client-assets", m.Groups[1].Value))), "the live fire has all its files");
        foreach (var name in Enumerable.Range(Values.CatchNear, Values.CatchFar - Values.CatchNear + 1).Select(i => $"leash_catch_{i}").Concat(Enumerable.Range(Values.MissNear, Values.MissFar - Values.MissNear + 1).Select(i => $"leash_miss_{i}"))) SimStage.Arts.TryAdd(name, true);
        if (args.Length > 5)
        {
            var dance = System.Text.Json.JsonDocument.Parse(File.ReadAllText(args[5])).RootElement;
            double D(string a, string b) => dance.GetProperty(a).GetProperty(b).GetDouble();
            Check(D("sickle", "speed") == Values.SickleSpeed && D("sickle", "first") == Values.SickleFirst && D("sickle", "half") == Values.SickleHalf && D("ring", "radius") == Values.RingMetres && D("ring", "first") == Values.SickleFirst && D("ring", "grows") == Values.RingGrows, "sickle and ring hit where the models show them");
            Check(D("leash", "leaves") / 30 == Values.LeashLeaves && D("leash", "full") / 30 == Values.LeashOut && D("leash", "lands") / 30 == Values.LeashLands && D("leash", "in") / 30 == Values.LeashHauled && D("leash", "stop") / 30 == Values.LeashBurnsAway
                && dance.GetProperty("leash").GetProperty("when").EnumerateArray().All(w => Math.Abs(Values.Collar(w[1].GetDouble() / 30 - Values.LeashLeaves) - Math.Min(14, w[0].GetDouble())) < 1e-6), "the collar flies as the model does and all its times are the model's");
        }
        else Check(false, "dance_effects.json was not given");
        foreach (int n in Values.ChainLong) foreach (string k in (string[])["taut_r", "taut_l", "taut_t", "way_r", "way_l"]) SimStage.Arts.TryAdd(k + n, true);
        foreach (char z in Values.Web.Select(r => r.Claw).Distinct()) foreach (int n in Values.WebLong) SimStage.Arts.TryAdd($"web_{z}{n}", true);
        string puppetFile = args[6];   // the measures of the puppet's and the web's models, which are not in this repository
        var made = System.Text.Json.JsonDocument.Parse(File.ReadAllText(puppetFile)).RootElement; double Q(string a, string b) => made.GetProperty(a).GetProperty(b).GetDouble(); int[] Ns(string a) => [.. made.GetProperty(a).GetProperty("long").EnumerateArray().Select(x => x.GetInt32())];
        Check(Q("taut", "holds") == Values.PuppetHolds && Q("taut", "torn") == Values.PuppetTorn && Q("taut", "last") == Values.PuppetLast && Q("way", "burns") == Values.PuppetWayBurns && Ns("taut").SequenceEqual(Values.ChainLong), "the chain holds, tears and burns as its models do");
        Check(Math.Abs(Q("web", "bursts") - Values.WebHangs) < 1e-9 && Q("web", "lit") == Values.WebLit && Ns("web").SequenceEqual(Values.WebLong) && Values.Web.All(r => made.GetProperty("web").GetProperty("claws").TryGetProperty(r.Claw.ToString(), out _)), "the web's chains burst when their models do");
        foreach (var cue in (string[])["chain_taut", "chain_tears", "chain_snaps", "web_out", "web_bursts"]) Check(File.Exists(Path.Combine(modFolder, "client-assets", "Audio", "Mods", Id, cue + ".ogg")), $"the sound {cue} is in the mod");
        foreach (var name in SimStage.Arts.Keys.Order()) Check(File.Exists(Path.Combine(effects, name + ".ao")), $"the effect {name} is in the mod");
        Effects(args.Length > 3 ? args[3] : null);
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        return _failed;
    }
}
