using System.IO.Compression;
using System.Reflection;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
using Vaalytics.Mods.PetShopTest;
using Vaalytics.Mods.PetShopTest.Client;

string modDir = args[0], outDir = args[1];
int W = int.Parse(args[2]), H = int.Parse(args[3]);
Directory.CreateDirectory(outDir);
FakeOverlay overlay = new(W, H);
World.Overlay = overlay; World.Dir = modDir;
PetShopTestClientMod mod = new();
IClientContext context = Fake.Of<IClientContext>();
mod.Load(context);

void Run(double seconds) { for (double t = 0; t < seconds; t += 1 / 60.0) { World.Frame(1 / 60f); Thread.Sleep(12); overlay.Draw(false); } }
void Click(float x, float y, bool shop) { Move(x, y, shop); overlay.Mouse = overlay.Mouse with { LeftClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { LeftClicked = false }; }
void Move(float x, float y, bool shop)
{
    // The scenarios give the panels' places at full size; the mod draws them smaller, towards the left or the right edge.
    string place = typeof(PetShopTestClientMod).GetField("_place", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(mod)!.ToString()!;
    if (place is "Pets" or "Preview") { const float k = 0.8f; (float ax, float ay) = x < 900 ? (40f, 36f) : (1873f, 88f); x = ax + (x - ax) * k; y = ay + (y - ay) * k; }
    float s = shop ? Math.Min(H / 1080f, W / 1920f) : Math.Max(H / 1080f, W / 1920f);
    overlay.Mouse = new OverlayCanvasInput((W - 1920 * s) / 2 + x * s, (H - 1080 * s) / 2 + y * s, 0, 0, 0, W, H, true, false, false, false);
}
void Shot(string name) { overlay.Draw(true); Png.Save(Path.Combine(outDir, name + ".png"), W, H, overlay.Screen); Console.WriteLine($"{name}: {overlay.Calls} images, {overlay.Textures.Count} textures"); }

if (args.Contains("stall")) { StallSim.Go(mod, overlay, W, H, Shot); return; }
if (args.Contains("cube")) { CubeSim.Go(mod, overlay, W, H, Shot, args); return; }
if (args.Contains("pets"))
{
    World.Pets!(); Run(9.5); Shot("m1_slots_breach");
    Click(290, 600, false); Run(8.5); Shot("m2_abyss");
    Click(290, 778, false); Run(0.3); Shot("m3_effects"); World.Key(0x1B); Run(0.1);
    Click(450, 600, false); Run(1.2); Shot("m4_empty_slot_list");
    Click(130, 490, false); Run(1.2); Shot("m5_raven_card");
    Click(1780, 652, false); Run(0.5); Shot("m6_equipped");
    Click(1780, 652, false); Run(0.3); Click(450, 290, false); Run(10.5); Shot("m7_list_oversoul"); Click(130, 490, false); Run(0.2); Click(130, 290, false); Run(0.2); Click(130, 490 - 200, false); Run(0.5);
    Click(290, 300, false); Run(0.1); Click(450, 290, false); Run(3); Shot("m8_after_fast_clicks");
    World.Key(0x1B); Run(0.3); Shot("m9_back"); Move(1600, 652, false); Click(1600, 652, false); Run(0.4); Shot("m10_unequipped");
    Click(450, 69, false); Run(1.2); Shot("m11_shop"); Click(150, 783, true); Run(1.0); Shot("m12_from_shop"); Click(110, 69, false); Run(0.4); Shot("m13_shop_again");
    World.Key(0x1B); Run(0.2); Console.WriteLine($"after closing: {overlay.Textures.Count} textures left, draws {overlay.Count()} images");
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("plans"))
{
    void Mid(float x, float y, bool click) // the windows in the middle: the places are those of PetPlans.cs
    {
        float s = Math.Max(H / 1080f, W / 1920f); x = 960 + (x - 960) * 0.8f; y = 540 + (y - 540) * 0.8f;
        overlay.Mouse = new OverlayCanvasInput((W - 1920 * s) / 2 + x * s, (H - 1080 * s) / 2 + y * s, 0, 0, 0, W, H, true, false, false, false);
        if (click) { overlay.Mouse = overlay.Mouse with { LeftClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { LeftClicked = false }; }
        Run(0.25);
    }
    void Off() => overlay.Mouse = new OverlayCanvasInput(5, 5, 0, 0, 0, W, H, false, false, false, false);
    string Slots() => string.Join(",", ((int[])typeof(PetShopTestClientMod).GetField("_slots", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(mod)!));
    void Say(string at) => Console.WriteLine($"{at}: slots {Slots()}, saved plan {World.Saved.Active} \"{World.Saved.Names[World.Saved.Active]}\" [{string.Join(",", World.Saved.Drops[World.Saved.Active])}], auto {string.Join(",", World.Saved.Auto)}, shown {World.Saved.Display}");
    Off(); Run(0.6); Say("entered"); Shot("s0_hud");
    World.Pets!(); Run(3); Shot("s1_bar"); Click(200, 748, false); Run(0.2); Move(200, 300, false); Run(0.3); Shot("s2_list");
    Click(200, 124 + 82 + 42 + 20, false); Run(1); Say("empty plan 2"); Shot("s3_empty_plan");
    Click(130, 600, false); Run(0.8); Click(130, 290, false); Run(0.5); Click(1779, 749, false); Run(1); Say("equipped one"); // list: choose the first pet, equip
    Click(446, 748, false); Run(0.3); Shot("s4_name"); World.Typed = "Zażółć Ł Breach plan"; Run(0.3); Shot("s5_typed"); World.Submit = true; Run(0.3); Say("renamed"); Shot("s6_renamed");
    Click(446, 748, false); Run(0.2); World.Typed = "never"; Run(0.2); World.Key(0x1B); Run(0.2); Say("rename left with escape");
    Click(446, 748, false); Run(0.2); World.Typed = "  "; Run(0.2); Mid(680 + 440, 402 + 218, true); Say("an empty name"); World.Typed = null;
    Click(496, 748, false); Run(0.3); Shot("s7_settings"); Mid(1100, 209 + 60 + 53 * 9 + 20, true); Mid(1100, 500, false); Shot("s8_choose");
    float list = Math.Min(60 + 209 + 53 * 9 + 46, 60 + 960 - 12 - 536); Mid(1100, list + 8 + 40 * 1 + 20, true); Say("breach uses plan 1");
    Mid(1100, 269 + 20, true); Mid(1100, 269 + 46 + 8 + 40 * 2 + 20, true); Say("map uses plan 2"); Shot("s9_set");
    Mid(1000, 160, true); Say("display off"); Mid(1000, 160, true); Mid(1100, 269 + 20, true); World.Key(0x1B); Run(0.2); Console.WriteLine($"escape closes the list: {overlay.Count()} images"); World.Key(0x1B); Run(0.2); Console.WriteLine($"then the window: {overlay.Count()} images");
    World.Key(0x1B); Run(0.5); Off(); World.HearTrigger!(new(9)); Run(0.4); Say("breach"); Shot("s10_hud_switched"); World.HearTrigger(new(9)); World.HearTrigger(new(1)); World.HearTrigger(new(99)); Run(0.2); Say("again, ritual without a plan, unknown");
    World.HearTrigger(new(0)); Run(3); Say("map"); Shot("s11_hud_quiet"); World.Panels = GamePanel.Stash; Run(0.7); Console.WriteLine($"stash open: {overlay.Count()} images"); World.Panels = 0; Run(0.7); Console.WriteLine($"closed: {overlay.Count()} images");
    World.HearPlans!(new(0, null!, null!, null!, true)); World.HearPlans(World.Saved with { Active = 77 }); Say("unsound plans change nothing");
    World.Log.Add("--- the next area"); World.Entered!(null!); Run(0.5); World.Log.Add("--- a server half that does not answer"); World.Answers = false; World.Entered(null!); Run(3.5);
    World.Pets!(); Run(0.3); Click(200, 748, false); Click(1000, 300, false); Run(0.2); Shot("s12_list_closed_beside"); World.Key(0x1B); Run(0.2);
    Console.WriteLine($"closed: {overlay.Count()} images"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound") && !l.Contains(": frame")) Console.WriteLine(l.Length > 230 ? l[..230] : l);
    return;
}
if (args.Contains("hollow"))
{
    overlay.Mouse = new OverlayCanvasInput(5, 5, 0, 0, 0, W, H, false, false, false, false);
    World.Ground = (46, 44, 38, 255);
    void Say(string at) => Console.WriteLine($"{at}: {overlay.Count()} images");
    Run(0.6); Say("no mechanic"); int plain = overlay.Count();
    World.HearHollow!(new(0, 8, true, false, 0, 0)); Run(0.6); Say("the mechanic is here"); Shot("h0_none");
    World.HearHollow(new(5, 8, true, false, 5, 77)); // a rare monster at the middle right
    for (int i = 0; i < 14; i++) { Run(0.08); Shot($"h1_fly{i:00}"); }
    Run(1); Shot("h2_five"); World.HearHollow(new(49, 8, true, false, 0, 0)); Run(1); Shot("h3_many"); World.HearHollow(new(49, 8, true, true, 0, 0)); Run(1.2); Shot("h4_reliquary");
    for (int i = 0; i < 40; i++) World.HearHollow(new(50 + i, 8, true, true, 1, 77)); Run(0.3); Say("forty at once"); Run(1.5); Say("landed");
    World.Panels = GamePanel.Stash; Run(0.7); World.HearHollow(new(95, 8, true, true, 6, 77)); Run(0.2); Say("stash open"); World.Panels = 0; Run(0.7); Shot("h5_after_stash");
    World.HearHollow(null!); World.HearHollow(new(-4, 8, true, false, 0, 0)); World.HearHollow(new(4, 0, true, false, 0, 0)); World.NoPlace = true; World.HearHollow(new(98, 8, true, true, 3, 77)); Run(0.5); Say("no place on the screen"); World.NoPlace = false;
    World.HearHollow(new(98, 8, true, true, 3, 77)); World.HearHollow(new(0, 8, false, false, 0, 0)); Run(0.6); Say("the next area"); Console.WriteLine(overlay.Count() == plain ? "HIDDEN OK" : "STILL DRAWN");
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log.GroupBy(l => l).Select(g => g.Count() > 1 ? $"{g.Count()} x {g.Key}" : g.Key)) Console.WriteLine(l);
    return;
}
if (args.Contains("pact"))
{
    (float X, float Y) Node(int arm, float angle, float away) { float a = (new[] { 150, -90, 30 }[arm] + angle) * MathF.PI / 180; return (1005 + away * MathF.Cos(a), 540 + away * MathF.Sin(a)); }
    void On(int arm, float angle, float away, bool click) { var n = Node(arm, angle, away); if (click) Click(n.X, n.Y, false); else Move(n.X, n.Y, false); }
    World.Pets!(); Run(4); Move(800, 900, false); Run(0.3); Shot("q0_my_pets"); Move(484, 158, false); Run(0.4); Shot("q1_emblem"); Click(484, 158, false); Run(0.3); Click(1797, 368, false); Run(1.2); Shot("q2_page");
    On(0, 51.2f, 290, false); Run(0.4); Shot("q3_hover_notable"); On(0, 51.2f, 290, true); Run(0.45); Shot("q4_running"); Run(1.2); Shot("q5_three_taken");
    On(0, 32, 430, false); Run(0.3); Shot("q6_main_tip"); Click(1605, 368, false); Move(1700, 900, false); Run(1.75); Shot("q7_on_the_way"); Run(0.62); Shot("q8_main_arrives"); Run(1.5); Shot("q9_all");
    On(0, 32, 430, false); Run(0.3); Shot("q10_main_taken"); On(0, 86.4f, 290, true); Run(0.6); Shot("q11_given_back"); Click(1797, 368, false); Run(1.2); On(1, 0, 112, false); Run(0.3); Shot("q12_reset_empty_place");
    On(1, 0, 112, true); Run(1); Shot("q13_battle_list"); World.Key(0x1B); Run(0.3); Click(484, 158, false); Run(0.3); World.Key(0x1B); Run(2.5); Shot("q14_back");
    Click(130, 290, false); Run(0.3); Click(1600, 652, false); Run(0.3); World.Key(0x1B); Run(0.3); Click(484, 158, false); Run(0.4); Shot("q15_no_pet"); World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.2);
    Console.WriteLine($"after closing: draws {overlay.Count()} images"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("seals"))
{
    const string lesser = "Lesser Drake Seal", gate = "Twin Oath: The Sunken Gate";
    string[] oath = ["While two of this Seal are on your Pact Page:", "Immune to Elemental Ailments", "-20% to Chaos Resistance"];
    long id = 100; SealItem Item(int kind, int rarity, string name, string type, string[] lines, int place = -1, bool known = true) => new(id++, place, kind, rarity, known, 83, name, type, lines);
    World.Seals = [Item(1, 2, "Wrath Vow", lesser, ["10% increased Chaos Damage", "11% increased Chaos Damage over Time", "+7% to Chaos Resistance", "5% chance to Poison on Hit"]), Item(1, 1, "Blighting Lesser Drake Seal of the Black Tongue", "", ["6% increased Chaos Damage", "5% chance to Poison on Hit"]),
        Item(1, 0, lesser, "", []), Item(2, 3, gate, "Greater Tortoise Seal", oath), Item(2, 3, gate, "Greater Tortoise Seal", oath), Item(2, 3, gate, "Greater Tortoise Seal", oath), Item(3, 3, "Codicil", "", [], known: false),
        Item(3, 3, "Unwritten Clause", "Codicil", ["Adds 2 Greater Seal Slots", "Adds 3 Lesser Seal Slots"]), Item(3, 3, "Unwritten Clause", "Codicil", ["Adds 1 Greater Seal Slot", "Adds 1 Lesser Seal Slot"])];
    FieldInfo F(string n) => typeof(PetShopTestClientMod).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!;
    (float X, float Y) Node(int arm, float angle, float away) { float a = (new[] { 150, -90, 30 }[arm] + angle) * MathF.PI / 180; return (1005 + away * MathF.Cos(a), 540 + away * MathF.Sin(a)); }
    void At(float x, float y) { var (px, py) = ((float, float))F("_pan").GetValue(mod)!; Move(x + px, y + py, false); }
    void Right(float x, float y) { At(x, y); overlay.Mouse = overlay.Mouse with { RightClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { RightClicked = false }; Run(0.4); }
    // The mod's own places of the menu's parts, so that a click lands where the player's would.
    (float X, float Y) InMenu(float x, float y) { object b = F("_menuBox").GetValue(mod)!; float P(string n) => (float)b.GetType().GetProperty(n)!.GetValue(b)!; return (P("X") + x, P("Y") + y); }
    void Menu(float x, float y, bool click) { var m = InMenu(x, y); if (click) Click(m.X, m.Y, false); else Move(m.X, m.Y, false); Run(0.3); }
    void Cell(int i, bool click) => Menu(24 + 82 * (i % 4) + 38, 248 + 82 * (i / 4) + 38, click);
    void Say(string at) => Console.WriteLine($"{at}: open {F("_sealPlace").GetValue(mod)}, on the page {string.Join(' ', World.Seals.Where(s => s.Place >= 0).Select(s => $"{s.Id}@{s.Place}"))}, passives {string.Join(",", ((int[])F("_pact").GetValue(mod)!).Skip(12))}, place {F("_place").GetValue(mod)}");
    World.Pets!(); Run(3); Click(130, 290, false); Run(0.3); Click(484, 158, false); Run(1); At(1000, 900); Run(0.3); Shot("e0_page");
    var n2 = Node(0, 51.2f, 290); var n0 = Node(0, 16, 290); var n5 = Node(0, 104, 290); var cod = Node(0, 32, 592);
    At(n2.X, n2.Y); Run(0.3); Shot("e1_hint"); Right(n2.X, n2.Y); Say("right click on a notable one"); Shot("e2_menu"); Cell(0, false); Shot("e3_item");
    World.Refuse = "At most 4 Greater Seals fit on the passives."; Cell(0, true); Run(0.2); Say("refused"); Shot("e4_refused"); World.Refuse = ""; Cell(0, true); Say("placed"); Run(1); Shot("e5_placed"); Menu(76, 126, false); Shot("e6_placed_item");
    Right(n0.X, n0.Y); Say("right click on another"); Shot("e7_lesser"); Cell(0, true); Say("placed"); Cell(0, true); Say("swapped"); Run(0.5); Menu(235, 153, false); Shot("e8_remove"); Menu(235, 153, true); Say("removed"); Cell(0, true); Say("placed again");
    World.Key(0x1B); Run(0.3); Say("escape closes the menu"); At(n0.X, n0.Y); Run(0.4); Shot("e9_sealed_passive");
    Right(n5.X, n5.Y); Cell(0, true); Say("the second oath"); Menu(76, 126, false); Shot("e10_two"); Click(1000, 1000, false); Run(0.3); Say("a click beside it closes it");
    // The Codicil, on the board moved to the right.
    F("_pan").SetValue(mod, (400f, 60f)); Run(0.1); At(cod.X, cod.Y); Run(0.3); Shot("e11_codicil_slot"); Right(cod.X, cod.Y); Say("the Codicil Slot"); Cell(0, false); Shot("e12_unidentified"); Cell(1, true); Say("a Codicil"); Run(0.6); Shot("e13_codicil"); World.Key(0x1B); Run(0.2);
    (float X, float Y) Slot(int j) { float a = (182 - 86 + 21.5f * j) * MathF.PI / 180; return (cod.X + 136 * MathF.Cos(a), cod.Y + 136 * MathF.Sin(a)); }
    var s0 = Slot(0); var s2 = Slot(4); Right(s0.X, s0.Y); Say("its first slot"); Cell(0, true); Right(s2.X, s2.Y); Say("its third slot"); Cell(0, true); World.Key(0x1B); Run(1); At(700, 1000); Run(0.4); Say("filled"); Shot("e14_filled");
    F("_pan").SetValue(mod, (0f, 0f)); Run(0.1); Right(Node(1, 32, 592).X, Node(1, 32, 592).Y); Cell(1, true); World.Key(0x1B); Run(0.8); At(Node(1, 32, 592).X, Node(1, 32, 592).Y); Run(0.4); Shot("e15_no_pet");
    F("_pan").SetValue(mod, (0f, 0f)); Click(1797, 368, false); Run(1.5); Shot("e16_reset"); At(n2.X, n2.Y); Run(0.4); Shot("e17_inactive");
    World.Free = false; Right(n2.X, n2.Y); Cell(0, true); Say("in a map nothing is sent"); Shot("e18_map"); World.Free = true; World.Key(0x1B); Right(n0.X, n0.Y); World.Key(0x1B); World.Answers = false; Right(n2.X, n2.Y); Menu(235, 153, true); Run(3.5); Shot("e19_no_answer"); World.Answers = true;
    World.Seals = [.. World.Seals, .. Enumerable.Range(0, 23).Select(i => Item(1, 2, "Oath " + i, lesser, ["+2% to Chaos Resistance"]))]; Right(n0.X, n0.Y); Run(0.3); overlay.Mouse = overlay.Mouse with { Wheel = -1 }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { Wheel = 0 }; Cell(15, false); Shot("e20_many");
    World.HearSeals!(new(true, null!, null!, null!, "")); World.HearSeals(new(true, [], [1], [], "")); Say("unsound messages change nothing"); World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.3); Say("back"); World.Key(0x1B); Run(0.3);
    Console.WriteLine($"closed: {overlay.Count()} images"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound") && !l.Contains(": frame") && !l.Contains("PetsWorn") && !l.Contains("\"Slots\"")) Console.WriteLine(l.Length > 200 ? l[..200] : l);
    return;
}
if (args.Contains("mythic")) // three Mythic Seals: their places, and the light that joins them
{
    long id = 100; SealItem Crown(int place = -1) => new(id++, place, 4, 3, true, 83, "Triune Oath: The Stolen Crown", "Mythic Seal", ["While three of this Seal are on your Pact Page:", "When you Kill a Rare monster, you gain its Modifiers for 60 seconds"]);
    SealItem Small(int place = -1) => new(id++, place, 1, 2, true, 83, "Wrath Vow", "Lesser Drake Seal", ["10% increased Chaos Damage"]);
    World.Seals = [Crown(), Crown(), Crown(), Small(), new(id++, -1, 2, 3, true, 83, "Twin Oath: The Sunken Gate", "Greater Tortoise Seal", ["While two of this Seal are on your Pact Page:", "Immune to Elemental Ailments", "-20% to Chaos Resistance"])];
    FieldInfo F(string n) => typeof(PetShopTestClientMod).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!;
    (float X, float Y) Node(int arm, float angle, float away) { float a = (new[] { 150, -90, 30 }[arm] + angle) * MathF.PI / 180; return (1005 + away * MathF.Cos(a), 540 + away * MathF.Sin(a)); }
    void Right((float X, float Y) p) { Move(p.X, p.Y, false); overlay.Mouse = overlay.Mouse with { RightClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { RightClicked = false }; Run(0.4); }
    void Cell(int i, bool click) { object b = F("_menuBox").GetValue(mod)!; float P(string n) => (float)b.GetType().GetProperty(n)!.GetValue(b)!; float x = P("X") + 24 + 82 * (i % 4) + 38, y = P("Y") + 248 + 38; if (click) Click(x, y, false); else Move(x, y, false); Run(0.3); }
    int Bells() => World.Log.Count(l => l.Contains("pact_mythic")); void Say(string at) => Console.WriteLine($"{at}: on the page {string.Join(' ', World.Seals.Where(s => s.Place >= 0).Select(s => $"{s.Kind}@{s.Place}"))}, joined {F("_crowned").GetValue(mod)}, bells {Bells()}, {overlay.Count()} images");
    void Close() { World.Key(0x1B); Run(0.2); }
    World.Pets!(); Run(1); Click(484, 158, false); Run(1); Click(1797, 368, false); Run(1.5); Click(1605, 368, false); Run(3.2); Say("nine passives");
    Right(Node(0, 51.2f, 290)); Cell(0, false); Shot("y1_menu"); Cell(0, true); Close(); Say("one"); Right(Node(0, 104, 290)); Cell(0, true); Close(); Run(0.5); Say("two"); Move(Node(0, 104, 290).X, Node(0, 104, 290).Y, false); Run(0.3); Shot("y2_two");
    Right(Node(0, 16, 290)); Run(0.2); Shot("y3_small_place"); Close(); Right(Node(0, 60, 430)); Cell(0, true); World.Key(0x1B); Move(1500, 900, false);
    for (int i = 0; i < 7; i++) { Run(0.25); Shot("z" + i); } Say("three"); Run(4); Shot("y4_calm"); Move(Node(0, 60, 430).X, Node(0, 60, 430).Y, false); Run(0.4); Shot("y5_tip");
    Close(); Close(); World.Pets!(); Run(1); Click(484, 158, false); Run(0.8); Shot("y6_opened_again"); Say("opened again: no new bell");
    World.Seals = [.. World.Seals.Select(s => s.Place == 8 ? s with { Place = -1 } : s)]; World.Seal(new SealsAsk()); Run(0.3); Say("one taken out"); World.Seals = [.. World.Seals.Select(s => s.Kind == 4 && s.Place < 0 ? s with { Place = 8 } : s)]; World.Seal(new SealsAsk()); Run(0.3); Say("back again");
    Close(); Close(); Close(); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound")) Console.WriteLine(l);
    return;
}
if (args.Contains("film")) // plays the Pact Page and its Seals with a cursor and captions; raw pictures of 30 a second go to the standard output
{
    using Stream film = Console.OpenStandardOutput();
    string extra = args[^1];
    var cursor = Png.Load(File.ReadAllBytes(Path.Combine(extra, "cursor.png"))); var ring = Png.Load(File.ReadAllBytes(Path.Combine(extra, "ring.png")));
    var captions = Enumerable.Range(0, 10).Select(i => Png.Load(File.ReadAllBytes(Path.Combine(extra, $"c{i}.png")))).ToArray();
    long id = 100; SealItem Item(int kind, int rarity, string name, string type, params string[] lines) => new(id++, -1, kind, rarity, true, 83, name, type, lines);
    SealItem Gate() => Item(2, 3, "Twin Oath: The Sunken Gate", "Greater Tortoise Seal", "While two of this Seal are on your Pact Page:", "Immune to Elemental Ailments", "-20% to Chaos Resistance");
    World.Seals = [Item(1, 2, "Wrath Vow", "Lesser Drake Seal", "10% increased Chaos Damage", "11% increased Chaos Damage over Time", "+7% to Chaos Resistance", "5% chance to Poison on Hit"),
        Item(1, 2, "Dusk Pledge", "Lesser Drake Seal", "8% increased Chaos Damage", "5% increased maximum Life", "+6% to Chaos Resistance"), Item(1, 1, "Vivid Lesser Drake Seal of Exile", "", "5% increased maximum Life", "+7% to Chaos Resistance"),
        Gate(), Gate(), Item(3, 3, "Unwritten Clause", "Codicil", "Adds 2 Greater Seal Slots", "Adds 3 Lesser Seal Slots")];
    FieldInfo F(string n) => typeof(PetShopTestClientMod).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!;
    (float X, float Y) Node(int arm, float angle, float away) { float a = (new[] { 150, -90, 30 }[arm] + angle) * MathF.PI / 180; var (px, py) = ((float, float))F("_pan").GetValue(mod)!; return (1005 + px + away * MathF.Cos(a), 540 + py + away * MathF.Sin(a)); }
    (float X, float Y) InMenu(float x, float y) { object b = F("_menuBox").GetValue(mod)!; float P(string n) => (float)b.GetType().GetProperty(n)!.GetValue(b)!; return (P("X") + x, P("Y") + y); }
    float cx = 1500, cy = 860, ringAt = 9, fade = 0; int caption = -1; bool right = false, held = false;
    void Blend((int W, int H, byte[] D) p, float x, float y, float scale, float alpha, float r = 1, float g = 1, float b = 1)
    {
        int w = (int)(p.W * scale), h = (int)(p.H * scale);
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            int px = (int)x + i, py = (int)y + j, from = (Math.Min(p.H - 1, (int)(j / scale)) * p.W + Math.Min(p.W - 1, (int)(i / scale))) * 4, to = (py * W + px) * 4;
            if (px < 0 || py < 0 || px >= W || py >= H) continue;
            float a = p.D[from + 3] / 255f * alpha; byte[] s = overlay.Screen;
            s[to] = (byte)(s[to] * (1 - a) + p.D[from] * r * a); s[to + 1] = (byte)(s[to + 1] * (1 - a) + p.D[from + 1] * g * a); s[to + 2] = (byte)(s[to + 2] * (1 - a) + p.D[from + 2] * b * a);
        }
    }
    void Frame()
    {
        overlay.Mouse = new OverlayCanvasInput(cx, cy, 0, 0, 0, W, H, true, false, false, held);
        World.Frame(1 / 60f); overlay.Draw(false); World.Frame(1 / 60f); overlay.Draw(true);
        ringAt += 1 / 30f; fade = Math.Min(1, fade + 1 / 9f);
        if (caption >= 0) Blend(captions[caption], 410, 990, 1, fade);
        if (ringAt < 0.45f) { float t = ringAt / 0.45f, z = 0.18f + 0.34f * t; Blend(ring, cx - 100 * z, cy - 100 * z, z, 1 - t, 1, right ? 0.55f : 0.95f, right ? 0.25f : 0.75f); } // a right click is orange
        Blend(cursor, cx - 2, cy - 2, 1, 1);
        film.Write(overlay.Screen);
    }
    void Hold(double s) { for (int i = 0; i < s * 30; i++) Frame(); }
    void Go((float X, float Y) to, double s = 0.6) { float x = cx, y = cy; int n = (int)(s * 30); for (int i = 1; i <= n; i++) { float t = i / (float)n; t = t * t * (3 - 2 * t); cx = x + (to.X - x) * t; cy = y + (to.Y - y) * t; Frame(); } }
    void Press(bool r) { ringAt = 0; right = r; overlay.Mouse = new OverlayCanvasInput(cx, cy, 0, 0, 0, W, H, true, !r, r, false); overlay.Draw(false); }
    void Say(int c) { caption = c; fade = 0; }
    (float, float) Cell(int i) => InMenu(24 + 82 * i + 38, 248 + 38);
    void Place((float, float) node, int cell, double read, bool shut = true) { Go(node); Hold(0.2); Press(true); Hold(0.5); Go(Cell(cell), 0.5); Hold(read); Press(false); Hold(0.9); if (shut) { World.Key(0x1B); Hold(0.2); } }

    World.Pets!(); Run(1); Click(484, 158, false); Run(1); Click(1797, 368, false); Run(1.5);
    Say(0); Hold(2.4);
    Say(1); Go((1605, 368), 0.7); Press(false); Hold(1); Go((1500, 860), 0.8); Hold(3.6);
    Say(2); Go(Node(0, 51.2f, 290), 0.8); Hold(1.8);
    Say(3); Press(true); Hold(1.6); Go(Cell(0), 0.6); Hold(2);
    Say(4); Press(false); Hold(1.6); World.Key(0x1B); Hold(1);
    Say(5); Place(Node(0, 104, 290), 0, 0.5, false); Go(InMenu(76, 126)); Hold(2.4); World.Key(0x1B); Hold(0.2);
    Say(6); Place(Node(0, 16, 290), 0, 1.8); Go((760, 900), 0.4); Hold(0.4);
    Say(7); Go((700, 760), 0.4); Press(false); held = true; Go((1090, 790), 1.1); held = false; Hold(0.6);
    Go(Node(0, 32, 592)); Hold(0.8); Press(true); Hold(0.5); Go(Cell(0), 0.5); Hold(1.6); Press(false); Say(8); Hold(1.6); World.Key(0x1B); Hold(0.8);
    // Its places stand 43 degrees apart; the two last are for Lesser Seals here.
    (float X, float Y) Slot(int i) { var c = Node(0, 32, 592); float a = (182 - 86 + 43 * i) * MathF.PI / 180; return (c.X + 136 * MathF.Cos(a), c.Y + 136 * MathF.Sin(a)); }
    Place(Slot(3), 0, 0.5); Place(Slot(4), 0, 0.5); Go((820, 900), 0.6); Hold(1.2);
    Say(9); Hold(2.8);
    Console.Error.WriteLine($"on the page: {string.Join(' ', World.Seals.Where(s => s.Place >= 0).Select(s => $"{s.Name}@{s.Place}"))}"); mod.Unload();
    return;
}
if (args.Contains("board"))
{
    FieldInfo F(string n) => typeof(PetShopTestClientMod).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!;
    string State() => $"pan {F("_pan").GetValue(mod)}, passives {string.Join(",", ((int[])F("_pact").GetValue(mod)!).Skip(12))}";
    void Drag(float x0, float y0, float x1, float y1) { Click(x0, y0, false); for (int i = 1; i <= 20; i++) { Move(x0 + (x1 - x0) * i / 20, y0 + (y1 - y0) * i / 20, false); overlay.Mouse = overlay.Mouse with { IsDragging = true }; Run(0.016); } }
    void LetGo() { overlay.Mouse = overlay.Mouse with { IsDragging = false }; }
    World.Pets!(); Run(1); Click(484, 158, false); Run(1); Move(1005, 900, false); Run(0.3); Shot("g0_page"); Console.WriteLine(State());
    Drag(1450, 900, 1650, 800); Shot("g1_dragging"); Console.WriteLine("dragged 200, -100: " + State()); LetGo(); Run(1); Console.WriteLine("glided on: " + State());
    Drag(1450, 900, 1450, 900); LetGo(); Run(0.5); Console.WriteLine("held still: " + State());
    Drag(300, 400, 600, 400); LetGo(); Run(0.3); Console.WriteLine("from the left window: " + State()); Drag(1005, 540 - 96, 1200, 400); LetGo(); Run(0.3); Console.WriteLine("from a pet's place: " + State());
    World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.2); World.Pets!(); Run(1); Click(484, 158, false); Run(0.5); Console.WriteLine("opened again: " + State());
    Click(431, 220, false); Run(0.12); Shot("g2_folding"); Run(0.5); Click(1495, 220, false); Run(0.6); Move(1005, 900, false); Run(0.2); Shot("g3_both_folded");
    Drag(900, 900, -900, 2000); LetGo(); Run(1); Shot("g4_far_left"); Console.WriteLine("far: " + State()); Drag(900, 900, 2900, -900); LetGo(); Run(1); Shot("g5_far_right"); Console.WriteLine("far back: " + State());
    float a = (150 + 16) * MathF.PI / 180, nx = 1005 + 290 * MathF.Cos(a) + 420, ny = 540 + 290 * MathF.Sin(a) - 270; Move(nx, ny, false); Run(0.3); Shot("g6_tip_when_moved"); Click(nx, ny, false); Run(0.4); Console.WriteLine("passive clicked when moved: " + State());
    Move(1500, 960, false); overlay.Mouse = overlay.Mouse with { LeftClicked = true, DoubleClicked = true }; overlay.Draw(false); Move(1500, 960, false); Run(1.2); Console.WriteLine("double click: " + State());
    Click(17, 220, false); Run(0.5); Click(1903, 220, false); Run(0.5); Shot("g7_unfolded"); Click(1797, 368, false); Run(0.5); Console.WriteLine("reset: " + State());
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound")) Console.WriteLine(l);
    return;
}
if (args.Contains("word"))
{
    void Rows(string at) => Console.WriteLine($"{at}: {overlay.Count()} images");
    World.Pets!(); Run(1); Click(130, 290, false); Run(9); Rows("drake"); Move(1370, 376, false); Run(0.3); Shot("w1_hover"); Click(1370, 376, false); Run(0.3); Shot("w2_open"); Click(1370, 376, false); Run(0.2); Rows("clicked again");
    Click(1370, 376, false); Run(0.2); Click(900, 900, false); Run(0.2); Rows("clicked beside"); Click(1370, 376, false); Run(0.2); World.Key(0x1B); Run(0.3); Rows("escape closes only the window");
    Click(290, 778, false); Run(0.4); Shot("w3_effects"); Click(1413, 528, false); Run(0.3); Shot("w3b_effects_word"); World.Key(0x1B); Run(0.1); Rows("escape in effects"); World.Key(0x1B); Run(0.2); Click(484, 158, false); Run(0.5); Rows("pact"); Click(148, 732, false); Move(150, 733, false); Run(0.3); Shot("w4_pact_word"); World.Key(0x1B); Run(0.2); Rows("escape");
    Click(1605, 368, false); Run(3.2); float g = 182 * MathF.PI / 180; Move(1005 + 430 * MathF.Cos(g), 540 + 430 * MathF.Sin(g), false); Run(0.3); Shot("w5_main_tip"); World.Key(0x1B); Run(0.3); Click(130, 600, false); Run(1); Shot("w6_drop_pet");
    World.Key(0x1B); Run(0.2); Rows("closed"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound")) Console.WriteLine(l);
    return;
}
if (args.Contains("buff"))
{
    void Point(float x, float y, bool over) => overlay.Mouse = new OverlayCanvasInput(x, y, 0, 0, 0, W, H, over, false, false, false);
    void Rows(string at) => Console.WriteLine($"{at}: {overlay.Count()} images");
    Point(900, 900, false); Run(0.5); Rows("before the server's word"); World.Panels = GamePanel.Hud | GamePanel.Stash | GamePanel.CraftingBench; World.Hear!(new(1)); World.Buffs = 0; Run(0.5); Rows("stash wrongly reported open from the start"); World.Panels = GamePanel.Hud; Run(0.5); Shot("i1_alone"); World.Buffs = 60; Run(1); Shot("i1b_sixty_buffs"); World.Buffs = 12; Run(1); Shot("i2_after_nine"); Point(900, 50, true); Run(0.4); Shot("i3_tip"); World.Hear(new(6)); Run(0.2); Shot("i4_tip_level6"); Point(900, 900, false); Run(0.4); Rows("mouse away");
    World.Panels = GamePanel.Stash; Run(0.7); Rows("stash open"); World.Panels = GamePanel.Inventory; Run(0.7); Rows("inventory open"); World.Hear(new(0)); Run(0.1); Rows("buff gone"); World.Hear(new(6)); Run(0.4);
    World.Pets!(); Run(1); Click(130, 290, false); Run(5); World.Log.Clear(); for (int i = 0; i < 6; i++) { Click(1324, 160, false); Run(0.3); Shot("i5_level" + (i + 2)); }
    Click(484, 158, false); Run(0.5); Click(1797, 368, false); Run(0.3); Click(1605, 368, false); Run(0.3); World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.2); World.Key(0x1B); Run(0.3); Rows("window closed");
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound")) Console.WriteLine(l);
    return;
}
if (args.Contains("battle"))
{
    World.Pets!(); Run(2); Click(130, 290, false); Run(args.Contains("long") ? 16 : 11); Shot("b1_drake");
    Click(446, 290, false); Run(0.6); Shot("b2_battle_list"); Click(130, 290, false); Run(0.6); Shot("b3_drake_in_list"); World.Key(0x1B); Run(0.3);
    Click(290, 778, false); Run(0.4); Shot("b4_effects"); World.Key(0x1B); Run(0.3); Click(130, 600, false); Run(3); Shot("b5_drop_again");
    Click(450, 69, false); Run(0.4); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("drakeshop"))
{
    World.Menu!(); Run(1.2); Click(150, 511, true); Run(0.8); Shot("d1_banner"); Move(1246, 783, true); Run(0.3); Shot("d2_hover");
    Click(1246, 783, true); Run(0.05); Shot("d3_loading"); Run(11); Shot("d4_preview"); Click(1370, 376, false); Run(0.3); Shot("d4b_word"); World.Key(0x1B); Run(0.2); Shot("d4c_escape_closed_word"); Click(250, 69, false); Run(1.5); Shot("d5_replayed"); Click(110, 69, false); Run(0.3);
    // Leave a preview while it still loads, open another one: the second must show.
    Click(150, 237, true); Run(0.6); Click(1246, 783, true); Run(0.02); World.Key(0x1B); Click(150, 511, true); Run(0.6); Click(1246, 783, true); Run(4); Shot("d6_after_fast_switch"); Click(110, 69, false); Run(0.3);
    World.Log.Clear(); Click(150, 783, true); for (int i = 0; i < 60 && !World.Log.Any(l => l.StartsWith("sound")); i++) Run(0.1); Console.WriteLine($"my pets: first sound after {World.Log.Count} lines, {World.Log.LastOrDefault()}"); Run(1); Shot("d7_my_pets"); World.Key(0x1B); Run(0.4);
    // The deck holds every card once, so the drake turns up within as many draws as there are cards.
    for (int i = 0; i < 9 && args.Contains("draw"); i++) { World.Log.Clear(); Click(900, 940, true); Run(5.5); Click(110, 69, false); Shot("e" + i); World.Key(0x1B); Run(0.3); Console.WriteLine($"draw {i}: " + World.Log.FirstOrDefault(l => l.Contains(": frame"))); }
    if (args.Contains("draw")) { Click(1200, 940, true); Run(1); Click(1835, 62, false); Run(2.5); Shot("f_ten"); World.Key(0x1B); Run(0.2); }
    World.Key(0x1B); Run(0.2); Console.WriteLine($"after closing: {overlay.Textures.Count} textures left");
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("brideshop")) // the ninth banner, its preview to the loop, and back
{
    World.Menu!(); Run(1.2); Click(150, 661, true); Run(0.8); Move(150, 723, true); Run(0.3); Shot("r1_banner"); Click(1246, 783, true); Run(2.1); Shot("r2_preview"); Run(5.4); Shot("r3_doll"); Run(6); Shot("r4_loop");
    Click(110, 69, false); Run(0.3); Shot("r5_back"); World.Key(0x1B); Run(0.2);
    Console.WriteLine($"after closing: {overlay.Textures.Count} textures left"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("bridepets")) // the list of drop pets, her panel, and what she adds to the effects of all
{
    World.Pets!(); Run(1); Click(450, 600, false); Run(1); Click(1780, 757, false); Run(1.2); Shot("q1_list"); Click(130, 895, false); Run(11); Shot("q2_shown"); Click(1780, 893, false); Run(0.5); Shot("q3_equipped");
    Click(290, 818, false); Run(0.4); Shot("q4_effects"); World.Key(0x1B); Run(0.3); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("wardshop"))
{
    World.Menu!(); Run(1.2); Shot("t0_shop"); Click(150, 651, true); Run(0.8); Move(150, 721, true); Run(0.3); Shot("t1_banner"); Click(1246, 783, true); Run(2.1); Shot("t2_arrow"); Run(6.4); Shot("t3_meteor"); Run(6.6); Shot("t4_preview");
    Click(1370, 376, false); Run(0.3); Shot("t5_word"); World.Key(0x1B); Run(0.2); Click(110, 69, false); Run(0.3); Shot("t6_back"); World.Key(0x1B); Run(0.2);
    Console.WriteLine($"after closing: {overlay.Textures.Count} textures left"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("wardpets"))
{
    World.Pets!(); Run(1); Click(446, 290, false); Run(12); Shot("w1_tortoise"); for (int i = 0; i < 4; i++) { Click(1324, 160, false); Run(0.15); } Click(1370, 376, false); Run(0.3); Shot("w2_level5_word"); Click(1370, 376, false); Click(1324, 160, false); Run(0.2); Shot("w3_level6");
    Click(290, 778, false); Run(0.4); Shot("w4_effects"); World.Key(0x1B); Run(0.3);
    float X(float a, float r) => 1005 + r * MathF.Cos((a - 90) * MathF.PI / 180);
    float Y(float a, float r) => 540 + r * MathF.Sin((a - 90) * MathF.PI / 180);
    Click(484, 158, false); Run(1); Click(1797, 368, false); Run(0.6); Move(X(120 + 32, 430), Y(120 + 32, 430), false); Run(0.3); Shot("w5_main_tip"); Click(X(120 + 32, 430), Y(120 + 32, 430), false); Run(3.6); Shot("w6_path_lit");
    Move(X(120 + 60, 430), Y(120 + 60, 430), false); Run(0.3); Shot("w7_notable"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("lionshop"))
{
    World.Menu!(); Run(1.2); Shot("l0_shop"); Click(150, 581, true); Run(0.8); Move(900, 60, true); Run(0.2); Shot("l1_banner"); Click(1246, 783, true); Run(3.2); Shot("l2_flurry"); Run(8.5); Shot("l3_preview");
    Click(1370, 376, false); Run(0.3); Shot("l4_word"); World.Key(0x1B); Run(0.2); Click(110, 69, false); Run(0.3); Click(150, 721, true); Run(0.8); Shot("l5_common_stock");
    World.Key(0x1B); Run(0.2); Console.WriteLine($"after closing: {overlay.Textures.Count} textures left"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("lionpets"))
{
    World.Pets!(); Run(1); Click(290, 290, false); Run(10); Shot("k1_lion"); for (int i = 0; i < 4; i++) { Click(1324, 160, false); Run(0.15); } Click(1370, 376, false); Run(0.3); Shot("k2_level5_word"); Click(1370, 376, false); Click(1324, 160, false); Run(0.2); Shot("k3_level6");
    Click(290, 778, false); Run(0.4); Shot("k4_effects"); Click(1410, 529, false); Run(0.3); Shot("k4b_drake_word"); Click(1410, 629, false); Run(0.3); Shot("k4c_lion_word"); Click(1700, 700, false); Run(0.3); Shot("k4d_closed"); World.Key(0x1B); Run(0.3);
    float X(float a, float r) => 1005 + r * MathF.Cos((a - 90) * MathF.PI / 180);
    float Y(float a, float r) => 540 + r * MathF.Sin((a - 90) * MathF.PI / 180);
    Click(484, 158, false); Run(1); Move(X(0, 112), Y(0, 112), false); Run(0.3); Shot("k5_pact"); Click(1797, 368, false); Run(0.6); Move(X(32, 430), Y(32, 430), false); Run(0.3); Shot("k6_main_tip"); Click(X(32, 430), Y(32, 430), false); Run(3.6); Shot("k7_path_lit");
    Move(X(60, 430), Y(60, 430), false); Run(0.3); Shot("k8_notable"); Click(1605, 368, false); Move(1700, 900, false); Run(3.6); Shot("k9_both_paths"); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("pets2"))
{
    World.Menu!(); Run(1); for (int i = 0; i < 3; i++) { Click(1200, 940, true); Run(1); Click(1835, 62, false); Run(0.3); World.Key(0x1B); Run(0.3); }
    World.Key(0x1B); World.Pets!(); Run(2); Click(450, 600, false); Run(1.5); Click(446, 497, false); Run(1.2); Shot("n1_raven");
    Click(1780, 652, false); Run(0.5); Shot("n2_raven_equipped"); Click(290, 778, false); Run(0.4); Shot("n3_effects"); Move(1780, 1020, false); Run(0.3); Click(1780, 1020, false); Run(0.3);
    Click(1600, 652, false); Run(0.3); Click(130, 300, false); Run(0.5); Click(1780, 652, false); Run(0.3); Click(290, 300, false); Run(0.5); Click(1780, 652, false); Run(0.5); Shot("n4_all_off");
    World.Key(0x1B); Run(0.2); Console.WriteLine($"closed with nothing equipped: draws {overlay.Count()} images"); World.Pets!(); Run(1); Shot("n5_open_empty");
    Click(450, 69, false); mod.Unload(); Console.WriteLine($"unloaded while a pet was loading: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) if (!l.StartsWith("sound") && !l.Contains(": frame")) Console.WriteLine(l);
    return;
}
World.Menu!(); Run(1.2); Shot("1_shop");
Move(900, 940, true); Run(0.4); Shot("2_hover");
Click(150, 441, true); Run(0.8); Shot("3_breach");
Click(1246, 783, true); Run(1.6); Shot("p1_burst"); Run(6.5); Shot("p2_looping"); Move(1550, 300, false);
Move(250, 69, false); Run(0.3); Shot("p3_replay_hover"); Click(250, 69, false); Run(1.0); Shot("p4_replayed");
Click(110, 69, false); Run(0.3); Shot("p5_back_in_shop");
foreach ((int tab, string name) in new[] { (231, "abyss"), (301, "madness"), (371, "oversoul") })
{
    Click(150, tab, true); Run(0.8); Shot("v_" + name + "_shop");
    Click(1246, 783, true); Run(2.2); Shot("v_" + name + "_burst"); Run(9.5); Shot("v_" + name + "_loop");
    Click(110, 69, false); Run(0.3);
}
Click(900, 940, true); Run(1.6); Shot("4_dealt");
Run(6); Move(1500, 940, false); Run(0.4); Shot("5_single");
Click(1500, 940, false); Run(0.6); Console.WriteLine("continue draws again: " + (World.Log.Count(l => l.Contains(": frame")) >= 1));
World.Key(0x1B); Run(0.3); Shot("6_escape_to_shop");
Click(1200, 940, true); Run(1.5); Shot("7_ten");
Click(1835, 62, false); Run(1.0); Shot("8_dealing"); Run(1.5); Shot("9_summary");
Move(400, 640, false); Run(0.4); Shot("10_hover_card");
Click(400, 940, false); Run(0.3);
World.Key(0x1B); Run(0.1); Console.WriteLine($"after closing: {overlay.Textures.Count} textures left, draws {overlay.Count()} images");
mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left");
foreach (string l in World.Log) Console.WriteLine(l);

static class World
{
    public static FakeOverlay Overlay = null!;
    public static string Dir = "";
    public static Action? Menu, Pets; public static int Buffs; public static GamePanel Panels; public static Action<Vaalytics.Mods.PetShopTest.PetBuffs>? Hear;
    public static Action<AreaEventArgs>? Entered;
    public static bool Answers = true;
    public static Vaalytics.Mods.PetShopTest.PetsPlans Saved = Vaalytics.Mods.PetShopTest.PetsPlans.New();
    public static Action<Vaalytics.Mods.PetShopTest.PetsPlans>? HearPlans; public static Action<Vaalytics.Mods.PetShopTest.PetsTrigger>? HearTrigger;
    public static string? Typed; public static bool Submit;
    public static (byte, byte, byte, byte) Ground; // what lies under the pictures: nothing, or a colour like the game's
    public static Action<Vaalytics.Mods.PetShopTest.HollowState>? HearHollow; public static bool NoPlace;
    // A server half's Seals, as far as the window needs them; the real rules are tested in servertest.
    public static Action<Vaalytics.Mods.PetShopTest.SealsState>? HearSeals; public static List<Vaalytics.Mods.PetShopTest.SealItem> Seals = []; public static bool Free = true; public static string Refuse = "";
    public static void Seal(object wish)
    {
        string refused = "";
        if (wish is Vaalytics.Mods.PetShopTest.SealPut or Vaalytics.Mods.PetShopTest.SealTake) refused = Refuse;
        if (refused == "" && wish is Vaalytics.Mods.PetShopTest.SealPut put) Seals = [.. Seals.Select(s => s.Id == put.Id ? s with { Place = put.Place } : s.Place == put.Place ? s with { Place = -1 } : s)];
        if (refused == "" && wish is Vaalytics.Mods.PetShopTest.SealTake take) Seals = [.. Seals.Select(s => s.Place == take.Place ? s with { Place = -1 } : s)];
        int Slots(int arm, string word) => Seals.Where(s => s.Place == 27 + arm).SelectMany(s => s.Lines).Where(l => l.Contains(word)).Sum(l => l[5] - '0');
        var state = new Vaalytics.Mods.PetShopTest.SealsState(Free, [.. Seals], [Slots(0, "Greater"), Slots(1, "Greater"), Slots(2, "Greater")], [Slots(0, "Lesser"), Slots(1, "Lesser"), Slots(2, "Lesser")], refused);
        Queue.Enqueue(() => HearSeals!(state));
    }
    public static Action<Vaalytics.Mods.PetShopTest.CubeState>? HearCube; public static Action<Vaalytics.Mods.PetShopTest.CubeShut>? HearShut; public static Action<object>? SendCube; public static Action<Vaalytics.Mods.PetShopTest.ShopState>? HearShop; public static Action<Vaalytics.Mods.PetShopTest.ShopShut>? HearShopShut; public static Action<object>? SendShop; public static byte[]? Backdrop; public static Action<string>? Left; public static readonly HashSet<int> Playing = []; public static int Channel;
    public static readonly List<string> Log = [];
    public static readonly List<Action<float>> Frames = [];
    public static Action<KeyEventArgs>? Keys;
    public static readonly Queue<Action> Queue = new();
    public static void Frame(float s) { while (Queue.TryDequeue(out Action? a)) a(); foreach (Action<float> f in Frames.ToArray()) f(s); }
    public static void Key(int vk) => Keys?.Invoke(new KeyEventArgs(vk, KeyModifiers.None, true));
}

/// <summary>Stands in for the LECE services: answers what the mod uses, gives other fakes for service properties.</summary>
class Fake : DispatchProxy
{
    public static T Of<T>() where T : class => (T)Make(typeof(T));
    static object Make(Type t) => typeof(DispatchProxy).GetMethods().First(m => m.Name == "Create" && m.GetGenericArguments().Length == 2).MakeGenericMethod(t, typeof(Fake)).Invoke(null, null)!;
    readonly Dictionary<string, object> _made = [];
    protected override object? Invoke(MethodInfo? m, object?[]? a)
    {
        Type r = m!.ReturnType;
        switch (m.Name)
        {
            case "get_Overlay": return World.Overlay;
            case "get_ModDirectory": return World.Dir;
            case "get_SdkVersion": return r == typeof(string) ? "sim" : new Version(1, 8, 0);
            case "RegisterHudMenuEntry": if ((string)a![0]! == "my-pets") World.Pets = (Action)a[3]!; else World.Menu = (Action)a[3]!; return Make(r);
            case "add_Frame": World.Frames.Add((Action<float>)a![0]!); return null;
            case "remove_Frame": World.Frames.Remove((Action<float>)a![0]!); return null;
            case "OnKey": World.Keys = (Action<KeyEventArgs>)a![0]!; return Make(r);
            case "get_IsHandshakeComplete": return true;
            case "GetBuffs": return Enumerable.Range(0, World.Buffs).Select(i => new ActiveBuffInfo("b" + i, "", 0, 0, 0, 1, 0, 0, (ushort)i, 0, 0, i % 4 == 3, i % 4 == 2, false, false)).ToArray();
            case "get_ActivePanels": return World.Panels;
            case "OnGameThread":
                if (a![0] is Action<Vaalytics.Mods.PetShopTest.PetBuffs> buffs) World.Hear = buffs;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.PetsPlans> plans) World.HearPlans = plans;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.SealsState> seals) World.HearSeals = seals;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.PetsTrigger> trigger) World.HearTrigger = trigger;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.HollowState> hollow) World.HearHollow = hollow;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.CubeState> cube) World.HearCube = cube;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.CubeShut> shut) World.HearShut = shut;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.ShopState> trade) World.HearShop = trade;
                if (a[0] is Action<Vaalytics.Mods.PetShopTest.ShopShut> closed) World.HearShopShut = closed;
                return Make(r);
            case "get_CurrentAreaId": return "Hideout";
            case "GetEntityPosition": return new WorldPosition3D(1, 2, 3);
            case "GetLocalPlayer": return null;
            case "TryWorldToScreen": if (World.NoPlace) { a![^2] = 0f; a[^1] = 0f; return false; } a![^2] = World.Overlay.GetState().DisplayWidth * 0.62f; a[^1] = World.Overlay.GetState().DisplayHeight * 0.6f; return true;
            case "add_AreaLeft": World.Left = (Action<string>)a![0]!; return null;
            case "IsChannelPlaying": return World.Playing.Contains((int)a![0]!);
            case "StopChannel": World.Playing.Remove((int)a![0]!); return null;
            case "add_AreaEntered": World.Entered = (Action<AreaEventArgs>)a![0]!; return null;
            case "Send":
                if (a![0] is Vaalytics.Mods.PetShopTest.SealsAsk or Vaalytics.Mods.PetShopTest.SealPut or Vaalytics.Mods.PetShopTest.SealTake && World.Answers) World.Seal(a[0]!);
                if (a![0] is Vaalytics.Mods.PetShopTest.PetsAsk && World.Answers) World.Queue.Enqueue(() => World.HearPlans!(World.Saved));
                if (a[0] is Vaalytics.Mods.PetShopTest.CubeAsk or Vaalytics.Mods.PetShopTest.CubeWish) World.SendCube?.Invoke(a[0]!);
                if (a[0] is Vaalytics.Mods.PetShopTest.ShopAsk or Vaalytics.Mods.PetShopTest.ShopBuy or Vaalytics.Mods.PetShopTest.ShopRefresh) World.SendShop?.Invoke(a[0]!);
                if (a[0] is Vaalytics.Mods.PetShopTest.PetsPlans saved) World.Saved = saved;
                World.Log.Add("sent " + System.Text.Json.JsonSerializer.Serialize(a![0])); return null;
            case "RunOnGameThread": World.Queue.Enqueue((Action)a![0]!); return null;
            case "PlaySoundFile": World.Log.Add($"sound {a![0]}"); if (!File.Exists(Path.Combine(World.Dir, "files", (string)a[0]!))) World.Log.Add("MISSING SOUND " + a[0]); World.Playing.Add(++World.Channel); return World.Channel;
            case "Info" or "Warn" or "Error" or "Debug": World.Log.Add($"{m.Name} {a![0]}"); return null;
            case "Show": World.Log.Add($"TOAST {a![1]}"); return 0ul;
        }
        if (r == typeof(void)) return null;
        if (r.IsInterface) return _made.TryGetValue(m.Name, out object? v) ? v : _made[m.Name] = Make(r);
        return r.IsValueType ? Activator.CreateInstance(r) : null;
    }
}

partial class FakeDraw(FakeOverlay o) : IOverlayDraw
{
    public OverlayInputTextResult InputText(string label, ref string value, string? hint = null, int maxLength = 512, OverlayInputTextFlags flags = OverlayInputTextFlags.None, bool forceSetBuffer = false)
    {
        bool changed = World.Typed is { } t && t != value && !forceSetBuffer, submit = World.Submit;
        if (changed) { value = World.Typed!; World.Typed = null; }
        World.Submit = false;
        return new(changed && !submit, submit, false, 0);
    }
    public OverlayState State => o.GetState();
    public float Scale => 1;
    public OverlayCanvasInput BeginCanvas(string id, float width, float height, uint backgroundAbgr) { o.Clip = (_x, _y, _x + width, _y + height); return o.Mouse; }
    // As in LECE: a canvas starts at its window's corner, its pictures are placed from there and cut off at its edges.
    float _x, _y;
    public void SetNextWindowPos(float x, float y, OverlayCond cond = OverlayCond.FirstUseEver, float pivotX = 0f, float pivotY = 0f) => (_x, _y) = (x, y);
    public void CanvasRect(float x0, float y0, float x1, float y1, uint abgr, bool filled = false, float thickness = 1f) => o.Fill(_x + x0, _y + y0, _x + x1, _y + y1, abgr);
    public void CanvasImage(OverlayTextureHandle t, float x0, float y0, float x1, float y1, uint tint = 0xFFFFFFFFu, float u0 = 0f, float v0 = 0f, float u1 = 1f, float v1 = 1f) => o.Paint(t, _x + x0, _y + y0, _x + x1, _y + y1, tint, u0, v0, u1, v1);
}

partial class FakeOverlay(int w, int h) : IOverlayService
{
    public readonly Dictionary<uint, (int W, int H, byte[] Data)> Textures = [];
    public readonly byte[] Screen = new byte[w * h * 4];
    public OverlayCanvasInput Mouse;
    public int Calls;
    public (float X0, float Y0, float X1, float Y1) Clip;
    readonly List<(int Priority, Action<IOverlayDraw> Draw)> _draw = []; uint _next; bool _paint;
    public bool IsAvailable => true;
    public bool IsVisible { get; set; }
    public OverlayConfig Config => new();
    public IReadOnlyList<OverlayRegisteredTab> RegisteredTabs => [];
    public int ControlPort => 0;
#pragma warning disable CS0067
    public event Action<bool>? VisibilityChanged; public event Action? SnapshotRequested; public event Action<OverlayShortcut>? ShortcutPressed; public event Action<ushort>? PassthroughHotkeyPressed; public event Action<ushort>? HotkeyCaptured;
#pragma warning restore CS0067
    public OverlayState GetState() => OverlayState.Empty with { DisplayWidth = (uint)w, DisplayHeight = (uint)h };
    public IDisposable RegisterRenderer(string id, Action<IOverlayDraw> onDraw, int priority = 0, bool drawWhenHidden = false) { _draw.Add((priority, onDraw)); _draw.Sort((p, q) => p.Priority.CompareTo(q.Priority)); return Fake.Of<IDisposable>(); }
    public OverlayTextureHandle CreateOrUpdateTexture(uint tw, uint th, ReadOnlySpan<byte> rgba, OverlayTextureHandle existing = default)
    {
        // As LECE's OverlayService does.
        if (tw is 0 or > 4096 || th is 0 or > 4096) throw new ArgumentOutOfRangeException(nameof(tw), $"Texture dimensions must be in 1..4096, not {tw} x {th}.");
        if (rgba.Length < tw * th * 4) throw new ArgumentException($"{rgba.Length} bytes are too few for {tw} x {th}.", nameof(rgba));
        uint id = existing.IsValid ? existing.Id : ++_next;
        if (!Textures.TryGetValue(id, out var t) || t.Data.Length != tw * th * 4) t.Data = new byte[tw * th * 4];
        rgba.CopyTo(t.Data); Textures[id] = ((int)tw, (int)th, t.Data);
        return new(id);
    }
    // The game's own pictures, made into PNGs beforehand; LECE keeps each until it is destroyed.
    readonly Dictionary<string, uint> _game = [];
    public OverlayTextureHandle LoadGameTexture(string path)
    {
        if (_game.TryGetValue(path, out uint found)) return new(found);
        string file = Path.Combine(Environment.GetEnvironmentVariable("LOOT_ART") ?? "loot_png", Path.ChangeExtension(path, ".png"));
        if (!File.Exists(file)) return default;
        OverlayTextureHandle made = CreateTextureFromPng(File.ReadAllBytes(file)); _game[path] = made.Id; return made;
    }
    public bool TryGetTextureSize(OverlayTextureHandle t, out uint tw, out uint th) { bool there = Textures.TryGetValue(t.Id, out var found); (tw, th) = ((uint)found.W, (uint)found.H); return there; }
    public void Fill(float x0, float y0, float x1, float y1, uint abgr) { uint id = _next + 1; Textures[id] = (1, 1, [255, 255, 255, 255]); Paint(new(id), x0, y0, x1, y1, abgr, 0, 0, 1, 1); Textures.Remove(id); }
    public void DestroyTexture(OverlayTextureHandle t) { foreach (string gone in _game.Where(g => g.Value == t.Id).Select(g => g.Key).ToArray()) _game.Remove(gone); if (!Textures.Remove(t.Id)) World.Log.Add($"destroyed unknown texture {t.Id}"); }
    public OverlayTextureHandle CreateTextureFromPng(ReadOnlySpan<byte> png, OverlayTextureHandle existing = default) { (int tw, int th, byte[] d) = Png.Load(png.ToArray()); return CreateOrUpdateTexture((uint)tw, (uint)th, d, existing); }
    public void Draw(bool paint) { Calls = 0; _paint = paint; if (paint && World.Backdrop is { } back) back.CopyTo(Screen, 0); else if (paint) for (int i = 0; i < Screen.Length; i += 4) (Screen[i], Screen[i + 1], Screen[i + 2], Screen[i + 3]) = World.Ground; foreach (var d in _draw.ToArray()) d.Draw(new FakeDraw(this)); }
    public int Count() { Draw(false); return Calls; }
    public void Paint(OverlayTextureHandle handle, float x0, float y0, float x1, float y1, uint tint, float u0, float v0, float u1, float v1)
    {
        if (x1 <= Clip.X0 || y1 <= Clip.Y0 || x0 >= Clip.X1 || y0 >= Clip.Y1) return;
        Calls++;
        if (!Textures.TryGetValue(handle.Id, out var t)) { World.Log.Add($"DRAWN WITHOUT TEXTURE {handle.Id}"); return; }
        if (!_paint) return;
        float ta = (tint >> 24) / 255f, tr = (tint & 255) / 255f, tg = (tint >> 8 & 255) / 255f, tb = (tint >> 16 & 255) / 255f;
        Parallel.For(Math.Max(0, (int)MathF.Ceiling(Math.Max(y0, Clip.Y0) - .5f)), Math.Min(h, (int)MathF.Ceiling(Math.Min(y1, Clip.Y1) - .5f)), y =>
        {
            float v = (v0 + (y + .5f - y0) / (y1 - y0) * (v1 - v0)) * t.H - .5f; int iy = (int)MathF.Floor(v); float fy = v - iy;
            for (int x = Math.Max(0, (int)MathF.Ceiling(Math.Max(x0, Clip.X0) - .5f)); x < Math.Min(w, (int)MathF.Ceiling(Math.Min(x1, Clip.X1) - .5f)); x++)
            {
                float u = (u0 + (x + .5f - x0) / (x1 - x0) * (u1 - u0)) * t.W - .5f; int ix = (int)MathF.Floor(u); float fx = u - ix;
                float S(int c)
                {
                    float P(int px, int py) => t.Data[(Math.Clamp(py, 0, t.H - 1) * t.W + Math.Clamp(px, 0, t.W - 1)) * 4 + c];
                    return (P(ix, iy) * (1 - fx) + P(ix + 1, iy) * fx) * (1 - fy) + (P(ix, iy + 1) * (1 - fx) + P(ix + 1, iy + 1) * fx) * fy;
                }
                float a = S(3) / 255 * ta; int o = (y * w + x) * 4;
                Screen[o] = (byte)(Screen[o] * (1 - a) + S(0) * tr * a); Screen[o + 1] = (byte)(Screen[o + 1] * (1 - a) + S(1) * tg * a); Screen[o + 2] = (byte)(Screen[o + 2] * (1 - a) + S(2) * tb * a); Screen[o + 3] = 255;
            }
        });
    }
}

static class Png
{
    public static (int, int, byte[]) Load(byte[] f)
    {
        int I(int p) => f[p] << 24 | f[p + 1] << 16 | f[p + 2] << 8 | f[p + 3];
        int w = I(16), h = I(20);
        if (f[24] != 8 || f[25] != 6 || f[28] != 0) throw new InvalidDataException("the sim reads RGBA8 PNGs only");
        MemoryStream z = new();
        for (int p = 8; p < f.Length; p += I(p) + 12) if (f[p + 4] == 'I' && f[p + 5] == 'D') z.Write(f, p + 8, I(p));
        z.Position = 0; MemoryStream r = new(); using (ZLibStream s = new(z, CompressionMode.Decompress)) s.CopyTo(r);
        byte[] raw = r.ToArray(), o = new byte[w * h * 4]; int st = w * 4;
        for (int y = 0; y < h; y++) for (int x = 0; x < st; x++)
        {
            int a = x > 3 ? o[y * st + x - 4] : 0, b = y > 0 ? o[(y - 1) * st + x] : 0, c = x > 3 && y > 0 ? o[(y - 1) * st + x - 4] : 0, q = a + b - c, pa = Math.Abs(q - a), pb = Math.Abs(q - b), pc = Math.Abs(q - c);
            o[y * st + x] = (byte)(raw[y * (st + 1) + 1 + x] + raw[y * (st + 1)] switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) / 2, _ => pa <= pb && pa <= pc ? a : pb <= pc ? b : c });
        }
        return (w, h, o);
    }
    public static void Save(string path, int w, int h, byte[] rgba)
    {
        using FileStream f = File.Create(Path.ChangeExtension(path, ".pam"));
        f.Write(System.Text.Encoding.ASCII.GetBytes($"P7\nWIDTH {w}\nHEIGHT {h}\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\n")); f.Write(rgba, 0, w * h * 4);
    }
}
