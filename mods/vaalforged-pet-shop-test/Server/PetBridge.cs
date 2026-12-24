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
internal sealed class PetBridge(Func<Player, int[], Task> onWorn, Action<string> log)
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
        if (type == nameof(PetsWorn) && ReadSlots(json) is { } slots) await onWorn(player, slots);
        return true;
    }

    /// <summary>The slots of a <see cref="PetsWorn"/>, or null when the message is not one: it comes from a client, so nothing in it is trusted.</summary>
    internal static int[]? ReadSlots(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            foreach (JsonProperty p in document.RootElement.EnumerateObject())
            {
                if (!p.Name.Equals(nameof(PetsWorn.Slots), StringComparison.OrdinalIgnoreCase)) continue;
                if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() != Companions.Slots) return null;
                var slots = new List<int>();
                foreach (JsonElement e in p.Value.EnumerateArray())
                {
                    if (e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out int pet)) return null;
                    slots.Add(pet >= 0 && slots.Contains(pet) ? -1 : pet); // a pet is worn once
                }
                return [.. slots];
            }
        }
        catch (JsonException) { }
        return null;
    }

    static bool HasExternalGatewayBus() =>
        AppDomain.CurrentDomain.GetData(GatewayBusDomainKey) is ConcurrentDictionary<string, object> state
        && state.TryGetValue("participants", out object? raw)
        && raw is ConcurrentDictionary<string, object[]> { IsEmpty: false };

    async Task AnswerHandshakeAsync(Player player)
    {
        IClientChannel client = Client.For(player);
        if (!client.Connected || player.LeavingArea) return;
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
        byte[] frame = NmodEnvelope.Encode(SystemChannel, "ServerHandshake", Encoding.UTF8.GetString(buffer.WrittenSpan), Interlocked.Increment(ref _sequence));
        try { await client.SendRuleset(NmodEnvelope.HostRulesetId, frame, "0x02c9 LECE handshake"); }
        catch (Exception ex) { log($"the LECE handshake was not answered: {ex.GetType().Name}: {ex.Message}"); }
    }
}
