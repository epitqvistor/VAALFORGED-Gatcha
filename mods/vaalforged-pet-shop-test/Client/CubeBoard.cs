using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The board of the Reliquary: one forged plate whose light changes. The overlay can only lay pictures over each other, so the plate lies there
/// by the lamps of rest and of a draw, and above it the light of the cube, of every socket and of the gold (see GoldField).
/// </summary>
public sealed partial class PetShopTestClientMod
{
    static readonly string[] BoardPictures = ["plate_cube", "plate_dim", "plate_glow", "plate_light", "plate_medal", "plate_rest", "plate_shadow", "plate_shelf", "plate_shelf_light", "plate_shelf_shadow"];
    const int TurnX = 407, TurnY = 385, LightSize = 420;

    GoldField? _gold;
    Task<GoldField>? _goldComing;
    Task? _goldWork;
    readonly byte[][] _goldBoard = [[], []], _goldAir = [[], []];
    int _goldNext;
    bool _goldSeen, _goldFresh;
    OverlayTextureHandle _goldPicture, _airPicture, _pourPicture;
    Movie? _pour;
    int _pourOf = -1;
    readonly float[] _rims = new float[CubeScene.Places];
    /// <summary>Where the seen part of a reward's picture is, and the radius of a socket that it fills.</summary>
    Dictionary<string, (float X, float Y, float Fills)> _fits = [];

    void LoadBoard(CancellationToken stop)
    {
        string gold = FileOf("plate_gold.bin"), fits = FileOf("plate_fits.bin");
        _goldComing = Task.Run(() =>
        {
            Dictionary<string, (float, float, float)> found = new(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadLines(fits))
                if (line.Split('\t') is [var name, var x, var y, var r]) found[name] = (float.Parse(x, CultureInfo.InvariantCulture), float.Parse(y, CultureInfo.InvariantCulture), float.Parse(r, CultureInfo.InvariantCulture));
            GoldField field = new(gold);
            for (int i = 0; i < 2 && !stop.IsCancellationRequested; i++) { _goldBoard[i] = new byte[GoldField.Size * GoldField.Size * 4]; _goldAir[i] = new byte[GoldField.AirSize * GoldField.AirSize * 4]; }
            _fits = found;
            return field;
        }, stop);
        (_goldSeen, _goldFresh, _goldNext) = (false, false, 0);
    }

    bool BoardReady()
    {
        if (_goldComing?.Exception is { } error) { Fail(error.GetBaseException().Message); return false; }
        if (_goldComing is { IsCompletedSuccessfully: true } done) (_gold, _goldComing) = (done.Result, null);
        return _gold is not null;
    }

    void DropBoard()
    {
        _cubeEnding.AddRange(new[] { _goldComing, _goldWork }.OfType<Task>().Where(t => !t.IsCompleted));
        (_goldComing, _goldWork, _gold) = (null, null, null);
        DropMovie(ref _pour); _pourOf = -1; _fits = [];
        Drop(ref _goldPicture); Drop(ref _airPicture); Drop(ref _pourPicture);
        for (int i = 0; i < 2; i++) (_goldBoard[i], _goldAir[i]) = ([], []);
    }

    /// <summary>A draw is answered: the pictures of its pour are made while the gold still runs.</summary>
    void PreparePour(CubeState state, bool quick)
    {
        DropMovie(ref _pour); _pourOf = -1;
        if (state.Event != 2 || state.Gifts.Length > 0 || _gold is null) return;
        int place = state.Rare.Length > 0 ? state.RareHit : state.Hit;
        if (!_cubePacks.TryGetValue($"pour{place}", out FramePack? pack)) return;
        byte[] cover = _gold.Patches[place].Cover;
        _pour = new([pack], false, _smokeBuffers, 0, (int)(60 * CubeScene.PourPace(quick && state.Rare.Length == 0)), finish: rgba => { for (int i = 0; i < cover.Length; i++) rgba[i * 4 + 3] = cover[i]; });
        _pourOf = place; _pour.Prepare();
    }

    void StepBoard(IClientContext context, CubeScene scene, float seconds)
    {
        if (_pour is { } pour)
        {
            if (scene.Pour >= 0 && scene.PourAt == _pourOf) pour.Step(seconds, rgba => _pourPicture = context.Game.Overlay.CreateOrUpdateTexture((uint)pour.Width, (uint)pour.Height, rgba, _pourPicture)); else pour.Prepare();
            if (pour.Error is { } broken) { Fail(broken); return; }
        }
        if (_gold is not { } gold) return;
        bool wanted = scene.Gold is not null; float board = scene.Board;
        for (int i = 0; i < _rims.Length; i++) { _rims[i] = scene.Burns(i); wanted |= _rims[i] > 0; }
        if (_goldWork is { } work)
        {
            if (!work.IsCompleted) return;
            _goldWork = null;
            if (work.Exception is { } error) { Fail(error.GetBaseException().Message); return; }
            _goldPicture = context.Game.Overlay.CreateOrUpdateTexture(GoldField.Size, GoldField.Size, _goldBoard[_goldNext], _goldPicture);
            _airPicture = context.Game.Overlay.CreateOrUpdateTexture(GoldField.AirSize, GoldField.AirSize, _goldAir[_goldNext], _airPicture);
            _goldNext = 1 - _goldNext; _goldSeen = _goldFresh;
        }
        if (!wanted || board <= 0) { _goldSeen = false; return; }
        int into = _goldNext; _goldFresh = true;
        GoldField.Moment now = new(scene.Gold, scene.Gold?.T ?? 0, scene.Gold?.Still ?? 0, [.. _rims], scene.Time);
        _goldWork = Task.Run(() => gold.Paint(now, _goldBoard[into], _goldAir[into]));
    }

    void OnBoard(Fit fit, OverlayTextureHandle picture, float x, float y, float w, float h, float alpha, uint rgb = 0xFFFFFF, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1) =>
        fit.Image(picture, CubeScene.Board0X + x * CubeScene.Point, CubeScene.Board0Y + y * CubeScene.Point, w * CubeScene.Point, h * CubeScene.Point, alpha, rgb, u0, v0, u1, v1);

    /// <summary>What the hot rim of a socket lights up around it.</summary>
    void Shine(Fit fit, int place, float alpha, uint rgb = 0xFFFFFF)
    {
        if (alpha <= 0) return;
        var (x, y) = CubeScene.LightAt(place); float half = LightSize * CubeScene.Point / 2, u = place % 4 / 4f, v = place / 4 / 2f;
        fit.Image(Picture("plate_light"), x - half, y - half, half * 2, half * 2, alpha, rgb, u, v, u + 0.25f, v + 0.5f);
    }

    void DrawBoard(Fit fit, CubeScene scene)
    {
        const int all = CubeScene.BoardPoints; float board = scene.Board, dim = scene.Dim * board;
        OnBoard(fit, Picture("plate_shadow"), -162, -138, 1474, 1474, board);
        OnBoard(fit, Picture("plate_rest"), 0, 0, all, all, board);
        OnBoard(fit, Picture("plate_dim"), 0, 0, all, all, dim);
        if (scene.Turning is > 0 and < 1)
        {
            float frame = scene.Turning * (CubeTurns - 1), into = frame - (int)frame, seen = Math.Min(1, Math.Min(scene.Turning, 1 - scene.Turning) * 24) * dim;
            Turned((int)(frame + 0.5f), seen);
        }
        if (scene.Pour >= 0 && scene.PourAt == _pourOf && _gold is { } gold && _pour is { Started: true })
        {
            GoldField.Patch p = gold.Patches[_pourOf];
            OnBoard(fit, _pourPicture, p.X, p.Y, p.W, p.H, Math.Min(1, scene.Pour * 10) * (1 - CubeScene.Even(2.65f, CubeScene.PourLong, scene.Pour)) * board);
        }
        OnBoard(fit, Picture("plate_glow"), 0, 0, all, all, scene.Ember * board);
        float breath = 0.5f + 0.5f * MathF.Sin(scene.Time * 2.1f);
        for (int i = 0; i < CubeScene.Places; i++)
        {
            float burns = Math.Min(1.3f, scene.Burns(i)), pours = scene.PourAt == i ? CubeScene.Even(0, 0.55f, scene.Pour) * (1 - CubeScene.Even(1.5f, 3.2f, scene.Pour)) * 0.75f : 0;
            CubeTile tile = scene.Offer(i); uint rim = Rimmed(tile).Rim; bool there = !scene.Taken(i);
            float own = there && rim != 0 ? (0.13f + 0.20f * breath) * scene.In(i) : 0;
            Shine(fit, i, Math.Max(Math.Min(1, scene.Light(i)), pours) * board);
            Shine(fit, i, Math.Max(burns * (0.40f + 0.10f * breath), Math.Max(own, scene.Glow(i) * 0.9f)) * board);
        }
        if (_goldSeen) OnBoard(fit, _goldPicture, 0, 0, all, all, board, Reddened(scene.Gold?.Red ?? 0));

        void Turned(int n, float alpha)
        {
            const float u = 1f / AtlasRow, v = 1f / AtlasRows, eu = 0.5f / (TurnW * AtlasRow), ev = 0.5f / (TurnH * AtlasRows);
            OnBoard(fit, _cubeAtlas, TurnX, TurnY, TurnW, TurnH, alpha, 0xFFFFFF, n % AtlasRow * u + eu, n / AtlasRow * v + ev, (n % AtlasRow + 1) * u - eu, (n / AtlasRow + 1) * v - ev);
        }
    }

    static uint Reddened(float red) => Mix(0xFFFFFF, 0x2830C8, red);

    /// <summary>The light of the gold in the air, over the rewards too.</summary>
    void DrawAir(Fit fit, CubeScene scene)
    {
        float board = scene.Board;
        if (_goldSeen) OnBoard(fit, _airPicture, -GoldField.AirOver * CubeScene.BoardPoints, -GoldField.AirOver * CubeScene.BoardPoints, GoldField.AirWide * CubeScene.BoardPoints, GoldField.AirWide * CubeScene.BoardPoints, board, Reddened(scene.Gold?.Red ?? 0));
        if (scene.Pour < 0) return;
        var (x, y) = CubeScene.At(scene.PourAt); float strong = CubeScene.Even(0.15f, 0.8f, scene.Pour) * (1 - CubeScene.Even(1.4f, 2.9f, scene.Pour)) * board, r = CubeScene.Radius(scene.PourAt);
        float dx = (CubeScene.MidX - x) * 0.18f, dy = (CubeScene.MidY - y) * 0.18f;
        Glow(fit, x, y, r * 3.6f, 0.22f * strong, 0x2880FF); Glow(fit, x + dx, y + dy, r * 1.7f, 0.26f * strong, 0x48A8FF);
    }

    /// <summary>A reward in a round place: as large as it fits, its seen middle in the middle, with a soft shadow that leaves it when it rises.</summary>
    void DrawReward(Fit fit, CubeTile tile, float x, float y, float room, float alpha, uint tint = 0xFFFFFF, float lift = 0, float shade = 1)
    {
        if (alpha <= 0) return;
        if (tile.Look is "o" or "x" or "s")
        {
            float s = room * 2.05f;
            if (tile.Look == "o") DrawOmen(fit, x, y, s, alpha, tint); else fit.Image(Picture(tile.Look == "x" ? "cube_wake" : "cube_skull"), x - 78 * s / 160, y - 78 * s / 160, s, s, alpha, tint);
            return;
        }
        string? own = SealPicture(tile);
        (OverlayTextureHandle picture, float w, float h) = own is not null ? (Picture(own), 146, 146) : _icons.GetValueOrDefault(tile.Art);
        if (!picture.IsValid)
        {
            if (_iconsWanted.Contains(tile.Art)) return;
            float letters = room > 50 ? 17 : 12; List<string> lines = Wrap(tile.Name, room * 1.75f, letters);
            for (int i = 0; i < lines.Count; i++) Write(fit, lines[i], x - WidthOf(lines[i], letters) / 2, y + (i - lines.Count / 2f) * letters * 1.15f, LookOf(tile).Name, alpha, size: letters);
            return;
        }
        bool flask = w > h && tile.Art.Contains("/Flasks/", StringComparison.Ordinal); // three pictures side by side: the glass, what is in it, and the front
        if (flask) w /= 3;
        string name = own ?? (tile.Art.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) ? tile.Art[..^4] : tile.Art);
        var (cx, cy, fills) = _fits.TryGetValue(name, out var fitting) ? fitting : (0.5f, 0.5f, Math.Max(w, h) * 0.82f);
        if (own is not null && _context!.Game.Overlay.TryGetTextureSize(picture, out uint real, out _) && real > 0) fills *= 146f / real;
        float k = room / fills; w *= k; h *= k; float left = x - w * cx, top = y - h * cy;
        void Part(int part, float dx, float dy, float a, uint rgb) => fit.Image(picture, left + dx, top + dy, w, h, a, rgb, flask ? part / 3f : 0, 0, flask ? (part + 1) / 3f : 1, 1);
        int back = flask ? 2 : 0;
        for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6, wide = (1.6f + 2.2f * lift) * room / 60; Part(back, (2 + 3 * lift) * room / 60 + MathF.Cos(a) * wide, (4 + 7 * lift) * room / 60 + MathF.Sin(a) * wide, alpha * shade * (0.17f - 0.06f * Math.Min(1, lift)), 0); }
        for (int part = back; part >= 0; part--) Part(part, 0, 0, alpha, tint);
    }

    /// <summary>The colour that a reward takes from the light around it: grey while the lamps are down, warm where the gold is.</summary>
    static uint Lamplit(float bright, float warm)
    {
        bright = Math.Clamp(bright, 0, 1); warm = Math.Clamp(warm, 0, 1);
        return (uint)(255 * bright) | (uint)(255 * bright * (1 - 0.18f * warm)) << 8 | (uint)(255 * bright * (1 - 0.42f * warm)) << 16;
    }

    (CubeTile, float, float, float)? DrawSockets(Fit fit, CubeScene scene, bool still, float mx, float my)
    {
        (CubeTile, float, float, float)? tip = null; float board = scene.Board;
        for (int i = 0; i < CubeScene.Places; i++)
        {
            var (x, y) = CubeScene.At(i); float r = CubeScene.Radius(i); CubeTile tile = scene.Offer(i);
            bool here = still && (mx - x) * (mx - x) + (my - y) * (my - y) < r * r * 1.21f; float hover = Lit(new Box(i, -40, 0, 0), here);
            Shine(fit, i, 0.32f * hover * board);
            if (here) tip = (tile, x, y - r, y + r);
            if (scene.Taken(i)) continue;
            bool pours = scene.PourAt == i; float come = CubeScene.Out(scene.In(i)), warm = Math.Min(1, scene.Light(i) + 0.5f * Math.Min(1, scene.Burns(i))), up = pours ? scene.Lift : 0;
            float bright = 1 - 0.46f * scene.Dim * (1 - Math.Min(1, warm)); if (pours) (bright, warm) = (bright + (1 - bright) * Math.Min(1, scene.Pour * 3), Math.Max(warm, Math.Min(0.8f, scene.Pour)));
            bright *= 0.25f + 0.75f * come;
            DrawReward(fit, tile, x, y - 10 * up + 1.7f * MathF.Sin(scene.Time * 3) * up, r * (0.80f + 0.20f * come) * (1 + 0.17f * up), come * board, Lamplit(bright, warm), up);
            float says = come * board * (1 - up);
            if (tile.Count > 1) Number(fit, tile.Count, x + r * 0.80f, y + r * 0.34f, 21, says);
            float burns = scene.Burns(i); if (burns > 0) DrawTimes(fit, scene.Times, x - r * 0.62f, y + r * 0.70f, 0.80f * (1 + 0.9f * Math.Max(0, burns - 1)), Math.Min(1, burns) * board);
        }
        return tip;
    }

    (CubeTile, float, float, float)? DrawRack(Fit fit, CubeScene scene, bool still, float mx, float my)
    {
        (CubeTile, float, float, float)? tip = null; const float room = 34;
        float seen = _cubeClip == "doom" || scene.Dark > 0 ? 1 : scene.Board, tray = scene.Tray * seen;
        // A dimmed shelf is darker, not clearer; only at its very end does it go.
        float lamps = Math.Clamp(scene.Tray, 0, 1) * (1 - 0.22f * scene.Dim); uint dim = Lamplit(lamps, 0);
        float x0 = CubeScene.Rack0X, y0 = CubeScene.Rack0Y, plain = seen * Math.Min(1, scene.Tray * 4);
        fit.Image(Picture("plate_shelf_shadow"), x0 - 24.75f, y0 - 27 + 12, 912, 226.5f, plain);
        fit.Image(Picture("plate_shelf"), x0, y0, CubeScene.BoardWide, CubeScene.RackHigh, plain, dim);
        if (tray <= 0) return null;
        CubeTile[] haul = scene.Haul; int count = Math.Min(haul.Length, CubeScene.OnShelf), first = haul.Length - count;
        for (int i = scene.Slide > 0 && first > 0 ? -1 : 0; i < count; i++)
        {
            CubeTile tile = haul[first + i]; var (x, y) = CubeScene.OnRack(i + scene.Slide);
            float a = seen * (i < 0 ? scene.Slide : 1), scale = 1, warm = 0;
            if (i == count - 1 && scene.Landed < 1)
            {
                float t = scene.Landed * 0.56f; scale = 1 + 0.10f * MathF.Exp(-9 * t) * MathF.Cos(26 * t); warm = MathF.Exp(-t / 0.25f) * (1 - scene.Landed);
                fit.Image(Picture("plate_shelf_light"), x - 67.5f, y0, 135, CubeScene.RackHigh, warm * a);
            }
            float shade = Math.Clamp(scene.Rewards, 0, 1), burnt = scene.Eating < 0 ? 0 : Math.Clamp((scene.Eating - CubeScene.BurnsAt(i)) / 0.42f, 0, 1);
            if (burnt >= 1) continue;
            uint tint = Lamplit(shade * (0.92f + 0.08f * warm), warm * 0.4f); bool many = scene.Many(tile) && scene.Gaze > 1 && burnt == 0;
            if (burnt > 0)
            {
                // Red-hot, then black, then gone.
                Glow(fit, x, y, 46, MathF.Sin(MathF.Min(1, burnt / 0.6f) * MathF.PI) * 0.8f, 0x2050FF);
                tint = burnt < 0.28f ? 0xFFFFFF : burnt < 0.6f ? Mix(0x4060FF, 0x101018, (burnt - 0.28f) / 0.32f) : 0x101018; a *= burnt < 0.6f ? 1 : 1 - (burnt - 0.6f) / 0.4f;
            }
            else if (many || Rimmed(tile).Rim != 0) fit.Image(Picture("plate_shelf_light"), x - 67.5f, y0, 135, CubeScene.RackHigh, (many ? 0.42f : 0.26f) * (0.8f + 0.2f * MathF.Sin(scene.Time * 2.1f + i)) * a * shade);
            DrawReward(fit, tile, x, y, room * scale, a, tint);
            if (burnt == 0 && shade > 0.5f) { if (tile.Count > 1) Number(fit, tile.Count, x + 28, y + 9, 17, a); if (many) DrawTimes(fit, scene.Times, x - 21, y + 21, 0.46f, a); }
            if (still && Math.Abs(mx - x) < 40 && Math.Abs(my - y) < 40) tip = (tile, x, y - 40, y + 40);
        }
        return tip;
    }

    /// <summary>Rewards on their way to the rack, drawn a few times over the way they make in one picture.</summary>
    void DrawFlights(Fit fit, CubeScene scene)
    {
        foreach (CubeScene.Flight f in scene.Flying)
        {
            float blur = 0.009f / f.Time, room = f.Room; var a = f.Where(Math.Max(0, f.T - blur)); var b = f.Where(Math.Min(1, f.T + blur)); int copies = Math.Clamp((int)(Apart((a.X, a.Y), (b.X, b.Y)) / 5), 1, 6);
            for (int i = 0; i < copies; i++)
            {
                var (x, y, gone) = f.Where(Math.Clamp(f.T + (copies == 1 ? 0 : (i / (copies - 1f) - 0.5f) * blur), 0, 1));
                float size = room * (1.17f + 0.10f * MathF.Sin(MathF.PI * gone)) * (1 - gone) + 34 * gone;
                DrawReward(fit, f.Tile, x, y, size, 1f / (i + 1), Lamplit(1, 0.5f * (1 - gone)), 1.5f - gone, 1f / copies);
            }
        }
    }
}
