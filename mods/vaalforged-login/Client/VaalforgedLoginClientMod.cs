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
    const float VirtualHeight = 1600, Border = 11, FadeIn = 0.8f, MusicFadeIn = 4, MusicFadeOut = 1.5f, LookEvery = 0.05f;

    /// <summary>The player's choices, from settings.json.</summary>
    sealed class Choices { public bool Scene { get; set; } = true; public double Music { get; set; } = 0.8; }

    IClientContext? _context;
    Choices _choices = new();
    Film? _film;
    OverlayTextureHandle _picture;
    List<Area> _windows = [];
    bool _loginSeen, _failed, _musicAsked;
    float _fade, _wait, _waited, _loud;
    int _music;
    string _log = "";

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
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException) { Fail(e.Message); }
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
        _film.Step(seconds, rgba => _picture = context.Game.Overlay.CreateOrUpdateTexture((uint)_film.Width, (uint)_film.Height, rgba, _picture));
        if (_film.Error is { } error) { Fail(error); return; }
        if (!_film.Started || !_picture.IsValid) return;
        _fade = Math.Min(1, _fade + seconds / FadeIn);
        if (!_musicAsked) { _musicAsked = true; _loud = 0; _music = context.Game.Audio.PlaySoundFile(MusicFile, 0.01f, true); }
        if (_loud < 1) Volume(_loud = Math.Min(1, _loud + seconds / MusicFadeIn));
    }

    void Leave(float seconds)
    {
        if (_film is not null) StopFilm();
        if (_music != 0)
        {
            _loud -= seconds / MusicFadeOut;
            if (_loud <= 0) StopMusic(); else Volume(_loud);
        }
        else _musicAsked = false;
        _loginSeen = false; _waited = 0; _wait = 0;
    }

    void Volume(float share) { if (_music != 0) _context?.Game.Audio.SetChannelVolume(_music, (float)(share * share * Math.Clamp(_choices.Music, 0, 1))); }

    void StopMusic() { if (_music != 0) _context?.Game.Audio.StopChannel(_music); _music = 0; _loud = 0; _musicAsked = false; }

    void StopFilm()
    {
        if (_film is { Skipped: > 0 } film) _context?.Logger.Info($"[{Id}] {film.Skipped} pictures came too late.");
        _film?.Dispose();
        _film = null; _fade = 0; _windows = [];
    }

    void Fail(string why)
    {
        _failed = true;
        _context?.Logger.Warn($"[{Id}] stopped, the screen is the game's own again: {why}");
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
        StringBuilder log = new();
        int count = 0;
        foreach (IUiControl child in root.GetChildren()) Walk(child, screen, found, log, 1, ref count);
        _windows = found;
        string text = log.ToString();
        if (text == _log) return;
        _log = text;
        context.Logger.Info($"[{Id}] screen {screen.Width:0} x {screen.Height:0}, windows:{text}");
    }

    void Walk(IUiControl control, UiRect screen, List<Area> found, StringBuilder log, int depth, ref int count)
    {
        if (++count > MostControls || !control.Visible) return;
        UiRect r = control.Rect;
        bool login = control.Id == "login_frame", whole = r.Width >= screen.Width * 0.9f && r.Height >= screen.Height * 0.9f, none = r.Width < 2 || r.Height < 2;
        // The game's logo stands at the top in the middle; the film has its own there, with the name plate.
        bool logo = !login && r.Y < screen.Height * 0.12f && r.Y + r.Height < screen.Height * 0.62f && r.Height > 100 && Math.Abs(r.X + r.Width / 2 - screen.Width / 2) < screen.Width * 0.06f;
        bool line = control.ControlType == "Label" && r.Height < 80; // a line of text on the bare background, such as the version
        string what = whole || none ? "inside" : logo ? "logo" : line ? "text" : "window";
        log.Append('\n').Append(' ', depth * 2).Append($"{control.ControlType} '{control.Id}' {r.X:0},{r.Y:0} {r.Width:0} x {r.Height:0}: {what}");
        if (login) _loginSeen = true;
        if (what == "window") found.Add(new(r.X - Border, r.Y - Border, r.X + r.Width + Border, r.Y + r.Height + Border));
        else if (what == "inside" && depth < 8)
            foreach (IUiControl child in control.GetChildren()) Walk(child, screen, found, log, depth + 1, ref count);
    }

    // ---- drawing

    void Draw(IOverlayDraw ui)
    {
        if (_fade <= 0 || _film is not { } film || !_picture.IsValid) return;
        float width = ui.State.DisplayWidth, height = ui.State.DisplayHeight;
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
        float unit = height / VirtualHeight;
        Area part = Openings.Cover(width, height, film.Width, film.Height);
        uint tint = OverlayColors.Rgba(255, 255, 255, (byte)(255 * _fade * _fade * (3 - 2 * _fade)));
        IEnumerable<Area> holes = _windows.Select(w => new Area(MathF.Floor(w.Left * unit), MathF.Floor(w.Top * unit), MathF.Ceiling(w.Right * unit), MathF.Ceiling(w.Bottom * unit)));
        foreach (Area a in Openings.Without(new(0, 0, width, height), holes))
            ui.CanvasImage(_picture, a.Left, a.Top, a.Right, a.Bottom, tint,
                part.Left + (part.Right - part.Left) * a.Left / width, part.Bottom * a.Top / height, part.Left + (part.Right - part.Left) * a.Right / width, part.Bottom * a.Bottom / height);
        ui.EndCanvas();
        ui.EndWindow();
        ui.PopStyleVar(3);
    }
}
