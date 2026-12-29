using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>From settings.json: what an unopened Seal costs, and how often a rare one holds something else than a Lion Seal.</summary>
internal sealed record ShopSettings(double MagicPrice = 10, double RarePrice = 30, double MythicPrice = 5, double RefreshPrice = 2, double TwinOath = 0.12, double Codicil = 0.08);

/// <summary>
/// The Reliquary as a decoration of the hideout, and its trade: unopened Seals of three tiers for Chaos and Divine Orbs. The decoration is a row of
/// the game's own tables (tools/make_reliquary.py), so LocalExile's Hideout Editing places, keeps and moves it; here a click on it is answered.
/// Each Seal on the shelf is sold once; a full shelf costs Divine Orbs. What is sold is saved with the character. What is in a Seal is rolled when it is paid for. Nothing the client says is believed but which place it wants.
/// </summary>
internal sealed class SealShop(ShopSettings settings, Func<Player, string> keyOf, Func<Player, bool> here, Func<Player, ShopState, Task> tell, Func<Player, Task> shut, Action<string> log)
{
    /// <summary>MtxTypes.Id of the decoration.</summary>
    internal const string Decoration = "Metadata/Items/Hideout/Mods/vaalforged-pet-shop-test/HollowReliquary";
    internal static readonly uint DecorationHash = ItemCatalog.ComputeHash32(Decoration), Chaos = ItemCatalog.ComputeHash32("Metadata/Items/Currency/CurrencyRerollRare"),
        Divine = ItemCatalog.ComputeHash32("Metadata/Items/Currency/CurrencyModValues");
    /// <summary>From how far it is used, as the client walks up to it, and how far from it one may still buy, in cells.</summary>
    const int Near = 20, Reach = 60;
    /// <summary>The tier of each place on the shelf.</summary>
    internal static readonly int[] Shelf = [0, 0, 0, 0, 1, 1, 2];
    const string SaveKey = "seal-shop";

    readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new();
    /// <summary>Who talks with a Reliquary: in which area, and where it stands; without a place for /hollow shop.</summary>
    readonly ConcurrentDictionary<string, (InstanceState Where, (int X, int Y)? At)> _open = new();

    internal IEnumerable<IDisposable> Hooks(string owner)
    {
        yield return GameEvents.ObjectUse.Add(owner, UseAsync);
    }

    int[] Costs => [Price(settings.MagicPrice), Price(settings.RarePrice), Price(settings.MythicPrice)];

    int Fresh => Price(settings.RefreshPrice);

    static ISavedData Data(Player player) => Program.WorldOf(Program.PlayerOf(player)).CharacterData;

    /// <summary>The places that are out of stock, a bit for each.</summary>
    internal static int SoldTo(Player player) => int.TryParse(Data(player).Get(SaveKey), out int sold) ? sold & (1 << Shelf.Length) - 1 : 0;

    static void SaveSold(Player player, int sold)
    {
        if (!Data(player).Change(SaveKey, _ => sold.ToString(System.Globalization.CultureInfo.InvariantCulture))) throw new InvalidOperationException("the character's data was not saved");
    }

    static int Price(double set) => (int)Math.Clamp(Math.Round(set), 1, 5000);

    static (int Chaos, int Divine) Purse(Player player)
    {
        PlayerInventories items = Game.ItemsOf(player);
        AccountStash stash = Game.PersonalStashOf(player); // the one that IPlayerWorld.PayCurrency takes from
        int Has(uint orb) => (int)Math.Min(int.MaxValue, (long)items.Count(PlayerInventories.MainInventory, orb) + stash.CountOf(orb));
        return (Has(Chaos), Has(Divine));
    }

    ShopState State(Player player, int happened, int place = 0, SealItem? bought = null, string refused = "")
    {
        var (chaos, divine) = Purse(player);
        return new(happened, chaos, divine, Costs, Shelf, SoldTo(player), Fresh, place, bought, refused);
    }

    /// <summary>GameEvents.ObjectUse: true when it was the Reliquary of this hideout.</summary>
    async Task<bool> UseAsync(Player player, InstanceTransfer.UseSkillOnObject use, double at)
    {
        HideoutCatalog.Doodad? doodad;
        lock (player.HideoutDoodads) doodad = player.HideoutDoodads.GetValueOrDefault(use.TargetId);
        if (doodad is null || doodad.Hash != DecorationHash) return false;
        if (player.PlayerLife == 0) return true;
        if (!await Program.WorldOf(Program.PlayerOf(player)).WalkUpTo(doodad.X, doodad.Y, Near, at) || !here(player)) return true;
        await OpenAsync(player, (doodad.X, doodad.Y));
        return true;
    }

    internal Task OpenAsync(Player player, (int X, int Y)? at) => AloneAsync(player, async () =>
    {
        _open[keyOf(player)] = (player.Instance, at);
        await tell(player, State(player, 1));
    });

    /// <summary>Answers a <see cref="ShopAsk"/> or a <see cref="ShopBuy"/>.</summary>
    internal Task AnswerAsync(Player player, object wish) => AloneAsync(player, async () =>
    {
        if (!_open.TryGetValue(keyOf(player), out var open) || !ReferenceEquals(open.Where, player.Instance)) { await shut(player); return; }
        if (wish is ShopAsk) { await tell(player, State(player, 0)); return; }
        string refused = Refusal(player, open.At);
        SealItem? bought = null;
        int place = (wish as ShopBuy)?.Place ?? 0;
        try
        {
            if (refused.Length == 0) (bought, refused) = wish is ShopBuy ? await BuyAsync(player, place) : (null, await RefreshAsync(player));
        }
        catch (Exception ex)
        {
            log($"Seal shop: {ex}");
            refused = "That did not work. Nothing was taken.";
        }
        await tell(player, State(player, refused.Length > 0 ? 0 : bought is null ? 3 : 2, place, bought, refused));
    });

    /// <summary>Why the player may do nothing at the Reliquary they speak with, or an empty text; null when they speak with none.</summary>
    internal string? Barred(Player player) => _open.TryGetValue(keyOf(player), out var open) && ReferenceEquals(open.Where, player.Instance) ? Refusal(player, open.At) : null;

    static string Refusal(Player player, (int X, int Y)? at)
    {
        if (player.PlayerLife == 0) return "The dead cannot trade.";
        var (x, y) = player.Walk.Position(Game.AreaTime(player));
        return at is { } there && Math.Pow(x - there.X, 2) + Math.Pow(y - there.Y, 2) > Reach * Reach ? "The Reliquary is too far away." : "";
    }

    /// <summary>Pays for a full shelf. A second wish for one comes to nothing, as nothing is sold then.</summary>
    async Task<string> RefreshAsync(Player player)
    {
        if (SoldTo(player) == 0) return "Nothing is out of stock.";
        if (!await Program.WorldOf(Program.PlayerOf(player)).PayCurrency(Divine, Fresh, 0, () => { SaveSold(player, 0); return true; }, "Seal shop")) return "Not enough Divine Orbs.";
        log($"Seal shop: {keyOf(player).Split('|')[^1]} paid {Fresh} Divine Orbs for a full shelf.");
        return "";
    }

    async Task<(SealItem?, string)> BuyAsync(Player player, int place)
    {
        int tier = Shelf[place], sold = SoldTo(player);
        if ((sold & 1 << place) != 0) return (null, "This Seal is out of stock.");
        var (chaos, divine) = Purse(player);
        int cost = Costs[tier];
        uint orb = tier == 2 ? Divine : Chaos;
        if ((tier == 2 ? divine : chaos) < cost) return (null, tier == 2 ? "Not enough Divine Orbs." : "Not enough Chaos Orbs.");
        PlayerInventories items = Game.ItemsOf(player);
        const byte bag = PlayerInventories.MainInventory;
        if (items.FreeCell(bag, 1, 1, Game.ShapeOf) is null) return (null, "Your inventory is full.");
        if (Roll(player, tier, settings, Random.Shared) is not { } item) throw new InvalidOperationException($"no Seal of tier {tier} could be made");

        InventoryItem? added = null;
        bool paid = await Program.WorldOf(Program.PlayerOf(player)).PayCurrency(orb, cost, 0, () =>
        {
            if (items.FreeCell(bag, 1, 1, Game.ShapeOf) is not { } free) return false; // the payment is then undone, too
            added = items.Add(bag, free.X, free.Y, item);
            SaveSold(player, sold | 1 << place);
            return true;
        }, "Seal shop");
        if (!paid || added is null) return (null, tier == 2 ? "Not enough Divine Orbs." : "Not enough Chaos Orbs.");
        await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(bag), items.NextRevision(bag), [], [added]), "0x00bf Seal shop: 1 added");
        SealItem shown = SealBoard.Shown(added, -1, Game.ItemsFor(player).Mods);
        log($"Seal shop: {keyOf(player).Split('|')[^1]} paid {cost} {(tier == 2 ? "Divine" : "Chaos")} Orbs for {shown.Name}.");
        return (shown, "");
    }

    /// <summary>What lies in an unopened Seal. Tier 0 is a Drake Seal, tier 1 a Lion Seal, sometimes a Twin Oath or a Codicil, tier 2 one of the two Mythic Seals.</summary>
    internal static Item? Roll(Player player, int tier, ShopSettings settings, Random random)
    {
        if (tier == 2) return random.Next(2) == 0 ? SealItems.MakeCrown(player) : SealItems.MakeFlame(player);
        if (tier == 1)
        {
            double roll = random.NextDouble();
            if (roll < settings.TwinOath) return SealItems.MakeGate(player);
            if (roll < settings.TwinOath + settings.Codicil) return SealItems.MakeCodicil(player, random);
        }
        return tier == 1 ? SealItems.MakeLion(player, random) : SealItems.MakeDrake(player, random);
    }

    /// <summary>One thing at a time for a character, however many messages come. No error leaves: it would close the connection.</summary>
    async Task AloneAsync(Player player, Func<Task> work)
    {
        SemaphoreSlim gate = _gates.GetOrAdd(keyOf(player), _ => new(1, 1));
        await gate.WaitAsync();
        try { if (here(player)) await work(); }
        catch (Exception ex) { log($"Seal shop: {ex}"); }
        finally { gate.Release(); }
    }
}
