using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Vaalytics.Mods.PetShopTest;

/// <summary>The saved plans: one file per character in <c>data/mods/&lt;id&gt;/plans/</c>. What comes from the client or from a file is checked, never trusted.</summary>
internal sealed class PlanFile(string folder, Action<string> log)
{
    readonly Lock _gate = new();

    string PathOf(string character)
    {
        // Names may hold signs a file name may not, so the file is found by a hash of account, league and character.
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(character)))[..24].ToLowerInvariant();
        return Path.Combine(folder, "plans", hash + ".json");
    }

    public PetsPlans Load(string character)
    {
        lock (_gate)
        {
            try
            {
                string path = PathOf(character);
                if (File.Exists(path))
                {
                    if (Read(File.ReadAllText(path)) is { } plans) return plans;
                    log($"pet plans: {path} is not readable; the character starts with new plans.");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log($"pet plans: not read: {ex.Message}"); }
        }
        return PetsPlans.New();
    }

    public void Save(string character, PetsPlans plans)
    {
        lock (_gate)
        {
            try
            {
                string path = PathOf(character), half = path + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(half, Write(plans));
                File.Move(half, path, overwrite: true); // a crash in between leaves the old file whole
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log($"pet plans: not saved: {ex.Message}"); }
        }
    }

    public static string Write(PetsPlans plans)
    {
        var buffer = new ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("active", plans.Active);
            w.WriteStartArray("names");
            foreach (string name in plans.Names) w.WriteStringValue(name);
            w.WriteEndArray();
            w.WriteStartArray("drops");
            foreach (int[] drops in plans.Drops)
            {
                w.WriteStartArray();
                foreach (int pet in drops) w.WriteNumberValue(pet);
                w.WriteEndArray();
            }
            w.WriteEndArray();
            w.WriteStartArray("auto");
            foreach (int plan in plans.Auto) w.WriteNumberValue(plan);
            w.WriteEndArray();
            w.WriteBoolean("display", plans.Display);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>The plans, or null when any part of them is not sound.</summary>
    public static PetsPlans? Read(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            JsonElement Of(string name) => document.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
            if (!Number(Of(nameof(PetsPlans.Active)), 0, Companions.Plans - 1, out int active)
                || Numbers(Of(nameof(PetsPlans.Auto)), Companions.Triggers, -1, Companions.Plans - 1) is not { } auto
                || Of(nameof(PetsPlans.Display)) is not { ValueKind: JsonValueKind.True or JsonValueKind.False } display) return null;
            JsonElement names = Of(nameof(PetsPlans.Names)), drops = Of(nameof(PetsPlans.Drops));
            if (names.ValueKind != JsonValueKind.Array || names.GetArrayLength() != Companions.Plans
                || drops.ValueKind != JsonValueKind.Array || drops.GetArrayLength() != Companions.Plans) return null;
            var name = new string[Companions.Plans];
            var pets = new int[Companions.Plans][];
            for (int i = 0; i < Companions.Plans; i++)
            {
                if (names[i].ValueKind != JsonValueKind.String || names[i].GetString() is not { Length: > 0 and <= Companions.NameLength } text || text.Any(char.IsControl)
                    || Numbers(drops[i], Companions.DropSlots, -1, Companions.ThornboundBride) is not { } three || three.Any(Companions.IsBattle)) return null;
                for (int k = 0; k < three.Length; k++)
                    if (Array.IndexOf(three, three[k]) < k) three[k] = -1; // a pet is worn once
                (name[i], pets[i]) = (text, three);
            }
            return new(active, name, pets, auto, display.GetBoolean());
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return null; } // the second: text that is no valid Unicode
    }

    static bool Number(JsonElement e, int least, int most, out int number)
    {
        number = 0;
        return e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out number) && number >= least && number <= most;
    }

    static int[]? Numbers(JsonElement e, int count, int least, int most)
    {
        if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() != count) return null;
        var numbers = new int[count];
        for (int i = 0; i < count; i++)
            if (!Number(e[i], least, most, out numbers[i])) return null;
        return numbers;
    }
}
