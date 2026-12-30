using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.ReliquaryHall.Client;

/// <summary>
/// The round button of the hall beside the World map. The game's own round buttons cannot be borrowed: the client has the league of each
/// one built in (the hidden Necropolis button shows in the Necropolis league only), and the others belong to mechanics in use. So the button stands on
/// the rail that the client extender keeps at the right edge of the World map, and a click sends /hall to the server half.
/// </summary>
public sealed class ReliquaryHallClientMod : IClientMod
{
    const string Pin = "Art/2DArt/UIImages/InGame/WorldPanelNecropolisWaypoint", Owner = "[vaalforged-reliquary-hall]";

    /// <summary>The last four digits of the World map's class address in client 3.29.3d. They only tell the map from the other panels of the
    /// left side, which share the rail: until the map has been recognised once, the button shows beside any of them.</summary>
    const ulong MapClass = 0xDF38;
    const int Deep = 5, Many = 400;

    IClientContext? _context;
    ISlotAttachment? _button;
    HallVoices? _voices;
    OfferingWindow? _offering;
    nint _panel, _map;
    int _frames;

    public void Load(IClientContext context)
    {
        _context = context;
        _button = context.Game.Screens.RegisterSlotIconButton(ScreenSlot.LeftPanelExteriorRail, "reliquary-hall", Pin + "PinIcon", Go,
            hoverSprite: Pin + "HighlightedPinIcon", pressedSprite: Pin + "HighlightedPinIcon", options: new SlotAttachmentOptions(Width: 64, Height: 64),
            tooltip: () => TooltipContent.FromLines("The Hollow Reliquary", [new TooltipLine("Click to travel to the Hollow Reliquary")]));
        context.TrackDisposable(_button);
        context.Game.Frame += OnFrame;
        _offering = new OfferingWindow(context);
        _voices = new HallVoices(context);
        _voices.Ask(); // the mod may be loaded in the hall
        context.Logger.Info($"{Owner} loaded (SDK {context.SdkVersion}).");
    }

    public void Unload()
    {
        if (_context is { } context) context.Game.Frame -= OnFrame;
        _offering?.Dispose();
        _offering = null;
        _voices?.Dispose();
        _voices = null;
        _button = null;
        _context = null;
    }

    void Go()
    {
        if (_context is not { } context) return;
        context.Logger.Info($"{Owner} the button was clicked.");
        context.Game.Chat.SendLine("/hall");
        context.Game.Screens.CloseAllPanels();
    }

    void OnFrame(float seconds)
    {
        if (_context is not { } context || _button is not { } button || ++_frames % 6 != 0) return;
        try
        {
            IUiControl? panel = context.Game.Screens.IsPanelOpen(GamePanel.LeftSide) ? context.Game.Screens.GetPanelControl(GamePanel.LeftSide) : null;
            nint now = panel?.NativeHandle ?? 0;
            if (now == _panel) return;
            _panel = now;
            if (panel is null || now == 0) return;
            int left = Many;
            bool map = IsMap(panel, Deep, ref left);
            if (map) _map = now;
            button.Visible = map || _map == 0;
            context.Logger.Info($"{Owner} left panel: class ..{panel.VtableAddress & 0xFFFF:X4}, {(map ? "the World map" : "not known as the World map")}, looked at {Many - left} controls, button {(button.Visible ? "on" : "off")}.");
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException) { _panel = 0; } // the panel closed meanwhile
    }

    static bool IsMap(IUiControl control, int deep, ref int left)
    {
        if (--left < 0) return false;
        if ((control.VtableAddress & 0xFFFF) == MapClass) return true;
        if (deep == 0) return false;
        foreach (IUiControl child in control.Children)
            if (IsMap(child, deep - 1, ref left)) return true;
        return false;
    }
}
