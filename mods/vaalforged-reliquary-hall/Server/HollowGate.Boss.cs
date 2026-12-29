using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryHall;

/// <summary>
/// The arena's boss. He appears as soon as the first player is in. He belongs to the mod vaalforged-reliquary-boss: without it the arena stays empty.
/// </summary>
internal sealed partial class HollowGate
{
    const string BearerId = "Metadata/Monsters/Mods/vaalforged-reliquary-boss/HollowBearer";
    /// <summary>Seconds his death takes before the dais moves.</summary>
    const double DiesFor = 4.5;

    /// <summary>Calls the boss, unless he has been here.</summary>
    async Task CallAsync(InstanceState instance, Room room)
    {
        await room.Turn.WaitAsync(stopping);
        try
        {
            if (room.Boss != 0 || Anyone(instance) is not { } player) return;
            if (Game.Monsters.Find(BearerId) is not { } bearer || bearer.Id != BearerId) { log("the boss's mod is not installed: the arena stays empty."); return; }
            var ((x, y), (sx, sy)) = (Places.ArenaBoss, Places.ArenaSpawn);
            room.Boss = await Game.SpawnMonster(player, bearer, (byte)Math.Clamp(ServerLevels.AreaLevel(player.Layout.Id), 1, 100), MonsterRarity.Unique, x, y,
                name: bearer.Name, rotation: MathF.Atan2(sx - x, y - sy));
            log(room.Boss == 0 ? "the boss could not be called." : $"the boss 0x{room.Boss:x} stands at ({x}, {y}).");
            if (room.Boss != 0) await SinkAsync(player, instance, room);
        }
        finally { room.Turn.Release(); }
    }

    /// <summary>Seconds the dais takes to come up (the clip "rise").</summary>
    const double Rises = 3.6;

    /// <summary>The fight has the whole floor: the gate closes, and the dais with the ring goes down. In the room's turn.</summary>
    async Task SinkAsync(Player player, InstanceState instance, Room room)
    {
        room.Down = true;
        (uint gate, uint light) = (room.Gate, room.GateLight);
        (room.Gate, room.GateLight) = (0, 0);
        if (gate != 0) await SetBoth(player, gate, light, "closing", 1);
        if (room.Stage != 0) await Set(player, room.Stage, "sunk", 1);
        foreach (Player p in instance.PlayersExcept(0)) await _channel.SendAsync(p, Sounds(room, false));
        _ = GoneAsync(instance, gate, light);
        Watch(instance, room);
    }

    async Task GoneAsync(InstanceState instance, uint gate, uint light)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(GateCloses), stopping);
            if (Anyone(instance) is { } still)
                foreach (uint gone in (uint[])[gate, light])
                    if (gone != 0) await World(still).RemoveWorldObjectAsync(gone, "the fight begins");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { log(ex.ToString()); }
    }

    /// <summary>
    /// Waits for his death, then the way back comes up again. It looks at him instead of asking for GameEvents.MonsterKilled, which is silent when a
    /// minion or a totem strikes the last blow. One watch per arena; after a reload the next one to come in starts it again.
    /// </summary>
    void Watch(InstanceState instance, Room room)
    {
        if (_watched.TryAdd(instance, 0)) _ = WatchAsync(instance, room);
    }

    readonly System.Collections.Concurrent.ConcurrentDictionary<InstanceState, byte> _watched = [];

    async Task WatchAsync(InstanceState instance, Room room)
    {
        try
        {
            int gone = 0;
            while (room.Down)
            {
                await Task.Delay(500, stopping);
                if (Anyone(instance) is not { } player) { if (!instance.PlayersExcept(0).Any()) return; continue; }   // empty: the next one to come in watches
                // His own mod calls him anew when the fight starts or begins again, so his number changes: any living one counts, in either of his bodies.
                gone = player.Area.Monsters.Values.Any(m => m.Variety?.Id.StartsWith(BearerId, StringComparison.Ordinal) == true && !m.Dead && m.Life > 0) ? 0 : gone + 1;
                if (gone >= 4) { await RiseAsync(instance, room); return; }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { log(ex.ToString()); }
        finally { _watched.TryRemove(instance, out _); }
    }

    async Task RiseAsync(InstanceState instance, Room room)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(DiesFor), stopping);
            await room.Turn.WaitAsync(stopping);
            try
            {
                if (!room.Down) return;
                room.Down = false;      // should nobody be here now, the next one to come in finds dais and gate
                if (Anyone(instance) is { } player && room.Stage != 0) await Set(player, room.Stage, "sunk", 0);
            }
            finally { room.Turn.Release(); }
            await Task.Delay(TimeSpan.FromSeconds(Rises), stopping);
            if (Anyone(instance) is { } there) { await ReadyAsync(there); foreach (Player p in instance.PlayersExcept(0)) await _channel.SendAsync(p, Sounds(room, false)); }
        }
        catch (OperationCanceledException) { room.Down = false; }
        catch (Exception ex) { log(ex.ToString()); }
    }
}
