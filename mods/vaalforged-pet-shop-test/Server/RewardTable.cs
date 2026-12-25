namespace Vaalytics.Mods.PetShopTest;

/// <summary>One line of RewardRows. The id is a base type's, for uniques the unique's name.</summary>
internal sealed record RewardRow(string Group, string Id, string Name, string Art, double Weight, int Tier);

/// <summary>The mod's settings.json: the shares of the kinds, how far common and rare are brought together, and what is made rarer still.</summary>
internal sealed record RewardSettings(double Seals, double Currency, double Uniques, double Scarabs, double Cards, double Special, double Power, double RarePower, double TierZero, double Mirror, double Skull, double Omen);

/// <summary>The other settings: the Reliquary as the mod's own object, or as the stock one.</summary>
internal sealed record WorldSettings(bool OwnReliquary = true);

/// <summary>A reward with its chance for one tile. The look is the colour of its name: z tier 0, u unique, d card, c currency, m magic, k Codicil, g Mythic Seal.</summary>
internal sealed record Reward(string Key, string Id, string Name, string Kind, char Look, string Art, int Tier, int Least, int Most, double Chance);

/// <summary>The chances of all rewards: the plain ones, and the rare offerings of the golden tile.</summary>
internal sealed class RewardTable
{
    static readonly string[] Special = ["tainted", "chisels", "astrolabes", "embers", "ichors", "bosses"];

    readonly double[] _plainSums, _rareSums;
    readonly Dictionary<string, Reward> _byKey, _rareByKey;

    internal IReadOnlyList<Reward> Plain { get; }
    internal IReadOnlyList<Reward> Rare { get; }
    /// <summary>The chance of a new tile to be the Red Skull.</summary>
    internal double Skull { get; }
    /// <summary>The chance of a new tile to be the Hollow Omen.</summary>
    internal double Omen { get; }

    RewardTable(Reward[] plain, Reward[] rare, double skull, double omen)
    {
        (Plain, Rare, Skull, Omen) = (plain, rare, skull, omen);
        (_plainSums, _rareSums) = (Sums(plain), Sums(rare));
        _rareByKey = rare.ToDictionary(r => r.Key);
        _byKey = plain.Concat(rare).GroupBy(r => r.Key).ToDictionary(g => g.Key, g => g.First());
    }

    static double[] Sums(Reward[] rewards) { double sum = 0; return [.. rewards.Select(r => sum += r.Chance)]; }

    internal static RewardTable Build(IEnumerable<RewardRow> rows, RewardSettings s, Func<RewardRow, bool> known, Action<string> log)
    {
        List<RewardRow> kept = [];
        foreach (RewardRow row in rows)
            if (known(row)) kept.Add(row); else log($"Hollow Reliquary: {row.Name} ({row.Id}) is not in this game version and is left out.");
        Reward[] plain = Chances(kept, s, rare: false), rare = Chances(kept, s, rare: true);
        return new(plain, rare.Length > 0 ? rare : plain, s.Skull, s.Omen);
    }

    /// <summary>A reward and its chance for one tile, as the kinds' shares and the weights inside each say.</summary>
    static Reward[] Chances(List<RewardRow> rows, RewardSettings s, bool rare)
    {
        double power = rare ? s.RarePower : s.Power;
        List<Reward> made = [];
        void Put(double share, IEnumerable<(Reward Reward, double Weight)> group)
        {
            var all = group.Where(g => g.Weight > 0).ToArray();
            double sum = all.Sum(g => g.Weight);
            if (share > 0) made.AddRange(all.Select(g => g.Reward with { Chance = share * g.Weight / sum }));
        }
        IEnumerable<RewardRow> Of(string group) => rows.Where(r => r.Group == group);

        Put(s.Seals, Of("seals").Select(Seal).Where(r => !rare || r.Reward.Kind != "Lesser Seal"));
        Put(s.Currency, Of("currency").Where(r => !rare || r.Weight < .2).Select(r =>
        {
            var (least, most) = r.Weight switch { >= 1 => (4, 12), >= .5 => (2, 6), >= .15 => (1, 3), _ => (1, 1) };
            return (Make(r, "Currency", 'c', r.Weight < .0005 ? 0 : r.Weight < .02 ? 1 : 3, least, most), Math.Pow(r.Weight, power));
        }));
        Put(s.Special, (rare ? ["bosses"] : Special).SelectMany(g =>
        {
            double sum = Of(g).Sum(r => r.Weight);
            return Of(g).Select(r => (Make(r, "Currency", 'c', 3), r.Weight / sum));
        }));
        foreach (var (group, share, kind, look) in new[] { ("uniques", s.Uniques, "Unique", 'u'), ("scarabs", s.Scarabs, "Scarab", 'c'), ("cards", s.Cards, "Divination Card", 'd') })
            Put(share, RewardRows.TierShares[group].SelectMany((tierShare, tier) =>
            {
                RewardRow[] of = rare && tier > (group == "scarabs" ? 1 : 2) ? [] : [.. Of(group).Where(r => r.Tier == tier)];
                double sum = of.Sum(r => r.Weight), whole = Math.Pow(tierShare, power);
                // A scarab's rarest tier is no tier 0: it is not that rare.
                return of.Select(r => (Make(r, kind, look, group == "scarabs" ? tier + 1 : tier, 1, group == "cards" && tier > 3 ? 4 : 1), whole * r.Weight / sum));
            }));

        double Rarer(Reward r) => (r.Tier == 0 || r.Look == 'g' ? s.TierZero : 1) * (r.Name == "Mirror of Kalandra" ? s.Mirror : 1);
        double total = made.Sum(r => r.Chance * Rarer(r));
        return [.. made.Select(r => r with { Chance = r.Chance * Rarer(r) / total })];
    }

    static (Reward Reward, double Weight) Seal(RewardRow row)
    {
        var (kind, look) = row.Id[(row.Id.LastIndexOf('/') + 1)..] switch { "Codicil" => ("Codicil", 'k'), "MythicSeal" => ("Mythic Seal", 'g'), ['G', ..] => ("Greater Seal", 'u'), _ => ("Lesser Seal", 'm') };
        return (Make(row, kind, look, row.Tier), row.Weight);
    }

    static Reward Make(RewardRow row, string kind, char look, int tier, int least = 1, int most = 1) =>
        new($"{row.Group}:{row.Id}", row.Id, row.Name, kind, tier == 0 ? 'z' : look, row.Art, tier, least, most, 0);

    internal Reward? Find(string key) => _byKey.GetValueOrDefault(key);
    /// <summary>The same with its chance among the rare offerings.</summary>
    internal Reward? FindRare(string key) => _rareByKey.GetValueOrDefault(key);

    /// <summary>A reward by its chance, but none of <paramref name="not"/>, and how many of it.</summary>
    internal (Reward Reward, int Count) Pick(Random rng, IReadOnlySet<string> not, bool rare)
    {
        var (all, sums) = rare ? (Rare, _rareSums) : (Plain, _plainSums);
        for (int tries = 0; ; tries++)
        {
            int at = Array.BinarySearch(sums, rng.NextDouble() * sums[^1]);
            Reward reward = all[Math.Min(at < 0 ? ~at : at + 1, all.Count - 1)];
            if (tries == 200) // the settings leave few rewards: one of those not there yet, or again one that is
                reward = all.Where(r => r.Chance > 0 && !not.Contains(r.Key)).OrderByDescending(r => r.Chance).FirstOrDefault() ?? reward;
            if (tries >= 200 || !not.Contains(reward.Key)) return (reward, rng.Next(reward.Least, reward.Most + 1));
        }
    }
}
