// Made by tools/reliquary-items/make_items.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.ReliquaryItems;

internal static class ItemRows
{
    internal sealed record Line(string Id, ushort Hash, int Level, int Family, (string Stat, int Min, int Max)[] Stats);
    /// <summary>A Face as a buff: its row's Id in BuffDefinitions and the stats it gives.</summary>
    internal sealed record Face(string Key, string Name, string Buff, string Rarity, int Weight, string Text, (string Stat, int Value)[] Stats);

    internal const string Name = "Girdle of the Eight Faces", Base = "Metadata/Items/Belts/Mods/vaalforged-reliquary-items/EightFacesBelt", BaseName = "Heavy Belt", Class = "Belt", Visual = "ReliquaryItemsEightFaces";
    internal const string Implicit = "StrengthImplicitBelt1", Every = "old_do_not_use_minion_life_leech_from_any_damage_permyriad", Length = "old_do_not_use_base_life_leech_from_physical_damage_permyriad";
    /// <summary>The stats that say which Faces a belt has, counted from 1, and their modifiers.</summary>
    internal static readonly string[] Slots = ["old_do_not_use_base_life_leech_from_cold_damage_permyriad", "old_do_not_use_base_life_leech_from_lightning_damage_permyriad", "old_do_not_use_base_mana_leech_from_lightning_damage_permyriad", "old_do_not_use_local_unique_flask_life_leech_from_chaos_damage_permyriad_while_healing", "old_do_not_use_base_life_leech_from_elemental_damage_permyriad", "old_do_not_use_life_leech_permyriad_on_crit"];
    internal const int FaceCount = 30, MostFaces = 3;
    internal const int ClassRow = 21;
    internal const ushort VisualHash = 24458;

    internal static readonly Line[] Lines =
    [
        new("ReliquaryItemsEightFacesLife", 63359, 1, 0, [("base_maximum_life", 80, 80)]),
        new("ReliquaryItemsEightFacesResistances_2", 58513, 1, 43, [("base_resist_all_elements_%", 30, 30)]),
        new("ReliquaryItemsEightFacesTurning_2", 36086, 80, 0, [("old_do_not_use_minion_life_leech_from_any_damage_permyriad", 16000, 16000), ("old_do_not_use_base_life_leech_from_physical_damage_permyriad", 8000, 8000)]),
        new("ReliquaryItemsEightFacesSlot1_7", 24159, 1, 0, [("old_do_not_use_base_life_leech_from_cold_damage_permyriad", 1, 30)]),
        new("ReliquaryItemsEightFacesSlot2", 9050, 1, 0, [("old_do_not_use_base_life_leech_from_lightning_damage_permyriad", 1, 30)]),
        new("ReliquaryItemsEightFacesSlot3_3", 13663, 1, 0, [("old_do_not_use_base_mana_leech_from_lightning_damage_permyriad", 1, 30)]),
        new("ReliquaryItemsEightFacesSlot4", 29749, 1, 0, [("old_do_not_use_local_unique_flask_life_leech_from_chaos_damage_permyriad_while_healing", 1, 30)]),
        new("ReliquaryItemsEightFacesSlot5_5", 22839, 1, 0, [("old_do_not_use_base_life_leech_from_elemental_damage_permyriad", 1, 30)]),
        new("ReliquaryItemsEightFacesSlot6", 4552, 1, 0, [("old_do_not_use_life_leech_permyriad_on_crit", 1, 30)]),
    ];

    /// <summary>All Faces a belt can have.</summary>
    internal static readonly Face[] Faces =
    [
        new("Malice", "Face of Malice", "reliquary_items_malice", "Faint", 100, "40% increased Damage", [("damage_+%", 40)]),
        new("Fervour", "Face of Fervour", "reliquary_items_fervour", "Faint", 100, "15% increased Attack and Cast Speed", [("attack_and_cast_speed_+%", 15)]),
        new("Road", "Face of the Road", "reliquary_items_road", "Faint", 100, "20% increased Movement Speed", [("base_movement_velocity_+%", 20)]),
        new("Iron", "Face of Iron", "reliquary_items_iron", "Faint", 100, "10% additional Physical Damage Reduction", [("base_additional_physical_damage_reduction_%", 10)]),
        new("Fortune", "Face of Fortune", "reliquary_items_fortune", "Faint", 100, "30% increased Rarity of Items found", [("base_item_found_rarity_+%", 30)]),
        new("Needles", "Face of Needles", "reliquary_items_needles", "Faint", 100, "60% increased Critical Strike Chance", [("critical_strike_chance_+%", 60)]),
        new("Cruelty", "Face of Cruelty", "reliquary_items_cruelty", "Faint", 100, "+30% to Critical Strike Multiplier", [("base_critical_strike_multiplier_+", 30)]),
        new("Reach", "Face of Reach", "reliquary_items_reach", "Faint", 100, "20% increased Area of Effect", [("base_skill_area_of_effect_+%", 20)]),
        new("Resolve", "Face of Resolve", "reliquary_items_resolve", "Faint", 100, "You cannot be Stunned", [("base_cannot_be_stunned", 1)]),
        new("Hours", "Face of Hours", "reliquary_items_hours", "Faint", 100, "25% increased Cooldown Recovery Rate", [("base_cooldown_speed_+%", 25)]),
        new("Wanderer", "The Wanderer", "reliquary_items_wanderer", "Faint", 100, "Your next Hit deals 1% more Damage for each step you took, up to 100%", []),
        new("Avarice", "Avarice", "reliquary_items_avarice", "Faint", 100, "10% increased Rarity of Items found for each Kill, up to 300%. Lost when you are Hit", []),
        new("Slaughter", "Face of Slaughter", "reliquary_items_slaughter", "Bright", 45, "15% chance to deal Triple Damage", [("base_chance_to_deal_triple_damage_%", 15)]),
        new("Haste", "Face of Haste", "reliquary_items_haste", "Bright", 45, "30% increased Action Speed", [("action_speed_-%", -30)]),
        new("Blood", "Face of Blood", "reliquary_items_blood", "Bright", 45, "Regenerate 10% of Life per second", [("life_regeneration_rate_per_minute_%", 600)]),
        new("Thirst", "Face of Thirst", "reliquary_items_thirst", "Bright", 45, "2% of Damage Leeched as Life", [("life_leech_from_any_damage_permyriad", 200)]),
        new("Scythe", "The Scythe", "reliquary_items_scythe", "Bright", 45, "Your Hits Kill Enemies that are left below 10% Life", [("kill_enemy_on_hit_if_under_10%_life", 1)]),
        new("Unmaking", "Face of Unmaking", "reliquary_items_unmaking", "Bright", 45, "Damage Penetrates 20% Elemental Resistances", [("base_reduce_enemy_fire_resistance_%", 20), ("base_reduce_enemy_cold_resistance_%", 20), ("base_reduce_enemy_lightning_resistance_%", 20)]),
        new("Grudge", "The Grudge", "reliquary_items_grudge", "Bright", 45, "Your Hits deal 120% more Damage to the Enemy that Hit you last, and 20% less to others", []),
        new("Hourglass", "The Hourglass", "reliquary_items_hourglass", "Bright", 45, "3% more Damage for each Kill, up to 60%. Each Kill also holds all your Faces for 1 second longer, up to 20 seconds", []),
        new("Pendulum", "The Pendulum", "reliquary_items_pendulum", "Bright", 45, "Each second swings between 80% more Damage and 50% less Damage taken", []),
        new("Ruin", "Face of Ruin", "reliquary_items_ruin", "Radiant", 16, "60% more Damage", [("weapon_tree_damage_+%_final_in_main_hand", 60)]),
        new("Stone", "Face of Stone", "reliquary_items_stone", "Radiant", 16, "40% less Damage taken", [("damage_taken_+%_final", -40)]),
        new("Embers", "Face of Embers", "reliquary_items_embers", "Radiant", 16, "Enemies you Kill Explode, dealing 20% of their Life as Physical Damage", [("enemies_explode_for_%_life_as_physical_damage", 20)]),
        new("Die", "The Die", "reliquary_items_die", "Radiant", 16, "Each Hit rolls a die: a one deals no Damage, a six deals six times the Damage", []),
        new("Debt", "The Debt", "reliquary_items_debt", "Radiant", 16, "Hits of Monsters deal no Damage to you. When it turns away you lose half of that as Life, but never your last. Each Kill forgives a tenth", []),
        new("Twin", "The Twin", "reliquary_items_twin", "Radiant", 16, "Every second Hit deals 150% more Damage", []),
        new("Echo", "The Echo", "reliquary_items_echo", "Hollow", 5, "Remembers the Damage you deal with Hits. When it turns away, your next Hit repeats 30% of it, up to ten times that Hit", []),
        new("Breath", "The Last Breath", "reliquary_items_breath", "Hollow", 5, "A Monster's Hit that would Kill you restores all your Life instead. Once each minute", []),
        new("Annihilation", "Face of Annihilation", "reliquary_items_annihilation", "Hollow", 5, "Your Hits are always Critical Strikes and deal Double Damage", [("always_crit", 1), ("chance_to_deal_double_damage_%", 100)]),
    ];
}

/// <summary>The Faces' numbers in ItemRows.Faces.</summary>
internal static class FaceId
{
    internal const int Malice = 0;
    internal const int Fervour = 1;
    internal const int Road = 2;
    internal const int Iron = 3;
    internal const int Fortune = 4;
    internal const int Needles = 5;
    internal const int Cruelty = 6;
    internal const int Reach = 7;
    internal const int Resolve = 8;
    internal const int Hours = 9;
    internal const int Wanderer = 10;
    internal const int Avarice = 11;
    internal const int Slaughter = 12;
    internal const int Haste = 13;
    internal const int Blood = 14;
    internal const int Thirst = 15;
    internal const int Scythe = 16;
    internal const int Unmaking = 17;
    internal const int Grudge = 18;
    internal const int Hourglass = 19;
    internal const int Pendulum = 20;
    internal const int Ruin = 21;
    internal const int Stone = 22;
    internal const int Embers = 23;
    internal const int Die = 24;
    internal const int Debt = 25;
    internal const int Twin = 26;
    internal const int Echo = 27;
    internal const int Breath = 28;
    internal const int Annihilation = 29;
}
