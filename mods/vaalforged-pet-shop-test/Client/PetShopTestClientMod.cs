using System.Diagnostics;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// Throwaway test of the Pet Shop window. A row in the game's HUD menu opens the shop (five banners, one or ten draws), drawn with
/// LECE's overlay; a draw plays the card openings on a candle-lit table and ends with the drawn cards. Nothing is paid or given, and only the plans of the drop pets are saved.
/// Positions are in the mockup's 1920 x 1080 picture.
/// </summary>
public sealed partial class PetShopTestClientMod : IClientMod
{
    const string Id = "vaalforged-pet-shop-test";
    const string Files = "Art/Mods/" + Id + "/", Sounds = "Audio/Mods/" + Id + "/";
    const string MenuIcon = "Art/2DArt/UIImages/InGame/HUDCharacterPanel", PetsIcon = "Art/2DArt/UIImages/InGame/HUDCosmeticPanel";
    const int Escape = 0x1B, Banners = 9;
    const float Fade = 0.36f, ArtWidth = 1920, ArtHeight = 1080;

    enum Place { Closed, Shop, Opening, Table, Pets, Pact, Cube, Talk, Stall, Tree }

    readonly record struct Box(float X, float Y, float W, float H)
    {
        public bool Has(float x, float y) => x >= X && x <= X + W && y >= Y && y <= Y + H;
    }

    // Per tier (rare, epic, legendary): the picture of the opening in which the seal gives way, and how long an opened card stays after its film.
    static readonly int[] Hit = [54, 81, 183];
    static readonly float[] Stay = [0.2f, 0.4f, 1.0f];
    internal static readonly string[] Pets =
        ["Ossuary Widow", "Lanternmaw", "Tithe-Eater", "Tresswraith", "Doomweigher", "Ironplume Raven", "Vaultprowler", "Hollowroot", "Gnashing Coffer", "Brimstone Toad", "Tollshell", "Urnbound Wraith", "Withering Drake", "Bladeforged Lion", "Bulwark Tortoise", "Thornbound Bride"];
    /// <summary>The pet of each banner; the last banner has none of its own.</summary>
    static readonly int[] BannerPets = [1, 3, 2, 0, 12, 13, 14, 15];
    static bool IsBattle(int pet) => Companions.IsBattle(pet);
    internal static int TierOf(int pet) => pet < 4 || pet >= Companions.WitheringDrake ? 2 : pet < 8 ? 1 : 0;

    static readonly Box SkipText = new(1780, 34, 110, 56);
    static readonly Box BackPlaque = new(264, 976, 312, 80), ContinuePlaque = new(1344, 976, 312, 80);

    readonly Dictionary<string, FramePack> _packs = [];
    readonly Dictionary<int, CardLight> _lights = [];
    readonly Dictionary<string, OverlayTextureHandle> _pictures = [];
    readonly GameArt _art = new();
    bool _artTold;
    int _artVersion;
    readonly Dictionary<Box, float> _lit = [];
    readonly Queue<int> _deck = [];
    readonly Random _random = new();
    readonly Buffers _buffers = new();
    readonly float[][] _seeds = [.. Enumerable.Range(0, 90).Select(i => { Random r = new(i * 7919 + 3); return new[] { r.NextSingle(), r.NextSingle(), r.NextSingle(), r.NextSingle(), r.NextSingle() }; })];

    IClientContext? _context;
    Place _place;
    float _time, _frame;

    // The draw: the clip that plays, its picture, the one that dims before it.
    IClip? _movie;
    OverlayTextureHandle _picture, _before;
    float _fade = 1, _rest, _slowest, _tableTime;
    int[] _drawn = [];
    int _at, _sound, _playing = -1; // _playing: the pet of the running clip, -1 for the table
    double _upload; // milliseconds spent handing pictures to the graphics card, and how many
    int _uploads;
    bool _failed;

    public void Load(IClientContext context)
    {
        _context = context;
        _art.Home = FileOf;
        context.TrackDisposable(context.Game.Screens.RegisterHudMenuEntry("pet-shop", "Pet Shop", MenuIcon + "Normal", Open,
            hoverSprite: MenuIcon + "Hover", pressedSprite: MenuIcon + "Down"));
        context.TrackDisposable(context.Game.Screens.RegisterHudMenuEntry("my-pets", "My Pets", PetsIcon + "Normal", () => OpenPets(false),
            hoverSprite: PetsIcon + "Hover", pressedSprite: PetsIcon + "Down"));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".window", Draw, priority: 1000, drawWhenHidden: true));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".buff", DrawBuff, priority: 500, drawWhenHidden: true));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".plan", DrawHud, priority: 490, drawWhenHidden: true));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".hollow", DrawHollow, priority: 480, drawWhenHidden: true));
        context.TrackDisposable(context.Net.OnGameThread<PetBuffs>(OnBuffs));
        context.TrackDisposable(context.Net.OnGameThread<HollowState>(OnHollow));
        context.TrackDisposable(context.Net.OnGameThread<CubeState>(OnCube));
        context.TrackDisposable(context.Net.OnGameThread<CubeShut>(_ => { if (_place == Place.Cube) Close(); }));
        context.TrackDisposable(context.Net.OnGameThread<ShopState>(OnStall));
        context.TrackDisposable(context.Net.OnGameThread<ShopShut>(_ => { if (_place is Place.Talk or Place.Stall or Place.Tree) Close(); }));
        context.TrackDisposable(context.Net.OnGameThread<UpgradesState>(OnUpgrades));
        context.TrackDisposable(context.Net.OnGameThread<PetsPlans>(OnPlans));
        context.TrackDisposable(context.Net.OnGameThread<PetsTrigger>(OnTrigger));
        context.TrackDisposable(context.Net.OnGameThread<SealsState>(OnSeals));
        context.TrackDisposable(context.Game.Input.OnKey(OnKey, priority: -100, allowWhenTextInputFocused: true));
        context.Game.Frame += OnFrame;
        context.Game.Lifecycle.AreaLeft += OnAreaLeft;
        context.Game.Lifecycle.AreaEntered += OnAreaEntered;
        context.Logger.Info($"[{Id}] client half loaded (SDK {context.SdkVersion}).");
    }

    public void Unload()
    {
        if (_context is not { } context) return;
        context.Game.Frame -= OnFrame;
        context.Game.Lifecycle.AreaLeft -= OnAreaLeft;
        context.Game.Lifecycle.AreaEntered -= OnAreaEntered;
        Close();
        AwaitCube();
        _art.Stop();
        foreach (OverlayTextureHandle t in _pictures.Values) context.Game.Overlay.DestroyTexture(t);
        _pictures.Clear();
        if (_font.IsValid) context.Game.Overlay.DestroyFont(_font);
        _font = default;
        _packs.Clear(); _lights.Clear();
        _context = null;
    }

    // ---- opening and closing

    void Open()
    {
        if (_context is not { } context || _place != Place.Closed || !CanDraw(context) || !ArtReady(context)) return;
        Try(() =>
        {
            _failed = false;
            _place = Place.Shop;
            (_bannerBefore, _shopFade) = (-1, 0);
            context.Logger.Info($"[{Id}] opened, screen {context.Game.Overlay.GetState().DisplayWidth} x {context.Game.Overlay.GetState().DisplayHeight}.");
        });
    }

    static bool CanDraw(IClientContext context)
    {
        if (context.Game.Overlay.IsAvailable) return true;
        context.Game.Toasts.Show("Pet Shop", "This test needs the DirectX 12 or Vulkan renderer.", ToastSeverity.Warning);
        return false;
    }

    void Close()
    {
        if (_context is not { } context) return;
        _place = Place.Closed;
        CloseCube(context);
        CloseStall(context);
        if (_cubeClaimed) { _cubeClaimed = false; Send(context, new CubeWish(0, 4)); }
        ClosePlanWindows();
        _sealPlace = -1;
        StopMovie();
        _lit.Clear();
        _buffers.Clear();
    }

    void OnAreaLeft(string _) { _withering = 0; _knownPlans = false; _stuck = null; ForgetSeals(); ForgetHollow(); Close(); }

    void Drop(ref OverlayTextureHandle texture)
    {
        if (texture.IsValid) _context?.Game.Overlay.DestroyTexture(texture);
        texture = default;
    }

    void Try(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { Fail(e.Message); }
    }

    void Fail(string why)
    {
        if (_failed) return;
        _failed = true;
        _context?.Logger.Warn($"[{Id}] {why}");
        _context?.Game.Toasts.Show("Pet Shop", "The test could not load its pictures; see the LECE log.", ToastSeverity.Warning);
        Close();
    }

    /// <summary>Escape goes back a step; other keys do not reach the game while the window is open (Alt+F4 still does).</summary>
    void OnKey(KeyEventArgs key)
    {
        if (_place == Place.Closed || !key.IsDown || (key.Modifiers & KeyModifiers.Alt) != 0) return;
        key.Handled = true;
        if (key.VirtualKey == Enter && _naming && !key.IsRepeat) { ConfirmName(); return; }
        if (key.VirtualKey != Escape || key.IsRepeat) return;
        if (_place == Place.Shop) Close(); else if (_place == Place.Cube) CubeBack(); else if (_place == Place.Tree) TreeEscape(); else if (_place is Place.Talk or Place.Stall) StallBack(); else if (_place == Place.Pets) Try(PetsBack); else if (_place == Place.Pact) Try(ClosePact); else BackToShop();
    }

    // ---- the draw

    void BackToShop()
    {
        StopMovie();
        _place = Place.Shop;
        _shopFade = 1;
    }

    void StartDraw(int count) => Try(() =>
    {
        _drawn = [.. Enumerable.Range(0, count).Select(_ => NextPet())];
        foreach (int pet in _drawn) _copies[pet]++; // so levels rise in My Pets while the game runs
        _tell = true;
        _at = 0; _place = Place.Opening;
        PlayCard();
    });

    /// <summary>The next card of a shuffled deck of all pets, so every rarity turns up soon. Not the real chances.</summary>
    int NextPet()
    {
        if (_deck.Count == 0)
        {
            int[] all = [.. Enumerable.Range(0, Pets.Length)];
            _random.Shuffle(all);
            foreach (int p in all) _deck.Enqueue(p);
        }
        return _deck.Dequeue();
    }

    void PlayCard()
    {
        int pet = _drawn[_at];
        int tier = TierOf(pet);
        if (!_lights.TryGetValue(tier, out CardLight? light)) _lights[tier] = light = new CardLight(FileOf($"open{tier}.light"));
        Play(new CardFilm(FileOf($"open{tier}.bin"), light, _art.Paintings[pet], Hit[tier]));
        _playing = pet;
        _rest = 0; _slowest = 0; _upload = 0; _uploads = 0;
    }

    void NextCard() => Try(() =>
    {
        if (_place != Place.Opening) return;
        if (_drawn.Length == 1) { _rest = float.MaxValue; return; } // a single card stays on the table with the plaques
        if (++_at < _drawn.Length) PlayCard(); else ShowTable();
    });

    void ShowTable() => Try(() =>
    {
        if (_drawn.Length == 1) { SkipToHit(); return; }
        _place = Place.Table; _tableTime = 0;
        Play(new Movie([Pack("table")], true, _buffers));
    });

    void Play(IClip movie)
    {
        Report();
        _playing = -1;
        StopSound();
        _movie?.Dispose();
        _movie = movie;
        // The last picture dims to black, then the new one comes up: the clips have different cameras.
        Drop(ref _before);
        (_before, _picture, _fade) = (_picture, default, 0);
    }

    void StopMovie()
    {
        Report();
        _playing = -1;
        StopSound();
        _movie?.Dispose();
        _movie = null;
        Drop(ref _picture); Drop(ref _before);
    }

    void SkipToHit()
    {
        if (_movie is not { Started: true } movie) return;
        int tier = TierOf(_drawn[_at]);
        if (movie.Frame >= Hit[tier] - 1) return;
        movie.SkipTo(Hit[tier]);
        StopSound();
        _sound = _context!.Game.Audio.PlaySoundFile($"{Sounds}open{tier}_burst.ogg", 1f);
    }

    void StopSound()
    {
        if (_sound != 0) _context?.Game.Audio.StopChannel(_sound);
        _sound = 0;
    }

    /// <summary>What the test is for: how smoothly the last opening played.</summary>
    void Report()
    {
        if (_playing < 0 || _movie is not { Started: true } movie) return;
        _context?.Logger.Info($"[{Id}] {Pets[_playing]}: frame {movie.Frame}, skipped {movie.Skipped}, decode {movie.DecodeMs:0.0} ms, upload {_upload / Math.Max(1, _uploads):0.0} ms, slowest game frame {_slowest * 1000:0} ms, {movie.Width} x {movie.Height}.");
    }

    /// <summary>The pictures made from the player's own game: a little of the work a frame, from the first one on.</summary>
    void StepArt(IClientContext context, float seconds)
    {
        OverlayState screen = context.Game.Overlay.GetState();
        _art.Step(seconds, Math.Min(screen.DisplayWidth / ArtWidth, screen.DisplayHeight / ArtHeight), context.Game.Files.ReadStockGameFile);
        if (_artVersion != _art.Version)
        {
            _artVersion = _art.Version;
            foreach (string name in _pictures.Keys.Where(_art.Owns).ToArray()) { context.Game.Overlay.DestroyTexture(_pictures[name]); _pictures.Remove(name); }
        }
        if (_artTold || !_art.Ready && _art.Problem is null) return;
        _artTold = true;
        context.Logger.Info(_art.Problem is { } why ? $"[{Id}] the pictures from the game could not be made: {why}." : $"[{Id}] the pictures from the game are ready.");
    }

    void OnFrame(float seconds)
    {
        if (_context is not { } context) return;
        StepArt(context, seconds);
        TellWorn(context, seconds);
        StepPlans(context, seconds);
        StepHollow(context, seconds);
        PlaceBuff(context, seconds);
        StepCovers(context, seconds);
        if (_place == Place.Closed) return;
        _frame = seconds; _time += seconds; _tableTime += seconds; _petTime += seconds;
        if (_place == Place.Cube) { StepCube(context, seconds); return; }
        if (_place is Place.Talk or Place.Stall or Place.Tree) { StepStall(context, seconds); return; }
        if (_place == Place.Shop) StepShop(context, seconds);
        if (_place == Place.Pact) StepPact(seconds);
        if (_movie is not { } movie) return;
        bool started = movie.Started;
        if (started && !movie.Ended) _slowest = Math.Max(_slowest, seconds);
        movie.Step(seconds, rgba =>
        {
            long from = Stopwatch.GetTimestamp();
            _picture = context.Game.Overlay.CreateOrUpdateTexture((uint)movie.Width, (uint)movie.Height, rgba, _picture);
            _upload += Stopwatch.GetElapsedTime(from).TotalMilliseconds; _uploads++;
        });
        if (!started && movie.Started && _place == Place.Opening) _sound = context.Game.Audio.PlaySoundFile($"{Sounds}open{TierOf(_drawn[_at])}.ogg", 1f);
        if (_picture.IsValid) _fade = Math.Min(1, _fade + seconds / Fade);
        if (movie.Error is { } error) { Fail(error); return; }
        if (_place != Place.Opening || !movie.Ended || _rest == float.MaxValue) return;
        _rest += seconds;
        if (_rest >= (_drawn.Length == 1 ? 0.25f : Stay[TierOf(_drawn[_at])])) NextCard();
    }

    // ---- files

    FramePack Pack(string name)
    {
        if (!_packs.TryGetValue(name, out FramePack? pack)) _packs[name] = pack = new FramePack(FileOf(name + ".bin"));
        return pack;
    }

    string FileOf(string name) => Path.Combine(_context!.ModDirectory, "files", (Files + name).Replace('/', Path.DirectorySeparatorChar));

    OverlayTextureHandle Picture(string name)
    {
        if (_pictures.TryGetValue(name, out OverlayTextureHandle found)) return found;
        OverlayTextureHandle made = default;
        if (_art.Owns(name))
        {
            if (_art.Take(name) is not { } pix) return default; // still being made
            return _pictures[name] = _context!.Game.Overlay.CreateOrUpdateTexture((uint)pix.Width, (uint)pix.Height, pix.Rgba);
        }
        Try(() => made = _context!.Game.Overlay.CreateTextureFromPng(File.ReadAllBytes(FileOf(name + ".png"))));
        return _pictures[name] = made;
    }

    // ---- drawing

    void Draw(IOverlayDraw ui)
    {
        if (_place == Place.Closed) return;
        float width = ui.State.DisplayWidth, height = ui.State.DisplayHeight;
        if (width < 1 || height < 1) return;

        const OverlayWindowFlags flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoScrollbar
            | OverlayWindowFlags.NoScrollWithMouse | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoNavInputs | OverlayWindowFlags.NoNavFocus;
        ui.SetNextWindowPos(0, 0, OverlayCond.Always);
        ui.SetNextWindowSize(width, height, OverlayCond.Always);
        float solid = _place == Place.Cube && _cubeShown < 1 || _place is Place.Talk or Place.Stall or Place.Tree && _stallShown < 1 ? 0 : 1; // the last picture of the Reliquary covers everything and fades into the game
        ui.SetNextWindowBgAlpha(solid);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow("##" + Id, flags);
        OverlayCanvasInput mouse = ui.BeginCanvas("window", width, height, OverlayColors.Rgba(0, 0, 0, (byte)(solid * 255)));
        Action? click = _place == Place.Cube ? DrawCube(ui, mouse, width, height) : _place is Place.Talk or Place.Stall or Place.Tree ? DrawStall(ui, mouse, width, height) : _place == Place.Shop ? DrawShop(ui, mouse, width, height) : _place == Place.Pets ? DrawPets(ui, mouse, width, height) : _place == Place.Pact ? DrawPact(ui, mouse, width, height) : DrawCinema(ui, mouse, width, height);
        ui.EndCanvas();
        if (_place == Place.Pets && _naming) DrawNameField(ui, width, height);
        if (_place == Place.Tree && _searching) DrawSearchField(ui, width, height);
        ui.EndWindow();
        ui.PopStyleVar(3);
        if (mouse.LeftClicked && click is not null) _context!.Scheduler.RunOnGameThread(click);
    }

    /// <summary>Where the 1920 x 1080 picture lies on the screen.</summary>
    readonly record struct Fit(IOverlayDraw Ui, float Left, float Top, float Scale)
    {
        public void Image(OverlayTextureHandle image, float x, float y, float w, float h, float alpha, uint rgb = 0xFFFFFF, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1)
        {
            if (image.IsValid && alpha > 0.003f)
                Ui.CanvasImage(image, Left + x * Scale, Top + y * Scale, Left + (x + w) * Scale, Top + (y + h) * Scale, (uint)(Math.Min(alpha, 1) * 255) << 24 | rgb, u0, v0, u1, v1);
        }
    }

    /// <summary>The panels of My Pets are drawn at this part of the size they were laid out in, so they leave room for the pet.</summary>
    const float PanelScale = 0.8f;
    const float PanelsLeft = 40, PanelsRight = 1873, PanelsTop = 36, RightTop = 88;

    /// <summary>The same coordinates, shrunk towards a point of the picture that stays where it is.</summary>
    static Fit Shrink(Fit fit, float x, float y) =>
        new(fit.Ui, fit.Left + x * fit.Scale * (1 - PanelScale), fit.Top + y * fit.Scale * (1 - PanelScale), fit.Scale * PanelScale);

    float Lit(Box box, bool over) => _lit[box] = Math.Clamp(_lit.GetValueOrDefault(box) + (over ? _frame : -_frame) / 0.14f, 0, 1);

    /// <summary>Fills the screen when that cuts off little (16:10 to 1.9:1), else keeps the whole picture with black beside it.</summary>
    static Fit Cinema(IOverlayDraw ui, float width, float height)
    {
        float all = Math.Min(width / ArtWidth, height / ArtHeight), fill = Math.Max(width / ArtWidth, height / ArtHeight), scale = fill / all <= 1.12f ? fill : all;
        return new(ui, MathF.Round((width - ArtWidth * scale) / 2), MathF.Round((height - ArtHeight * scale) / 2), scale);
    }

    Action? DrawCinema(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        Fit fit = Cinema(ui, width, height);
        fit.Image(_before, 0, 0, ArtWidth, ArtHeight, 1 - _fade * 2);
        fit.Image(_picture, 0, 0, ArtWidth, ArtHeight, _before.IsValid ? _fade * 2 - 1 : _fade);
        float mx = (mouse.MouseX - fit.Left) / fit.Scale, my = (mouse.MouseY - fit.Top) / fit.Scale;
        Action? click = null;

        bool table = _place == Place.Table, done = table ? _tableTime > 1.1f : _rest == float.MaxValue;
        if (table) DrawCards(fit, mouse.IsHovered ? mx : -1, my);
        if (!done)
        {
            if (table) return null;
            bool over = mouse.IsHovered && SkipText.Has(mx, my);
            float lit = Lit(SkipText, over);
            fit.Image(Picture("skip"), SkipText.X, SkipText.Y, SkipText.W, SkipText.H, 0.9f, lit > 0.5f ? 0x5EB4FFu : 0x95BBCDu);
            if (over) return ShowTable;
            return () => { if (_movie is { } m && m.Started && m.Frame >= Hit[TierOf(_drawn[_at])]) { if (_drawn.Length > 1) NextCard(); } else SkipToHit(); };
        }
        float shown = Math.Clamp((table ? _tableTime - 1.1f : 1) / 0.35f, 0, 1);
        void Plaque(string name, Box b, Action action)
        {
            bool over = mouse.IsHovered && b.Has(mx, my);
            if (over) click = action;
            fit.Image(Picture("plaque_" + name), b.X, b.Y + 7, 312, 66, shown);
            fit.Image(Picture("plaque_" + name + "_hover"), b.X, b.Y + 7, 312, 66, Lit(b, over) * shown);
        }
        Plaque("back", BackPlaque, BackToShop);
        Plaque("continue", ContinuePlaque, () => StartDraw(_drawn.Length));
        return click;
    }

    /// <summary>The ten drawn cards, dealt onto the table one after another; the one under the mouse grows so its text can be read.</summary>
    void DrawCards(Fit fit, float mx, float my)
    {
        const float w = 250, h = 381, stepX = 272, stepY = 401, left = (ArtWidth - (5 * stepX - 22)) / 2, top = 46;
        int over = -1;
        for (int i = 0; i < _drawn.Length; i++)
            if (_tableTime > 1.1f && new Box(left + i % 5 * stepX, top + i / 5 * stepY, w, h).Has(mx, my)) over = i;
        void Card(int i, float grow)
        {
            float t = Math.Clamp((_tableTime - 0.35f - i * 0.07f) / 0.42f, 0, 1), ease = 1 - MathF.Pow(1 - t, 3);
            if (t <= 0) return;
            float x = left + i % 5 * stepX + w / 2, y = top + i / 5 * stepY + h / 2;
            x += (ArtWidth / 2 - x) * (1 - ease); y += 900 * (1 - ease);
            float s = 1 + 0.5f * grow, cw = 1.2f * w * s, ch = 1.2f * h * s; // the picture has room for the card's shadow around it
            y = Math.Clamp(y, grow > 0 ? h * s / 2 + 14 : -9999, grow > 0 ? 1080 - 26 - h * s / 2 : 9999);
            fit.Image(Picture("card" + _drawn[i]), x - cw / 2, y - ch / 2, cw, ch, 1);
        }
        for (int i = 0; i < _drawn.Length; i++) if (i != over) Card(i, Lit(new Box(i, -1, 0, 0), false));
        if (over >= 0) Card(over, Lit(new Box(over, -1, 0, 0), true));
    }
}
