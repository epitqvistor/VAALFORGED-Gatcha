using Vaalytics.Mods.MapDevice;

/// <summary>What the cards and the Faces give a map: the game's own map stats, which the server's league code reads. The numbers belong to the lines in Realm.cs.</summary>
internal static class CardStats
{
    // What the ordinary scarab of a league gives, so that the league is there for certain.
    static readonly (uint, int, int)[] Breach = [(Stat.MapBreachRules, 1, 1), (Stat.MapContainsAdditionalUnstableBreaches, 1, 1)],
        Legion = [(Stat.MapLegionLeague, 1, 1), (Stat.MapLegionLeagueExtraSpawns, 1, 1), (Stat.MapExtraContentWeighting, 1, 1)],
        Harvest = [(Stat.MapHarvestLeague, 1, 1), (Stat.MapChanceForAreaPctToContainHarvest, 100, 100), (Stat.MapExtraContentWeighting, 1, 1)],
        Expedition = [(Stat.MapExpeditionLeague, 1, 1), (Stat.MapExpeditionEncounterAdditionalChancePct, 100, 100)],
        Blight = [(Stat.MapBlightLeague, 1, 1), (Stat.MapNumExtraBlights, 1, 1), (Stat.MapExtraContentWeighting, 1, 1)],
        Delirium = [(Stat.MapAfflictionLeague, 1, 1), (Stat.MapSpawnAfflictionMirror, 1, 1)],
        Betrayal = [(Stat.MapBetrayalLeague, 1, 1), (Stat.MapExtraContentWeighting, 1, 1)],
        Ultimatum = [(Stat.MapUltimatumLeague, 1, 1), (Stat.MapAreaContainsUltimatum, 1, 1)],
        Rituals = [(Stat.MapAreaContainsRituals, 1, 1)];

    /// <summary>For each card: the stat, its value where the card opens, its value on the Seventh Face.</summary>
    internal static readonly Dictionary<string, (uint Stat, int Low, int High)[]> Of = new()
    {
        ["drop"] = [(Stat.MapPackSizePlusPct, 10, 24), (Stat.MapMonstersLifePlusPct, 10, 15)],
        ["hunt"] = [(Stat.MapContainsXAdditionalRarePacks, 2, 6)],
        ["exile"] = [(Stat.MapSpawnExtraExiles, 1, 3)],
        ["beast"] = [(Stat.MapAdditionalRedBeasts, 1, 2), (Stat.MapRedBeastsSpawnedInPairsChancePct, 10, 30)],
        ["ess"] = [(Stat.MapEssencesAre1TierHigherChancePct, 10, 25), (Stat.MapRareMonstersTrappedInEssences, 1, 1)],
        ["beyond"] = [(Stat.MapRareMonstersSpawnXBeyondPortals, 1, 2)],
        ["crowd"] = [(Stat.MapRareMonsterNumAdditionalModifiers, 1, 1), (Stat.MapItemDropRarityPlusPct, 60, 60)],
        ["coins"] = [(Stat.MapCurrencyDropChancePlusPctFinalFromUberMod, 25, 60)],
        ["div"] = [(Stat.MapXMagicPacksDropCardsFromArea, 2, 5)],
        ["sbox"] = [(Stat.MapNumExtraStrongboxes, 1, 3)],
        ["scarab"] = [(Stat.MapScarabDropChancePlusPctFinalFromUberMod, 50, 120)],
        ["fair"] = [(Stat.MapItemDropQuantityPlusPct, 20, 30)],
        ["sbox2"] = [(Stat.MapNumExtraStrongboxes, 1, 2), (Stat.MapStrongboxesAtLeastRare, 1, 1), (Stat.MapStrongboxesAreCorrupted, 1, 1)],
        ["uniq"] = [(Stat.MapBossDropsXAdditionalUniqueMaps, 1, 1)],
        ["horned"] = [(Stat.MapBossDroppedItemQuantityPlusPct, 40, 80)],
        ["poss"] = [(Stat.MapBossIsPossessed, 1, 1), (Stat.MapBossDropsAdditionalCurrencyItems, 1, 3)],
        ["aby"] = [(Stat.MapNumExtraAbysses, 1, 3)],
        ["rit"] = [.. Rituals, (Stat.MapRitualTributePlusPct, 10, 30)],
        ["bre"] = [.. Breach, (Stat.MapBreachPctChanceFor2AdditionalBreach, 25, 60)],
        ["har"] = [.. Harvest, (Stat.MapHarvestNumAdditionalPlots, 1, 1)],
        ["leg"] = [.. Legion, (Stat.MapLegionDurationPlusPct, 20, 50)],
        ["exp"] = [.. Expedition, (Stat.MapExpeditionRelicsPlus, 1, 3)],
        ["bli"] = [.. Blight, (Stat.MapBlightEncounterOilRewardChancePlusPct, 20, 60)],
        ["del"] = [.. Delirium, (Stat.MapDeliriumSplinterAmountPlusPct, 20, 50)],
        ["jun"] = [.. Betrayal, (Stat.MapBetrayalItemRewardsDropXAdditionalTimes, 1, 1)],
        ["hei"] = [(Stat.MapSpawnXAdditionalHeistSmugglersCaches, 1, 3)],
        ["ult"] = [.. Ultimatum, (Stat.MapUltimatumLeadsToBoss, 1, 1)],
        ["rit2"] = [.. Rituals, (Stat.MapRitualAdditionalRewardRerolls, 1, 2)],
        ["har2"] = [.. Harvest, (Stat.MapHarvestDoubleLifeforceDropped, 1, 1)],
        ["aby2"] = [(Stat.MapNumExtraAbysses, 1, 1), (Stat.MapContainsAbyssDepths, 1, 1)],
        ["all"] = [(Stat.MapUnscaledItemDropQuantityPlusPct, 200, 200), (Stat.MapUnscaledItemDropRarityPlusPct, 200, 200), (Stat.MapUnscaledPackSizePlusPct, 60, 60)],
        ["king"] = [(Stat.MapSpawnTwoBosses, 1, 1), (Stat.MapBossChanceToDropAdditionalUniquePermillage, 5, 5), (Stat.MapBossDropsAdditionalCurrencyItems, 10, 10)],
        ["mirror"] = [(Stat.MapContainsXAdditionalPacksWithMirroredRareMonsters, 15, 15)],
        ["roads"] = [.. Breach, .. Legion, .. Rituals, .. Harvest, .. Expedition, .. Delirium],
        ["bre2"] = [.. Breach, (Stat.MapBreachPctChanceFor10AdditionalBreach, 100, 100), (Stat.MapBreachHasBoss, 1, 1)],
        ["leg2"] = [.. Legion, (Stat.MapLegionMonsterSplinterEmblemDropsDuplicated, 1, 1), (Stat.MapLegionMonstersWithRewardsHavePctChanceToGainTwoAdditionalRewards, 100, 100)],
        ["del2"] = [.. Delirium, (Stat.MapAfflictionContainsBosses, 1, 1), (Stat.MapDelirium3AdditionalRewardTypesChancePct, 100, 100)],
        ["exile2"] = [(Stat.MapSpawnExtraExiles, 10, 10), (Stat.MapRogueExilesAreDoubled, 1, 1), (Stat.MapRogueExilesDroppedItemsAreDuplicated, 1, 1)],
        ["har3"] = [.. Harvest, (Stat.MapHarvestNumAdditionalPlots, 3, 3), (Stat.MapHarvestPlotsPctChanceToSpawnTier4Seed, 100, 100), (Stat.MapHarvestDoubleLifeforceDropped, 1, 1)],
        ["bli2"] = [.. Blight, (Stat.MapBlightUpToXAdditionalBosses, 5, 5), (Stat.MapBlightChestsRepeatDropsCount, 2, 2)],
        ["box2"] = [(Stat.MapNumExtraStrongboxes, 12, 12), (Stat.MapStrongboxesAtLeastRare, 1, 1), (Stat.MapStrongboxesAreCorrupted, 1, 1), (Stat.MapStrongboxesChanceToBeUniquePlusPct, 1000, 1000)],
        ["harb"] = [(Stat.MapNumExtraHarbingers, 10, 10), (Stat.MapHarbingerCurrencyShardsDuplicateChance, 100, 100)],
        ["hei2"] = [(Stat.MapHeistSpawn6AdditionalSmugglersCachesChancePct, 100, 100), (Stat.MapSmugglersCacheBlueprintDropChancePlusPct, 300, 300)],
    };

    /// <summary>Numbers that a card's increased effect makes larger though they are the same on every Face; those left out are chances of a hundred and rules that are there or not.</summary>
    static bool Grows(int low, int high) => low != high || low is 3 or 5 or 10 or 12 or 15 or 60 or 200 or 300;

    /// <summary>What a card gives on a Face, each stat once.</summary>
    internal static IEnumerable<(uint Stat, int Value)> Given(Card card, int face, int effect = 0) => Of[card.Key].GroupBy(o => o.Stat).Select(g => (g.Key,
        // A league named twice is still there once.
        g.Key == Stat.MapExtraContentWeighting ? 1 : g.Sum(o => card.Grown(o.Low, o.High, face, Grows(o.Low, o.High) ? effect : 0))
            * (g.Key == Stat.MapBossChanceToDropAdditionalUniquePermillage ? 1000 : 1)));   // whole Unique Items

    /// <summary>The stats of a map opened on a Face, with the cards that work on it and how much stronger they are, and what else belongs to the opening itself. <paramref name="twice"/>: the Face counts double.</summary>
    internal static MapMods Mods(int face, IEnumerable<(Card Card, int Effect)>? cards = null, IEnumerable<KeyValuePair<uint, int>>? more = null, bool twice = false)
    {
        Dictionary<uint, int> stats = [];
        void Add(uint stat, int value) { if (value != 0) stats[stat] = stats.GetValueOrDefault(stat) + value; }
        Face worn = Realm.Faces[face];
        Add(Stat.MapUnscaledItemDropQuantityPlusPct, worn.Quantity * (twice ? 2 : 1));
        Add(Stat.MapUnscaledItemDropRarityPlusPct, worn.Rarity * (twice ? 2 : 1));
        Add(Stat.MapUnscaledPackSizePlusPct, worn.Packs * (twice ? 2 : 1));
        foreach (var (card, effect) in cards ?? []) foreach (var (stat, value) in Given(card, face, effect))
            if (stat == Stat.MapExtraContentWeighting) stats[stat] = 1; else Add(stat, value);
        foreach (var (stat, value) in more ?? []) Add(stat, value);
        return MapMods.None.WithFragmentStats(stats);
    }

    /// <summary>A map with modifiers of its own, opened on a Face.</summary>
    internal static MapMods On(MapMods own, int face, IEnumerable<KeyValuePair<uint, int>>? more = null, bool twice = false)
    {
        Dictionary<uint, int> stats = own.Fragments.ToDictionary();
        foreach (var (stat, value) in Mods(face, null, more, twice).Fragments) stats[stat] = stats.GetValueOrDefault(stat) + value;
        return own.WithFragmentStats(stats);
    }
}
