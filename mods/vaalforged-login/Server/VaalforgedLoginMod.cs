using GameServer.Modding;

/// <summary>Vaalforged Login changes only the client's login screen. The server half does nothing in the game; it lets the server list the mod.</summary>
public sealed class VaalforgedLoginMod : IMod
{
    public void Load(IModContext mod) => mod.Log($"[{mod.Manifest.Id}] {mod.Manifest.Version} loaded; the login screen is the client half's work.");
}
