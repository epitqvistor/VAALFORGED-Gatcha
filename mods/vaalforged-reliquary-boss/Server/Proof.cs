using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryBoss;

/// <summary>
/// Two of the boss's effects on their own, to be judged in the game before the fight is built: /bearer floor (the floor cracks,
/// glows and bursts) and /bearer light (the Reliquary rises, opens one side and turns one beam of its light). They hurt nobody. Everything
/// seen, heard and shaken is the client's (client-assets/, art-src/effects.py); this half only says where and when.
/// </summary>
static class Proof
{
    internal const double CellsPerMetre = LightPath.CellsPerMetre, TileMetres = 2.4, TileGapSeconds = 0.06, TileSeconds = 6.4;
    internal const double LightSeconds = LightPath.Seconds, RiseSeconds = 3.8, SinkSeconds = 3.8;
    const string Art = "Metadata/Effects/Mods/vaalforged-reliquary-boss/", ArenaId = "VaalforgedReliquaryArena";
    internal const float ReliquaryScale = 1.8f;            // 1.6 m as modelled, 2.9 m here; the light is built for this size (CUBE in effects.py)
    static readonly (int X, int Y) ArenaMiddle = (356, 356); // the middle of the dais

    internal readonly record struct Tile(int X, int Y, float Rotation, double At, bool Odd);

    /// <summary>What runs in one area now; one of each kind at a time is enough for a look, two cracks may overlap.</summary>
    sealed class Running { public int Light, Cracks, Flame; }
    static readonly ConditionalWeakTable<InstanceState, Running> Areas = new();

    /// <summary>The effects' models look along the screen's right at rotation 0, which is 45 degrees below the cells' x axis.</summary>
    internal static float Facing(double dx, double dy) => (float)Math.IEEERemainder(Math.Atan2(dy, dx) + Math.PI / 4, Math.Tau);

    /// <summary>The pieces of a crack from one cell to another, one after the other. It starts at the first piece that lies on
    /// walkable ground and ends before the first one that does not, so it never climbs a wall or hangs over a pit.</summary>
    internal static IReadOnlyList<Tile> Crack((double X, double Y) from, (double X, double Y) to, Func<int, int, bool> walkable)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y, length = Math.Sqrt(dx * dx + dy * dy), step = TileMetres * CellsPerMetre;
        int count = Math.Min(16, (int)(length / step + 1e-6));
        var tiles = new List<Tile>(count);
        if (count == 0) return tiles;
        (dx, dy) = (dx / length, dy / length);
        float rotation = Facing(dx, dy);
        for (int i = 0; i < count; i++)
        {
            bool free = true;
            for (int k = 0; k <= 8 && free; k++)
                free = walkable((int)Math.Round(from.X + dx * step * (i + k / 8.0)), (int)Math.Round(from.Y + dy * step * (i + k / 8.0)));
            if (!free && tiles.Count > 0) break;
            if (free) tiles.Add(new((int)Math.Round(from.X + dx * step * i), (int)Math.Round(from.Y + dy * step * i), rotation,
                tiles.Count * TileGapSeconds, tiles.Count % 2 == 1));
        }
        return tiles;
    }

    internal static string Floor(Player player, IModuleLifetime lifetime, Action<string> log)
    {
        if (player.Instance is not { } instance) return "Not now.";
        var running = Areas.GetOrCreateValue(instance);
        var (px, py) = player.Walk.Position(Game.AreaTime(player));
        bool arena = InArenaNear(player, px, py, 14);
        // Across the screen: right is (1, -1) in cells, up is (1, 1).
        double q = Math.Sqrt(.5) * CellsPerMetre, half = 4 * TileMetres, up = arena ? -3.0 : 2.5;
        var (cx, cy) = arena ? ((double)ArenaMiddle.X, (double)ArenaMiddle.Y) : (px, py);
        (cx, cy) = (cx + up * q, cy + up * q);
        var tiles = Crack((cx - half * q, cy + half * q), (cx + half * q, cy - half * q),
            (x, y) => player.Layout.WalkableFor(x, y, 0) && !player.Barrier.Contains((x, y)));
        if (tiles.Count == 0) return "There is no room for the crack here. Stand further from the walls.";
        if (Interlocked.Increment(ref running.Cracks) > 3) { Interlocked.Decrement(ref running.Cracks); return "Three cracks are open already."; }
        _ = Run(async stop =>
        {
            var shown = new List<Task>(tiles.Count);
            double before = 0;
            foreach (var tile in tiles)
            {
                if (tile.At > before) await Task.Delay(TimeSpan.FromSeconds(tile.At - before), stop);
                before = tile.At;
                shown.Add(Show(player, instance, tile.Odd ? "crack_b" : "crack_a", (tile.X, tile.Y), tile.Rotation, 1, TileSeconds, stop));
            }
            await Task.WhenAll(shown);
        }, () => Interlocked.Decrement(ref running.Cracks), lifetime, log);
        return $"The floor cracks: {tiles.Count} pieces. It bursts in one second.";
    }

    /// <summary>A trial: three fires side by side for as long as their clip runs. On the left the one the fight uses now, in the middle
    /// our own as live particles, on the right a live one of the game's, so that a missing middle tells its own story.</summary>
    internal const double FlameSeconds = 7.8;
    internal static string Flame(Player player, IModuleLifetime lifetime, Action<string> log)
    {
        if (player.Instance is not { } instance) return "Not now.";
        var running = Areas.GetOrCreateValue(instance);
        var (px, py) = player.Walk.Position(Game.AreaTime(player));
        // Two metres up the screen, or where the player stands.
        double up = 2 * Math.Sqrt(.5) * CellsPerMetre;
        (int X, int Y) at = ((int)Math.Round(px + up), (int)Math.Round(py + up));
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) at = ((int)px, (int)py);
        if (Interlocked.CompareExchange(ref running.Flame, 1, 0) != 0) return "The fires burn already.";
        _ = Run(stop => Show(player, instance, "live_flame", at, 0, 1, FlameSeconds, stop), () => Interlocked.Exchange(ref running.Flame, 0), lifetime, log);
        return "Three fires: left as it is now, middle ours alive, right one of the game's own.";
    }

    internal static string Light(Player player, BearerChannel channel, IModuleLifetime lifetime, Action<string> log)
    {
        if (player.Instance is not { } instance) return "Not now.";
        var running = Areas.GetOrCreateValue(instance);
        var (px, py) = player.Walk.Position(Game.AreaTime(player));
        (int X, int Y) at = ArenaMiddle;
        if (!InArenaNear(player, px, py, 20))
        {
            // Six metres to the left on the screen, else wherever there is room at that distance.
            (int X, int Y)? free = null;
            for (int k = 0; k < 16 && free is null; k++)
            {
                double a = Math.PI * 3 / 4 + Math.Tau * k / 16;
                int x = (int)Math.Round(px + Math.Cos(a) * 6 * CellsPerMetre), y = (int)Math.Round(py + Math.Sin(a) * 6 * CellsPerMetre);
                if (player.Layout.WalkableFor(x, y, 0) && !player.Barrier.Contains((x, y))) free = (x, y);
            }
            if (free is not { } found) return "There is no room for the Reliquary here.";
            at = found;
        }
        if (Interlocked.CompareExchange(ref running.Light, 1, 0) != 0) return "The Reliquary's light is here already.";
        // The light opens 45 degrees before the player and turns over them.
        double dx = px - at.X, dy = py - at.Y;
        float rotation = dx == 0 && dy == 0 ? 0 : (float)Math.IEEERemainder(Facing(dx, dy) - Math.PI / 4, Math.Tau);
        _ = Run(async stop =>
        {
            // Each form comes a moment before the one it replaces goes, so the Reliquary never blinks.
            var rises = Show(player, instance, "reliquary_rises", at, rotation, ReliquaryScale, RiseSeconds + .1, stop);
            await Task.Delay(TimeSpan.FromSeconds(RiseSeconds), stop);
            var opens = Show(player, instance, "reliquary_opens", at, rotation, ReliquaryScale, LightSeconds + .1, stop);
            await Hear(player, instance, channel, new(at.X, at.Y, rotation - Math.PI / 4));
            try { await Task.WhenAll(Show(player, instance, "light_beam", at, rotation, 1, LightSeconds, stop), Show(player, instance, "light_trail", at, rotation, 1, LightSeconds, stop)); }
            finally { await Hear(player, instance, channel, new(0, 0, 0)); }
            await Show(player, instance, "reliquary_sinks", at, rotation, ReliquaryScale, SinkSeconds, stop);
            await Task.WhenAll(rises, opens);
        }, () => Interlocked.Exchange(ref running.Light, 0), lifetime, log);
        return "The Reliquary rises, comes down and opens. Its light turns one way for seven seconds, stops for one, and turns back.";
    }

    /// <summary>The client halves of everybody in the area play the light's sound, or end it.</summary>
    static async Task Hear(Player asked, InstanceState instance, BearerChannel channel, BearerLight light)
    {
        if (Game.LiveAreaPlayer(asked, instance) is not { } still) return;
        foreach (var member in instance.PlayersExcept(0).Prepend(still).Distinct()) await channel.SendAsync(member, light);
    }

    static bool InArenaNear(Player player, double x, double y, double metres) => player.Layout.Id == ArenaId
        && Math.Sqrt((x - ArenaMiddle.X) * (x - ArenaMiddle.X) + (y - ArenaMiddle.Y) * (y - ArenaMiddle.Y)) <= metres * CellsPerMetre;

    static async Task Run(Func<CancellationToken, Task> body, Action done, IModuleLifetime lifetime, Action<string> log)
    {
        try { await body(lifetime.Stopping); }
        catch (OperationCanceledException) { }
        catch (Exception e) { log($"an effect stopped: {e.Message}"); }
        finally { done(); }
    }

    /// <summary>Shows one effect to everybody in the area and takes it away again, also when the mod stops in between. The one who
    /// asked may leave: then another player's connection carries the removal, and in an empty area nothing is sent.</summary>
    static async Task Show(Player asked, InstanceState instance, string art, (int X, int Y) at, float rotation, float scale, double seconds, CancellationToken stop)
    {
        if (Game.LiveAreaPlayer(asked, instance) is not { } player) return;
        uint id = instance.World.TakeObjectId();
        var effect = new EffectObject(at.X, at.Y, Art + art + ".ao") { Rotation = rotation, Scale = scale, Flags0 = EffectObject.FixedRotation };
        if (!await Game.SendWorldCreate(player, id, () => InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(EffectObject.TypePath), effect.Blob()),
            still: () => ReferenceEquals(player.Instance, instance) && !player.LeavingArea, wake: true, awaitBirth: false)) return;
        try { await Task.Delay(TimeSpan.FromSeconds(seconds), stop); }
        finally
        {
            if (Game.LiveAreaPlayer(asked, instance) is { } still)
                await Game.SendToAreaMembers(instance.PlayersExcept(0).Prepend(still).Distinct(), member => Game.SendWorldRemoval(member, id));
        }
    }
}
