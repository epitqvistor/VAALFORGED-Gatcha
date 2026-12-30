using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryItems;

/// <summary>The four fragments of the Cube. Set in their order into the Reliquary of vaalforged-reliquary-hall, which takes them, they open its gate.</summary>
internal static class Fragments
{
    internal static IEnumerable<IDisposable> Register(string owner)
    {
        // Like a splinter: it stacks and does nothing by itself. Drop level 0 keeps it out of every drop pool.
        foreach (ItemRows.Fragment f in ItemRows.Fragments)
            yield return ItemCatalog.RegisterOverlay(owner, new ItemCatalog.BaseType(Row: -1, f.Id, f.Name, ItemCatalog.ComputeHash32(f.Id), Width: 1, Height: 1,
                f.VisualHash, ["Base", "Usable", "Stack"], MaxCharges: 0, ItemRows.FragmentClass, DropLevel: 0, MaxStack: ItemRows.FragmentStack)
            {
                GroundSize = 1, ModDomain = ItemRows.FragmentDomain, ClassRow = ItemRows.FragmentClassRow,
                CanBeFractured = false, CanBeMirrored = false, CanBeCorrupted = false,
            }, new ItemCatalog.BaseTypeOverlayOptions(VisualIdentityId: f.Visual));
    }

    /// <summary>Puts <paramref name="sets"/> of each fragment into the inventory; how many fragments found room.</summary>
    internal static async Task<int> GiveAsync(Player player, int sets)
    {
        int given = 0;
        foreach (ItemRows.Fragment f in ItemRows.Fragments)
            given += await Program.WorldOf(Program.PlayerOf(player)).ReceiveCurrency(ItemCatalog.ComputeHash32(f.Id), sets, _ => true, f.Name);
        return given;
    }
}
