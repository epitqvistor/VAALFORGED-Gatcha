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
    const float Fade = 0.36f, ArtWidth = 1920, ArtHeight = 1080, ShopMargin = 120; // the shop picture is 120 wider on each side

    enum Place { Closed, Shop, Opening, Table, Preview, Pets, Pact, Cube, Talk, Stall }

    readonly record struct Box(float X, float Y, float W, float H)
    {
        public bool Has(float x, float y) => x >= X && x <= X + W && y >= Y && y <= Y + H;
    }

    // Per tier (rare, epic, legendary), as in the mockup: the frame on which the card hits the table, and how long an opened card stays.
    static readonly int[] Hit = [55, 71, 91];
    static readonly float[] Stay = [0.5f, 0.8f, 1.5f];
    static readonly string[] Pets =
        ["Breach Core", "Abyss Core", "Baby Vaal Oversoul", "Madness Propagator", "Ultimatum", "Blood Guard Raven", "Heist Cat", "Wildwood Guardian", "Mimic Stash", "Sulphur Rock", "Coconut Crab", "Crimson Wraithpot", "Withering Drake", "Bladeforged Lion", "Bulwark Tortoise", "Thornbound Bride"];
    /// <summary>The animated preview of each banner's pet: its pet, the name of its files, and the frame from which it repeats. The last banner has no pet of its own.</summary>
    static readonly (int Pet, string Name, int Loop)[] Previews = [(1, "abyss", 190), (3, "madness", 230), (2, "oversoul", 270), (0, "breach", 242), (12, "chaos", 546), (13, "steel", 546), (14, "ward", 616), (15, "rose", 688)];
    static bool IsBattle(int pet) => Companions.IsBattle(pet);
    static int FpsOf(int pet) => pet >= Companions.WitheringDrake ? 60 : 30; // the older pets were rendered at 30 pictures a second
    static int TierOf(int pet) => pet < 4 || pet >= Companions.WitheringDrake ? 2 : pet < 8 ? 1 : 0;

    static readonly Box CloseButton = new(40, 104, 122, 58), OneButton = new(804, 916, 270, 58), TenButton = new(1090, 916, 270, 58);
    static readonly Box Art = new(352, 202, 1006, 636), Mid = new(341, 191, 1028, 658), Side = new(1382, 92, 520, 852), SkipText = new(1780, 34, 110, 56);
    static readonly Box PreviewButton = new(1171, 754, 151, 58);
    static readonly Box PanelBack = new(44, 36, 134, 66), PanelReplay = new(182, 36, 145, 66);
    static Box Tab(int banner) => new(40, 198 + 62 * banner, 290, 58);
    static readonly Box BackPlaque = new(264, 898, 312, 94), ContinuePlaque = new(1344, 898, 312, 94);
    static readonly (byte R, byte G, byte B)[] Tint = [(166, 224, 106), (223, 230, 238), (255, 138, 92), (209, 140, 255), (183, 156, 245), (240, 160, 106), (143, 196, 200), (214, 92, 96), (232, 207, 157)];

    readonly Dictionary<string, FramePack> _packs = [];
    readonly Dictionary<string, OverlayTextureHandle> _pictures = [];
    readonly Dictionary<Box, float> _lit = [];
    readonly Queue<int> _deck = [];
    readonly Random _random = new();
    readonly Buffers _buffers = new();
    readonly float[][] _seeds = [.. Enumerable.Range(0, 90).Select(i => { Random r = new(i * 7919 + 3); return new[] { r.NextSingle(), r.NextSingle(), r.NextSingle(), r.NextSingle(), r.NextSingle() }; })];

    IClientContext? _context;
    Place _place;
    float _time, _frame;

    // The shop: the picture of the chosen banner, the same one with every button in its hover look, and the one that fades out.
    int _banner, _shopHeight;
    OverlayTextureHandle _shop, _shopHover, _shopBefore;
    float _shopFade = 1;
    Task<(byte[] Plain, byte[] Hover, FramePack Pack, int Banner)>? _loading;

    // The draw: the clip that plays, its picture, the one that dims before it.
    Movie? _movie;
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
        context.TrackDisposable(context.Net.OnGameThread<ShopShut>(_ => { if (_place is Place.Talk or Place.Stall) Close(); }));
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
        foreach (OverlayTextureHandle t in _pictures.Values) context.Game.Overlay.DestroyTexture(t);
        _pictures.Clear();
        if (_font.IsValid) context.Game.Overlay.DestroyFont(_font);
        _font = default;
        _packs.Clear();
        _context = null;
    }

    // ---- opening and closing

    void Open()
    {
        if (_context is not { } context || _place != Place.Closed || !CanDraw(context)) return;
        Try(() =>
        {
            _failed = false;
            _shopHeight = context.Game.Overlay.GetState().DisplayHeight > 1404 ? 1440 : 1369; // the picture nearest to the screen, so its text stays sharp
            _place = Place.Shop;
            ShowBanner(_banner);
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
        try { _loading?.Wait(1000); } catch (AggregateException) { } // a failed load is reported by OnFrame; here only the thread matters
        try { _petPack?.Wait(2000); } catch (AggregateException) { }
        _loading = null; _petPack = null;
        foreach ((_, string name, _) in Previews) _packs.Remove(name); // about 100 MB each
        Drop(ref _shop); Drop(ref _shopHover); Drop(ref _shopBefore);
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
        if (_place == Place.Shop) Close(); else if (_place == Place.Cube) CubeBack(); else if (_place is Place.Talk or Place.Stall) StallBack(); else if (_place == Place.Preview && _word) _word = false; else if (_place == Place.Pets) Try(PetsBack); else if (_place == Place.Pact) Try(ClosePact); else BackToShop();
    }

    // ---- the shop

    void ShowBanner(int banner)
    {
        if (_loading is not null) return;
        FramePack pack = Pack($"shop{_shopHeight}");
        _loading = Task.Run(() =>
        {
            byte[] plain = _buffers.Take(pack.Width * pack.Height * 4), hover = _buffers.Take(pack.Width * pack.Height * 4);
            Parallel.Invoke(() => pack.Decode(new Jpeg(), banner, plain), () => pack.Decode(new Jpeg(), banner + Banners, hover));
            return (plain, hover, pack, banner);
        });
    }

    void FinishBanner(IClientContext context)
    {
        if (_loading is not { IsCompleted: true } loading) return;
        _loading = null;
        if (loading.Exception is { } error) { Fail(error.GetBaseException().Message); return; }
        (byte[] plain, byte[] hover, FramePack pack, int banner) = loading.Result;
        Drop(ref _shopBefore);
        _shopBefore = _shop;
        _shop = context.Game.Overlay.CreateOrUpdateTexture((uint)pack.Width, (uint)pack.Height, plain);
        _shopHover = context.Game.Overlay.CreateOrUpdateTexture((uint)pack.Width, (uint)pack.Height, hover, _shopHover);
        _buffers.Give(plain); _buffers.Give(hover);
        _banner = banner; _shopFade = 0;
    }

    void BackToShop()
    {
        StopMovie();
        _place = Place.Shop;
        _shopFade = 1;
    }

    // ---- the draw

    void StartDraw(int count) => Try(() =>
    {
        _drawn = [.. Enumerable.Range(0, count).Select(_ => NextPet())];
        foreach (int pet in _drawn) _copies[pet]++; // so levels rise in My Pets while the game runs
        _tell = true;
        _at = 0; _place = Place.Opening;
        PlayCard();
    });

    /// <summary>The next card of a shuffled deck of the pets this test ships, so every rarity turns up soon. Not the real chances.</summary>
    int NextPet()
    {
        if (_deck.Count == 0)
        {
            int[] all = [.. Enumerable.Range(0, Pets.Length).Where(p => File.Exists(FileOf($"p{p}.bin")))];
            if (all.Length == 0) throw new InvalidDataException("no cards");
            _random.Shuffle(all);
            foreach (int p in all) _deck.Enqueue(p);
        }
        return _deck.Dequeue();
    }

    void PlayCard()
    {
        int pet = _drawn[_at];
        Play(new Movie([Pack($"deal{TierOf(pet)}"), Pack($"p{pet}")], false, _buffers));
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

    void ShowPreview() => Try(() =>
    {
        (int pet, string name, int loop) = Previews[_banner];
        if (_place != Place.Preview) _fade = 0; // black until the first picture
        _place = Place.Preview; _word = false;
        if (!_packs.TryGetValue(name, out FramePack? pack)) { LoadPreview(name); return; }
        Play(new Movie([pack], true, _buffers, loop, FpsOf(pet)));
        _playing = pet; _slowest = 0; _upload = 0; _uploads = 0;
    });

    void Play(Movie movie)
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
        _sound = _context!.Game.Audio.PlaySoundFile($"{Sounds}hit{tier}.ogg", 1f);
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

    void OnFrame(float seconds)
    {
        if (_context is not { } context) return;
        TellWorn(context, seconds);
        StepPlans(context, seconds);
        StepHollow(context, seconds);
        PlaceBuff(context, seconds);
        if (_place == Place.Closed) return;
        _frame = seconds; _time += seconds; _tableTime += seconds; _petTime += seconds;
        if (_place == Place.Cube) { StepCube(context, seconds); return; }
        if (_place is Place.Talk or Place.Stall) { StepStall(context, seconds); return; }
        _shopFade = Math.Min(1, _shopFade + seconds / 0.35f);
        FinishBanner(context);
        FinishPetPack();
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
        if (!started && movie.Started && _place == Place.Opening) _sound = context.Game.Audio.PlaySoundFile($"{Sounds}flip{TierOf(_drawn[_at])}.ogg", 1f);
        if (!started && movie.Started && _place == Place.Preview) _sound = context.Game.Audio.PlaySoundFile($"{Sounds}{Previews[_banner].Name}.ogg", 0.8f);
        if (!started && movie.Started && _place == Place.Pets && _playing >= 0) _sound = context.Game.Audio.PlaySoundFile($"{Sounds}{PreviewOf(_playing).Name}.ogg", 0.8f);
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
        float solid = _place == Place.Cube && _cubeShown < 1 || _place is Place.Talk or Place.Stall && _stallShown < 1 ? 0 : 1; // the last picture of the Reliquary covers everything and fades into the game
        ui.SetNextWindowBgAlpha(solid);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow("##" + Id, flags);
        OverlayCanvasInput mouse = ui.BeginCanvas("window", width, height, OverlayColors.Rgba(0, 0, 0, (byte)(solid * 255)));
        Action? click = _place == Place.Cube ? DrawCube(ui, mouse, width, height) : _place is Place.Talk or Place.Stall ? DrawStall(ui, mouse, width, height) : _place == Place.Shop ? DrawShop(ui, mouse, width, height) : _place == Place.Pets ? DrawPets(ui, mouse, width, height) : _place == Place.Pact ? DrawPact(ui, mouse, width, height) : DrawCinema(ui, mouse, width, height);
        ui.EndCanvas();
        if (_place == Place.Pets && _naming) DrawNameField(ui, width, height);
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

    /// <summary>The panels over a preview are drawn at this part of the size they were laid out in, so they cover less of the pet.</summary>
    const float PanelScale = 0.8f;
    const float PanelsLeft = 40, PanelsRight = 1873, PanelsTop = 36, RightTop = 88;

    /// <summary>The same coordinates, shrunk towards a point of the picture that stays where it is.</summary>
    static Fit Shrink(Fit fit, float x, float y) =>
        new(fit.Ui, fit.Left + x * fit.Scale * (1 - PanelScale), fit.Top + y * fit.Scale * (1 - PanelScale), fit.Scale * PanelScale);

    float Lit(Box box, bool over) => _lit[box] = Math.Clamp(_lit.GetValueOrDefault(box) + (over ? _frame : -_frame) / 0.14f, 0, 1);

    Action? DrawShop(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        float scale = Math.Min(height / ArtHeight, width / ArtWidth), left = MathF.Round((width - ArtWidth * scale) / 2), top = MathF.Round((height - ArtHeight * scale) / 2);
        Fit fit = new(ui, left, top, scale);
        const float whole = ArtWidth + 2 * ShopMargin;
        fit.Image(_shopBefore, -ShopMargin, 0, whole, ArtHeight, 1);
        fit.Image(_shop, -ShopMargin, 0, whole, ArtHeight, _shopFade);
        if (!_shop.IsValid) return null;

        float mx = (mouse.MouseX - left) / scale, my = (mouse.MouseY - top) / scale;
        Action? click = null;
        void Button(Box b, Action action)
        {
            bool over = mouse.IsHovered && b.Has(mx, my);
            if (over) click = action;
            float x0 = b.X - 6, y0 = b.Y - 4, w = b.W + 12, h = b.H + 8;
            fit.Image(_shopHover, x0, y0, w, h, Lit(b, over), 0xFFFFFF, (x0 + ShopMargin) / whole, y0 / ArtHeight, (x0 + w + ShopMargin) / whole, (y0 + h) / ArtHeight);
        }
        Life(fit);
        Button(CloseButton, Close);
        for (int i = 0; i < Banners; i++) { int banner = i; if (i != _banner) Button(Tab(i), () => Try(() => ShowBanner(banner))); }
        if (_banner < Previews.Length) Button(PreviewButton, ShowPreview);
        Box tab = new(40, 764, 291, 75);
        fit.Image(Picture("pets_tab"), tab.X, tab.Y, tab.W, tab.H, 1);
        bool overTab = mouse.IsHovered && tab.Has(mx, my);
        if (overTab) click = () => OpenPets(true);
        fit.Image(Picture("pets_tab_hover"), tab.X, tab.Y, tab.W, tab.H, Lit(tab, overTab));
        Button(OneButton, () => StartDraw(1));
        Button(TenButton, () => StartDraw(10));
        return click;
    }

    /// <summary>Drifting motes in the banner's colour: some behind the panels, some over the banner art, and a slow glow in the frame on the right.</summary>
    void Life(Fit fit)
    {
        OverlayTextureHandle dot = Picture("dot");
        (byte r, byte g, byte b) = Tint[_banner];
        uint tint = (uint)(b << 16 | g << 8 | r);
        float breath = 0.5f + 0.5f * MathF.Sin(_time * 1.5f);
        fit.Image(dot, Side.X + 60, Side.Y + 70, 400, 380, 0.05f + 0.07f * breath, tint);
        for (int i = 0; i < _seeds.Length; i++)
        {
            float[] s = _seeds[i];
            bool art = i >= 60, ember = _banner is 2 or 5;
            Box area = art ? Art : new(-ShopMargin, 85, ArtWidth + 2 * ShopMargin, ArtHeight - 85);
            float near = s[4] * s[4] * s[4], u = (s[1] + _time * (ember ? 0.11f : 0.05f) * (0.5f + s[3] * 0.9f + near) * 0.6f) % 1;
            float x = area.X + s[0] * area.W + MathF.Sin(_time * (0.5f + s[2]) + s[0] * 20) * 24, y = area.Y + area.H * (1 - u);
            float size = (1.4f + 2.6f * s[2] + 6 * near) * 4, half = size / 2;
            // Motes behind the panels hide there; those over the art stay inside its frame.
            bool hidden = art ? x - half < Art.X || x + half > Art.X + Art.W || y - half < Art.Y || y + half > Art.Y + Art.H
                : Touches(Mid, x, y, half) || Touches(Side, x, y, half) || x < 340 && y < 850 || y > 860 && x is > 330 and < 1380 || y < 210 && x is > 740 and < 1180;
            if (hidden) continue;
            fit.Image(dot, x - half, y - half, size, size, 0.75f * MathF.Sin(MathF.PI * u) * (0.55f + 0.45f * MathF.Sin(_time * (ember ? 7 : 2) * (0.6f + s[2]) + s[3] * 9)) * (near > 0.4f ? 0.4f : 1), tint);
        }
        static bool Touches(Box b, float x, float y, float r) => x + r > b.X && x - r < b.X + b.W && y + r > b.Y && y - r < b.Y + b.H;
    }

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

        if (_place == Place.Preview)
        {
            Fit panels = Shrink(fit, PanelsRight, RightTop);
            void Over(string name, Box b, Action? action)
            {
                float mx = (mouse.MouseX - panels.Left) / panels.Scale, my = (mouse.MouseY - panels.Top) / panels.Scale;
                bool over = action is not null && mouse.IsHovered && b.Has(mx, my);
                if (over) click = action;
                panels.Image(Picture(name), b.X, b.Y, b.W, b.H, _fade);
                if (action is not null) panels.Image(Picture(name + "_hover"), b.X, b.Y, b.W, b.H, Lit(b, over) * _fade);
            }
            click = DrawPetText(panels, mouse, Previews[_banner].Pet, 1, _fade); // the same text as in My Pets
            panels = Shrink(fit, PanelsLeft, PanelsTop);
            Over("close", PanelBack, BackToShop);
            Over("replay", PanelReplay, ShowPreview);
            return click;
        }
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
        void Plaque(string name, Box b, float x, Action action)
        {
            bool over = mouse.IsHovered && b.Has(mx, my);
            if (over) click = action;
            fit.Image(Picture("plaque_" + name), x, 880, 340, 130, shown);
            fit.Image(Picture("glow_" + name), x, 880, 340, 130, Lit(b, over) * shown);
        }
        Plaque("back", BackPlaque, 250, BackToShop);
        Plaque("continue", ContinuePlaque, 1330, () => StartDraw(_drawn.Length));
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
            fit.Image(Picture("card" + _drawn[i] + (i % 2 == 0 ? "a" : "b")), x - cw / 2, y - ch / 2, cw, ch, 1);
        }
        for (int i = 0; i < _drawn.Length; i++) if (i != over) Card(i, Lit(new Box(i, -1, 0, 0), false));
        if (over >= 0) Card(over, Lit(new Box(over, -1, 0, 0), true));
    }
}
