using System.Reflection;
using LocalExile.Client.Sdk.Engine;
using Vaalytics.Mods.PetShopTest;
using Vaalytics.Mods.PetShopTest.Client;

/// <summary>The Reliquary of the hideout: the talk, the shelves, what is bought, refusals, no answer, Escape, and whether all is freed.</summary>
static class StallSim
{
    static int _bad;
    static void Check(string what, bool good) { Console.WriteLine((good ? "ok     " : "FAILED: ") + what); if (!good) _bad++; }

    public static void Go(PetShopTestClientMod mod, FakeOverlay overlay, int w, int h, Action<string> shot)
    {
        object? F(string name) => (typeof(PetShopTestClientMod).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name)).GetValue(mod);
        string Place() => F("_place")!.ToString()!;
        void Frame() { World.Frame(1 / 60f); Thread.Sleep(3); overlay.Draw(false); }
        void Run(double s) { for (int i = 0; i < s * 60; i++) Frame(); }
        bool Until(Func<bool> done, double s = 8) { for (int i = 0; i < s * 60; i++) { if (done()) return true; Frame(); } return false; }
        void Move(float x, float y) { float s = Math.Min(h / 1080f, w / 1920f); overlay.Mouse = new OverlayCanvasInput((w - 1920 * s) / 2 + x * s, (h - 1080 * s) / 2 + y * s, 0, 0, 0, w, h, true, false, false, false); }
        void Click(float x, float y) { Move(x, y); overlay.Mouse = overlay.Mouse with { LeftClicked = true }; overlay.Draw(false); overlay.Mouse = overlay.Mouse with { LeftClicked = false }; Frame(); }
        (float X, float Y) Cell(int place) => (139 + place * 238 + 107, 566 + 150);
        string ground = Path.Combine(Environment.GetEnvironmentVariable("STALL_GROUND") ?? ".", $"ground{h}.rgba"); if (File.Exists(ground)) World.Backdrop = File.ReadAllBytes(ground);

        ShopState state = new(1, 346, 12, [10, 30, 5], [0, 0, 0, 0, 1, 1, 2], 0, 2, 0, null, "");
        List<object> sent = []; bool mute = false; string refuse = "";
        bool args_flame = Environment.GetEnvironmentVariable("FLAME") == "1";
        SealItem[] won =
        [
            new(5, -1, 5, 1, true, 83, "Drake Seal of the Slaughter", "", ["17% chance to gain Onslaught for 4 seconds on Kill"]), // as the server half words them (servertest shop)
            new(6, -1, 6, 2, true, 83, "Grim Oath", "Lion Seal", ["+1 to Maximum Frenzy Charges", "You have Tailwind if you have dealt a Critical Strike Recently"], 1),
            args_flame ? new(7, -1, 7, 3, true, 83, "Triune Oath: The Threefold Flame", "Mythic Seal", ["While three of this Seal are on your Pact Page:", "+1 to Maximum Endurance Charges", "+1 to Maximum Frenzy Charges", "+1 to Maximum Power Charges"])
                : new(7, -1, 4, 3, true, 83, "Triune Oath: The Stolen Crown", "Mythic Seal", ["While three of this Seal are on your Pact Page:", "When you Kill a Rare monster, you gain its Modifiers for 60 seconds"]),
        ];
        World.SendShop = m =>
        {
            sent.Add(m); if (mute) return;
            World.Queue.Enqueue(() =>
            {
                if (m is ShopBuy buy && refuse.Length == 0)
                {
                    int tier = state.Shelf[buy.Place];
                    state = state with { Event = 2, Place = buy.Place, Sold = state.Sold | 1 << buy.Place, Bought = won[tier], Refused = "" };
                    state = tier == 2 ? state with { Divine = state.Divine - 5 } : state with { Chaos = state.Chaos - state.Costs[tier] };
                }
                else if (m is ShopRefresh && refuse.Length == 0) state = state with { Event = 3, Sold = 0, Divine = state.Divine - state.Refresh, Bought = null, Refused = "" };
                else state = state with { Event = 0, Bought = null, Refused = refuse };
                World.HearShop!(state);
            });
        };
        int Buys() => sent.Count(m => m is ShopBuy); int Fresh() => sent.Count(m => m is ShopRefresh);

        Run(0.3); int before = overlay.Textures.Count;
        World.HearShop!(state with { Event = 0 }); Frame(); Check("an answer does not open it", Place() == "Closed");
        World.HearShop!(state with { Costs = [1, 2] }); World.HearShop!(state with { Shelf = [0, 3] }); World.HearShop!(state with { Place = 7 }); World.HearShop!(null!); Frame(); Check("unsound words do nothing", Place() == "Closed");
        Move(1880, 20); World.HearShop!(state); Run(0.35); shot("t1_begins"); Until(() => ((OverlayTextureHandle)F("_talkCube")!).IsValid); Run(1.6); shot("t2_talk");
        Move(660, 468); Run(2.4); shot("t3_hover"); Click(660, 468); Check("the shelves open", Until(() => (float)F("_stallShown")! >= 1)); Run(0.6); Move(1880, 20); Run(0.4); shot("s1_shelves"); Click(960, 936); Click(960, 936); Run(0.2); Check("a full shelf cannot be refreshed", Fresh() == 0);
        var at = Cell(1); Move(at.X, at.Y); Run(0.4); shot("s2_hover");
        for (int i = 0; i < 6; i++) Click(at.X, at.Y); Run(0.1); Check("six clicks are one purchase", Buys() == 1 && state.Chaos == 336);
        Until(() => (float)F("_opening")! > 0.9f); shot("o1_letter"); Until(() => (float)F("_opening")! > 1.28f); shot("o2_breaks"); Until(() => (float)F("_opening")! > 2.6f); shot("o3_magic"); Check("a Magic Seal is shown", F("_won") is SealItem { Kind: 5 });
        Click(960, 500); Check("a click goes back to the shelves", F("_won") is null && Place() == "Stall"); Run(0.6); Click(at.X, at.Y); Run(0.3); Check("what is sold is not sold again", Buys() == 1); shot("s7_sold");
        at = Cell(6); Click(at.X, at.Y); Run(0.2); Check("the mythical one asks first", Buys() == 1); shot("s3_asks"); Click(at.X, at.Y); Run(0.1); Check("and is bought by the second click", Buys() == 2 && state.Divine == 7);
        Run(0.6); Click(960, 500); Check("a click goes straight to the Seal", (float)F("_opening")! >= 1.85f && F("_won") is not null); Run(0.8); shot("o4_mythic"); World.Key(0x1B); Run(0.6); Check("Escape goes back to the shelves", F("_won") is null && Place() == "Stall");
        Run(0.4);
        at = Cell(4); Click(at.X, at.Y); Run(3); shot("o5_rare"); Check("a Rare Seal is shown", F("_won") is SealItem { Kind: 6 }); Click(960, 500); Run(0.6); Move(1880, 20); Run(0.4); shot("s4_three_sold");
        Click(960, 936); Run(0.3); Check("a refresh asks first", Fresh() == 0); shot("s8_asks"); Click(960, 936); Run(0.35); Check("and is paid by the second click", Fresh() == 1 && state is { Divine: 5, Sold: 0 }); shot("s9_filling"); Run(1.2); shot("s10_full");
        at = Cell(2);
        refuse = "Your inventory is full."; Click(at.X, at.Y); Run(0.4); shot("s5_refused"); Check("a refusal is shown", (string)F("_stallNote")! == refuse && F("_won") is null); refuse = "";
        mute = true; int asks = sent.Count(m => m is ShopAsk); Click(at.X, at.Y); Run(3.2); mute = false; Check("without an answer it asks", sent.Count(m => m is ShopAsk) == asks + 1 && (float)F("_stallWait")! == 0);
        state = state with { Event = 0, Chaos = 4, Divine = 1, Bought = null }; World.HearShop!(state); int had = Buys(); Click(at.X, at.Y); Run(0.3); Check("too few orbs: nothing is sent", Buys() == had); state = state with { Sold = 5 }; World.HearShop!(state); Click(960, 936); Click(960, 936); Run(0.3); Check("nor for a refresh", Fresh() == 1 && ((string)F("_stallNote")!).Contains("Divine")); shot("s6_poor");
        World.Key(0x1B); Run(0.5); Check("Escape goes back to the talk", Place() == "Talk"); World.Key(0x1B); Frame(); Check("and out", Place() == "Closed"); Check($"{overlay.Textures.Count - before} pictures left", overlay.Textures.Count == before);
        World.HearShop!(state with { Event = 1 }); Run(0.05); World.Left!("x"); Frame(); Check("leaving the area closes it at once", Place() == "Closed");
        World.HearShop!(state with { Event = 1 }); Run(1); World.HearShopShut!(new()); Frame(); Check("the server half closes it", Place() == "Closed");
        World.HearShop!(state with { Event = 1 }); Run(1.5); Click(660, 640); Check("Goodbye closes it", Place() == "Closed"); Check($"{overlay.Textures.Count - before} pictures left at the end", overlay.Textures.Count == before);
        mod.Unload(); Check($"{overlay.Textures.Count} after unloading", overlay.Textures.Count == 0);
        foreach (string l in World.Log.Where(l => l.Contains("MISSING") || l.Contains("WITHOUT") || l.Contains("unknown texture") || l.StartsWith("TOAST") || l.StartsWith("Warn"))) Check(l, false);
        Console.WriteLine(_bad == 0 ? "STALL OK" : $"STALL FAILED: {_bad}");
    }
}
