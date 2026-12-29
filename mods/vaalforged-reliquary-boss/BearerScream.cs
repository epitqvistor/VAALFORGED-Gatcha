namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>Server to client: her scream begins now at this cell with the breath she draws; <see cref="Direction"/> is where the beam starts, an angle in cells, and
/// <see cref="Side"/> which way it goes round, 1 or -1. X = 0: it has ended.</summary>
public sealed record BearerScream(int X, int Y, double Direction, int Side);

/// <summary>How her beam moves, the same for both halves and for the clips (swept() in art-src/scream_effect.py).</summary>
public static class ScreamPath
{
    public const double Opens = 1.6, Moves = 1.95, Ramp = .4, Speed = 50, Total = 220, Shuts = 6.8, Seconds = 10.2, HalfMetres = 1.3, FarMetres = 23.4;
    /// <summary>It comes out of a mouth: up to here it is narrower.</summary>
    public const double NearMetres = 3.4, NearHalf = .7;
    const double Turns = Total / Speed + Ramp;

    /// <summary>How far it has turned, in degrees, <paramref name="t"/> seconds after she began to draw breath.</summary>
    public static double Angle(double t)
    {
        double u = t - Moves, k = Speed / Ramp / 2;
        return u <= 0 ? 0 : u < Ramp ? k * u * u : u < Turns - Ramp ? Speed * (u - Ramp / 2) : Total - k * Math.Pow(Math.Max(0, Turns - u), 2);
    }

    /// <summary>Metres from a place to the beam; 0 inside it.</summary>
    public static double Away(BearerScream scream, double t, double x, double y)
    {
        double dx = (x - scream.X) / LightPath.CellsPerMetre, dy = (y - scream.Y) / LightPath.CellsPerMetre, r = Math.Sqrt(dx * dx + dy * dy);
        double off = Math.Atan2(dy, dx) - scream.Direction - scream.Side * Angle(t) * Math.PI / 180, ahead = r * Math.Cos(off);
        double beyond = ahead - Math.Clamp(ahead, 0, FarMetres), across = Math.Max(0, Math.Abs(r * Math.Sin(off)) - HalfMetres);
        return Math.Sqrt(across * across + beyond * beyond);
    }
}
