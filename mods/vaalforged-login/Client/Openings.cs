namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>A rectangle by its edges.</summary>
readonly record struct Area(float Left, float Top, float Right, float Bottom)
{
    public bool Empty => Right <= Left || Bottom <= Top;
    public Area And(Area o) => new(Math.Max(Left, o.Left), Math.Max(Top, o.Top), Math.Min(Right, o.Right), Math.Min(Bottom, o.Bottom));
}

/// <summary>The overlay lies over the whole game, so the scene is drawn only where the game shows no window of its own.</summary>
static class Openings
{
    /// <summary>What is left of <paramref name="all"/> without the holes, as rectangles that do not overlap.</summary>
    public static List<Area> Without(Area all, IEnumerable<Area> holes)
    {
        List<Area> left = [all];
        foreach (Area hole in holes)
        {
            List<Area> next = [];
            foreach (Area a in left)
            {
                Area h = a.And(hole);
                if (h.Empty) { next.Add(a); continue; }
                Add(next, new(a.Left, a.Top, a.Right, h.Top));
                Add(next, new(a.Left, h.Bottom, a.Right, a.Bottom));
                Add(next, new(a.Left, h.Top, h.Left, h.Bottom));
                Add(next, new(h.Right, h.Top, a.Right, h.Bottom));
            }
            left = next;
        }
        return left;
    }

    static void Add(List<Area> to, Area a) { if (!a.Empty) to.Add(a); }

    /// <summary>The part of the picture that fills the screen without changing its proportions. What is too much goes at the bottom, behind the
    /// login window, or equally at both sides: the name plate stays whole. In shares of the picture.</summary>
    public static Area Cover(float width, float height, float pictureWidth, float pictureHeight)
    {
        float scale = Math.Max(width / pictureWidth, height / pictureHeight), u = width / scale / pictureWidth, v = height / scale / pictureHeight;
        return new((1 - u) / 2, 0, (1 + u) / 2, v);
    }
}
