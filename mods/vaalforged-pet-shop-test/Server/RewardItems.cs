using System.Net.Sockets;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>Rewards of the Reliquary as items.</summary>
internal static class RewardItems
{
    /// <summary>Items lie in rings around the Reliquary, so many in each, the rings so many cells apart.</summary>
    const int InRing = 10, RingWidth = 5, Rings = 3;

    static bool IsUnique(string key) => key.StartsWith("uniques:", StringComparison.Ordinal);

    /// <summary>Whether this server can make the item.</summary>
    internal static bool Known(Player player, RewardRow row) => row.Group == "uniques"
        ? Game.UniquesFor(player).Find(row.Id) is { } unique && Game.ItemsFor(player).Find(unique.BaseTypeId) is { Supported: true }
        : Game.ItemsFor(player).ById(row.Id) is { Supported: true };

    /// <summary>So many of a reward: whole stacks where it stacks, else each one rolled by itself.</summary>
    /// <exception cref="InvalidOperationException">This server cannot make it.</exception>
    internal static List<Item> Make(Player player, Reward reward, int count, byte level, Random rng)
    {
        InvalidOperationException Unmade() => new($"{reward.Name} ({reward.Id}) cannot be made.");
        List<Item> made = [];
        if (IsUnique(reward.Key))
        {
            var uniques = Game.UniquesFor(player);
            if (uniques.Find(reward.Id) is not { } unique) throw Unmade();
            for (int i = 0; i < count; i++) made.Add((uniques.Create(unique, rng) ?? throw Unmade()) with { ItemLevel = level });
            return made;
        }
        if (reward.Key.StartsWith("seals:", StringComparison.Ordinal))
        {
            for (int i = 0; i < count; i++)
                made.Add((reward.Kind switch
                {
                    "Magic Seal" => SealItems.MakeDrake(player, rng),
                    "Rare Seal" => SealItems.MakeLion(player, rng),
                    "Codicil" => SealItems.MakeCodicil(player, rng),
                    "Mythic Seal" => reward.Id.EndsWith("/FlameSeal", StringComparison.Ordinal) ? SealItems.MakeFlame(player) : SealItems.MakeCrown(player),
                    _ => SealItems.MakeGate(player),
                }) ?? throw Unmade());
            return made;
        }
        if (Game.ItemsFor(player).ById(reward.Id) is not { Supported: true } type) throw Unmade();
        for (int left = count, most = Math.Clamp((int)type.MaxStack, 1, ushort.MaxValue); left > 0; left -= most)
            made.Add(ItemCatalog.Create(type, random: rng) with { StackSize = (ushort)Math.Min(left, most), ItemLevel = level });
        return made;
    }

    /// <summary>Lays the items around a place, for this player only, and shows them. Returns how many lie there.</summary>
    internal static async Task<int> DropAsync(Player player, (int X, int Y) at, IReadOnlyList<Item> items, Random rng, Action<string> log)
    {
        var drops = Lay(player, at, items, rng);
        await ShowAsync(player, drops, log);
        return drops.Count;
    }

    /// <summary>Lays the items around a place, for this player only, without showing them yet. They lie there from now on, so that a lost
    /// connection loses none of them: who comes back sees them. Another mod may take some for itself, as it does with any drop.</summary>
    internal static List<(uint Id, WorldItemObject Item, string Log)> Lay(Player player, (int X, int Y) at, IReadOnlyList<Item> items, Random rng)
    {
        List<(uint Id, WorldItemObject Item, string Log)> drops = [];
        for (int i = 0; i < items.Count; i++)
        {
            (int x, int y) = Game.ScatterDropPosition(player, Around(player, at, i, rng), rng);
            var item = new WorldItemObject(x, y, items[i]);
            uint id = player.Instance.Ground.Add(item, player, shared: false);
            if (id != 0) drops.Add((id, item, $"0x02bb create world item 0x{id:x} from the Hollow Reliquary at ({x}, {y})"));
        }
        return drops;
    }

    /// <summary>The items fall: the player sees them now.</summary>
    internal static async Task ShowAsync(Player player, List<(uint Id, WorldItemObject Item, string Log)> drops, Action<string> log)
    {
        try { await Game.PresentDrops(player, drops); }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException) { log($"Hollow Reliquary: {drops.Count} rewards lie on the ground, but the player is gone: {ex.Message}"); }
    }

    /// <summary>The place around which the item of this number is scattered: the first ones the Reliquary itself, the next ones further out.</summary>
    static (int X, int Y) Around(Player player, (int X, int Y) at, int number, Random rng)
    {
        int far = Math.Min(number / InRing, Rings) * RingWidth;
        double angle = rng.NextDouble() * Math.Tau;
        (int X, int Y) place = (at.X + (int)Math.Round(Math.Cos(angle) * far), at.Y + (int)Math.Round(Math.Sin(angle) * far));
        return far > 0 && ClientPathfinder.Line(at, place).All(c => player.Layout.WalkableFor(c.X, c.Y, 0)) ? place : at;
    }
}
