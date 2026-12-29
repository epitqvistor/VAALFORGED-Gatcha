using System.Buffers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// The server end of the LECE HostRuleset (0xA0) channel <see cref="Companions.Channel"/>. The handshake follows the official
/// LocalExile-Mods bridges (siphon-orb NativeBridgeProtocol, Apache-2.0): it is answered unless a GatewayBridgeBus is present,
/// and never consumed, so every mod sees it.
/// </summary>
internal sealed class PetBridge(Func<Player, PetsWorn, Task> onWorn, Func<Player, Task> onAsk, Action<Player, PetsPlans> onPlans, Func<Player, object, Task> onSeals, Func<Player, object, Task> onCube, Func<Player, object, Task> onShop, Func<Player, object, Task> onUpgrades, Action<string> log)
{
    const string SystemChannel = "__host";
    const string GatewayBusDomainKey = "LocalExile.NativeMods.GatewayBus.v1";

    long _sequence;

    /// <summary>True when the packet was a message of this channel.</summary>
    public async Task<bool> HandleAsync(Player player, byte[] message)
    {
        byte row;
        byte[] payload;
        try { (row, payload) = InstanceRulesets.ReadAction(message); }
        catch (InvalidDataException) { return false; }
        if (row != NmodEnvelope.HostRulesetId || !NmodEnvelope.TryDecode(payload, out string channel, out string type, out string json)) return false;
        if (channel == SystemChannel && type == "ClientHandshake")
        {
            if (!HasExternalGatewayBus()) await AnswerHandshakeAsync(player);
            return false;
        }
        if (!string.Equals(channel, Companions.Channel, StringComparison.OrdinalIgnoreCase)) return false;
        if (type == nameof(PetsWorn) && Read(json) is { } worn) await onWorn(player, worn);
        else if (type == nameof(PetsAsk)) await onAsk(player);
        else if (type == nameof(PetsPlans) && PlanFile.Read(json) is { } plans) onPlans(player, plans);
        else if (ReadSeals(type, json) is { } wish) await onSeals(player, wish);
        else if (ReadCube(type, json) is { } cube) await onCube(player, cube);
        else if (ReadShop(type, json) is { } trade) await onShop(player, trade);
        else if (ReadUpgrades(type, json) is { } upgrade) await onUpgrades(player, upgrade);
        return true;
    }

    /// <summary>A <see cref="PetsWorn"/>, or null when the message is not a sound one: it comes from a client, so nothing in it is trusted.</summary>
    internal static PetsWorn? Read(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (Numbers(document.RootElement, nameof(PetsWorn.Slots)) is not { } slots
                || Numbers(document.RootElement, nameof(PetsWorn.Levels)) is not { } levels || levels.Any(l => l is < 1 or > Companions.MaxLevel)
                || Numbers(document.RootElement, nameof(PetsWorn.Points)) is not { } points || points.Any(p => p is < 0 or > Companions.PathLength)) return null;
            for (int i = 0; i < slots.Length; i++)
                if (Array.IndexOf(slots, slots[i]) < i) slots[i] = -1; // a pet is worn once
            return new(slots, levels, points);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A sound <see cref="SealsAsk"/>, <see cref="SealPut"/> or <see cref="SealTake"/>, else null. Whether the place and the item exist is the board's to say.</summary>
    internal static object? ReadSeals(string type, string json)
    {
        if (type == nameof(SealsAsk)) return new SealsAsk();
        if (type is not (nameof(SealPut) or nameof(SealTake))) return null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            long? Number(string name) => document.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value is
                { ValueKind: JsonValueKind.Number } e && e.TryGetInt64(out long n) ? n : null;
            if (Number(nameof(SealPut.Place)) is not (>= 0 and < SealsState.Places and long place)) return null;
            return type == nameof(SealTake) ? new SealTake((int)place) : Number(nameof(SealPut.Id)) is { } id ? new SealPut((int)place, id) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A sound <see cref="CubeAsk"/> or <see cref="CubeWish"/>, else null. Whether it may be is the desk's to say.</summary>
    internal static object? ReadCube(string type, string json)
    {
        if (type == nameof(CubeAsk)) return new CubeAsk();
        if (type != nameof(CubeWish)) return null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            int? Number(string name) => document.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value is
                { ValueKind: JsonValueKind.Number } e && e.TryGetInt32(out int n) ? n : null;
            return Number(nameof(CubeWish.Turn)) is >= 0 and int turn && Number(nameof(CubeWish.Kind)) is >= 1 and <= 4 and int kind ? new CubeWish(turn, kind) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A sound <see cref="ShopAsk"/>, <see cref="ShopBuy"/> or <see cref="ShopRefresh"/>, else null.</summary>
    internal static object? ReadShop(string type, string json)
    {
        if (type == nameof(ShopAsk)) return new ShopAsk();
        if (type == nameof(ShopRefresh)) return new ShopRefresh();
        if (type != nameof(ShopBuy)) return null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            return document.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(nameof(ShopBuy.Place), StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Number } e
                && e.TryGetInt32(out int place) && place >= 0 && place < SealShop.Shelf.Length ? new ShopBuy(place) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A sound <see cref="UpgradesAsk"/>, <see cref="UpgradesTake"/> or <see cref="UpgradesRebirth"/>, else null. Whether the nodes may be taken is the desk's to say.</summary>
    internal static object? ReadUpgrades(string type, string json)
    {
        if (type == nameof(UpgradesAsk)) return new UpgradesAsk();
        if (type is not (nameof(UpgradesTake) or nameof(UpgradesRebirth))) return null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            JsonElement value = document.RootElement.EnumerateObject().FirstOrDefault(p => p.Name.Equals(type == nameof(UpgradesTake) ? nameof(UpgradesTake.Taken) : nameof(UpgradesRebirth.Reborn), StringComparison.OrdinalIgnoreCase)).Value;
            if (type == nameof(UpgradesRebirth)) return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int reborn) && reborn >= 0 ? new UpgradesRebirth(reborn) : null;
            return value.ValueKind == JsonValueKind.Array && value.GetArrayLength() <= Upgrades.All.Length && value.EnumerateArray().All(id => id.ValueKind == JsonValueKind.String)
                ? new UpgradesTake([.. value.EnumerateArray().Select(id => id.GetString()!).Distinct()]) : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { return null; } // the second one: text that is no Unicode
    }

    static int[]? Numbers(JsonElement message, string name)
    {
        if (message.ValueKind != JsonValueKind.Object) return null;
        foreach (JsonProperty p in message.EnumerateObject())
        {
            if (!p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() != Companions.Slots) return null;
            var numbers = new int[Companions.Slots];
            int at = 0;
            foreach (JsonElement e in p.Value.EnumerateArray())
                if (e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out numbers[at++])) return null;
            return numbers;
        }
        return null;
    }

    /// <summary>Tells the client half whether its pets' buff works, which shows or hides the icon.</summary>
    public Task TellAsync(Player player, PetBuffs buffs) => SendAsync(player, Companions.Channel, nameof(PetBuffs), $$"""{"withering":{{buffs.Withering}}}""", "pet buffs");

    public Task TellAsync(Player player, PetsPlans plans) => SendAsync(player, Companions.Channel, nameof(PetsPlans), PlanFile.Write(plans), "pet plans");

    public Task TellAsync(Player player, Trigger trigger) => SendAsync(player, Companions.Channel, nameof(PetsTrigger), $$"""{"kind":{{(int)trigger}}}""", "pet trigger " + trigger);

    public Task TellAsync(Player player, SealsState seals) => SendAsync(player, Companions.Channel, nameof(SealsState), Write(seals), "pact seals");

    public Task TellAsync(Player player, HollowState hollow) => SendAsync(player, Companions.Channel, nameof(HollowState), Write(hollow), "hollow shards");

    public Task TellAsync(Player player, CubeState cube) => SendAsync(player, Companions.Channel, nameof(CubeState), Write(cube), "hollow reliquary");

    public Task TellAsync(Player player, CubeShut _) => SendAsync(player, Companions.Channel, nameof(CubeShut), "{}", "hollow reliquary");

    public Task TellAsync(Player player, ShopState shop) => SendAsync(player, Companions.Channel, nameof(ShopState), Write(shop), "seal shop");

    public Task TellAsync(Player player, ShopShut _) => SendAsync(player, Companions.Channel, nameof(ShopShut), "{}", "seal shop");

    public Task TellAsync(Player player, UpgradesState upgrades) => SendAsync(player, Companions.Channel, nameof(UpgradesState), Write(upgrades), "upgrades");

    internal static string Write(UpgradesState upgrades) => UpgradeSave.Json(w =>
    {
        w.WriteNumber("event", upgrades.Event); w.WriteNumber("total", upgrades.Total); w.WriteNumber("reborn", upgrades.Reborn);
        w.WriteStartArray("taken"); foreach (string id in upgrades.Taken) w.WriteStringValue(id); w.WriteEndArray();
        w.WriteString("refused", upgrades.Refused); w.WriteNumber("gathered", upgrades.Gathered); w.WriteNumber("stones", upgrades.Stones);
    });

    internal static string Write(ShopState shop)
    {
        var buffer = new ArrayBufferWriter<byte>(512);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("event", shop.Event); w.WriteNumber("chaos", shop.Chaos); w.WriteNumber("divine", shop.Divine);
            w.WriteStartArray("costs"); foreach (int cost in shop.Costs) w.WriteNumberValue(cost); w.WriteEndArray();
            w.WriteStartArray("shelf"); foreach (int tier in shop.Shelf) w.WriteNumberValue(tier); w.WriteEndArray();
            w.WriteNumber("sold", shop.Sold); w.WriteNumber("refresh", shop.Refresh); w.WriteNumber("place", shop.Place);
            if (shop.Bought is { } bought) { w.WritePropertyName("bought"); Write(w, bought); } else w.WriteNull("bought");
            w.WriteString("refused", shop.Refused);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    static void Write(Utf8JsonWriter w, SealItem item)
    {
        w.WriteStartObject();
        w.WriteNumber("id", item.Id); w.WriteNumber("place", item.Place); w.WriteNumber("kind", item.Kind); w.WriteNumber("rarity", item.Rarity);
        w.WriteBoolean("known", item.Known); w.WriteNumber("level", item.Level); w.WriteString("name", item.Name); w.WriteString("base", item.Base);
        w.WriteStartArray("lines"); foreach (string line in item.Lines) w.WriteStringValue(line); w.WriteEndArray();
        w.WriteEndObject();
    }

    internal static string Write(CubeState cube)
    {
        var buffer = new ArrayBufferWriter<byte>(4096);
        using (var w = new Utf8JsonWriter(buffer))
        {
            void Tiles(string name, CubeTile[] tiles)
            {
                w.WriteStartArray(name);
                foreach (CubeTile t in tiles)
                {
                    w.WriteStartObject();
                    w.WriteString("name", t.Name); w.WriteString("kind", t.Kind); w.WriteString("look", t.Look); w.WriteString("art", t.Art);
                    w.WriteNumber("count", t.Count); w.WriteNumber("tier", t.Tier); w.WriteNumber("chance", t.Chance); w.WriteBoolean("rare", t.Rare);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
            }
            w.WriteStartObject();
            w.WriteNumber("turn", cube.Turn); w.WriteNumber("event", cube.Event); w.WriteNumber("shards", cube.Shards); w.WriteNumber("cost", cube.Cost); w.WriteNumber("wagers", cube.Wagers); w.WriteNumber("mostWagers", cube.MostWagers);
            Tiles("offers", cube.Offers); Tiles("haul", cube.Haul); w.WriteNumber("haulCount", cube.HaulCount);
            w.WriteNumber("hit", cube.Hit); Tiles("rare", cube.Rare); w.WriteNumber("rareHit", cube.RareHit); w.WriteString("refused", cube.Refused); w.WriteNumber("times", cube.Times); Tiles("gifts", cube.Gifts);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    internal static string Write(HollowState hollow)
    {
        static string Say(bool yes) => yes ? "true" : "false";
        return $$"""{"shards":{{hollow.Shards}},"cost":{{hollow.Cost}},"shown":{{Say(hollow.Shown)}},"waiting":{{Say(hollow.Waiting)}},"gain":{{hollow.Gain}},"from":{{hollow.From}},"free":{{hollow.Free}}}""";
    }

    internal static string Write(SealsState seals)
    {
        var buffer = new ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer))
        {
            void Numbers(string name, int[] numbers) { w.WriteStartArray(name); foreach (int n in numbers) w.WriteNumberValue(n); w.WriteEndArray(); }
            w.WriteStartObject();
            w.WriteBoolean("free", seals.Free);
            w.WriteStartArray("items");
            foreach (SealItem item in seals.Items) Write(w, item);
            w.WriteEndArray();
            Numbers("greater", seals.Greater); Numbers("lesser", seals.Lesser);
            w.WriteString("refused", seals.Refused);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    async Task SendAsync(Player player, string channel, string type, string json, string what)
    {
        IClientChannel client = Client.For(player);
        if (!client.Connected || player.LeavingArea) return;
        byte[] frame = NmodEnvelope.Encode(channel, type, json, Interlocked.Increment(ref _sequence));
        try { await client.SendRuleset(NmodEnvelope.HostRulesetId, frame, "0x02c9 " + what); }
        catch (Exception ex) { log($"{what}: not sent: {ex.GetType().Name}: {ex.Message}"); }
    }

    static bool HasExternalGatewayBus() =>
        AppDomain.CurrentDomain.GetData(GatewayBusDomainKey) is ConcurrentDictionary<string, object> state
        && state.TryGetValue("participants", out object? raw)
        && raw is ConcurrentDictionary<string, object[]> { IsEmpty: false };

    async Task AnswerHandshakeAsync(Player player)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteString("serverVersion", "LocalExile-3.29.3d");
            w.WriteString("bridgeVersion", "1.2.3");
            w.WriteNumber("protocolVersion", NmodEnvelope.ProtocolVersion);
            w.WriteNumber("hostRulesetId", NmodEnvelope.HostRulesetId);
            w.WriteNumber("preferredTransport", 1);
            w.WriteStartArray("requiredMods");
            w.WriteEndArray();
            w.WriteStartArray("serverCapabilities");
            w.WriteStringValue(Companions.Channel);
            w.WriteEndArray();
            w.WriteNull("expectedContentRowMapDigest");
            w.WriteEndObject();
        }
        await SendAsync(player, SystemChannel, "ServerHandshake", Encoding.UTF8.GetString(buffer.WrittenSpan), "LECE handshake");
    }
}
