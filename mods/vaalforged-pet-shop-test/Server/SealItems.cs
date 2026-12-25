using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>The Pact Seals as items: their bases, modifiers and two uniques in LocalExile's catalogs. The rows are those of SealRows.</summary>
internal static class SealItems
{
    internal enum Kind { None, Lesser, Greater, Codicil, Mythic }

    static readonly string[] Components = ["Base", "LocalStats", "Mods", "RenderItem"];
    static readonly uint[] Hashes = [.. SealRows.Bases.Select(b => ItemCatalog.ComputeHash32(b.Id))];
    /// <summary>The stats that only carry a line of our own text.</summary>
    static readonly uint[] TextStats = [Stat.OldDoNotUseManaLeechPctVsShockedEnemies, Greater, Lesser, Stat.OldDoNotUseLifeLeechFromAttackDamagePermyriadVsChilledEnemies];
    const uint Greater = Stat.OldDoNotUseLifeLeechPctVsFrozenEnemies, Lesser = Stat.OldDoNotUseLifeLeechPermyriadVsShockedEnemies;

    /// <summary>A place for Greater Seals takes Mythic ones, too, and both count towards the same limit.</summary>
    internal static bool Fits(Kind kind, Kind place) => kind == place || (kind, place) == (Kind.Mythic, Kind.Greater);

    /// <summary>How many of the same one must work before it gives anything; more of it do not fit on the page.</summary>
    internal static int SetOf(Kind kind) => kind == Kind.Mythic ? 3 : 2;

    internal static Kind KindOf(Item item) => (Kind)(Array.IndexOf(Hashes, item.TypeHash) + 1);

    internal static IEnumerable<IDisposable> Register(string owner, IModuleLifetime lifetime)
    {
        foreach (var (row, hash) in SealRows.Bases.Zip(Hashes))
            yield return ItemCatalog.RegisterOverlay(owner, new ItemCatalog.BaseType(Row: -1, row.Id, row.Name, hash, Width: 1, Height: 1, row.VisualHash, Components,
                MaxCharges: 0, SealRows.Class, Stance: 0xFF, DropLevel: 1)
            {
                Tags = new HashSet<string> { "default", row.Tag }, ModDomain = SealRows.Domain, ClassRow = SealRows.ClassRow, Unmodifiable = row.Unmodifiable,
            }, new ItemCatalog.BaseTypeOverlayOptions(VisualIdentityId: row.Visual));
        foreach (var affix in SealRows.Affixes)
            yield return ModCatalog.RegisterOverlay(owner, new ModCatalog.Mod(Row: -1, affix.Id, affix.Hash, affix.Name, SealRows.Domain, affix.Generation, affix.Level,
                [.. affix.Stats.Select(s => new ModCatalog.ModStat(Stat.Of(s.Stat), s.Min, s.Max))])
            {
                Families = [affix.Family], // our own tag first, so that no other item can roll it
                SpawnWeights = affix.Weight == 0 ? [("default", 0)] : [(SealRows.Bases[0].Tag, affix.Weight), ("default", 0)],
            });
        yield return ItemRolls.UseJewelAffixCaps(lifetime, SealRows.Class);
        yield return Unique(owner, SealRows.GateName, SealRows.Bases[1].Id, SealRows.Gate);
        yield return Unique(owner, SealRows.CodicilName, SealRows.Bases[2].Id, SealRows.Slots);
        yield return Unique(owner, SealRows.CrownName, SealRows.Bases[3].Id, SealRows.Crown);
    }

    static IDisposable Unique(string owner, string name, string baseId, string mod) => UniqueCatalog.RegisterOverlay(owner,
        new UniqueCatalog.Definition(name, baseId, [mod], ItemLevel: 83, EncounterOnly: true) { NameWordHash = ItemCatalog.ComputeHash32(name) }, 0);

    internal static Item? MakeLesser(Player player) => Game.ItemsFor(player).ById(SealRows.Bases[0].Id) is { } type
        ? ItemCatalog.Create(type) with { ItemLevel = 83 } : null;

    internal static Item? MakeGate(Player player) => Make(player, SealRows.GateName);

    internal static Item? MakeCrown(Player player) => Make(player, SealRows.CrownName);

    /// <summary>An unidentified Codicil: 1 to 5 slots (35, 30, 20, 11 and 4%), each a Greater one with a chance of 25%.</summary>
    internal static Item? MakeCodicil(Player player, Random random)
    {
        if (Make(player, SealRows.CodicilName) is not { } made || Game.ItemsFor(player).Mods.ById(SealRows.Slots) is not { } mod) return null;
        int roll = random.Next(100), slots = roll < 35 ? 1 : roll < 65 ? 2 : roll < 85 ? 3 : roll < 96 ? 4 : 5, greater = 0;
        for (int i = 0; i < slots; i++) if (random.Next(4) == 0) greater++;
        return made with { Identified = false, Mods = [mod.With(ModSection.Explicit, [greater, slots - greater], random)] };
    }

    static Item? Make(Player player, string name) => Game.UniquesFor(player) is { } uniques && uniques.Find(name) is { } unique ? uniques.Create(unique, Random.Shared) : null;

    /// <summary>The slots a Codicil adds, first the Greater ones.</summary>
    internal static (int Greater, int Lesser) SlotsOf(Item codicil, ModCatalog mods)
    {
        var sums = ItemModStats.Sum([codicil], mods);
        return (sums.GetValueOrDefault(Greater), sums.GetValueOrDefault(Lesser));
    }

    /// <summary>What the working Seals give: every Lesser one, a Twin Oath once when two of it work, and a Mythic Seal once when three do.</summary>
    internal static Dictionary<uint, int> Bonuses(IReadOnlyList<Item> working, ModCatalog mods)
    {
        Item[] whole = [.. working.Where(i => KindOf(i) is Kind.Greater or Kind.Mythic).GroupBy(NameOf).Where(g => g.Count() >= SetOf(KindOf(g.First()))).Select(g => g.First())];
        var sums = ItemModStats.Sum([.. working.Where(i => KindOf(i) == Kind.Lesser), .. whole], mods);
        foreach (uint text in TextStats) sums.Remove(text);
        // Headhunter's own stat. LocalExile asks only whether the character has it, and always steals for 60 seconds.
        if (whole.Any(i => KindOf(i) == Kind.Mythic)) sums[StolenMods.SourceStat] = 60_000;
        return sums;
    }

    /// <summary>The two lines of an item's title, as the game writes them; the second is empty where the game has one line.</summary>
    internal static (string Name, string Type) Title(Item item, ModCatalog mods)
    {
        string type = SealRows.Bases[(int)KindOf(item) - 1].Name;
        if (!item.Identified) return (type, "");
        if (item.Rarity == ItemRarity.Unique) return (KindOf(item) switch { Kind.Codicil => SealRows.CodicilName, Kind.Mythic => SealRows.CrownName, _ => SealRows.GateName }, type);
        if (item.Rarity == ItemRarity.Magic)
        {
            string Part(int generation) => AffixesOf(item, mods).FirstOrDefault(a => a.Affix.Generation == generation).Affix?.Name ?? "";
            return ($"{Part(1)} {type} {Part(2)}".Trim(), "");
        }
        string words = string.Join(' ', item.NameWords.Select(key => Program.Rolls?.Words.FirstOrDefault(w => w.Key == key)?.Text).Where(t => t is not null));
        return words.Length > 0 ? (words, type) : (type, "");
    }

    /// <summary>What the item does, in the game's words.</summary>
    internal static string[] Lines(Item item, ModCatalog mods)
    {
        if (!item.Identified) return [];
        if (KindOf(item) == Kind.Greater) return ["While two of this Seal are on your Pact Page:", "Immune to Elemental Ailments", "-20% to Chaos Resistance"];
        if (KindOf(item) == Kind.Mythic) return ["While three of this Seal are on your Pact Page:", "When you Kill a Rare monster, you gain its Modifiers for 60 seconds"];
        if (KindOf(item) == Kind.Lesser) return [.. AffixesOf(item, mods).Select(a => a.Affix.Text.Replace("{0}", a.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)))];
        var (greater, lesser) = SlotsOf(item, mods);
        string Slot(int count, string kind) => $"Adds {count} {kind} Seal Slot{(count == 1 ? "" : "s")}";
        return [.. new[] { greater > 0 ? Slot(greater, "Greater") : "", lesser > 0 ? Slot(lesser, "Lesser") : "" }.Where(l => l.Length > 0)];
    }

    static IEnumerable<(SealRows.Affix Affix, int Value)> AffixesOf(Item item, ModCatalog mods) =>
        from mod in item.Mods
        let affix = Array.Find(SealRows.Affixes, a => a.Id == mods.ByHash(mod.Hash)?.Id)
        where affix is not null && mod.Values.Count > 0
        orderby affix.Generation
        select (affix, mod.Values[0]);

    internal static uint NameOf(Item unique) => unique.NameWords.Count > 0 ? unique.NameWords[0] : 0;
}
