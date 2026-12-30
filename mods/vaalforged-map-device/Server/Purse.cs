using GameServer.Core.Protocol.Instance;
using System.Numerics;
using Vaalytics.Mods.MapDevice;

/// <summary>The game's own keys of the Thresholds: how many the player holds, in the inventory and the personal stash, and paying with them.</summary>
internal static class Purse
{
    static readonly uint[][] _types = [.. Thresholds.Keys.Select(k => k.Items.Select(ItemCatalog.ComputeHash32).ToArray())];

    static int Held(Player player, uint type) => Game.ItemsOf(player).Count(PlayerInventories.MainInventory, type) + Game.PersonalStashOf(player).CountOf(type);

    /// <summary>What one item of a key is worth: The Maven's Writ is ten splinters, everything else is one.</summary>
    static int Worth(int key, int item) => Thresholds.Keys[key].Code == "writ" && item == 0 ? Thresholds.Splinters : 1;

    static int Synthete(string code) => code[1] - '1';

    internal static int Count(Player player, Progress progress, int key) => _types[key].Length == 0 ? progress.Synthetes >> Synthete(Thresholds.Keys[key].Code) & 1
        : _types[key].Select((type, i) => Held(player, type) * Worth(key, i)).Sum();

    /// <summary>One bit for each land whose Voidstone is set in the Atlas.</summary>
    internal static int Stones(Player player)
    {
        int mask = MapBossFights.CachedVoidstoneMask(Game.PersonalStashOf(player), Game.ItemsFor(player));
        return Enumerable.Range(0, 4).Sum(land => (mask >> Thresholds.All[land].Slot & 1) << land);
    }

    /// <summary>What the game's own progress and the player's belongings say. The counts of the watchers are kept by the server's Atlas for the account.</summary>
    internal static DeviceKeys Keys(Player player, Progress progress)
    {
        ISavedData atlas = Program.WorldOf(player).AccountData;
        int Watched(string key) => int.TryParse(atlas.Get(key), out int n) ? Math.Clamp(n, 0, Thresholds.Watches) : 0;
        return new([.. Enumerable.Range(0, Thresholds.Keys.Length).Select(k => Count(player, progress, k))], [.. progress.Calls], [.. progress.CallSteps],
            Stones(player), Enumerable.Range(0, 3).Sum(i => Knows(player, i + 1) ? 1 << i : 0),
            [Watched("atlas.tangleProgress"), Watched("atlas.cleansingProgress")], progress.Night);
    }

    /// <summary>The flags of the league by which the server lets a watcher be chosen: met in the course of the ordinary Atlas story.</summary>
    static readonly int[] _met = [225, 351, 352];
    internal static bool Knows(Player player, int watcher) => player.Character.LeagueQuestFlags.Contains(_met[watcher - 1]);

    /// <summary>Takes the keys, each kind from the inventory first. Null, and everything is back, when one of them is missing; else what was taken.</summary>
    internal static async Task<List<(uint Type, int Amount)>?> Pay(Player player, IEnumerable<(int Key, int Amount)> cost, string log)
    {
        List<(uint Type, int Amount)> taken = [];
        foreach (var (key, amount) in cost)
        {
            if (_types[key].Length == 0) continue;   // a deed
            int kind = Array.FindIndex(_types[key], type => Held(player, type) >= (amount + Worth(key, Array.IndexOf(_types[key], type)) - 1) / Worth(key, Array.IndexOf(_types[key], type)));
            (uint Type, int Amount) price = kind < 0 ? default : (_types[key][kind], (amount + Worth(key, kind) - 1) / Worth(key, kind));
            if (kind < 0 || !await Program.WorldOf(player).PayCurrency(price.Type, price.Amount, 0, () => true, log)) { await Back(player, taken, log); return null; }
            taken.Add(price);
        }
        return taken;
    }

    internal static async Task Back(Player player, List<(uint Type, int Amount)> taken, string log)
    {
        foreach (var (type, amount) in taken) await Program.WorldOf(player).ReceiveCurrency(type, amount, _ => true, log + ": given back");
    }

    /// <summary>All items of a kind that a payment could take: the ones in the inventory, or when there is none, those in the stash.</summary>
    internal static List<InventoryItem> Items(Player player, uint type)
    {
        List<InventoryItem> own = [.. Game.ItemsOf(player).Items(PlayerInventories.MainInventory).Where(i => i.Item.TypeHash == type)];
        if (own.Count > 0) return own;
        AccountStash stash = Game.PersonalStashOf(player);
        return [.. Enumerable.Range(0, stash.Count).SelectMany(tab => stash.Inventory(tab).Items).Where(i => i.Item.TypeHash == type)];
    }
}
