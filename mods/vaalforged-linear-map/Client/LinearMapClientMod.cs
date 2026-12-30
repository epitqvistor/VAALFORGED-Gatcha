using LocalExile.Client.Sdk;

namespace Vaalytics.Mods.LinearMap.Client;

/// <summary>The client half is data only: the area's row, its graph, its arrival room and its light. Nothing runs here.</summary>
public sealed class LinearMapClientMod : IClientMod
{
    public void Load(IClientContext context) => context.Logger.Info($"[vaalforged-linear-map] loaded (SDK {context.SdkVersion}).");

    public void Unload() { }
}
