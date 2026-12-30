using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>
/// The menu's pictures. The lands, the plaques and the faces are our own and come with the mod. Buttons, panels, card frames, card pictures and map signs are read
/// from the player's own game, one file a frame on its thread, and put together beside it; none of them is shipped.
/// </summary>
sealed class MenuArt
{
    const string Ui = "Art/2DArt/UIImages/", Paintings = "Art/Textures/Interface/2D/DivinationCards/2DItems/Divination/Images/", Signs = "Art/2DItems/Maps/Atlas2Maps/New/", Fonts = "Art/2DArt/Fonts/", Index = "Art/UIImages1.txt";
    internal const string PlainFont = Fonts + "Fontin-Regular.ttf", CapsFont = Fonts + "Fontin-SmallCaps.ttf";

    // The interface's pictures lie on large sheets; the game's index says where.
    static readonly Dictionary<string, string> Sprites = new()
    {
        ["TriangleN"] = Ui + "Common/4K/ButtonTriangleNormal", ["TriangleH"] = Ui + "Common/4K/ButtonTriangleHover",
        ["MeterL"] = Ui + "InGame/AtlasMapMeterLeft", ["MeterM"] = Ui + "InGame/AtlasMapMeterMiddle", ["MeterR"] = Ui + "InGame/AtlasMapMeterRight", ["Notch"] = Ui + "InGame/AtlasMapMeterNotch",
        ["Panel"] = Ui + "InGame/CraftingWindow/4K/AtlasRelicBG", ["Card"] = Ui + "InGame/MTX/DivinationCardStash/4K/CardBackground", ["CardFrame"] = Ui + "InGame/MTX/DivinationCardStash/4K/StackCompleteFrame",
        ["Line"] = Ui + "InGame/4K/ItemsSeparatorDivinationCardFrame", ["Keystone"] = Ui + "InGame/4K/PassiveSkillScreenKeystoneFrameActive",
        ["ChosenL"] = Ui + "InGame/4K/ItemsHeaderUniqueSingleLineLeft", ["ChosenM"] = Ui + "InGame/4K/ItemsHeaderUniqueSingleLineMiddle", ["ChosenR"] = Ui + "InGame/4K/ItemsHeaderUniqueSingleLineRight",
        ["Row"] = Ui + "InGame/AtlasRegions/AtlasTrees/AtlasAscendancyHeaderBacking", ["RingN"] = Ui + "InGame/AtlasRegions/AtlasTrees/AtlasAscendancyIconFrameNormal",
        ["RingH"] = Ui + "InGame/AtlasRegions/AtlasTrees/AtlasAscendancyIconFrameActive", ["Note"] = Ui + "InGame/AtlasMissionNotification",
        ["BoneN"] = Ui + "InGame/Abyss/4k/AbyssPassiveSkillScreenKeystoneFrameNormal", ["Smoke"] = Ui + "InGame/AtlasAltar/IconBackgroundCleansingFire",
        ["ButtonNL"] = Ui + "Common/4K/ButtonGenericNormalLeft", ["ButtonNM"] = Ui + "Common/4K/ButtonGenericNormalMiddle", ["ButtonNR"] = Ui + "Common/4K/ButtonGenericNormalRight",
        ["ButtonHL"] = Ui + "Common/4K/ButtonGenericHoverLeft", ["ButtonHM"] = Ui + "Common/4K/ButtonGenericHoverMiddle", ["ButtonHR"] = Ui + "Common/4K/ButtonGenericHoverRight",
    };

    /// <summary>The three who may watch a map, by the server's numbers for them: at rest and chosen.</summary>
    static readonly string[] Watching = ["Maven", "Tangle", "CleansingFire"];
    static MenuArt()
    {
        for (int i = 0; i < 3; i++)
        {
            Sprites["Watch" + (i + 1)] = $"{Ui}InGame/AtlasScreen/{Watching[i]}ProgressTrackerDefault";
            Sprites["WatchOn" + (i + 1)] = $"{Ui}InGame/AtlasScreen/{Watching[i]}ProgressTrackerSelected";
        }
    }

    /// <summary>The pictures of the keys, of what waits behind the Thresholds, and the Voidstones.</summary>
    static readonly string[] Things = [.. Thresholds.Keys.Select(k => k.Art).Concat(Thresholds.All.SelectMany(t => t.Ways).Where(w => w.Guards).Select(w => w.Art)).Distinct()];

    /// <summary>The faces of the bosses behind the Thresholds: the game's own large drawings of them, and the square of each that is shown. Their items are too small for a medallion.</summary>
    static readonly Dictionary<string, (string File, int X, int Y, int Size)> Faces = new()
    {
        ["mav"] = F("AtlasTrees/TheMaven1"), ["sir"] = F("siruskeystone"), ["sha"] = F("AtlasTrees/ElderShaperNotable2", 20, 14, 112), ["eld"] = F("AtlasTrees/ElderShaperNotable2", 66, 4, 110), ["ue"] = F("shaperandelderkeystone"),
        ["cor"] = F("cortexkeystone"), ["dread"] = F("AtlasTrees/AtlasMemoriesNotableBenevolence"), ["fear"] = F("AtlasTrees/AtlasMemoriesNotableAnger"), ["neglect"] = F("AtlasTrees/AtlasMemoriesNotableIgnorance"),
        ["exa"] = F("searingexarchkeystone"), ["sta"] = F("AtlasTrees/TheCleansingFire2"), ["eat"] = F("AtlasTrees/TheTangle3"), ["hun"] = F("AtlasTrees/TheTangle4"),
    };
    static (string, int, int, int) F(string name, int x = 0, int y = 0, int size = 0) => ($"Art/2DArt/SkillIcons/passives/4k/{name}.dds", x, y, size);

    readonly Func<string, string> _own;
    readonly Dictionary<string, Func<Pix>> _recipes = [];
    readonly Dictionary<string, Pix> _parts = [], _made = [];
    readonly Queue<string> _wanted = new();
    readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, (string Sheet, int X, int Y, int W, int H)> _places = [];
    Task? _work;
    float _wait, _k = 1;
    int _tries, _at;

    internal GameFont? Plain { get; private set; }
    internal GameFont? Caps { get; private set; }
    /// <summary>What went wrong, once.</summary>
    internal string? Problem { get; private set; }
    internal bool Ready { get; private set; }
    /// <summary>How many pictures there will be.</summary>
    internal int Count => _recipes.Count;
    /// <summary>Pixels in a unit of the page, for these pictures.</summary>
    internal float Scale => _k;

    /// <param name="own">The file of one of the mod's own pictures.</param>
    internal MenuArt(Func<string, string> own) { _own = own; Recipes(); }

    /// <summary>Takes the pictures out, one by one, to be handed to the graphics card.</summary>
    internal (string Name, int W, int H, byte[] Rgba)? Next()
    {
        if (!Ready || _made.Count == 0) return null;
        (string name, Pix pix) = _made.First();
        _made.Remove(name);
        return (name, pix.Width, pix.Height, pix.Straight());
    }

    /// <summary>One step a frame: the index, then the sheets it names, icons, signs and fonts, then the painting.</summary>
    internal void Step(float seconds, float scale, Func<string, byte[]?> read)
    {
        if (Ready || Problem is not null || scale <= 0 || _work is { IsCompleted: false } || (_wait -= seconds) > 0) return;
        if (_work?.Exception is { } error) { Problem = error.GetBaseException().Message; _files.Clear(); return; }
        switch (_at)
        {
            case 0:
                if (read(Index) is not { } index) { if (++_tries == 60) Problem = "the game does not hand out " + Index; _wait = 1; return; }   // not yet, right after the start
                _k = Math.Clamp(scale, .75f, 2);
                _work = Task.Run(() => FindSprites(index));
                _at = 1;
                break;
            case 1:
                IEnumerable<string> paintings = Realm.Cards.Select(c => PaintingFile(c)), signs = Realm.Lands.SelectMany(l => l.Maps).Select(m => SignFile(m.Sign));
                foreach (string file in _places.Values.Select(p => p.Sheet).Concat(paintings).Concat(signs).Concat(Things).Concat(Faces.Values.Select(f => f.File)).Concat(Thresholds.All.Select(t => t.StoneArt)).Concat(Thresholds.Night.Select(n => SignFile(n.Sign))).Append(PlainFont).Append(CapsFont).Distinct(StringComparer.OrdinalIgnoreCase)) _wanted.Enqueue(file);
                _at = 2;
                break;
            case 2:
                string next = _wanted.Dequeue();
                if (read(next) is not { } bytes) { Problem = "the game has no file " + next; _files.Clear(); return; }
                _files[next] = bytes;
                if (_wanted.Count == 0) (_work, _at) = (Task.Run(Paint), 3);
                break;
            default:
                Ready = true;
                break;
        }
    }

    /// <summary>Waits for a painting under way, before the mod is unloaded.</summary>
    internal void Stop() { try { _work?.Wait(5000); } catch (AggregateException) { } }

    static string PaintingFile(Card card) => $"{Paintings}{card.Painting}.dds";
    static string SignFile(string sign) => $"{Signs}{sign}.dds";

    void FindSprites(byte[] index) => _places = Find(index, Sprites);

    /// <summary>Where the game keeps these pictures: for each name of ours the sheet and the place on it.</summary>
    internal static Dictionary<string, (string Sheet, int X, int Y, int W, int H)> Find(byte[] index, Dictionary<string, string> sprites)
    {
        Dictionary<string, (string, int, int, int, int)> places = [];
        Dictionary<string, string> names = sprites.ToDictionary(s => s.Value, s => s.Key, StringComparer.OrdinalIgnoreCase);
        foreach (ReadOnlySpan<char> line in Encoding.Unicode.GetString(index).AsSpan().EnumerateLines())
        {
            int from = line.IndexOf('"') + 1, to = line[from..].IndexOf('"');
            if (from == 0 || to < 0 || !names.TryGetValue(line.Slice(from, to).ToString(), out string? name)) continue;
            string[] rest = line[(from + to + 1)..].ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (rest.Length != 5) continue;
            int[] at = [.. rest[1..].Select(int.Parse)];
            places[name] = (rest[0].Trim('"'), at[0], at[1], at[2] - at[0] + 1, at[3] - at[1] + 1);   // the last pixel is part of the picture
        }
        if (sprites.Keys.FirstOrDefault(s => !places.ContainsKey(s)) is { } missing) throw new InvalidDataException("the game has no picture " + sprites[missing]);
        return places;
    }

    void Paint()
    {
        (Plain, Caps) = (new(_files[PlainFont]), new(_files[CapsFont]));
        foreach ((string name, (string sheet, int x, int y, int w, int h)) in _places) _parts[name] = GameDds.Read(_files[sheet], x, y, w, h);
        foreach (Card card in Realm.Cards) _parts["art " + card.Key] = GameDds.Read(_files[PaintingFile(card)]);
        foreach (Map map in Realm.Lands.SelectMany(l => l.Maps)) _parts["sign " + map.Sign] = GameDds.Read(_files[SignFile(map.Sign)]);
        foreach (string art in Things.Concat(Thresholds.All.Select(t => t.StoneArt))) _parts[art] = GameDds.Read(_files[art]);
        foreach (string file in Faces.Values.Select(f => f.File).Distinct()) _parts[file] = GameDds.Read(_files[file]);
        foreach (Nightmare night in Thresholds.Night) _parts["sign " + night.Sign] = GameDds.Read(_files[SignFile(night.Sign)]);
        foreach (string name in (string[])["plaque0", "plaque1", "plaque2", "plaque3", "plaque4", "opening", "guardian0", "guardian1", "guardian2", "guardian3", "bearer", "bearer_joined", "cube", "ember"]) _parts[name] = Png(File.ReadAllBytes(_own(name + ".png")));
        _files.Clear();
        Parallel.ForEach(_recipes, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 6) }, r => { Pix made = r.Value(); lock (_made) _made[r.Key] = made; });
        _parts.Clear();
    }

    /// <summary>One of our own PNGs, 8 bits a channel, with or without alpha.</summary>
    internal static Pix Png(byte[] f)
    {
        int I(int p) => BinaryPrimitives.ReadInt32BigEndian(f.AsSpan(p));
        int w = I(16), h = I(20), n = f[25] switch { 6 => 4, 2 => 3, _ => 0 };
        if (f[24] != 8 || n == 0 || f[28] != 0) throw new InvalidDataException("a picture of the mod is of another kind");
        MemoryStream packed = new(), open = new();
        for (int p = 8; p < f.Length; p += I(p) + 12) if (f[p + 4] == 'I' && f[p + 5] == 'D') packed.Write(f, p + 8, I(p));
        packed.Position = 0;
        using (ZLibStream z = new(packed, CompressionMode.Decompress)) z.CopyTo(open);
        byte[] raw = open.ToArray(), o = new byte[w * h * n];
        int row = w * n;
        for (int y = 0; y < h; y++) for (int x = 0; x < row; x++)
        {
            int a = x >= n ? o[y * row + x - n] : 0, b = y > 0 ? o[(y - 1) * row + x] : 0, c = x >= n && y > 0 ? o[(y - 1) * row + x - n] : 0, q = a + b - c, pa = Math.Abs(q - a), pb = Math.Abs(q - b), pc = Math.Abs(q - c);
            o[y * row + x] = (byte)(raw[y * (row + 1) + 1 + x] + raw[y * (row + 1)] switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) / 2, _ => pa <= pb && pa <= pc ? a : pb <= pc ? b : c });
        }
        Pix made = new(w, h);
        for (int i = 0; i < w * h; i++)
        {
            int a = n == 4 ? o[i * n + 3] : 255;
            for (int c = 0; c < 3; c++) made.Data[i * 4 + c] = (byte)((o[i * n + c] * a + 127) / 255);
            made.Data[i * 4 + 3] = (byte)a;
        }
        return made;
    }

    // ---- the recipes; their numbers are those of the mockup

    void Make(string name, float w, float h, Action<GameCanvas> paint, float k = 0) => _recipes[name] = () => { GameCanvas c = new(k > 0 ? k : _k, w, h); paint(c); return c.Pix; };
    void Whole(string name, string part, float w, float h, float bright = 1) => Make(name, w, h, c => c.Image(_parts[part], 0, 0, c.Pix.Width / c.K, c.Pix.Height / c.K, bright: bright));   // to the last whole pixel, or parts laid side by side show a line

    static float Smooth(float from, float to, float x) { x = Math.Clamp((x - from) / (to - from), 0, 1); return x * x * (3 - 2 * x); }
    static float Oval(float x, float y, float cx, float cy, float rx, float ry) => MathF.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry));

    void Recipes()
    {
        foreach (string look in (string[])["N", "H"])
        {
            Whole("button" + look + "L", "Button" + look + "L", 29, 52); Whole("button" + look + "M", "Button" + look + "M", 29, 52); Whole("button" + look + "R", "Button" + look + "R", 29, 52);
            Whole("arrow" + look, "Triangle" + look, 40, 50);
        }
        Whole("meterL", "MeterL", 22, 36); Whole("meterM", "MeterM", 22, 36); Whole("meterR", "MeterR", 22, 36); Whole("notch", "Notch", 16, 18, .9f);
        Whole("line", "Line", 416, 13); Whole("ringN", "RingN", 122, 120); Whole("ringH", "RingH", 122, 120); Make("keystone", 250, 255, c => { c.Image(_parts["Keystone"], 0, 0, 250, 255); Aged(c, .62f, .86f); });
        Whole("note", "Note", 1000, 147); Whole("row", "Row", 404, 71); Whole("ember", "ember", 430, 430);
        Whole("chosenL", "ChosenL", 60, 71); Whole("chosenM", "ChosenM", 60, 71); Whole("chosenR", "ChosenR", 60, 71);
        foreach ((string name, float cw, float ch, bool hot) in ((string, float, float, bool)[])[("card", 400, 608, false), ("card_hot", 400, 608, true), ("card_tiny", 130, 206, false), ("card_small", 166, 310, true)]) Make(name, cw, ch, c =>
        {
            // The space where a card's name plate lies on the original is taken from further down, as in the mockup.
            (float w, float h) = (c.Pix.Width / c.K, c.Pix.Height / c.K);
            Pix all = _parts["Card"], cut = Cut(all, 70, 420, 236, 130);
            float kx = w / all.Width, ky = h / all.Height;
            c.Image(all, 0, 0, w, h);
            c.Image(cut, 73 * kx, 280 * ky, 236 * kx, 130 * ky);
            GameCanvas frame = new(c.K, w, h);
            Frame(frame, _parts["CardFrame"], w, h, w < 300 ? w / all.Width : Math.Max(1, c.K / 1.5f) / c.K);
            Aged(frame, .55f, .62f);   // the frame of the game glows; ours has hung in a cellar
            Over(c.Pix, frame.Pix);
            if (hot) c.Each((x, y, p) => { float g = .32f * (1 - Smooth(0, .75f, Oval(x, y, w / 2, h * .34f, w * .6f, h * .42f))) * p.A; return (p.R + (.78f - p.R) * g, p.G + (.22f - p.G) * g, p.B + (.12f - p.B) * g, p.A); });
        });
        Make("panel", 540, 870, c =>
        {
            // Corners, ornaments and pillars keep their shape; only the plain stretches between them change.
            Pix all = _parts["Panel"];
            const float u = .7f; float w = 540 / u, h = 870 / u, wide = 130 + (w - 804) / 2, high = h - 910, y = 0;
            foreach ((int from, int size, float to) in ((int, int, float)[])[(0, 460, 460), (460, 100, high), (560, 450, 450)])
            {
                float x = 0;
                foreach ((int left, int across, float wideTo) in ((int, int, float)[])[(0, 150, 150), (150, 130, wide), (280, 244, 244), (524, 130, wide), (654, 150, 150)])
                {
                    // One pixel over the seam, or a hair of the land shows between two parts.
                    c.Image(Cut(all, left, from, across, size), x * u, y * u, wideTo * u + .7f, to * u + .7f);
                    x += wideTo;
                }
                y += to;
            }
        });
        for (int i = 0; i < 4; i++) { string part = "guardian" + i; Make(part, 162, 162, c => c.Image(_parts[part], 0, 0, 162, 162, bright: 1.12f)); }
        Whole("bearer", "bearer", 88, 88); Whole("bearer_joined", "bearer_joined", 88, 88); Whole("cube", "cube", 176, 176);
        foreach (Card card in Realm.Cards)
        {
            Make("card " + card.Key, 348, 250, c => Painting(c, card, 0, 0, 348, 250));
            Make("card tiny " + card.Key, 106, 106, c => Painting(c, card, 0, 0, 106, 106));
            if (card.Rarity == 3) Make("card small " + card.Key, 138, 172, c => Painting(c, card, 0, 0, 138, 172));
            Make("plaque " + card.Key, 148, 228, c => Plaque(c, card));
        }
        foreach (Map map in Realm.Lands.SelectMany(l => l.Maps)) Make("plaque " + map.Area, 133, 205, c =>
        {
            c.Image(_parts["plaque0"], 0, 0, 133, 205);
            float[] sign = Clean(c, _parts["sign " + map.Sign], 133, 205, 18.5f, 54, 96);
            int w = c.Pix.Width, h = c.Pix.Height, one = Math.Max(1, (int)c.K);
            float Of(int x, int y) => y < 0 || y >= h ? 0 : sign[y * w + x];
            c.Each((px, py, p) =>
            {
                int x = Math.Min(w - 1, (int)(px * c.K)), y = Math.Min(h - 1, (int)(py * c.K));
                float dark = Of(x, y + one) * .6f, light = Of(x, y - one) * .12f, ink = Of(x, y) * .62f;
                float One(float v, float to) { v *= 1 - dark; v += (p.A - v) * light; return v + (to * p.A - v) * ink; }
                return (One(p.R, .79f), One(p.G, .706f), One(p.B, .557f), p.A);
            });
        });
        // Made at the size they are shown in, so that nothing is stretched: an item of one cell has 78 pixels, a Voidstone 80.
        foreach (string art in Things) { Whole("art small " + art, art, 58, 58); Whole("art tiny " + art, art, 40, 40); }
        foreach ((string code, (string file, int x, int y, int size)) in Faces) Make("face " + code, 100, 100, c =>
        {
            Pix all = _parts[file];
            c.Image(size > 0 ? Cut(all, x, y, size, size) : all, 0, 0, 100, 100);
            // All of them hang in the same dusk; the light falls off towards the frame.
            c.Each((px, py, p) => { float d = 1 - .5f * Smooth(.55f, 1.02f, Oval(px, py, 50, 47, 50, 50)), g = .3f * p.R + .59f * p.G + .11f * p.B; float One(float v) => (g + (v - g) * .86f) * .94f * d; return (One(p.R), One(p.G), One(p.B), p.A); });
        });
        for (int i = 0; i < 4; i++)
        {
            string art = Thresholds.All[i].StoneArt;
            Whole("stone " + i, art, 60, 60);
            Make("stone grey " + i, 60, 60, c => { c.Image(_parts[art], 0, 0, 60, 60); c.Each((_, _, p) => { float g = .5f * (.3f * p.R + .59f * p.G + .11f * p.B); return (g, g, g * 1.04f, p.A); }); });
        }
        for (int i = 1; i <= 3; i++) { Whole("watch" + i, "Watch" + i, 78, 78); Whole("watchOn" + i, "WatchOn" + i, 78, 78); }
        foreach (Nightmare night in Thresholds.Night) foreach (bool lit in (bool[])[false, true]) Make((lit ? "night lit " : "night ") + night.Area, 164, 166, c => NightRing(c, _parts["sign " + night.Sign], lit));
        Make("red smoke", 330, 386, RedSmoke);
        // Plain shapes: soft light, soft dark, the darkening at the page's edges and behind lists and names.
        Shape("soft", 128, 128, (x, y) => MathF.Pow(1 - Math.Min(1, Oval(x, y, 64, 64, 64, 64)), 1.6f));
        Shape("disc", 128, 128, (x, y) => 1 - Smooth(.35f, 1, Oval(x, y, 64, 64, 64, 64)));
        Shape("dot", 16, 16, (x, y) => 1 - Smooth(.35f, 1, Oval(x, y, 8, 8, 8, 8)));
        Shape("gem", 24, 24, (x, y) => Math.Clamp(11.5f - MathF.Abs(x - 12) - MathF.Abs(y - 12), 0, 1));
        Shape("strip", 256, 4, (x, _) => Math.Min(Smooth(0, 62, x), Smooth(0, 62, 256 - x)));
        Shape("left", 256, 4, (x, _) => 1 - Smooth(0, 256, x));
        Shape("down", 4, 128, (_, y) => 1 - Smooth(45, 128, y));
        Shape("edge", 480, 270, (x, y) => 1 - (1 - .85f * Smooth(.45f, 1, Oval(x, y, 240, 135, 312, 190))) * (1 - .8f * (1 - Smooth(0, 38, y))) * (1 - .8f * Smooth(225, 270, y)));
        Make("mist", 512, 512, Mist, k: 1);
    }

    void Shape(string name, int w, int h, Func<float, float, float> cover) => Make(name, w, h, c => c.Each((x, y, _) => { float a = Math.Clamp(cover(x, y), 0, 1); return (a, a, a, a); }), k: 1);

    /// <summary>A frame of any size: its corners and its thickness keep the pixels of the original, only the straight stretches grow longer. <paramref name="unit"/> is one of its pixels on the page.</summary>
    static void Frame(GameCanvas c, Pix all, float w, float h, float unit)
    {
        const int corner = 26;
        float end = MathF.Round(corner * unit * c.K) / c.K;
        (int From, int Size, float At, float To)[] across = [(0, corner, 0, end), (corner, all.Width - 2 * corner, end, w - 2 * end), (all.Width - corner, corner, w - end, end)], down = [(0, corner, 0, end), (corner, all.Height - 2 * corner, end, h - 2 * end), (all.Height - corner, corner, h - end, end)];
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
            if (i != 1 || j != 1) c.Image(Cut(all, across[i].From, down[j].From, across[i].Size, down[j].Size), across[i].At, down[j].At, across[i].To, down[j].To);
    }

    static Pix Cut(Pix from, int x, int y, int w, int h)
    {
        Pix made = new(w, h);
        for (int row = 0; row < h; row++) from.Data.AsSpan(((y + row) * from.Width + x) * 4, w * 4).CopyTo(made.Data.AsSpan(row * w * 4));
        return made;
    }

    /// <summary>A card's painting, read from the player's own game: cut to the shape of its place round its middle, its colours old and few, dark to the edges, in a thin worn line.</summary>
    void Painting(GameCanvas c, Card card, float x, float y, float w, float h, bool line = true)
    {
        Pix all = _parts["art " + card.Key];
        int wide = Math.Min(all.Width, (int)(all.Height * w / h)), high = Math.Min(all.Height, (int)(wide * h / w)), left = Math.Clamp((int)(all.Width * card.Middle / 100f - wide / 2f), 0, all.Width - wide);
        c.Image(Cut(all, left, (all.Height - high) / 2, wide, high), x, y, w, h);
        float keeps = (card.Rarity == 3 ? .78f : .60f) * (line ? 1 : .85f), reach = MathF.Min(w, h) * .30f;
        c.Each((px, py, p) =>
        {
            float edge = MathF.Min(MathF.Min(px - x, x + w - px), MathF.Min(py - y, y + h - py)), grey = .3f * p.R + .59f * p.G + .11f * p.B;
            float light = (.30f + .70f * Smooth(-reach * .25f, reach, edge)) * (1.12f - .30f * (py - y) / h);
            float One(float v, float dye) => (grey + (v - grey) * keeps) * dye * light;
            var made = (R: One(p.R, 1.04f), G: One(p.G, .97f), B: One(p.B, .86f), p.A);
            if (line && edge < 2.4f) { float bronze = edge < 1.2f ? .05f : .30f - .12f * (py - y) / h; made = (bronze, bronze * .80f, bronze * .54f, p.A); }
            return made;
        });
    }

    /// <summary>Metal that has lost its shine: fewer colours, darker, the brightest edges held back.</summary>
    static void Aged(GameCanvas c, float keeps, float bright) => c.Each((_, _, p) =>
    {
        float grey = .3f * p.R + .59f * p.G + .11f * p.B, held = bright / (1 + .55f * grey);
        return ((grey + (p.R - grey) * keeps) * held, (grey + (p.G - grey) * keeps) * held, (grey + (p.B - grey) * keeps) * held, p.A);
    });

    /// <summary>Lays one picture over another of the same size.</summary>
    static void Over(Pix under, Pix over)
    {
        for (int i = 0; i < under.Data.Length; i += 4) { int left = 255 - over.Data[i + 3]; for (int k = 0; k < 4; k++) under.Data[i + k] = (byte)Math.Min(255, over.Data[i + k] + under.Data[i + k] * left / 255); }
    }

    /// <summary>A card on the map: its painting behind our plaque's window, deep in shadow, with a breath of its rarity from below.</summary>
    void Plaque(GameCanvas c, Card card)
    {
        const float w = 148, h = 228;
        var (r, g, b) = Rgb(DeviceScreen.Light[card.Rarity]);
        GameCanvas window = new(c.K, w, h);
        Painting(c, card, w * .10f, h * .10f, w * .80f, h * .80f, line: false);
        window.Image(_parts["opening"], 0, 0, w, h);
        c.Each((x, y, p) =>
        {
            float open = window.Pix.Data[(Math.Min(window.Pix.Height - 1, (int)(y * c.K)) * window.Pix.Width + Math.Min(window.Pix.Width - 1, (int)(x * c.K))) * 4] / 255f;
            float a = open * p.A, dark = 1.02f * (1 - .86f * Smooth(.45f, 1.05f, Oval(x, y, w / 2, h * .54f, w * .36f, h * .36f))), glow = .10f * (1 - Smooth(0, 1, Oval(x, y, w / 2, h * .82f, w * .5f, h * .22f)));
            float One(float v, float to) { v = v * open * dark; return v + (to * a - v) * glow; }
            return (One(p.R, r), One(p.G, g), One(p.B, b), a);
        });
        // The plaque's own dark ground shows round the picture.
        GameCanvas over = new(c.K, w, h);
        over.Image(_parts["plaque" + (card.Rarity + 1)], 0, 0, w, h);
        Aged(over, .72f, .98f);
        Pix top = c.Pix, ground = over.Pix;
        for (int i = 0; i < top.Data.Length; i += 4) { int left = 255 - top.Data[i + 3]; for (int k = 0; k < 4; k++) top.Data[i + k] = (byte)Math.Min(255, top.Data[i + k] + ground.Data[i + k] * left / 255); }
    }

    /// <summary>A Nightmare Map: the game's ring of bones round a dark stone, and in it the game's own sign, scratched in and faintly hot. All of it is drawn at or below its own size, so it stays sharp.</summary>
    void NightRing(GameCanvas c, Pix sign, bool lit)
    {
        const float w = 164, h = 166, size = 122, middle = 82;
        GameCanvas ring = new(c.K, w, h);
        ring.Image(_parts["BoneN"], 0, 0, w, h);
        int wide = c.Pix.Width, high = c.Pix.Height, one = Math.Max(1, (int)MathF.Round(c.K));
        float[] shape = Clean(c, sign, w, h, (w - size) / 2, (h - size) / 2, size), near = Blur(shape, wide, high, (int)(2 * c.K)), far = Blur(Blur(shape, wide, high, (int)(7 * c.K)), wide, high, (int)(7 * c.K));
        float Of(int x, int y) => x < 0 || y < 0 || x >= wide || y >= high ? 0 : shape[y * wide + x];
        c.Each((px, py, _) =>
        {
            int x = Math.Min(wide - 1, (int)(px * c.K)), y = Math.Min(high - 1, (int)(py * c.K)), at = y * wide + x;
            float r = Oval(px, py, middle, middle + 1, 1, 1), stone = 1 - Smooth(60, 63, r), hollow = Smooth(18, 58, r);
            float grain = .82f + .36f * Grain(px, py), ink = shape[at], under = Math.Clamp(ink - Of(x, y - one), 0, 1), over = Math.Clamp(Of(x, y - one) - ink, 0, 1);
            float heat = Smooth(.3f, 1, near[at]) * (.55f + .45f * Grain(px + 40, py)), glow = far[at] * (lit ? .55f : .16f), dark = (1 - .72f * hollow) * grain;
            float bone = ring.Pix.Data[at * 4 + 3] / 255f, grey = (ring.Pix.Data[at * 4] * .3f + ring.Pix.Data[at * 4 + 1] * .59f + ring.Pix.Data[at * 4 + 2] * .11f) / 255f;
            float One(float dye, float ground, float cold, float hot, float shine)
            {
                float v = (ground * dark + glow * shine) * (1 - .55f * over);
                float mark = lit ? cold + (hot - cold) * heat : cold * (.75f + .5f * heat);
                v = (v + (mark - v) * ink) * (1 - .55f * under) * stone;
                return grey * dye * (lit ? 1.35f : 1.12f) + v * (1 - bone);   // old bone, not the green of the Abyss
            }
            float a = Math.Max(stone, bone);
            return (Math.Min(a, One(1.13f, .070f, .60f, .98f, .50f)), Math.Min(a, One(.99f, .058f, .27f, .55f, .095f)), Math.Min(a, One(.80f, .052f, .15f, .20f, .03f)), a);
        });
    }

    /// <summary>How much of each pixel one of the game's signs covers. The signs are small pictures: enlarged softly and then given an edge again, their strokes stay clean instead of stepped.</summary>
    static float[] Clean(GameCanvas c, Pix sign, float w, float h, float x, float y, float size)
    {
        GameCanvas cut = new(c.K, w, h);
        cut.Image(sign, x, y, size, size);
        float[] soft = new float[cut.Pix.Width * cut.Pix.Height];
        for (int i = 0; i < soft.Length; i++) soft[i] = cut.Pix.Data[i * 4 + 3] / 255f;
        return [.. Blur(soft, cut.Pix.Width, cut.Pix.Height, Math.Max(1, (int)MathF.Round(c.K))).Select(v => Smooth(.26f, .50f, v))];
    }

    /// <summary>The game's red smoke of the Searing Exarch's altars, without the empty ring in its middle: it rises behind the map that is chosen.</summary>
    void RedSmoke(GameCanvas c)
    {
        c.Image(_parts["Smoke"], 0, 0, 330, 386);
        c.Each((x, y, p) => { float k = Smooth(58, 78, Oval(x, y, 165, 193, 1, 1)); return (p.R * k, p.G * k, p.B * k, p.A * k); });
    }

    /// <summary>The unevenness of old stone, 0 to 1, the same every time.</summary>
    static float Grain(float x, float y)
    {
        static float At(int x, int y) { uint n = (uint)(x * 374761393 + y * 668265263); n = (n ^ n >> 13) * 1274126177; return ((n ^ n >> 16) & 0xFFFF) / 65535f; }
        float sum = 0;
        foreach ((float step, float part) in ((float, float)[])[(9, .5f), (4, .3f), (1.6f, .2f)])
        {
            float u = x / step, v = y / step; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); float f = Smooth(0, 1, u - i), g = Smooth(0, 1, v - j);
            sum += part * ((At(i, j) * (1 - f) + At(i + 1, j) * f) * (1 - g) + (At(i, j + 1) * (1 - f) + At(i + 1, j + 1) * f) * g);
        }
        return sum;
    }

    static float[] Blur(float[] from, int w, int h, int r)
    {
        if (r < 1) return from;
        float[] half = new float[from.Length], made = new float[from.Length];
        for (int y = 0; y < h; y++) { float sum = 0; for (int x = -r; x < w; x++) { if (x + r < w) sum += from[y * w + x + r]; if (x - r - 1 >= 0) sum -= from[y * w + x - r - 1]; if (x >= 0) half[y * w + x] = sum / (2 * r + 1); } }
        for (int x = 0; x < w; x++) { float sum = 0; for (int y = -r; y < h; y++) { if (y + r < h) sum += half[(y + r) * w + x]; if (y - r - 1 >= 0) sum -= half[(y - r - 1) * w + x]; if (y >= 0) made[y * w + x] = sum / (2 * r + 1); } }
        return made;
    }

    static (float R, float G, float B) Rgb(uint rgb) => ((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    /// <summary>Mist that can be laid edge to edge.</summary>
    static void Mist(GameCanvas c)
    {
        Random random = new(7);
        (int N, float[] V)[] layers = [.. new[] { 4, 8, 16, 32, 64 }.Select(n => (n, Enumerable.Range(0, n * n).Select(_ => random.NextSingle()).ToArray()))];
        c.Each((x, y, _) =>
        {
            float v = 0, part = .5f;
            foreach ((int n, float[] q) in layers)
            {
                float u = x / 512 * n, w = y / 512 * n; int i = (int)u % n, j = (int)w % n, k = (i + 1) % n, l = (j + 1) % n;
                float f = Smooth(0, 1, u - (int)u), t = Smooth(0, 1, w - (int)w);
                v += part * ((q[j * n + i] * (1 - f) + q[j * n + k] * f) * (1 - t) + (q[l * n + i] * (1 - f) + q[l * n + k] * f) * t);
                part *= .5f;
            }
            float a = Math.Clamp((v - .46f) * 3.6f, 0, 1); a *= a;
            return (.6f * a, .62f * a, .63f * a, a);
        });
    }
}
