namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>
/// The scene seen through a part of the game's own screen. The overlay cannot draw under it, so that part is made nearly black and the scene's
/// light is laid over it: each point gets the scene's colour at full strength and is as opaque as that colour is bright. Dark points change
/// nothing, so the game's text stays clear.
/// </summary>
static class Glass
{
    /// <summary>The login window is frosted glass: a sharp picture of the scene and a soft one over it, in 256ths, on a warm black.</summary>
    public const int Sharp = 51, Soft = 72, Clear = 255;
    public const uint Black = 0x000000FFu, WarmBlack = 0x040302FFu, GameWindow = 0x000000C8u;
    /// <summary>The soft picture is this many times smaller; the graphics card stretches it.</summary>
    public const int Step = 4;

    /// <summary>Fills <paramref name="into"/> (width x height, RGBA) from the part of the picture that starts at x, y.</summary>
    public static void Fill(byte[] picture, int pictureWidth, int x, int y, int width, int height, int through, byte[] into)
    {
        for (int row = 0, to = 0; row < height; row++)
            for (int from = ((y + row) * pictureWidth + x) * 4, end = from + width * 4; from < end; from += 4, to += 4)
                Point(into, to, picture[from], picture[from + 1], picture[from + 2], through);
    }

    static void Point(byte[] into, int to, int r, int g, int b, int through)
    {
        int bright = Math.Max(r, Math.Max(g, b)), most = Math.Max(1, bright);
        into[to] = (byte)(r * 255 / most); into[to + 1] = (byte)(g * 255 / most); into[to + 2] = (byte)(b * 255 / most);
        into[to + 3] = (byte)((bright * through + 128) >> 8);
    }

    public static int Small(int size) => (size + Step - 1) / Step;

    /// <summary>The same part, blurred by about nine points: <see cref="Small"/>(width) x <see cref="Small"/>(height) points.</summary>
    public static void FillSoft(byte[] picture, int pictureWidth, int x, int y, int width, int height, int through, byte[] into)
    {
        int w = Small(width), h = Small(height);
        int[] a = new int[w * h * 3], b = new int[a.Length];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                for (int c = 0; c < 3; c++)
                {
                    int sum = 0;
                    for (int k = 0; k < 4; k++) sum += picture[((y + Math.Min(height - 1, j * Step + 1 + (k >> 1))) * pictureWidth + x + Math.Min(width - 1, i * Step + 1 + (k & 1))) * 4 + c];
                    a[(j * w + i) * 3 + c] = sum * 16; // 64ths, so that rounding does not show
                }
        for (int pass = 0; pass < 2; pass++) { Blur(a, b, w, h, 3, w * 3); Blur(b, a, h, w, w * 3, 3); }
        for (int i = 0; i < w * h; i++) Point(into, i * 4, (a[i * 3] + 32) >> 6, (a[i * 3 + 1] + 32) >> 6, (a[i * 3 + 2] + 32) >> 6, through);
    }

    /// <summary>The mean of five neighbours along lines of <paramref name="length"/> points.</summary>
    static void Blur(int[] from, int[] to, int length, int lines, int next, int line)
    {
        for (int l = 0; l < lines; l++)
            for (int c = 0; c < 3; c++)
            {
                int start = l * line + c, sum = 0;
                int At(int i) => from[start + Math.Clamp(i, 0, length - 1) * next];
                for (int i = -2; i < 2; i++) sum += At(i);
                for (int i = 0; i < length; i++) { sum += At(i + 2); to[start + i * next] = sum / 5; sum -= At(i - 2); }
            }
    }
}
