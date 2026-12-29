namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// What the client half tells the server half: the pet of every slot, three drop slots and then three battle slots, as an index into the
/// window's list (-1: empty), and that pet's level (1 to 6) and allocated passives of its Pact Page path (0 to 10).
/// </summary>
public sealed record PetsWorn(int[] Slots, int[] Levels, int[] Points);

/// <summary>What the server half answers: the level of the pet whose Withering buff works now, 0 when none does.</summary>
public sealed record PetBuffs(int Withering);

/// <summary>What the client half asks on entering an area: the saved plans of this character. The answer is a <see cref="PetsPlans"/> and, when
/// the area itself is a trigger (a map, a Heist, the mine), a <see cref="PetsTrigger"/> after it.</summary>
public sealed record PetsAsk();

/// <summary>What the server half answers, and what the client half sends to be saved: the plan in use, every plan's name and three drop pets
/// (-1: empty), the plan of every <see cref="Trigger"/> (-1: none), and whether the game screen shows the plan.</summary>
public sealed record PetsPlans(int Active, string[] Names, int[][] Drops, int[] Auto, bool Display)
{
    /// <summary>A character without saved plans: the pets this test starts with in the first one.</summary>
    public static PetsPlans New() => new(0, [.. Enumerable.Range(1, Companions.Plans).Select(i => "Plan " + i)],
        [.. Enumerable.Range(0, Companions.Plans).Select(i => i == 0 ? new[] { 2, 3, 0 } : [-1, -1, -1])], [.. Enumerable.Repeat(-1, Companions.Triggers)], true);
}

/// <summary>The server half saw a trigger (its number in <see cref="Trigger"/>).</summary>
public sealed record PetsTrigger(int Kind);

/// <summary>The Hollow Reliquary: the character's Hollow Shards, how many a draw takes, whether the mechanic is in this area, whether the
/// Reliquary stands here, and what a slain monster just gave: how many shards, and that monster's object number (0: none).
/// <paramref name="Free"/> are the first draws of the Reliquary of this map that still cost nothing.</summary>
public sealed record HollowState(int Shards, int Cost, bool Shown, bool Waiting, int Gain, long From, int Free = 0)
{
    /// <summary>How many draws so many shards are enough for.</summary>
    public int Draws(int shards) => Free + shards / Cost;
}

/// <summary>The client half asks how its Reliquary stands. The answer to this and to a <see cref="CubeWish"/> is a <see cref="CubeState"/>.</summary>
public sealed record CubeAsk();

/// <summary>A button of the Reliquary's window: 1 draw, 2 wager, 3 claim. The turn is that of the state the player saw, so that nothing happens twice.
/// 4 is no button: the window is gone after a claim, so the rewards can fall. It has no answer, and its turn does not count.</summary>
public sealed record CubeWish(int Turn, int Kind);

/// <summary>A reward as the window shows it. The look is the colour of its name (z tier 0, u unique, d card, c currency, m magic, k Codicil, g Mythic Seal,
/// x the golden tile, s the Red Skull, o the Hollow Omen); the chance is that of one draw, or of one rare offering.</summary>
public sealed record CubeTile(string Name, string Kind, string Look, string Art, int Count, int Tier, double Chance, bool Rare);

/// <summary>How a Reliquary stands and what just happened: 0 nothing, 1 opened, 2 drawn, 3 wager won, 4 wager lost, 5 claimed, 6 all lost to the
/// Red Skull. The haul holds the newest 40 of <paramref name="HaulCount"/>. After a draw the light stops on the offer <paramref name="Hit"/> of the
/// state before; if that was the golden tile, eight rare ones follow, of which <paramref name="RareHit"/> was won.
/// If it was the Hollow Omen, all <paramref name="Gifts"/> were won, two or three; they are the newest of the haul.
/// Claimed rewards come <paramref name="Times"/> times: 1, or 2 or 3 when the Thornbound Bride stirred as the Reliquary was opened.
/// The <paramref name="Cost"/> is that of the next draw, 0 for a free one.</summary>
public sealed record CubeState(int Turn, int Event, int Shards, int Cost, int Wagers, CubeTile[] Offers, CubeTile[] Haul, int HaulCount, int Hit, CubeTile[] Rare, int RareHit, string Refused, int Times, CubeTile[] Gifts, int MostWagers = 2);

/// <summary>The window of the Reliquary closes: its player died, or there is no Reliquary here.</summary>
public sealed record CubeShut();

/// <summary>What the client half asks when it shows the Pact Page or a menu of it. The answer to this and to the next two is a <see cref="SealsState"/>.</summary>
public sealed record SealsAsk();

/// <summary>Puts the Seal with this item number from the inventory on a place of the page; one that lies there goes back to the inventory.</summary>
public sealed record SealPut(int Place, long Id);

public sealed record SealTake(int Place);

/// <summary>A Seal on the page, or in the inventory when <paramref name="Place"/> is -1. <paramref name="Kind"/>: 1 Lesser, 2 Greater, 3 Codicil, 4 Mythic (it goes where Greater ones go), 5 a Drake Seal (where Lesser ones go), 6 a Lion Seal, 7 the Threefold Flame, the second Mythic one (both where Greater ones go). <paramref name="Limit"/>: how many of its sort fit on the page, 0 where nothing is written on it.</summary>
public sealed record SealItem(long Id, int Place, int Kind, int Rarity, bool Known, int Level, string Name, string Base, string[] Lines, int Limit = 0);

/// <summary>All the character's Seals; whether they can be changed here; how many Greater and Lesser slots the Codicil of each battle slot adds;
/// and why the last wish was refused, if it was.</summary>
public sealed record SealsState(bool Free, SealItem[] Items, int[] Greater, int[] Lesser, string Refused)
{
    /// <summary>Places: 9 passives for each battle slot, then the three Codicil Slots, then 5 slots for each Codicil.</summary>
    public const int Passives = Companions.PathLength - 1, Codicils = Companions.BattleSlots * Passives, OwnSlots = Codicils + Companions.BattleSlots,
        SlotsEach = 5, Places = OwnSlots + Companions.BattleSlots * SlotsEach, MostLesser = 9, MostGreater = 4;

    /// <summary>Every third passive is a notable one.</summary>
    public static bool Notable(int passive) => passive % 3 == 2;
}

/// <summary>The Reliquary of the hideout: what it asks for its unopened Seals and what the character has, in the inventory and the stash.
/// <paramref name="Event"/>: 0 none, 1 it was used and speaks, 2 the Seal of <paramref name="Place"/> was bought and lies in the inventory: <paramref name="Bought"/>, 3 the shelf is full again.
/// Tiers: 0 magic and 1 rare for Chaos Orbs, 2 mythical for Divine Orbs. <paramref name="Shelf"/> has the tier of each place, and in <paramref name="Sold"/>
/// the bit of each place that is out of stock is set. <paramref name="Refresh"/>: what a full shelf costs, in Divine Orbs.</summary>
public sealed record ShopState(int Event, int Chaos, int Divine, int[] Costs, int[] Shelf, int Sold, int Refresh, int Place, SealItem? Bought, string Refused);

/// <summary>What the client half sends when an answer did not come. The answer to this and to the next one is a <see cref="ShopState"/>.</summary>
public sealed record ShopAsk();

public sealed record ShopBuy(int Place);

/// <summary>Pays for a full shelf.</summary>
public sealed record ShopRefresh();

/// <summary>The window of the Seals closes: there is no Reliquary to trade with.</summary>
public sealed record ShopShut();

/// <summary>What can switch the plan, in the order of the settings window.</summary>
public enum Trigger { Map, Ritual, Delirium, Ultimatum, Incursion, Harvest, Expedition, Essence, Strongbox, Breach, Abyss, Heist, Delve }

/// <summary>The pets that walk beside the character in this test, with the game's own small models of the same pets.</summary>
public static class Companions
{
    public const string Channel = "vaalforged-pet-shop-test";
    public const int Slots = 6, BattleSlots = 3, WitheringDrake = 12, BladeforgedLion = 13, BulwarkTortoise = 14, ThornboundBride = 15, MaxLevel = 6;
    /// <summary>The battle pets go into the battle slots, all others into the drop slots.</summary>
    public static bool IsBattle(int pet) => pet is WitheringDrake or BladeforgedLion or BulwarkTortoise;
    /// <summary>The passives of one pet's path, and the Pact Points: enough for the whole path of every battle slot.</summary>
    public const int PathLength = 10, PactPoints = PathLength * BattleSlots;

    public const int DropSlots = 3, Plans = 12, NameLength = 14, Triggers = 13;

    /// <summary>The object type of a pet of the window's list; null: this test has no walking model for it yet.</summary>
    public static string? TypeOf(int pet) => pet switch
    {
        0 => "Metadata/Pet/GraspingHands/BreachSpawner",       // Ossuary Widow
        2 => "Metadata/Pet/BabyVaalOversoul/BabyVaalOversoul", // Baby Vaal Oversoul
        3 => "Metadata/Pet/VoidLarge/VoidLarge",               // Madness Propagator
        WitheringDrake => "Metadata/Pet/Dragon/TwilightNightfallDragon", // a battle pet
        BladeforgedLion => "Metadata/Pet/DreadForgeLion/DreadForgeLionPet",  // a battle pet
        BulwarkTortoise => "Metadata/Pet/DesertTortoise/DesertTortoise",     // a battle pet
        ThornboundBride => "Metadata/Pet/GothicHorrorGhostChild/GothicHorrorGhostChild",
        _ => null,
    };
}

/// <summary>The upgrades of the character: all Hollow Shards that count for points, the rebirths, and the ids of the taken nodes (<see cref="Upgrades.All"/>).
/// <paramref name="Event"/>: 0 none, 1 the tree was applied, 2 reborn. <paramref name="Gathered"/> are all Hollow Shards ever, also those that rebirths have spent, and
/// <paramref name="Stones"/> the Voidstones in the Atlas; a rebirth asks for both.</summary>
public sealed record UpgradesState(int Event, int Total, int Reborn, string[] Taken, string Refused, int Gathered = 0, int Stones = 0);

/// <summary>What the client half asks when it shows the upgrades. The answer to this and to the next two is an <see cref="UpgradesState"/>, or a <see cref="ShopShut"/> without a Reliquary.</summary>
public sealed record UpgradesAsk();

/// <summary>The whole tree as it is wished.</summary>
public sealed record UpgradesTake(string[] Taken);

/// <summary>A rebirth, with the number of rebirths the player saw; for another one nothing happens.</summary>
public sealed record UpgradesRebirth(int Reborn);
