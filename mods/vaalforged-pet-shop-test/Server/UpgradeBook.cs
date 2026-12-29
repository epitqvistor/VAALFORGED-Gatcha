using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>What a character saves of the upgrades: all Hollow Shards ever gathered but those of rebirths, the rebirths, the ids of the taken nodes,
/// how many maps in a row had no Reliquary, how many draws it made, and the shards ever gathered with those of rebirths.</summary>
internal sealed record UpgradeSave(int Total, int Reborn, string[] Taken, int Missed, int Draws, int Gathered = 0)
{
    internal static readonly UpgradeSave Empty = new(0, 0, [], 0, 0);

    internal string Write() => Json(json =>
    {
        json.WriteNumber("total", Total); json.WriteNumber("reborn", Reborn); json.WriteNumber("missed", Missed); json.WriteNumber("draws", Draws); json.WriteNumber("gathered", Gathered);
        json.WriteStartArray("taken"); foreach (string id in Taken) json.WriteStringValue(id); json.WriteEndArray();
    });

    internal static string Json(Action<Utf8JsonWriter> fill)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer)) { json.WriteStartObject(); fill(json); json.WriteEndObject(); }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>What Write made, or an empty save for anything else.</summary>
    internal static UpgradeSave Read(string? text)
    {
        if (string.IsNullOrEmpty(text)) return Empty;
        try
        {
            using var file = JsonDocument.Parse(text);
            JsonElement r = file.RootElement;
            int Of(string name) => r.GetProperty(name).GetInt32();
            var save = new UpgradeSave(Of("total"), Of("reborn"), Ids(r), Of("missed"), Of("draws"));
            if (save is not { Total: >= 0, Reborn: >= 0 and <= Upgrades.MostReborn, Missed: >= 0, Draws: >= 0 }) return Empty;
            // 0.29 did not save it: then it is what is left and what the rebirths have spent.
            int gathered = r.TryGetProperty("gathered", out JsonElement ever) ? ever.GetInt32() : (int)Math.Min(int.MaxValue, save.Total + (long)save.Reborn * Upgrades.RebirthNeeds * Upgrades.ShardsEach);
            return gathered >= 0 ? save with { Gathered = gathered } : Empty;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { return Empty; }
    }

    internal static string[] Ids(JsonElement of) => [.. of.GetProperty("taken").EnumerateArray().Select(id => id.GetString() ?? "")];
}

/// <summary>The upgrades of a character, saved with it. Each of the last maps keeps the tree with which it was entered, so that nobody farms with one and draws with another.</summary>
internal static class UpgradeBook
{
    const string SaveKey = "vaalforged-pet-shop-test.upgrades", MapKey = "vaalforged-pet-shop-test.upgrades-map";
    /// <summary>So many maps with a Reliquary a character can go back to, and find them as they were.</summary>
    internal const int MostMaps = 8;
    const int MostTotal = 1_000_000_000;

    static ISavedData Data(Player player) => Program.WorldOf(Program.PlayerOf(player)).CharacterData;

    static void Save(Player player, string key, Func<string?, string> change)
    {
        if (!Data(player).Change(key, text => change(text))) throw new InvalidOperationException("the character's data was not saved");
    }

    internal static UpgradeSave Of(Player player) => UpgradeSave.Read(Data(player).Get(SaveKey));

    internal static void Change(Player player, Func<UpgradeSave, UpgradeSave> change) => Save(player, SaveKey, text => change(UpgradeSave.Read(text)).Write());

    /// <summary>How many Voidstones are in the Atlas, which all characters of the account in this league share.</summary>
    internal static int Stones(Player player) => System.Numerics.BitOperations.PopCount((uint)MapBossFights.CachedVoidstoneMask(Game.PersonalStashOf(player), Game.ItemsFor(player)));

    internal static int Points(Player player) => Upgrades.Points(Of(player).Total);

    static HashSet<int> Taken(UpgradeSave save) => Upgrades.Mend(save.Taken, Upgrades.Points(save.Total), save.Reborn);

    internal static HashSet<int> Taken(Player player) => Taken(Of(player));

    /// <summary>The rules of the tree as it stands.</summary>
    internal static UpgradeRules Now(Player player) => UpgradeRules.Of(Taken(player));

    /// <summary>The rules of the tree with which this map was entered. Asked for the first time, it is the tree as it stands.</summary>
    internal static UpgradeRules For(Player player, string map)
    {
        if (Fixed(Data(player).Get(MapKey), map) is { } nodes) return UpgradeRules.Of(nodes);
        HashSet<int> taken = Taken(player);
        string entered = UpgradeSave.Json(json =>
        {
            json.WriteString("map", map);
            json.WriteStartArray("taken"); foreach (int node in taken) json.WriteStringValue(Upgrades.All[node].Id); json.WriteEndArray();
        });
        Save(player, MapKey, text => string.Join('\n', Maps(text).Prepend(entered).Take(MostMaps)));
        return UpgradeRules.Of(taken);
    }

    /// <summary>One line for each map, the latest first.</summary>
    static string[] Maps(string? text) => (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    static int[]? Fixed(string? text, string map) => Maps(text).Select(line => Entered(line, map)).FirstOrDefault(nodes => nodes is not null);

    static int[]? Entered(string text, string map)
    {
        if (!text.Contains(map, StringComparison.Ordinal)) return null; // most lines are of other maps
        try
        {
            using var file = JsonDocument.Parse(text);
            return file.RootElement.GetProperty("map").GetString() == map ? [.. UpgradeSave.Ids(file.RootElement).Select(Upgrades.Find).Where(i => i >= 0).Distinct()] : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException) { return null; }
    }

    internal static void Gather(Player player, int shards)
    {
        if (shards > 0) Change(player, s => s with { Total = (int)Math.Min(MostTotal, (long)s.Total + shards), Gathered = (int)Math.Min(MostTotal, (long)s.Gathered + shards) });
    }

    /// <summary>Makes these nodes the character's tree. Answers why not, or nothing.</summary>
    internal static string Take(Player player, IEnumerable<int> nodes)
    {
        HashSet<int> wished = [.. nodes];
        if (!wished.All(Upgrades.Open)) return "That upgrade is not built yet.";
        if (!Upgrades.Sound(wished, int.MaxValue, int.MaxValue)) return "That upgrade cannot be reached.";
        string refused = "";
        Change(player, s =>
        {
            if (!Upgrades.Sound(wished, Upgrades.Points(s.Total), s.Reborn)) { refused = "Not enough points."; return s; }
            refused = "";
            return s with { Taken = [.. wished.Order().Select(i => Upgrades.All[i].Id)] };
        });
        return refused;
    }

    /// <summary>Empties the tree above for one more point beneath. Answers why not, or nothing.</summary>
    internal static string Rebirth(Player player)
    {
        string refused = "";
        int stones = Stones(player);
        Change(player, s =>
        {
            HashSet<int> taken = Taken(s);
            refused = s.Reborn >= Upgrades.MostReborn ? "The Reliquary has nothing deeper to show."
                : taken.Count(i => !Upgrades.All[i].Beneath) < Upgrades.RebirthNeeds ? $"Allocate {Upgrades.RebirthNeeds} points first."
                : s.Gathered < Upgrades.RebirthShards ? string.Create(CultureInfo.InvariantCulture, $"Gather {Upgrades.RebirthShards:N0} Hollow Shards first.")
                : stones < Upgrades.RebirthStones ? $"Socket {Upgrades.RebirthStones} Voidstones first." : "";
            return refused.Length > 0 ? s : s with
            {
                Total = s.Total - Upgrades.RebirthNeeds * Upgrades.ShardsEach, Reborn = s.Reborn + 1,
                Taken = [.. taken.Where(i => Upgrades.All[i].Beneath).Order().Select(i => Upgrades.All[i].Id)],
            };
        });
        return refused;
    }
}
