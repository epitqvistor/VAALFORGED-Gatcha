// Made by tools/make_seals.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.PetShopTest;

internal static class SealRows
{
    internal sealed record Base(string Id, string Name, string Visual, ushort VisualHash, string Tag, bool Unmodifiable);
    /// <summary>GenerationType 1 is a prefix, 2 a suffix, 3 a unique's own.</summary>
    internal sealed record Affix(string Id, ushort Hash, string Name, int Generation, int Level, int Family, int Weight, string Text, (string Stat, int Min, int Max)[] Stats);

    internal const string Class = "DONOTUSE1", Gate = "PetShopTestSealSunkenGate_4", Slots = "PetShopTestSealCodicilSlots_2", Crown = "PetShopTestSealStolenCrown", Flame = "PetShopTestSealThreefoldFlame_2";
    internal const string GateName = "Twin Oath: The Sunken Gate", CodicilName = "Unwritten Clause", CrownName = "Triune Oath: The Stolen Crown", FlameName = "Triune Oath: The Threefold Flame";
    internal const int ClassRow = 62, Domain = 37;
    /// <summary>The family of the modifiers that raise the most Charges, the one no longer made included.</summary>
    internal const int ChargeFamily = 138;

    /// <summary>The Lesser Drake Seal, the Greater Tortoise Seal, the Codicil, the Mythic Seal, and the found ones: the Drake Seal and the Lion Seal; then the second Mythic Seal.</summary>
    internal static readonly Base[] Bases =
    [
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/LesserDrakeSeal", "Lesser Drake Seal", "PetShopTestLesserDrakeSeal_2", 51887, "pact_seal_lesser_drake", false),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/GreaterTortoiseSeal", "Greater Tortoise Seal", "PetShopTestGreaterTortoiseSeal_2", 42913, "pact_seal_greater_tortoise", false),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/Codicil", "Codicil", "PetShopTestCodicil", 2733, "pact_seal_codicil", true),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/MythicSeal", "Mythic Seal", "PetShopTestMythicSeal", 8776, "pact_seal_mythic", false),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/DrakeSeal", "Drake Seal", "PetShopTestDrakeSeal", 39479, "pact_seal_drake", true),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/LionSeal", "Lion Seal", "PetShopTestLionSeal", 30834, "pact_seal_lion", true),
        new("Metadata/Items/Seals/Mods/vaalforged-pet-shop-test/FlameSeal", "Mythic Seal", "PetShopTestFlameSeal", 7439, "pact_seal_flame", false),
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
        new("PetShopTestSealMagicOnslaught_2", 27737, "of the Slaughter", 2, 1, 1711, 0, "{0}% chance to gain Onslaught for 4 seconds on Kill", [("chance_to_gain_onslaught_on_kill_for_4_seconds_%", 15, 20)]),
        new("PetShopTestSealMagicUnholyMight_2", 29061, "of the Profane", 2, 1, 1710, 0, "{0}% chance to gain Unholy Might for 3 seconds on Kill", [("chance_to_gain_unholy_might_on_kill_for_3_seconds_%", 10, 15)]),
        new("PetShopTestSealMagicPhasing", 48606, "of the Wraith", 2, 1, 2791, 0, "{0}% chance to gain Phasing for 4 seconds on Kill", [("phasing_for_4_seconds_on_kill_%", 20, 30)]),
        new("PetShopTestSealMagicElusive", 16830, "of Smoke", 2, 1, 3683, 0, "{0}% chance to gain Elusive on Critical Strike", [("gain_elusive_on_crit_%_chance", 10, 15)]),
        new("PetShopTestSealMagicArcaneSurge", 8077, "of the Surge", 2, 1, 3249, 0, "{0}% chance to Gain Arcane Surge on Hit with Spells", [("gain_arcane_surge_on_hit_%_chance", 10, 15)]),
        new("PetShopTestSealMagicDoubleDamage_4", 48005, "of the Heavy Hand", 2, 1, 3040, 0, "{0}% chance to deal Double Damage", [("chance_to_deal_double_damage_%", 4, 6)]),
        new("PetShopTestSealMagicImpale_6", 5195, "of the Spike", 2, 1, 3461, 0, "{0}% chance to Impale Enemies on Hit with Attacks", [("attacks_impale_on_hit_%_chance", 10, 15)]),
        new("PetShopTestSealMagicWithered", 5648, "of the Husk", 2, 1, 4217, 0, "{0}% chance to inflict Withered for 2 seconds on Hit", [("withered_on_hit_for_2_seconds_%_chance", 10, 15)]),
        new("PetShopTestSealMagicLifeOnKill_4", 38947, "of the Feast", 2, 1, 1712, 0, "Recover {0}% of Life on Kill", [("recover_%_maximum_life_on_kill", 1, 2)]),
        new("PetShopTestSealMagicManaOnKill", 39307, "of the Deep Well", 2, 1, 1713, 0, "Recover {0}% of Mana on Kill", [("recover_%_maximum_mana_on_kill", 1, 2)]),
        new("PetShopTestSealMagicRecoup", 49224, "of Mending", 2, 1, 3539, 0, "{0}% of Damage taken Recouped as Life", [("damage_taken_goes_to_life_over_4_seconds_%", 5, 8)]),
        new("PetShopTestSealMagicFlasks_4", 37748, "of the Flagon", 2, 1, 1139, 0, "Flasks gain a Charge every 3 seconds", [("flask_charges_recovered_per_3_seconds", 1, 1)]),
        new("PetShopTestSealRareExplosion", 52227, "Bursting", 1, 1, 681, 0, "Enemies you Kill Explode, dealing {0}% of their Life as Physical Damage", [("enemies_explode_for_%_life_as_physical_damage", 5, 5)]),
        new("PetShopTestSealRareAttackProjectile_4", 52762, "Volleying", 1, 1, 4523, 0, "Attacks fire an additional Projectile", [("attacks_number_of_additional_projectiles", 1, 1)]),
        new("PetShopTestSealRareSpellProjectile_3", 24487, "Scattering", 1, 1, 2158, 0, "Spells fire an additional Projectile", [("spells_number_of_additional_projectiles", 1, 1)]),
        new("PetShopTestSealRareChain", 61015, "Leaping", 1, 1, 1066, 0, "Skills Chain +{0} times", [("number_of_chains", 1, 1)]),
        new("PetShopTestSealRareCurse", 52663, "Cursing", 1, 1, 160, 0, "You can apply an additional Curse", [("number_of_additional_curses_allowed", 1, 1)]),
        new("PetShopTestSealRareCharges_2", 40500, "Brimming", 1, 1, 138, 0, "+{0} to Maximum Endurance Charges\n+{0} to Maximum Frenzy Charges\n+{0} to Maximum Power Charges", [("max_endurance_charges", 1, 1), ("max_frenzy_charges", 1, 1), ("max_power_charges", 1, 1)]),
        new("PetShopTestSealRareExtraChaos_2", 52536, "Corrupting", 1, 1, 2923, 0, "Gain {0}% of Non-Chaos Damage as extra Chaos Damage", [("non_chaos_damage_to_add_as_chaos_damage_%", 8, 12)]),
        new("PetShopTestSealRareLastingOnslaught_7", 64631, "Relentless", 1, 1, 3123, 0, "You have Onslaught while not on Low Mana", [("gain_onslaught_while_not_on_low_mana", 1, 1)]),
        new("PetShopTestSealRareTailwind", 25906, "Windborne", 1, 1, 3680, 0, "You have Tailwind if you have dealt a Critical Strike Recently", [("tailwind_if_have_crit_recently", 1, 1)]),
        new("PetShopTestSealRareActionSpeed_3", 513, "Unyielding", 1, 1, 2308, 0, "Action Speed cannot be modified to below Base Value", [("action_speed_cannot_be_reduced_below_base", 1, 1)]),
        new("PetShopTestSealRareEnduranceCharge_3", 26740, "Enduring", 1, 1, 138, 0, "+{0} to Maximum Endurance Charges", [("max_endurance_charges", 1, 1)]),
        new("PetShopTestSealRareFrenzyCharge_6", 20325, "Frenzied", 1, 1, 138, 0, "+{0} to Maximum Frenzy Charges", [("max_frenzy_charges", 1, 1)]),
        new("PetShopTestSealRarePowerCharge_4", 37179, "Potent", 1, 1, 138, 0, "+{0} to Maximum Power Charges", [("max_power_charges", 1, 1)]),
        new("PetShopTestSealThreefoldFlame_2", 55140, "", 3, 1, 6733, 0, "", [("old_do_not_use_mana_leech_from_physical_damage_with_claw_%", 1, 1)]),
    ];

    /// <summary>The modifiers of the Drake Seals, which have one, and of the Lion Seals, which have two of different families.</summary>
    internal static readonly string[] Magic = ["PetShopTestSealMagicOnslaught_2", "PetShopTestSealMagicUnholyMight_2", "PetShopTestSealMagicPhasing", "PetShopTestSealMagicElusive", "PetShopTestSealMagicArcaneSurge", "PetShopTestSealMagicDoubleDamage_4", "PetShopTestSealMagicImpale_6", "PetShopTestSealMagicWithered", "PetShopTestSealMagicLifeOnKill_4", "PetShopTestSealMagicManaOnKill", "PetShopTestSealMagicRecoup", "PetShopTestSealMagicFlasks_4"], Rare = ["PetShopTestSealRareExplosion", "PetShopTestSealRareAttackProjectile_4", "PetShopTestSealRareSpellProjectile_3", "PetShopTestSealRareChain", "PetShopTestSealRareCurse", "PetShopTestSealRareExtraChaos_2", "PetShopTestSealRareLastingOnslaught_7", "PetShopTestSealRareTailwind", "PetShopTestSealRareActionSpeed_3", "PetShopTestSealRareEnduranceCharge_3", "PetShopTestSealRareFrenzyCharge_6", "PetShopTestSealRarePowerCharge_4"];
}
