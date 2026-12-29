namespace Vaalytics.Mods.ReliquaryBoss;

/// <summary>A place on the floor, in cells.</summary>
internal readonly record struct Spot(double X, double Y)
{
    internal const double Cells = LightPath.CellsPerMetre;
    public static Spot operator +(Spot a, Spot b) => new(a.X + b.X, a.Y + b.Y);
    public static Spot operator -(Spot a, Spot b) => new(a.X - b.X, a.Y - b.Y);
    /// <summary>The place this many metres further in a direction (an angle in cells).</summary>
    internal Spot Along(double angle, double metres) => new(X + Math.Cos(angle) * metres * Cells, Y + Math.Sin(angle) * metres * Cells);
    internal double Metres(Spot to) => Math.Sqrt((X - to.X) * (X - to.X) + (Y - to.Y) * (Y - to.Y)) / Cells;
    internal double Angle(Spot to) => Math.Atan2(to.Y - Y, to.X - X);
    internal (int X, int Y) Cell => ((int)Math.Round(X), (int)Math.Round(Y));
}

/// <summary>What an attack hits. The effects are built with the same numbers (art-src/attacks.py; servertest compares them).</summary>
internal abstract record Shape
{
    internal abstract bool Has(Spot at);
}

/// <summary>A part of a disc: the whole one with <see cref="HalfDegrees"/> 180.</summary>
internal sealed record Cone(Spot From, double Angle, double HalfDegrees, double Metres) : Shape
{
    internal override bool Has(Spot at)
    {
        double r = From.Metres(at);
        return r <= Metres && (HalfDegrees >= 180 || r < .15 || Math.Abs(Math.IEEERemainder(From.Angle(at) - Angle, Math.Tau)) <= HalfDegrees * Math.PI / 180);
    }

    internal static Cone Circle(Spot at, double metres) => new(at, 0, 180, metres);
}

/// <summary>A straight piece of floor, from its near end (included) to its far end (not included), so that pieces in a row never hit twice.</summary>
internal sealed record Strip(Spot From, double Angle, double Metres, double HalfWidth) : Shape
{
    internal override bool Has(Spot at)
    {
        double dx = (at.X - From.X) / Spot.Cells, dy = (at.Y - From.Y) / Spot.Cells, cos = Math.Cos(Angle), sin = Math.Sin(Angle);
        double along = dx * cos + dy * sin;
        return along >= 0 && along < Metres && Math.Abs(dy * cos - dx * sin) <= HalfWidth;
    }
}

/// <summary>Several areas that hit as one: whoever stands in two of them is hit once.</summary>
internal sealed record Any(IReadOnlyList<Shape> Parts) : Shape
{
    internal override bool Has(Spot at) { foreach (var part in Parts) if (part.Has(at)) return true; return false; }
}

/// <summary>The whole floor round a middle, all but the islands.</summary>
internal sealed record AllBut(Spot Middle, double Metres, IReadOnlyList<Shape> Islands) : Shape
{
    internal override bool Has(Spot at)
    {
        if (Middle.Metres(at) > Metres) return false;
        foreach (var island in Islands) if (island.Has(at)) return false;
        return true;
    }
}

/// <summary>The four beams of the opened Reliquary at one moment, as wide at the wall as at the Reliquary.</summary>
internal sealed record Beams(Spot Middle, double First, double Metres) : Shape
{
    internal const int Count = 4;
    /// <summary>Which of them is nearest to a place, 0 to 3.</summary>
    internal int Index(Spot at) => ((int)Math.Round((Middle.Angle(at) - First) / (Math.Tau / Count)) % Count + Count) % Count;
    internal override bool Has(Spot at)
    {
        double r = Middle.Metres(at);
        return r <= Metres && r * Math.Abs(Math.Sin(Math.IEEERemainder(Middle.Angle(at) - First, Math.Tau / Count))) <= LightPath.HalfMetres;
    }
}
