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

    // The panels that cover the row. The game's crafting, map device and trade panels are left out: LECE may report them open when they are not.
    const GamePanel OverBuffs = GamePanel.Stash | GamePanel.GuildStash | GamePanel.TradeStash | GamePanel.PassiveTree | GamePanel.AtlasPassiveTree | GamePanel.EscapeMenu;

    int _withering;       // the pet's level while the buff works, 0 while it does not
    int _buffsBefore;     // the game's own buffs in the row
    float _buffPlace = -1, _buffWait, _buffFade, _buffTip;
    bool _buffHidden;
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
        _buffPlace = _buffPlace < 0 ? _buffsBefore : _buffPlace + (_buffsBefore - _buffPlace) * Math.Min(1, seconds * 14); // slides when a buff before it comes or goes
        _buffFade = Math.Clamp(_buffFade + (_buffHidden ? -seconds : seconds) / 0.2f, 0, 1);
    }

    void Look(IClientContext context)
    {
        IReadOnlyList<ActiveBuffInfo> buffs = context.Game.Buffs.GetBuffs();
        // The game shows flask effects in the same row; debuffs have their own below it.
        string[] shown = [.. buffs.Where(b => !b.IsInvisible && !b.IsDebuff && b.BuffId.Length > 0).Select(b => b.BuffId).Distinct()];
        _buffsBefore = Math.Min(shown.Length, BuffRow);
        GamePanel open = OpenPanels(context), stuck = _stuck ?? GamePanel.None, panels = open | stuck;
        _buffHidden = (open & OverBuffs) != 0;
        string log = $"level {_withering}, place {_buffsBefore + 1}, {(_buffHidden ? "hidden" : "shown")}, panels [{panels}], always open [{stuck}], {buffs.Count} buffs, in the row: {string.Join(", ", shown)}";
        if (log == _buffLog) return;
        context.Logger.Info($"[{Id}] Withering icon: {_buffLog = log}");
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
        float scale = height / BuffScreen, size = MathF.Round(BuffSize * scale), x = MathF.Round((BuffLeft + BuffStep * _buffPlace) * scale), y = MathF.Round(BuffTop * scale);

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
