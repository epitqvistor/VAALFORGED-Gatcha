// Made by tools/make_seals.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.PetShopTest;

internal static class SealRows
{
    internal sealed record Base(string Id, string Name, string Visual, ushort VisualHash, string Tag, bool Unmodifiable);
    /// <summary>GenerationType 1 is a prefix, 2 a suffix, 3 a unique's own.</summary>
    internal sealed record Affix(string Id, ushort Hash, string Name, int Generation, int Level, int Family, int Weight, string Text, (string Stat, int Min, int Max)[] Stats);

    internal const string Class = "DONOTUSE1", Gate = "PetShopTestSealSunkenGate_4", Slots = "PetShopTestSealCodicilSlots_2", Crown = "PetShopTestSealStolenCrown";
    internal const string GateName = "Twin Oath: The Sunken Gate", CodicilName = "Unwritten Clause", CrownName = "Triune Oath: The Stolen Crown";
    internal const int ClassRow = 62, Domain = 37;

    /// <summary>The Lesser Drake Seal, the Greater Tortoise Seal, the Codicil, the Mythic Seal.</summary>
    internal static readonly Base[] Bases =
    [
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/LesserDrakeSeal", "Lesser Drake Seal", "PetShopTestLesserDrakeSeal_2", 51887, "pact_seal_lesser_drake", false),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/GreaterTortoiseSeal", "Greater Tortoise Seal", "PetShopTestGreaterTortoiseSeal_2", 42913, "pact_seal_greater_tortoise", false),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/Codicil", "Codicil", "PetShopTestCodicil", 2733, "pact_seal_codicil", true),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/MythicSeal", "Mythic Seal", "PetShopTestMythicSeal", 8776, "pact_seal_mythic", false),
    ];

    internal static readonly Affix[] Affixes =
    [
        new("PetShopTestSealChaosDamage1", 3700, "Tainted", 1, 1, 1120, 1000, "{0}% increased Chaos Damage", [("chaos_damage_+%", 4, 5)]),
        new("PetShopTestSealChaosDamage2_2", 50379, "Blighting", 1, 50, 1120, 600, "{0}% increased Chaos Damage", [("chaos_damage_+%", 6, 7)]),
        new("PetShopTestSealChaosDamage3", 27430, "Abyssal", 1, 75, 1120, 300, "{0}% increased Chaos Damage", [("chaos_damage_+%", 8, 10)]),
        new("PetShopTestSealChaosDamageOverTime1_4", 14795, "Festering", 1, 1, 2609, 1000, "{0}% increased Chaos Damage over Time", [("chaos_damage_over_time_+%", 5, 6)]),
        new("PetShopTestSealChaosDamageOverTime2_3", 18346, "Rotting", 1, 50, 2609, 600, "{0}% increased Chaos Damage over Time", [("chaos_damage_over_time_+%", 7, 8)]),
        new("PetShopTestSealChaosDamageOverTime3", 7965, "Withering", 1, 75, 2609, 300, "{0}% increased Chaos Damage over Time", [("chaos_damage_over_time_+%", 9, 11)]),
        new("PetShopTestSealLife1_6", 16365, "Hale", 1, 1, 63, 1000, "{0}% increased maximum Life", [("maximum_life_+%", 2, 2)]),
        new("PetShopTestSealLife2_3", 33790, "Vital", 1, 50, 63, 600, "{0}% increased maximum Life", [("maximum_life_+%", 3, 3)]),
        new("PetShopTestSealLife3_4", 14611, "Vivid", 1, 75, 63, 300, "{0}% increased maximum Life", [("maximum_life_+%", 4, 5)]),
        new("PetShopTestSealChaosResistance1_2", 18174, "of the Lost", 2, 1, 75, 1000, "+{0}% to Chaos Resistance", [("base_chaos_damage_resistance_%", 2, 2)]),
        new("PetShopTestSealChaosResistance2", 3622, "of Banishment", 2, 50, 75, 600, "+{0}% to Chaos Resistance", [("base_chaos_damage_resistance_%", 3, 4)]),
        new("PetShopTestSealChaosResistance3_2", 49418, "of Exile", 2, 75, 75, 300, "+{0}% to Chaos Resistance", [("base_chaos_damage_resistance_%", 5, 7)]),
        new("PetShopTestSealEffectDuration1", 39655, "of Lingering", 2, 1, 513, 1000, "{0}% increased Skill Effect Duration", [("skill_effect_duration_+%", 2, 2)]),
        new("PetShopTestSealEffectDuration2_4", 61245, "of Endurance", 2, 50, 513, 600, "{0}% increased Skill Effect Duration", [("skill_effect_duration_+%", 3, 4)]),
        new("PetShopTestSealEffectDuration3_7", 16862, "of the Long Vow", 2, 75, 513, 300, "{0}% increased Skill Effect Duration", [("skill_effect_duration_+%", 5, 7)]),
        new("PetShopTestSealPoison1", 35306, "of Venom", 2, 1, 435, 1000, "{0}% chance to Poison on Hit", [("base_chance_to_poison_on_hit_%", 2, 2)]),
        new("PetShopTestSealPoison2_2", 35039, "of the Viper", 2, 50, 435, 600, "{0}% chance to Poison on Hit", [("base_chance_to_poison_on_hit_%", 3, 3)]),
        new("PetShopTestSealPoison3_2", 51498, "of the Black Tongue", 2, 75, 435, 300, "{0}% chance to Poison on Hit", [("base_chance_to_poison_on_hit_%", 4, 5)]),
        new("PetShopTestSealSunkenGate_4", 62166, "", 3, 1, 6733, 0, "", [("old_do_not_use_mana_leech_%_vs_shocked_enemies", 1, 1), ("immune_to_elemental_ailments", 1, 1), ("base_chaos_damage_resistance_%", -20, -20)]),
        new("PetShopTestSealCodicilSlots_2", 38983, "", 3, 1, 6733, 0, "", [("old_do_not_use_life_leech_%_vs_frozen_enemies", 0, 5), ("old_do_not_use_life_leech_permyriad_vs_shocked_enemies", 0, 5)]),
        new("PetShopTestSealStolenCrown", 65187, "", 3, 1, 6733, 0, "", [("old_do_not_use_life_leech_from_attack_damage_permyriad_vs_chilled_enemies", 1, 1)]),
    ];
}
