using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace Vaalytics.Mods.ReliquaryItems;

/// <summary>The Girdle of the Eight Faces as an item, in LocalExile's catalogs. It drops from nothing until the Reliquary's boss is there.</summary>
internal static class Girdle
{
    internal static IEnumerable<IDisposable> Register(string owner)
    {
        // A Heavy Belt in all but its Id; drop level 0 keeps this copy out of every drop pool.
        yield return ItemCatalog.RegisterOverlay(owner, new ItemCatalog.BaseType(Row: -1, ItemRows.Base, ItemRows.BaseName, ItemCatalog.ComputeHash32(ItemRows.Base), Width: 2, Height: 1,
            ItemRows.VisualHash, ["Base", "LocalStats", "Mods"], MaxCharges: 0, ItemRows.Class, DropLevel: 0)
        {
            Tags = new HashSet<string> { "default", "belt" }, ClassRow = ItemRows.ClassRow, GroundSize = 2,
            CanBeFractured = true, CanHaveVeiledMods = true, CanBeMirrored = true, CanBeCorrupted = true,
        }, new ItemCatalog.BaseTypeOverlayOptions(VisualIdentityId: ItemRows.Visual));
        foreach (ItemRows.Line line in ItemRows.Lines)
            yield return ModCatalog.RegisterOverlay(owner, new ModCatalog.Mod(Row: -1, line.Id, HashOf(line), "", Domain: 1, GenerationType: 3, line.Level,
                [.. line.Stats.Select(s => new ModCatalog.ModStat(Stat.Of(s.Stat), s.Min, s.Max))]) { Families = [line.Family], SpawnWeights = [("default", 0)] });
        yield return UniqueCatalog.RegisterOverlay(owner, new UniqueCatalog.Definition(ItemRows.Name, ItemRows.Base, [.. ItemRows.Lines.Where(l => Slot(l) < ItemRows.MostFaces).Select(l => l.Id)],
            ItemLevel: 86, Implicits: [ItemRows.Implicit], EncounterOnly: true)
        {
            NameWordHash = ItemCatalog.ComputeHash32(ItemRows.Name), VisualIdentityHash = ItemRows.VisualHash,
        }, 0);
    }

    /// <summary>Of a hundred belts, how many have two Faces and how many three. The others have one.</summary>
    internal const int TwoPercent = 13, ThreePercent = 2;

    /// <summary>An unidentified belt with one to three different Faces, each drawn by its weight: what identifying it will show.</summary>
    /// <param name="count">How many Faces, for the test command; 0 for chance.</param>
    /// <param name="wanted">Faces it must have, for the test command.</param>
    internal static Item? Make(Player player, Random random, int count = 0, params int[] wanted)
    {
        if (Game.UniquesFor(player) is not { } uniques || uniques.Find(ItemRows.Name) is not { } girdle || uniques.Create(girdle, random) is not { } belt) return null;
        int[] faces = Draw(random, count, null, wanted);
        return belt with { Identified = false, Mods = [.. belt.Mods.Where(m => SlotOf(m) < faces.Length).Select(m => SlotOf(m) is >= 0 and var slot ? m with { Values = [faces[slot] + 1] } : m)] };
    }

    internal static readonly string[] Builds = [.. ItemRows.Faces.Skip(ItemRows.OldFaces).Select(f => f.Build).Distinct()];

    /// <summary>The Faces of a belt are of any builds, each once.</summary>
    /// <param name="build">Only Faces of this build, for the test command.</param>
    internal static int[] Draw(Random random, int count = 0, string? build = null, params int[] wanted)
    {
        List<int> faces = [.. wanted.Distinct().Take(ItemRows.MostFaces)];
        if (count == 0) count = faces.Count > 0 ? faces.Count : random.Next(100) switch { < ThreePercent => 3, < ThreePercent + TwoPercent => 2, _ => 1 };
        int[] pool = [.. Enumerable.Range(ItemRows.OldFaces, ItemRows.FaceCount - ItemRows.OldFaces).Where(f => build is null || ItemRows.Faces[f].Build == build)];
        while (faces.Count < Math.Min(count, ItemRows.MostFaces))
        {
            var left = pool.Except(faces).ToArray();
            int roll = random.Next(left.Sum(f => ItemRows.Faces[f].Weight));
            faces.Add(left.First(f => (roll -= ItemRows.Faces[f].Weight) < 0));
        }
        return Ordered(faces);
    }

    /// <summary>The build's Faces, from the most common to the rarest.</summary>
    internal static IEnumerable<int> OfBuild(string build) => Enumerable.Range(ItemRows.OldFaces, ItemRows.FaceCount - ItemRows.OldFaces).Where(f => ItemRows.Faces[f].Build == build);

    /// <summary>The belt's lines go from the most common rarity to the rarest.</summary>
    static int[] Ordered(IEnumerable<int> faces) => [.. faces.OrderByDescending(f => ItemRows.Faces[f].Weight)];

    /// <summary>
    /// The Faces with the weakest one awakened: the next rarity of its own build that the belt has not. One that cannot rise lets the next
    /// weakest rise. Null when there is nothing left to awaken.
    /// </summary>
    internal static (int[] Faces, int From, int To)? Awakened(int[] faces)
    {
        if (faces.Any(f => f < ItemRows.OldFaces || f >= ItemRows.FaceCount)) return null;
        foreach (int weakest in Ordered(faces))
        {
            int next = OfBuild(ItemRows.Faces[weakest].Build).FirstOrDefault(f => ItemRows.Faces[f].Weight < ItemRows.Faces[weakest].Weight && !faces.Contains(f), -1);
            if (next >= 0) return (Ordered([.. faces.Select(f => f == weakest ? next : f)]), weakest, next);
        }
        return null;
    }

    /// <summary>The Keeper has fallen: the weakest Face of the belt that the player wears awakens, on the item itself. False when nothing changed.</summary>
    internal static async Task<bool> Awaken(Player player)
    {
        var items = Game.ItemsOf(player);
        if (items.Items(PlayerInventories.Belt).FirstOrDefault(i => i.Item.Identified && i.Item.TypeHash == ItemCatalog.ComputeHash32(ItemRows.Base)) is not { } worn) return false;
        (int[] Faces, int From, int To)? done = null;
        var after = items.Change(PlayerInventories.Belt, worn.Id, belt =>
        {
            done = Awakened(FacesOf(belt));
            return done is { } step ? belt with { Mods = [.. belt.Mods.Select(m => SlotOf(m) is >= 0 and var slot && slot < step.Faces.Length ? m with { Values = [step.Faces[slot] + 1] } : m)] } : belt;
        });
        if (after is null || done is not { } awakened) return false;
        Game.MarkPlayerStats(player, PlayerStatStep.Sources);
        uint inventory = PlayerInventories.InventoryId(PlayerInventories.Belt);
        await global::Program.Send(player, InstanceItems.InventoryChange(inventory, items.NextRevision(PlayerInventories.Belt), [after.Id], [after]), $"0x00bf the Girdle of the Eight Faces, item {after.Id}, awakened");
        if (player.Commands is { } chat)
            await chat.Reply($"{ItemRows.Faces[awakened.From].Name} awakens as {ItemRows.Faces[awakened.To].Name} ({ItemRows.Faces[awakened.To].Rarity}): {ItemRows.Faces[awakened.To].Text}");
        return true;
    }

    /// <summary>
    /// The number by which the client knows a modifier. When another mod's modifier has it already, LECE gives ours the next free one as it
    /// merges the tables, so the merged row is asked first.
    /// </summary>
    internal static ushort HashOf(ItemRows.Line line) => ClientTables.Table("Mods").First("Id", line.Id)?.IntOrNull("HASH16") is int merged and > 0 and <= ushort.MaxValue ? (ushort)merged : line.Hash;

    static int Slot(ItemRows.Line line) => Array.IndexOf(ItemRows.Slots, line.Stats[0].Stat);

    static readonly ushort[] SlotMods = [.. ItemRows.Lines.Where(l => Slot(l) >= 0).Select(HashOf)];

    static int SlotOf(ItemMod mod) => Array.IndexOf(SlotMods, mod.Hash);

    internal static int[] FacesOf(Item belt) => [.. belt.Mods.Where(m => SlotOf(m) >= 0).Select(m => m.Values[0] - 1)];

    /// <summary>GameEvents.CurrencyCrafted: a Divine Orb rolls the Life and the Resistances anew. The Faces and their time are the belt's own for good.</summary>
    internal static void Keep(CurrencyCraftedContext craft)
    {
        if (craft.Before.Mods.All(m => SlotOf(m) < 0)) return;
        ushort turning = HashOf(ItemRows.Lines.First(l => l.Stats[0].Stat == ItemRows.Every));
        craft.Result = craft.Result with { Mods = [.. craft.Result.Mods.Select(m => SlotOf(m) >= 0 || m.Hash == turning ? craft.Before.Mods.FirstOrDefault(b => b.Hash == m.Hash) ?? m : m)] };
    }
}
