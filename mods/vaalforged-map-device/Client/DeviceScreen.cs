using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>
/// The mapping menu that our device opens: the four lands, the eight Faces, a land with its twelve maps and cards, and the deck. It only shows and asks; the server
/// half decides. This file holds what happens; DeviceScreen.Pages.cs draws. All measures are those of a page of 1920 x 1080.
/// </summary>
internal sealed partial class DeviceScreen : IDisposable
{
    const string Id = "vaalforged-map-device", Owner = $"[{Id}]", Files = "Art/Mods/vaalforged-map-device/menu/";
    const float Wide = 1920, High = 1080, Patience = 6;
    /// <summary>The colour of each rarity: Magic, Rare, Unique, Mythic.</summary>
    internal static readonly uint[] Light = [0x9A9AFF, 0xEFE27A, 0xD9773C, 0xE8432E];

    enum Stage { World, Faces, Region, Map, Deck, Threshold, Tree }

    readonly IClientContext _context;
    readonly LandPictures _lands;
    readonly Dictionary<string, OverlayTextureHandle> _pictures = [];
    readonly float[] _layer = new float[7];
    MenuArt _art;
    OverlayFontHandle _plain, _caps;
    DeviceMenu? _menu;
    Stage _stage, _before;
    bool _shown, _asked, _told, _near, _click;
    float _open, _waits, _says, _changed, _time;
    string _word = "", _toast = "";
    float _toasts;
    (float X, float Y) _at;
    int _land, _last = -1, _map, _face, _tier;
    float _dive;                                   // seconds on the way into a land; it runs back on the way out
    float _broken, _eighth, _lit;                  // how much of the other pictures of the world shows, and of the land under the mouse
    int _litLand;
    (float X, float Y, float Z) _camera = (0, 0, 1), _from = (0, 0, 1), _to = (0, 0, 1);
    float _moves = 1;
    float _turned = 9;                             // seconds since the cards of the land were dealt
    int _fresh = -1; float _shows, _takes = -1, _hit = 9;   // a Mythic card: its map, how long it is shown, and how long it has been on its way to the map
    string[] _deck = [];
    string _card = "";
    int _group = -1;
    float _pressed; string _pressedCard = "";

    internal DeviceScreen(IClientContext context)
    {
        _context = context;
        _art = new(FileOf);
        _roads = new(FileOf);
        _lands = new(FileOf, text => context.Logger.Warn($"{Owner} {text}"));
        context.TrackDisposable(context.Net.OnGameThread<DeviceMenu>(OnMenu));
        context.TrackDisposable(context.Game.Overlay.RegisterRenderer(Id + ".window", Draw, priority: 40, drawWhenHidden: true));
        context.TrackDisposable(context.Game.Input.OnKey(OnKey, priority: -100, allowWhenTextInputFocused: true));
        context.Game.Lifecycle.AreaEntered += OnEntered;
        context.Game.Lifecycle.AreaLeft += OnLeft;
        context.Game.Frame += OnFrame;
        Keys();
    }

    string FileOf(string name) => Path.Combine(_context.ModDirectory, "files", (Files + name).Replace('/', Path.DirectorySeparatorChar));

    public void Dispose()
    {
        _context.Game.Lifecycle.AreaEntered -= OnEntered;
        _context.Game.Lifecycle.AreaLeft -= OnLeft;
        _context.Game.Frame -= OnFrame;
        _context.Game.Screens.ScreenChanged -= OnScreen;
        (_shown, _open) = (false, 0);
        _art.Stop();
        _roads.Stop();
        IOverlayService overlay = _context.Game.Overlay;
        _roads.Cube?.Forget(overlay);
        _lands.Release(overlay);
        Forget(overlay);
        foreach (OverlayTextureHandle picture in _roadPictures.Values) if (picture.IsValid) overlay.DestroyTexture(picture);
        _roadPictures.Clear();
        foreach (OverlayFontHandle font in (OverlayFontHandle[])[_plain, _caps]) if (font.IsValid) overlay.DestroyFont(font);
        (_plain, _caps) = (default, default);
    }

    void Forget(IOverlayService overlay)
    {
        foreach (OverlayTextureHandle picture in _pictures.Values) if (picture.IsValid) overlay.DestroyTexture(picture);
        _pictures.Clear();
    }

    /// <summary>The menu's pictures are made ready as soon as the player stands in a hideout, so that the first click need not wait for them.</summary>
    void OnEntered(AreaEventArgs area) => _near |= area.AreaId.Contains("Hideout", StringComparison.OrdinalIgnoreCase);

    void OnLeft(string area) => (_shown, _asked, _open) = (false, false, 0);

    static bool Sound(DeviceMenu m) => m is { Beaten.Length: 8, Have.Length: 4, Done.Length: 4, Cards.Length: Realm.Count, Uses.Length: Realm.Count, Fresh.Length: 4, Deck: not null, Tree: not null, Say: not null, Face: >= 0 and <= Realm.LastFace,
        Keys: { Calls.Length: 4, Steps.Length: 4, Watched.Length: 2, Bag: not null } } && m.Keys.Bag.Length == Thresholds.Keys.Length;

    void OnMenu(DeviceMenu now)
    {
        if (!Sound(now)) { _context.Logger.Warn($"{Owner} a message of another version of the mod; it is passed over."); return; }
        DeviceMenu? old = _menu;
        if (now.Say == "off") { _instead = false; if (_asked) _shown = false; _asked = false; return; }
        (_menu, _rules) = (now, Roads.Cards(now.Tree));
        Learn(now);
        if (now.Say == "here") { (_instead, _near) = (true, true); return; }
        if (now.Say is "window" or "lands" or "tree")
        {
            (_shown, _asked, _says, _near) = (true, false, 0, true);
            if (old is null || old.Face != now.Face || _tier == 0) _tier = Realm.Faces[now.Face].High;
            (_deck, _face, _fresh, _takes, _toasts, _turned, _hit) = (now.Deck, now.Face, -1, -1, 0, 9, 9);
            if (now.Face == Realm.Nightmares) _last = -1;
            Stand(_last >= 0 && now.Say == "window" ? Stage.Region : Stage.World);
            if (now.Say == "tree") OpenTree();
            _context.Logger.Info($"{Owner} the menu is open: {Realm.Faces[now.Face].Name}.");
            return;
        }
        bool asked = _asked;
        _asked = false;
        switch (now.Say)
        {
            case "opened":   // the talons let go: heard in time with the device's own movement
                _shown = false;
                if (_context.Game.Audio.PlaySoundFile("Audio/Mods/vaalforged-map-device/device_wakes.ogg", .62f) == 0) _context.Logger.Warn($"{Owner} device_wakes.ogg did not play.");
                return;
            case "stock": _shown = false; return;
            case "state":
                if (old is not null && old.Face != now.Face) { _tier = Realm.Faces[now.Face].High; if (now.Face != Realm.Nightmares) Toast(Realm.Faces[now.Face].Name); if (_stage == Stage.Faces) Go(Stage.World); }
                else if (old is not null && asked && _stage == Stage.Region && now.Deals < old.Deals) (_turned, _fresh) = (0, -1);
                else if (_swaps >= 0 && _stage == Stage.Map) (_turned, _swaps) = (0, -1);
                break;
            default:
                _context.Logger.Info($"{Owner} refused: {now.Say}");
                (_word, _says) = (now.Say, 5);
                break;
        }
        if (_stage != Stage.Deck) _deck = now.Deck;
    }

    void Toast(string text) => (_toast, _toasts) = (text, 2.6f);

    /// <summary>Begins at a page at once, without the way to it.</summary>
    void Stand(Stage stage)
    {
        _stage = stage;
        if (stage != Stage.Tree) (_pressed_, _dragged) = (false, false);
        for (int i = 0; i < _layer.Length; i++) _layer[i] = i == (int)stage ? 1 : 0;
        (_land, _dive) = (Math.Max(0, _last), stage == Stage.World ? 0 : DiveLong);
        _camera = _from = _to = (0, 0, 1);
        _moves = 1;
    }

    void Go(Stage stage) => (_stage, _says) = (stage, 0);

    const float DiveLong = 1.5f;

    void Enter(int land)
    {
        (_land, _last, _dive, _lit) = (land, land, 0, 0);
        _camera = _from = _to = (0, 0, 1);
        Go(Stage.Region);
    }

    void Choose(int map)
    {
        _map = map;
        Go(Stage.Map);
        if (map == Realm.Road) return;
        Map place = Realm.MapAt(map);
        Look(place.X, place.Y, 1.22f, _menu!.Cards[map] != "" ? 640 : 820, 500);
    }

    void Look(float x, float y, float zoom, float toX, float toY)
    {
        (_from, _moves) = (_camera, 0);
        _to = (Math.Clamp(toX - x * zoom, 1920 - 1920 * zoom, 0), Math.Clamp(toY - y * zoom, 1080 - 1080 * zoom, 0), zoom);
    }

    void Back()
    {
        if (_fresh >= 0) { Take(); return; }
        switch (_stage)
        {
            case Stage.World: _shown = false; break;
            case Stage.Faces: _face = _menu!.Face; Go(Stage.World); break;
            case Stage.Region: _last = -1; Go(Stage.World); break;
            case Stage.Map: Go(_map == Realm.Road ? Stage.World : Stage.Region); Look(960, 540, 1, 960, 540); break;
            case Stage.Deck: Go(_before); break;
            case Stage.Tree: if (_heart >= 0) _heart = -1; else Go(_treeFrom); break;
            case Stage.Threshold: if (_way >= 0) _way = -1; else Go(Stage.Region); break;
        }
    }

    void OnKey(KeyEventArgs key)
    {
        if (!_shown || key.VirtualKey != 0x1B) return;
        key.Handled = true;
        if (key.IsDown) Back();
    }

    void Ask(string what, int a = 0, int b = 0, bool wait = true, int c = 0)
    {
        if (wait) (_asked, _waits, _says) = (true, Patience, 0);
        _context.Net.Send(new DeviceAsk(what, a, b, c, [], []));
    }

    void Swap(Card card)
    {
        if (card.Rarity == 3 || card.Face > _menu!.Face) return;
        bool there = _deck.Contains(card.Key);
        if (there ? _deck.Length <= Realm.DeckLeast : _deck.Length >= Realm.DeckMost) return;
        _deck = there ? [.. _deck.Where(k => k != card.Key)] : [.. _deck, card.Key];
        _context.Net.Send(new DeviceAsk("deck", 0, 0, 0, _deck, []));
    }

    /// <summary>The Mythic card that was dealt is taken: it flies to its map.</summary>
    void Take()
    {
        if (_takes >= 0 || _shows < FlipLong) return;
        _takes = 0;
        Ask("seen", _land, wait: false);
    }

    const float FlipLong = 2.7f, TakeLong = .62f;

    static float Toward(float now, float to, float step) => now < to ? Math.Min(to, now + step) : Math.Max(to, now - step);

    void OnFrame(float seconds)
    {
        float dt = Math.Clamp(seconds, 0, .05f);
        IOverlayService overlay = _context.Game.Overlay;
        OverlayState screen = overlay.GetState();
        float scale = Math.Min(screen.DisplayWidth / Wide, screen.DisplayHeight / High);
        if (_near) Prepare(overlay, dt, scale);
        _quiet = Math.Max(0, _quiet - dt);
        _open = Math.Clamp(_open + (_shown ? dt / .3f : -dt / .25f), 0, 1);
        if (_open <= 0 && !_shown) { if (_told) { _told = false; _lands.Release(overlay); _roads.Cube?.Forget(overlay); } return; }
        if (_menu is not { } menu) return;
        _told = true;
        _lands.Step(overlay);
        _time += dt; _turned += dt; _hit += dt;
        _says = Math.Max(0, _says - dt); _toasts = Math.Max(0, _toasts - dt); _pressed = Math.Max(0, _pressed - dt);
        if (_asked && (_waits -= dt) <= 0) { _asked = false; (_word, _says) = ("The map device does not answer.", 5); }
        bool inside = _stage is Stage.Region or Stage.Threshold || _stage == Stage.Map && _map != Realm.Road || _stage == Stage.Deck && _before == Stage.Region || _stage == Stage.Tree && _treeFrom == Stage.Region;
        // The way in waits until the land's picture is there.
        if (inside ? _dive > 0 || _lands.Settled(LandPicture(_land)) : true) _dive = Toward(_dive, inside ? DiveLong : 0, inside ? dt : dt * 2.2f);
        for (int i = 0; i < _layer.Length; i++)
        {
            bool on = (int)_stage == i && (i != (int)Stage.Region || _dive > .85f) && (i != (int)Stage.World || _dive <= .3f) || i == (int)Stage.Region && _stage == Stage.Map && _map != Realm.Road;
            _layer[i] = Toward(_layer[i], on ? 1 : 0, dt / (on ? .4f : .25f));
        }
        if (_layer[(int)Stage.Tree] > 0) StepTree(dt);
        int look = _stage == Stage.Faces ? _face : menu.Face;
        _broken = Toward(_broken, look == 6 ? 1 : 0, dt / .75f);
        _eighth = Toward(_eighth, look == Realm.Nightmares ? 1 : 0, dt / .75f);
        _moves = Math.Min(1, _moves + dt / .9f);
        float e = Ease(_moves);
        _camera = (_from.X + (_to.X - _from.X) * e, _from.Y + (_to.Y - _from.Y) * e, _from.Z + (_to.Z - _from.Z) * e);
        if (_stage == Stage.Region && _fresh < 0 && !_asked && _dive >= DiveLong && _turned > .75f && menu.Fresh[_land] is >= 0 and < Realm.PerLand and var fresh && menu.Cards[_land * Realm.PerLand + fresh] != "")
            (_fresh, _shows, _takes) = (fresh, 0, -1);
        if (_fresh >= 0)
        {
            _shows += dt;
            if (_takes >= 0 && (_takes += dt) >= TakeLong) { menu.Fresh[_land] = -1; (_fresh, _hit) = (-1, 0); }
        }
    }

    static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>Makes the pictures in small steps, and once more when the screen has another size.</summary>
    void Prepare(IOverlayService overlay, float dt, float scale)
    {
        if (_art.Problem is { } problem) { if (!_warned) { _warned = true; _context.Logger.Warn($"{Owner} the menu's pictures could not be made: {problem}"); } return; }
        if (!_art.Ready) { _art.Step(dt, scale, _context.Game.Files.ReadStockGameFile); return; }
        for (int i = 0; i < 10 && _art.Next() is { } made; i++) _pictures[made.Name] = overlay.CreateOrUpdateTexture((uint)made.W, (uint)made.H, made.Rgba);
        if (_roads.Problem is { } trouble) { if (!_warnedRoads) { _warnedRoads = true; _context.Logger.Warn($"{Owner} the tree's pictures could not be made: {trouble}"); } }
        else if (!_roads.Ready) _roads.Step(dt, _context.Game.Files.ReadStockGameFile);
        else for (int i = 0; i < 2 && _roads.Next() is { } road; i++) _roadPictures[road.Name] = overlay.CreateOrUpdateTexture((uint)road.W, (uint)road.H, road.Rgba);
        _changed = !_shown && Math.Abs(Math.Clamp(scale, .75f, 2) - _art.Scale) > .01f ? _changed + dt : 0;
        if (_changed < 1.5f) return;
        _changed = 0;
        Forget(overlay);
        _art = new(FileOf);
    }

    bool _warned, _warnedRoads;
    /// <summary>The tree's own sheets: they are the same on every screen, so they stay when the others are made anew.</summary>
    readonly Dictionary<string, OverlayTextureHandle> _roadPictures = [];
    bool RoadsReady => _roads.Out;
    bool Ready => _art.Ready && _pictures.Count >= _art.Count;

    OverlayTextureHandle Picture(string name) => _pictures.TryGetValue(name, out OverlayTextureHandle picture) ? picture : _roadPictures.GetValueOrDefault(name);
    string LandPicture(int land) => (_menu!.Face == 6 ? "b_r" : "r") + land;

    OverlayCanvasInput _mouse;
    CardRules _rules = Roads.Cards([]);

    void Draw(IOverlayDraw ui)
    {
        float width = ui.State.DisplayWidth, height = ui.State.DisplayHeight;
        if (_open <= 0 || width < 1 || height < 1 || _menu is null) return;
        if (!_plain.IsValid)
        {
            IOverlayService overlay = _context.Game.Overlay;
            (_plain, _caps) = (overlay.LoadFontFromFile(MenuArt.PlainFont, 26), overlay.LoadFontFromFile(MenuArt.CapsFont, 30));
        }
        float scale = Math.Min(width / Wide, height / High), left = (width - Wide * scale) / 2, top = (height - High * scale) / 2;
        const OverlayWindowFlags flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse
            | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoNavInputs | OverlayWindowFlags.NoNavFocus | OverlayWindowFlags.NoFocusOnAppearing;
        ui.SetNextWindowPos(0, 0, OverlayCond.Always);
        ui.SetNextWindowSize(width, height, OverlayCond.Always);
        ui.SetNextWindowBgAlpha(0);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow($"##{Id}", flags);
        OverlayCanvasInput mouse = ui.BeginCanvas(Id, width, height, 0);
        _at = ((mouse.MouseX - left) / scale, (mouse.MouseY - top) / scale);
        (_click, _mouse, _scale, _held) = (mouse.LeftClicked, mouse, scale, ui.IsItemActive());
        Pen pen = new(ui, Picture, _plain, _caps, _art.Plain, _art.Caps, left, top, scale, scale, Ease(_open));
        pen.At(-left / scale, -top / scale).Fill(0, 0, width / scale, height / scale, 0x020304);
        if (Ready)
        {
            DrawPages(pen);
            // The page keeps its shape on a wider or higher screen; what moves out of it goes behind these edges.
            Pen all = pen.At(-left / scale, -top / scale);
            if (left > 1) { all.Fill(0, 0, left / scale, height / scale, 0x020304); all.Fill(left / scale + Wide, 0, left / scale, height / scale, 0x020304); }
            if (top > 1) { all.Fill(0, 0, width / scale, top / scale, 0x020304); all.Fill(0, top / scale + High, width / scale, top / scale, 0x020304); }
        }
        else
        {
            pen.Text(_art.Problem is null ? "The lands are drawing near" : "The menu's pictures could not be loaded from the game", 960, 540, 30, 0xA99C82, caps: true, place: 0);
            if (Button(pen, _shown, _art.Problem is null ? "Close" : "Use the ordinary map device", 800, 620, 320)) { if (_art.Problem is null) _shown = false; else Ask("stock"); }
        }
        _click = false;
        ui.EndCanvas();
        if (Ready) SearchField(ui, left, top, scale);
        ui.EndWindow();
        ui.PopStyleVar(3);
    }
}
