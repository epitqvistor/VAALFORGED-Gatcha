using LocalExile.Client.Sdk;

namespace Vaalytics.Mods.MapDevice.Client;

/// <summary>The client half: the window of our map device. The model and its table rows are data.</summary>
public sealed class MapDeviceClientMod : IClientMod
{
    DeviceScreen? _screen;

    public void Load(IClientContext context)
    {
        _screen = new(context);
        context.Logger.Info($"[vaalforged-map-device] loaded (SDK {context.SdkVersion}).");
    }

    public void Unload()
    {
        _screen?.Dispose();
        _screen = null;
    }
}
