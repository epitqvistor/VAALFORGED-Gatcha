using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

/// <summary>
/// Opens portals by the way the ordinary window's button goes: the server resolves the opening, and we say which. So a watcher is checked against the player's Atlas,
/// a boss gets what its keys give, and the portals look as they should. What lies in the ordinary device is neither read nor taken.
/// </summary>
internal sealed class Opener(Func<ushort> portals)
{
    sealed class Wish(MapDevice.Opening opening) { internal readonly MapDevice.Opening Opening = opening; internal bool Heard; }

    readonly ConcurrentDictionary<Player, Wish> _wishes = new();

    internal void Hook(string id) => GameEvents.MapOpening.Add(id, request =>
    {
        if (!_wishes.TryGetValue(request.Player, out Wish? wish)) return;
        request.Opening = wish.Opening;
        request.Reason = "";
        request.ConsumeSlots = [];
        wish.Heard = true;
    });

    /// <summary>The run whose portals stand now, or null when the server refused; it has then told the player why.</summary>
    internal async Task<MapDevice.OpenMap?> Open(Player player, MapDevice.Opening opening)
    {
        // The arena of a boss keeps the portals its keys give; every other way out of this device is one of our cuts.
        Wish wish = new(opening.PortalVariation != 0 ? opening : opening with { PortalVariation = portals() });
        if (!_wishes.TryAdd(player, wish)) return null;
        try
        {
            ushort area = opening.Area.Hash16;
            Guid? before = MapDevice.AtEntrance(player.Layout.Hash, player.InstanceNumber)?.Run;
            await GameEvents.AnyPacket(player, InstanceMapDevice.ActivateId, [(byte)(InstanceMapDevice.ActivateId >> 8), (byte)InstanceMapDevice.ActivateId, (byte)(area >> 8), (byte)area, opening.BossOption]);
            return wish.Heard && MapDevice.AtEntrance(player.Layout.Hash, player.InstanceNumber) is { } now && now.Run != before ? now : null;
        }
        finally { _wishes.TryRemove(player, out _); }
    }
}
