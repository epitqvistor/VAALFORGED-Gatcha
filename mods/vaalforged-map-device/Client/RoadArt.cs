using System.Text;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>
/// The pictures of The Eight Roads. Icons, frames and sockets are read from the player's own game, a few files a frame on its thread, and put on a few sheets beside it; none of them is shipped.
/// The overlay has no smaller copies of a picture for far away views, so every sheet is made at four sizes, each half of the one before.
/// </summary>
sealed class RoadArt
{
    internal const int Levels = 4, Gap = 2;
    const string Ui = "Art/2DArt/UIImages/InGame/", Index = "Art/UIImages1.txt";
    /// <summary>The types that have an icon in a frame: small, notable, bargain, keystone, crown; which frame each wears, and how many pixels one takes at the largest size.</summary>
    internal const string Types = "sNPKC";
    internal static readonly int[] Frames = [0, 1, 1, 2, 2], Cells = [96, 152, 160, 220, 288], Row = [16, 16, 12, 12, 10];
    /// <summary>The radius of the icon in its frame, as a part of the frame's width.</summary>
    static readonly float[] Reach = [.36f, .315f, .315f, .335f, .335f];
    /// <summary>The frames: small, notable, keystone and jewel socket, each empty, within reach and taken.</summary>
    internal const int FrameCell = 220;
    /// <summary>The Cube in the middle; there as soon as the sheets are painted.</summary>
    internal CubeFilm? Cube { get; private set; }

    static readonly string[] States = ["Normal", "CanAllocate", "Active"];
    static readonly string[] Sides = ["Left", "Middle", "Right"];
    static readonly string[] Heads = ["Normal", "Notable", "Keystone"];

    static readonly Dictionary<string, string> Sprites = Names();
    static Dictionary<string, string> Names()
    {
        Dictionary<string, string> all = new() { ["Start"] = Ui + "AtlasScreen/AtlasPassiveSkillScreenStart", ["Hub"] = Ui + "AtlasScreen/AtlasPassiveSkillScreenGroupBackgroundSmallBlank", ["Points"] = Ui + "4K/PassiveSkillScreenPointsBackground",
            ["Slot"] = Ui + "AtlasScreen/WatchstoneCornerSlotShaperUnlocked" };
        string[] frames = [Ui + "4K/PassiveSkillScreenPassiveFrame", Ui + "AtlasScreen/AtlasPassiveSkillScreenNotableFrame", Ui + "AtlasScreen/AtlasPassiveSkillScreenKeystoneFrame", Ui + "4K/PassiveSkillScreenJewelSocket"];
        for (int t = 0; t < 4; t++) for (int s = 0; s < 3; s++) all[$"frame{t * 3 + s}"] = frames[t] + States[s];
        for (int h = 0; h < 3; h++) for (int s = 0; s < 3; s++) all[$"head{h}{"LMR"[s]}"] = $"{Ui}{Heads[h]}PassiveHeader{Sides[s]}";
        return all;
    }

    /// <summary>For each type its icons in their order on the sheets.</summary>
    static readonly string[][] Icons = [.. Types.Select(t => Roads.Nodes.Where(n => n.Type == t).Select(n => n.Icon).Distinct().ToArray())];
    static readonly int[] Places = [.. Roads.Nodes.Select(n => Types.IndexOf(n.Type) is >= 0 and var t ? Array.IndexOf(Icons[t], n.Icon) : -1)];

    readonly Func<string, string> _own;
    readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, (int W, int H)> _sizes = [];
    readonly Queue<string> _wanted = new();
    readonly Queue<(string Name, Pix Pix)> _made = new();
    Dictionary<string, (string Sheet, int X, int Y, int W, int H)> _places = [];
    Task? _work;
    float _wait;
    int _tries, _at;

    internal string? Problem { get; private set; }
    internal bool Ready { get; private set; }
    internal RoadArt(Func<string, string> own) => _own = own;

    static string FileOf(string icon) => $"Art/2DArt/SkillIcons/passives/{icon}.dds";

    internal void Step(float seconds, Func<string, byte[]?> read)
    {
        if (Ready || Problem is not null || _work is { IsCompleted: false } || (_wait -= seconds) > 0) return;
        if (_work?.Exception is { } error) { Problem = error.GetBaseException().Message; _files.Clear(); return; }
        switch (_at)
        {
            case 0:
                if (read(Index) is not { } index) { if (++_tries == 60) Problem = "the game does not hand out " + Index; _wait = 1; return; }
                (_work, _at) = (Task.Run(() => _places = MenuArt.Find(index, Sprites)), 1);
                break;
            case 1:
                foreach (string file in _places.Values.Select(p => p.Sheet).Concat(Icons.SelectMany(i => i).Where(i => i != "cube").Select(FileOf)).Distinct(StringComparer.OrdinalIgnoreCase)) _wanted.Enqueue(file);
                _at = 2;
                break;
            case 2:
                for (int i = 0; i < 3 && _wanted.TryDequeue(out string? next); i++)
                {
                    if (read(next) is not { } bytes) { Problem = "the game has no file " + next; _files.Clear(); return; }
                    _files[next] = bytes;
                }
                if (_wanted.Count == 0) (_work, _at) = (Task.Run(Paint), 3);
                break;
            default:
                Ready = true;
                break;
        }
    }

    internal void Stop() { try { _work?.Wait(5000); } catch (AggregateException) { } Cube?.Stop(); }

    internal (string Name, int W, int H, byte[] Rgba)? Next()
    {
        if (!Ready || !_made.TryDequeue(out var made)) return null;
        _sizes[made.Name] = (made.Pix.Width, made.Pix.Height);
        return (made.Name, made.Pix.Width, made.Pix.Height, made.Pix.Straight());
    }
    internal bool Out => Ready && _made.Count == 0;

    /// <summary>Where a node's icon lies: its sheet and the part of it, for this many pixels on the screen.</summary>
    internal (string Sheet, float U0, float V0, float U1, float V1) IconOf(RoadNode node, float pixels)
    {
        int t = Types.IndexOf(node.Type), level = LevelOf(Cells[t], pixels), at = Places[node.Index];
        return Cell($"icons {node.Type}{level}", Cells[t] >> level, at % Row[t], at / Row[t]);
    }

    /// <summary>The frame of a type (3 is the jewel socket) in one of its three states.</summary>
    internal (string Sheet, float U0, float V0, float U1, float V1) FrameOf(int type, int state, float pixels)
    {
        int level = LevelOf(FrameCell, pixels);
        return Cell($"frames {level}", FrameCell >> level, state, type);
    }

    static int LevelOf(int cell, float pixels) { int level = 0; while (level < Levels - 1 && (cell >> level + 1) >= pixels * .92f) level++; return level; }

    (string, float, float, float, float) Cell(string sheet, int cell, int x, int y)
    {
        (float w, float h) = _sizes.GetValueOrDefault(sheet, (1, 1));
        float left = x * (cell + Gap), top = y * (cell + Gap);
        return (sheet, left / w, top / h, (left + cell) / w, (top + cell) / h);
    }

    void Paint()
    {
        Dictionary<string, Pix> parts = _places.ToDictionary(p => p.Key, p => GameDds.Read(_files[p.Value.Sheet], p.Value.X, p.Value.Y, p.Value.W, p.Value.H));
        CubeFilm cube = new(File.ReadAllBytes(_own("cube_turns.bin")));
        Pix still = cube.Still();
        List<(string, Func<Pix>)> work = [];
        for (int t = 0; t < Types.Length; t++)
        {
            Pix[] icons = [.. Icons[t].Select(i => i == "cube" ? still : GameDds.Read(_files[FileOf(i)]))];
            for (int level = 0; level < Levels; level++)
            {
                (int kind, int cell) = (t, Cells[t] >> level);
                work.Add(($"icons {Types[t]}{level}", () =>
                {
                    int rows = (icons.Length + Row[kind] - 1) / Row[kind];
                    GameCanvas c = new(1, Row[kind] * (cell + Gap), rows * (cell + Gap));
                    float r = Reach[kind] * cell;
                    for (int i = 0; i < icons.Length; i++) c.Image(icons[i], i % Row[kind] * (cell + Gap) + cell / 2f - r, i / Row[kind] * (cell + Gap) + cell / 2f - r, 2 * r, 2 * r, round: true, shade: 5f * cell / Cells[kind], inset: 0);
                    return c.Pix;
                }));
            }
        }
        for (int level = 0; level < Levels; level++)
        {
            int cell = FrameCell >> level;
            work.Add(($"frames {level}", () =>
            {
                GameCanvas c = new(1, 3 * (cell + Gap), 4 * (cell + Gap));
                for (int i = 0; i < 12; i++) c.Image(parts[$"frame{i}"], i % 3 * (cell + Gap), i / 3 * (cell + Gap), cell, cell);
                return c.Pix;
            }));
        }
        for (int level = 0; level < 3; level++)
        {
            int part = level;
            work.Add(($"start {part}", () => Small(parts["Start"], part)));
            work.Add(($"hub {part}", () => Small(parts["Hub"], part)));
        }
        foreach (string whole in (string[])["Slot", "Points", .. Enumerable.Range(0, 3).SelectMany(h => "LMR".Select(s => $"head{h}{s}"))]) work.Add(("road " + whole, () => parts[whole]));
        work.Add(("cube turns", cube.Sheet));
        work.Add(("plate", Plate));
        Pix[] made = new Pix[work.Count];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 6) }, i => made[i] = work[i].Item2());
        for (int i = 0; i < made.Length; i++) _made.Enqueue((work[i].Item1, made[i]));
        _files.Clear();
        Cube = cube;
    }

    static Pix Small(Pix all, int level) { GameCanvas c = new(1, all.Width >> level, all.Height >> level); c.Image(all, 0, 0, c.Pix.Width, c.Pix.Height); return c.Pix; }

    // ---- our own ground

    /// <summary>The disc under a circle of the tree: bright in the middle and dark towards the rim. Its colour comes when it is drawn.</summary>
    static Pix Plate()
    {
        const int size = 640;
        Pix all = new(size, size);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float dx = x + .5f - size / 2f, dy = y + .5f - size / 2f, far = MathF.Sqrt(dx * dx + dy * dy), t = Math.Clamp((far / (size / 2f) - .1f) / .9f, 0, 1), shows = Math.Clamp(size / 2f - far, 0, 1), light = 1 - .56f * t;
            // A breath of noise, or the slow fall of the light shows as rings.
            float grain = ((x * 73856093 ^ y * 19349663) & 255) / 255f - .5f;
            byte c = (byte)Math.Clamp((light * 255 + grain) * shows, 0, 255);
            Span<byte> to = all.Data.AsSpan((y * size + x) * 4, 4);
            to[..3].Fill(c); to[3] = (byte)(shows * 255);
        }
        return all;
    }

    internal static (float X, float Y) Bend((float X, float Y) a, (float X, float Y) p, (float X, float Y) q, (float X, float Y) b, float t)
    {
        if (t >= 1) return b;
        float u = 1 - t, k0 = u * u * u, k1 = 3 * u * u * t, k2 = 3 * u * t * t, k3 = t * t * t;
        return (k0 * a.X + k1 * p.X + k2 * q.X + k3 * b.X, k0 * a.Y + k1 * p.Y + k2 * q.Y + k3 * b.Y);
    }
}
