using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The large pictures of the lands. Each is unpacked beside the game when it is first wanted, and all are given back when the window closes.</summary>
sealed class LandPictures(Func<string, string> file, Action<string> warn)
{
    readonly Dictionary<string, OverlayTextureHandle> _there = [];
    readonly Dictionary<string, Task<(string Name, int W, int H, byte[] Rgba)[]>> _coming = [];

    /// <summary>The picture when it is there; otherwise it is on its way.</summary>
    internal OverlayTextureHandle Get(string name)
    {
        if (_there.TryGetValue(name, out OverlayTextureHandle found)) return found;
        string from = name.Split(' ')[0];   // "world lit 2" comes with "world"
        if (!_coming.ContainsKey(from) && !_there.ContainsKey(from)) { string path = file(from + ".jpg"); _coming[from] = Task.Run(() => Open(from, path)); }
        return default;
    }

    /// <summary>Whether there is nothing more to wait for: the picture is there, or it cannot be opened.</summary>
    internal bool Settled(string name) { Get(name); return _there.ContainsKey(name); }

    /// <summary>Once a frame: hands what is unpacked to the graphics card.</summary>
    internal void Step(IOverlayService overlay)
    {
        foreach ((string name, var task) in _coming)
        {
            if (!task.IsCompleted) continue;
            _coming.Remove(name);
            if (task.Exception is { } error) { warn($"{name}: {error.GetBaseException().Message}"); _there[name] = default; return; }
            foreach (var (part, w, h, rgba) in task.Result) _there[part] = overlay.CreateOrUpdateTexture((uint)w, (uint)h, rgba);
            return;
        }
    }

    internal void Release(IOverlayService overlay)
    {
        _coming.Clear();   // what is still being unpacked is thrown away with its task
        foreach (OverlayTextureHandle picture in _there.Values) if (picture.IsValid) overlay.DestroyTexture(picture);
        _there.Clear();
    }

    static (string, int, int, byte[])[] Open(string name, string path)
    {
        byte[] packed = File.ReadAllBytes(path);
        (int w, int h) = Size(packed);
        byte[] rgba = new byte[w * h * 4];
        new Jpeg().Decode(packed, 0, packed.Length, w, h, rgba);
        for (int i = 3; i < rgba.Length; i += 4) rgba[i] = 255;
        if (!name.EndsWith("world")) return [(name, w, h, rgba)];
        // On the picture of the world each land lights up under the mouse: a bright oval of the same picture.
        float k = w / 1920f;
        return [(name, w, h, rgba), .. Realm.Lands.Select((land, i) =>
        {
            int wide = (int)(860 * k), high = (int)(520 * k), left = (int)((land.X - 430) * k), top = (int)((land.Y - 260) * k);
            byte[] lit = new byte[wide * high * 4];
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++)
            {
                float dx = (x + .5f) / wide * 2 - 1, dy = (y + .5f) / high * 2 - 1, a = Math.Clamp((1 - MathF.Sqrt(dx * dx + dy * dy)) / .65f, 0, 1);
                int px = left + x, py = top + y, to = (y * wide + x) * 4, from = (py * w + px) * 4;
                if (a <= 0 || px < 0 || py < 0 || px >= w || py >= h) continue;
                for (int c = 0; c < 3; c++) lit[to + c] = (byte)Math.Min(255, rgba[from + c] * 1.75f);
                lit[to + 3] = (byte)(a * 255);
            }
            return ($"{name} lit {i}", wide, high, lit);
        })];
    }

    static (int W, int H) Size(byte[] f)
    {
        for (int at = 2; at + 9 < f.Length; at += 2 + (f[at + 2] << 8 | f[at + 3]))
            if (f[at] == 0xFF && f[at + 1] == 0xC0) return (f[at + 7] << 8 | f[at + 8], f[at + 5] << 8 | f[at + 6]);
        throw new InvalidDataException("not a picture this mod can open");
    }
}
