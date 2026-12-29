namespace Vaalytics.Mods.PetShopTest;

/// <summary>What the taken upgrades make of the mechanic. Without any it is the mechanic as it always was: <see cref="None"/>.</summary>
internal sealed record UpgradeRules
{
    // The map, by the tree of the player who opened it.
    internal double MapAdds { get; init; }
    internal double MapTimes { get; init; } = 1;
    /// <summary>What each map without the mechanic adds to the chance of the next.</summary>
    internal double GuestStep { get; init; }
    internal double Hollowed { get; init; } = 1;

    // The shards.
    internal double Shards { get; init; } = 1;
    internal int RareMore { get; init; }
    internal bool MagicAlways { get; init; }
    /// <summary>The part of the living Hollowed's shards that is given when the map is completed.</summary>
    internal double AtHand { get; init; }
    internal int Carried { get; init; } = 40;

    // The draws.
    internal int Cost { get; init; } = 8;
    internal double FreeDraw { get; init; }
    internal bool Seventh { get; init; }
    internal int FirstFree { get; init; }
    /// <summary>How many times as likely a draw stops on The Reliquary Wakes.</summary>
    internal double Stirring { get; init; } = 1;
    internal int Wakings { get; init; } = 1;
    internal double Skull { get; init; } = 1;
    internal double Omen { get; init; } = 1;

    // The rewards.
    /// <summary>All rewards are currency.</summary>
    internal bool OnlyCoin { get; init; }
    /// <summary>All rewards are divination cards; every draw deals them anew, rarer, and adds a Red Skull.</summary>
    internal bool OnlyCards { get; init; }
    /// <summary>How many times as likely a reward is a card, if there are other kinds too.</summary>
    internal double CardShare { get; init; } = 1;
    /// <summary>What is added to the rarity of the cards from the start, if there are only cards.</summary>
    internal double CardRarity { get; init; }
    internal double TwiceCurrency { get; init; }
    internal double TwiceScarab { get; init; }
    internal double TwiceUnique { get; init; }
    internal double TwiceCard { get; init; }
    /// <summary>The chance of cards to be as many as their full stack.</summary>
    internal double FullSet { get; init; }
    internal double CoinStack { get; init; } = 1;
    internal bool TwiceAll { get; init; }
    /// <summary>The part of the Reliquaries that is empty, and takes all shards.</summary>
    internal double Empty { get; init; }

    // The wagers.
    internal double WagerWin { get; init; } = .5;
    internal int Wagers { get; init; } = 2;

    internal static readonly UpgradeRules None = new();

    internal static UpgradeRules Of(IEnumerable<int> nodes)
    {
        var taken = nodes.GroupBy(i => Upgrades.All[i].Name).ToDictionary(g => g.Key, g => g.Count());
        if (taken.Count == 0) return None;
        int All(string name) => taken.GetValueOrDefault(name);
        bool Has(string name) => taken.ContainsKey(name);
        double If(string name, double value) => Has(name) ? value : 0;

        bool coin = Has("Nothing but Coin"), deck = Has("Dead Man's Hand"); double dealt = .15 * All("Dealt Cards") + If("A Thicker Deck", .40);
        double currency = .03 * All("Currency"), scarabs = .03 * All("Scarabs"), uniques = .03 * All("Unique Items"), cards = .03 * All("Divination Cards");
        double twiceCurrency = If("Counted Twice", .15), twiceScarab = If("Golden Shell", .15), twiceUnique = If("Fine Steel", .10), fullSet = If("The Missing Card", .08);
        return new()
        {
            MapAdds = (5 * All("Reliquary Chance") + (Has("A Foot in the Door") ? 20 : 0)) / 100.0, // all twelve: 75%, which with the usual 25% is every map
            MapTimes = Has("The Long Fast") ? .5 : 1,
            GuestStep = If("Patient Guest", .04),
            Hollowed = 1 + .03 * All("Hollowed") + If("They Gather", .10) + If("The Buried Host", .50),
            Shards = 1 + .03 * All("Hollow Shards") + If("The Buried Host", .50),
            RareMore = Has("Crowned in Ash") ? 2 : 0,
            MagicAlways = Has("Dragged in Chains"),
            AtHand = If("Come to Hand", .30),
            Carried = Has("Kept Warm") ? 60 : 40,
            Cost = (Has("Empty Promise") ? 10 : 8) / (Has("Unpaid Debt") ? 2 : 1) - (Has("Steady Hand") ? 1 : 0), // one fewer last, so that it is always one fewer
            FreeDraw = .02 * All("Free Draw"),
            Seventh = Has("The Seventh Draw"),
            FirstFree = Has("The Long Fast") ? 10 : 0,
            Stirring = (1 + .05 * All("Stirring")) * (Has("The Torn Veil") ? 2 : 1),
            Wakings = Has("It Stirs Again") ? 2 : 1,
            Skull = Math.Max(0, 1 - .08 * All("Red Skull")) * (Has("The Long Fast") ? 2 : 1),
            Omen = 1 + .10 * All("Hollow Omen") + If("Written in Smoke", .25),
            OnlyCoin = coin, // then what helps the other kinds makes the stacks of currency larger
            TwiceCurrency = currency + twiceCurrency + (coin ? twiceScarab + twiceUnique + (deck ? 0 : fullSet) : 0),
            TwiceScarab = coin ? 0 : scarabs + twiceScarab,
            TwiceUnique = coin ? 0 : uniques + twiceUnique,
            OnlyCards = deck, // then what helps the other kinds doubles cards, unless there is currency too, and what brings cards makes them rarer
            CardShare = coin || deck ? 1 : 1 + dealt,
            CardRarity = deck ? dealt : 0,
            TwiceCard = deck ? .40 + cards + (coin ? 0 : currency + scarabs + uniques + twiceCurrency + twiceScarab + twiceUnique) : coin ? 0 : cards,
            FullSet = coin && !deck ? 0 : fullSet,
            CoinStack = coin ? 1.5 * (1 + scarabs + uniques + (deck ? 0 : cards + dealt / 5)) : 1,
            TwiceAll = Has("Empty Promise"),
            Empty = If("Empty Promise", 1 / 3.0),
            WagerWin = .5 + .01 * All("Wager") + If("Loaded Bones", .04),
            Wagers = Has("One More Time") ? 3 : 2,
        };
    }

    /// <summary>The chance that a map has the mechanic, after so many without it.</summary>
    internal double ChanceOfMap(double basis, int missed) => Math.Clamp((basis + MapAdds + missed * GuestStep) * MapTimes, 0, 1);

    /// <summary>A whole number near this one, the next higher one as often as its fraction says, so that a small share is never lost.</summary>
    internal static int Round(double value, Random rng) => (int)value is var whole && value - whole > 1e-9 && rng.NextDouble() < value - whole ? whole + 1 : (int)value;
}
