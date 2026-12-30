using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Vaalytics.Mods.MapDevice;

/// <summary>What one account has done on one Face: maps completed, and the cards that lie there.</summary>
internal sealed class FacePage
{
    public int[] Have { get; set; } = new int[4];
    public int[] Done { get; set; } = new int[4];
    public string[] Cards { get; set; } = [.. Enumerable.Repeat("", Realm.Count)];
    public int[] Uses { get; set; } = new int[Realm.Count];
    public int[] Fresh { get; set; } = [-1, -1, -1, -1];
    public bool Laid { get; set; }
    /// <summary>One bit for each land whose cards had their one exchange since they were dealt.</summary>
    public int Swapped { get; set; }
}

/// <summary>The mapping of one account in one league. All changes go through here, under its lock.</summary>
internal sealed class Progress
{
    public int Face { get; set; }
    public int Deals { get; set; } = 1;
    public int Steps { get; set; }
    public string[] Deck { get; set; } = [.. Realm.FirstDeck];
    public FacePage[] Faces { get; set; } = [.. Enumerable.Range(0, Realm.LastFace + 1).Select(_ => new FacePage())];

    /// <summary>For each land: calls ready, and completed maps of Tier 16 towards the next one.</summary>
    public int[] Calls { get; set; } = new int[4];
    public int[] CallSteps { get; set; } = new int[4];
    /// <summary>One bit for each Synthete slain since the Cortex was last opened, and for each Nightmare Map completed.</summary>
    public int Synthetes { get; set; }
    public int Night { get; set; }

    /// <summary>The nodes taken in The Eight Roads, and how many deals were made by hand.</summary>
    public int[] Tree { get; set; } = [];
    public int Dealings { get; set; }
    /// <summary>Which tree the nodes above belong to (<see cref="Roads.Shape"/>); a file from before the tree was made anew has none.</summary>
    public int Shape { get; set; }

    /// <summary>The land where the last card was played, or -1, and how many maps without a card counted twice towards the next deal.</summary>
    public int Last { get; set; } = -1;
    public int Bare { get; set; }

    /// <summary>What the last Guardians slain in a row give the next one, in steps; the code of the way whose Guardian may be called once more for free, or "".</summary>
    public int Chain { get; set; }
    public string Lent { get; set; } = "";

    (int[]? Of, CardRules Is) _rules;
    /// <summary>What the tree makes of the cards.</summary>
    internal CardRules Rules => ReferenceEquals(_rules.Of, Tree) ? _rules.Is : (_rules = (Tree, Roads.Cards(Tree))).Is;

    /// <summary>For each land, the most maps completed on one Face.</summary>
    int[] Best => [.. Enumerable.Range(0, 4).Select(land => Faces.Max(f => f.Have[land]))];
    internal int Points(int stones) => Roads.Earned(Best, stones);

    /// <summary>Takes these nodes and gives back all others. Null when it is done, else the reason why not.</summary>
    internal string? Take(int[] nodes, int stones)
    {
        if (!Roads.Sound(nodes)) return "These passives cannot be taken together.";
        if (nodes.Except(Tree).Any(i => Roads.Shut(Roads.Nodes[i], stones))) return "A Voidstone is missing for one of them.";
        if (Roads.Price(nodes) > Points(stones) && Roads.Price(nodes) > Roads.Price(Tree)) return "There are not enough points.";
        (Tree, Shape) = ([.. nodes.Order()], Roads.Shape);
        // Cards that lie there already last no longer than they would now.
        foreach (FacePage page in Faces) for (int i = 0; i < Realm.Count; i++) if (Realm.CardOf(page.Cards[i]) is { } card) page.Uses[i] = Math.Min(page.Uses[i], Rules.UsesOf(card));
        return null;
    }

    FacePage Page => Faces[Face];

    /// <summary>A file of a version that had fewer Faces is made longer; what is in it stays.</summary>
    internal Progress Grown()
    {
        if (Faces is { Length: > 0 and <= Realm.LastFace }) Faces = [.. Faces, .. Enumerable.Range(Faces.Length, Realm.LastFace + 1 - Faces.Length).Select(_ => new FacePage())];
        if (Tree is null || Shape != Roads.Shape || !Roads.Sound(Tree)) Tree = [];   // the tree has changed since: its points are free again
        return this;
    }

    /// <summary>A file may have been changed by hand: true when everything in it can be used.</summary>
    internal bool Sound() => Face is >= 0 and <= Realm.LastFace && Deals >= 0 && Steps is >= 0 and < Realm.Every + 3 && Deck is not null && DeckSound(Deck) && Faces is { Length: Realm.LastFace + 1 }
        && Calls is { Length: 4 } && Calls.All(c => c >= 0) && CallSteps is { Length: 4 } && CallSteps.All(c => c is >= 0 and < Thresholds.EveryCall + 2) && Synthetes is >= 0 and < 16 && Night is >= 0 and < 32 && Dealings >= 0 && Last is >= -1 and < 4 && Bare is >= 0 and <= 2 && Chain is >= 0 and <= 100 && Lent is { Length: <= 8 }
        && Faces.All(p => p is { Have.Length: 4, Done.Length: 4, Fresh.Length: 4, Cards.Length: Realm.Count, Uses.Length: Realm.Count } && p.Have.All(h => h is >= 0 and <= Realm.PerLand)
            && p.Fresh.All(f => f is >= -1 and < Realm.PerLand) && p.Swapped is >= 0 and < 16 && Enumerable.Range(0, Realm.Count).All(i => p.Cards[i] == "" ? p.Uses[i] == 0 : Realm.CardOf(p.Cards[i]) is { } c && p.Uses[i] >= 1 && p.Uses[i] <= c.Uses + 2));

    internal static bool DeckSound(string[] deck) => deck.Length is >= Realm.DeckLeast and <= Realm.DeckMost && deck.Distinct().Count() == deck.Length && deck.All(k => Realm.CardOf(k) is { Rarity: < 3 });

    internal void Wear(int face, Random random)
    {
        Face = face;
        if (Page.Laid) return;
        Page.Laid = true;
        if (face == Realm.Nightmares) return;   // no lands there, and no cards
        for (int land = 0; land < 4; land++) Deal(land, random);
    }

    int[] Mythics(int land) => [.. Enumerable.Range(land * Realm.PerLand, Realm.PerLand).Where(i => Realm.CardOf(Page.Cards[i]) is { Rarity: 3 })];

    /// <summary>Lays new cards on a land: three out of the deck, the rarer the less often. A Mythic card stays until it is played, and now and then one more comes.</summary>
    internal void Deal(int land, Random random, bool byHand = false)
    {
        FacePage page = Page;
        CardRules rules = Rules;
        int first = land * Realm.PerLand;
        int[] kept = Mythics(land);
        if (rules.Hold && kept.Length + 1 < rules.Dealt && Enumerable.Range(first, Realm.PerLand).Where(i => Realm.CardOf(page.Cards[i]) is { Rarity: < 3 }).OrderByDescending(i => Realm.CardOf(page.Cards[i])!.Rarity).Take(1).ToArray() is [var held]) kept = [.. kept, held];
        bool eighth = byHand && ++Dealings % 8 == 0 && rules.Eighth;
        for (int i = first; i < first + Realm.PerLand; i++) if (!kept.Contains(i)) (page.Cards[i], page.Uses[i]) = ("", 0);
        page.Fresh[land] = -1;
        page.Swapped &= ~(1 << land);
        List<string> pool = [.. Deck.Where(k => Realm.CardOf(k)!.Face <= Face && !kept.Any(i => page.Cards[i] == k))];
        List<string> spare = [.. Realm.Cards.Where(c => c.Rarity == 0 && c.Face <= Face && !pool.Contains(c.Key) && !kept.Any(i => page.Cards[i] == c.Key)).Select(c => c.Key)];
        while (pool.Count < rules.Dealt && spare.Count > 0) { int k = random.Next(spare.Count); pool.Add(spare[k]); spare.RemoveAt(k); }
        List<int> free = [.. Enumerable.Range(first, Realm.PerLand).Except(kept)];
        int last = -1;
        for (int n = kept.Length; n < rules.Dealt && pool.Count > 0; n++)
        {
            int at = random.Next(free.Count), map = free[at]; free.RemoveAt(at);
            int pick = Pick(pool, random);
            Lay(page, map, pool[pick]); pool.RemoveAt(pick); last = map;
        }
        if (last < 0 || !eighth && random.NextDouble() >= Realm.MythicChance + rules.Mythic / 100.0) return;
        Card[] mythic = [.. Realm.Cards.Where(c => c.Rarity == 3 && c.Face <= Face && !kept.Any(i => page.Cards[i] == c.Key))];
        if (mythic.Length == 0) return;
        Lay(page, last, mythic[random.Next(mythic.Length)].Key);
        page.Fresh[land] = last - first;
    }

    /// <summary>One card out of the pool, the rarer the less often.</summary>
    int Pick(List<string> pool, Random random)
    {
        int[] weights = [.. pool.Select(k => Realm.CardOf(k)!.Rarity switch { 0 => 800, 1 => 5 * (100 + Rules.Rare), _ => 3 * (100 + Rules.Rare) })];
        int roll = random.Next(weights.Sum()), pick = 0;
        while ((roll -= weights[pick]) >= 0) pick++;
        return pick;
    }

    /// <summary>Puts another card of the deck in the place of this one, once for each time cards are dealt to the land; a Mythic one cannot be given away. Null when it is done, else the reason why not.</summary>
    internal string? Swap(int map, Random random)
    {
        if (!Rules.Swap) return "No passive lets you exchange cards.";
        if (map is < 0 or >= Realm.Count || CardOn(map) is not { Rarity: < 3 } old) return "This card cannot be exchanged.";
        int land = map / Realm.PerLand;
        FacePage page = Page;
        if ((page.Swapped >> land & 1) != 0) return "A card of this land was exchanged already. New cards may be exchanged again.";
        HashSet<string> lying = [.. page.Cards.Skip(land * Realm.PerLand).Take(Realm.PerLand)];
        List<string> pool = [.. Deck.Where(k => k != old.Key && Realm.CardOf(k)!.Face <= Face && !lying.Contains(k))];
        if (pool.Count == 0) return "The deck has no other card for this Face.";
        page.Swapped |= 1 << land;
        Lay(page, map, pool[Pick(pool, random)]);
        return null;
    }

    void Lay(FacePage page, int map, string card) => (page.Cards[map], page.Uses[map]) = (card, Rules.UsesOf(Realm.CardOf(card)!));

    internal bool CanDeal(int land) => Deals > 0 && Face != Realm.Nightmares && Mythics(land).Length < Rules.Dealt;

    internal void Seen(int land) => Page.Fresh[land] = -1;

    internal Card? CardOn(int map) => Realm.CardOf(Page.Cards[map]);

    /// <summary>The map whose card works on this one too, or -1: any other card of the land, but no Mythic one.</summary>
    internal int PairOf(int map, Random random)
    {
        if (!Rules.Pair || CardOn(map) is null) return -1;
        int first = map / Realm.PerLand * Realm.PerLand;
        int[] others = [.. Enumerable.Range(first, Realm.PerLand).Where(i => i != map && CardOn(i) is { Rarity: < 3 })];
        return others.Length == 0 ? -1 : others[random.Next(others.Length)];
    }

    /// <summary>The card on this map has been taken into it, and that of <paramref name="other"/> with it. When one is used up, new cards are dealt to the land. Returns whether that was so.</summary>
    internal bool Spend(int map, Random random, int other = -1)
    {
        FacePage page = Page;
        int land = map / Realm.PerLand, price = other >= 0 && Rules.Both ? 2 : 1;
        bool gone = false;
        if (page.Cards[map] != "") Last = land;
        if (page.Cards[map] != "" && page.Fresh[land] == map % Realm.PerLand) Seen(land);
        foreach (int at in other >= 0 ? [map, other] : (int[])[map])
        {
            if (page.Cards[at] == "" || random.Next(100) < Rules.Keep[land] || (page.Uses[at] -= price) > 0) continue;
            (page.Cards[at], page.Uses[at], gone) = ("", 0, true);
        }
        if (gone) Deal(land, random);
        return gone;
    }

    /// <summary>A map of Tier 16 has been completed in this land. Returns whether that gave a call.</summary>
    internal bool Hear(int land)
    {
        if (Thresholds.All[land].Call == "" || ++CallSteps[land] < Thresholds.EveryCall + Roads.Sum(Tree, "call")) return false;
        CallSteps[land] = 0;
        Calls[land]++;
        return true;
    }

    /// <summary>A map opened on this Face has been completed; <paramref name="mute"/>: it does not count towards a deal; <paramref name="bare"/>: no card was played in it. Returns whether a new deal was earned.</summary>
    internal bool Complete(int face, int map, bool mute = false, bool bare = false)
    {
        FacePage page = Faces[face];
        int land = map / Realm.PerLand;
        page.Have[land] = Math.Min(Realm.PerLand, page.Have[land] + 1);
        page.Done[land] |= 1 << map % Realm.PerLand;
        if (mute) return false;
        if (bare && Bare < Rules.Plain) { Bare++; Steps++; }
        if (++Steps < Rules.Every) return false;
        (Steps, Bare) = (0, 0);
        Deals++;
        // Burn the Leftovers: every card of this Face that still has all its uses.
        if (Rules.Burn) for (int i = 0; i < Realm.Count; i++) if (Realm.CardOf(page.Cards[i]) is { } card && page.Uses[i] >= Rules.UsesOf(card))
        {
            if (page.Fresh[i / Realm.PerLand] == i % Realm.PerLand) page.Fresh[i / Realm.PerLand] = -1;
            (page.Cards[i], page.Uses[i]) = ("", 0);
        }
        return true;
    }

    // ---- the Guardians

    /// <summary>How much more the next Guardian drops, in per cent.</summary>
    internal int Trail => Math.Min(Roads.Sum(Tree, "gchaincap"), Chain * Roads.Sum(Tree, "gchain"));

    /// <summary>A Guardian has fallen. One that was lent anew after a defeat, and is slain in the same arena after all, is no longer owed.</summary>
    internal void Slew(int land, string way) { Chain = Math.Min(100, Chain + 1); if (Lent == way) { Lent = ""; Calls[land] = Math.Max(0, Calls[land] - 1); } }

    /// <summary>A Guardian has struck its caller down. Returns whether a call was given back for it; <paramref name="again"/>: this one was such a call already.</summary>
    internal bool Fell(int land, string way, bool again)
    {
        Chain = 0;
        if (again || Lent != "" || Roads.Sum(Tree, "gretry") <= 0) return false;
        Lent = way; Calls[land]++;
        return true;
    }

    internal DeviceMenu Tell(string say, bool road, DeviceKeys keys, bool here = true) => new(say, Face, [.. Realm.Faces.Select((_, i) => i == Realm.Nightmares ? Night == (1 << Thresholds.Night.Length) - 1 : Faces[i].Have.All(h => h == Realm.PerLand))], [.. Page.Have], [.. Page.Done],
        [.. Page.Cards], [.. Page.Uses], [.. Deck], Deals, Steps, [.. Page.Fresh], road, keys, [.. Tree], Points(keys.Stones), here, Last, Page.Swapped, Bare);
}

/// <summary>Keeps everybody's progress: one file for an account in a league, in <c>data/mods/&lt;id&gt;/progress/</c>.</summary>
internal sealed class ProgressFiles(string folder, Action<string> log)
{
    readonly ConcurrentDictionary<string, Lazy<Progress>> _open = new(StringComparer.Ordinal);

    // Names may hold signs a file name may not, so the file is found by a hash.
    string PathOf(string owner) => Path.Combine(folder, "progress", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(owner)))[..24].ToLowerInvariant() + ".json");

    internal Progress Of(string owner, Func<Progress> begin) => _open.GetOrAdd(owner, o => new(() => Load(o) ?? begin())).Value;

    Progress? Load(string owner)
    {
        string path = PathOf(owner);
        try
        {
            if (!File.Exists(path)) return null;
            if (JsonSerializer.Deserialize<Progress>(File.ReadAllText(path)) is { } found && found.Grown().Sound()) return found;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { log($"progress not read: {ex.Message}"); }
        // Put aside, never written over.
        try { File.Move(path, path + ".unreadable", overwrite: true); log($"{path} could not be used; it was set aside and the account begins anew."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log($"progress not set aside: {ex.Message}"); }
        return null;
    }

    /// <summary>Call under the lock of the progress.</summary>
    internal void Save(string owner, Progress progress)
    {
        string path = PathOf(owner), half = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(half, JsonSerializer.Serialize(progress));
            File.Move(half, path, overwrite: true);   // a crash in between leaves the old file whole
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log($"progress not saved: {ex.Message}"); }
    }
}
