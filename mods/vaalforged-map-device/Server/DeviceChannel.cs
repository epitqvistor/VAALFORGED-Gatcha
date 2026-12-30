using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Vaalytics.Mods.MapDevice;

/// <summary>
/// Messages to and from the client half, in the envelope of LECE's HostRuleset channel (0xA0): "NMOD", version u16 BE, channel and type (u16 length and
/// UTF-8 each), JSON (u32 length and UTF-8), sequence i64 BE; as the bridges of LocalExile-Mods do (siphon-orb NativeBridgeProtocol, Apache-2.0).
/// </summary>
internal sealed class DeviceChannel(string id, Action<string> log)
{
    const uint Magic = 0x4E4D4F44;
    const ushort Version = 1;
    long _sequence;

    internal void Hook(Func<Player, DeviceAsk, Task> asked) => Client.OnRuleset(id, Client.DefaultRulesetId, async (client, payload) =>
    {
        (string? type, string text) = Read(payload.Span);
        if (type != nameof(DeviceAsk)) return false;
        if (Ask(text) is { } ask) await asked(client.Player, ask);
        return true;
    });

    /// <summary>The message's type and its JSON; no type when it is not for this mod or not sound.</summary>
    (string? Type, string Text) Read(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 6 || BinaryPrimitives.ReadUInt32BigEndian(frame) != Magic || BinaryPrimitives.ReadUInt16BigEndian(frame[4..]) != Version || Text(ref frame, 6) != id
            || Text(ref frame, 0) is not { } type) return default;
        return frame.Length >= 4 && BinaryPrimitives.ReadUInt32BigEndian(frame) is var length && length <= frame.Length - 4 ? (type, Encoding.UTF8.GetString(frame.Slice(4, (int)length))) : (type, "");
    }

    /// <summary>What the player asks for; null when the message is not sound.</summary>
    static DeviceAsk? Ask(string text)
    {
        if (text.Length > 6000) return null;
        try
        {
            using JsonDocument json = JsonDocument.Parse(text);
            if (json.RootElement.ValueKind != JsonValueKind.Object) return null;
            string? what = null; int a = 0, b = 0, c = 0; string[] deck = []; int[] tree = [];
            foreach (JsonProperty p in json.RootElement.EnumerateObject())
            {
                bool Is(string name) => name.Equals(p.Name, StringComparison.OrdinalIgnoreCase);
                if (Is(nameof(DeviceAsk.Do))) { if (p.Value.ValueKind != JsonValueKind.String) return null; what = p.Value.GetString(); }
                else if (Is(nameof(DeviceAsk.A))) { if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out a)) return null; }
                else if (Is(nameof(DeviceAsk.B))) { if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out b)) return null; }
                else if (Is(nameof(DeviceAsk.C))) { if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out c)) return null; }
                else if (Is(nameof(DeviceAsk.Deck)) && p.Value.ValueKind == JsonValueKind.Array)
                {
                    if (p.Value.GetArrayLength() > Realm.DeckMost || p.Value.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.String)) return null;
                    deck = [.. p.Value.EnumerateArray().Select(e => e.GetString()!)];
                }
                else if (Is(nameof(DeviceAsk.Tree)) && p.Value.ValueKind == JsonValueKind.Array)
                {
                    if (p.Value.GetArrayLength() >= Roads.Nodes.Length || p.Value.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out _))) return null;
                    tree = [.. p.Value.EnumerateArray().Select(e => e.GetInt32())];
                }
            }
            return what is null ? null : new(what, a, b, c, deck, tree);
        }
        catch (JsonException) { return null; }
    }

    static string? Text(ref ReadOnlySpan<byte> frame, int skip)
    {
        frame = frame[skip..];
        if (frame.Length < 2) return null;
        int length = BinaryPrimitives.ReadUInt16BigEndian(frame);
        if (frame.Length < 2 + length) return null;
        string text = Encoding.UTF8.GetString(frame.Slice(2, length));
        frame = frame[(2 + length)..];
        return text;
    }

    internal async Task SendAsync(Player player, DeviceMenu window)
    {
        IClientChannel client = Client.For(player);
        if (!client.Connected || player.LeavingArea) return;
        byte[] channel = Encoding.UTF8.GetBytes(id), type = Encoding.UTF8.GetBytes(nameof(DeviceMenu)), text = JsonSerializer.SerializeToUtf8Bytes(window),
            frame = new byte[22 + channel.Length + type.Length + text.Length];
        int at = 0;
        Span<byte> Next(int length) { at += length; return frame.AsSpan(at - length, length); }
        BinaryPrimitives.WriteUInt32BigEndian(Next(4), Magic);
        BinaryPrimitives.WriteUInt16BigEndian(Next(2), Version);
        BinaryPrimitives.WriteUInt16BigEndian(Next(2), (ushort)channel.Length);
        channel.CopyTo(Next(channel.Length));
        BinaryPrimitives.WriteUInt16BigEndian(Next(2), (ushort)type.Length);
        type.CopyTo(Next(type.Length));
        BinaryPrimitives.WriteUInt32BigEndian(Next(4), (uint)text.Length);
        text.CopyTo(Next(text.Length));
        BinaryPrimitives.WriteInt64BigEndian(Next(8), Interlocked.Increment(ref _sequence));
        try { await client.SendRuleset(Client.DefaultRulesetId, frame, $"map device: {window.Say}"); }
        catch (Exception ex) { log($"map device message not sent: {ex.GetType().Name}: {ex.Message}"); }
    }
}
