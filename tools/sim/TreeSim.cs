using System.Diagnostics;
using System.Reflection;
using LocalExile.Client.Sdk.Engine;
using Vaalytics.Mods.PetShopTest;
using Vaalytics.Mods.PetShopTest.Client;

/// <summary>The upgrades of the Reliquary: the view, the plan, the window with a server that follows the real rules, and whether all is freed.</summary>
static class TreeSim
{
    static int _bad;
    static void Check(string what, bool good) { Console.WriteLine((good ? "ok     " : "FAILED: ") + what); if (!good) _bad++; }
    static int Id(string id) => Upgrades.Find(id) is >= 0 and var i ? i : throw new InvalidDataException(id);

    static void View()
    {
        UpgradesView view = new();
        Check("it begins with the whole tree", Math.Abs(view.Zoom - 0.462f) < 1e-4 && view.ToScreen(0, 0) == (960f, 590f));
        view.Drag(100, -50); Check("the tree follows the hand", Near(view.ToScreen(0, 0), (1060, 540)));
        for (int i = 0; i < 200; i++) view.Drag(-300, 300); Check("not beyond the tree", view.X <= 2000 && view.Y >= -950 && view.X > 1000);
        view = new(); var before = World(view, 1300, 300); view.Wheel(3, 1300, 300);
        Check("the wheel zooms at the mouse", view.Zoom > 0.6f && Near(World(view, 1300, 300), before, 0.5f));
        for (int i = 0; i < 40; i++) view.Wheel(1, 960, 590); Check("up to 1.5", Math.Abs(view.Zoom - 1.5f) < 1e-4);
        for (int i = 0; i < 80; i++) view.Wheel(-1, 960, 590); Check("down to .42", Math.Abs(view.Zoom - 0.42f) < 1e-4);
        view = new(); bool all = true;
        for (int i = 0; i < Upgrades.All.Length; i++) { var at = view.ToScreen(Upgrades.All[i].X, Upgrades.All[i].Y); int found = view.Pick(at.X, at.Y); all &= Upgrades.All[i].Beneath ? found == (Upgrades.All[i].Id == "beneath-0" ? i : -1) : found == i; }
        Check("every node is found where it lies; of those beneath only the sealed one", all);
        view.Reborn = 1; Check("after a rebirth all nine", Enumerable.Range(0, Upgrades.All.Length).All(i => { var at = view.ToScreen(Upgrades.All[i].X, Upgrades.All[i].Y); return view.Pick(at.X, at.Y) == i; }));
        Check("nothing on the empty wall", view.Pick(960, 590) == -1 && view.Pick(300, 320) == -1);
        view.Zoom = 1.5f; Check("what lies outside is not seen", view.Sees(0, 0, 100) && !view.Sees(1900, 0, 100) && view.Sees(700, 0, 100));
        static (float, float) World(UpgradesView v, float x, float y) => (v.X + (x - 960) / v.Zoom, v.Y + (y - 590) / v.Zoom);
    }
    static bool Near((float X, float Y) a, (float X, float Y) b, float by = 0.01f) => MathF.Abs(a.X - b.X) < by && MathF.Abs(a.Y - b.Y) < by;

    static void Plan()
    {
        UpgradesPlan plan = new(new(0, 600, 0, ["door-0"], ""));
        Check("points left", plan is { Left: 5, HollowLeft: 0, Changed: false } && plan.Wished.SetEquals([Id("door-0")]));
        plan.Click(Id("door-2")); Check("a far node brings its way", plan.Wished.Count == 3 && plan.Left == 3 && plan.Changed);
        plan.Click(Id("door-0")); Check("a node others need stays", plan.Wished.Contains(Id("door-0")));
        plan.Click(Id("door-2")); Check("the outermost is taken back", plan.Wished.Count == 2 && plan.Left == 4);
        int far = Id("grave-13"); plan.Click(far); Check("too far for the points: nothing", plan.Wished.Count == 2);
        Check("and the tip says why", UpgradesText.Of(plan, far) is { Bad: true, Message: "Needs 14 points, you have 4" } || UpgradesText.Of(plan, far).Message.StartsWith("Needs "));
        plan.Cancel(); Check("Cancel brings the old tree back", plan is { Changed: false, Left: 5 });
        int shut = Enumerable.Range(0, Upgrades.All.Length).First(i => !Upgrades.Open(i) && !Upgrades.All[i].Beneath), way = Enumerable.Range(0, Upgrades.All.Length).First(i => Upgrades.Open(i) && !Upgrades.IsBuilt(i));
        plan.Click(shut); Check("a node not built yet cannot be planned", !plan.Changed); Check("its tip says it", UpgradesText.Of(plan, shut) is { Bad: true, Message: "Not built yet" });
        Check("a way says that it gives nothing", UpgradesText.Of(plan, way).Note == "Not built yet: gives nothing" && UpgradesText.Of(plan, Id("door-0")).Note == "");
        Check("the sealed one", UpgradesText.Of(plan, Id("beneath-0")) is { Title: "Something Sealed", Message: "Rebirth to see what it is", Bad: true });
        plan.Click(Id("beneath-0")); Check("and it stays sealed", !plan.Changed);
        plan = new(new(0, 300, 2, [], "")); plan.Click(Id("beneath-0")); Check("beneath costs a Hollow Point", plan is { HollowLeft: 1, Left: 3 });
        Check("its tip", UpgradesText.Of(plan, Id("beneath-4")) is { Sub: "What Lies Beneath, notable upgrade", Message: "Needs 2 Hollow Points, you have 1" });
        plan.RefundAll(); Check("Refund All empties both", plan.Wished.Count == 0 && !plan.Changed);
        plan = new(new(0, 4000, 0, [], "")); foreach (UpgradeNode n in Upgrades.All) plan.Click(Upgrades.Find(n.Id)); Check("never more than the points, never alone", plan.Left >= 0 && Upgrades.Sound(plan.Wished, 40, 0) && plan.Wished.Count > 30);
        plan = new(new(0, 500, 0, ["grave-0", "grave-1", "grave-2", "grave-3"], "")); string[] stats = UpgradesText.Stats(plan).Select(s => s.Text).ToArray();
        Check("the stats are summed", stats.Contains("+6% chance to win Wagers") && stats.Contains("8% reduced chance for the Red Skull to appear") && stats.Length == 2);
        plan = new(new(0, 4000, 0, [.. Upgrades.All.Where(n => !n.Beneath).Take(5).Select(n => n.Id), "nonsense", null!], "")); Check("unknown nodes are left out", plan.Wished.All(i => i >= 0));
        Check("what is not built is not among the stats", new[] { "The Open Eye" }.All(n => UpgradesText.Stats(new(new(0, 0, 6, ["beneath-6", "beneath-7", "beneath-8"], ""))).All(s => s.Text != n)));
    }

    public static void Go(PetShopTestClientMod mod, FakeOverlay overlay, int w, int h, Action<string> shot)
    {
        View(); Plan();
        object? F(string name) => (typeof(PetShopTestClientMod).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name)).GetValue(mod);
        string Place() => F("_place")!.ToString()!; UpgradesView View1() => (UpgradesView)F("_view")!; UpgradesPlan Plan1() => (UpgradesPlan)F("_treePlan")!; float Shown() => (float)F("_treeShown")!;
        double slowest = 0; bool timed = false;
        void Frame() { long t = Stopwatch.GetTimestamp(); World.Frame(1 / 60f); overlay.Draw(false); if (timed) slowest = Math.Max(slowest, Stopwatch.GetElapsedTime(t).TotalMilliseconds); Thread.Sleep(2); }
        void Run(double s) { for (int i = 0; i < s * 60; i++) Frame(); }
        bool Until(Func<bool> done, double s = 15) { for (int i = 0; i < s * 60; i++) { if (done()) return true; Frame(); } return false; }
        float k = Math.Min(h / 1080f, w / 1920f);
        void Move(float x, float y) => overlay.Mouse = new OverlayCanvasInput((w - 1920 * k) / 2 + x * k, (h - 1080 * k) / 2 + y * k, 0, 0, 0, w, h, true, false, false, false);
        void Press() { overlay.Mouse = overlay.Mouse with { LeftClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { LeftClicked = false }; }
        void Click(float x, float y) { Move(x, y); Press(); Frame(); }
        (float X, float Y) At(string id) { UpgradeNode n = Upgrades.All[Id(id)]; return View1().ToScreen(n.X, n.Y); }
        void Node(string id) { var at = At(id); Click(at.X, at.Y); }
        void Off() => Move(1500, 1070);
        string ground = Path.Combine(Environment.GetEnvironmentVariable("STALL_GROUND") ?? ".", $"ground{h}.rgba"); if (File.Exists(ground)) World.Backdrop = File.ReadAllBytes(ground);

        // The server half, by the real rules.
        int total = 600, reborn = 0, ever = 600, stones = 1; HashSet<int> taken = []; List<object> sent = []; bool mute = false; string refuse = "";
        UpgradesState State(int happened, string refused = "") => new(happened, total, reborn, [.. taken.Order().Select(i => Upgrades.All[i].Id)], refused, ever, stones);
        World.SendUpgrades = m =>
        {
            sent.Add(m); if (mute) return;
            World.Queue.Enqueue(() =>
            {
                UpgradesState answer = State(0);
                if (refuse.Length > 0) answer = State(0, refuse);
                else if (m is UpgradesTake take)
                {
                    HashSet<int> wished = [.. take.Taken.Select(Upgrades.Find)];
                    if (Upgrades.Sound(wished, Upgrades.Points(total), reborn) && wished.All(Upgrades.Open)) { taken = wished; answer = State(1); } else answer = State(0, "Not enough points.");
                }
                else if (m is UpgradesRebirth again && again.Reborn == reborn) { taken.RemoveWhere(i => !Upgrades.All[i].Beneath); total -= 2000; reborn++; answer = State(2); }
                World.HearUpgrades!(answer);
            });
        };
        int Asks() => sent.Count(m => m is UpgradesAsk); UpgradesTake[] Takes() => [.. sent.OfType<UpgradesTake>()]; int Births() => sent.Count(m => m is UpgradesRebirth);
        ShopState talk = new(1, 346, 12, [10, 30, 5], [0, 0, 0, 0, 1, 1, 2], 0, 2, 0, null, "");
        void Talk() { World.HearShop!(talk); Run(1.6); }
        void Enter() { Talk(); Click(660, 554); if (!Until(() => Shown() >= 1)) Check("the tree opens", false); Run(2.6); }

        Run(0.3); int before = overlay.Textures.Count;
        World.HearUpgrades!(State(0)); Frame(); Check("an answer does not open it", Place() == "Closed");
        Move(1880, 20); Talk(); Move(660, 554); Run(0.3); shot("a1_talk");
        Click(660, 468); Run(0.1); Check("Pact Seals still opens the shelves", Place() == "Stall"); World.Key(0x1B); Run(0.5);
        Click(660, 640); Check("Goodbye still closes", Place() == "Closed");
        Talk(); long from = Stopwatch.GetTimestamp(); Click(660, 554); Check("Upgrades opens the tree", Place() == "Tree" && Asks() == 1); Until(() => Shown() > 0.6f); Console.WriteLine($"       pictures after {Stopwatch.GetElapsedTime(from).TotalMilliseconds:0} ms"); shot("a2_opens");
        World.HearUpgrades(null!); World.HearUpgrades(new(0, -5, 0, [], "")); World.HearUpgrades(new(0, 5, 9, [], "")); World.HearUpgrades(new(0, 5, 0, null!, "")); World.HearUpgrades(new(7, 5, 0, [], "")); Frame(); Check("unsound words change nothing", Plan1().Left == 6);
        Off(); Run(3); shot("b1_empty"); timed = true;
        Check("the view came to rest at the whole tree", Math.Abs(View1().Zoom - 0.462f) < 0.002f);
        var near = At("door-0"); Move(near.X, near.Y); Run(0.3); shot("b2_tip");
        near = At("offerings-0"); Move(near.X, near.Y); Run(0.3); shot("b2_tip_small"); near = At("offerings-13"); Move(near.X, near.Y); Run(0.3); shot("b2_tip_long"); foreach (string key in new[] { "19", "21", "24" }) { near = At("offerings-" + key); Move(near.X, near.Y); Run(0.3); shot("b2_cards_" + key); } near = At("door-12"); Move(near.X, near.Y); Run(0.3); shot("b2_tip_fast"); near = At("grave-13"); Move(near.X, near.Y); Run(0.3); shot("b2_tip_empty"); foreach (string key in new[] { "Never Sleeping", "The Red Feast", "Everything Hollow", "Nothing Is Lost", "The Full Circle", "The Toll" }) { near = At(Upgrades.All.First(n => n.Name == key).Id); Move(near.X, near.Y); Run(0.3); shot("b3_" + key.Replace(" ", "")); } near = At("door-0"); Move(near.X, near.Y); Run(0.3);
        Node("door-4"); Check("one click plans the whole way", Plan1().Wished.Count == 5 && Plan1().Left == 1); Run(0.3); shot("b3_planned");
        Click(1067, 116); Check("Cancel empties the plan", Plan1().Wished.Count == 0 && Takes().Length == 0);
        Node("door-4"); HashSet<int> wish = [.. Plan1().Wished]; Click(853, 116); Click(853, 116); Run(0.12); shot("b4_alight"); Run(1);
        Check("Apply sends exactly the plan, once", Takes().Length == 1 && Takes()[0].Taken.Select(Upgrades.Find).ToHashSet().SetEquals(wish) && taken.SetEquals(wish) && !Plan1().Changed);
        refuse = "Not enough points."; Node("door-4"); Click(853, 116); Run(0.3); Check("a refusal is shown and the old tree comes back", (string)F("_stallNote")! == refuse && Plan1().Wished.SetEquals(taken) && taken.Count == 5); shot("b5_refused"); refuse = "";
        int closed = Enumerable.Range(0, Upgrades.All.Length).First(i => !Upgrades.Open(i) && !Upgrades.All[i].Beneath); Node(Upgrades.All[closed].Id); Run(0.2); Check("a node not built yet is not planned", !Plan1().Changed); shot("b6_not_built");
        Node("beneath-0"); Run(0.3); Check("nor the sealed one", !Plan1().Changed && (int)F("_treeOver")! == Id("beneath-0")); shot("b7_sealed");

        // the hand and the wheel
        Move(300, 320); overlay.Mouse = overlay.Mouse with { Wheel = 2 }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { Wheel = 0 }; Run(1); Check("the wheel zooms", View1().Zoom > 0.5f);
        float x0 = View1().X; int empty = overlay.Count(); Move(960, 300); (float X, float Y) hold = default;
        for (int i = 0; i < 300 && hold == default; i++) { float px = 400 + 37 * i % 1100, py = 200 + 53 * i % 700; if (View1().Pick(px, py) < 0) hold = (px, py); }
        Click(hold.X, hold.Y); for (int i = 1; i <= 20; i++) { Move(hold.X - 12 * i, hold.Y); overlay.Mouse = overlay.Mouse with { IsDragging = true }; Frame(); } Check("dragging moves the tree", View1().X > x0 + 100); Move(hold.X - 240, hold.Y); Frame(); Check("and picks nothing", !Plan1().Changed && Takes().Length == 2);
        float x1 = View1().X; Move(hold.X, hold.Y); Run(0.3); Check("let go, it stays", Math.Abs(View1().X - x1) < 200);

        // search
        Move(1015, 60); Press(); Frame(); World.Typed = "wager"; Run(0.2); var lit = (HashSet<int>?)F("_found");
        Check("the search finds names and lines", lit is not null && lit.SetEquals(Enumerable.Range(0, Upgrades.All.Length).Where(i => !Upgrades.All[i].Beneath && (Upgrades.All[i].Name + " " + string.Join(" ", Upgrades.All[i].Lines)).Contains("wager", StringComparison.OrdinalIgnoreCase))) && lit.Count > 5);
        View1().Home(); Run(1.5); shot("c1_search"); World.Key(0x1B); Frame(); Check("Escape leaves the field, not the window", Place() == "Tree" && F("_found") is null && !(bool)F("_searching")!);

        // stats
        Click(1789, 68); Run(0.3); Off(); shot("c2_stats"); Click(1789, 68);

        // fewer pictures close by
        UpgradesView v = View1(); (v.X, v.Y, v.Zoom) = (0, 0, 0.42f); v.Stop(); int whole = overlay.Count(); (v.X, v.Y, v.Zoom) = (700, 500, 1.5f); int close = overlay.Count(); (v.X, v.Y) = (2000, 950); int boxes = overlay.Count(); (v.X, v.Y) = (700, 500); // the boxes and their letters are always there
        Check($"only what is seen is drawn: {whole - boxes} pictures of the tree, close by {close - boxes}", close - boxes < (whole - boxes) / 4);
        shot("c3_close"); (v.X, v.Y, v.Zoom) = (700, 500, 0.9f); shot("c4_middle"); v.Home(); Run(1.5);

        // the branch of the cards, taken to its keystone
        { HashSet<int> had = taken; int hadPoints = total; total = 1500; taken = [.. Upgrades.WayTo(new HashSet<int>(), Id("offerings-24"))]; World.HearUpgrades(State(0)); Check($"Dead Man's Hand after {taken.Count} points", taken.Count == 14); Off(); Run(1); shot("c5_cards_whole"); var end = Upgrades.All[Id("offerings-21")]; (v.X, v.Y, v.Zoom) = (end.X, end.Y, 1f); v.Stop(); Run(0.3); shot("c5_cards"); (taken, total) = (had, hadPoints); World.HearUpgrades(State(0)); v.Home(); Run(1.5); }

        // refund, rebirth
        Click(1771, 942); Check("no rebirth under twenty points", !(bool)F("_rebirthAsk")!);
        Click(1249, 60); Check("Refund All plans an empty tree", Plan1().Wished.Count == 0); Click(853, 116); Run(0.2); Check("and Apply sends it", Takes()[^1].Taken.Length == 0 && taken.Count == 0);
        total = 2700; World.HearUpgrades(State(0));
        for (int i = 0; i < Upgrades.All.Length && Plan1().Wished.Count < 22; i++) if (!Upgrades.All[i].Beneath && !Plan1().Wished.Contains(i)) Plan1().Click(i);
        Click(1771, 942); Check("nor with an open plan", !(bool)F("_rebirthAsk")!); Click(853, 116); Run(1); Off(); Run(0.3); shot("d1_many");
        Click(1771, 942); Check("nor without 10,000 shards and four Voidstones", !(bool)F("_rebirthAsk")!); Check("the three needs are listed", Plan1().Needs is [{ Text: "20 / 20 points allocated", Met: true }, { Text: "600 / 10,000 shards gathered", Met: false }, { Text: "1 / 4 Voidstones socketed", Met: false }]);
        ever = 12_345; stones = 3; World.HearUpgrades(State(0)); Click(1771, 942); Check("nor with three", !(bool)F("_rebirthAsk")!); shot("d1_needs"); stones = 4; World.HearUpgrades(State(0)); Run(0.3); shot("d1_ready");
        Click(1771, 942); Run(0.4); Check("with twenty it asks", (bool)F("_rebirthAsk")!); shot("d2_asks"); World.Key(0x1B); Frame(); Check("Escape closes the question", !(bool)F("_rebirthAsk")! && Place() == "Tree");
        Click(1771, 942); Run(0.4); Click(1069, 668); Run(0.2); Check("Not Yet sends nothing", Births() == 0 && !(bool)F("_rebirthAsk")!);
        Click(1771, 942); Run(0.4); Click(851, 668); Click(851, 668); Run(0.35); Check("a double click is one rebirth", Births() == 1 && reborn == 1 && taken.Count == 0); shot("d3_wave1"); Run(0.4); shot("d3_wave2"); Run(0.6); shot("d3_wave3"); Off(); Run(2);
        Check("a Hollow Point, and points above stay", Plan1() is { HollowLeft: 1, Left: 7 }); shot("d4_reborn");
        Node("beneath-0"); Click(853, 116); Run(1); Check("a node beneath is taken", taken.SetEquals([Id("beneath-0")])); near = At("beneath-3"); Move(near.X, near.Y); Run(0.3); shot("d5_beneath_tip");
        Click(1381, 60); Node("beneath-0"); Check("taken back and planned again it is kept", !Plan1().Changed);
        foreach (int i in Enumerable.Range(0, Upgrades.All.Length).Where(i => !Upgrades.All[i].Beneath)) Plan1().Click(i); Click(853, 116); Run(1); Off(); Run(0.2); shot("d6_both");

        // no answer
        mute = true; Node(Upgrades.All[taken.First(i => Upgrades.MayRemove(taken, i))].Id); int asks = Asks(); Click(853, 116); Run(3.3); mute = false; Check("without an answer it says so and asks", Asks() == asks + 1 && (string)F("_stallNote")! == "The Reliquary gave no answer."); Run(1);
        timed = false; Check($"no slow step: {slowest:0.0} ms", slowest < 8);
        World.Key(0x1B); Run(0.7); Check("Escape goes back to the talk", Place() == "Talk" && Shown() == 0); shot("e1_talk_again"); World.Key(0x1B); Frame(); Check("and out", Place() == "Closed"); Check($"{overlay.Textures.Count - before} pictures left", overlay.Textures.Count == before);
        Enter(); Click(107, 68); Run(0.7); Check("Back goes to the talk", Place() == "Talk"); Close();
        Enter(); World.HearShopShut!(new()); Frame(); Check("the server half closes it", Place() == "Closed" && overlay.Textures.Count == before);
        Talk(); Click(660, 554); World.Left!("x"); Frame(); Run(1); Check("leaving while it loads frees all", Place() == "Closed" && overlay.Textures.Count == before);
        Talk(); mute = true; Click(660, 554); Run(4); mute = false; Check("no answer at the door: back to the talk", Place() == "Talk" && (string)F("_stallNote")! == "The Reliquary gave no answer."); shot("e2_no_answer"); Close();
        mod.Unload(); Check($"{overlay.Textures.Count} after unloading", overlay.Textures.Count == 0);
        foreach (string l in World.Log.Where(l => l.Contains("MISSING") || l.Contains("WITHOUT") || l.Contains("unknown texture") || l.StartsWith("TOAST") || l.StartsWith("Warn")).Distinct()) Check(l, false);
        Console.WriteLine(_bad == 0 ? "TREE OK" : $"TREE FAILED: {_bad}");
        void Close() { World.Key(0x1B); Run(0.7); if (Place() != "Closed") World.Key(0x1B); Frame(); }
    }
}
