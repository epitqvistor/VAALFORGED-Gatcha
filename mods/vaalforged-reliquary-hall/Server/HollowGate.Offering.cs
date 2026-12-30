using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryHall;

/// <summary>The offering: the four fragments of the Cube, set into the Reliquary as they once lay, open the gate. The window is the client half's; what counts is decided here.</summary>
internal sealed partial class HollowGate
{
    /// <summary>The items are those of vaalforged-reliquary-items, known here by their Ids alone: upper left, upper right, lower left, lower right. Without that mod nobody has any.</summary>
    static readonly string[] FragmentIds = [.. ((string[])["UpperLeft", "UpperRight", "LowerLeft", "LowerRight"]).Select(n => "Metadata/Items/Currency/Mods/vaalforged-reliquary-items/Fragment" + n)];

    /// <summary>Seconds in which the window blazes and goes, before the Reliquary parts; and how far from it, in cells, one may offer.</summary>
    const double WindowBlazes = 1.1, Reach = 45;

    static uint[] FragmentTypes() => [.. FragmentIds.Select(ItemCatalog.ComputeHash32)];

    static int[] FragmentsOf(Player player)
    {
        PlayerInventories items = Game.ItemsOf(player);
        return [.. FragmentTypes().Select(f => items.Count(PlayerInventories.MainInventory, f))];
    }

    Task TellAsync(Player player, Room room, string say = "")
    {
        int[] has = FragmentsOf(player);
        return _channel.SendAsync(player, new HallOffering(say, room.Open ? room.Left : 0, has[0], has[1], has[2], has[3]));
    }

    async Task LookAsync(Player player)
    {
        if (In(player, HallId) && Here(player) && RoomOf(player.Instance) is { } room) await TellAsync(player, room);
    }

    /// <summary>The button was pressed. The window shows only what the server once told it: everything is looked at again here.</summary>
    async Task OfferAsync(Player player, int[] laid)
    {
        if (!In(player, HallId) || !Here(player) || player.Instance is not { } instance || RoomOf(instance) is not { } room) return;
        string? refused = await BeginAsync(player, instance, room, WindowBlazes, async () =>
        {
            if (!Here(player) || !ReferenceEquals(player.Instance, instance)) return "The Reliquary is not here.";
            if (player.PlayerLife == 0) return "The dead have nothing to offer.";
            var at = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
            if (Math.Pow(at.X - Places.Altar.X, 2) + Math.Pow(at.Y - Places.Altar.Y, 2) > Reach * Reach) return "Stand before the Reliquary.";
            if (!laid.AsSpan().SequenceEqual([0, 1, 2, 3])) return "The seams do not meet.";
            if (Take(player) is not { } paid) return "A fragment is missing.";
            log($"{player.Character.Name} set the four fragments into the Reliquary.");
            await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory), Game.ItemsOf(player).NextRevision(PlayerInventories.MainInventory),
                [.. paid.Removed, .. paid.Changed.Select(c => c.Id)], paid.Changed), "0x00bf the four fragments of the Reliquary");
            return null;
        });
        await TellAsync(player, room, refused ?? "opened");
    }

    /// <summary>Takes one of each, all or none; null when one is missing.</summary>
    static PlayerInventories.Payment? Take(Player player)
    {
        const byte bag = PlayerInventories.MainInventory;
        PlayerInventories items = Game.ItemsOf(player);
        uint[] types = FragmentTypes();
        return Saves.Atomically<PlayerInventories.Payment?>(() =>
        {
            if (types.Any(t => items.Count(bag, t) < 1)) return null;
            PlayerInventories.Payment[] all = [.. types.Select(t => items.Pay(bag, t, 1) ?? throw new InvalidOperationException("A fragment went away while it was taken"))];
            return new([.. all.SelectMany(p => p.Removed)], [.. all.SelectMany(p => p.Changed)]);
        });
    }
}
