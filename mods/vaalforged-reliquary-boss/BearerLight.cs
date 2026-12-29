namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>Server to client: the Reliquary's light starts now at this cell; <see cref="Direction"/> is where it points first, an angle in cells. X = 0: it has ended.
/// <see cref="Beams"/>: how many, evenly round the Reliquary.</summary>
public sealed record BearerLight(int X, int Y, double Direction, int Beams = 1);

/// <summary>How the light moves, the same for both halves and for the clip (angle() in art-src/effects.py).</summary>
public static class LightPath
{
    public const double CellsPerMetre = 9.2, SlowTurn = 8, FastTurn = 40, HalfMetres = .6, FarMetres = 24, Opens = 1.45, Shuts = 16.4, Seconds = 17.5, Glows = .62;

    /// <summary>How far the light has turned, in degrees, <paramref name="t"/> seconds after it came.</summary>
    public static double Angle(double t) => Way(t - 1.8, 7) - Way(t - 9.8, 6);

    /// <summary>How wide, in degrees, the floor still glows behind a beam: what it has passed over in the last <see cref="Glows"/> seconds. Below 0 while the light turns back.</summary>
    public static double Trail(double t) => Angle(t) - Angle(Math.Max(t - Glows, Math.Min(t, Opens)));

    static double Way(double u, double length)   // twice on each way it gathers speed and loses it again
    {
        double s = Turned(u, length), k = 4 * Math.PI / (length - .25);
        return (SlowTurn + FastTurn) / 2 * s - (FastTurn - SlowTurn) / 2 * Math.Sin(k * s) / k;
    }

    static double Turned(double u, double length) =>   // a quarter of a second to gather speed, the same to lose it
        u <= 0 ? 0 : u < .25 ? u * u / .5 : u < length - .25 ? u - .125
            : u < length ? length - .25 - (length - u) * (length - u) / .5 : length - .25;

    /// <summary>Metres from a place to the nearest part of the light; 0 inside it.</summary>
    public static double Away(BearerLight light, double t, double x, double y)
    {
        double dx = (x - light.X) / CellsPerMetre, dy = (y - light.Y) / CellsPerMetre, r = Math.Sqrt(dx * dx + dy * dy);
        double off = Math.IEEERemainder(Math.Atan2(dy, dx) - light.Direction - Angle(t) * Math.PI / 180, Math.Tau / Math.Max(1, light.Beams));
        double ahead = r * Math.Cos(off), beyond = ahead - Math.Clamp(ahead, 0, FarMetres), across = Math.Max(0, Math.Abs(r * Math.Sin(off)) - HalfMetres);
        return Math.Sqrt(across * across + beyond * beyond);
    }
}
