using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.ReliquaryHall.Client;

/// <summary>
/// The offering: a small sign over the Reliquary under the mouse, and the window in which the four fragments of the Cube are laid as they once lay. The
/// window only shows and asks; the server half counts the fragments, takes them and opens the gate. Its measures are those of a page of 1920 x 1080.
/// </summary>
internal sealed class OfferingWindow : IDisposable
{
    const string Id = "vaalforged-reliquary-hall", Owner = $"[{Id}]", Reliquary = "/HollowReliquary", ReliquaryPath = "Metadata/MiscellaneousObjects/Mods/" + Id + Reliquary, Fonts = "Art/2DArt/Fonts/";
    const float Wide = 1920, High = 1080, Plate = .86f, Middle = Wide / 2;
    /// <summary>Half a socket; the size of the quarters in their sockets and of the whole Cube, of their 1000 px picture.</summary>
    const float Half = 129, Laid = .455f, Whole = .63f, CubeY = 540 - Plate * 115;
    /// <summary>The mouth in the front of the whole Cube.</summary>
    const float HeartX = Middle - 59, HeartY = CubeY + 48;
    const float ButtonW = 340, ButtonH = 58, ButtonX = Middle - ButtonW / 2, ButtonY = 540 + Plate * 498 - ButtonH / 2, TrayY = 540 + Plate * 352;
    /// <summary>Seconds: opening, closing, the quarters' way together, the whole Cube's kindling, its blaze after the button, and how long to wait for the server.</summary>
    const float Opens = .35f, Closes = .25f, Joins = 1.05f, Kindles = .45f, Blazes = 1.1f, Patience = 6;
    const float Meet = .86f;   // of the way together: here the stones touch
    /// <summary>The model's height in the world, and how far beside it the mouse may be, as a part of its height on the screen.</summary>
    const float Tall = 330, Beside = .30f;
    const uint Gold = 0xDCBB80, Stone = 0xA99C8B, Blood = 0xD06A48, Fire = 0xFF6018, Light = 0xFFE0B0;   // red, green, blue
    static readonly (float X, float Y)[] Sockets = [(Middle - 171 * Plate, 540 - 286 * Plate), (Middle + 171 * Plate, 540 - 286 * Plate), (Middle - 171 * Plate, 540 + 56 * Plate), (Middle + 171 * Plate, 540 + 56 * Plate)];
    static readonly int[] Tray = [2, 1, 3, 0], Over = [2, 3, 0, 1];   // the tray's order gives nothing away; the upper quarters lie over the lower ones
    static readonly (float X, float Y) Cross = (Middle + 435 * Plate, 540 - 492 * Plate);

    enum Stage { Shut, Laying, Asked, Blazing }
    struct Spark { internal float X, Y, U, V, Life, Last, Thick; }

    readonly IClientContext _context;
    readonly OfferingPictures _pictures;
    readonly Random _random = new();
    readonly List<Spark> _sparks = [];
    readonly int?[] _places = new int?[4];
    readonly int[] _has = new int[4];
    readonly float[] _lit = new float[4], _drop = new float[4];
    OverlayFontHandle _plain, _caps;
    OverlayCanvasInput _mouse;
    Stage _stage;
    int? _held;
    (float X, float Y) _at, _down;
    bool _here, _pulled, _rang, _known;
    int _left;
    string _word = "";
    float _open, _time, _join, _warm, _gate, _shake, _says, _waits, _sign, _look, _signX, _signY;
    uint _reliquary;

    internal OfferingWindow(IClientContext context)
    {
        _context = context;
        _pictures = new(context.Game.Overlay, Path.Combine(context.ModDirectory, "files", "Art", "Mods", Id, "offering.bin"), text => context.Logger.Warn($"{Owner} {text}"));
        context.TrackDisposable(context.Net.OnGameThread<HallOffering>(OnOffering));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".offering", Draw, priority: 40, drawWhenHidden: true));
        context.TrackDisposable(context.Game.Input.OnKey(OnKey, priority: -100, allowWhenTextInputFocused: true));
        context.Game.Lifecycle.AreaLeft += OnLeft;
        context.Game.Frame += OnFrame;
    }

    public void Dispose()
    {
        _context.Game.Lifecycle.AreaLeft -= OnLeft;
        _context.Game.Frame -= OnFrame;
        Leave();
        foreach (OverlayFontHandle font in (OverlayFontHandle[])[_plain, _caps]) if (font.IsValid) _context.Game.Overlay.DestroyFont(font);
        (_plain, _caps) = (default, default);
    }

    void OnLeft(string area) => Leave();

    void Leave()
    {
        _here = _known = false;
        (_stage, _open, _sign, _left, _reliquary) = (Stage.Shut, 0, 0, 0, 0);
        Forget();
        _sparks.Clear();
        _pictures.Release();
    }

    /// <summary>The fragments go back: they never left the player's inventory.</summary>
    void Forget()
    {
        Array.Clear(_places); Array.Clear(_lit); Array.Clear(_drop);
        (_held, _pulled, _rang) = (null, false, false);
        (_join, _warm, _gate, _shake, _says, _waits) = (0, 0, 0, 0, 0, 0);
    }

    bool Right => _places[0] == 0 && _places[1] == 1 && _places[2] == 2 && _places[3] == 3;
    bool Full => Array.TrueForAll(_places, p => p is not null);
    bool Free(int fragment) => _has[fragment] > 0 && _held != fragment && Array.IndexOf(_places, fragment) < 0;
    bool Kindled => Right && _join >= 1 && _warm >= 1;

    void OnOffering(HallOffering now)
    {
        _here = true;
        (_has[0], _has[1], _has[2], _has[3], _left) = (now.UpperLeft, now.UpperRight, now.LowerLeft, now.LowerRight, now.Left);
        switch (now.Say)
        {
            case "":
                if (_left > 0 && _stage is Stage.Laying) Shut();   // somebody else has opened it
                break;
            case "window":
                if (_stage != Stage.Shut || _pictures.Failed) break;
                Forget();
                _stage = Stage.Laying;
                _context.Logger.Info($"{Owner} the offering is open: fragments {string.Join(" ", _has)}.");
                break;
            case "opened":
                (_stage, _gate) = (Stage.Blazing, 0);
                _held = null;
                break;
            default:
                _context.Logger.Info($"{Owner} the offering was refused: {now.Say}");
                if (_stage != Stage.Asked) break;
                _stage = Stage.Laying;
                for (int i = 0; i < 4; i++) if (_places[i] is { } f && _has[f] < 1) _places[i] = null;
                Speak(now.Say);
                break;
        }
    }

    void Shut() { if (_stage != Stage.Shut) { _stage = Stage.Shut; _held = null; } }

    void Speak(string word) { (_word, _says, _shake) = (word, 3, .5f); Play("offering_wrong", .6f); }

    void Play(string sound, float volume) => _context.Game.Audio.PlaySoundFile($"Audio/Mods/{Id}/{sound}.ogg", volume);

    void OnKey(KeyEventArgs key)
    {
        if (_stage == Stage.Shut || key.VirtualKey != 0x1B) return;
        key.Handled = true;
        if (key.IsDown && _stage == Stage.Laying) Shut();
    }

    // ---- what the player does

    static bool Within((float X, float Y) m, float x, float y, float w, float h) => m.X >= x && m.X <= x + w && m.Y >= y && m.Y <= y + h;
    static int SocketAt((float X, float Y) m) => Array.FindIndex(Sockets, s => Math.Abs(m.X - s.X) < Half && Math.Abs(m.Y - s.Y) < Half);
    static float TrayX(int cell) => Middle + (cell - 1.5f) * 116;
    static int TrayAt((float X, float Y) m) => Math.Abs(m.Y - TrayY) >= 56 ? -1 : Array.FindIndex([0, 1, 2, 3], k => Math.Abs(m.X - TrayX(k)) < 56);
    static bool OnButton((float X, float Y) m) => Within(m, ButtonX, ButtonY, ButtonW, ButtonH);
    static bool OnCross((float X, float Y) m) => Within(m, Cross.X - 20, Cross.Y - 20, 40, 40);

    void Press((float X, float Y) at)
    {
        if (_stage != Stage.Laying || _open < .6f || !_pictures.Ready) return;
        _pulled = false;
        if (OnCross(at)) { Shut(); return; }
        if (Kindled && _held is null)
        {
            if (!OnButton(at)) return;
            (_stage, _waits) = (Stage.Asked, Patience);
            Play("offering_press", .75f);
            _context.Net.Send(new HallOffer(_places[0]!.Value, _places[1]!.Value, _places[2]!.Value, _places[3]!.Value));
            return;
        }
        int socket = SocketAt(at), cell = TrayAt(at);
        if (_held is not null) { if (socket >= 0) Put(socket); else _held = null; return; }
        if (Right) return;   // the seams have closed
        if (socket >= 0 && _places[socket] is { } laid) { (_held, _places[socket], _down) = (laid, null, at); Play("offering_set", .3f); }
        else if (cell >= 0 && Free(Tray[cell])) { (_held, _down) = (Tray[cell], at); Play("offering_set", .3f); }
    }

    /// <summary>The button was let go after a pull: the fragment falls where it is. After a mere click it stays at the mouse.</summary>
    void Drop((float X, float Y) at)
    {
        if (_held is null || _stage != Stage.Laying) return;
        if (SocketAt(at) is >= 0 and var socket) Put(socket); else _held = null;
    }

    void Put(int socket)
    {
        (_places[socket], _held) = (_held, _places[socket]);   // what lay there is in the hand now
        if (_pulled) _held = null;   // pulled there: the other one goes back to the tray
        _drop[socket] = 1;
        bool fits = _places[socket] == socket;
        if (fits) for (int k = 0; k < 14; k++) Fly(Sockets[socket].X, Sockets[socket].Y, 1);
        if (Right) _says = 0;
        else if (Full) { Speak("The seams do not meet."); return; }
        Play(fits ? "offering_fit" : "offering_set", .7f);
    }

    void Fly(float x, float y, float force)
    {
        if (_sparks.Count > 260) return;
        float turn = _random.NextSingle() * MathF.Tau, speed = 30 + _random.NextSingle() * 120 * force;
        _sparks.Add(new() { X = x + (_random.NextSingle() - .5f) * 60, Y = y + (_random.NextSingle() - .5f) * 60, U = MathF.Cos(turn) * speed, V = MathF.Sin(turn) * speed - 40, Life = 1, Last = .6f + _random.NextSingle() * 1.1f, Thick = .9f + _random.NextSingle() * 1.5f });
    }

    // ---- what goes on by itself

    void OnFrame(float seconds)
    {
        if (!_here) return;
        float dt = Math.Clamp(seconds, 0, .05f);
        _pictures.Step();
        _time += dt;
        Hover(dt);
        bool shows = _stage != Stage.Shut && _pictures.Ready;
        if (_stage == Stage.Shut && _open <= 0) return;
        _open = Math.Clamp(_open + (shows ? dt / Opens : -dt / Closes), 0, 1);
        if (_stage == Stage.Shut && _open <= 0) { Forget(); _sparks.Clear(); return; }
        (_says, _shake) = (Math.Max(0, _says - dt), Math.Max(0, _shake - dt * 1.6f));
        for (int i = 0; i < 4; i++)
        {
            _lit[i] += ((_places[i] == i ? 1 : 0) - _lit[i]) * Math.Min(1, dt * 5);
            _drop[i] = Math.Max(0, _drop[i] - dt * 4);
        }
        if (!Right) (_join, _warm, _rang) = (0, 0, false);
        else if (_join < 1)
        {
            if (!_rang) { _rang = true; Play("offering_join", .9f); }
            float before = _join;
            _join = Math.Min(1, _join + dt / Joins);
            if (before < Meet && _join >= Meet) { _shake = .35f; for (int k = 0; k < 90; k++) Fly(Middle, CubeY, 2.6f); }
        }
        else
        {
            _warm = Math.Min(1, _warm + dt / Kindles);
            if (_random.NextSingle() < dt * 9) Fly(Middle + (_random.NextSingle() - .5f) * 260, CubeY + (_random.NextSingle() - .5f) * 260, .5f);
        }
        if (_stage == Stage.Asked && (_waits -= dt) <= 0) { _stage = Stage.Laying; Speak("The Reliquary does not answer."); }
        if (_stage == Stage.Blazing)
        {
            _gate = Math.Min(1, _gate + dt / Blazes);
            _shake = _gate * .45f;
            if (_random.NextSingle() < dt * 70) Fly(Middle, CubeY, 3);
            if (_gate >= 1) (_stage, _shake) = (Stage.Shut, 0);
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            Spark p = _sparks[i];
            if ((p.Life -= dt / p.Last) <= 0) { _sparks.RemoveAt(i); continue; }
            p.X += p.U * dt; p.Y += p.V * dt; p.V += 70 * dt; p.U *= 1 - dt * 1.2f;
            _sparks[i] = p;
        }
    }

    /// <summary>Is the mouse on the Reliquary? The game knows what is under the mouse; where it says nothing of ours, its place on the screen decides.</summary>
    void Hover(float dt)
    {
        IWorldService world = _context.Game.World;
        bool on = false;
        if (_stage == Stage.Shut && _open <= 0 && _pictures.Ready && !MouseTaken())
        {
            WorldEntitySnapshot? under = world.GetHoveredWorldEntity();
            bool named = under is not null && under.MetadataPath.Split('@')[0].EndsWith(Reliquary, StringComparison.Ordinal);
            if (named) { _reliquary = under!.EntityId; if (!_known) { _known = true; _context.Logger.Info($"{Owner} the game names the Reliquary under the mouse."); } }
            if (_reliquary == 0 && (_look -= dt) <= 0) { _look = .5f; _reliquary = world.GetEntities(new WorldEntityQuery(MetadataPrefix: ReliquaryPath)).FirstOrDefault(e => e.MetadataPath.Split('@')[0].EndsWith(Reliquary, StringComparison.Ordinal))?.EntityId ?? 0; }
            if (_reliquary != 0 && Places(_reliquary) is { } at)
            {
                (int mx, int my) = _context.Game.Input.MousePosition;
                float tall = at.Foot - at.Top;
                on = named || !_known && under is null && my > at.Top && my < at.Foot && Math.Abs(mx - at.X) < tall * Beside;
                (_signX, _signY) = (at.X, at.Top);
            }
        }
        if (on && _sign <= 0) _context.Net.Send(new HallLook());
        _sign = Math.Clamp(_sign + (on ? dt / .12f : -dt / .16f), 0, 1);
    }

    /// <summary>A panel of the game or another mod's window is under the mouse.</summary>
    bool MouseTaken() => _context.Game.Overlay.GetState().WantCaptureMouse;

    /// <summary>The Reliquary on the screen: its middle, its top and its foot. The world's up is the direction that is up on the screen.</summary>
    (float X, float Top, float Foot)? Places(uint entity)
    {
        if (_context.Game.World.GetEntityPosition(entity) is not { } foot) { _reliquary = 0; return null; }
        ICameraService camera = _context.Game.Camera;
        if (!camera.TryWorldToScreen(foot, out float x, out float y) || !camera.TryWorldToScreen(foot.X, foot.Y, foot.Z - Tall, out _, out float one) || !camera.TryWorldToScreen(foot.X, foot.Y, foot.Z + Tall, out _, out float two)) return null;
        float top = Math.Min(one, two);
        return float.IsFinite(x) && float.IsFinite(top) && y - top > 8 ? (x, top, y) : null;
    }

    // ---- the picture

    /// <summary>Draws in the page's measures: where its corner lies in the canvas, how large it is and how much of it shows.</summary>
    readonly struct Pen(IOverlayDraw ui, float left, float top, float scale, float shows)
    {
        internal readonly IOverlayDraw Ui = ui;
        internal readonly float Scale = scale, Shows = shows;
        internal float X(float x) => left + x * Scale;
        internal float Y(float y) => top + y * Scale;
        uint Ink(uint rgb, float a) => (uint)(Math.Clamp(a * Shows, 0, 1) * 255 + .5f) << 24 | (rgb & 0xFF) << 16 | rgb & 0xFF00 | rgb >> 16 & 0xFF;
        internal void Image(OfferingPictures.Picture p, float x, float y, float w, float h, float a = 1, uint rgb = 0xFFFFFF)
        {
            if (p.Texture.IsValid && a > .004f) Ui.CanvasImage(p.Texture, X(x), Y(y), X(x + w), Y(y + h), Ink(rgb, a));
        }
        internal void Round(OfferingPictures.Picture p, float x, float y, float r, float a, uint rgb) => Image(p, x - r, y - r, 2 * r, 2 * r, a, rgb);
        internal void Fill(float x, float y, float w, float h, uint rgb, float a) => Ui.CanvasRect(X(x), Y(y), X(x + w), Y(y + h), Ink(rgb, a), filled: true);
        internal void Frame(float x, float y, float w, float h, uint rgb, float a = 1) => Ui.CanvasRect(X(x), Y(y), X(x + w), Y(y + h), Ink(rgb, a), filled: false, thickness: Math.Max(1, 1.4f * Scale));
        internal void Line(float x0, float y0, float x1, float y1, uint rgb, float a, float thick) => Ui.CanvasLine(X(x0), Y(y0), X(x1), Y(y1), Ink(rgb, a), Math.Max(1, thick * Scale));
        internal void Text(string text, float x, float y, uint rgb, float a) => Ui.CanvasText(MathF.Round(X(x)), MathF.Round(Y(y)), Ink(rgb, a), text);
    }

    void Draw(IOverlayDraw ui)
    {
        float width = ui.State.DisplayWidth, height = ui.State.DisplayHeight;
        if (!_here || width < 1 || height < 1) return;
        if (!_plain.IsValid)
        {
            IOverlayService overlay = _context.Game.Overlay;
            (_plain, _caps) = (overlay.LoadFontFromFile(Fonts + "Fontin-Regular.ttf", 26), overlay.LoadFontFromFile(Fonts + "Fontin-SmallCaps.ttf", 30));
        }
        float scale = Math.Min(width / Wide, height / High);
        if (_sign > 0 && _open <= 0) DrawSign(ui, scale, width);
        if (_open <= 0) { _mouse = default; return; }
        float a = Ease(_open), zoom = scale * (.965f + .035f * a), sway = MathF.Sin(_time * 70) * 5 * _shake;
        float left = width / 2 - Middle * zoom + sway * scale, top = height / 2 - High / 2 * zoom;
        Window(ui, "window", 0, 0, width, height, OverlayWindowFlags.None, mouse =>
        {
            Hear(mouse, ((mouse.MouseX - left) / zoom, (mouse.MouseY - top) / zoom));
            new Pen(ui, 0, 0, 1, 1).Fill(0, 0, width, height, 0, .62f * a);
            DrawPlate(new Pen(ui, left, top, zoom, a));
        });
    }

    /// <summary>The mouse as the canvas tells it, turned into presses and drops.</summary>
    void Hear(OverlayCanvasInput mouse, (float X, float Y) at)
    {
        _at = at;
        bool let = _mouse.IsDragging && !mouse.IsDragging;
        _mouse = mouse;
        if (mouse.LeftClicked) { Press(at); return; }
        if (mouse.IsDragging && _held is not null && !_pulled && MathF.Abs(at.X - _down.X) + MathF.Abs(at.Y - _down.Y) > 14) _pulled = true;
        if (let && _pulled) { Drop(at); _pulled = false; }
    }

    void DrawPlate(Pen pen)
    {
        float j = Ease(_join), hot = .5f + .5f * MathF.Sin(_time * 2.1f);
        OfferingPictures.Picture glow = _pictures["glow"], shade = _pictures["shade"];
        pen.Image(_pictures["plate"], Middle - 600 * Plate, 540 - 600 * Plate, 1200 * Plate, 1200 * Plate);
        Write(pen, "The Hollow Reliquary", Middle, 540 - 492 * Plate, 40, Gold, caps: true);
        int over = _held is not null ? SocketAt(_at) : -1;
        for (int i = 0; i < 4; i++)
        {
            (float x, float y) = Sockets[i];
            pen.Image(shade, x - Half + 3, y - Half + 3, 2 * Half - 6, 2 * Half - 6);
            if (over == i) pen.Round(glow, x, y, Half, .30f, 0xFF9646);
            if (_places[i] is null) Quarter(pen, i, x, y, Laid * .98f, .34f, 0x4A4846);   // the mould it once lay in
            if (_lit[i] > .01f) pen.Round(glow, x, y, Half * 1.25f, _lit[i] * (.34f + .10f * hot) * (1 - j * .6f), Fire);
        }
        if (j > 0) pen.Round(glow, Middle, CubeY, 400 * j, j * (.36f + .10f * hot) + .45f * _gate, Fire);
        foreach (int place in Over)
        {
            if (_places[place] is not { } f || _warm >= 1) continue;
            (float x, float y) = Sockets[place];
            OfferingPictures.Picture p = _pictures["q" + f];
            float hx = Middle + ((p.X0 + p.X1) / 2 - 500) * Whole, hy = CubeY + ((p.Y0 + p.Y1) / 2 - 500) * Whole, l = _lit[place];
            Quarter(pen, f, x + (hx - x) * j, y + (hy - y) * j - _drop[place] * 10, (Laid + (Whole - Laid) * j) * (1 + .05f * _drop[place]), 1, Mix(0x8E9399, 0xFFFFFF, l));
        }
        if (_warm > 0)
        {
            Cube(pen, "whole", _warm);
            Cube(pen, "fire", _warm * Math.Min(1, .45f + .40f * hot + _gate));
            pen.Round(glow, HeartX, HeartY, 190 + 60 * hot, _warm * (.34f + .20f * hot), Fire);   // the fire in the front's mouth lights the stone about it
            if (_gate > 0) { pen.Round(glow, HeartX, HeartY, 160 + 420 * _gate, .95f * _gate, 0xFF8A3C); pen.Round(glow, HeartX, HeartY, 80 + 260 * _gate, _gate * _gate, Light); }
        }
        bool used = _stage == Stage.Blazing;
        for (int k = 0; k < 4; k++)
        {
            int f = Tray[k]; bool free = Free(f) && !used, on = free && _held is null && _stage == Stage.Laying && TrayAt(_at) == k;
            Cell(pen, TrayX(k), TrayY, 50, on);
            Small(pen, f, TrayX(k), TrayY, on ? 92 : 87, free ? 1 : .16f, free ? 0xFFFFFFu : 0x9A9A9A);
            if (free) Write(pen, _has[f].ToString(System.Globalization.CultureInfo.InvariantCulture), TrayX(k) - 39, TrayY - 36, 21, 0xE9E2D4);
        }
        bool ready = Kindled && _stage == Stage.Laying, press = ready && OnButton(_at);
        pen.Fill(ButtonX, ButtonY, ButtonW, ButtonH, ready ? press ? 0x4A2310u : 0x33180C : 0x0D0B0A, .96f);
        if (ready) pen.Image(glow, ButtonX, ButtonY - 40, ButtonW, ButtonH + 80, .20f + .10f * hot + (press ? .12f : 0), Fire);
        pen.Frame(ButtonX, ButtonY, ButtonW, ButtonH, ready ? press ? 0xF0B264u : 0xB57C3A : 0x3A2F25);
        pen.Frame(ButtonX + 5, ButtonY + 5, ButtonW - 10, ButtonH - 10, ready ? 0xF0A050u : 0x5A4836, ready ? .35f : .25f);
        Write(pen, "Open the gate", Middle, ButtonY + ButtonH / 2, 30, ready ? 0xFFDCA6u : 0x6A5D50, caps: true);
        string word = _says > 0 ? _word : Right || used ? "" : Array.TrueForAll(_has, n => n < 1) ? "You carry no fragments of the Reliquary." : Array.Exists(_has, n => n < 1) ? "Some of the fragments are still missing." : "Set the four fragments as they once lay.";
        if (word.Length > 0) Write(pen, word, Middle, 540 + 434 * Plate, 22, _says > 0 ? Blood : Stone);
        bool cross = OnCross(_at) && _stage == Stage.Laying; uint metal = cross ? 0xFFD9A0u : 0xA07A4A;
        pen.Line(Cross.X - 8, Cross.Y - 8, Cross.X + 8, Cross.Y + 8, metal, 1, 3);
        pen.Line(Cross.X + 8, Cross.Y - 8, Cross.X - 8, Cross.Y + 8, metal, 1, 3);
        foreach (Spark p in _sparks) pen.Line(p.X, p.Y, p.X - p.U * .03f, p.Y - p.V * .03f, 0xFF0000 | (uint)(110 + 110 * p.Life) << 8 | (uint)(40 + 70 * p.Life), p.Life * .9f, p.Thick);
        if (_held is { } held) { pen.Round(glow, _at.X, _at.Y + 10, Half * 1.1f, .55f, 0); Quarter(pen, held, _at.X, _at.Y, Laid * .92f, .97f, 0xFFFFFF); }
    }

    /// <summary>What the Reliquary asks for, over it: the four fragments, bright where the player has them.</summary>
    void DrawSign(IOverlayDraw ui, float scale, float width)
    {
        const float w = 312, h = 120;
        float a = Ease(_sign), left = Math.Clamp(_signX - w / 2 * scale, 4, Math.Max(4, width - w * scale - 4)), top = Math.Max(4, _signY - (h + 14 + 8 * a) * scale);
        Window(ui, "sign", MathF.Round(left), MathF.Round(top), w * scale + 2, h * scale + 2, OverlayWindowFlags.NoInputs, _ =>
        {
            Pen pen = new(ui, 0, 0, scale, a);
            pen.Fill(0, 0, w, h, 0x080605, .90f);
            pen.Frame(1, 1, w - 2, h - 2, 0x6D4A22);
            pen.Frame(5, 5, w - 10, h - 10, 0x6D4A22, .35f);
            Write(pen, "The Hollow Reliquary", w / 2, 25, 26, 0xD9B779, caps: true);
            if (_left > 0) { Write(pen, $"The gate is open. {(_left == 1 ? "1 entry" : $"{_left} entries")} left.", w / 2, 74, 21, Stone); return; }
            for (int i = 0; i < 4; i++)
            {
                float x = w / 2 + (i - 1.5f) * 60; bool has = _has[i] > 0;
                Cell(pen, x, 78, 25, has);
                Small(pen, i, x, 78, 43, has ? 1 : .30f, has ? 0xFFFFFFu : 0x807E7C);
            }
        });
    }

    static void Cell(Pen pen, float x, float y, float r, bool on) { pen.Fill(x - r, y - r, 2 * r, 2 * r, 0x040303, .72f); pen.Frame(x - r, y - r, 2 * r, 2 * r, on ? 0xA8783Au : 0x4A3520); }

    void Quarter(Pen pen, int fragment, float x, float y, float size, float a, uint rgb)
    {
        OfferingPictures.Picture p = _pictures["q" + fragment];
        float w = (p.X1 - p.X0) * size, h = (p.Y1 - p.Y0) * size;
        pen.Image(p, x - w / 2, y - h / 2, w, h, a, rgb);
    }

    void Small(Pen pen, int fragment, float x, float y, float size, float a, uint rgb)
    {
        OfferingPictures.Picture p = _pictures["i" + fragment];
        float k = size / Math.Max(p.X1 - p.X0, p.Y1 - p.Y0), w = (p.X1 - p.X0) * k, h = (p.Y1 - p.Y0) * k;
        pen.Image(p, x - w / 2, y - h / 2, w, h, a, rgb);
    }

    void Cube(Pen pen, string name, float a)
    {
        OfferingPictures.Picture p = _pictures[name];
        pen.Image(p, Middle + (p.X0 - 500) * Whole, CubeY + (p.Y0 - 500) * Whole, (p.X1 - p.X0) * Whole, (p.Y1 - p.Y0) * Whole, a);
    }

    /// <summary>A line of text around its middle, with a dark edge.</summary>
    void Write(Pen pen, string text, float x, float y, float size, uint rgb, bool caps = false)
    {
        const float measured = 32;
        OverlayFontHandle font = caps ? _caps : _plain;
        pen.Ui.PushFont(font, measured);   // always asked at one size: the answer is kept by the words alone
        float wide = pen.Ui.CalcTextSize(text).X * size / measured;
        pen.Ui.PopFont();
        pen.Ui.PushFont(font, size * pen.Scale);
        pen.Text(text, x - wide / 2 + 1.5f, y - size / 2 + 2, 0, .85f);
        pen.Text(text, x - wide / 2, y - size / 2, rgb, 1);
        pen.Ui.PopFont();
    }

    static uint Mix(uint a, uint b, float k)
    {
        uint Part(int shift) => (uint)((a >> shift & 255) + ((float)(b >> shift & 255) - (a >> shift & 255)) * Math.Clamp(k, 0, 1)) << shift;
        return Part(0) | Part(8) | Part(16);
    }

    static float Ease(float x) => x < .5f ? 4 * x * x * x : 1 - MathF.Pow(-2 * x + 2, 3) / 2;

    static void Window(IOverlayDraw ui, string id, float left, float top, float w, float h, OverlayWindowFlags extra, Action<OverlayCanvasInput> draw)
    {
        const OverlayWindowFlags flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse
            | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoNavInputs | OverlayWindowFlags.NoNavFocus | OverlayWindowFlags.NoFocusOnAppearing;
        ui.SetNextWindowPos(left, top, OverlayCond.Always);
        ui.SetNextWindowSize(w, h, OverlayCond.Always);
        ui.SetNextWindowBgAlpha(0);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow($"##{Id}.{id}", flags | extra);
        draw(ui.BeginCanvas(id, w, h, 0));
        ui.EndCanvas();
        ui.EndWindow();
        ui.PopStyleVar(3);
    }
}
