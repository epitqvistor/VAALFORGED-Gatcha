using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.ReliquaryItems;

/// <summary>
/// The Girdle of the Eight Faces at work: while the character's stats hold the belt's own lines, all its Faces look upon the wearer together for
/// some seconds of every so many, as LocalExile's timed buffs, which carry the stats and put the icons among the game's own. The rules of our own
/// Faces are in OwnFaces and are asked from the server's events. In towns the Reliquary rests.
/// </summary>
internal sealed class EightFaces(Action<string> log)
{
    /// <summary>The buffs last this much longer than the Faces look, and are ended with them: so none ends too early.</summary>
    const double Overlap = 0.25;
    const double LookSeconds = 0.1;

    static readonly uint Every = Stat.Of(ItemRows.Every), Length = Stat.Of(ItemRows.Length);
    static readonly uint[] Slots = [.. ItemRows.Slots.Take(ItemRows.MostFaces).Select(s => Stat.Of(s))];

    internal sealed class Wearer
    {
        internal readonly OwnFaces Own = new(new Random());
        internal readonly HashSet<string> Shown = [];
        /// <summary>The Faces that look now; null while they rest.</summary>
        internal volatile int[]? Faces;
        /// <summary>The belt's Faces, when they woke: with another belt they rest first.</summary>
        internal int[] Belt = [];
        /// <summary>Until they rest, or while they do until they wake.</summary>
        internal double Left;
        internal double Wait, Lasted, Length, Pause;
        internal volatile int[]? Wanted;
        internal double Longer;
    }

    readonly ConditionalWeakTable<Player, Wearer> _wearers = new();
    bool _iconsMissing;

    /// <summary>GameEvents.AreaTick: a new area has none of the last one's buffs, so the Faces wake at once.</summary>
    internal Func<Player, double, Task>? Enter(Player player)
    {
        if (_wearers.TryGetValue(player, out Wearer? wearer))
        {
            Rest(wearer);
            wearer.Left = 0;
            wearer.Own.Forget();
        }
        return Tick;
    }

    /// <summary>A belt of version 0.2.0 has 1 where the length is now: it sleeps.</summary>
    static bool Works(IReadOnlyDictionary<uint, int> stats) => stats.GetValueOrDefault(Every) > 0 && stats.GetValueOrDefault(Length) >= 1000;

    internal static bool Worn(Player player) => Works(Game.CharacterPlayerStats(player));

    internal int[]? Looking(Player player) => Of(player)?.Faces;
    internal Wearer? Of(Player player) => _wearers.TryGetValue(player, out Wearer? wearer) ? wearer : null;

    /// <summary>For the test command: these look now; none for the belt's own.</summary>
    internal void Want(Player player, params int[] faces) => _wearers.GetOrCreateValue(player).Wanted = faces;

    internal static int[] FacesOf(IReadOnlyDictionary<uint, int> stats) =>
        [.. Slots.Select(s => stats.GetValueOrDefault(s) - 1).Where(f => f is >= 0 and < ItemRows.FaceCount).Distinct()];

    internal Task Tick(Player player, double seconds)
    {
        Wearer wearer = _wearers.GetOrCreateValue(player);
        wearer.Left -= seconds; wearer.Lasted += seconds;
        if (player.Closed || player.LeavingArea) return Task.CompletedTask;
        if ((wearer.Faces is not null || wearer.Own.Owed > 0) && player.PlayerLife > 0)
        {
            var at = player.Walk.Position(Game.AreaTime(player));
            (uint life, bool changed) = wearer.Own.Tick(seconds, (at.X, at.Y));
            // What the Debt takes back never kills.
            if (life > 0 && player.PlayerLife > 1) player.PlayerLife = Game.VaalImmortalCallLife(player, player.PlayerLife - Math.Min(life, player.PlayerLife - 1), Game.AreaTime(player));
            if (changed) Game.MarkPlayerStats(player, PlayerStatStep.Sources);
        }
        if (wearer.Wanted is null && (wearer.Wait -= seconds) > 0) return Task.CompletedTask;
        wearer.Wait = LookSeconds;
        var stats = Game.CharacterPlayerStats(player);
        if (!Works(stats) || player.PlayerLife == 0 || Game.InTown(player))
        {
            if (wearer.Faces is not null) End(player, wearer);
            wearer.Wanted = null;
            // Taking the belt off pays no debt.
            if (player.PlayerLife == 0 || Game.InTown(player)) { wearer.Own.Forget(); wearer.Left = 0; }
            return Task.CompletedTask;
        }
        int[] belt = FacesOf(stats);
        int length = stats.GetValueOrDefault(Length), pause = Math.Max(0, stats.GetValueOrDefault(Every) - length);
        if (Interlocked.Exchange(ref wearer.Wanted, null) is { } wanted)
        {
            if (wearer.Faces is not null) End(player, wearer);
            Wake(player, wearer, belt, wanted.Length > 0 ? wanted : belt, length, pause);
            return Task.CompletedTask;
        }
        if (wearer.Faces is null)
        {
            if (wearer.Left <= 0 && belt.Length > 0) Wake(player, wearer, belt, belt, length, pause);
            return Task.CompletedTask;
        }
        double longer = Interlocked.Exchange(ref wearer.Longer, 0);
        if (longer > 0)
        {
            wearer.Left = Math.Min(wearer.Left + longer, Math.Max(wearer.Length, OwnFaces.HourglassSeconds) - wearer.Lasted);
            if (wearer.Left > 0) Present(player, wearer, wearer.Left);
        }
        // With another belt on, these Faces go, and its own come after the rest.
        if (wearer.Left <= 0 || !belt.SequenceEqual(wearer.Belt)) End(player, wearer);
        return Task.CompletedTask;
    }

    void Wake(Player player, Wearer wearer, int[] belt, int[] faces, int length, int pause)
    {
        (wearer.Belt, wearer.Left, wearer.Length, wearer.Pause, wearer.Lasted) = (belt, length / 1000d, length / 1000d, pause / 1000d, 0);
        Interlocked.Exchange(ref wearer.Longer, 0);
        wearer.Own.Turned(faces);
        wearer.Faces = faces;
        Present(player, wearer, wearer.Left);
        Game.MarkPlayerStats(player, PlayerStatStep.Sources);
    }

    void Present(Player player, Wearer wearer, double seconds)
    {
        foreach (int i in wearer.Faces!)
        {
            ItemRows.Face face = ItemRows.Faces[i];
            Game.GainTimedBuff(player, new Game.BuffSpec(face.Buff, RowOf(face.Buff), [.. face.Stats.Select(s => (Stat.Of(s.Stat), s.Value))]), seconds + Overlap);
            wearer.Shown.Add(face.Buff);
        }
    }

    // The server's events, for our own Faces.

    internal Dictionary<uint, int> Sources(Player player, Dictionary<uint, int> stats)
    {
        if (Of(player) is not { Faces: not null } wearer) return stats;
        Dictionary<uint, int>? own = null;
        wearer.Own.AddStats((stat, value) => { own ??= new(stats); own[stat] = own.GetValueOrDefault(stat) + value; });
        return own ?? stats;
    }

    internal DamagePacket Outgoing(Player player, IReadOnlyDictionary<uint, int> stats, SpawnedMonster monster, DamagePacket rolled)
    {
        if (Of(player) is not { Faces: not null } wearer) return rolled;
        double factor = wearer.Own.HitFactor(monster, rolled.AverageTotal, Game.AreaTime(player));
        return factor == 1 ? rolled : rolled.Scale(factor);
    }

    internal void Dealt(MonsterHitDealt hit)
    {
        if (!hit.Reflected && Of(hit.Player) is { Faces: not null } wearer) wearer.Own.Dealt((double)hit.LifeLost + hit.ShieldLost);
    }

    internal int Incoming(Player player, int damage)
    {
        if (player.Immune || player.PlayerLife == 0 || Of(player) is not { Faces: not null } wearer) return damage;
        // The server tells no types here, and Chaos Damage goes past Energy Shield: it counts only for a character that lives by it.
        long life = player.PlayerLife + (player.EnergyShield.Current > player.PlayerMaxLife ? (long)player.EnergyShield.Current : 0);
        (int left, bool breath) = wearer.Own.Taken(damage, damage >= life, Environment.TickCount64);
        if (!breath) return left;
        player.PlayerLife = Math.Max(player.PlayerLife, player.PlayerUnreservedLife);
        return left;
    }

    internal void HitBy(Player player, uint id, SpawnedMonster monster, double now)
    {
        if (Of(player) is { Faces: not null } wearer && wearer.Own.HitBy(monster)) Game.MarkPlayerStats(player, PlayerStatStep.Sources);
    }

    internal Task Killed(MonsterKill kill)
    {
        if (Of(kill.Player) is not { Faces: not null } wearer) return Task.CompletedTask;
        (double seconds, bool changed) = wearer.Own.Killed();
        if (seconds > 0)
            for (double old = wearer.Longer; ;)
            {
                double seen = Interlocked.CompareExchange(ref wearer.Longer, old + seconds, old);
                if (seen == old) break;
                old = seen;
            }
        if (changed) Game.MarkPlayerStats(kill.Player, PlayerStatStep.Sources);
        return Task.CompletedTask;
    }

    /// <summary>The buff's row in the tables that LECE merged. Without it the Face works, only without its icon.</summary>
    ushort RowOf(string buff)
    {
        if (ClientTables.Table("BuffDefinitions").First("Id", buff) is { } row) return (ushort)row.Index;
        if (!_iconsMissing) log($"{buff}: not in the merged game data, so the Faces have no icons. Build the client half and restart LocalExile.");
        _iconsMissing = true;
        return ushort.MaxValue;
    }

    static void Rest(Wearer wearer)
    {
        wearer.Shown.Clear();
        (wearer.Faces, wearer.Left, wearer.Wait) = (null, wearer.Pause, 0);
        wearer.Own.Turned([]);
    }

    static void End(Player player, Wearer wearer)
    {
        foreach (string buff in wearer.Shown) Game.RemoveTimedBuffLocked(player, buff);
        Rest(wearer);
        Game.MarkPlayerStats(player, PlayerStatStep.Sources);
    }

    internal void EndAll()
    {
        foreach ((Player player, Wearer wearer) in _wearers)
            if (!player.Closed && !player.LeavingArea) End(player, wearer);
    }
}
