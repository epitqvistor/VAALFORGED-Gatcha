using System.IO.Compression;
using System.Reflection;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;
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
    float s = shop ? Math.Min(H / 1080f, W / 1920f) : Math.Max(H / 1080f, W / 1920f);
    overlay.Mouse = new OverlayCanvasInput((W - 1920 * s) / 2 + x * s, (H - 1080 * s) / 2 + y * s, 0, 0, 0, W, H, true, false, false, false);
}
void Shot(string name) { overlay.Draw(true); Png.Save(Path.Combine(outDir, name + ".png"), W, H, overlay.Screen); Console.WriteLine($"{name}: {overlay.Calls} images, {overlay.Textures.Count} textures"); }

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
if (args.Contains("battle"))
{
    World.Pets!(); Run(2); Click(130, 290, false); Run(args.Contains("long") ? 16 : 11); Shot("b1_drake");
    Click(290, 290, false); Run(0.6); Shot("b2_battle_list"); Click(130, 290, false); Run(0.6); Shot("b3_drake_in_list"); World.Key(0x1B); Run(0.3);
    Click(290, 778, false); Run(0.4); Shot("b4_effects"); World.Key(0x1B); Run(0.3); Click(130, 600, false); Run(3); Shot("b5_drop_again");
    Click(450, 69, false); Run(0.4); mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
    return;
}
if (args.Contains("drakeshop"))
{
    World.Menu!(); Run(1.2); Click(150, 573, true); Run(0.8); Shot("d1_banner"); Move(1246, 783, true); Run(0.3); Shot("d2_hover");
    Click(1246, 783, true); Run(0.05); Shot("d3_loading"); Run(11); Shot("d4_preview"); Click(250, 69, false); Run(1.5); Shot("d5_replayed"); Click(110, 69, false); Run(0.3);
    // Leave a preview while it still loads, open another one: the second must show.
    Click(150, 237, true); Run(0.6); Click(1246, 783, true); Run(0.02); World.Key(0x1B); Click(150, 573, true); Run(0.6); Click(1246, 783, true); Run(4); Shot("d6_after_fast_switch"); Click(110, 69, false); Run(0.3);
    World.Log.Clear(); Click(150, 783, true); for (int i = 0; i < 60 && !World.Log.Any(l => l.StartsWith("sound")); i++) Run(0.1); Console.WriteLine($"my pets: first sound after {World.Log.Count} lines, {World.Log.LastOrDefault()}"); Run(1); Shot("d7_my_pets"); World.Key(0x1B); Run(0.4);
    // The deck holds every card once, so the drake turns up within as many draws as there are cards.
    for (int i = 0; i < 9 && args.Contains("draw"); i++) { World.Log.Clear(); Click(900, 940, true); Run(5.5); Click(110, 69, false); Shot("e" + i); World.Key(0x1B); Run(0.3); Console.WriteLine($"draw {i}: " + World.Log.FirstOrDefault(l => l.Contains(": frame"))); }
    if (args.Contains("draw")) { Click(1200, 940, true); Run(1); Click(1835, 62, false); Run(2.5); Shot("f_ten"); World.Key(0x1B); Run(0.2); }
    World.Key(0x1B); Run(0.2); Console.WriteLine($"after closing: {overlay.Textures.Count} textures left");
    mod.Unload(); Console.WriteLine($"after unload: {overlay.Textures.Count} textures left"); foreach (string l in World.Log) Console.WriteLine(l);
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
Click(150, 500, true); Run(0.8); Shot("3_breach");
Click(1246, 783, true); Run(1.6); Shot("p1_burst"); Run(6.5); Shot("p2_looping"); Move(1550, 300, false);
Move(250, 69, false); Run(0.3); Shot("p3_replay_hover"); Click(250, 69, false); Run(1.0); Shot("p4_replayed");
Click(110, 69, false); Run(0.3); Shot("p5_back_in_shop");
foreach ((int tab, string name) in new[] { (237, "abyss"), (321, "madness"), (405, "oversoul") })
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
    public static Action? Menu, Pets;
    public static Action<AreaEventArgs>? Entered;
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
            case "get_CurrentAreaId": return "Hideout";
            case "add_AreaEntered": World.Entered = (Action<AreaEventArgs>)a![0]!; return null;
            case "Send": World.Log.Add("sent " + System.Text.Json.JsonSerializer.Serialize(a![0])); return null;
            case "RunOnGameThread": World.Queue.Enqueue((Action)a![0]!); return null;
            case "PlaySoundFile": World.Log.Add($"sound {a![0]}"); if (!File.Exists(Path.Combine(World.Dir, "files", (string)a[0]!))) World.Log.Add("MISSING SOUND"); return 1;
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
    public OverlayState State => o.GetState();
    public float Scale => 1;
    public OverlayCanvasInput BeginCanvas(string id, float width, float height, uint backgroundAbgr) => o.Mouse;
    public void CanvasImage(OverlayTextureHandle t, float x0, float y0, float x1, float y1, uint tint = 0xFFFFFFFFu, float u0 = 0f, float v0 = 0f, float u1 = 1f, float v1 = 1f) => o.Paint(t, x0, y0, x1, y1, tint, u0, v0, u1, v1);
}

partial class FakeOverlay(int w, int h) : IOverlayService
{
    public readonly Dictionary<uint, (int W, int H, byte[] Data)> Textures = [];
    public readonly byte[] Screen = new byte[w * h * 4];
    public OverlayCanvasInput Mouse;
    public int Calls;
    Action<IOverlayDraw>? _draw; uint _next; bool _paint;
    public bool IsAvailable => true;
    public bool IsVisible { get; set; }
    public OverlayConfig Config => new();
    public IReadOnlyList<OverlayRegisteredTab> RegisteredTabs => [];
    public int ControlPort => 0;
#pragma warning disable CS0067
    public event Action<bool>? VisibilityChanged; public event Action? SnapshotRequested; public event Action<OverlayShortcut>? ShortcutPressed; public event Action<ushort>? PassthroughHotkeyPressed; public event Action<ushort>? HotkeyCaptured;
#pragma warning restore CS0067
    public OverlayState GetState() => OverlayState.Empty with { DisplayWidth = (uint)w, DisplayHeight = (uint)h };
    public IDisposable RegisterRenderer(string id, Action<IOverlayDraw> onDraw, int priority = 0, bool drawWhenHidden = false) { _draw = onDraw; return Fake.Of<IDisposable>(); }
    public OverlayTextureHandle CreateOrUpdateTexture(uint tw, uint th, ReadOnlySpan<byte> rgba, OverlayTextureHandle existing = default)
    {
        uint id = existing.IsValid ? existing.Id : ++_next;
        if (!Textures.TryGetValue(id, out var t) || t.Data.Length != tw * th * 4) t.Data = new byte[tw * th * 4];
        rgba.CopyTo(t.Data); Textures[id] = ((int)tw, (int)th, t.Data);
        return new(id);
    }
    public void DestroyTexture(OverlayTextureHandle t) { if (!Textures.Remove(t.Id)) World.Log.Add($"destroyed unknown texture {t.Id}"); }
    public OverlayTextureHandle CreateTextureFromPng(ReadOnlySpan<byte> png, OverlayTextureHandle existing = default) { (int tw, int th, byte[] d) = Png.Load(png.ToArray()); return CreateOrUpdateTexture((uint)tw, (uint)th, d, existing); }
    public void Draw(bool paint) { Calls = 0; _paint = paint; if (paint) Array.Clear(Screen); _draw?.Invoke(new FakeDraw(this)); }
    public int Count() { Draw(false); return Calls; }
    public void Paint(OverlayTextureHandle handle, float x0, float y0, float x1, float y1, uint tint, float u0, float v0, float u1, float v1)
    {
        Calls++;
        if (!Textures.TryGetValue(handle.Id, out var t)) { World.Log.Add($"DRAWN WITHOUT TEXTURE {handle.Id}"); return; }
        if (!_paint) return;
        float ta = (tint >> 24) / 255f, tr = (tint & 255) / 255f, tg = (tint >> 8 & 255) / 255f, tb = (tint >> 16 & 255) / 255f;
        Parallel.For(Math.Max(0, (int)MathF.Ceiling(y0 - .5f)), Math.Min(h, (int)MathF.Ceiling(y1 - .5f)), y =>
        {
            float v = (v0 + (y + .5f - y0) / (y1 - y0) * (v1 - v0)) * t.H - .5f; int iy = (int)MathF.Floor(v); float fy = v - iy;
            for (int x = Math.Max(0, (int)MathF.Ceiling(x0 - .5f)); x < Math.Min(w, (int)MathF.Ceiling(x1 - .5f)); x++)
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
