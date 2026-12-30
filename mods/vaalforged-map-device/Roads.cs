using System.Globalization;

namespace Vaalytics.Mods.MapDevice;

/// <summary>A line of a node: what it says, and what it does: one of the game's own map stats, or a word of ours ("!keep"). A line without either only tells something.</summary>
public readonly record struct RoadLine(string Text, uint Stat, string Own, int Value);

/// <summary>
/// A node of our Atlas tree. <paramref name="Type"/>: S the middle, s small, N notable, K keystone (one of a mechanic's ways), P bargain, C crown, H a Voidstone's socket, J an empty socket, M one choice of a
/// mastery. A choice is no place of its own: it is seated on its <paramref name="Host"/>, the heart of a circle, and is taken with it or without it.
/// <paramref name="Land"/> is the land whose Voidstone opens a <paramref name="Locked"/> node, or -1. <paramref name="X"/> and <paramref name="Y"/> are the tree's own measures round its middle.
/// </summary>
public sealed record RoadNode(int Index, char Type, string Icon, string Name, string Arm, int Land, int Cost, RoadLine[] Lines, int X, int Y, bool Locked, bool Large, int Host)
{
    public int[] Near { get; internal set; } = [];
    /// <summary>The circle it lies in, or -1.</summary>
    public int Seat { get; internal set; } = -1;
}

/// <summary>A way between two nodes, straight or bent towards two points.</summary>
public sealed record RoadEdge(int From, int To, int[] Bend);

/// <summary>A circle of the tree: one theme. <paramref name="Radius"/>, <paramref name="Inner"/> and <paramref name="Outer"/>: its rim and the two rings its nodes stand on. <paramref name="Side"/>: t the name stands
/// above it, b below, m at <paramref name="LabelX"/>, <paramref name="LabelY"/> to the side <paramref name="LabelTo"/>. <paramref name="Chance"/>: the stat by which a map comes to have the mechanic, or 0.</summary>
public sealed record RoadPlate(string Name, bool Great, float X, float Y, float Radius, float Inner, float Outer, char Side, uint Chance, float LabelX, float LabelY, int LabelTo, bool Small, float Hue, float Colour, int[] Nodes);

/// <summary>The mastery on the heart of a circle, and its choices.</summary>
public sealed record RoadMastery(int Host, string Name, int[] Choices);

/// <summary>What the taken nodes make of the cards.</summary>
/// <param name="Keep">For each land, how often in a hundred a card does not lose a use.</param>
/// <param name="Rare">How much more often Rare and Unique cards are dealt, in per cent.</param>
/// <param name="Mythic">What is added to the chance of a Mythic card, in per cent.</param>
/// <param name="Hold">The rarest card of a land stays when new ones are dealt.</param>
/// <param name="Uses">For each rarity, uses added.</param>
/// <param name="Once">Every card lasts one map, and nothing can keep it.</param>
/// <param name="Dealt">Cards that lie on a land.</param>
/// <param name="Every">Completed maps for a deal.</param>
/// <param name="Effect">For each rarity, the cards' increased effect in per cent.</param>
/// <param name="Pair">Another card of the land works on the map that is opened too; <paramref name="Both"/>: both lose two uses.</param>
/// <param name="Mute">Maps opened with a Mythic card do not count towards a deal.</param>
/// <param name="Eighth">Every eighth deal brings a Mythic card.</param>
/// <param name="Swap">Once in each deal a card can be exchanged for another.</param>
/// <param name="Plain">How many maps of each deal that are finished without a card count twice.</param>
/// <param name="Alter">Increased effect of a card when the last one was from another land, in per cent.</param>
/// <param name="Blind">What a card does is not told until it is played.</param>
/// <param name="Burn">When a deal is earned, every card that was not played is lost.</param>
public sealed record CardRules(int[] Keep, int Rare, int Mythic, bool Hold, int[] Uses, bool Once, int Dealt, int Every, int[] Effect, bool Pair, bool Both, bool Mute, bool Eighth, bool Swap, int Plain, int Alter, bool Blind, bool Burn)
{
    public int UsesOf(Card card) => Once ? 1 : Math.Max(1, card.Uses + Uses[card.Rarity]);

    /// <summary>The increased effect of a card on a map of <paramref name="land"/>, when the last one was played in <paramref name="last"/> (-1: none yet).</summary>
    public int EffectOf(int rarity, int land, int last) => Effect[rarity] + (last >= 0 && last != land ? Alter : 0);
}

/// <summary>The Eight Roads: our own tree of the Atlas, its rules and what it gives. Both halves of the mod read the same.</summary>
public static class Roads
{
    public static readonly RoadNode[] Nodes;
    public static readonly RoadEdge[] Edges;
    public static readonly RoadPlate[] Plates;
    /// <summary>The masteries, each found by the heart it is seated on.</summary>
    public static readonly Dictionary<int, RoadMastery> Masteries;
    /// <summary>The keystones of a mechanic: only one of them can be taken.</summary>
    static readonly Dictionary<string, int[]> Ways;

    /// <summary>Three points for each map of the best twelve in every land and one for each Voidstone, but never more than <see cref="Most"/>; and how many crowns can be worn.</summary>
    public const int PerMap = 3, Most = 145, Crowns = 2;
    /// <summary>Which tree the numbers of the nodes belong to. It goes up whenever they change; a saved tree of another number is given back.</summary>
    public const int Shape = 2;

    static Roads()
    {
        const StringSplitOptions clean = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
        string[][] kinds = [.. RoadsData.Kinds.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split('\t'))];
        RoadLine[][] lines = [.. kinds.Select(k => k[6].Split('|', StringSplitOptions.RemoveEmptyEntries).Select(Line).ToArray())];
        int[][] places = [.. RoadsData.Nodes.Split((char[])[' ', '\n', '\r'], clean).Select(Numbers)];
        Nodes = [.. places.Select((p, i) => new RoadNode(i, kinds[p[2]][0][0], kinds[p[2]][1], kinds[p[2]][2], kinds[p[2]][3], int.Parse(kinds[p[2]][4], CultureInfo.InvariantCulture), int.Parse(kinds[p[2]][5], CultureInfo.InvariantCulture),
            lines[p[2]], p[0], p[1], (p[3] & 1) != 0, (p[3] & 2) != 0, p.Length > 4 ? p[4] : -1))];
        Edges = [.. RoadsData.Edges.Split((char[])[' ', '\n', '\r'], clean).Select(Numbers).Select(e => new RoadEdge(e[0], e[1], e[2..]))];
        List<int>[] near = [.. Nodes.Select(_ => new List<int>())];
        foreach (RoadEdge e in Edges) { near[e.From].Add(e.To); near[e.To].Add(e.From); }
        foreach (RoadNode n in Nodes) n.Near = [.. near[n.Index]];
        Plates = [.. RoadsData.Plates.Split('\n', clean).Select(l => l.Split('|')).Select(f =>
        {
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            float[] name = [.. f[9].Split(',', clean).Select(N)];
            return new RoadPlate(f[0], f[1] == "arm", N(f[2]), N(f[3]), N(f[4]), N(f[5]), N(f[6]), f[7][0], uint.Parse(f[8], CultureInfo.InvariantCulture), name.Length > 2 ? name[0] : 0, name.Length > 2 ? name[1] : 0,
                name.Length > 2 ? (int)name[2] : 0, f[10] == "1", N(f[11]), N(f[12]), [.. f[13].Split(' ', clean).Select(int.Parse)]);
        })];
        for (int i = 0; i < Plates.Length; i++) foreach (int n in Plates[i].Nodes) Nodes[n].Seat = i;
        ILookup<int, int> choices = Nodes.Where(n => n.Type == 'M').ToLookup(n => n.Host, n => n.Index);
        foreach (RoadNode n in Nodes) if (n.Type == 'M') n.Seat = Nodes[n.Host].Seat;
        Masteries = RoadsData.Masteries.Split('\n', clean).Select(l => l.Split('|')).Select(m => new RoadMastery(int.Parse(m[0], CultureInfo.InvariantCulture), m[1], [.. choices[int.Parse(m[0], CultureInfo.InvariantCulture)]])).ToDictionary(m => m.Host);
        Ways = Nodes.Where(n => n.Type == 'K').GroupBy(n => n.Arm).ToDictionary(g => g.Key, g => g.Select(n => n.Index).ToArray());
    }

    static int[] Numbers(string text) => [.. text.Split(',').Select(n => int.Parse(n, CultureInfo.InvariantCulture))];

    static RoadLine Line(string text)
    {
        int at = text.IndexOf('~'), is_ = text.LastIndexOf('=');
        if (at < 0) return new(text, 0, "", 0);
        string what = text[(at + 1)..is_];
        int value = int.Parse(text[(is_ + 1)..], CultureInfo.InvariantCulture);
        return what[0] == '!' ? new(text[..at], 0, what[1..], value) : new(text[..at], uint.Parse(what, CultureInfo.InvariantCulture), "", value);
    }

    // ---- the rules

    public static int Earned(int[] best, int stones) => Math.Min(Most, best.Sum(b => Math.Min(b, Realm.PerLand)) * PerMap + System.Numerics.BitOperations.PopCount((uint)stones & 15));

    /// <summary>What a set of nodes costs; the middle is always there and costs nothing.</summary>
    public static int Price(IEnumerable<int> nodes) => nodes.Sum(i => i == 0 ? 0 : Nodes[i].Cost);

    public static bool Shut(RoadNode n, int stones) => n.Locked && (stones >> n.Land & 1) == 0;

    /// <summary>The nodes of which only one can be taken: the keystones of a mechanic, the choices of a mastery.</summary>
    public static int[] WaysOf(RoadNode n) => n.Type == 'K' && Ways.TryGetValue(n.Arm, out int[]? ways) ? ways : n.Type == 'M' ? Masteries[n.Host].Choices : [];

    /// <summary>The taken node that keeps this one closed, or -1.</summary>
    public static int Rival(RoadNode n, Func<int, bool> has) { foreach (int i in WaysOf(n)) if (i != n.Index && has(i)) return i; return -1; }

    /// <summary>A mastery's choice can be made when a notable, a keystone or a bargain of its theme is taken in its circle.</summary>
    public static bool Seated(RoadNode choice, Func<int, bool> has) => Plates[choice.Seat].Nodes.Any(i => Nodes[i].Type is 'N' or 'K' or 'P' && Nodes[i].Arm == choice.Arm && has(i));

    /// <summary>A crown needs a keystone of its mechanic.</summary>
    public static bool Earns(RoadNode crown, Func<int, bool> has) => !Ways.TryGetValue(crown.Arm, out int[]? ways) || ways.Any(has);

    /// <summary>Whether a path may go on from a node that is not taken yet: a crown is an end, and so is an empty socket.</summary>
    static bool Leads(int i, Func<int, bool> has) => Nodes[i].Type != 'C' && (Nodes[i].Type != 'J' || has(i));

    /// <summary>The nodes to take for this one, the cheapest way from what is taken; empty when it is taken or cannot be reached.</summary>
    public static int[] Way(int goal, Func<int, bool> has, int stones)
    {
        if (has(goal) || Rival(Nodes[goal], has) >= 0) return [];
        if (Nodes[goal].Type == 'M') return Seated(Nodes[goal], has) ? [goal] : [];
        int[] from = new int[Nodes.Length], price = new int[Nodes.Length];
        Array.Fill(from, -2); Array.Fill(price, int.MaxValue);
        PriorityQueue<int, int> open = new();
        for (int i = 0; i < Nodes.Length; i++) if (has(i) && Nodes[i].Type != 'M') { (from[i], price[i]) = (-1, 0); open.Enqueue(i, 0); }
        while (open.TryDequeue(out int at, out int paid))
        {
            if (at == goal) break;
            if (paid > price[at] || !Leads(at, has)) continue;
            foreach (int next in Nodes[at].Near)
            {
                int sum = paid + Nodes[next].Cost;
                if (from[next] == -1 || sum >= price[next] || Shut(Nodes[next], stones) || Rival(Nodes[next], has) >= 0) continue;
                (from[next], price[next]) = (at, sum);
                open.Enqueue(next, sum);
            }
        }
        if (from[goal] == -2) return [];
        List<int> way = [];
        for (int i = goal; from[i] != -1; i = from[i]) way.Insert(0, i);
        return [.. way];
    }

    /// <summary>Whether all of these nodes hang together with the middle.</summary>
    static bool Holds(HashSet<int> taken)
    {
        HashSet<int> seen = [0];
        Queue<int> open = new([0]);
        while (open.TryDequeue(out int at)) if (Nodes[at].Type != 'C') foreach (int next in Nodes[at].Near) if (taken.Contains(next) && seen.Add(next)) open.Enqueue(next);
        return taken.All(i => i == 0 || Nodes[i].Type == 'M' || seen.Contains(i));
    }

    /// <summary>Whether these nodes may be taken together, whatever they cost.</summary>
    public static bool Sound(IReadOnlyCollection<int> nodes)
    {
        if (nodes.Count >= Nodes.Length || nodes.Any(i => i < 1 || i >= Nodes.Length)) return false;
        HashSet<int> taken = [.. nodes];
        return taken.Count == nodes.Count && taken.Count(i => Nodes[i].Type == 'C') <= Crowns
            && taken.Select(i => Nodes[i]).All(n => Rival(n, taken.Contains) < 0 && (n.Type != 'M' || Seated(n, taken.Contains)) && (n.Type != 'C' || Earns(n, taken.Contains))) && Holds(taken);
    }

    // ---- what it gives

    /// <summary>A line of a land's own nodes holds for its maps only.</summary>
    static int Only(RoadNode n) => Array.FindIndex(Realm.Lands, l => l.Name == n.Arm);

    static IEnumerable<(RoadLine Line, int Land)> Lines(IEnumerable<int> nodes) => nodes.Where(i => i > 0 && i < Nodes.Length).SelectMany(i => Nodes[i].Lines.Select(l => (l, Only(Nodes[i]))));

    /// <summary>The map stats of the taken nodes for a map of this land; -1 for a map of no land.</summary>
    public static Dictionary<uint, int> StatsOf(IEnumerable<int> nodes, int land)
    {
        Dictionary<uint, int> stats = [];
        foreach (var (line, only) in Lines(nodes)) if (line.Stat != 0 && (only < 0 || only == land)) stats[line.Stat] = stats.GetValueOrDefault(line.Stat) + line.Value;
        return stats;
    }

    /// <summary>The sum of one of our own effects.</summary>
    public static int Sum(IEnumerable<int> nodes, string own) => Lines(nodes).Where(l => l.Line.Own == own).Sum(l => l.Line.Value);

    /// <summary>How often a circle's mechanic comes to a map from the tree alone, in per cent; -1 for what is no mechanic.</summary>
    public static int Chance(RoadPlate plate, IEnumerable<int> nodes) => plate.Chance == 0 ? -1 : Math.Clamp(Lines(nodes).Where(l => l.Line.Stat == plate.Chance).Sum(l => l.Line.Value), 0, 100);

    public static readonly CardRules Plain = Cards([]);

    public static CardRules Cards(IReadOnlyCollection<int> nodes)
    {
        Dictionary<string, int> sums = [];
        int[] keep = new int[4];
        foreach (var (line, only) in Lines(nodes))
        {
            if (line.Own == "") continue;
            if (line.Own == "keep") { for (int i = 0; i < 4; i++) if (only < 0 || only == i) keep[i] += line.Value; }
            else sums[line.Own] = sums.GetValueOrDefault(line.Own) + line.Value;
        }
        int Of(string own) => sums.GetValueOrDefault(own);
        int all = Of("eff");
        bool once = Of("once") > 0;
        return new(once ? new int[4] : keep, Of("rare"), Of("mythic"), Of("hold") > 0, [Of("use0"), 0, 0, Of("use3")], once, Realm.Dealt + Of("lie"), Math.Max(1, Realm.Every + Of("every")),
            [all + Of("eff0"), all + Of("eff1"), all + Of("eff2"), all], Of("pair") > 0, Of("double") > 0, Of("mute") > 0, Of("eighth") > 0, Of("swap") > 0, Of("plain") > 0 ? Of("plaincap") : 0, Of("alter"), Of("blind") > 0, Of("burn") > 0);
    }
}
