using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

/// <summary>
/// A trial of a short linear map to run again and again. The place is data (files/): an area copied from the game's unused AncestralTrialTest, whose
/// graph file leads to our one room, the Road of Seven Faces. This half answers /linear and gives the map its monsters: the packs of an ordinary map
/// and the boss of one, which LocalExile then places, wakes and rewards as on any map. The way back is the waypoint beside the arrival.
/// </summary>
public sealed class LinearMapMod : IMod
{
    public const string AreaId = "VaalforgedLinearMap";

    /// <summary>The map whose monsters live here.</summary>
    public const string PacksOf = "MapWorldsDunes";

    /// <summary>The maps whose boss may stand at the end, one for each run: ordinary maps with a single boss.</summary>
    public static readonly string[] BossesOf =
    [
        "MapWorldsBeach", "MapWorldsAridLake", "MapWorldsDungeon", "MapWorldsMarshes", "MapWorldsGorge", "MapWorldsBarrows",
        "MapWorldsDunes", "MapWorldsRamparts", "MapWorldsNecropolis", "MapWorldsPit", "MapWorldsBog", "MapWorldsCage",
    ];

    /// <summary>How many different runs there are. The road is the same in all of them; the run's number decides the monsters and the boss.</summary>
    const uint Runs = 96;

    /// <summary>How many times more packs than an ordinary map has on as much ground: the road is narrow, and it should be full.</summary>
    const double Crowd = 2.2;

    sealed record Choices(double PackDensity);

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        GameEvents.Command(id, "linear", "/linear (go to a new short linear map)", async (player, args) =>
        {
            if (player.Closed || player.LeavingArea || player.PendingTransfer is not null
                || player.PlayerLife == 0 || player.Character.HardcoreDeathRecorded) return;
            if (AreaTransitionCatalog.HashOf(AreaId) is not { } area)
            {
                await player.Commands!.Reply("The linear map is not in this server's list of areas. Restart the server after installing the mod.");
                return;
            }
            // Never the run the player is in, nor one with the same boss.
            uint layout;
            do layout = 1 + (uint)Random.Shared.Next((int)Runs);
            while (player.Layout.Id == AreaId && BossMap(layout) == BossMap(player.Seed));
            // Without its own copy of the map the server would put the character at a wrong place, inside the rock.
            if (ServerLevels.For(AreaId, layout) is null)
            {
                await player.Commands!.Reply("The server could not make this map, so you stay here. Restart the server after installing the mod.");
                return;
            }
            mod.Log($"[{id}] run {layout}, boss of {BossMap(layout)}");
            await Game.ChangeArea(player, new PendingTransfer(area, 0, true, AtSpawn: true) { Seed = layout, TransitionType = InstanceTransfer.TransitionWaypoint }, "/linear");
        });

        GameEvents.InstancePacks.Add(id, (player, packs) =>
            packs.AreaId == AreaId && Game.Packs.For(PacksOf) is { } source
                ? Populate(packs, source, Game.Packs.For(BossMap(player.Seed)), mod.Settings<Choices>().PackDensity) : packs);
        mod.Log($"[{id}] loaded");
    }

    public static string BossMap(uint run) => BossesOf[run % (uint)BossesOf.Length];

    /// <summary>Our area with another map's packs, by the rules of maps (how many packs, how many magic and rare), and the boss of a third one. He
    /// stands at the room's point "mapboss", in the court at the end of the road.</summary>
    public static PackCatalog.AreaPacks Populate(PackCatalog.AreaPacks ours, PackCatalog.AreaPacks source, PackCatalog.AreaPacks? boss, double density) =>
        ours with
        {
            Scattered = source.Scattered, Pool = source.Pool, MapRarity = true, Density = Crowd * Math.Clamp(density, .1, 3),
            Bosses = boss?.Bosses ?? [], Absent = boss?.Absent ?? new HashSet<int>(),
        };
}
