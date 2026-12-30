namespace Vaalytics.Mods.MapDevice;

/// <summary>
/// Something a way asks for. <paramref name="Items"/> are the game's own items, any one of which serves (some have a first one that comes with a quest, and another that
/// can be traded); without items it is a deed kept with the player's progress. <paramref name="Art"/> is its picture in the game's files.
/// </summary>
public sealed record Key(string Code, string Name, string Art, params string[] Items);

public enum Label { Under, Above, Beside }

/// <summary>
/// A fight behind a Threshold: its place on the page, and what it asks for. A guardian asks for nothing but a call, and one of its <paramref name="Areas"/> opens; a boss
/// asks for its keys (<paramref name="Cost"/>), and the server itself knows where they lead. <paramref name="Uber"/>: the key whose four pieces open the harder fight.
/// </summary>
public sealed record Way(string Code, string Name, string Art, int X, int Y, string[] Areas, string[] Cost, string Uber, string[] Gives, string Words, string How, Label Label = Label.Under)
{
    public bool Guards => Cost.Length == 0;
}

/// <summary>The corner of the game's Atlas that lies behind one of our lands. <paramref name="Slot"/>: its Voidstone's place in the Atlas. <paramref name="Call"/>: whom a call wakes; "" where
/// no calls are given. <paramref name="Lines"/>: which ways lead where; "stone" is the Voidstone.</summary>
public sealed record Threshold(string Of, string Words, string Stone, string StoneArt, int StoneX, int StoneY, string StoneHow, int Slot, string Call, Way[] Ways, (string From, string To)[] Lines);

/// <summary>A map of the Eighth Face, opened with a Nightmare Map. <paramref name="Land"/>: the land whose uber fights its keys open.</summary>
public sealed record Nightmare(string Area, string Name, string Sign, int X, int Y, string Bosses, int Land, params string[] Keys);

/// <summary>What the player holds for the Thresholds. <paramref name="Bag"/>: for each of <see cref="Thresholds.Keys"/>, how many. <paramref name="Calls"/> and <paramref name="Steps"/>: for each
/// land, calls ready and maps towards the next. <paramref name="Stones"/>: one bit for each land whose Voidstone is set. <paramref name="Eyes"/>: one bit for each of the watchers that knows the
/// player (1 The Maven, 2 The Eater of Worlds, 4 The Searing Exarch). <paramref name="Watched"/>: maps watched by the last two. <paramref name="Night"/>: one bit for each Nightmare Map completed.</summary>
public sealed record DeviceKeys(int[] Bag, int[] Calls, int[] Steps, int Stones, int Eyes, int[] Watched, int Night)
{
    public static readonly DeviceKeys None = new(new int[Thresholds.Keys.Length], new int[4], new int[4], 0, 0, new int[2], 0);
}

/// <summary>The four Thresholds and the Nightmare Maps. Both halves of the mod read the same.</summary>
public static class Thresholds
{
    /// <summary>Completed maps of Tier 16 in a land for one call; pieces of a key for an uber fight; splinters for The Maven; maps an invitation takes.</summary>
    public const int EveryCall = 3, CallTier = 16, Pieces = 4, Splinters = 10, Watches = 28, WatchTier = 9;
    public const string NightmareItem = "Metadata/Items/Maps/MapKeyNightmareBoss";

    const string Maps = "Maps/", Money = "Currency/", Of = "Metadata/Items/MapFragments/";
    static Key K(string code, string name, string art, params string[] items) => new(code, name, "Art/2DItems/" + art + ".dds", [.. items.Select(i => Of + i)]);
    static Key Uber(string code, string name, string art, string item) => K(code, name, Maps + "UberBossKey" + art, "CurrencyUberBossKey" + item);
    static Key Orb(string code, string name, string art, string folder, string item) => K(code, name, art, $"{folder}/Quest{item}", $"{folder}/Currency{item}");

    public static readonly Key[] Keys =
    [
        K("s1", "Fragment of the Phoenix", Maps + "AtlasMaps/FragmentPhoenix", "CurrencyShaperFragment1"), K("s2", "Fragment of the Minotaur", Maps + "AtlasMaps/FragmentMinotaur", "CurrencyShaperFragment2"),
        K("s3", "Fragment of the Chimera", Maps + "AtlasMaps/FragmentChimera", "CurrencyShaperFragment3"), K("s4", "Fragment of the Hydra", Maps + "AtlasMaps/FragmentHydra", "CurrencyShaperFragment4"),
        K("e1", "Fragment of Enslavement", Maps + "AtlasMapGuardianFire", "CurrencyElderFragment1"), K("e2", "Fragment of Eradication", Maps + "AtlasMapGuardianLightning", "CurrencyElderFragment2"),
        K("e3", "Fragment of Constriction", Maps + "AtlasMapGuardianHoly", "CurrencyElderFragment3"), K("e4", "Fragment of Purification", Maps + "AtlasMapGuardianChaos", "CurrencyElderFragment4"),
        K("u1", "Fragment of Terror", Maps + "UberElder01", "CurrencyUberElderFragment1"), K("u2", "Fragment of Emptiness", Maps + "UberElder02", "CurrencyUberElderFragment2"),
        K("u3", "Fragment of Shape", Maps + "UberElder03", "CurrencyUberElderFragment3"), K("u4", "Fragment of Knowledge", Maps + "UberElder04", "CurrencyUberElderFragment4"),
        K("c1", "Al-Hezmin's Crest", Maps + "HunterFragment", "CurrencySirusFragment1"), K("c2", "Baran's Crest", Maps + "CrusaderFragment", "CurrencySirusFragment2"),
        K("c3", "Drox's Crest", Maps + "WarlordFragment", "CurrencySirusFragment3"), K("c4", "Veritania's Crest", Maps + "RedeemerFragment", "CurrencySirusFragment4"),
        K("y1", "Altered Synthete slain", Maps + "SynthesisColdGuardianMap"), K("y2", "Augmented Synthete slain", Maps + "SynthesisFireGuardianMap"),
        K("y3", "Twisted Synthete slain", Maps + "SynthesisLightningGuardianMap"), K("y4", "Rewritten Synthete slain", Maps + "SynthesisGolemGuardianMap"),
        // Ten splinters are a Writ: the first item is worth ten, the second one.
        K("writ", "Crescent Splinter", Money + "Atlas/MavenKeyFragment", "CurrencyMavenKey", "CurrencyMavenKeyFragment"),
        Orb("hunger", "Writhing Invitation", Money + "TangleOrbRank0", "Primordial", "TangleKey"), Orb("eater", "Screaming Invitation", Money + "TangleOrbRank5", "Primordial", "TangleBossKey"),
        Orb("star", "Polaric Invitation", Money + "CleansingFireOrbRank0", "Primordial", "CleansingFireKey"), Orb("exarch", "Incandescent Invitation", Money + "CleansingFireOrbRank5", "Primordial", "CleansingFireBossKey"),
        Orb("fear", "Echo of Trauma", Maps + "AngerBossMemoryKey", "AtlasMemory", "FearKey"), Orb("dread", "Echo of Reverence", Maps + "BenevolenceBossMemoryKey", "AtlasMemory", "BenevolenceKey"),
        Orb("neglect", "Echo of Loneliness", Maps + "IgnoranceBossMemoryKey", "AtlasMemory", "IgnoranceKey"),
        Uber("umaven", "Reality Fragment", "Maven", "Maven"), Uber("usirus", "Awakening Fragment", "Sirus", "Sirus"), Uber("ushaper", "Cosmic Fragment", "Shaper", "Shaper"),
        Uber("uelder", "Decaying Fragment", "Elder", "UberElder"), Uber("ucortex", "Synthesising Fragment", "Cortex", "Cortex"), Uber("ueater", "Devouring Fragment", "EaterOfWorlds", "Eater"),
        Uber("uexarch", "Blazing Fragment", "SearingExarch", "Exarch"), Uber("ufear", "Traumatic Fragment", "IncarnationOfFear", "Anger"), Uber("udread", "Reverent Fragment", "IncarnationOfDread", "Benevolence"),
        Uber("uneglect", "Lonely Fragment", "IncarnationOfNeglect", "Ignorance"),
        new("night", "Nightmare Map", "Art/2DItems/Maps/Atlas2Maps/New/NightmareMapSymbol.dds", NightmareItem),
    ];

    public static int IndexOf(string code) => Array.FindIndex(Keys, k => k.Code == code);

    /// <summary>How many of a key a way asks for.</summary>
    public static int Need(string code, bool uber) => uber ? Pieces : code == "writ" ? Splinters : 1;

    static Way G(string code, string name, string art, int x, int y, string gives, string words, params string[] areas) => new(code, name, "Art/2DItems/Maps/" + art + ".dds", x, y, areas, [], "", [gives], words, "");
    static Way B(string code, string name, string art, int x, int y, string[] cost, string uber, string words, string how, Label label = Label.Under, params string[] gives) => new(code, name, "Art/2DItems/" + art + ".dds", x, y, [], cost, uber, gives, words, how, label);
    static string[] Elder(params string[] names) => [.. names.Select(n => "MapWorldsElder_" + n)];

    /// <summary>In the order of <see cref="Realm.Lands"/>.</summary>
    public static readonly Threshold[] All =
    [
        new("The Maven and the Awakener", "She keeps what she likes. He let everything go.", "Ceremonial Voidstone", Stone("Shaper"), 310, 560, "Slay The Maven", 0, "conqueror",
        [
            B("mav", "The Maven", "Currency/Atlas/MavenKey", 640, 430, ["writ"], "umaven", "She collects the strongest things you have killed, and wants to watch you kill them again.",
                "Splinters come from the fights that The Maven watches.", Label.Under, "writ"),
            B("sir", "Sirus, Awakener of Worlds", "Maps/SirusRealmMapKey", 1010, 560, ["c1", "c2", "c3", "c4"], "usirus", "There is a storm where his mind was.", "Each conqueror drops his crest.", Label.Above),
            G("c1", "Al-Hezmin, the Hunter", "HunterFragment", 790, 770, "c1", "He hunts for the quiet afterwards.", "AtlasExilesBoss3"), G("c2", "Baran, the Crusader", "CrusaderFragment", 950, 830, "c2", "He was sent to judge, and never stopped.", "AtlasExilesBoss1"),
            G("c3", "Drox, the Warlord", "WarlordFragment", 1110, 830, "c3", "His banners outlived his army.", "AtlasExilesBoss4"), G("c4", "Veritania, the Redeemer", "RedeemerFragment", 1270, 770, "c4", "She forgives nobody, least of all herself.", "AtlasExilesBoss2"),
        ], [("mav", "stone"), ("c1", "sir"), ("c2", "sir"), ("c3", "sir"), ("c4", "sir")]),
        new("The Shaper and The Elder", "One made a place out of nothing. The other wants it back.", "Decayed Voidstone", Stone("UberElder"), 115, 540, "Slay The Shaper and The Elder together", 1, "guardian",
        [
            B("sha", "The Shaper", "Maps/ShapersRealmMapKey", 560, 400, ["s1", "s2", "s3", "s4"], "ushaper", "He forgot the stars had names, and gave them his.", "Each of his four guardians drops one.", Label.Under, "u3", "u4"),
            B("eld", "The Elder", "Maps/EldersRealmMapKey", 560, 730, ["e1", "e2", "e3", "e4"], "", "It does not hate. It is only hungry, and very old.", "Each of its four guardians drops one.", Label.Above, "u1", "u2"),
            B("ue", "The Uber Elder", "Maps/EldersRealmMapKey", 320, 565, ["u1", "u2", "u3", "u4"], "uelder", "Both of them, in one room, and you between.", "The Shaper drops two of them, The Elder the other two."),
            G("s1", "Guardian of the Phoenix", "Atlas2Maps/New/Phoenix", 380, 225, "s1", "It has died here before.", "MapWorldsPhoenix"), G("s2", "Guardian of the Minotaur", "Atlas2Maps/New/Minotaur", 500, 185, "s2", "The maze was built to keep something out.", "MapWorldsMinotaur"),
            G("s3", "Guardian of the Chimera", "Atlas2Maps/New/Chimera", 620, 185, "s3", "Three throats and one breath.", "MapWorldsChimera"), G("s4", "Guardian of the Hydra", "Atlas2Maps/New/Hydra", 740, 225, "s4", "Count the heads twice.", "MapWorldsHydra"),
            G("e1", "The Enslaver", "AtlasMapGuardianFire", 380, 890, "e1", "It keeps the strong ones.", Elder("Desert", "Volcano", "Sulphur")), G("e2", "The Eradicator", "AtlasMapGuardianLightning", 500, 925, "e2", "It leaves nothing to bury.", Elder("Sceptre", "Tower", "Refinery")),
            G("e3", "The Constrictor", "AtlasMapGuardianHoly", 620, 925, "e3", "It is patient.", Elder("Reef", "River", "Garden")), G("e4", "The Purifier", "AtlasMapGuardianChaos", 740, 890, "e4", "It calls this mercy.", Elder("Reliquary", "Temple", "Elegant")),
            B("cor", "Venarius in the Cortex", "Maps/SynthesisUberCortex", 960, 560, ["y1", "y2", "y3", "y4"], "ucortex", "He is still looking for a memory that was never his.", "The way opens when all four Synthetes are slain.", Label.Beside),
            G("y1", "Altered Distant Memory", "SynthesisColdGuardianMap", 810, 350, "y1", "It remembers the cold.", "Synthesis_MapGuardian1"), G("y2", "Augmented Distant Memory", "SynthesisFireGuardianMap", 1110, 350, "y2", "It remembers the fire.", "Synthesis_MapGuardian2"),
            G("y3", "Twisted Distant Memory", "SynthesisLightningGuardianMap", 810, 770, "y3", "It remembers the storm.", "Synthesis_MapGuardian3"), G("y4", "Rewritten Distant Memory", "SynthesisGolemGuardianMap", 1110, 770, "y4", "It remembers you.", "Synthesis_MapGuardian4"),
        ], [("s1", "sha"), ("s2", "sha"), ("s3", "sha"), ("s4", "sha"), ("e1", "eld"), ("e2", "eld"), ("e3", "eld"), ("e4", "eld"), ("sha", "ue"), ("eld", "ue"), ("ue", "stone"), ("y1", "cor"), ("y2", "cor"), ("y3", "cor"), ("y4", "cor")]),
        new("The Originator's Memories", "What she could not carry, she left in the water.", "Originator Voidstone", Stone("Zana"), 690, 230, "Slay the Incarnation of Dread", 3, "memory",
        [
            B("dread", "Incarnation of Dread", "Maps/BenevolenceBossMemoryKey", 690, 440, ["dread"], "udread", "Moment of Reverence. Roses, and something wearing her smile.", "It drops in the Theatre of Lies.", Label.Beside),
            B("fear", "Incarnation of Fear", "Maps/AngerBossMemoryKey", 380, 600, ["fear"], "ufear", "Moment of Trauma. It has been waiting for the door to open again.", "It drops in the Chambers of Impurity.", Label.Above),
            B("neglect", "Incarnation of Neglect", "Maps/IgnoranceBossMemoryKey", 1000, 600, ["neglect"], "uneglect", "Moment of Loneliness. Nobody came, so it stopped being anybody.", "It drops in the Courtyard of Wasting.", Label.Above),
            G("m1", "Chambers of Impurity", "Atlas2Maps/New/ChambersofImpurity", 380, 850, "fear", "The Cardinal of Fear still holds his service.", "MapWorldsChambersOfImpurity"), G("m3", "Theatre of Lies", "Atlas2Maps/New/TheatreofLies", 690, 850, "dread", "The Deceitful God bows after every act.", "MapWorldsTheatreOfLies"),
            G("m2", "Courtyard of Wasting", "Atlas2Maps/New/CourtyardofWasting", 1000, 850, "neglect", "The Neglected Flame has burned down to a voice.", "MapWorldsCourtyardOfWasting"),
        ], [("dread", "stone"), ("m1", "fear"), ("m2", "neglect"), ("m3", "dread")]),
        new("The Searing Exarch and The Eater of Worlds", "Two that came from outside. The ash belongs to one, the hunger to the other.", "Eldritch Voidstone", Stone("CleansingFireTangled"), 690, 390, "Slay The Searing Exarch and The Eater of Worlds", 2, "",
        [
            B("exa", "The Searing Exarch", "Currency/CleansingFireOrbRank5", 380, 480, ["exarch"], "uexarch", "It is not cruel. Fire has no opinion of wood.", "It drops from every 28th map that The Searing Exarch watches.", Label.Above),
            B("sta", "The Black Star", "Currency/CleansingFireOrbRank0", 380, 760, ["star"], "", "It fell before there was anyone to see it.", "It drops from the 14th map that The Searing Exarch watches."),
            B("eat", "The Eater of Worlds", "Currency/TangleOrbRank5", 1000, 480, ["eater"], "ueater", "It has already eaten one world. It is not full.", "It drops from every 28th map that The Eater of Worlds watches.", Label.Above),
            B("hun", "The Infinite Hunger", "Currency/TangleOrbRank0", 1000, 760, ["hunger"], "", "The mouth came first. The rest grew around it.", "It drops from the 14th map that The Eater of Worlds watches."),
        ], [("exa", "stone"), ("eat", "stone"), ("sta", "exa"), ("hun", "eat")]),
    ];

    static string Stone(string name) => $"Art/2DItems/Currency/Strongholds/PrimordialWatchstone{name}.dds";

    public static readonly Nightmare[] Night =
    [
        new("MapWorldsAbomination", "Abomination", "UberMalformation", 195, 300, "Nightmare of Maligaro, Nightmare of Shavronne, Nightmare of Doedre", 0, "umaven", "usirus"),
        new("MapWorldsCitadel", "Citadel", "UberPrimordialBlocks", 1185, 300, "Nightmare of Uhtred", 1, "ushaper", "ucortex"),
        new("MapWorldsFortress", "Fortress", "UberSilo", 690, 800, "Nightmare of the Unbreakable", 1, "uelder", "ucortex"),
        new("MapWorldsSanctuary", "Sanctuary", "UberRelicChambers", 195, 670, "Nightmare of Lycia", 2, "uneglect", "ufear", "udread"),
        new("MapWorldsZiggurat", "Ziggurat", "UberMausoleum", 1185, 670, "Nightmare of Catarina", 3, "uexarch", "ueater"),
    ];

    /// <summary>The watchers, in the order of the server's own numbers for them, which begin at 1; and how they are named when they refuse.</summary>
    public static readonly string[] Watchers = ["The Maven", "The Eater", "The Exarch"], WatchersFull = ["The Maven", "The Eater of Worlds", "The Searing Exarch"];
}
