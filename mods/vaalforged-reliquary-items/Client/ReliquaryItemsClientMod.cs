using LocalExile.Client.Sdk;

namespace Vaalytics.Mods.ReliquaryItems.Client;

/// <summary>The client half is data alone: the item, its picture, its texts and the Faces' icons come from client-assets.</summary>
public sealed class ReliquaryItemsClientMod : IClientMod
{
    public void Load(IClientContext context) => context.Logger.Info($"[{context.Manifest.Id}] loaded (SDK {context.SdkVersion})");

    public void Unload() { }
}
