using GameServer.Core.World;

namespace Vaalytics.Mods.ReliquaryItems;

/// <summary>
/// The Faces with rules that the game does not have. This is what they remember of one wearer; EightFaces asks it from the server's
/// events. Calls come from the area's frame and
/// from its combat, so everything is done under one lock and nothing here calls the server.
/// </summary>
internal sealed class OwnFaces(Random random)
{
    internal const int WandererMost = 100, AvariceEach = 10, AvariceMost = 300, GrudgeMore = 120, GrudgeLess = 20, HourglassEach = 3, HourglassMost = 60,
        PendulumMore = 80, PendulumLess = 50, TwinMore = 150, DieSides = 6, DebtPercent = 50, EchoPercent = 30, EchoMost = 10;
    internal const double HourglassSeconds = 20, DebtSeconds = 4, BreathSeconds = 60;
    const double SameHitSeconds = 0.1, LongestStep = 8;

    readonly Lock _lock = new();
    readonly bool[] _looks = new bool[ItemRows.Faces.Length];
    (double X, double Y)? _at;
    double _steps, _stepsSpent, _spentAt = double.NegativeInfinity, _swing, _debt, _owed, _owedRate, _owedPart, _heard, _echo;
    long _breathAt = long.MinValue;
    int _avarice, _hourglass;
    bool _guards, _twinStrikes;
    double _twinAt = double.NegativeInfinity;
    SpawnedMonster? _grudge;

    internal double Owed { get { lock (_lock) return _owed; } }
    internal double Echo { get { lock (_lock) return _echo; } }

    /// <summary>Other Faces look upon the wearer, or none: what the last ones gathered is settled.</summary>
    internal void Turned(int[] faces)
    {
        lock (_lock)
        {
            if (_debt > 0)
            {
                _owed += _debt * DebtPercent / 100;
                _owedRate = _owed / DebtSeconds;
            }
            if (_heard > 0) _echo = _heard * EchoPercent / 100;
            (_debt, _heard, _steps, _swing, _avarice, _hourglass, _guards, _twinStrikes) = (0, 0, 0, 0, 0, 0, false, false);
            Array.Clear(_looks);
            foreach (int face in faces) _looks[face] = true;
        }
    }

    /// <summary>The Reliquary rests: nothing is owed and nothing repeats.</summary>
    internal void Forget()
    {
        lock (_lock) (_owed, _echo, _grudge, _at) = (0, 0, null, null);
    }

    /// <summary>One frame. The Life to lose in it, and whether the stats of <see cref="AddStats"/> changed.</summary>
    internal (uint Life, bool Changed) Tick(double seconds, (double X, double Y) at)
    {
        lock (_lock)
        {
            if (_looks[FaceId.Wanderer] && _at is { } from)
                _steps += Math.Min(LongestStep, Math.Sqrt((at.X - from.X) * (at.X - from.X) + (at.Y - from.Y) * (at.Y - from.Y)));
            _at = at;
            bool changed = false;
            if (_looks[FaceId.Pendulum] && (_swing += seconds) >= 1) { _swing -= 1; _guards = !_guards; changed = true; }
            if (_owed <= 0) return (0, changed);
            double pays = Math.Min(_owed, _owedRate * seconds);
            _owed -= pays; _owedPart += pays;
            uint whole = (uint)_owedPart; _owedPart -= whole;
            return (whole, changed);
        }
    }

    /// <summary>The stats of the Faces whose strength moves while they look.</summary>
    internal void AddStats(Action<uint, int> add)
    {
        lock (_lock)
        {
            int more = Math.Min(HourglassMost, _hourglass * HourglassEach);
            if (_looks[FaceId.Pendulum])
            {
                if (_guards) add(Stat.DamageTakenPlusPctFinal, -PendulumLess);
                else more += PendulumMore;
            }
            if (more > 0) add(Stat.WeaponTreeDamagePlusPctFinalInMainHand, more);
            if (_avarice > 0) add(Stat.BaseItemFoundRarityPlusPct, Math.Min(AvariceMost, _avarice * AvariceEach));
        }
    }

    /// <summary>A kill; the seconds for which the Faces stay longer, and whether stats changed.</summary>
    internal (double Seconds, bool Changed) Killed()
    {
        lock (_lock)
        {
            _debt *= 0.9; _owed *= 0.9;
            bool changed = false;
            if (_looks[FaceId.Avarice] && _avarice * AvariceEach < AvariceMost) { _avarice++; changed = true; }
            if (!_looks[FaceId.Hourglass]) return (0, changed);
            if (_hourglass * HourglassEach < HourglassMost) { _hourglass++; changed = true; }
            return (1, changed);
        }
    }

    /// <summary>A monster hit the wearer. True when stats changed.</summary>
    internal bool HitBy(SpawnedMonster monster)
    {
        lock (_lock)
        {
            _grudge = monster;
            if (_avarice == 0) return false;
            _avarice = 0;
            return true;
        }
    }

    /// <summary>What a rolled Hit on the monster is multiplied by.</summary>
    internal double HitFactor(SpawnedMonster monster, double damage, double now)
    {
        lock (_lock)
        {
            double factor = 1;
            if (_looks[FaceId.Wanderer])
            {
                // All that one swing hits is the same Hit.
                if (Math.Abs(now - _spentAt) > SameHitSeconds) (_stepsSpent, _steps, _spentAt) = (Math.Min(WandererMost, _steps), 0, now);
                factor *= 1 + _stepsSpent / 100;
            }
            if (_looks[FaceId.Grudge])
                factor *= ReferenceEquals(monster, _grudge) ? 1 + GrudgeMore / 100d : 1 - GrudgeLess / 100d;
            if (_looks[FaceId.Twin])
            {
                if (Math.Abs(now - _twinAt) > SameHitSeconds) (_twinStrikes, _twinAt) = (!_twinStrikes, now);
                if (!_twinStrikes) factor *= 1 + TwinMore / 100d;
            }
            if (_looks[FaceId.Die])
                factor *= random.Next(DieSides) switch { 0 => 0, DieSides - 1 => DieSides, _ => 1 };
            if (_echo > 0 && damage > 0 && factor > 0)
            {
                factor += Math.Min(EchoMost, _echo / damage);
                _echo = 0;
            }
            return factor;
        }
    }

    /// <summary>What a Hit of the wearer took.</summary>
    internal void Dealt(double damage) { lock (_lock) if (_looks[FaceId.Echo]) _heard += damage; }

    /// <summary>What of a monster's Hit reaches the wearer, and whether the Last Breath was drawn.</summary>
    internal (int Damage, bool Breath) Taken(int damage, bool kills, long milliseconds)
    {
        lock (_lock)
        {
            if (_looks[FaceId.Debt]) { _debt += damage; return (0, false); }
            if (!kills || !_looks[FaceId.Breath] || _breathAt != long.MinValue && milliseconds - _breathAt < BreathSeconds * 1000) return (damage, false);
            _breathAt = milliseconds;
            return (0, true);
        }
    }
}
