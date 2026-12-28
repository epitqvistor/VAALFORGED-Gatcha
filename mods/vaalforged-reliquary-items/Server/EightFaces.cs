using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.ReliquaryItems;

/// <summary>
/// The Girdle of the Eight Faces at work: while the character's stats hold the belt's own lines, its Faces look upon the wearer together for
/// some seconds of every so many, as LocalExile's timed buffs, which carry the stats and put the icons among the game's own. What has begun
/// lasts its full time: another belt, a Face awakened or the belt taken off counts only after it. The builds' Hollow Faces never rest; each is
/// an icon without a time, there while the belt is worn. The rules of our own Faces are in BuildFaces and OwnFaces (belts from before 0.4.0)
/// and are asked from the server's events. In towns only the Hollow Faces look.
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
        /// <summary>The Hollow Faces that are always awake, each with its icon's row. Never changed, only replaced.</summary>
        internal volatile Hollow[] Constant = [];
        /// <summary>The test command chose the Hollow Faces, until the belt is taken off or the next area.</summary>
        internal bool Asked;
        internal (int, int, bool) Read;
        internal (int Strength, int Dexterity, int Intelligence) Balance;
        internal object? BalanceGiven;
        internal double MeteorAt = double.NegativeInfinity;

        internal bool Awake(int face) => Array.Exists(Constant, h => h.Face == face) || Faces is { } looking && Array.IndexOf(looking, face) >= 0;
        internal bool Any => Constant.Length > 0 || Faces is not null;
    }

    internal sealed class Hollow(int face, ushort row)
    {
        internal readonly int Face = face;
        internal readonly ushort Row = row;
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
            // The new area does not know the icon yet.
            Hold(player, wearer, []);
            wearer.Asked = false;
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

    /// <summary>The Hollow Faces of the builds never rest. Those of older belts look with the others.</summary>
    internal static bool Always(int face) => face >= ItemRows.OldFaces && ItemRows.Faces[face].Rarity == "Hollow";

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
        bool worn = Works(stats), town = Game.InTown(player);
        int[] all = worn ? FacesOf(stats) : [], belt = [.. all.Where(f => !Always(f))];
        if (player.PlayerLife == 0)
        {
            if (wearer.Faces is not null) End(player, wearer);
            Hold(player, wearer, []);
            wearer.Wanted = null; wearer.Own.Forget(); wearer.Left = 0;
            return Task.CompletedTask;
        }
        int length = stats.GetValueOrDefault(Length), pause = Math.Max(0, stats.GetValueOrDefault(Every) - length);
        if (Interlocked.Exchange(ref wearer.Wanted, null) is { } wanted && worn)
        {
            wearer.Asked = wanted.Length > 0;
            if (wanted.Length == 0) wanted = all;
            if (wearer.Faces is not null) End(player, wearer);
            Hold(player, wearer, [.. wanted.Where(Always)]);
            int[] now = [.. wanted.Where(f => !Always(f))];
            if (now.Length > 0 && !town) Wake(player, wearer, belt, now, length, pause);
            Follow(player, wearer);
            return Task.CompletedTask;
        }
        if (wearer.Faces is not null)
        {
            double longer = Interlocked.Exchange(ref wearer.Longer, 0);
            if (longer > 0)
            {
                wearer.Left = Math.Min(wearer.Left + longer, Math.Max(wearer.Length, OwnFaces.HourglassSeconds) - wearer.Lasted);
                if (wearer.Left > 0) Present(player, wearer, wearer.Left);
            }
            if (wearer.Left <= 0) End(player, wearer);
        }
        else if (worn && !town && wearer.Left <= 0 && belt.Length > 0) Wake(player, wearer, belt, belt, length, pause);
        // A Hollow Face goes with its belt. A new one waits until what another belt, or the belt before a Face awakened, has begun is over.
        if (!worn) { Hold(player, wearer, []); wearer.Asked = false; }
        else if (!wearer.Asked && (wearer.Faces is null || belt.SequenceEqual(wearer.Belt))) Hold(player, wearer, [.. all.Where(Always)]);
        Follow(player, wearer);
        return Task.CompletedTask;
    }

    /// <summary>What the Faces read of the character has changed: its stats follow.</summary>
    void Follow(Player player, Wearer wearer)
    {
        if (!wearer.Any) return;
        var read = BuildFaces.Reads(player);
        if (read != wearer.Read) { wearer.Read = read; Game.MarkPlayerStats(player, PlayerStatStep.Sources); }
        if (!wearer.Awake(FaceId.Balance)) return;
        var born = Game.SkillsFor(player).ClassFor(player.Character.ClassRow); int god = player.God ? 1000 : 0;
        var attributes = Game.EquipmentStatSources(player, Game.ItemsOf(player).EquipmentSnapshot()).Attributes;
        var lift = BuildFaces.Balance(attributes, (born.Strength + god, born.Dexterity + god, born.Intelligence + god), wearer.Balance);
        if (lift != wearer.Balance) Lift(player, wearer, lift);
    }

    /// <summary>Attributes count only as the server's standing stats: they end when another object, or none, is the one given.</summary>
    static void Lift(Player player, Wearer wearer, (int Strength, int Dexterity, int Intelligence) lift)
    {
        object given = new();
        (wearer.Balance, wearer.BalanceGiven) = (lift, given);
        Game.GainStandingStats(player, [(Stat.AdditionalStrength, lift.Strength), (Stat.AdditionalDexterity, lift.Dexterity), (Stat.AdditionalIntelligence, lift.Intelligence)],
            () => ReferenceEquals(wearer.BalanceGiven, given));
    }

    /// <summary>These Hollow Faces are awake and no others. Those that already are go on as they were.</summary>
    void Hold(Player player, Wearer wearer, int[] faces)
    {
        Hollow[] had = wearer.Constant;
        if (had.Length == faces.Length && had.All(h => faces.Contains(h.Face))) return;
        Hollow[] kept = [.. had.Where(h => faces.Contains(h.Face))], begun = [.. faces.Where(f => !kept.Any(h => h.Face == f)).Select(f => new Hollow(f, RowOf(ItemRows.Faces[f].Buff)))];
        wearer.Constant = [.. kept, .. begun];
        if (!player.LeavingArea)
            foreach (Hollow gone in had.Except(kept))
                if (gone.Row != ushort.MaxValue) player.Area.Buffs.Clear(player.Id, gone.Row, player.Id);
        foreach (Hollow hollow in begun)
        {
            if (hollow.Row != ushort.MaxValue) player.Area.Buffs.Set(player.Id, new Buff(hollow.Row, player.Id));
            if (ItemRows.Faces[hollow.Face].Stats is { Length: > 0 } stats)
                Game.GainStandingStats(player, [.. stats.Select(s => (Stat.Of(s.Stat), s.Value))], () => Array.IndexOf(wearer.Constant, hollow) >= 0);
        }
        if (wearer.Balance != default && !wearer.Awake(FaceId.Balance)) Lift(player, wearer, default);
        Game.MarkPlayerStats(player, PlayerStatStep.Sources);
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
        if (Of(player) is not { Any: true } wearer) return stats;
        Dictionary<uint, int> own = new(stats);
        if (wearer.Faces is not null) wearer.Own.AddStats((stat, value) => own[stat] = own.GetValueOrDefault(stat) + value);
        BuildFaces.AddStats(player, own, wearer.Awake);
        return own;
    }

    internal void SkillStats(Player player, ushort skill, int effect, int level, int quality, Item gem, Item host, Dictionary<uint, int> own)
    {
        if (Of(player) is { Any: true } wearer) BuildFaces.AddSkillStats(player, effect, own, wearer.Awake);
    }

    internal bool? Cast(Player player, string? effect, ushort skill, (int X, int Y) from, Func<bool> current)
    {
        if (Of(player) is { } wearer && wearer.Awake(FaceId.Meteor)) BuildFaces.Leapt(player, skill, current, () => Meteor(player, wearer));
        return null;
    }

    static bool Meteor(Player player, Wearer wearer)
    {
        double now = Game.ProjectileWorldTime(player);
        if (!wearer.Awake(FaceId.Meteor) || now - wearer.MeteorAt < BuildFaces.MeteorCooldown && now >= wearer.MeteorAt) return false;
        wearer.MeteorAt = now;
        return true;
    }

    internal void Slain(KillContext kill)
    {
        if (kill.PlayerKill && Of(kill.Player) is { } wearer && wearer.Awake(FaceId.Contagion)) BuildFaces.SpreadBleeding(kill);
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
        if (wearer.Awake(FaceId.Bulwark)) damage = Math.Max(0, damage - (int)((long)BuildFaces.HighestPool(player) * BuildFaces.BulwarkPercent / 100));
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

    internal async Task Killed(MonsterKill kill)
    {
        if (kill.Monster.VarietyId.StartsWith(ItemRows.Keeper, StringComparison.Ordinal)) await Girdle.Awaken(kill.Player);
        if (Of(kill.Player) is not { Faces: not null } wearer) return;
        (double seconds, bool changed) = wearer.Own.Killed();
        if (seconds > 0)
            for (double old = wearer.Longer; ;)
            {
                double seen = Interlocked.CompareExchange(ref wearer.Longer, old + seconds, old);
                if (seen == old) break;
                old = seen;
            }
        if (changed) Game.MarkPlayerStats(kill.Player, PlayerStatStep.Sources);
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
        {
            if (player.Closed || player.LeavingArea) continue;
            End(player, wearer);
            Hold(player, wearer, []);
        }
    }
}
