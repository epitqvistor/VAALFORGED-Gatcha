namespace Vaalytics.Mods.PetShopTest;

/// <summary>A node of the Reliquary's upgrades. Kind: s small, N notable, K keystone. Links: numbers in <see cref="Upgrades.All"/>, both ways;
/// -1 is the Reliquary in the middle.</summary>
public sealed record UpgradeNode(string Id, string Name, char Kind, string Arm, bool Beneath, string Art, float X, float Y, int[] Links, string[] Lines);

/// <summary>What both halves know of the upgrades: how many points there are, and which nodes can be taken.</summary>
public static partial class Upgrades
{
    /// <summary>The names of the nodes that do something already. Another one is only a way to them; its tooltip says so.</summary>
    public static readonly HashSet<string> Built =
    [
        "Reliquary Chance", "Hollowed", "Hollow Shards", "Free Draw", "Currency", "Scarabs", "Unique Items", "Divination Cards", "Hollow Omen", "Stirring", "Wager", "Red Skull",
        "A Foot in the Door", "Patient Guest", "Kept Warm", "The Long Fast", "They Gather", "Crowned in Ash", "Dragged in Chains", "Come to Hand", "Steady Hand", "The Seventh Draw",
        "Counted Twice", "Golden Shell", "Fine Steel", "The Missing Card", "Nothing but Coin", "Dealt Cards", "A Thicker Deck", "Dead Man's Hand", "Written in Smoke", "It Stirs Again", "Loaded Bones", "One More Time", "Empty Promise",
        "The Buried Host", "Unpaid Debt", "The Torn Veil",
    ];

    /// <summary>A class of its own, because the order in which the fields of two files are made is not certain.</summary>
    static class Index
    {
        internal static readonly bool[] Open = Opened();
        internal static readonly Dictionary<string, int> ById = All.Select((n, i) => (n.Id, i)).ToDictionary(p => p.Id, p => p.i);
    }

    public static int Points(int total) => Math.Min(MostPoints, total / ShardsEach);

    public static bool IsBuilt(int node) => Built.Contains(All[node].Name);

    /// <summary>Whether a node can be taken in this version: it does something, or a node that does lies behind it.</summary>
    public static bool Open(int node) => node >= 0 && node < All.Length && Index.Open[node];

    public static int Find(string id) => Index.ById.GetValueOrDefault(id, -1);

    /// <summary>A node is a way when a built one cannot be reached without it, or by a way as short.</summary>
    static bool[] Opened()
    {
        var open = new bool[All.Length];
        int[] far = [.. Enumerable.Repeat(int.MaxValue, All.Length)];
        Queue<int> next = new();
        for (int i = 0; i < All.Length; i++) if (All[i].Links.Contains(-1)) { far[i] = 1; next.Enqueue(i); }
        List<int> order = [];
        while (next.TryDequeue(out int at))
        {
            order.Add(at);
            foreach (int to in All[at].Links) if (to >= 0 && far[to] == int.MaxValue) { far[to] = far[at] + 1; next.Enqueue(to); }
        }
        order.Reverse(); // the outermost first
        foreach (int at in order) open[at] = IsBuilt(at) || All[at].Links.Any(to => to >= 0 && far[to] > far[at] && open[to]);
        return open;
    }

    /// <summary>The nodes of a set that hang on the Reliquary by others of it, from the inside out.</summary>
    static List<int> Hanging(IReadOnlySet<int> taken)
    {
        List<int> found = [.. taken.Where(i => i >= 0 && i < All.Length && All[i].Links.Contains(-1)).Order()];
        HashSet<int> seen = [.. found];
        for (int at = 0; at < found.Count; at++)
            foreach (int to in All[found[at]].Links) if (to >= 0 && taken.Contains(to) && seen.Add(to)) found.Add(to);
        return found;
    }

    /// <summary>Whether so many points and rebirths pay for these nodes, and none of them hangs alone.</summary>
    public static bool Sound(IReadOnlySet<int> taken, int points, int reborn) =>
        Hanging(taken).Count == taken.Count && taken.Count(i => !All[i].Beneath) <= points && taken.Count(i => All[i].Beneath) <= reborn;

    /// <summary>What of a saved tree still holds, after an update for instance: known nodes that hang on the Reliquary, as far as the points go.</summary>
    public static HashSet<int> Mend(IEnumerable<string> ids, int points, int reborn)
    {
        HashSet<int> kept = [];
        foreach (int node in Hanging(ids.Select(Find).Where(Open).ToHashSet()))
            if ((All[node].Beneath ? reborn-- : points--) > 0) kept.Add(node);
        return kept;
    }

    public static bool MayRemove(IReadOnlySet<int> taken, int node)
    {
        HashSet<int> left = [.. taken.Where(i => i != node)];
        return Hanging(left).Count == left.Count;
    }

    /// <summary>The nodes to take for this one, itself last. Empty when it is taken already or cannot be.</summary>
    public static int[] WayTo(IReadOnlySet<int> taken, int node)
    {
        if (!Open(node) || taken.Contains(node)) return [];
        Dictionary<int, int> after = [];
        Queue<int> next = new([node]);
        while (next.TryDequeue(out int at))
        {
            if (All[at].Links.Any(to => to == -1 || taken.Contains(to)))
            {
                List<int> way = [at];
                while (after.TryGetValue(way[^1], out int then)) way.Add(then);
                return [.. way];
            }
            foreach (int to in All[at].Links) if (Open(to) && to != node && after.TryAdd(to, at)) next.Enqueue(to);
        }
        return [];
    }
}
