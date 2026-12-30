using GameServer.Core;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.MapDevice;

/// <summary>
/// What our tree does inside a map, where the game has no stat of its own for it: harder monsters, and what the Abyss gives back. It asks the server's own events only, and it
/// counts for the tree the map was opened with, whoever is in it.
/// </summary>
internal sealed class Hunt(Func<IReadOnlyDictionary<string, string>?, (int[] Nodes, int Land)?> treeOf)
{
    /// <summary>One map: the words of its tree, and what has fallen in it so far.</summary>
    internal sealed class Quarry
    {
        internal readonly Dictionary<string, int> Words = [];
        internal int Toughness;
        internal bool Guardian, Feeds;
        internal int this[string word] => Words.GetValueOrDefault(word);
        // The Abyss of this map.
        internal int Slain, Fed, Feeding, Frenzied, Frenzies, Glutted, Gluttons, Counted;
        internal readonly Queue<double> Lately = new();
        internal int Angry => Math.Min(30, Counted * this["aanger"]);
        internal HashSet<int>? Bosses;
    }

    readonly ConditionalWeakTable<InstanceState, Quarry> _maps = new();

    internal void Hook(string id)
    {
        GameEvents.MonsterSpawnStats.Add(id, (player, variety, rarity) => Of(player) is { } map ? Harder(map, player, variety, rarity) : null);
        GameEvents.Drops.Add(id, roll => { if (Of(roll.Player) is { } map) Abyss(map, roll); });
    }

    /// <summary>The map this player is in, when it was opened from our menu with a tree.</summary>
    internal Quarry? Of(Player player)
    {
        if (player.Instance is not { } instance) return null;
        if (_maps.TryGetValue(instance, out Quarry? known)) return known;
        if (Game.MapRunOf(player) is not { } run || treeOf(run.ContentData) is not var (nodes, land)) return null;
        return _maps.GetValue(instance, _ => Made(nodes, land, run.ContentData!));
    }

    internal static Quarry Made(int[] nodes, int land, IReadOnlyDictionary<string, string> notes)
    {
        Quarry map = new() { Toughness = Roads.StatsOf(nodes, land).GetValueOrDefault(Stat.MapMonsterDifficultyTankinessPlusPct), Guardian = MapDeviceMod.GuardOf(notes) is not null };
        foreach (string word in Words) if (Roads.Sum(nodes, word) is not 0 and int sum) map.Words[word] = sum;
        map.Feeds = map.Words.Keys.Any(w => w[0] == 'a');
        return map;
    }

    static readonly string[] Words = ["might", "btough", "bmight", "brtough", "brmight", "etough", "emight", "gtough", "atough", "arare", "amagic", "afeed", "afeeddrop", "acap", "afrenzy", "afrenzydrop",
        "afrenzycap", "aold", "anoshard", "aonly", "aonlydrop", "aevery", "aeverycap", "aanger", "aglut", "aglutdrop", "gpair"];

    // ---- harder monsters

    const string All = "Metadata/Monsters/";
    static bool Named(string variety, string name, params string[] others) => variety.StartsWith(All, StringComparison.Ordinal) && variety.IndexOf(name, All.Length, StringComparison.Ordinal) >= 0
        && !others.Any(o => variety.AsSpan(All.Length).StartsWith(o, StringComparison.Ordinal));
    /// <summary>The monsters that rise from the cracks. A few of other leagues only have the word in their name.</summary>
    internal static bool FromAbyss(string variety) => Named(variety, "Abyss", "LeagueSynthesis", "LeagueAffliction", "LeagueDelve", "DelveAbyssCultist", "Daemon", "InvisibleFire");
    internal static bool FromBreach(string variety) => Named(variety, "Breach", "LeagueBetrayal", "LeagueUltimatum", "Daemon");
    internal static bool AnExile(string variety) => variety.StartsWith(All + "Exiles/", StringComparison.Ordinal);

    /// <summary>
    /// "Toughness of Monsters in Area" is a stat of the game's areas which the server only shows; the same stat of a monster is one it obeys: hits against it are divided by 100 + N per cent. More
    /// Damage goes by the monster's own "more" from wildwood dust, the one such factor every hit of a monster passes. Should a server give the area's stat to its monsters itself, ours has to go.
    /// </summary>
    static Dictionary<uint, int>? Harder(Quarry map, Player player, string variety, MonsterRarity rarity)
    {
        int tough = map.Toughness, might = map["might"];
        if (rarity == MonsterRarity.Unique && (map["btough"] | map["bmight"] | map["gtough"]) != 0 && Boss(map, player, variety)) { tough += map["btough"] + (map.Guardian ? map["gtough"] : 0); might += map["bmight"]; }
        if (map["brtough"] + map["brmight"] != 0 && FromBreach(variety)) { tough += map["brtough"]; might += map["brmight"]; }
        if (map["etough"] + map["emight"] != 0 && AnExile(variety)) { tough += map["etough"]; might += map["emight"]; }
        if (map["atough"] + map.Counted != 0 && FromAbyss(variety)) { if (rarity == MonsterRarity.Rare) tough += map["atough"]; might += map.Angry; }
        if (tough == 0 && might == 0) return null;
        Dictionary<uint, int> stats = [];
        if (tough != 0) stats[Stat.MonsterDifficultyTankinessPlusPct] = tough;
        if (might != 0) stats[Stat.MonsterDamagePlusPctFinalFromAzmeriDust] = might;
        return stats;
    }

    /// <summary>One of the bosses the game's tables name for this area.</summary>
    internal static bool Boss(Quarry map, Player player, string variety)
    {
        // A Conqueror's apparition stands beside him and is no boss of its own.
        map.Bosses ??= [.. (Game.Packs.For(player.Layout.Id)?.Bosses ?? []).Where(row => Game.Monsters.Find(row.ToString()) is { } boss && !boss.Id.Contains("Apparition", StringComparison.Ordinal))];
        return Game.Monsters.Find(variety) is { } found && map.Bosses.Contains(found.Row);
    }

    // ---- the Abyss

    static readonly string[] Kinds = ["Armours/", "Weapons/", "Rings/", "Amulets/", "Belts/", "Quivers/", "Gems/", "Flasks/"];
    static bool Worn(string item) => item.StartsWith("Metadata/Items/", StringComparison.Ordinal) && Kinds.Any(k => item.AsSpan(15).StartsWith(k, StringComparison.Ordinal));

    /// <summary>Scrolls and shards, by the game's own table.</summary>
    static readonly Lazy<string[]> Small = new(() => [.. Read()]);
    static IEnumerable<string> Read() => ClientTables.Table("BaseItemTypes").Where(r => r.Text("Id") is { } id && id.StartsWith("Metadata/Items/Currency/Currency", StringComparison.Ordinal)
        && (id.EndsWith("Shard", StringComparison.Ordinal) || id is "Metadata/Items/Currency/CurrencyIdentification" or "Metadata/Items/Currency/CurrencyPortal")).Select(r => r.Text("Id")!);
    internal static IReadOnlyList<string> Scraps => Small.Value;

    /// <summary>What a slain monster of the Abyss is worth. The server also rolls a monster's loot only to look at it, so nothing is counted before it is really given.</summary>
    static void Abyss(Quarry map, DropRoll roll)
    {
        if (!map.Feeds || !FromAbyss(roll.Monster.VarietyId)) return;
        MonsterRarity rarity = roll.Monster.Rarity;
        Random random = Random.Shared;
        int more = 0;
        bool fed, frenzied, glutted, old;
        lock (map)
        {
            fed = map.Feeding > 0 && rarity == MonsterRarity.Rare;
            frenzied = map.Frenzied > 0 && rarity is (MonsterRarity.Rare or MonsterRarity.Magic);
            glutted = map.Glutted > 0 && rarity == MonsterRarity.Rare;
            old = map["anoshard"] > 0 && map.Slain >= map["aold"];
            if (map["aevery"] > 0 && (map.Slain + 1) % map["aevery"] == 0 && map.Counted < map["aeverycap"]) more++;
        }
        if (fed) more += map["afeeddrop"];
        if (frenzied) more += map["afrenzydrop"];
        if (glutted) more += map["aglutdrop"];
        if (rarity == MonsterRarity.Rare && random.Next(100) < map["arare"]) more++;
        if (rarity == MonsterRarity.Magic && random.Next(100) < map["amagic"]) more++;
        if (rarity == MonsterRarity.Rare && map["aonly"] > 0)
        {
            roll.AddTransform(drops => drops.RemoveAll(d => Worn(d.Type.Id)));
            if (random.Next(100) < map["aonlydrop"]) more++;
        }
        if (old) foreach (string scrap in Scraps) roll.Weights.Items[scrap] = 0;
        for (int i = 0; i < more; i++) if (Game.DropsFor(roll.Player).CurrencyDrop(roll.Monster.Level, random, excludeScrolls: true, weights: old ? roll.Weights : null) is { } coin) roll.Made.Add(coin.Item);
        double now = Game.AreaTime(roll.Player);
        roll.OnAward(() => { lock (map) Count(map, now, fed, frenzied, glutted); });
    }

    /// <summary>One more has fallen, and what lay ready for it is gone.</summary>
    internal static void Count(Quarry map, double now, bool fed = false, bool frenzied = false, bool glutted = false)
    {
        map.Slain++;
        if (fed && map.Feeding > 0) map.Feeding--;
        if (frenzied && map.Frenzied > 0) map.Frenzied--;
        if (glutted && map.Glutted > 0) map.Glutted--;
        if (map["aevery"] > 0 && map.Slain % map["aevery"] == 0 && map.Counted < map["aeverycap"]) map.Counted++;
        if (map["afeed"] > 0 && map.Slain % map["afeed"] == 0 && map.Fed < map["acap"]) { map.Fed++; map.Feeding++; }
        if (map["aglut"] > 0 && map.Slain % map["aglut"] == 0 && map.Gluttons < 4) { map.Gluttons++; map.Glutted++; }
        if (map["afrenzy"] <= 0 || map.Frenzies >= map["afrenzycap"]) return;
        map.Lately.Enqueue(now);
        while (map.Lately.Count > 0 && now - map.Lately.Peek() > 4) map.Lately.Dequeue();
        if (map.Lately.Count < map["afrenzy"]) return;
        map.Lately.Clear(); map.Frenzies++; map.Frenzied++;
    }
}
