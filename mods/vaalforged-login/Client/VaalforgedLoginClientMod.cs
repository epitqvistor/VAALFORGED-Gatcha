using System.Text;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.VaalforgedLogin.Client;

/// <summary>
/// The login screen of The Hollow Reliquary: a film of the hall, drawn with LECE's overlay over the game's own background and logo, and quiet
/// music. The game's windows (login, options, messages) stay visible and usable: the film is left out where they are, and it takes no clicks.
/// If the login window cannot be found, nothing is drawn and the screen stays the game's own.
/// </summary>
public sealed class VaalforgedLoginClientMod : IClientMod
{
    const string Id = "vaalforged-login", FilmFile = "Art/Mods/" + Id + "/login.bin", MusicFile = "Audio/Mods/" + Id + "/login.ogg";
    const int Fps = 30, MostControls = 600;
    const float VirtualHeight = 1600, Border = 11, FadeIn = 0.8f, FadeOut = 0.9f, LongestStep = 0.05f, MusicFadeIn = 4, MusicFadeOut = 1.5f, LookEvery = 0.05f;

    /// <summary>The player's choices, from settings.json.</summary>
    sealed class Choices { public bool Scene { get; set; } = true; public double Music { get; set; } = 0.8; }

    IClientContext? _context;
    Choices _choices = new();
    Film? _film;
    OverlayTextureHandle _picture;
    List<Area> _windows = [], _buttons = [];
    Dictionary<nint, Pane> _panes = [];
    Area _loginHole;
    float _width, _height; // of the game's window, in points
    bool _loginSeen, _failed, _musicAsked;
    float _fade, _wait, _waited, _loud;
    int _music;
    string _log = "";
    PreGameScreen _cameraSeen;

    public void Load(IClientContext context)
    {
        _context = context;
        OnSettings();
        context.Settings.Changed += OnSettings;
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id, Draw, priority: -1000, drawWhenHidden: true));
        context.Game.Frame += OnFrame;
        context.Logger.Info($"[{Id}] loaded (SDK {context.SdkVersion}).");
    }

    public void Unload()
    {
        if (_context is not { } context) return;
        context.Game.Frame -= OnFrame;
        context.Settings.Changed -= OnSettings;
        DropPanes(context);
        StopFilm();
        StopMusic();
        _context = null;
    }

    void OnSettings()
    {
        if (_context is not { } context) return;
        _choices = context.Settings.Load<Choices>();
        Volume(_loud);
    }

    void OnFrame(float seconds)
    {
        if (_context is not { } context || _failed) return;
        try
        {
            if (context.Game.Screens.CurrentPreGameScreen == PreGameScreen.Login && _choices.Scene) Login(context, seconds);
            else Leave(seconds);
            Camera(context);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException) { Fail(e.Message); }
    }

    /// <summary>Writes the menu camera to the log once for each screen: the hall behind the characters is made for it.</summary>
    void Camera(IClientContext context)
    {
        PreGameScreen screen = context.Game.Screens.CurrentPreGameScreen;
        if (screen == _cameraSeen || screen is not (PreGameScreen.Login or PreGameScreen.SelectCharacter)) return;
        CameraState camera = context.Game.Camera.GetState();
        if (!camera.IsValid) return;
        _cameraSeen = screen;
        context.Logger.Info(FormattableString.Invariant($"[{Id}] camera on {screen}: {camera.Position}, fov {camera.Fov}, view {camera.ViewportWidth} x {camera.ViewportHeight}, matrix {string.Join(' ', camera.ViewProjectionMatrix)}"));
    }

    void Login(IClientContext context, float seconds)
    {
        if ((_wait -= seconds) <= 0) { _wait = LookEvery; Look(context); }
        if (!_loginSeen)
        {
            if (_waited < 10 && (_waited += seconds) >= 10) context.Logger.Warn($"[{Id}] the login window was not found: the screen stays the game's own.");
            return;
        }
        if (!context.Game.Overlay.IsAvailable) return;
        _film ??= new Film(new FramePack(Path.Combine(context.ModDirectory, "files", FilmFile.Replace('/', Path.DirectorySeparatorChar))), Fps);
        _film.Step(seconds, rgba => Show(context.Game.Overlay, _film, rgba));
        if (_film.Error is { } error) { Fail(error); return; }
        if (!_film.Started || !_picture.IsValid) return;
        _fade = Math.Min(1, _fade + seconds / FadeIn);
        foreach (Pane pane in _panes.Values) pane.Darken(); // the old background shows through the game's window and behind its text (see Glass)
        if (!_musicAsked) { _musicAsked = true; _loud = 0; _music = context.Game.Audio.PlaySoundFile(MusicFile, 0.01f, true); }
        if (_loud < 1) Volume(_loud = Math.Min(1, _loud + seconds / MusicFadeIn));
    }

    void Show(IOverlayService overlay, Film film, byte[] rgba)
    {
        _picture = overlay.CreateOrUpdateTexture((uint)film.Width, (uint)film.Height, rgba, _picture);
        if (_width < 1 || _height < 1) return;
        foreach (Pane pane in _panes.Values) pane.Show(overlay, rgba, film.Width, film.Height, InPicture(Pixels(pane), film));
    }

    /// <summary>Gives the game's controls their own colours back. Only those still on the screen: the lines about connecting stay after the
    /// login screen, the login window does not.</summary>
    void DropPanes(IClientContext context)
    {
        if (_panes.Count == 0) return;
        int count = 0;
        void Find(IReadOnlyList<IUiControl> controls, int depth)
        {
            foreach (IUiControl control in controls)
            {
                if (++count > MostControls) return;
                if (_panes.TryGetValue(control.NativeHandle, out Pane? pane)) { pane.Control = control; pane.Lighten(); }
                else if (depth < 6) Find(control.GetChildren(), depth + 1);
            }
        }
        if (context.Game.Ui.GetRootControl() is { } root) Find(root.GetChildren(), 1);
        foreach (Pane pane in _panes.Values) pane.Drop(context.Game.Overlay);
        _panes = [];
    }

    void Leave(float seconds)
    {
        if (_context is { } context && _panes.Count > 0) DropPanes(context);
        if (_film is not null && !Dissolve(seconds)) StopFilm();
        if (_music != 0)
        {
            _loud -= seconds / MusicFadeOut;
            if (_loud <= 0) StopMusic(); else Volume(_loud);
        }
        else _musicAsked = false;
        _loginSeen = false; _waited = 0; _wait = 0;
    }

    /// <summary>The film gives way to the same hall behind the characters slowly instead of at once. False when it is gone.</summary>
    bool Dissolve(float seconds)
    {
        if (_context is not { } context || _film is not { } film || _fade <= 0 || !_choices.Scene || film.Error is not null || !_picture.IsValid) return false;
        if (context.Game.Screens.CurrentPreGameScreen != PreGameScreen.SelectCharacter || !context.Game.Overlay.IsAvailable) return false;
        _windows = [];
        _fade -= Math.Min(seconds, LongestStep) / FadeOut; // opening the screen takes the game a moment: that must not use up the whole fade
        if (_fade <= 0) return false;
        film.Step(seconds, rgba => Show(context.Game.Overlay, film, rgba));
        return film.Error is null;
    }

    void Volume(float share) { if (_music != 0) _context?.Game.Audio.SetChannelVolume(_music, (float)(share * share * Math.Clamp(_choices.Music, 0, 1))); }

    void StopMusic() { if (_music != 0) _context?.Game.Audio.StopChannel(_music); _music = 0; _loud = 0; _musicAsked = false; }

    void StopFilm()
    {
        if (_film is { Shown: > 0 } film) _context?.Logger.Info($"[{Id}] {film.Shown} pictures shown, {film.Skipped} left out, waited {film.Waited:0.0} s for late ones.");
        _film?.Dispose();
        _film = null; _fade = 0; _windows = [];
    }

    void Fail(string why)
    {
        _failed = true;
        _context?.Logger.Warn($"[{Id}] stopped, the screen is the game's own again: {why}");
        if (_context is { } context) DropPanes(context);
        StopFilm(); StopMusic();
    }

    // ---- the game's own windows

    /// <summary>Finds what the game shows on the login screen now. Positions are in its units, 1600 to the height of the screen.</summary>
    void Look(IClientContext context)
    {
        if (context.Game.Ui.GetRootControl() is not { } root) return;
        UiRect screen = root.Rect;
        if (screen.Width < 1 || screen.Height < 1) return;
        List<Area> found = [];
        Dictionary<nint, Pane> panes = [];
        _buttons = [];
        StringBuilder log = new();
        int count = 0;
        Walk(root.GetChildren(), screen, found, panes, log, 1, ref count);
        _windows = found;
        foreach ((nint handle, Pane pane) in _panes) if (!panes.ContainsKey(handle)) pane.Drop(context.Game.Overlay);
        _panes = panes;
        string text = log.ToString();
        if (text == _log) return;
        _log = text;
        context.Logger.Info($"[{Id}] screen {screen.Width:0} x {screen.Height:0}, windows:{text}");
    }

    void Walk(IReadOnlyList<IUiControl> controls, UiRect screen, List<Area> found, Dictionary<nint, Pane> panes, StringBuilder log, int depth, ref int count)
    {
        bool besideLogin = controls.Any(c => c.Id == "login_frame");
        foreach (IUiControl control in controls)
        {
            if (++count > MostControls) return;
            if (!control.Visible) continue;
            UiRect r = control.Rect;
            Part part = Parts.Of(control.ControlType, r.X, r.Y, r.Width, r.Height, screen.Width, screen.Height, besideLogin);
            log.Append('\n').Append(' ', depth * 2).Append($"{control.ControlType} '{control.Id}' {r.X:0},{r.Y:0} {r.Width:0} x {r.Height:0}: {part}");
            bool login = control.Id == "login_frame";
            if (login)
            {
                _loginSeen = true; _loginHole = At(r, Border);
                _buttons = [.. control.GetChildren().Where(c => c.Visible && c.ControlType.Contains("Button")).Select(c => At(c.Rect, 0))];
            }
            if ((login || (part == Part.Text && r.X >= 0)) && control.NativeHandle != 0)
            {
                if (_panes.TryGetValue(control.NativeHandle, out Pane? pane) && pane.Text != login) pane.Control = control;
                else pane = new(control, !login);
                pane.Area = At(r, 0);
                panes[control.NativeHandle] = pane;
            }
            if (part == Part.Window) found.Add(At(r, Parts.Flag(r.Y, r.Width, r.Height) ? 0 : Border));
            else if (part == Part.Holder && depth < 8) Walk(control.GetChildren(), screen, found, panes, log, depth + 1, ref count);
        }
    }

    static Area At(UiRect r, float border) => new(r.X - border, r.Y - border, r.X + r.Width + border, r.Y + r.Height + border);

    // ---- drawing

    /// <summary>From the game's units to points of its window, rounded outwards.</summary>
    Area Pixels(Area a)
    {
        float unit = _height / VirtualHeight;
        return new(MathF.Floor(a.Left * unit), MathF.Floor(a.Top * unit), MathF.Ceiling(a.Right * unit), MathF.Ceiling(a.Bottom * unit));
    }

    /// <summary>Text is rounded inwards: outside its black ground is the old background.</summary>
    Area Pixels(Pane pane)
    {
        Area a = pane.Area; float unit = _height / VirtualHeight;
        return pane.Text ? new(MathF.Ceiling(a.Left * unit), MathF.Ceiling(a.Top * unit), MathF.Floor(a.Right * unit), MathF.Floor(a.Bottom * unit)) : Pixels(a);
    }

    /// <summary>From points of the game's window to points of the film.</summary>
    Area InPicture(Area a, Film film)
    {
        Area part = Openings.Cover(_width, _height, film.Width, film.Height);
        float left = part.Left * film.Width, across = (part.Right - part.Left) * film.Width / _width, down = part.Bottom * film.Height / _height;
        return new(left + a.Left * across, a.Top * down, left + a.Right * across, a.Bottom * down);
    }

    void Draw(IOverlayDraw ui)
    {
        _width = ui.State.DisplayWidth; _height = ui.State.DisplayHeight;
        if (_fade <= 0 || _film is not { } film || !_picture.IsValid) return;
        float width = _width, height = _height;
        if (width < 1 || height < 1) return;
        const OverlayWindowFlags flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse
            | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoInputs | OverlayWindowFlags.NoFocusOnAppearing | OverlayWindowFlags.NoBringToFrontOnFocus;
        ui.SetNextWindowPos(0, 0, OverlayCond.Always);
        ui.SetNextWindowSize(width, height, OverlayCond.Always);
        ui.SetNextWindowBgAlpha(0);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow("##" + Id, flags);
        ui.BeginCanvas("scene", width, height, 0);
        Area part = Openings.Cover(width, height, film.Width, film.Height);
        uint tint = OverlayColors.Rgba(255, 255, 255, (byte)(255 * _fade * _fade * (3 - 2 * _fade)));
        // Text on the bare background is left out only while the scene can be laid over it: it would stand on the old background.
        IEnumerable<Area> holes = _windows.Select(Pixels).Concat(_panes.Values.Where(p => p.Text && p.Ready).Select(Pixels));
        foreach (Area a in Openings.Without(new(0, 0, width, height), holes))
            ui.CanvasImage(_picture, a.Left, a.Top, a.Right, a.Bottom, tint,
                part.Left + (part.Right - part.Left) * a.Left / width, part.Bottom * a.Top / height, part.Left + (part.Right - part.Left) * a.Right / width, part.Bottom * a.Bottom / height);
        // The same scene behind the login window and the text, except on buttons and where another window lies over it.
        foreach (Pane pane in _panes.Values)
        {
            if (!pane.Ready) continue;
            IEnumerable<Area> over = pane.Text ? _windows : _buttons.Concat(_windows.Where(w => w != _loginHole));
            foreach (Area a in Openings.Without(Pixels(pane).And(new(0, 0, width, height)), over.Select(Pixels))) pane.Draw(ui, a, InPicture(a, film), tint);
        }
        ui.EndCanvas();
        ui.EndWindow();
        ui.PopStyleVar(3);
    }
}
