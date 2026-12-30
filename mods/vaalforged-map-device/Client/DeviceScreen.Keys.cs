using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>
/// Our menu in the place of the game's Atlas: its two keys, its button on the bar at the bottom, and its tree. The game itself is not changed; what would open the Atlas is caught before it gets there.
/// </summary>
internal sealed partial class DeviceScreen
{
    /// <summary>The server says so on entering an area: our device is on, and the player has come far enough to have an Atlas.</summary>
    bool _instead;
    float _quiet;

    void Keys()
    {
        _context.TrackDisposable(_context.Game.Input.Keybinds.Register(Id + ".lands", "Atlas: The Riven Lands", KeyChord.FromKey('G'), () => Call("lands")));
        _context.TrackDisposable(_context.Game.Input.Keybinds.Register(Id + ".tree", "Atlas: The Eight Roads", KeyChord.FromKey('G', KeyModifiers.Control), () => Call("tree")));
        _context.TrackDisposable(_context.Game.Input.OnMouse(OnMouse, priority: -100));
        _context.Game.Screens.ScreenChanged += OnScreen;
    }

    /// <summary>One of the two pages, wherever the player stands; pressed once more it closes. False leaves the key to the game.</summary>
    bool Call(string what)
    {
        if (!_instead || _context.Game.Overlay.GetState().WantTextInput) return false;
        if (_quiet > 0) return true;
        _quiet = .15f;
        if (!_shown) _context.Net.Send(new DeviceAsk(what, 0, 0, 0, [], []));
        else if (what == "tree") { if (_stage == Stage.Tree) _shown = false; else OpenTree(); }
        else if (_stage == Stage.Tree) Go(Stage.World); else _shown = false;
        return true;
    }

    /// <summary>The Atlas button of the game's own bar opens our lands.</summary>
    void OnMouse(MouseEventArgs mouse)
    {
        if (!_instead || _shown || mouse.Button != MouseButton.Left || mouse.Kind != InputEventKind.Down) return;
        IUiControl? on = _context.Game.Hover.HoveredControl;
        for (int up = 0; on is not null && up < 4; up++, on = on.Parent)
            if (on.Id == "atlas_button") { mouse.Handled = true; Call("lands"); return; }
    }

    /// <summary>Should the game's tree of the Atlas come up all the same, it goes and ours comes.</summary>
    void OnScreen(ScreenChangedEventArgs screen)
    {
        if (!_instead || !screen.IsOpen || screen.Panel != GamePanel.AtlasPassiveTree) return;
        _context.Game.Screens.CloseAllPanels();
        if (!_shown) { _quiet = 0; Call("tree"); }
    }
}
