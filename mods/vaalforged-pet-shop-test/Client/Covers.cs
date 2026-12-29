using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The windows of other mods that are part of the game's own interface, such as All The Commands. LECE draws its overlay over all of that, so what
/// this mod keeps on the game screen (the icon of Withering, the plan, the shards) would lie on such a window. It is left out while one is there.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    // All The Commands hangs its window into the root of the game's interface without telling LECE a name; the crafting window has one and fills the screen.
    const string CommandsWindow = "all_the_commands_panel", CraftingWindow = "vaalforged_crafting_window";
    const float CoverBorder = 12, CoverLeast = 300; // in units of 1600 to the screen's height: a window's border stands outside its place; smaller things are no windows

    UiRect[] _covers = []; // replaced as a whole: the drawing may read it meanwhile
    float _coverWait;
    string _coverLog = "";

    void StepCovers(IClientContext context, float seconds)
    {
        if (_withering == 0 && _hudFade <= 0 && _hollowFade <= 0) { _covers = []; _coverWait = 0; return; }
        if ((_coverWait -= seconds) > 0) return;
        _coverWait = 0.05f;
        List<UiRect> covers = [];
        try
        {
            foreach (IUiWindow window in context.Game.Ui.OpenWindows) Cover(window, window.Id == CraftingWindow, covers);
            if (Root(context) is { } root)
                foreach (IUiControl control in root.GetChildren())
                    if (control.Id == CommandsWindow) Cover(control, true, covers);
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException) { return; } // a window closed meanwhile: the next look is soon
        _covers = [.. covers];
        string log = string.Join(", ", covers.Select(r => $"{r.X:0},{r.Y:0} {r.Width:0} x {r.Height:0}"));
        if (log == _coverLog) return;
        context.Logger.Debug($"[{Id}] windows over the game: {(_coverLog = log) switch { "" => "none", _ => log }}");
    }

    static void Cover(IUiControl window, bool known, List<UiRect> covers)
    {
        if (!window.Visible) return;
        UiRect r = window.Rect;
        // A layer of another mod that fills the screen may be clear: only of a known one it is sure that it covers.
        if (r.Width >= CoverLeast && r.Height >= CoverLeast && (known || r.Height < PanelScreen * 0.98f || r.Width < PanelScreen)) covers.Add(r);
    }

    /// <summary>The top of the game's interface, found from its HUD; none while an area loads.</summary>
    static IUiControl? Root(IClientContext context)
    {
        IUiControl? control = context.Game.Screens.GetPanelControl(GamePanel.Hud);
        for (int i = 0; control is not null && i < 64; i++)
        {
            if (control.Parent is not { } parent || parent.NativeHandle == control.NativeHandle) return control;
            control = parent;
        }
        return null;
    }

    /// <summary>Whether a window lies over a place on the screen, given in points.</summary>
    bool Covered(float left, float top, float width, float height, float screen)
    {
        float unit = screen / PanelScreen;
        foreach (UiRect r in _covers)
            if (left < (r.X + r.Width + CoverBorder) * unit && left + width > (r.X - CoverBorder) * unit && top < (r.Y + r.Height + CoverBorder) * unit && top + height > (r.Y - CoverBorder) * unit) return true;
        return false;
    }
}
