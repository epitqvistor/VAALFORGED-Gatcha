using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The window of the Hollow Reliquary. The server half rolls, takes the shards and hands out; here its answers are played (see CubeScene) over
/// clips of the background, and the buttons send wishes. Escape closes it at any time: what was drawn stays with the character.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    const float CubeFade = 0.36f, ClipBlend = 0.15f, AnswerTime = 3;
    const int AtlasRow = 12, AtlasRows = 8, TurnW = 336, TurnH = 366, CubeTurns = 85;
    static readonly string[] CubeClips = ["idle", "rift_open", "rift", "rift_close", "wager", "won", "lost", "end", "doom"];
    /// <summary>Everything drawn from a picture file; loaded one a frame while the window is still black.</summary>
    static readonly string[] CubePictures = ["cube_ash", "cube_ask", "cube_auto", "cube_buttons", "cube_glow", "cube_omen", "cube_panel", "cube_pop", "cube_rim", "cube_skull", "cube_soft", "cube_title", "cube_wake", "cube_words", .. BoardPictures,
        "close", "close_hover", "hollow_shard", "plan_text", "seal_text", "seal_tip", "seal_r1", "seal_r2", "seal_r3", "seal_r4", "seal_r6", "seal_r7"];
    static readonly Box CubeDraw = new(708, 848, 244, 64), CubeClaim = new(968, 848, 244, 64), CubeAuto = new(496, 858, 190, 44), CubeClose = new(1764, 24, 134, 66),
        PanelBackB = new(568, 699, 244, 64), PanelTake = new(839, 699, 244, 64), PanelWager = new(1110, 699, 244, 64), AskNo = new(703, 565, 244, 64), AskYes = new(975, 565, 244, 64);

    /// <summary>A look: the colour of the name, of the light in its tile and how strong that is, and of the rim of the rarest.</summary>
    static (uint Name, uint Light, float Strong, uint Rim) LookOf(CubeTile tile) => tile.Look switch // blue, green, red
    {
        "z" => (0x5C7AFF, 0x6A9AFF, 0.24f, 0x3C6AFF), "u" => (0x3A7BE0, 0x1C54B0, 0.34f, 0), "d" => (0xE6DBA7, 0x9A8F5F, 0.27f, 0), "m" => (0xFF8888, 0xB0504A, 0.34f, 0), "r" => (0x77FFFF, 0x3C96A6, 0.34f, 0), "k" => (0xC0DCE7, 0x7498A8, 0.28f, 0),
        "g" => (0x6BCFFF, 0x1C8AC9, 0.44f, 0x5AC6FF), "x" => (0x6BCFFF, 0x2078C8, 0.46f, 0), "s" => (0x2A39D2, 0x0A18B3, 0.44f, 0), "o" => (0x4A55E8, 0x0C1690, 0.42f, 0), _ => (0x97BDCD, 0x3C718A, 0.24f, 0),
    };

    /// <summary>The same, with a rim of gold for every Seal.</summary>
    static (uint Name, uint Light, float Strong, uint Rim) Rimmed(CubeTile tile) => LookOf(tile) is var look && look.Rim == 0 && CubeScene.Seal(tile) ? look with { Rim = 0x5AC6FF } : look;

    CubeScene? _scene;
    CubeState? _cube;                     // the last sound word of the server half
    CubeState? _cubeLater;                // one that came while an answer was still played
    bool _cubeOpen, _cubeAuto, _cubeAsking, _cubeWarned;
    float _cubeWait, _cubeShown, _cubeBlack, _cubeNoteFor, _cubePause;
    string _cubeNote = "", _cubeNote2 = "", _cubeCost = "", _cubeLine = "", _cubeMore = "";
    string[] _cubeTip = [];

    // Its files: read on other threads, freed when it closes.
    CancellationTokenSource? _cubeStop;
    Task? _cubeLoad;
    Task<byte[]>? _cubeTurn;
    ConcurrentDictionary<string, FramePack> _cubePacks = [];
    readonly Dictionary<string, (OverlayTextureHandle Picture, float W, float H)> _icons = [];
    readonly Queue<string> _iconsWanted = [];
    readonly List<string> _cubeOwn = []; // pictures that this window loaded; another may have some already
    readonly List<int> _cubeSounds = [];
    readonly List<Task> _cubeEnding = []; // work of closed windows and clips that still comes to its end; only unloading waits for it
    OverlayTextureHandle _cubeAtlas;

    // The clip on the screen and the one before it, which it covers; and the one made ready.
    readonly OverlayTextureHandle[] _cubePicture = new OverlayTextureHandle[2];
    int _cubeFront, _cubePictureAt;
    float _cubeMix = 1;
    Movie? _cubeMovie, _cubeNext;
    string _cubeClip = "", _cubeNextClip = "";
    // For the line in the log.
    readonly List<string> _cubePlayed = [];
    int _cubeSkipped, _cubeUploads;
    double _cubeDecode, _cubeUpload;
    float _cubeSlowest;

    // ---- the server half's words

    static bool IsSound(CubeState? s)
    {
        static bool Tiles(CubeTile[]? tiles, int most) => tiles is not null && tiles.Length <= most && tiles.All(t => t is { Name: not null, Kind: not null, Look: not null, Art: not null, Count: > 0 });
        if (s is not { Turn: >= 0, Shards: >= 0, Cost: >= 0, Wagers: >= 0, MostWagers: >= 0, Times: >= 0 and <= 3, Event: >= 0 and <= 6, Refused: not null } || !Tiles(s.Offers, CubeScene.Places) || s.Offers.Length != CubeScene.Places || !Tiles(s.Haul, 40) || s.HaulCount < s.Haul.Length || !Tiles(s.Rare, CubeScene.Places) || !Tiles(s.Gifts, 3)) return false;
        if (s.Event is not (2 or 6)) return true;
        if (s.Hit is < 0 or >= CubeScene.Places) return false;
        return s.Event == 6 || s.Haul.Length > 0 && (s.Gifts.Length == 0 || s.Gifts.Length > 1 && s.Rare.Length == 0 && s.Haul.Length >= s.Gifts.Length) && (s.Rare.Length == 0 || s.Rare.Length == CubeScene.Places && s.RareHit is >= 0 and < CubeScene.Places);
    }

    void OnCube(CubeState state)
    {
        if (_context is not { } context) return;
        if (!IsSound(state))
        {
            if (!_cubeWarned) context.Logger.Warn($"[{Id}] the server's word about the Reliquary is not sound.");
            _cubeWarned = true;
            return;
        }
        if (_place != Place.Cube)
        {
            if (state.Event != 1 || !CanDraw(context)) return;
            if (_place != Place.Closed) Close();
            OpenCube(state);
            return;
        }
        CubeScene scene = _scene!;
        CubeTile[] before = _cube!.Offers; bool quick = _cubeAuto;
        _cubeWait = 0;
        if (scene.Busy) { _cubeLater = state; return; }
        _cube = state;
        WantIcons(state);
        if (state.Refused.Length > 0) { (_cubeNote, _cubeNoteFor, _cubeAuto) = (state.Refused, 5, false); }
        if (state.Offers.Count(o => o.Look == "s") > before.Count(o => o.Look == "s")) _cubeAuto = false; // each new Red Skull is the player's to decide about
        if (!_cubeOpen) { scene.Show(state); return; }
        _cubeTip = [];
        switch (state.Event)
        {
            case 2 or 6: if (state.Gifts.Length > 0) PrepareSlit(); PreparePour(state, quick); scene.Draw(state, quick); break;
            case 3 or 4: scene.Wager(state); break;
            case 5: scene.End(); break;
            default: scene.Show(state); break;
        }
    }

    void Wish(int kind)
    {
        if (_context is not { } context || _cube is not { } cube || _scene is not { Busy: false, Over: false } || !_cubeOpen || _cubeWait > 0) return;
        if (kind == 1 ? cube.Shards < cube.Cost : cube.HaulCount == 0 || kind == 2 && cube.Wagers >= cube.MostWagers) { _cubeAuto = false; return; }
        _cubeAsking = false; _cubeNoteFor = 0; _cubeNote = "";
        _cubeWait = 0.001f; _cubeClaimed |= kind == 3;
        Send(context, new CubeWish(cube.Turn, kind));
    }

    // ---- opening and closing

    /// <summary>Whether rewards were claimed in this window. They fall when it is gone, so that nobody misses them behind it.</summary>
    bool _cubeClaimed;

    void OpenCube(CubeState state) => Try(() =>
    {
        _failed = false;
        _place = Place.Cube; HushHollow();
        _scene = new(_random);
        _cube = state;
        _scene.Show(state);
        (_cubeOpen, _cubeAuto, _cubeAsking, _cubeLater, _cubeWait, _cubeShown, _cubeBlack, _cubeNoteFor, _cubePictureAt, _cubeMix, _cubeClip, _cubeNextClip) = (false, false, false, null, 0, 1, 1, 0, 0, 1, "", "");
        (_cubeSkipped, _cubeUploads, _cubeDecode, _cubeUpload, _cubeSlowest) = (0, 0, 0, 0, 0);
        (_cubeNote, _cubeNote2, _cubeLine, _cubeMore, _cubeTip) = ("", "", "", "", []);
        _cubePlayed.Clear();
        _buffers.Most = 18;
        string[] files = [.. CubeClips.Select(c => FileOf($"cube_{c}.bin"))]; string turn = FileOf("cube_turn.bin");
        CancellationToken stop = (_cubeStop = new()).Token;
        ConcurrentDictionary<string, FramePack> packs = _cubePacks = [];
        LoadFires(state.Times, stop); LoadBoard(stop);
        string[] pours = [.. Enumerable.Range(0, CubeScene.Places).Select(k => FileOf($"plate_pour{k}.bin"))];
        _cubeTurn = Task.Run(() => Atlas(new FramePack(turn), stop), stop);
        _cubeLoad = Task.Run(() =>
        {
            for (int i = 0; i < files.Length && !stop.IsCancellationRequested; i++)
            {
                FramePack pack = packs[CubeClips[i]] = new FramePack(files[i]);
                // Picture buffers beforehand, so that none is made in the middle of the play.
                if (i == 0) foreach (byte[] b in Enumerable.Range(0, 16).Select(_ => _buffers.Take(pack.Width * pack.Height * 4)).ToArray()) _buffers.Give(b);
            }
            for (int k = 0; k < pours.Length && !stop.IsCancellationRequested; k++) packs[$"pour{k}"] = new FramePack(pours[k]);
        }, stop);
        WantIcons(state);
    });

    /// <summary>The turning cube, with the ground it stands on, as one picture of 12 x 8. Its edges are clear, so that it melts into the board.</summary>
    static byte[] Atlas(FramePack pack, CancellationToken stop)
    {
        if (pack is not { Width: TurnW, Height: TurnH, Count: CubeTurns }) throw new InvalidDataException("cube_turn.bin is of another kind");
        byte[] all = new byte[TurnW * AtlasRow * TurnH * AtlasRows * 4];
        Parallel.For(0, 4, part =>
        {
            Jpeg jpeg = new(); byte[] one = new byte[TurnW * TurnH * 4];
            for (int n = part; n < pack.Count && !stop.IsCancellationRequested; n += 4)
            {
                pack.Decode(jpeg, n, one);
                for (int y = 0; y < TurnH; y++)
                {
                    int edge = Math.Min(y, TurnH - 1 - y), to = ((n / AtlasRow * TurnH + y) * TurnW * AtlasRow + n % AtlasRow * TurnW) * 4;
                    for (int x = 0; x < TurnW; x++) one[(y * TurnW + x) * 4 + 3] = (byte)(255 * CubeScene.Smooth(0, 9, Math.Min(edge, Math.Min(x, TurnW - 1 - x))));
                    Buffer.BlockCopy(one, y * TurnW * 4, all, to, TurnW * 4);
                }
            }
        });
        return all;
    }

    void WantIcons(CubeState s)
    {
        foreach (CubeTile t in s.Offers.Concat(s.Rare).Concat(s.Gifts).Concat(s.Haul.Reverse()))
            if (t.Art.Length > 0 && SealPicture(t) is null && !_icons.ContainsKey(t.Art) && !_iconsWanted.Contains(t.Art)) _iconsWanted.Enqueue(t.Art);
    }

    /// <summary>A Seal's picture is the mod's own.</summary>
    static string? SealPicture(CubeTile t) => t.Kind switch { "Magic Seal" => "seal_r1", "Rare Seal" => "seal_r6", "Greater Seal" => "seal_r2", "Codicil" => "seal_r3", "Mythic Seal" => t.Art.EndsWith("/FlameSeal.dds", StringComparison.Ordinal) ? "seal_r7" : "seal_r4", _ => null };

    void CloseCube(IClientContext context, bool silent = true)
    {
        if (_scene is null) return;
        _cubeStop?.Cancel();
        DropMovie(ref _cubeMovie); DropMovie(ref _cubeNext); DropBoard(); DropFires();
        ReportCube(context);
        _cubeEnding.AddRange(new[] { _cubeLoad, _cubeTurn }.OfType<Task>().Where(t => !t.IsCompleted));
        (_scene, _cube, _cubeLater, _cubeStop, _cubeLoad, _cubeTurn) = (null, null, null, null, null, null);
        _cubePacks = []; _iconsWanted.Clear();
        for (int i = 0; i < 2; i++) Drop(ref _cubePicture[i]);
        Drop(ref _cubeAtlas);
        foreach (OverlayTextureHandle icon in _icons.Values.Select(i => i.Picture).Where(p => p.IsValid)) context.Game.Overlay.DestroyTexture(icon);
        _icons.Clear();
        foreach (string name in _cubeOwn.Where(_pictures.ContainsKey)) { OverlayTextureHandle picture = _pictures[name]; Drop(ref picture); _pictures.Remove(name); }
        _cubeOwn.Clear();
        if (silent) foreach (int channel in _cubeSounds) context.Game.Audio.StopChannel(channel); // at its own end the last sound fades away over the game
        _cubeSounds.Clear();
        _buffers.Most = 12;
    }

    /// <summary>No thread may run this assembly when the mod is unloaded.</summary>
    void AwaitCube()
    {
        foreach (Task task in _cubeEnding) try { task.Wait(2000); } catch (AggregateException) { } // a cancelled or failed one is over too
        _cubeEnding.Clear();
    }

    void DropMovie(ref Movie? movie)
    {
        if (movie is not { } old) return;
        movie = null;
        _cubeSkipped += old.Skipped; _cubeDecode = Math.Max(_cubeDecode, old.DecodeMs);
        _cubeEnding.RemoveAll(t => t.IsCompleted);
        _cubeEnding.Add(Task.Run(old.Dispose)); // it waits for the decodes that still run, which must not hold up the game
    }

    void ReportCube(IClientContext context)
    {
        if (_cubePlayed.Count == 0) return;
        context.Logger.Info($"[{Id}] Reliquary: clips {string.Join(" ", _cubePlayed)}, skipped {_cubeSkipped}, decode {_cubeDecode:0.0} ms, upload {_cubeUpload / Math.Max(1, _cubeUploads):0.0} ms, slowest game frame {_cubeSlowest * 1000:0} ms.");
    }

    /// <summary>Escape: back from the question, from the haul, out of the window.</summary>
    void CubeBack()
    {
        if (_cubeAsking) _cubeAsking = false;
        else if (_scene is { PanelOpen: true, Busy: false } && _cubeWait == 0) ShowHaul(false);
        else Close();
    }

    void ShowHaul(bool open)
    {
        if (_scene is not { Busy: false } scene || _cubeWait > 0 || open && _cube is not { HaulCount: > 0 }) return;
        _cubeAuto = _cubeAsking = false;
        scene.OpenPanel(open);
        scene.Expect(open ? "end" : null);
    }

    void AskWager(bool ask) { _cubeAsking = ask; _scene?.Expect(ask ? "wager" : "end"); }

    void ToggleAuto()
    {
        _cubeAuto = !_cubeAuto;
        if (_cubeAuto) Wish(1);
    }

    // ---- time

    void PlayCube(string name, float volume) { _cubeSounds.RemoveAll(c => !_context!.Game.Audio.IsChannelPlaying(c) && _cubeSounds.Count > 24); _cubeSounds.Add(_context!.Game.Audio.PlaySoundFile($"{Sounds}cube_{name}.ogg", volume)); }

    void StepCube(IClientContext context, float seconds)
    {
        if (_scene is not { } scene || _cube is not { } cube) return;
        if ((_cubeLoad?.Exception ?? _cubeTurn?.Exception) is { } error) { Fail(error.GetBaseException().Message); return; }
        if (_cubeOpen) _cubeSlowest = Math.Max(_cubeSlowest, seconds);

        // One picture a frame.
        if (_cubePictureAt < CubePictures.Length)
        {
            string name = CubePictures[_cubePictureAt++];
            if (!_pictures.ContainsKey(name)) { _cubeOwn.Add(name); Picture(name); }
        }
        if (_failed) return;
        if (_iconsWanted.TryDequeue(out string? art))
        {
            OverlayTextureHandle icon = context.Game.Overlay.LoadGameTexture(art);
            _icons[art] = icon.IsValid && context.Game.Overlay.TryGetTextureSize(icon, out uint w, out uint h) && w > 0 && h > 0 ? (icon, w, h) : (icon, 1, 1);
            if (!icon.IsValid) context.Logger.Info($"[{Id}] no picture {art}.");
        }
        if (_cubeTurn is { IsCompletedSuccessfully: true } turn && !_cubeAtlas.IsValid) { _cubeAtlas = context.Game.Overlay.CreateOrUpdateTexture(TurnW * AtlasRow, TurnH * AtlasRows, turn.Result); _cubeTurn = null; }

        StepClip(context, scene, seconds);
        if (_cubeMovie is { Error: { } broken }) { Fail(broken); return; }
        if (!_cubeOpen)
        {
            if (_cubeMovie is not { Ready: true } || _cubeLoad is not { IsCompleted: true } || !_cubeAtlas.IsValid || _cubePictureAt < CubePictures.Length || cube.Offers.Any(o => _iconsWanted.Contains(o.Art))) return;
            if (!BoardReady() || !FiresReady(context, cube)) return;
            _cubeOpen = true;
            return;
        }
        _cubeBlack = Math.Max(0, _cubeBlack - seconds / CubeFade);
        if (_cubeBlack < 0.35f && !scene.Over) scene.Stir(PlayCube);
        StepSmoke(context, scene, seconds); StepSlit(context, scene, seconds);
        bool played = scene.Busy;
        scene.Step(seconds, _cubeClip == scene.Clip && _cubeMovie is { Started: true }, PlayCube);
        StepBoard(context, scene, seconds);
        if (scene.Over)
        {
            // The game comes back: quickly after a loss, slowly out of the white of the end.
            _cubeShown -= seconds / (scene.Clip == "end" ? 0.7f : 0.5f);
            if (_cubeShown <= 0) { CloseCube(context, silent: false); Close(); }
            return;
        }
        if (scene.Busy) return;
        if (_cubeLater is { } later) { _cubeLater = null; if (later.Event >= 4) { Close(); return; } _cube = later; WantIcons(later); scene.Show(later); }
        if (played) _cubePause = 0.09f;
        _cubeNoteFor = Math.Max(0, _cubeNoteFor - seconds);
        if (_cubeWait > 0 && (_cubeWait += seconds) >= AnswerTime) { _cubeWait = 0; _cubeAuto = false; Send(context, new CubeAsk()); }
        if (_cubeAuto && _cubeWait == 0 && (_cubePause -= seconds) <= 0) Wish(1);
    }

    /// <summary>Plays the clip that the scene wants, once its first pictures are ready; until then the one before goes on.</summary>
    void StepClip(IClientContext context, CubeScene scene, float seconds)
    {
        string? wanted = _cubeClip != scene.Clip ? scene.Clip : scene.Next;
        if (wanted is not null && _cubeNextClip != wanted && _cubePacks.TryGetValue(wanted, out FramePack? pack))
        {
            DropMovie(ref _cubeNext);
            // The hands move alike in all clips, so a clip that repeats begins where the one before it left them.
            int start = wanted switch { "rift" => 60, "idle" => _cubeClip switch { "rift_close" => 44, "won" => 150, _ => 0 }, _ => 0 };
            _cubeNext = new([pack], wanted is "idle" or "rift", _buffers, 0, 60, start);
            _cubeNextClip = wanted;
        }
        _cubeNext?.Prepare();
        if (_cubeClip != scene.Clip && _cubeNextClip == scene.Clip && _cubeNext is { Ready: true })
        {
            DropMovie(ref _cubeMovie);
            (_cubeMovie, _cubeNext, _cubeClip, _cubeNextClip) = (_cubeNext, null, _cubeNextClip, "");
            _cubeFront = 1 - _cubeFront; _cubeMix = _cubePlayed.Count == 0 ? 1 : 0;
            _cubePlayed.Add(_cubeClip);
        }
        if (_cubeMovie is not { } movie) return;
        if (!_cubeOpen) { movie.Prepare(); return; } // its clock starts when all else is loaded
        movie.Step(seconds, rgba =>
        {
            long from = Stopwatch.GetTimestamp();
            _cubePicture[_cubeFront] = context.Game.Overlay.CreateOrUpdateTexture((uint)movie.Width, (uint)movie.Height, rgba, _cubePicture[_cubeFront]);
            _cubeUpload += Stopwatch.GetElapsedTime(from).TotalMilliseconds; _cubeUploads++;
        });
        _cubeMix = Math.Min(1, _cubeMix + seconds / ClipBlend);
    }

    // ---- drawing

    Action? DrawCube(IOverlayDraw ui, OverlayCanvasInput mouse, float width, float height)
    {
        if (_scene is not { } scene || _cube is not { } cube || !_cubeOpen) return null;
        Fit fit = Cinema(ui, width, height);
        float mx = mouse.IsHovered ? (mouse.MouseX - fit.Left) / fit.Scale : -9999, my = (mouse.MouseY - fit.Top) / fit.Scale;
        Action? click = null;
        if (_cubeMix < 1) fit.Image(_cubePicture[1 - _cubeFront], 0, 0, ArtWidth, ArtHeight, _cubeShown);
        fit.Image(_cubePicture[_cubeFront], 0, 0, ArtWidth, ArtHeight, _cubeMix * _cubeShown);

        bool still = !scene.Busy && _cubeWait == 0, panel = scene.PanelOpen || scene.Panel > 0;
        float board = scene.Board;
        (CubeTile Tile, float X, float Top, float Bottom)? tip = null;
        DrawKeeper(fit, scene, before: false);
        if (board > 0) { DrawBoard(fit, scene); tip = DrawSockets(fit, scene, still && !panel, mx, my); }
        if (scene.Tray > 0) tip = DrawRack(fit, scene, still && !panel, mx, my) ?? tip;
        DrawKeeper(fit, scene, before: true);
        DrawSlit(fit, scene);
        DrawFlights(fit, scene);
        if (board > 0) click = DrawCubeButtons(fit, scene, cube, still && !panel, mx, my);
        DrawCards(fit, scene);
        DrawBursts(fit, scene); DrawAir(fit, scene);
        DrawLights(fit, scene);
        DrawPetals(fit, scene);
        if (scene.Dark > 0) ui.CanvasRect(0, 0, width, height, OverlayColors.Rgba(4, 1, 1, (byte)(scene.Dark * 255)), true);
        DrawAsh(fit, scene);
        fit.Image(Picture("cube_title"), 40, 20, 520, 70, _cubeShown * (scene.Clip == "end" ? board : 1));
        if (still && !panel) { if (CubeClose.Has(mx, my)) click = Close; }
        fit.Image(Picture("close"), CubeClose.X, CubeClose.Y, CubeClose.W, CubeClose.H, board);
        fit.Image(Picture("close_hover"), CubeClose.X, CubeClose.Y, CubeClose.W, CubeClose.H, Lit(CubeClose, still && !panel && CubeClose.Has(mx, my)) * board);
        fit.Image(Picture("cube_pop"), 0, 0, ArtWidth, ArtHeight, scene.Pop);
        if (scene.Panel > 0)
        {
            var (at, what) = DrawHaul(ui, fit, scene, cube, still && scene.PanelOpen, mx, my, width, height);
            tip = at; click = what;
        }
        if (scene.Word >= 0)
        {
            float t = scene.WordT, a = t < 0.16f ? t / 0.16f : t < 0.78f ? 1 : 1 - (t - 0.78f) / 0.22f, k = 1 + 0.16f * MathF.Pow(1 - Math.Min(1, t / 0.16f), 2) - 0.02f * t;
            fit.Image(Picture("cube_words"), 960 - 500 * k, 882 - 60 * k, 1000 * k, 120 * k, a * _cubeShown, 0xFFFFFF, 0, scene.Word / 3f, 1, (scene.Word + 1) / 3f);
        }
        _cubeTip = tip is { } over ? TipOf(over.Tile) : [];
        if (tip is { } here) DrawTip(fit, here.Tile, here.X, here.Top, here.Bottom);
        if (_cubeBlack > 0) ui.CanvasRect(0, 0, width, height, OverlayColors.Rgba(0, 0, 0, (byte)(_cubeBlack * 255)), true);
        // A click anywhere stops Auto Draw.
        return _cubeAuto ? () => _cubeAuto = false : click;
    }

    void Glow(Fit fit, float x, float y, float r, float alpha, uint rgb) => fit.Image(Picture("cube_glow"), x - r, y - r, r * 2, r * 2, alpha, rgb);

    void DrawCell(Fit fit, CubeTile tile, float x, float y, float alpha, uint shade, float scale, float white, float time, int times = 1)
    {
        var look = Rimmed(tile);
        if (times > 1) fit.Image(Picture("cube_soft"), x - 38, y - 38, 76, 76, (0.62f + 0.12f * MathF.Sin(time * 2.4f + x)) * alpha, 0x2C7CD8);
        fit.Image(Picture("cube_soft"), x - 38, y - 38, 76, 76, look.Strong * alpha, look.Light);
        if (look.Rim != 0) fit.Image(Picture("cube_rim"), x - 37, y - 37, 74, 74, (0.2f + 0.25f * (0.5f + 0.5f * MathF.Sin(time * 2.4f))) * alpha, look.Rim);
        DrawReward(fit, tile, x, y - 1, 42 * scale, alpha, shade);
        if (white > 0) Glow(fit, x, y, 52, white * 0.55f * alpha, 0xD8F2FF);
        if (tile.Count > 1) Number(fit, tile.Count, x + 30, y + 12, 19, alpha * (shade >= 0x808080 ? 1 : 0));
        DrawTimes(fit, times, x - 20, y + 23, 0.5f, alpha * (shade >= 0x808080 ? 1 : 0));
    }

    static string InText(int number) => number.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>A number with a dark edge, its end at <paramref name="right"/>.</summary>
    void Number(Fit fit, int number, float right, float y, float size, float alpha) => Edged(fit, InText(number), right - Wide(InText(number), size), y, 0xFFFFFF, size, alpha);

    void Edged(Fit fit, string text, float x, float y, uint rgb, float size, float alpha)
    {
        if (alpha <= 0) return;
        foreach (var (dx, dy) in new[] { (-1.5f, 0f), (1.5f, 0f), (0f, -1.2f), (0f, 2.2f) }) Write(fit, text, x + dx, y + dy, 0, alpha * 0.6f, size: size);
        Write(fit, text, x, y, rgb, alpha, size: size);
    }

    /// <summary>A plaque with its words: normal, lit under the mouse, dark while it cannot be used.</summary>
    Action? Plaque(Fit fit, int row, Box box, bool works, bool usable, float mx, float my, float alpha, Action action)
    {
        bool over = usable && works && box.Has(mx, my);
        float lit = Lit(box, over);
        void Look(int column, float a) => fit.Image(Picture("cube_buttons"), box.X - 2, box.Y, 249, 64, a, 0xFFFFFF, (column * 250 + 1) / 750f, row / 6f, (column * 250 + 250) / 750f, (row + 1) / 6f);
        float ready = _lit[box with { W = -1 }] = Math.Clamp(_lit.GetValueOrDefault(box with { W = -1 }, works ? 1 : 0) + (works ? _frame : -_frame) / 0.14f, 0, 1);
        if (ready < 1) Look(2, alpha);
        Look(0, ready * alpha); Look(1, lit * ready * alpha);
        return over ? action : null;
    }

    Action? DrawCubeButtons(Fit fit, CubeScene scene, CubeState cube, bool still, float mx, float my)
    {
        Action? click = null;
        float a = scene.Board;
        bool enough = cube.Shards >= cube.Cost, idle = !scene.Busy && _cubeWait == 0;
        string cost = _cubeCost = cube.Cost == 0 ? "Free" : InText(cube.Cost), rest = cube.Cost == 0 ? $" draw, {InText(cube.Shards)} shards left" : $" of {InText(cube.Shards)} shards";
        float whole = 44 + 6 + Wide(cost, 22) + Wide(rest, 18), from = 830 - whole / 2;
        fit.Image(Picture("hollow_shard"), from, 803, 44, 44, a);
        Edged(fit, cost, from + 50, 809, enough ? 0xFFFFFF : 0x3C60E0u, 22, a); Edged(fit, rest, from + 50 + Wide(cost, 22), 812, 0x7C9AA9, 18, a);
        click = Plaque(fit, 0, CubeDraw, idle && enough, still, mx, my, a, () => Wish(1)) ?? click;
        click = Plaque(fit, 1, CubeClaim, idle && cube.HaulCount > 0, still, mx, my, a, () => ShowHaul(true)) ?? click;
        bool auto = still && CubeAuto.Has(mx, my);
        float knob = _lit[new Box(0, -41, 0, 0)] = Math.Clamp(_lit.GetValueOrDefault(new Box(0, -41, 0, 0)) + (_cubeAuto ? _frame : -_frame) / 0.15f, 0, 1);
        uint bright = Mix(0xD8D8D8, 0xFFFFFF, Lit(CubeAuto, auto));
        fit.Image(Picture("cube_auto"), 492, 855, 200, 50, a, bright, 0, 0, 1, 0.5f); fit.Image(Picture("cube_auto"), 492, 855, 200, 50, a * knob, bright, 0, 0.5f, 1, 1);
        if (auto) click = ToggleAuto;
        _cubeLine = cube.HaulCount > 0 && !scene.Over ? "Unclaimed rewards are lost with the map." : "";
        string line = _cubeNoteFor > 0 ? _cubeNote : _cubeLine;
        if (scene.Times > 1 && scene.Gaze > 1.2f) { string hers = scene.Times == 3 ? "The Thornbound Bride triples your rewards." : "The Thornbound Bride doubles your rewards."; Edged(fit, hers, 960 - Wide(hers, 19) / 2, 950, 0x8CD0FF, 19, a * Math.Min(1, (scene.Gaze - 1.2f) * 2)); }
        if (line.Length > 0) Edged(fit, line, 960 - Wide(line, 19) / 2, 922, _cubeNoteFor > 0 ? 0x5C7AE8u : 0x7C9AA9, 19, a * (_cubeNoteFor > 0 ? Math.Min(1, _cubeNoteFor) : 0.9f));
        return click;
    }

    /// <summary>The light with its tail, the ball of the golden tile, the beams and the sparks: soft spots close enough together to be one.</summary>
    void DrawLights(Fit fit, CubeScene scene)
    {
        const uint warm = 0xB2E2FF, ember = 0x3084FF, hot = 0xEEFAFF, gold = 0x4098FF, core = 0x9CD8FF;
        if (scene.Beam > 0.003f)
            for (int i = 0; i < 1; i++)
                foreach (var (wide, strong) in new[] { (150f, 0.42f), (34f, 0.5f) })
                {
                    fit.Image(Picture("cube_glow"), CubeScene.MidX - 1250, CubeScene.MidY - wide / 2, 2500, wide, scene.Beam * strong, warm);
                    fit.Image(Picture("cube_glow"), CubeScene.MidX - wide / 2, CubeScene.MidY - 900, wide, 1800, scene.Beam * strong, warm);
                }
        if (scene.Ball.Alpha > 0)
        {
            var (x, y, r, a) = scene.Ball;
            Glow(fit, x, y, r * 3.2f, a * 0.6f, ember); Glow(fit, x, y, r * 1.7f, a, warm); Glow(fit, x, y, r * 0.8f, a, hot);
            for (int ring = 0; ring < 3; ring++) // sparks that circle it, each ring tilted another way
                for (int i = 0; i < 26; i++)
                {
                    float at = scene.Time * (2.4f - 0.5f * ring) + i * 0.09f, tilt = scene.Time * 0.5f + ring * 1.1f, ex = MathF.Cos(at) * r * (0.95f + 0.22f * ring), ey = MathF.Sin(at) * r * (0.36f + 0.1f * ring);
                    Glow(fit, x + ex * MathF.Cos(tilt) - ey * MathF.Sin(tilt), y + ex * MathF.Sin(tilt) + ey * MathF.Cos(tilt), 2 + 4f * i / 26, a * 0.7f * i / 26, 0xA6E2FF);
                }
        }
        foreach (ref readonly CubeScene.Spark s in scene.Sparks)
        {
            if (s.Life <= 0) continue;
            float k = Math.Clamp(s.Age * 6, 0, 1) * Math.Clamp((s.Life - s.Age) / s.Life * 1.6f, 0, 1);
            Glow(fit, s.X, s.Y, s.Size * 5, k * 0.40f, s.Warm ? gold : ember); Glow(fit, s.X, s.Y, s.Size * 1.7f, k * 0.9f, core);
        }
    }

    static float Apart((float X, float Y) a, (float X, float Y) b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>What is left of the rewards, on its way into the skull. The picture holds each flake turned eight ways.</summary>
    void DrawAsh(Fit fit, CubeScene scene)
    {
        if (scene.Eating < 0) return;
        foreach (ref readonly CubeScene.Flake f in scene.Flakes)
        {
            float t = f.Life <= 0 ? -1 : (f.Age - f.Wait) / f.Life;
            if (t is < 0 or >= 1) continue;
            float e = t * t * (1.6f - 0.6f * t), swing = f.Swing * (1 - t) * MathF.Sin(t * MathF.PI), x = f.X + (f.ToX - f.X) * e + MathF.Cos(f.Turn + t * 5) * swing, y = f.Y + (f.ToY - f.Y) * e - MathF.Sin(MathF.PI * t) * f.Up + MathF.Sin(f.Turn + t * 5) * swing * 0.5f;
            float r = f.Size * (1 - 0.62f * e), a = Math.Clamp(t * 9, 0, 1) * Math.Clamp((1 - t) * 7, 0, 1);
            int turn = ((int)MathF.Floor((f.Turn + t * f.Spin) / MathF.Tau * 8) % 8 + 8) % 8;
            fit.Image(Picture("cube_ash"), x - r, y - r, r * 2, r * 2, a, 0xFFFFFF, turn / 8f, f.Kind / 5f, (turn + 1) / 8f, (f.Kind + 1) / 5f);
            if (f.Hot) Glow(fit, x, y, r * 2.2f, a * 0.5f * (1 - t * 0.5f), 0x3084FF);
        }
    }

    ((CubeTile, float, float, float)? Tip, Action? Click) DrawHaul(IOverlayDraw ui, Fit fit, CubeScene scene, CubeState cube, bool still, float mx, float my, float width, float height)
    {
        (CubeTile, float, float, float)? tip = null; Action? click = null;
        float a = scene.Panel; bool idle = !scene.Busy && _cubeWait == 0;
        ui.CanvasRect(0, 0, width, height, OverlayColors.Rgba(5, 4, 3, (byte)(a * 184)), true);
        fit.Image(Picture("cube_panel"), 445, 165, 1030, 670, a);
        for (int i = 0; i < scene.Haul.Length; i++)
        {
            float x = 522 + i % 10 * 88 + 43, y = 269 + i / 10 * 86 + 43, t = Math.Clamp((scene.Doubled - i * 0.028f) / 0.52f, 0, 1), size = t >= 1 ? 1 : t < 0.4f ? 0.8f + 0.32f * t / 0.4f : 1.12f - 0.12f * (t - 0.4f) / 0.6f;
            DrawCell(fit, scene.Haul[i], x, y, a, 0xFFFFFF, size, t < 1 ? 1 - t : 0, scene.Time, scene.Many(scene.Haul[i]) ? scene.Times : 1);
            if (still && !_cubeAsking && Math.Abs(mx - x) < 43 && Math.Abs(my - y) < 43) tip = (scene.Haul[i], x, y - 43, y + 43);
        }
        _cubeMore = scene.HaulCount > scene.Haul.Length ? $"and {InText(scene.HaulCount - scene.Haul.Length)} more" : "";
        _cubeNote2 = cube.Wagers >= cube.MostWagers ? "The Reliquary will not wager again." : "Claiming, or losing a wager, ends the Reliquary.";
        if (_cubeMore.Length > 0) Write(fit, _cubeMore, 1398 - Wide(_cubeMore, 19), 616, Cream, a, size: 19);
        string note = _cubeNoteFor > 0 ? _cubeNote : _cubeNote2;
        Write(fit, note, 960 - Wide(note, 20) / 2, 650, _cubeNoteFor > 0 ? 0x5C7AE8u : 0x7C9AA9, a, size: 20);
        bool usable = still && !_cubeAsking;
        click = Plaque(fit, 2, PanelBackB, idle, usable, mx, my, a, () => ShowHaul(false)) ?? click;
        click = Plaque(fit, 3, PanelTake, idle && cube.HaulCount > 0, usable, mx, my, a, () => Wish(3)) ?? click;
        click = Plaque(fit, 4, PanelWager, idle && cube.HaulCount > 0 && cube.Wagers < cube.MostWagers, usable, mx, my, a, () => AskWager(true)) ?? click;
        float ask = Lit(new Box(0, -42, 0, 0), _cubeAsking);
        if (ask <= 0) return (tip, click);
        ui.CanvasRect(0, 0, width, height, OverlayColors.Rgba(5, 4, 3, (byte)(ask * 130)), true);
        fit.Image(Picture("cube_ask"), 580, 365, 760, 330, ask);
        click = Plaque(fit, 5, AskNo, true, _cubeAsking && still, mx, my, ask, () => AskWager(false)) ?? (_cubeAsking ? null : click);
        click = Plaque(fit, 4, AskYes, true, _cubeAsking && still, mx, my, ask, () => Wish(2)) ?? click;
        return (tip, click);
    }

    /// <summary>What is said of a reward: its name, its kind, how many, and its chance for one tile.</summary>
    static string[] TipOf(CubeTile t)
    {
        List<string> lines = [t.Name, t.Tier == 0 ? t.Kind + ", tier 0" : t.Kind];
        if (t.Count > 1) lines.Add($"Stack: {InText(t.Count)}");
        if (t.Chance > 0) lines.Add($"1 in {InText((int)Math.Round(1 / Math.Max(t.Chance, 1e-9)))} {(t.Rare ? "offerings" : "draws")}");
        return [.. lines];
    }

    void DrawTip(Fit fit, CubeTile tile, float x, float top, float bottom)
    {
        string[] text = TipOf(tile);
        List<string> lines = [.. text.Skip(1).SelectMany(l => Wrap(l, 384, 18))];
        bool caps = text[0].All(c => c < 127); // the small capitals have no other letters
        float name = Wide(text[0], 24) * 1.08f, w = Math.Clamp(Math.Max(name, lines.Max(l => Wide(l, 18))) + 40, 240, 460), h = 50 + lines.Count * 25 + 12;
        float left = Math.Clamp(x - w / 2, 20, ArtWidth - 20 - w), y = top - h - 10 < 90 ? bottom + 10 : top - h - 10;
        Slice(fit, "seal_tip", new(left, y, w, h));
        uint colour = LookOf(tile).Name;
        if (caps) Caps(fit, text[0], left + w / 2, y + 8, colour, 24, w - 28, centred: true); else Write(fit, text[0], left + (w - Wide(text[0], 25)) / 2, y + 9, colour, most: w - 28, size: 25);
        for (int i = 0; i < lines.Count; i++) Write(fit, lines[i], left + (w - Wide(lines[i], 18)) / 2, y + 46 + i * 25, 0x7C9AA9, size: 18);
    }
}
