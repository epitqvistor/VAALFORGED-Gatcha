using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The fire of the Reliquary's window: the bursts of a draw, and what is seen when the Thornbound Bride multiplies the rewards: her keeper looks
/// in from above out of its smoke, petals fall, and every reward burns with golden flame. Its pictures are light on black.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    /// <summary>Small clips as one picture each: how many frames in a row. LECE takes no picture wider or higher than 4096.</summary>
    static readonly (string Name, int Row)[] Bursts = [("surge", 8), ("wisps", 5)], HerFires = [("eyes", 8)];
    static readonly string[] HerPictures = ["cube_crown", "cube_petals", "cube_times"];
    const uint Bronze = 0xE6D8FF;
    const float CrownW = 589, CrownH = 331, CrownX = 960 - CrownW / 2, CrownY = -100, FaceY = 229; // where the eyes are in its picture

    sealed record Sheet(int W, int H, int Count, int Row, byte[] Pixels) { internal int Rows => (Count + Row - 1) / Row; }
    readonly Dictionary<string, Task<Sheet>> _sheetsComing = [];
    readonly Dictionary<string, (OverlayTextureHandle Picture, int W, int H, int Count, int Row)> _sheets = [];
    readonly Buffers _smokeBuffers = new() { Most = 14 };
    Movie? _smoke;
    OverlayTextureHandle _smokePicture, _slitPicture;
    /// <summary>The tear of the Hollow Omen: its pack is read with the window, its frames when a draw will need them.</summary>
    Task<FramePack>? _slitPack;
    Movie? _slit;

    void LoadFires(int times, CancellationToken stop)
    {
        foreach (var (name, row) in times > 1 ? [.. Bursts, .. HerFires] : Bursts)
        {
            string file = FileOf($"cube_{name}.bin");
            _sheetsComing[name] = Task.Run(() => SheetOf(new FramePack(file), row, stop), stop);
        }
        string tear = FileOf("cube_slit.bin"); _slitPack = Task.Run(() => new FramePack(tear), stop);
        if (times > 1) _smoke = new([new FramePack(FileOf("cube_gaze.bin"))], true, _smokeBuffers, 66, 60, finish: Shine);
    }

    static Sheet SheetOf(FramePack pack, int row, CancellationToken stop)
    {
        int w = pack.Width, h = pack.Height, rows = (pack.Count + row - 1) / row; byte[] all = new byte[w * row * h * rows * 4], one = new byte[w * h * 4]; Jpeg jpeg = new();
        for (int n = 0; n < pack.Count && !stop.IsCancellationRequested; n++)
        {
            pack.Decode(jpeg, n, one); Shine(one);
            for (int y = 0; y < h; y++) Buffer.BlockCopy(one, y * w * 4, all, ((n / row * h + y) * w * row + n % row * w) * 4, w * 4);
        }
        return new(w, h, pack.Count, row, all);
    }

    /// <summary>Light on black becomes light that lies over anything: as opaque as it is bright.</summary>
    static void Shine(byte[] rgba)
    {
        for (int i = 0; i < rgba.Length; i += 4)
        {
            int most = Math.Max(rgba[i], Math.Max(rgba[i + 1], rgba[i + 2]));
            if (most < 3) { rgba[i] = rgba[i + 1] = rgba[i + 2] = rgba[i + 3] = 0; continue; }
            rgba[i] = (byte)(rgba[i] * 255 / most); rgba[i + 1] = (byte)(rgba[i + 1] * 255 / most); rgba[i + 2] = (byte)(rgba[i + 2] * 255 / most); rgba[i + 3] = (byte)most;
        }
    }

    /// <summary>Hands one finished picture a frame to the graphics card. True when none is left and the smoke can begin.</summary>
    bool FiresReady(IClientContext context, CubeState cube)
    {
        foreach (var (name, coming) in _sheetsComing)
        {
            if (coming.Exception is { } error) { Fail(error.GetBaseException().Message); return false; }
            if (!coming.IsCompletedSuccessfully) continue;
            Sheet s = coming.Result;
            _sheets[name] = (context.Game.Overlay.CreateOrUpdateTexture((uint)(s.W * s.Row), (uint)(s.H * s.Rows), s.Pixels), s.W, s.H, s.Count, s.Row);
            _sheetsComing.Remove(name);
            return false;
        }
        if (_slitPack?.Exception is { } torn) { Fail(torn.GetBaseException().Message); return false; }
        if (_sheetsComing.Count > 0 || _slitPack is not { IsCompletedSuccessfully: true }) return false;
        if (cube.Times > 1 && HerPictures.FirstOrDefault(p => !_pictures.ContainsKey(p)) is { } next) { _cubeOwn.Add(next); Picture(next); return false; }
        _smoke?.Prepare();
        return _smoke is not { Ready: false };
    }

    void DropFires()
    {
        _cubeEnding.AddRange(_sheetsComing.Values.Where(t => !t.IsCompleted));
        _sheetsComing.Clear();
        foreach (var sheet in _sheets.Values) { OverlayTextureHandle picture = sheet.Picture; Drop(ref picture); }
        _sheets.Clear();
        if (_slitPack is { IsCompleted: false } reading) _cubeEnding.Add(reading);
        _slitPack = null;
        DropMovie(ref _smoke); Drop(ref _smokePicture); DropMovie(ref _slit); Drop(ref _slitPicture);
        _smokeBuffers.Clear();
    }

    /// <summary>A draw ends on the Hollow Omen: the tear's first frames are made while the light still runs.</summary>
    void PrepareSlit()
    {
        DropMovie(ref _slit); Drop(ref _slitPicture);
        if (_slitPack is { IsCompletedSuccessfully: true } pack) (_slit = new([pack.Result], false, _smokeBuffers, 0, 60, finish: Shine)).Prepare();
    }

    void StepSlit(IClientContext context, CubeScene scene, float seconds)
    {
        if (_slit is not { } slit || scene.Slit < 0) return;
        slit.Step(seconds, rgba => _slitPicture = context.Game.Overlay.CreateOrUpdateTexture((uint)slit.Width, (uint)slit.Height, rgba, _slitPicture));
        if (slit.Error is { } broken) Fail(broken);
    }

    /// <summary>The torn veil behind the cube.</summary>
    void DrawSlit(Fit fit, CubeScene scene)
    {
        if (scene.Slit < 0 || !_slitPicture.IsValid) return;
        float seen = scene.Board * _cubeShown, open = CubeScene.Smooth(0.1f, 0.4f, scene.Slit) * CubeScene.Smooth(1.75f, 1.2f, scene.Slit);
        fit.Image(Picture("cube_glow"), 960 - 700, CubeScene.MidY - 210, 1400, 420, 0.30f * open * seen, 0x2034C0);
        fit.Image(_slitPicture, 960 - 650, CubeScene.MidY - 160, 1300, 320, seen);
        OnBoard(fit, Picture("plate_cube"), 0, 0, CubeScene.BoardPoints, CubeScene.BoardPoints, open * seen); // the cube stands before it
    }

    /// <summary>The gifts: each a tile of its own that flares up out of the tear.</summary>
    void DrawCards(Fit fit, CubeScene scene)
    {
        foreach (CubeScene.Card c in scene.Cards)
        {
            if (c.In <= 0) continue;
            float come = CubeScene.Out(c.In), a = Math.Min(1, c.In * 3) * (1 - c.Gone) * scene.Board, white = MathF.Pow(1 - c.In, 1.6f), size = 0.80f + 0.20f * come + 0.10f * MathF.Sin(MathF.PI * c.In), y = c.Y + 14 * (1 - come);
            bool many = scene.Many(c.Tile);
            Glow(fit, c.X, y, 170, 0.34f * a, 0x2858D8);
            fit.Image(Picture("plate_medal"), c.X - 112.5f * size, y - 112.5f * size, 225 * size, 225 * size, a);
            if (!c.Taken)
            {
                DrawReward(fit, c.Tile, c.X, y - 3, 68 * size, a);
                if (c.Tile.Count > 1) Number(fit, c.Tile.Count, c.X + 54, y + 22, 21, a);
                if (many) DrawTimes(fit, scene.Times, c.X - 42, y + 47, 0.80f, a);
            }
            if (white > 0) { Glow(fit, c.X, y, 80 + 90 * come, 0.75f * white * a, 0x70BCFF); Glow(fit, c.X, y, 30 + 60 * come, white * a, 0xD8F2FF); }
            if (c.Flash < 1) BurstAt(fit, c.X, c.Y, c.Flash, false, scene.Board);
        }
    }

    /// <summary>The sign of the Hollow Omen: scorched iron whose cracks glow and fade like breath, and flare as the light takes hold.</summary>
    void DrawOmen(Fit fit, float x, float y, float size, float alpha, uint tint)
    {
        float time = _scene?.Time ?? 0, breath = 0.5f + 0.5f * MathF.Sin(time * 2.1f), flicker = 0.08f * MathF.Sin(time * 13) * MathF.Sin(time * 7.3f);
        Glow(fit, x, y, 0.72f * size, (0.34f + 0.20f * breath + flicker) * alpha, tint == 0xFFFFFF ? 0x1420D0u : 0u);
        for (int hot = 0; hot < 2; hot++) fit.Image(Picture("cube_omen"), x - size / 2, y - size / 2, size, size, hot == 0 ? alpha : (0.12f + 0.55f * breath + flicker) * alpha, tint, hot / 2f, 0, (hot + 1) / 2f, 1);
    }

    void StepSmoke(IClientContext context, CubeScene scene, float seconds)
    {
        if (_smoke is not { } smoke || scene.Gaze < 0) return;
        smoke.Step(seconds, rgba => _smokePicture = context.Game.Overlay.CreateOrUpdateTexture((uint)smoke.Width, (uint)smoke.Height, rgba, _smokePicture));
        if (smoke.Error is { } broken) Fail(broken);
    }

    /// <summary>A colour on its way to white: the first flash keeps its colour, instead of a white plate.</summary>
    static uint Warmed(uint rgb, float white)
    {
        uint One(int shift) { uint c = rgb >> shift & 255; return (uint)(c + (255 - c) * white) << shift; }
        return One(16) | One(8) | One(0);
    }

    /// <summary>A frame of a small clip, and into the next one so far as the time has gone, so that it is smooth at any rate.</summary>
    void Fire(Fit fit, string name, float frame, bool loops, float x, float y, float w, float h, float alpha, uint rgb = 0xFFFFFF)
    {
        if (alpha <= 0 || !_sheets.TryGetValue(name, out var s) || !loops && frame >= s.Count) return;
        int n = (int)frame; float into = frame - n;
        void One(int i, float a)
        {
            if (loops) i %= s.Count; else if (i >= s.Count) return;
            float u = 1f / s.Row, v = 1f / ((s.Count + s.Row - 1) / s.Row), eu = 0.5f / (s.W * s.Row), ev = v * 0.5f / s.H;
            fit.Image(s.Picture, x, y, w, h, a * alpha, rgb, i % s.Row * u + eu, i / s.Row * v + ev, (i % s.Row + 1) * u - eu, (i / s.Row + 1) * v - ev);
        }
        One(n, into < 0.02f ? 1 : 1 - into * into); if (into >= 0.02f) One(n + 1, into * (2 - into));
    }

    /// <summary>Her keeper. Out of its smoke the horned head leans in before the board, opens its eyes and lights the rewards; then it draws back, and
    /// only its horns and its smoke are seen behind the board as long as she multiplies.</summary>
    void DrawKeeper(Fit fit, CubeScene scene, bool before)
    {
        float g = scene.Gaze, seen = scene.Board * _cubeShown;
        if (g < 0 || seen <= 0) return;
        float breath = MathF.Sin(scene.Time * 1.1f), leaves = CubeScene.Even(1.75f, 2.45f, g);
        if (!before)
        {
            float stays = CubeScene.Smooth(2.0f, 2.9f, g), size = 1.28f + 0.004f * breath, beat = 0.8f + 0.2f * MathF.Sin(scene.Time * 1.3f);
            fit.Image(_smokePicture, 360, -46, 1200, 340, seen, Bronze);
            Glow(fit, 960, 70, 330, 0.26f * beat * CubeScene.Smooth(0.10f, 0.62f, g) * seen, 0x2E5C9C);
            fit.Image(Picture("cube_crown"), 960 - CrownW / 2 * size, -128 + 22 * (1 - stays) - 1.6f * breath, CrownW * size, CrownH * size, stays * seen);
            fit.Image(_smokePicture, 360, -46, 1200, 340, 0.25f * seen, Bronze);
            return;
        }
        if (leaves >= 1) return;
        float come = CubeScene.Smooth(0.10f, 0.62f, g) * (1 - leaves), near = 1.18f + 0.16f * CubeScene.Out(Math.Clamp((g - 0.10f) / 0.9f, 0, 1)) - 0.10f * leaves + 0.004f * breath, y = 206 - 30 * (1 - CubeScene.Out(Math.Clamp((g - 0.10f) / 0.75f, 0, 1))) - 46 * leaves + 1.6f * breath;
        Glow(fit, 960, y + 6, 400, 0.80f * come * seen, 0x04060C); Glow(fit, 960, y, 300, 0.60f * come * seen, 0x04060C);
        fit.Image(Picture("cube_crown"), 960 - CrownW / 2 * near, y - FaceY * near, CrownW * near, CrownH * near, come * seen);
        fit.Image(_smokePicture, 360, y - 110, 1200, 340, 0.45f * come * seen, Bronze);
        float open = CubeScene.Smooth(0.40f, 0.58f, g) + 0.28f * MathF.Exp(-MathF.Pow((g - 0.60f) / 0.07f, 2)), high = 100 * near * Math.Max(0, open * scene.Blink * (1 - CubeScene.Smooth(0, 0.7f, leaves)));
        if (open <= 0.01f || high <= 0) return;
        float flare = MathF.Exp(-MathF.Pow((g - 0.62f) / 0.16f, 2)), burn = 0.85f + 0.15f * MathF.Sin(scene.Time * 2.1f), a = open * come * seen;
        Glow(fit, 960, y, (190 + 120 * flare) * near, (0.26f * burn + 0.16f * flare) * a, 0x2A6CFF);
        Fire(fit, "eyes", scene.Time * 30 % 48, true, 960 - 100 * near, y - high * 0.59f, 200 * near, high, Math.Min(1, open) * come * seen);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Glow(fit, 960 + side * 25 * near, y, (60 + 70 * flare) * near, (0.22f + 0.26f * flare) * a, 0x50A0FF);
    }

    /// <summary>x2 or x3 at the lower left of a reward.</summary>
    void DrawTimes(Fit fit, int times, float x, float y, float size, float alpha)
    {
        if (times < 2 || alpha <= 0) return;
        float w = 80 * size, h = 60 * size, row = times == 2 ? 0 : 0.5f;
        Glow(fit, x, y + 3 * size, 52 * size, 0.62f * alpha, 0x020814);
        fit.Image(Picture("cube_times"), x - w / 2, y - h / 2, w, h, alpha, 0xFFFFFF, 0, row, 1, row + 0.5f);
    }

    /// <summary>What a draw throws off: the tile that bursts, the light that streams into the cube, the ring from the cube, the wisps on the shelf.</summary>
    void DrawBursts(Fit fit, CubeScene scene)
    {
        float board = scene.Board;
        for (int i = 0; i < CubeScene.Places; i++)
            if (scene.Flash(i) is < 1 and var t)
            {
                var (x, y) = CubeScene.At(i);
                if (scene.Lighting(i)) Glow(fit, x, y, CubeScene.Radius(i) * 1.7f, 0.5f * MathF.Sin(MathF.PI * Math.Clamp((t - 0.2f) / 0.8f, 0, 1)) * board, 0x3C9CFF);
                else BurstAt(fit, x, y, t, scene.Offer(i).Look == "o", board);
            }
        foreach (var (x, y, k) in scene.Pulls) DrawPull(fit, x, y, k, board);
        if (scene.Surge < 1) Fire(fit, "surge", scene.Surge * 48, false, CubeScene.MidX - 260, CubeScene.MidY - 260, 520, 520, 0.9f * board);
        if (scene.Wisp is { K: < 1 } wisp) Fire(fit, "wisps", wisp.K * 48, false, wisp.X - 380, CubeScene.OnRack(0).Y - 75, 760, 150, 0.85f * board);
    }

    /// <summary>Light wells up from the middle of a socket and its rim flares up. That of the Hollow Omen is red.</summary>
    void BurstAt(Fit fit, float x, float y, float t, bool red, float board)
    {
        float rim = CubeScene.Smooth(0, 0.08f, t) * MathF.Pow(1 - t, 1.5f) * board; int near = Enumerable.Range(0, CubeScene.Places).MinBy(i => Apart(CubeScene.At(i), (x, y)));
        if (Apart(CubeScene.At(near), (x, y)) < 30) { Shine(fit, near, rim, red ? 0x5058FFu : 0xFFFFFFu); if (red) Shine(fit, near, rim, 0x3038FF); }
        float swell = CubeScene.Out(Math.Min(1, t / 0.16f)), fade = MathF.Pow(1 - Math.Clamp((t - 0.05f) / 0.4f, 0, 1), 1.6f) * board;
        Glow(fit, x, y, 95 + 65 * swell, 0.55f * fade, red ? 0x1828E0u : 0x3C9CFFu); Glow(fit, x, y, 50 + 45 * swell, 0.90f * fade, red ? 0x5070FFu : 0xA8DCFFu); Glow(fit, x, y, 26 + 22 * swell, 0.9f * fade, red ? 0xC8D8FFu : 0xFFFFFFu);
    }

    void DrawPull(Fit fit, float x, float y, float along, float board)
    {
        if (along is <= 0 or >= 1) return;
        float dx = CubeScene.MidX - x, dy = CubeScene.MidY - y, far = MathF.Sqrt(dx * dx + dy * dy), fine = 3.4f * Math.Max(1, far / 235);
        for (int s = 0; s < 7; s++)
        {
            float late = s * 0.045f, head = CubeScene.InOut(Math.Clamp((along - late) / 0.68f, 0, 1)), tail = CubeScene.InOut(Math.Clamp((along - late - 0.24f) / 0.68f, 0, 1)), bow = (s - 3) * 24 + 9 * MathF.Sin(s * 2.4f);
            for (float at = tail; at < head; at += fine / far)
            {
                float side = bow * MathF.Sin(at * MathF.PI) + (s - 3) * 15 * (1 - at), k = (at - tail) / Math.Max(0.001f, head - tail), px = x + dx * at - dy / far * side, py = y + dy * at + dx / far * side;
                Glow(fit, px, py, 6 + 15 * k, 0.20f * k * board, 0x60A8FF); Glow(fit, px, py, 2.5f + 5.5f * k, 0.62f * k * board, 0xD6F1FF);
            }
        }
    }

    void DrawPetals(Fit fit, CubeScene scene)
    {
        foreach (ref readonly CubeScene.Petal p in scene.Petals)
        {
            if (p.Life <= 0) continue;
            float a = Math.Clamp(p.Age * 5, 0, 1) * Math.Clamp((p.Life - p.Age) * 1.4f, 0, 1) * scene.Board, r = p.Size, turn = ((p.Turn + p.Spin * p.Age) % 8 + 8) % 8; int n = (int)turn;
            fit.Image(Picture("cube_petals"), p.X - r, p.Y - r, r * 2, r * 2, a, 0xE0E0E0, n / 8f, p.Kind / 4f, (n + 1) / 8f, (p.Kind + 1) / 4f);
        }
    }
}
