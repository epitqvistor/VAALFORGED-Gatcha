using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>
/// The icon of Withering among the game's buffs, at the top left. The game takes a buff's name, text and picture from its own table, which a
/// mod can add to only through the merged game data, so this one is drawn over the game, behind the last of the game's own buffs. It shows
/// while the server half says that the buff works.
/// </summary>
public sealed partial class PetShopTestClientMod
{
    // The game's row of buffs on a screen 1440 high: where the picture of the first starts (it has 2 clear pixels around the frame), its size, and
    // the step to the next. Measured on a screenshot.
    const float BuffLeft = 13, BuffTop = 8, BuffSize = 90, BuffStep = 97, BuffScreen = 1440;
    const int BuffRow = 14; // the last place that is surely on the screen and left of the minimap

    // LECE gives the places of the game's controls in units of which the screen's height has 1600. The minimap takes the last 420, a panel at the right 986.
    const float PanelScreen = 1600, MinimapWide = 420, PanelWide = 986;

    // The panels that cover the row, unless they stand at the left: then the game moves the row beside them. The game's crafting, map device and trade panels are left out: LECE may report them open when they are not.
    const GamePanel FullPanels = GamePanel.PassiveTree | GamePanel.AtlasPassiveTree | GamePanel.EscapeMenu;
    const GamePanel OverBuffs = GamePanel.Stash | GamePanel.GuildStash | GamePanel.TradeStash | FullPanels;
    static readonly GamePanel[] LeftPanels = [GamePanel.LeftSide, GamePanel.Stash, GamePanel.GuildStash, GamePanel.TradeStash];

    int _withering;       // the pet's level while the buff works, 0 while it does not
    int _buffsBefore;     // the game's own buffs in the row
    float _buffPlace = -1, _buffWait, _buffFade, _buffTip;
    bool _buffHidden;
    float _buffShift;     // how far a panel at the left pushes the row, on a screen 1440 high; the game does it at once
    bool _buffNoRoom;     // the pushed row ends under the minimap or a panel at the right
    GamePanel? _stuck;    // panels reported open ever since the area was entered: a report that never changes hides nothing
    string _buffLog = "";

    void OnBuffs(PetBuffs buffs) => _withering = buffs.Withering is >= 1 and <= Companions.MaxLevel ? buffs.Withering : 0;

    /// <summary>Four times a second: how many buffs the game shows, and whether a panel lies over the row.</summary>
    void PlaceBuff(IClientContext context, float seconds)
    {
        if (_withering == 0) { _buffFade = 0; _buffPlace = -1; return; }
        if ((_buffWait -= seconds) <= 0)
        {
            _buffWait = 0.25f;
            Look(context);
        }
        else if ((OpenPanels(context) & (GamePanel.LeftSide | OverBuffs)) != 0 || _buffShift > 0) Beside(context); // each frame, or the icon stays on the panel for a moment
        _buffPlace = _buffPlace < 0 ? _buffsBefore : _buffPlace + (_buffsBefore - _buffPlace) * Math.Min(1, seconds * 14); // slides when a buff before it comes or goes
        _buffFade = Math.Clamp(_buffFade + (_buffHidden || _buffNoRoom ? -seconds : seconds) / 0.2f, 0, 1);
    }

    void Look(IClientContext context)
    {
        IReadOnlyList<ActiveBuffInfo> buffs = context.Game.Buffs.GetBuffs();
        // The game shows flask effects in the same row; debuffs have their own below it.
        string[] shown = [.. buffs.Where(b => !b.IsInvisible && !b.IsDebuff && b.BuffId.Length > 0).Select(b => b.BuffId).Distinct()];
        _buffsBefore = Math.Min(shown.Length, BuffRow);
        GamePanel open = OpenPanels(context), stuck = _stuck ?? GamePanel.None, panels = open | stuck;
        Beside(context);
        string log = $"level {_withering}, place {_buffsBefore + 1}, {(_buffHidden || _buffNoRoom ? "hidden" : "shown")}, pushed by {_buffShift:0}, panels [{panels}], always open [{stuck}], {buffs.Count} buffs, in the row: {string.Join(", ", shown)}";
        if (log == _buffLog) return;
        context.Logger.Info($"[{Id}] Withering icon: {_buffLog = log}");
    }

    /// <summary>Where the row starts: a panel at the left, such as the World map or the stash, pushes it to the panel's right edge.</summary>
    void Beside(IClientContext context)
    {
        GamePanel open = OpenPanels(context);
        float height = context.Game.Overlay.GetState().DisplayHeight, wide = height < 1 ? 0 : context.Game.Overlay.GetState().DisplayWidth / height * PanelScreen, edge = 0;
        foreach (GamePanel panel in LeftPanels)
        {
            if ((open & panel) == 0) continue;
            UiRect r;
            try { r = context.Game.Screens.GetPanelControl(panel) is { Visible: true } control ? control.Rect : default; }
            catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException) { continue; } // the panel closed meanwhile
            if (r.Width > 1 && r.Height > PanelScreen / 2 && r.X is > -8 and < 8 && r.X + r.Width < wide * 0.6f) edge = Math.Max(edge, r.X + r.Width);
        }
        _buffShift = edge * BuffScreen / PanelScreen;
        // A panel that is open without a place at the left lies over the row, or its place is not known: better no icon than one on the panel.
        _buffHidden = (open & FullPanels) != 0 || (edge == 0 && (open & (OverBuffs | GamePanel.LeftSide)) != 0);
        float end = (wide - ((open & (GamePanel.Inventory | GamePanel.RightSide)) != 0 ? PanelWide : MinimapWide)) * BuffScreen / PanelScreen;
        _buffNoRoom = _buffShift > 0 && _buffShift + BuffLeft + BuffStep * _buffsBefore + BuffSize > end;
    }

    /// <summary>The game's open panels, without those reported open ever since the area was entered.</summary>
    GamePanel OpenPanels(IClientContext context)
    {
        GamePanel panels = context.Game.Screens.ActivePanels, stuck = (_stuck ?? panels) & panels;
        _stuck = stuck;
        return panels & ~stuck;
    }

    /// <summary>A small window over the game. A picture in it is placed from the window's corner, not from the screen's.</summary>
    static void OverlayWindow(IOverlayDraw ui, string id, float left, float top, float w, float h, OverlayWindowFlags extra, Action<OverlayCanvasInput> draw)
    {
        const OverlayWindowFlags flags = OverlayWindowFlags.NoTitleBar | OverlayWindowFlags.NoResize | OverlayWindowFlags.NoMove | OverlayWindowFlags.NoScrollbar | OverlayWindowFlags.NoScrollWithMouse
            | OverlayWindowFlags.NoCollapse | OverlayWindowFlags.NoSavedSettings | OverlayWindowFlags.NoNavInputs | OverlayWindowFlags.NoNavFocus | OverlayWindowFlags.NoFocusOnAppearing;
        ui.SetNextWindowPos(left, top, OverlayCond.Always);
        ui.SetNextWindowSize(w, h, OverlayCond.Always);
        ui.SetNextWindowBgAlpha(0);
        ui.PushStyleVar(OverlayStyleVar.WindowPadding, 0, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowBorderSize, 0);
        ui.PushStyleVar(OverlayStyleVar.WindowRounding, 0);
        ui.BeginWindow("##" + Id + id, flags | extra);
        draw(ui.BeginCanvas(id, w, h, 0));
        ui.EndCanvas();
        ui.EndWindow();
        ui.PopStyleVar(3);
    }

    void DrawBuff(IOverlayDraw ui)
    {
        if (_place != Place.Closed || _withering == 0 || _buffFade <= 0) return;
        float height = ui.State.DisplayHeight;
        if (height < 1) return;
        float scale = height / BuffScreen, size = MathF.Round(BuffSize * scale), x = MathF.Round((_buffShift + BuffLeft + BuffStep * _buffPlace) * scale), y = MathF.Round(BuffTop * scale);
        if (Covered(x, y, size, size, height)) { _buffTip = 0; return; }

        // Only the icon itself is under the mouse; the game keeps every other click.
        OverlayWindow(ui, "buff", x, y, size, size, OverlayWindowFlags.None, mouse =>
        {
            _buffTip = Math.Clamp(_buffTip + (mouse.IsHovered ? 1 : -1) / 8f, 0, 1);
            new Fit(ui, 0, 0, size / 180).Image(Picture("buff_withering"), 0, 0, 180, 180, _buffFade);
        });
        if (_buffTip <= 0) return;
        float s = height / ArtHeight * 0.9f, top = y + size + 8 * scale;
        OverlayWindow(ui, "bufftip", x, top, 480 * s, 198 * s, OverlayWindowFlags.NoInputs,
            _ => new Fit(ui, 0, 0, s).Image(Picture(_withering == Companions.MaxLevel ? "word_box6" : "word_box"), 0, 0, 480, 198, _buffTip * _buffFade));
    }
}
