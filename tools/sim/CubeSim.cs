using System.Diagnostics;
using System.Reflection;
using LocalExile.Client.Sdk.Engine;
using Vaalytics.Mods.PetShopTest;
using Vaalytics.Mods.PetShopTest.Client;

/// <summary>The window of the Hollow Reliquary: a stand-in for the server half answers, the mod's own state is read, pictures are saved.
/// The parts (draw, ways, gold, wager, stills) need nothing of each other and run side by side.</summary>
static class CubeSim
{
    static PetShopTestClientMod _mod = null!; static FakeOverlay _overlay = null!; static int _w, _h, _bad; static Action<string> _shot = null!;
    static object? F(string name) => (typeof(PetShopTestClientMod).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name)).GetValue(_mod);
    static CubeScene Scene => (CubeScene)F("_scene")!;
    static string Place => F("_place")!.ToString()!;
    static bool Idle => Place == "Cube" && (bool)F("_cubeOpen")! && !Scene.Busy && (float)F("_cubeWait")! == 0;
    static void Check(string what, bool good) { if (!good) { _bad++; Console.WriteLine("FAILED: " + what); } }
    static void Frame(int sleep = 4) { World.Frame(1 / 60f); Thread.Sleep(sleep); _overlay.Draw(false); }
    static void Run(double seconds) { for (int i = 0; i < seconds * 60; i++) Frame(); }
    static bool Until(string what, Func<bool> done, double seconds = 12) { for (int i = 0; i < seconds * 60; i++) { if (done()) return true; Frame(); } Check($"{what} within {seconds} s", false); return false; }
    static void Move(float x, float y) { float s = Math.Max(_h / 1080f, _w / 1920f); _overlay.Mouse = new OverlayCanvasInput((_w - 1920 * s) / 2 + x * s, (_h - 1080 * s) / 2 + y * s, 0, 0, 0, _w, _h, true, false, false, false); }
    static void To(int place) { var (x, y) = CubeScene.At(place); Move(x, y); }
    static void Click(float x, float y) { Move(x, y); _overlay.Mouse = _overlay.Mouse with { LeftClicked = true }; _overlay.Draw(false); _overlay.Mouse = _overlay.Mouse with { LeftClicked = false }; }
    static readonly (float X, float Y) DrawB = (830, 880), ClaimB = (1090, 880), AutoB = (590, 880), Back = (690, 731), Take = (961, 731), WagerB = (1232, 731), No = (825, 597), Yes = (1097, 597), Off = (300, 900);

    // ---- the server half's part
    static readonly CubeTile Gate = new("The Reliquary Wakes", "Tears the veil open: one draw from eight rare offerings", "x", "", 1, 3, 0, false), Sign = new("The Hollow Omen", "Grants two or three rewards at once", "o", "", 1, 3, 0, false), Skull = new("The Red Skull", "Takes everything and ends the Reliquary", "s", "", 1, 3, 0, false),
        Divine = new("Divine Orb", "Currency", "c", "Art/2DItems/Currency/CurrencyModValues.dds", 1, 3, 1 / 494.0, false), Chaos = new("Chaos Orb", "Currency", "c", "Art/2DItems/Currency/CurrencyRerollRare.dds", 6, 3, 1 / 31.0, false),
        Mjolner = new("Mjölner", "Unique", "u", "Art/2DItems/Weapons/OneHandWeapons/OneHandMaces/Mjolner.dds", 1, 1, 1 / 1200.0, false), Mage = new("Mageblood", "Unique", "z", "Art/2DItems/Belts/InjectorBelt.dds", 1, 0, 1 / 5130.0, true),
        Flask = new("Blood of the Karui", "Unique", "u", "Art/2DItems/Flasks/BloodOfTheKarui.dds", 1, 4, 1 / 900.0, false), Seal = new("Drake Seal", "Magic Seal", "m", "Art/2DItems/Seals/Mods/vaalforged-pet-shop-test/DrakeSeal.dds", 1, 3, 1 / 9.0, false),
        Lion = new("Lion Seal", "Rare Seal", "r", "Art/2DItems/Seals/Mods/vaalforged-pet-shop-test/LionSeal.dds", 1, 2, 1 / 56.0, true),
        Mythic = new("Triune Oath: The Stolen Crown", "Mythic Seal", "g", "Art/2DItems/Seals/Mods/vaalforged-pet-shop-test/MythicSeal.dds", 1, 1, 1 / 3000.0, true), Card = new("The Doctor", "Divination Card", "d", "Art/2DItems/Divination/InventoryIcon.dds", 1, 0, 1 / 9000.0, false),
        Lost = new("Emperor's Vigilance", "Unique", "u", "Art/2DItems/NotThere.dds", 1, 2, 1 / 700.0, false);
    static CubeTile[] Start => [Seal, Chaos, Gate, Divine, Mjolner, Flask, Card, Lost];
    static CubeTile[] Rares => [Mage, Mythic, Mjolner with { Rare = true }, Card with { Rare = true }, Divine with { Rare = true }, Flask with { Rare = true }, Lost with { Rare = true }, Lion];
    static CubeState _s = null!; static int _hit = 3, _rareHit, _gifts = 2, _free; static bool _skull, _curse, _win = true, _mute; static string _refuse = ""; static CubeTile[]? _deal;
    static readonly List<object> Sent = [];
    static int Wishes(int kind) => Sent.Count(m => m is CubeWish w && w.Kind == kind);

    static void Serve(object message)
    {
        Sent.Add(message);
        if (_mute || message is CubeWish { Kind: 4 }) return;
        World.Queue.Enqueue(() =>
        {
            if (message is not CubeWish wish || wish.Turn != _s.Turn || _refuse.Length > 0) { World.HearCube!(_s with { Event = 0, Hit = -1, Rare = [], RareHit = -1, Gifts = [], Refused = message is CubeWish ? _refuse : "" }); return; }
            CubeTile[] haul = _s.Haul;
            _s = _s with { Turn = _s.Turn + 1, Hit = -1, Rare = [], RareHit = -1, Gifts = [], Refused = "" };
            if (wish.Kind == 1)
            {
                _s = _s with { Shards = _s.Shards - _s.Cost, Hit = _hit, Cost = _free > 1 ? 0 : 8 }; if (_free > 0) _free--;
                CubeTile won = _s.Offers[_hit];
                if (_skull) { _s = _s with { Event = 6, Haul = [], HaulCount = 0 }; Ended(); }
                else if (won.Look == "o")
                {
                    CubeTile[] gifts = [.. new[] { Flask, Seal, Mage }.Take(_gifts)], offers = [.. _s.Offers]; offers[_hit] = Divine with { Name = "Divine " + _s.Turn };
                    _s = _s with { Event = 2, Offers = offers, Gifts = gifts, Haul = [.. haul.Concat(gifts).TakeLast(40)], HaulCount = _s.HaulCount + _gifts };
                }
                else
                {
                    if (won.Look == "x") { _s = _s with { Rare = Rares, RareHit = _rareHit }; won = Rares[_rareHit]; }
                    CubeTile[] offers = [.. _s.Offers]; offers[_hit] = _curse ? Skull : Chaos with { Name = "Chaos " + _s.Turn, Count = 2 }; _curse = false; offers = _deal ?? offers;
                    _s = _s with { Event = 2, Offers = offers, Haul = [.. haul.Append(won).TakeLast(40)], HaulCount = _s.HaulCount + 1 };
                }
            }
            else if (wish.Kind == 2 && _win) _s = _s with { Event = 3, Wagers = _s.Wagers + 1, Haul = [.. haul.Select(t => t with { Count = t.Count * 2 })] };
            else { _s = _s with { Event = wish.Kind == 2 ? 4 : 5, Haul = [], HaulCount = 0 }; Ended(); }
            World.HearCube!(_s);
        });
    }
    static void Ended() => World.HearHollow!(new(_s.Shards, 8, true, false, 0, 0));

    static void Open(int shards = 400, CubeTile[]? haul = null, int count = 0, CubeTile[]? offers = null, bool wait = true, int wagers = 0, int times = 1)
    {
        Move(Off.X, Off.Y); Sent.Clear(); _mute = _skull = _curse = false; _refuse = ""; _win = true;
        World.HearHollow!(new(shards, 8, true, true, 0, 0));
        _s = new(7, 1, shards, 8, wagers, offers ?? Start, haul ?? [], Math.Max(count, haul?.Length ?? 0), -1, [], -1, "", times, []);
        World.HearCube!(_s);
        if (!wait) return; long at = Stopwatch.GetTimestamp(); Until("the window opens", () => Idle, 30); Opened.Add(Stopwatch.GetElapsedTime(at).TotalSeconds);
    }
    static readonly List<double> Opened = [], Took = [];
    static int Mine() => _overlay.Textures.Count;
    static void Shut(string at, int before) { for (int i = 0; i < 4 && Place != "Closed"; i++) { World.Key(0x1B); Frame(); } Check($"{at}: closed", Place == "Closed"); Check($"{at}: {Mine() - before} textures left", Mine() == before); Check($"{at}: {World.Playing.Count} sounds left", World.Playing.Count == 0); }

    public static void Go(PetShopTestClientMod mod, FakeOverlay overlay, int w, int h, Action<string> shot, string[] parts)
    {
        (_mod, _overlay, _w, _h, _shot) = (mod, overlay, w, h, shot);
        World.SendCube = Serve; World.Ground = (46, 44, 38, 255);
        Run(0.2); World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(1); int before = Mine();
        Stopwatch clock = Stopwatch.StartNew();
        foreach (string part in new[] { "draw", "ways", "gold", "wager", "stills", "gaze", "omen", "smooth", "film" }.Where(p => parts.Contains(p) || !parts.Intersect(["draw", "ways", "gold", "wager", "stills", "gaze", "omen", "smooth", "film"]).Any() && p != "film"))
        {
            switch (part) { case "draw": Draws(before); break; case "ways": Ways(before); break; case "gold": Gold(before); break; case "wager": Wagers(before); break; case "stills": Stills(before); break; case "gaze": Gazes(before); break; case "omen": Omens(before); break; case "film": Film(before); break; case "smooth": Smooth(before); break; }
            Console.WriteLine($"{part}: {clock.Elapsed.TotalSeconds:0} s; the window opened in {string.Join(" ", Opened.Select(o => $"{o:0.0}"))} s"); Opened.Clear();
        }
        mod.Unload(); Check($"{overlay.Textures.Count} textures left after unloading", overlay.Textures.Count == 0);
        foreach (string l in World.Log.Where(l => l.Contains("MISSING") || l.Contains("WITHOUT") || l.Contains("unknown texture") || l.StartsWith("TOAST"))) Check(l, false);
        foreach (string l in World.Log.Where(l => l.Contains("Reliquary:"))) Console.WriteLine(l);
        Console.WriteLine(_bad == 0 ? "CUBE OK" : $"CUBE FAILED: {_bad}");
    }

    static void Draws(int before)
    {
        Open();
        for (int k = 0; k < 8; k++) // the light ends on each place; the golden tile has its own part
        {
            CubeTile[] offers = Start; if (k == 2) offers[2] = Divine;
            World.HearCube!(_s = _s with { Event = 0, Offers = offers }); Run(0.1);
            _hit = k; int shown = Scene.Haul.Length, wishes = Wishes(1);
            float began = Scene.Time;
            for (int i = 0; i < 10; i++) { Click(DrawB.X, DrawB.Y); if (i % 3 == 0) Frame(); }
            Until($"draw {k} begins", () => Scene.Busy);
            float brightest = -1; int at = -1, hottest = -1, pour = 0; bool early = false, landed = false;
            for (int i = 0; i < 700 && Scene.Busy; i++)
            {
                if (Scene.Pour > 0 && at < 0) at = Scene.PourAt; if (Scene.Pour > 0.15f && hottest < 0) hottest = Enumerable.Range(0, 8).MaxBy(t => Scene.Light(t));
                if (Scene.Flying.Count > 0 && Scene.Haul.Length != shown) early = true;
                if (Scene.Haul.Length == shown + 1) landed = true;
                brightest = Math.Max(brightest, Scene.Light(k)); Frame(); if (pour < 5 && Scene.Pour > 0.3f + 0.55f * pour) _shot($"p{k}_{pour++}");
            }
            Check($"place {k}: the gold ends there: {at}, hottest {hottest}, {brightest:0.00}", at == k && hottest == k && brightest > 0.7f); Check($"place {k}: the shelf waits until it has landed", !early && landed);
            Check($"place {k}: ten clicks, {Wishes(1) - wishes} wishes", Wishes(1) == wishes + 1);
            Check($"place {k}: its new offer", Scene.Offer(k).Name == _s.Offers[k].Name && Scene.Offer(k).Name.StartsWith("Chaos ")); Check($"place {k}: the shelf's last", Scene.Haul[^1].Name == offers[k].Name);
            Until("idle again", () => Idle); Took.Add((double)(Scene.Time - began)); began = Scene.Time;
        }
        Console.WriteLine($"a draw takes {Took.Average():0.00} s");
        Run(0.4); _shot("c4_shelf"); Shut("after draws", before);
    }

    static void Ways(int before)
    {
        // The sound of its entrance: when it appears, not when an area is entered where it is already.
        int Rises() => World.Log.Count(l => l.Contains("reliquary_emerge")); int rises = Rises(); World.Left!("x"); World.Playing.Clear();
        World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(0.2); Check("no entrance where it is already", Rises() == rises);
        World.HearHollow!(new(400, 8, true, false, 0, 0)); World.HearHollow!(new(400, 8, true, true, 0, 0)); World.HearHollow!(new(401, 8, true, true, 1, 0)); Run(0.2); Check($"it appears with its sound, once: {Rises() - rises}", Rises() == rises + 1);
        World.Left!("x"); Check("the sound ends with the area", World.Playing.Count == 0); World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(0.2);
        // Auto Draw goes on until the shards are too few.
        Open(27); _hit = 1; Click(AutoB.X, AutoB.Y); Until("auto ends", () => Wishes(1) == 3 && Idle, 20); Run(0.5);
        Check($"auto: {Wishes(1)} draws of 27 shards", Wishes(1) == 3 && !(bool)F("_cubeAuto")!); Shut("auto", before);
        // Free draws, by the upgrades.
        Open(0); World.HearCube!(_s = _s with { Cost = 0 }); Run(0.2); _free = 3; Check("a free draw says so", (string)F("_cubeCost")! == "Free"); _shot("c9_free"); Click(AutoB.X, AutoB.Y); Until("free draws end", () => Wishes(1) == 3 && Idle, 20); Run(0.5);
        Check($"without shards: {Wishes(1)} free draws, then none", Wishes(1) == 3 && !(bool)F("_cubeAuto")! && _s.Shards == 0 && (string)F("_cubeCost")! == "8"); Click(DrawB.X, DrawB.Y); Run(0.3); Check("the next cannot be paid", Wishes(1) == 3); Shut("free", before);
        Open(); Click(AutoB.X, AutoB.Y); Until("auto draws", () => Wishes(1) == 2, 8); Click(Off.X, Off.Y); Run(3.5); Check($"a click stops auto: {Wishes(1)}", Wishes(1) == 2 && Idle); Shut("auto stopped", before);
        Open(); _curse = true; Click(AutoB.X, AutoB.Y); Run(5); Check($"a skull among the offers stops auto: {Wishes(1)}", Wishes(1) == 1 && Idle && Scene.Offer(1).Look == "s");
        To(1); Run(0.3); Check("the skull's words", Tip() == "The Red Skull|Takes everything and ends the Reliquary"); _shot("c5_skull_tile"); Shut("skull tile", before);
        CubeTile[] cursed = Start; cursed[6] = Skull; Open(offers: cursed); _curse = true; Click(AutoB.X, AutoB.Y); Run(5); Check($"one more Skull stops auto too: {Wishes(1)}", Wishes(1) == 1 && Idle && Scene.Offer(1).Look == "s" && Scene.Offer(6).Look == "s"); Shut("two skulls", before);
        // Dead Man's Hand: the whole board is dealt anew after a draw, with one more Skull.
        Open(); _deal = [Skull, Card, Gate, Skull, Card with { Name = "The Nurse", Tier = 2 }, Card with { Name = "Rain of Chaos", Tier = 4, Count = 3 }, Skull, Card with { Name = "House of Mirrors" }]; Click(DrawB.X, DrawB.Y); Until("the hand is dealt", () => Wishes(1) == 1 && Idle, 12); Run(1);
        Check("all eight tiles are the new ones", Enumerable.Range(0, 8).All(i => Scene.Offer(i) == _deal[i])); _shot("c10_hand"); _deal = null; Shut("the hand", before);
        // No answer, a refusal, an answer that comes too late.
        Open(); _mute = true; Click(DrawB.X, DrawB.Y); Run(2.5); Check("still waiting", (float)F("_cubeWait")! > 0 && !Sent.OfType<CubeAsk>().Any()); Run(0.8); Check("asks after 3 s", Sent.OfType<CubeAsk>().Count() == 1 && (float)F("_cubeWait")! == 0);
        _mute = false; Click(DrawB.X, DrawB.Y); Until("draws again", () => Scene.Busy, 1); Until("idle", () => Idle);
        _refuse = "The Reliquary is too far away."; Click(DrawB.X, DrawB.Y); Run(0.3); Check("the refusal is shown", (string)F("_cubeNote")! == _refuse && Idle); _shot("c6_refused"); Shut("refused", before);
        // The area is left in the middle of a draw; the window opens in order afterwards.
        Open(); Click(DrawB.X, DrawB.Y); Run(1); World.Left!("x"); Frame(); Check($"area left while drawing: {Place}, {Mine() - before} textures", Place == "Closed" && Mine() == before && World.Playing.Count == 0); Run(0.3); Open(); Check("opens in order", Scene.Haul.Length == 0 && Idle); Shut("opened again", before);
        World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(0.6);
        // Left while it still loads.
        Open(wait: false); Run(0.05); long at = Stopwatch.GetTimestamp(); World.Left("x"); double ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds; Check($"closing holds the game up for {ms:0} ms", ms < 10); Frame(); Check("left while loading", Place == "Closed" && Mine() == before); Run(1); Check("nothing comes later", Mine() == before);
        for (int i = 0; i < 4; i++) { Open(wait: false); Run(0.03); World.Left("x"); Frame(); } Open(); Check("opens after four hasty closings", Idle); Shut("hasty", before);
        World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(0.6); Open(); Click(DrawB.X, DrawB.Y); Run(1); World.HearShut!(new()); Frame(); Check($"a death closes the window: {Place}", Place == "Closed" && Mine() == before && World.Playing.Count == 0); World.HearShut(new()); Frame(); Check("and once more changes nothing", Place == "Closed");
        // Unsound states.
        World.HearHollow!(new(400, 8, true, true, 0, 0)); Run(0.6); Open(); int warns = World.Log.Count(l => l.StartsWith("Warn")); CubeState good = _s;
        foreach (CubeState? bad in new[] { null, good with { Offers = [.. Start.Take(7)] }, good with { Event = 2, Hit = 9 }, good with { Shards = -1 }, good with { Offers = null! }, good with { Haul = [null!] }, good with { Event = 2, Hit = 2, Rare = [Mage] }, good with { Event = 2, Hit = 1 }, good with { Event = 77 }, good with { Refused = null! } }) { World.HearCube!(bad!); Frame(); }
        Check("unsound states change nothing", Idle && Scene.Haul.Length == 0 && Scene.Offer(0).Name == Seal.Name); Check($"and are logged once: {World.Log.Count(l => l.StartsWith("Warn")) - warns}", World.Log.Count(l => l.StartsWith("Warn")) == warns + 1); Shut("unsound", before);
        World.HearCube!(good with { Event = 0 }); Frame(); Check("an answer does not open it", Place == "Closed");
        World.Log.RemoveAll(l => l.StartsWith("TOAST") && false);
    }

    static string Tip() => string.Join("|", (string[])F("_cubeTip")!);

    static void Gold(int before)
    {
        Open(haul: [Chaos]); _hit = 2; _rareHit = 6; List<string> clips = [Scene.Clip]; bool eight = false; int lit = -1;
        Click(DrawB.X, DrawB.Y); Until("the golden round begins", () => Scene.Busy, 2);
        for (int i = 0; i < 1200 && Scene.Busy; i++)
        {
            if (clips[^1] != Scene.Clip) { clips.Add(Scene.Clip); Console.WriteLine($"  {Scene.Clip} at {i / 60f:0.0} s"); }
            if (Scene.Clip == "rift" && Enumerable.Range(0, 8).All(t => Scene.Offer(t).Name == Rares[t].Name)) { eight = true; if (Scene.Pour > 0) lit = Scene.PourAt; }
            if (i is 110 or 330 or 420 or 480 or 560 or 640 or 720 or 800 or 860) _shot($"g{i}");
            Frame();
        }
        Check("clips: " + string.Join(" ", clips), string.Join(" ", clips) == "idle rift_open rift rift_close idle"); Check("the eight rare ones", eight); Check("the light ends on the rare one", lit == 6);
        Check($"one wish: {Wishes(1)}", Wishes(1) == 1); Check("the shelf's last", Scene.Haul[^1].Name == Rares[6].Name); Check("the old seven and a new one", Enumerable.Range(0, 8).All(t => Scene.Offer(t).Name == _s.Offers[t].Name) && Scene.Offer(0).Name == Seal.Name);
        Run(0.4); Shut("after gold", before);
        // The Red Skull takes it all.
        CubeTile[] offers = Start; offers[5] = Skull; Open(offers: offers, haul: [Chaos, Divine, Mage, Seal, Flask]); _hit = 5; _skull = true; Click(DrawB.X, DrawB.Y); Until("the skull's clip", () => Scene.Clip == "doom", 9);
        for (int i = 0; i < 160 && Place == "Cube"; i++) { if (i is 0 or 30 or 55 or 70 or 85 or 100 or 130) _shot($"s{i:000}"); Frame(); }
        Check("the shelf is empty", Scene.Haul.Length == 0); Run(0.5); _shot("s300"); Until("the skull's window closes", () => Place == "Closed", 5); Check($"one wish, no claim: {Sent.Count}", Sent.Count == 1);
        Check("the counter does not wait", !((HollowState)F("_hollow")!).Waiting); Check($"{Mine() - before} textures left after the skull", Mine() == before); Run(0.5); World.Playing.Clear(); // its last sound rings out over the game
        foreach (string clip in new[] { "rift_open", "rift", "rift_close" }) { Open(haul: [Chaos]); _hit = 2; Click(DrawB.X, DrawB.Y); Until(clip, () => Scene.Clip == clip, 20); Run(0.2); Shut("closed during " + clip, before); }
        Open(offers: offers, haul: [Chaos]); _hit = 5; _skull = true; Click(DrawB.X, DrawB.Y); Until("doom", () => Scene.Clip == "doom", 12); Run(0.3); Shut("closed during doom", before);
    }

    static void Wagers(int before)
    {
        CubeTile[] many = [.. Enumerable.Range(0, 40).Select(i => (i % 6) switch { 0 => Chaos, 1 => Divine, 2 => Seal, 3 => Flask, 4 => Mjolner, _ => Card })];
        Open(haul: many, count: 55); Click(ClaimB.X, ClaimB.Y); Run(1); Check("the haul", Scene.PanelOpen); Check("and 15 more", (string)F("_cubeMore")! == "and 15 more"); _shot("w1_haul"); Move(565, 312); Run(0.3); Check("a niche tells: " + Tip(), Tip().StartsWith("Chaos Orb|Currency|Stack: 6")); _shot("w1b_haul_tip");
        World.Key(0x1B); Run(0.4); Check("escape leaves the haul", !Scene.PanelOpen && Place == "Cube"); Click(ClaimB.X, ClaimB.Y); Run(0.4); Click(Back.X, Back.Y); Run(0.4); Check("so does Back", !Scene.PanelOpen); Click(ClaimB.X, ClaimB.Y); Run(0.4);
        Click(WagerB.X, WagerB.Y); Run(0.3); _shot("w2_ask"); Click(No.X, No.Y); Run(0.4); Check("No sends nothing", Sent.Count == 0 && Scene.PanelOpen);
        for (int n = 1; n <= 2; n++)
        {
            Click(WagerB.X, WagerB.Y); Run(0.3); Click(Yes.X, Yes.Y); Until("the wager", () => Scene.Clip == "wager", 4); if (n == 1) { Run(0.6); _shot("w3_charge"); }
            Until("it is won", () => Scene.Clip == "won", 4); if (n == 1) { Run(0.5); _shot("w4_won"); } Until("the haul again", () => Idle && Scene.Clip == "idle", 8); if (n == 1) { _shot("w5_doubled"); }
            Check($"doubled {n}", Scene.Haul[0].Count == 6 << n && Scene.Haul[1].Count == 1 << n && Wishes(2) == n);
        }
        Run(0.3); Check("no third wager", (string)F("_cubeNote2")! == "The Reliquary will not wager again."); Click(WagerB.X, WagerB.Y); Run(0.2); Click(Yes.X, Yes.Y); Run(0.4); Check($"nor is one sent: {Wishes(2)}", Wishes(2) == 2); _shot("w6_no_more");
        World.HearCube!(_s = _s with { Event = 0, MostWagers = 3 }); Run(0.3); Check("One More Time: a third is offered", (string)F("_cubeNote2")! == "Claiming, or losing a wager, ends the Reliquary."); Click(WagerB.X, WagerB.Y); Run(0.3); Check("and can be asked for", (bool)F("_cubeAsking")!); Click(No.X, No.Y); Run(0.4);
        Click(Take.X, Take.Y); Until("the end", () => Scene.Clip == "end", 4); Check($"claimed at its start: {Wishes(3)}", Wishes(3) == 1);
        for (int i = 0; i < 225; i++) { if (i is 60 or 150 or 180 or 205) _shot($"e{i}"); Frame(); }
        Until("the window fades", () => (float)F("_cubeShown")! < 0.7f, 3); _shot("e300_fade"); Check("the rewards wait for the end", Wishes(4) == 0); Until("the end closes", () => Place == "Closed", 3); Check($"then they fall: {Wishes(4)}", Wishes(4) == 1 && Sent[^1] is CubeWish { Kind: 4 }); Check($"one claim: {Wishes(3)}", Wishes(3) == 1); Check($"{Mine() - before} textures left after the end", Mine() == before);
        Check("the counter does not wait", !((HollowState)F("_hollow")!).Waiting); World.Playing.Clear();
        Open(haul: [Chaos, Divine]); _win = false; Click(ClaimB.X, ClaimB.Y); Run(0.4); Click(WagerB.X, WagerB.Y); Run(0.2); Click(Yes.X, Yes.Y); Until("it is lost", () => Scene.Clip == "lost", 5); Run(0.5); _shot("w7_lost"); Until("the lost window closes", () => Place == "Closed", 5);
        Check("lost: the counter does not wait", !((HollowState)F("_hollow")!).Waiting); Check($"{Mine() - before} textures left after the loss", Mine() == before); World.Playing.Clear();
        foreach (string clip in new[] { "wager", "won", "lost", "end" })
        {
            Open(haul: [Chaos]); _win = clip != "lost"; Click(ClaimB.X, ClaimB.Y); Run(0.3); if (clip == "end") Click(Take.X, Take.Y); else { Click(WagerB.X, WagerB.Y); Run(0.1); Click(Yes.X, Yes.Y); }
            Until(clip, () => Scene.Clip == clip, 6); Run(0.25); Shut("closed during " + clip, before); Check($"closed during {clip}: {Wishes(4)} times the rewards fall", Wishes(4) == (clip == "end" ? 1 : 0));
        }
        _refuse = "That did not work. Nothing was taken."; Open(haul: [Chaos]); _refuse = "That did not work. Nothing was taken."; Click(ClaimB.X, ClaimB.Y); Run(0.3); Click(Take.X, Take.Y); Run(0.5); Check("a refused claim takes nothing", Idle && Scene.PanelOpen && Scene.Haul.Length == 1 && (string)F("_cubeNote")! == _refuse); Shut("refused claim", before);
    }

    static void Stills(int before)
    {
        // A Seal among the tiles, and the light that stops on it.
        Open(); Check("a Seal's tile glows up", Enumerable.Range(0, 60).Any(_ => { Frame(); return Scene.Glow(0) > 0.5f; })); Check("no other does", Scene.Glow(1) == 0); _shot("n0_comes"); Until("idle", () => Idle); Run(1.6);
        _hit = 0; Click(DrawB.X, DrawB.Y); Until("the veil lights up", () => Scene.Beam > 0.5f, 9); for (int i = 0; i < 5; i++) { _shot($"n{i + 1}_seal"); Run(0.13); } Until("idle", () => Idle); Shut("a Seal", before); _hit = 4;
        Open(); Run(0.5); _shot("c0_still"); Check("no line without a haul", (string)F("_cubeLine")! == "");
        (string Text, int At)[] tips = [("Drake Seal|Magic Seal|1 in 9 draws", 0), ("Chaos Orb|Currency|Stack: 6|1 in 31 draws", 1), ("The Reliquary Wakes|Tears the veil open: one draw from eight rare offerings", 2), ("Divine Orb|Currency|1 in 494 draws", 3), ("Mjölner|Unique|1 in 1,200 draws", 4), ("The Doctor|Divination Card, tier 0|1 in 9,000 draws", 6)];
        foreach (var t in tips) { To(t.At); Run(0.2); Check($"\"{Tip()}\" is not \"{t.Text}\"", Tip() == t.Text); }
        To(4); Run(0.2); _shot("c1_hover"); foreach (var (name, at) in new[] { ("draw", DrawB), ("auto", AutoB) }) { Move(at.X, at.Y); Run(0.3); _shot("c2_" + name); }
        Shut("stills", before); Open(haul: [Mage, Mythic, Flask, Card, Chaos, Divine, Seal, Mjolner, Lost, Chaos]); { var (rx, ry) = CubeScene.OnRack(0); Move(rx, ry); } Run(0.3); Check("a rare one: " + Tip(), Tip() == "Triune Oath: The Stolen Crown|Mythic Seal|1 in 3,000 offerings"); Check("the line", (string)F("_cubeLine")! == "Unclaimed rewards are lost with the map."); _shot("c3_haul");
        Move(ClaimB.X, ClaimB.Y); Run(0.3); _shot("c3b_claim"); Move(Off.X, Off.Y); _hit = 4; Click(DrawB.X, DrawB.Y); Until("drawing", () => Scene.Busy, 2); Run(0.4); _shot("d0_turns"); Run(0.6); _shot("d1_light"); Run(0.4); _shot("d2_light"); Run(0.6); _shot("d2b_light"); Until("the hit", () => Scene.Pour > 0.3f, 8); Run(0.25); _shot("d3_hit"); Run(0.3); _shot("d4_rises"); Until("it flies", () => Scene.Flying.Count > 0, 2); Run(0.35); _shot("d4_flies"); Until("it lands", () => Scene.Flying.Count == 0, 2); Run(0.1); _shot("d5_lands"); Run(1.2); _shot("d6_new"); Shut("drawing", before);
    }

    /// <summary>The Thornbound Bride multiplies: her keeper looks in, the rewards burn and carry x3, and nobody has to wait for it.</summary>
    static void Gazes(int before)
    {
        Open(); Run(1.6); Check("without her nobody looks in", Scene.Gaze < 0 && F("_smoke") is null && !((System.Collections.IDictionary)F("_sheets")!).Contains("eyes")); Shut("without her", before);
        CubeTile[] offers = Start; offers[6] = Skull; Open(offers: offers, haul: [Seal, Chaos, Divine], times: 3); Until("she stirs", () => Scene.Gaze >= 0, 2);
        foreach (double at in new[] { .3, .5, .62, .8, 1.15, 1.3, 1.6, 2.0, 2.3, 3.2 }) { Until($"{at} s", () => Scene.Gaze >= at, 3); _shot($"g{at * 100:000}"); }
        Check("each reward burns, the golden tile and the skull do not", Enumerable.Range(0, 8).All(i => Scene.Burns(i) > 0.9f == i is not (2 or 6))); Check("the smoke is not late: " + ((Movie)F("_smoke")!).Skipped, ((Movie)F("_smoke")!).Skipped <= 2);
        _hit = 4; Click(DrawB.X, DrawB.Y); Until("the burst", () => Scene.Pour > 0.5f, 9); foreach (int i in Enumerable.Range(0, 7)) { Run(0.09); _shot($"h{i}"); } Until("idle", () => Idle); Run(1.3); Check($"the new offer burns as well: {Scene.Burns(4)}", Scene.Burns(4) > 0.9f); _shot("h8");
        Click(ClaimB.X, ClaimB.Y); Run(0.5); _shot("i_haul"); World.Key(0x1B); Run(0.4); Shut("with her", before);
        Open(times: 2); Click(DrawB.X, DrawB.Y); Until("a draw at once, while she comes", () => Scene.Busy && Scene.Gaze is >= 0 and < 1, 2); Until("idle", () => Idle); Check("she is there afterwards", Scene.Gaze > 1.5f); Run(0.3); _shot("j_two"); Shut("doubled", before);
        Open(times: 3, wait: false); Run(0.05); World.Left!("x"); Frame(); Check("left while loading", Place == "Closed" && Mine() == before); Run(0.5); Check("nothing comes later", Mine() == before);
    }

    /// <summary>Every frame of an opening with x3 and of three draws, for a preview film; which sound began at which frame is written beside it.</summary>
    static void Film(int before)
    {
        CubeTile[] offers = Start; offers[7] = Sign; Open(offers: offers, times: 3, wait: false); int k = 0, heard = World.Log.Count;
        void Take(double seconds) { for (int i = 0; i < seconds * 60; i++) { Frame(14); if (!(bool)F("_cubeOpen")!) { i--; heard = World.Log.Count; continue; } _shot($"f{k:0000}"); foreach (string l in World.Log.Skip(heard).Where(l => l.StartsWith("sound "))) Console.WriteLine($"@{k} {l[6..]}"); heard = World.Log.Count; k++; } }
        Take(4.4); _hit = 4; Click(DrawB.X, DrawB.Y); Take(3.1); (_hit, _gifts) = (7, 2); Click(DrawB.X, DrawB.Y); Take(4.4);
        offers = [.. _s.Offers]; offers[1] = Sign; World.HearCube!(_s = _s with { Event = 0, Offers = offers }); Take(0.4); (_hit, _gifts) = (1, 3); Click(DrawB.X, DrawB.Y); Take(4.6); Shut("film", before);
    }

    /// <summary>The Hollow Omen: its sign breaks, two or three cards come beside the tiles, and all of them land on the shelf, one after another.</summary>
    static void Omens(int before)
    {
        foreach (var (n, times, held) in new[] { (2, 1, 0), (3, 3, 1), (3, 1, 9), (2, 2, 41) })
        {
            CubeTile[] offers = Start; offers[7] = Sign; _gifts = n; _hit = 7; string at = $"{n} gifts, x{times}, {held} held";
            Open(offers: offers, haul: [.. Enumerable.Repeat(Chaos, Math.Min(held, 40))], count: held, times: times); Run(times > 1 ? 2.5 : 0.4); if (held == 0) { var (tx, ty) = CubeScene.At(7); Move(tx, ty); Run(0.3); Check("its text: " + Tip(), Tip().StartsWith("The Hollow Omen|")); _shot("a_sign"); }
            Check(at + ": the sign itself is not multiplied", Scene.Burns(7) == 0); int shown = Scene.Haul.Length;
            Click(DrawB.X, DrawB.Y); Until("the sign breaks", () => Scene.Flash(7) is > 0 and < 1, 9); int most = 0, flying = 0; List<int> landed = []; float open = 0; double t = 0; int pic = 0;
            while (Scene.Busy && t < 6) { most = Math.Max(most, Scene.Cards.Count(c => c.In > 0)); flying = Math.Max(flying, Scene.Flying.Count); open = Math.Max(open, Scene.Slit); if (landed.LastOrDefault(shown == 0 ? -1 : held) != Scene.HaulCount) landed.Add(Scene.HaulCount); if (held < 2 && (int)(t * 60) % 9 == 0) _shot($"{(held == 0 ? "b" : "c")}{pic++:00}"); Frame(8); t += 1 / 60.0; }
            Check($"{at}: {most} cards, torn {open:0.0} s, {t:0.0} s in all", most == n && open > 1.5 && t is > 2 and < 4.5); Check($"{at}: they land one by one: {string.Join(' ', landed)}", landed.Where(c => c > held).SequenceEqual(Enumerable.Range(held + 1, n)));
            Check($"{at}: nothing is left of it", Scene.Cards.Count == 0 && Scene.Slit < 0 && Scene.Flying.Count == 0 && Scene.Offer(7).Name.StartsWith("Divine") && Scene.HaulCount == _s.HaulCount); Check($"{at}: the tear is not late: {((Movie)F("_slit")!).Skipped}", ((Movie)F("_slit")!).Skipped <= 2);
            Shut(at, before);
        }
        CubeTile[] signs = Start; signs[4] = Sign; _gifts = 3; _hit = 4; Open(offers: signs); Click(AutoB.X, AutoB.Y); Until("two draws by themselves, over the sign", () => _s.Turn >= 9 && !Scene.Busy, 12); Check("auto goes on", Wishes(1) >= 2); Click(AutoB.X, AutoB.Y); Until("idle", () => Idle); Shut("auto", before);
        signs = Start; signs[1] = Sign; _hit = 1; Open(offers: signs); Click(DrawB.X, DrawB.Y); Until("torn", () => Scene.Slit > 0.6f, 10); World.Left!("x"); Frame(); Check("left while it is torn", Place == "Closed" && Mine() == before);
    }

    static int Skips() => (int)F("_cubeSkipped")! + (((Movie?)F("_cubeMovie"))?.Skipped ?? 0);

    static void Smooth(int before)
    {
        CubeTile[] offers = Start; offers[3] = Sign; _gifts = 3; Open(offers: offers, times: 3); int k = 0; double real = 0; List<string> late = []; foreach (int hit in new[] { 0, 1, 2, 3, 4, 5 }) { _hit = hit; Click(DrawB.X, DrawB.Y); for (int i = 0; i < 1500 && (k < 5 || !Idle || i < 20); i++) { long at = Stopwatch.GetTimestamp(); int was = Skips(); Frame(12); if (Skips() > was) late.Add($"{Scene.Clip}@{k}:{Skips() - was}"); real += Stopwatch.GetElapsedTime(at).TotalSeconds; k++; if (i > 20 && Idle) break; } }
        Console.WriteLine($"{k} frames in {real:0.0} s; late: {string.Join(" ", late)}"); Shut("smooth", before); string? log = World.Log.LastOrDefault(l => l.Contains("Reliquary:")); Check("a log line: " + log, log is not null && log.Contains("skipped 0"));
    }
}
