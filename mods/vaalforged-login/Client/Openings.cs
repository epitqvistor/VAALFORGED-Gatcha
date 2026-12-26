namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>A rectangle by its edges.</summary>
readonly record struct Area(float Left, float Top, float Right, float Bottom)
{
    public bool Empty => Right <= Left || Bottom <= Top;
    public Area And(Area o) => new(Math.Max(Left, o.Left), Math.Max(Top, o.Top), Math.Min(Right, o.Right), Math.Min(Bottom, o.Bottom));
}

/// <summary>What a control of the game's login screen is to the scene. Sizes are in the game's units, 1600 to the height of the screen.</summary>
enum Part
{
    /// <summary>Only holds others: look at what is in it.</summary>
    Holder,
    /// <summary>The game's own logo: the film covers it and has its own.</summary>
    Logo,
    /// <summary>A line of text on the bare background, such as the version: the scene shows behind it.</summary>
    Text,
    /// <summary>A window or button that has to stay visible.</summary>
    Window,
}

static class Parts
{
    /// <summary>The game keeps its logo in a Picture beside the login window; the league's part of it is a big control inside that Picture.</summary>
    public static Part Of(string type, float x, float y, float width, float height, float screenWidth, float screenHeight, bool besideLogin)
    {
        if (besideLogin && type == "Picture") return Part.Logo;
        if (width < 2 || height < 2 || (width >= screenWidth * 0.9f && height >= screenHeight * 0.9f) || Strip(x, y, width, height)) return Part.Holder;
        if (type == "Control" && x < 40 && y > screenHeight * 0.75f && y + height > screenHeight * 0.93f && width < screenWidth * 0.3f) return Part.Text; // the lines about connecting
        return type == "Label" && height < 80 ? Part.Text : Part.Window;
    }

    /// <summary>The bar in the top left corner that holds the language flags. The flags stay visible, the bar does not.</summary>
    public static bool Strip(float x, float y, float width, float height) => x < 40 && y < 40 && height < 100 && width > height * 3;

    /// <summary>One of the flags: it has no frame outside its own rectangle.</summary>
    public static bool Flag(float y, float width, float height) => y < 40 && height < 100 && width < 100;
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
