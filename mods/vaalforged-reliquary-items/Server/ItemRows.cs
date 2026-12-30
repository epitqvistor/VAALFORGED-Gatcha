// Made by tools/reliquary-items/make_items.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.ReliquaryItems;

internal static class ItemRows
{
    internal sealed record Line(string Id, ushort Hash, int Level, int Family, (string Stat, int Min, int Max)[] Stats);
    /// <summary>A Face as a buff: its row's Id in BuffDefinitions and the stats it gives. Those of belts made before 0.4.0 have no build.</summary>
    internal sealed record Face(string Key, string Name, string Buff, string Rarity, int Weight, string Build, string Text, (string Stat, int Value)[] Stats);

    internal const string Name = "Girdle of the Eight Faces", Base = "Metadata/Items/Belts/Mods/vaalforged-reliquary-items/EightFacesBelt", BaseName = "Heavy Belt", Class = "Belt", Visual = "ReliquaryItemsEightFaces";
    internal const string Implicit = "StrengthImplicitBelt1", Every = "old_do_not_use_minion_life_leech_from_any_damage_permyriad", Length = "old_do_not_use_base_life_leech_from_physical_damage_permyriad";
    /// <summary>The stats that say which Faces a belt has, counted from 1, and their modifiers.</summary>
    internal static readonly string[] Slots = ["old_do_not_use_base_life_leech_from_cold_damage_permyriad", "old_do_not_use_base_life_leech_from_lightning_damage_permyriad", "old_do_not_use_base_mana_leech_from_lightning_damage_permyriad", "old_do_not_use_local_unique_flask_life_leech_from_chaos_damage_permyriad_while_healing", "old_do_not_use_base_life_leech_from_elemental_damage_permyriad", "old_do_not_use_life_leech_permyriad_on_crit"];
    internal const int FaceCount = 66, MostFaces = 3, OldFaces = 30;
    /// <summary>The monster whose death awakens a Face.</summary>
    internal const string Keeper = "Metadata/Monsters/Mods/vaalforged-reliquary-boss/HollowBearer";
    internal const int ClassRow = 21;
    internal const ushort VisualHash = 24458;

    /// <summary>A fragment of the Cube: a stackable item like a splinter.</summary>
    internal sealed record Fragment(string Id, string Name, string Visual, ushort VisualHash);
    internal const string FragmentClass = "StackableCurrency";
    internal const int FragmentClassRow = 30, FragmentDomain = 43, FragmentStack = 10;
    /// <summary>Upper left, upper right, lower left, lower right.</summary>
    internal static readonly Fragment[] Fragments =
    [
        new("Metadata/Items/Currency/Mods/vaalforged-reliquary-items/FragmentUpperLeft", "Upper Left Reliquary Fragment", "ReliquaryItemsFragmentUpperLeft_2", 38346),
        new("Metadata/Items/Currency/Mods/vaalforged-reliquary-items/FragmentUpperRight", "Upper Right Reliquary Fragment", "ReliquaryItemsFragmentUpperRight_2", 60475),
        new("Metadata/Items/Currency/Mods/vaalforged-reliquary-items/FragmentLowerLeft", "Lower Left Reliquary Fragment", "ReliquaryItemsFragmentLowerLeft", 49677),
        new("Metadata/Items/Currency/Mods/vaalforged-reliquary-items/FragmentLowerRight", "Lower Right Reliquary Fragment", "ReliquaryItemsFragmentLowerRight", 1637),
    ];

    internal static readonly Line[] Lines =
    [
        new("ReliquaryItemsEightFacesLife", 63359, 1, 0, [("base_maximum_life", 40, 120)]),
        new("ReliquaryItemsEightFacesResistances_2", 58513, 1, 43, [("base_resist_all_elements_%", 1, 30)]),
        new("ReliquaryItemsEightFacesTurning_2", 36086, 80, 0, [("old_do_not_use_minion_life_leech_from_any_damage_permyriad", 16000, 16000), ("old_do_not_use_base_life_leech_from_physical_damage_permyriad", 8001, 8001)]),
        new("ReliquaryItemsEightFacesSlot1_7", 24159, 1, 0, [("old_do_not_use_base_life_leech_from_cold_damage_permyriad", 1, 66)]),
        new("ReliquaryItemsEightFacesSlot2", 9050, 1, 0, [("old_do_not_use_base_life_leech_from_lightning_damage_permyriad", 1, 66)]),
        new("ReliquaryItemsEightFacesSlot3_3", 13663, 1, 0, [("old_do_not_use_base_mana_leech_from_lightning_damage_permyriad", 1, 66)]),
        new("ReliquaryItemsEightFacesSlot4", 29749, 1, 0, [("old_do_not_use_local_unique_flask_life_leech_from_chaos_damage_permyriad_while_healing", 1, 66)]),
        new("ReliquaryItemsEightFacesSlot5_5", 22839, 1, 0, [("old_do_not_use_base_life_leech_from_elemental_damage_permyriad", 1, 66)]),
        new("ReliquaryItemsEightFacesSlot6", 4552, 1, 0, [("old_do_not_use_life_leech_permyriad_on_crit", 1, 66)]),
    ];

    /// <summary>All Faces a belt can have.</summary>
    internal static readonly Face[] Faces =
    [
        new("Malice", "Face of Malice", "reliquary_items_malice", "Faint", 700, "", "40% increased Damage", [("damage_+%", 40)]),
        new("Fervour", "Face of Fervour", "reliquary_items_fervour", "Faint", 700, "", "15% increased Attack and Cast Speed", [("attack_and_cast_speed_+%", 15)]),
        new("Road", "Face of the Road", "reliquary_items_road", "Faint", 700, "", "20% increased Movement Speed", [("base_movement_velocity_+%", 20)]),
        new("Iron", "Face of Iron", "reliquary_items_iron", "Faint", 700, "", "10% additional Physical Damage Reduction", [("base_additional_physical_damage_reduction_%", 10)]),
        new("Fortune", "Face of Fortune", "reliquary_items_fortune", "Faint", 700, "", "30% increased Rarity of Items found", [("base_item_found_rarity_+%", 30)]),
        new("Needles", "Face of Needles", "reliquary_items_needles", "Faint", 700, "", "60% increased Critical Strike Chance", [("critical_strike_chance_+%", 60)]),
        new("Cruelty", "Face of Cruelty", "reliquary_items_cruelty", "Faint", 700, "", "+30% to Critical Strike Multiplier", [("base_critical_strike_multiplier_+", 30)]),
        new("Reach", "Face of Reach", "reliquary_items_reach", "Faint", 700, "", "20% increased Area of Effect", [("base_skill_area_of_effect_+%", 20)]),
        new("Resolve", "Face of Resolve", "reliquary_items_resolve", "Faint", 700, "", "You cannot be Stunned", [("base_cannot_be_stunned", 1)]),
        new("Hours", "Face of Hours", "reliquary_items_hours", "Faint", 700, "", "25% increased Cooldown Recovery Rate", [("base_cooldown_speed_+%", 25)]),
        new("Wanderer", "The Wanderer", "reliquary_items_wanderer", "Faint", 700, "", "Your next Hit deals 1% more Damage for each step you took, up to 100%", []),
        new("Avarice", "Avarice", "reliquary_items_avarice", "Faint", 700, "", "10% increased Rarity of Items found for each Kill, up to 300%. Lost when you are Hit", []),
        new("Slaughter", "Face of Slaughter", "reliquary_items_slaughter", "Bright", 235, "", "15% chance to deal Triple Damage", [("base_chance_to_deal_triple_damage_%", 15)]),
        new("Haste", "Face of Haste", "reliquary_items_haste", "Bright", 235, "", "30% increased Action Speed", [("action_speed_-%", -30)]),
        new("Blood", "Face of Blood", "reliquary_items_blood", "Bright", 235, "", "Regenerate 10% of Life per second", [("life_regeneration_rate_per_minute_%", 600)]),
        new("Thirst", "Face of Thirst", "reliquary_items_thirst", "Bright", 235, "", "2% of Damage Leeched as Life", [("life_leech_from_any_damage_permyriad", 200)]),
        new("Scythe", "The Scythe", "reliquary_items_scythe", "Bright", 235, "", "Your Hits Kill Enemies that are left below 10% Life", [("kill_enemy_on_hit_if_under_10%_life", 1)]),
        new("Unmaking", "Face of Unmaking", "reliquary_items_unmaking", "Bright", 235, "", "Damage Penetrates 20% Elemental Resistances", [("base_reduce_enemy_fire_resistance_%", 20), ("base_reduce_enemy_cold_resistance_%", 20), ("base_reduce_enemy_lightning_resistance_%", 20)]),
        new("Grudge", "The Grudge", "reliquary_items_grudge", "Bright", 235, "", "Your Hits deal 120% more Damage to the Enemy that Hit you last, and 20% less to others", []),
        new("Hourglass", "The Hourglass", "reliquary_items_hourglass", "Bright", 235, "", "3% more Damage for each Kill, up to 60%. Each Kill also holds all your Faces for 1 second longer, up to 20 seconds", []),
        new("Pendulum", "The Pendulum", "reliquary_items_pendulum", "Bright", 235, "", "Each second swings between 80% more Damage and 50% less Damage taken", []),
        new("Ruin", "Face of Ruin", "reliquary_items_ruin", "Radiant", 56, "", "60% more Damage", [("weapon_tree_damage_+%_final_in_main_hand", 60)]),
        new("Stone", "Face of Stone", "reliquary_items_stone", "Radiant", 56, "", "40% less Damage taken", [("damage_taken_+%_final", -40)]),
        new("Embers", "Face of Embers", "reliquary_items_embers", "Radiant", 56, "", "Enemies you Kill Explode, dealing 20% of their Life as Physical Damage", [("enemies_explode_for_%_life_as_physical_damage", 20)]),
        new("Die", "The Die", "reliquary_items_die", "Radiant", 56, "", "Each Hit rolls a die: a one deals no Damage, a six deals six times the Damage", []),
        new("Debt", "The Debt", "reliquary_items_debt", "Radiant", 56, "", "Hits of Monsters deal no Damage to you. When it turns away you lose half of that as Life, but never your last. Each Kill forgives a tenth", []),
        new("Twin", "The Twin", "reliquary_items_twin", "Radiant", 56, "", "Every second Hit deals 150% more Damage", []),
        new("Echo", "The Echo", "reliquary_items_echo", "Hollow", 9, "", "Remembers the Damage you deal with Hits. When it turns away, your next Hit repeats 30% of it, up to ten times that Hit", []),
        new("Breath", "The Last Breath", "reliquary_items_breath", "Hollow", 9, "", "A Monster's Hit that would Kill you restores all your Life instead. Once each minute", []),
        new("Annihilation", "Face of Annihilation", "reliquary_items_annihilation", "Hollow", 9, "", "Your Hits are always Critical Strikes and deal Double Damage", [("always_crit", 1), ("chance_to_deal_double_damage_%", 100)]),
        new("Incantation", "Face of Incantation", "reliquary_items_incantation", "Faint", 700, "Caster", "25% increased Cast Speed", [("base_cast_speed_+%", 25)]),
        new("Current", "Face of the Current", "reliquary_items_current", "Bright", 235, "Caster", "Increases to Cast Speed also apply to Projectile Speed at 50% of their value", []),
        new("Omens", "Face of Omens", "reliquary_items_omens", "Radiant", 56, "Caster", "Damage with your Spells is Lucky", []),
        new("Quiver", "Face of the Empty Quiver", "reliquary_items_quiver", "Hollow", 9, "Caster", "Additional Arrows also apply as additional Projectiles to your Spells", []),
        new("Lance", "Face of the Lance", "reliquary_items_lance", "Faint", 700, "Bow", "Arrows Pierce all Targets", [("base_arrows_always_pierce", 1)]),
        new("Volley", "Face of the Volley", "reliquary_items_volley", "Bright", 235, "Bow", "Bow Attacks fire an additional Arrow", [("number_of_additional_arrows", 1)]),
        new("Return", "Face of the Return", "reliquary_items_return", "Radiant", 56, "Bow", "Projectiles Return to you", [("projectiles_return", 1)]),
        new("Spellbow", "Face of the Spellbow", "reliquary_items_spellbow", "Hollow", 9, "Bow", "Increases to Spell Damage also apply to your Bow Attacks", []),
        new("Warhorn", "Face of the Warhorn", "reliquary_items_warhorn", "Faint", 700, "Slam", "40% increased Warcry Speed", [("warcry_speed_+%", 40)]),
        new("Exertion", "Face of Exertion", "reliquary_items_exertion", "Bright", 235, "Slam", "Exerted Attacks deal 60% increased Damage", [("empowered_attack_damage_+%", 60)]),
        new("Quake", "Face of the Quake", "reliquary_items_quake", "Radiant", 56, "Slam", "Slam Skills have 50% increased Area of Effect", []),
        new("Meteor", "Face of the Meteor", "reliquary_items_meteor", "Hollow", 9, "Slam", "Leap Slam Triggers your Main Hand Slam Skill on landing, with a 0.2 second Cooldown", []),
        new("Longarm", "Face of the Long Arm", "reliquary_items_longarm", "Faint", 700, "Strike", "+1 metre to Melee Strike Range", [("melee_range_+", 10)]),
        new("Ripple", "Face of the Ripple", "reliquary_items_ripple", "Bright", 235, "Strike", "Strike Skills deal Splash Damage to surrounding Targets", [("melee_splash", 1)]),
        new("Rage", "Face of Rage", "reliquary_items_rage", "Radiant", 56, "Strike", "Gain 3 Rage on Melee Hit", [("gain_x_rage_on_melee_hit", 3)]),
        new("Phantoms", "Face of Phantoms", "reliquary_items_phantoms", "Hollow", 9, "Strike", "Additional Arrows also count as additional Strike Targets. Increases to Projectile Speed also apply to Strike targeting range", []),
        new("Talent", "Face of Talent", "reliquary_items_talent", "Faint", 700, "Attributes", "1% increased Damage per 20 of your highest Attribute", []),
        new("Discipline", "Face of Discipline", "reliquary_items_discipline", "Bright", 235, "Attributes", "1% increased Attack and Cast Speed per 100 of your highest Attribute", []),
        new("Precision", "Face of Precision", "reliquary_items_precision", "Radiant", 56, "Attributes", "1% increased Critical Strike Chance per 10 of your highest Attribute", []),
        new("Balance", "Face of Balance", "reliquary_items_balance", "Hollow", 9, "Attributes", "Your two lower Attributes are at least half of your highest Attribute", []),
        new("Wellspring", "Face of the Wellspring", "reliquary_items_wellspring", "Faint", 700, "Pools", "Regenerate 3% of Life, Mana and Energy Shield per second", [("life_regeneration_rate_per_minute_%", 180), ("mana_regeneration_rate_per_minute_%", 180), ("base_energy_shield_regeneration_rate_per_minute_%", 180)]),
        new("Abundance", "Face of Abundance", "reliquary_items_abundance", "Bright", 235, "Pools", "1% increased Damage per 100 of the highest of your maximum Life, Mana and Energy Shield", []),
        new("Bulwark", "Face of the Bulwark", "reliquary_items_bulwark", "Radiant", 56, "Pools", "Damage taken from Hits is reduced by 2% of the highest of your maximum Life, Mana and Energy Shield", []),
        new("Mindforce", "Face of Mindforce", "reliquary_items_mindforce", "Hollow", 9, "Pools", "Increases to maximum Mana also apply to Damage at 30% of their value", [("additive_mana_modifiers_apply_to_damage_at_30%_value", 1)]),
        new("Rot", "Face of Rot", "reliquary_items_rot", "Faint", 700, "Ailments", "+20% to Damage over Time Multiplier", [("dot_multiplier_+", 20)]),
        new("Fever", "Face of Fever", "reliquary_items_fever", "Bright", 235, "Ailments", "Damaging Ailments you inflict deal Damage 30% faster", [("damaging_ailments_deal_damage_+%_faster", 30)]),
        new("Plague", "Face of the Plague", "reliquary_items_plague", "Radiant", 56, "Ailments", "+60% to Damage over Time Multiplier", [("dot_multiplier_+", 60)]),
        new("Contagion", "Face of Contagion", "reliquary_items_contagion", "Hollow", 9, "Ailments", "Enemies you Kill spread their Damaging Ailments to nearby Enemies", [("unique_spread_poison_to_nearby_enemies_on_kill", 1), ("ignite_X_nearby_enemies_for_4_s_on_killing_ignited_enemy", 1)]),
        new("Herd", "Face of the Herd", "reliquary_items_herd", "Faint", 700, "Minions", "Minions have 40% increased maximum Life", [("minion_maximum_life_+%", 40)]),
        new("Frenzy", "Face of Frenzy", "reliquary_items_frenzy", "Bright", 235, "Minions", "Minions have 25% increased Attack and Cast Speed", [("minion_attack_and_cast_speed_+%", 25)]),
        new("Legion", "Face of the Legion", "reliquary_items_legion", "Radiant", 56, "Minions", "Minions deal 80% increased Damage", [("minion_damage_+%", 80)]),
        new("Kinship", "Face of Kinship", "reliquary_items_kinship", "Hollow", 9, "Minions", "Increases to Minion Damage, Attack Speed and Cast Speed also affect you", [("minion_damage_increases_and_reductions_also_affects_you", 1), ("additive_modifiers_to_minion_attack_speed_also_affect_you", 1), ("additive_modifiers_to_minion_cast_speed_also_affect_you", 1)]),
        new("Tinker", "Face of the Tinker", "reliquary_items_tinker", "Faint", 700, "Devices", "30% increased Totem Placement, Trap and Mine Throwing Speed", [("summon_totem_cast_speed_+%", 30), ("trap_and_mine_throwing_speed_+%", 30)]),
        new("Blast", "Face of the Blast", "reliquary_items_blast", "Bright", 235, "Devices", "60% increased Totem, Trap and Mine Damage", [("totem_damage_+%", 60), ("trap_or_mine_damage_+%", 60)]),
        new("Workshop", "Face of the Workshop", "reliquary_items_workshop", "Radiant", 56, "Devices", "+1 to maximum number of Summoned Totems. Throw an additional Trap or Mine", [("number_of_additional_totems_allowed", 1), ("number_of_additional_traps_to_throw", 1), ("number_of_additional_mines_to_place", 1)]),
        new("Clockwork", "Face of Clockwork", "reliquary_items_clockwork", "Hollow", 9, "Devices", "Increases to Cast Speed also apply to Trap and Mine Throwing Speed", []),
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
    internal const int Incantation = 30;
    internal const int Current = 31;
    internal const int Omens = 32;
    internal const int Quiver = 33;
    internal const int Lance = 34;
    internal const int Volley = 35;
    internal const int Return = 36;
    internal const int Spellbow = 37;
    internal const int Warhorn = 38;
    internal const int Exertion = 39;
    internal const int Quake = 40;
    internal const int Meteor = 41;
    internal const int Longarm = 42;
    internal const int Ripple = 43;
    internal const int Rage = 44;
    internal const int Phantoms = 45;
    internal const int Talent = 46;
    internal const int Discipline = 47;
    internal const int Precision = 48;
    internal const int Balance = 49;
    internal const int Wellspring = 50;
    internal const int Abundance = 51;
    internal const int Bulwark = 52;
    internal const int Mindforce = 53;
    internal const int Rot = 54;
    internal const int Fever = 55;
    internal const int Plague = 56;
    internal const int Contagion = 57;
    internal const int Herd = 58;
    internal const int Frenzy = 59;
    internal const int Legion = 60;
    internal const int Kinship = 61;
    internal const int Tinker = 62;
    internal const int Blast = 63;
    internal const int Workshop = 64;
    internal const int Clockwork = 65;
}
