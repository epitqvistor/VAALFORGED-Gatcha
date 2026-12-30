namespace Vaalytics.Mods.MapDevice;

/// <summary>A map of a land: its area in the game, its name, its sign on the game's Atlas, and where it lies on the land's picture (1920 x 1080).</summary>
public sealed record Map(string Area, string Name, string Sign, int X, int Y);

/// <summary>One of the four lands: where its name stands on the picture of the world, its guardian, where the guardian's face hangs, and its twelve maps.</summary>
public sealed record Land(string Name, int X, int Y, string Guardian, int FaceX, int FaceY, string Words, Map[] Maps);

/// <summary>How deep the maps go: the tiers, what every map gets (item quantity, rarity, pack size, in per cent), and what is said about it.</summary>
public sealed record Face(string Name, int Low, int High, int Quantity, int Rarity, int Packs, string Words);

/// <summary>A card: rarity 0 Magic to 3 Mythic, how many maps it lasts, the Face that opens it, its painting (one of the game's own divination cards) and where its middle lies, in per cent. {a-b} in a line grows from that Face to the Seventh, {a} only with a card's increased effect.</summary>
public sealed record Card(string Key, string Name, int Rarity, int Uses, int Face, string Group, string Painting, int Middle, params string[] Lines)
{
    /// <summary>A number of this card on a Face: <paramref name="low"/> where the card opens, <paramref name="high"/> on the Seventh, and so many per cent more of it.</summary>
    public int Grown(int low, int high, int face, int effect = 0) => (int)Math.Floor(Math.Floor(low + (high - low) * Math.Min(1.0, Math.Max(0, face - Face) / (double)Math.Max(1, 6 - Face)) + .5) * (100 + effect) / 100 + .5);

    public string[] LinesOn(int face, int effect = 0) => [.. Lines.Select(line =>
    {
        int from = line.IndexOf('{'), to = line.IndexOf('}');
        if (from < 0 || to < from) return line;
        string[] ends = line[(from + 1)..to].Split('-');
        return line[..from] + Grown(int.Parse(ends[0]), int.Parse(ends[^1]), face, effect) + line[(to + 1)..];
    })];
}

/// <summary>The four lands, the eight Faces and the cards. Both halves of the mod read the same.</summary>
public static class Realm
{
    public const int PerLand = 12, Count = 48, Road = 48;
    /// <summary>The deck, the maps that earn a deal, the cards that lie on a land, and the chance that a deal brings a Mythic card.</summary>
    public const int DeckMost = 12, DeckLeast = 6, Every = 10, Dealt = 3;
    public const double MythicChance = .02;
    /// <summary>The last Face, and the one that has only Nightmare Maps.</summary>
    public const int LastFace = 7, Nightmares = 7;
    public const string RoadArea = "VaalforgedLinearMap", RoadName = "The Road of Seven Faces";

    public static int AreaLevel(int tier) => tier + 67;

    static Map M(string name, string sign, int x, int y, string? area = null) => new("MapWorlds" + (area ?? name.Replace(" ", "")), name, sign, x, y);

    public static readonly Land[] Lands =
    [
        new("The Gallow Weald", 545, 318, "The Sleeper", 1705, 640, "Old firs stand close here, and what hangs between them has not been wind for a long time.",
        [
            M("Forbidden Woods", "ForbiddenWoods", 250, 690), M("Marshes", "Marshes", 440, 570), M("Dark Forest", "DarkForest", 690, 420), M("Graveyard", "Graveyard", 660, 740),
            M("Lookout", "Lookout", 868, 262), M("Park", "Park", 1000, 520), M("Infested Valley", "Infestation", 1130, 340), M("Residence", "Residence", 1290, 560),
            M("Colosseum", "Colosseum", 1385, 262), M("Conservatory", "Baths", 1050, 790), M("Alleyways", "Alleyways", 1530, 462), M("Strand", "Strand", 1440, 790),
        ]),
        new("The Iron Reaches", 1412, 318, "The Starved One", 1690, 280, "Keeps without garrisons, bells without ringers. The snow keeps everything it is given.",
        [
            M("Frozen Cabins", "FrozenCabins", 190, 480), M("Cells", "Cells", 340, 660), M("Ramparts", "Ramparts", 520, 420), M("Foundry", "ThaumaturgyDungeon", 600, 760),
            M("Belfry", "Belfry", 690, 260), M("Relic Chambers", "Antiquary", 770, 560), M("Palace", "Palace", 960, 400), M("Haunted Mansion", "Chambers", 1010, 690),
            M("Vault", "Vault", 1190, 520), M("Flooded Mine", "Cavern", 1270, 780), M("Arsenal", "Arsenal", 1400, 430), M("Burial Chambers", "BurialChambers", 1500, 640),
        ]),
        new("The Drowned Reach", 452, 772, "The Drowning Man", 1705, 700, "The sea took the streets one at a time. Some of the people stayed at home.",
        [
            M("Dunes", "Dunes", 200, 420), M("Reef", "Reef", 300, 680), M("Port", "Quay", 480, 320), M("Shrine", "Shrine", 540, 560),
            M("Sunken City", "SunkenCity", 780, 460), M("Grotto", "Grotto", 650, 800), M("Tower", "Tower", 970, 270), M("Channel", "Channel", 960, 640),
            M("Cage", "Cage", 1170, 480), M("Coral Ruins", "CorpseTrench", 1200, 780), M("Arachnid Tomb", "Arachnid", 1370, 330), M("Iceberg", "Iceberg", 1440, 600),
        ]),
        new("The Cinder Marches", 1440, 830, "The Penitent", 1715, 690, "Ash falls the way rain once did. The chimneys still smoke, though nobody feeds them.",
        [
            M("Mesa", "Mesa", 190, 480), M("Excavation", "Excavation", 330, 690), M("Courthouse", "Courthouse", 540, 420), M("Cemetery", "Cemetery", 590, 660),
            M("Museum", "Museum", 770, 300), M("Laboratory", "Laboratory", 780, 810), M("Volcano", "Volcano", 940, 560), M("Crystal Ore", "CrystalOre", 1130, 720),
            M("Mausoleum", "Mausoleum", 1250, 470), M("Toxic Sewer", "Sewer", 1280, 832), M("Ivory Temple", "IvoryTemple", 1390, 300), M("Crater", "Tribunal", 1470, 560, "Tribunal"),
        ]),
    ];

    public static Map MapAt(int index) => Lands[index / PerLand].Maps[index % PerLand];

    public static readonly Face[] Faces =
    [
        new("The First Face", 1, 3, 0, 0, 0, "A man may wear another's face for a day. The Bearer has worn this one for longer than the lands have names."),
        new("The Second Face", 4, 6, 5, 0, 5, "The second one sang. It still moves its lips when the wind is right."),
        new("The Third Face", 7, 9, 10, 5, 8, "Nobody came to look for the third."),
        new("The Fourth Face", 10, 12, 20, 10, 12, "The fourth was taken while it slept, and has not been told."),
        new("The Fifth Face", 13, 14, 30, 18, 16, "The fifth one asked to be chosen."),
        new("The Sixth Face", 15, 16, 45, 28, 20, "The sixth belonged to the man who built the door."),
        new("The Seventh Face", 16, 16, 70, 45, 30, "The seventh is the last he could steal. The ground has started to give way under the weight of them."),
        new("The Eighth Face", 17, 17, 110, 70, 40, "There was a string for one face more. She kept hers."),
    ];

    public static readonly string[] Rarities = ["Magic", "Rare", "Unique", "Mythic"], Groups = ["Monsters", "Riches", "Guardians", "Leagues"];

    /// <summary>The deck a new player starts with. A card whose Face is not reached yet is passed over by the deal.</summary>
    public static readonly string[] FirstDeck = ["drop", "coins", "aby", "bre", "scarab", "leg", "del", "horned", "sbox2", "har", "poss", "rit2"];

    public static readonly Card[] Cards =
    [
        new("drop", "Thick Blood", 0, 4, 0, "Monsters", "BurningBlood", 50, "{10-24}% increased Pack Size", "Monsters have {10-15}% more Life"),
        new("hunt", "Marked Prey", 0, 4, 0, "Monsters", "EndlessNight", 54, "Area contains {2-6} additional packs with a Rare Monster"),
        new("exile", "Old Debts", 0, 4, 0, "Monsters", "LonelyWarrior", 46, "Area contains {1-3} additional Rogue Exiles"),
        new("beast", "What the Net Holds", 1, 4, 2, "Monsters", "ThePackLeader", 50, "Area contains {1-2} additional Red Beasts", "{10-30}% chance for Red Beasts to appear in pairs"),
        new("ess", "Kept in Glass", 1, 4, 3, "Monsters", "TheDamned", 53, "{10-25}% chance for Essences to be a tier higher", "Rare Monsters are trapped in Essences"),
        new("beyond", "Thin Ground", 2, 4, 4, "Monsters", "TheFiend", 53, "Rare Monsters open {1-2} Beyond Portals when slain"),
        new("crowd", "Worse Company", 2, 4, 6, "Monsters", "TheSummoner", 53, "Rare Monsters each have an additional Modifier", "{60}% increased Item Rarity"),
        new("coins", "Gilded Rot", 0, 4, 0, "Riches", "TheHoarder", 48, "{25-60}% increased Currency found"),
        new("div", "Read in Ash", 0, 4, 1, "Riches", "TheGambler", 66, "Area contains {2-5} additional Magic packs which drop Divination Cards"),
        new("sbox", "Locked for a Reason", 0, 4, 0, "Riches", "TheCache", 36, "Area contains {1-3} additional Strongboxes"),
        new("scarab", "Carrion Nest", 1, 4, 1, "Riches", "TheOffspring", 50, "{50-120}% increased Scarabs found"),
        new("fair", "The Jealous Hand", 1, 4, 5, "Riches", "Hubris", 52, "{20-30}% increased Item Quantity"),
        new("sbox2", "The Merchant's Regret", 2, 4, 4, "Riches", "TimeLostRelic", 46, "Area contains {1-2} additional Strongboxes", "Strongboxes are at least Rare and Corrupted"),
        new("uniq", "Places Without Names", 2, 2, 3, "Riches", "BuriedTreasure", 45, "Map Boss drops an additional Unique Map"),
        new("horned", "Two Crowns", 1, 2, 2, "Guardians", "TheMadKing", 50, "{40-80}% increased Quantity of Items dropped by the Map Boss"),
        new("poss", "The Ridden King", 2, 2, 4, "Guardians", "TheDemon", 50, "Map Boss is Possessed", "Map Boss drops {1-3} additional Currency Items"),
        new("aby", "Something Underneath", 0, 4, 0, "Leagues", "UndergroundForest", 38, "Area contains {1-3} additional Abysses"),
        new("rit", "Antlers and Wax", 0, 4, 1, "Leagues", "DesecratedVirtue", 50, "Area contains Ritual Altars", "{10-30}% increased Tribute"),
        new("bre", "Open Hand", 0, 4, 1, "Leagues", "TheWrath", 50, "Area contains a Breach", "{25-60}% chance for 2 additional Breaches"),
        new("har", "The Garden Remembers", 0, 4, 2, "Leagues", "TheForbiddenFruit", 62, "Area contains The Sacred Grove", "The Sacred Grove has an additional Plot"),
        new("leg", "Borrowed Time", 1, 4, 2, "Leagues", "LastStand", 62, "Area contains a Legion Encounter", "{20-50}% increased time before it ends"),
        new("exp", "Bones for Bread", 1, 4, 3, "Leagues", "TheSkeleton", 50, "Area contains an Expedition Encounter", "It holds {1-3} additional Remnants"),
        new("bli", "She Heard It Too", 1, 4, 3, "Leagues", "TheSiren", 50, "Area contains a Blight Encounter", "{20-60}% increased chance of Oils from Blight Chests"),
        new("del", "A Kinder Mirror", 1, 4, 3, "Leagues", "HouseOfMirrors", 74, "Area contains a Mirror of Delirium", "{20-50}% increased Simulacrum Splinters"),
        new("jun", "Names on a Blade", 1, 4, 4, "Leagues", "TheTraitor", 40, "Area contains Jun", "Betrayal rewards drop an additional time"),
        new("hei", "No Honest Harbour", 1, 2, 2, "Leagues", "AssassinsFavor", 62, "Area contains {1-3} additional Smuggler's Caches"),
        new("ult", "The Loud God", 2, 4, 5, "Leagues", "ThreeVoices", 52, "Area contains an Ultimatum Encounter", "The last trial leads to The Trialmaster"),
        new("rit2", "Wax Runs Red", 2, 4, 5, "Leagues", "DeathlyDesigns", 52, "Area contains Ritual Altars", "Favours can be rerolled {1-2} additional times"),
        new("har2", "Every Root Drinks", 2, 2, 5, "Leagues", "TheBitterBlossom", 48, "Area contains The Sacred Grove", "Harvest Monsters drop twice as much Lifeforce"),
        new("aby2", "The Long Way Down", 2, 4, 4, "Leagues", "TheFathomlessDepths", 50, "Area contains an additional Abyss", "Abysses lead to an Abyssal Depths"),
        new("all", "The Closed Hand Opens", 3, 1, 5, "The whole map", "EmperorsLuck", 50, "{200}% increased Item Quantity", "{200}% increased Item Rarity", "{60}% increased Pack Size"),
        new("king", "The King Twice", 3, 1, 4, "The whole map", "TheWatcher", 50, "Area contains two Map Bosses", "Map Bosses drop {5} additional Unique Items", "Map Bosses drop {10} additional Currency Items"),
        new("mirror", "Seen From Both Sides", 3, 1, 6, "The whole map", "TheDoppelganger", 50, "Area contains {15} additional packs with Mirrored Rare Monsters"),
        new("roads", "Every Road at Once", 3, 1, 6, "The whole map", "TheRoadToPower", 50, "Area contains a Breach, a Legion, Ritual Altars, The Sacred Grove, an Expedition and a Mirror of Delirium"),
        new("bre2", "A Field of Hands", 3, 1, 5, "One league", "TheBreach", 50, "Area contains 10 additional Breaches", "A Breachlord waits in the Breaches"),
        new("leg2", "The War That Never Ended", 3, 1, 5, "One league", "TheEternalWar", 50, "Area contains a Legion Encounter", "Splinters and Emblems are duplicated", "Monsters with rewards have 2 additional rewards"),
        new("del2", "Nobody Wakes", 3, 1, 5, "One league", "TheEncroachingDarkness", 50, "Area contains a Mirror of Delirium", "The Mirror holds a Delirium Boss", "Rewards have 3 additional types"),
        new("exile2", "Everyone They Sent", 3, 1, 4, "One league", "TheWolfsShadow", 55, "Area contains {10} additional Rogue Exiles", "Rogue Exiles come in pairs", "Items they drop are duplicated"),
        new("har3", "The First Garden", 3, 1, 5, "One league", "TheFlorasGift", 55, "Area contains The Sacred Grove", "It has {3} additional Plots, each with a Tier 4 Seed", "Harvest Monsters drop twice as much Lifeforce"),
        new("bli2", "Let Them All Come", 3, 1, 5, "One league", "TheCacophony", 50, "Area contains a Blight Encounter", "It has up to {5} additional Bosses", "Blight Chests drop their rewards 3 times"),
        new("box2", "The House Always Paid", 3, 1, 4, "One league", "TheValleyOfSteelBoxes", 50, "Area contains {12} additional Strongboxes", "They are at least Rare and Corrupted", "1000% increased chance for Unique ones"),
        new("harb", "They Speak at Last", 3, 1, 5, "One league", "JudgingVoices", 50, "Area contains {10} additional Harbingers", "Currency Shards from Harbingers are duplicated"),
        new("hei2", "The Whole Fleet", 3, 1, 4, "One league", "TheLeviathan", 50, "Area contains 6 additional Smuggler's Caches", "{300}% increased Blueprints found in them"),
    ];

    public static Card? CardOf(string? key) => string.IsNullOrEmpty(key) ? null : Array.Find(Cards, c => c.Key == key);
}
