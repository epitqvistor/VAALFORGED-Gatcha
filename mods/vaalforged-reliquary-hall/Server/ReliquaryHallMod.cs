using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

/// <summary>
/// The way into the Reliquary's hall. The hall itself is data: an area copied from the game's unused BlackTest (mod.json), whose
/// graph file leads to a room of our own (files/). This half answers /hall, which the round button beside the World map sends too.
/// The way back is the hall's waypoint, which the server makes from the room file. What lives in the hall is HollowGate's.
/// </summary>
public sealed class ReliquaryHallMod : IMod
{
    public const string AreaId = HollowGate.HallId;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        var gate = new HollowGate(id, text => mod.Log($"[{id}] {text}"), mod.Lifetime.Stopping);
        gate.Hook();
        GameEvents.Command(id, "hall", "/hall (go to the Hollow Reliquary) | open | close (its gate, for tests)", async (player, args) =>
        {
            switch (args.FirstOrDefault()?.ToLowerInvariant())
            {
                case "open": await player.Commands!.Reply(await gate.OpenAsync(player)); break;
                case "close": await player.Commands!.Reply(await gate.CloseAsync(player)); break;
                default: await Enter(player, "/hall"); break;
            }
        });
        mod.Log($"[{id}] loaded");
    }

    static async Task Enter(Player player, string why)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null
            || player.PlayerLife == 0 || player.Character.HardcoreDeathRecorded) return;
        if (AreaTransitionCatalog.HashOf(AreaId) is not { } hall)
        {
            await player.Commands!.Reply("The Hollow Reliquary is not in this server's list of areas. Restart the server after installing the mod.");
            return;
        }
        if (player.Layout.Hash == hall) return;
        await Game.ChangeArea(player, new PendingTransfer(hall, 0, false, AtSpawn: true) { TransitionType = InstanceTransfer.TransitionWaypoint }, why);
    }
}
