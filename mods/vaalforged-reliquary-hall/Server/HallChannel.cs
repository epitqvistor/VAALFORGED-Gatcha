using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Vaalytics.Mods.ReliquaryHall;

/// <summary>
/// Messages to and from the client half, in the envelope of LECE's HostRuleset channel (0xA0): "NMOD", version u16 BE, channel and type (u16 length and
/// UTF-8 each), JSON (u32 length and UTF-8), sequence i64 BE; as the bridges of LocalExile-Mods do (siphon-orb NativeBridgeProtocol, Apache-2.0).
/// </summary>
internal sealed class HallChannel(string id, Action<string> log)
{
    const uint Magic = 0x4E4D4F44;
    const ushort Version = 1;
    long _sequence;

    /// <summary>What the client half may ask: what is here, how many fragments there are, and whether these four open the gate.</summary>
    internal void Hook(Func<Player, Task> asked, Func<Player, Task> looked, Func<Player, int[], Task> offered) => Client.OnRuleset(id, Client.DefaultRulesetId, async (client, payload) =>
    {
        (string? type, string text) = Read(payload.Span);
        switch (type)
        {
            case nameof(HallAsk): await asked(client.Player); return true;
            case nameof(HallLook): await looked(client.Player); return true;
            case nameof(HallOffer):
                if (Offered(text) is { } laid) await offered(client.Player, laid);
                return true;
            default: return false;
        }
    });

    /// <summary>The message's type and its JSON; no type when it is not for this mod or not sound.</summary>
    (string? Type, string Text) Read(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 6 || BinaryPrimitives.ReadUInt32BigEndian(frame) != Magic || BinaryPrimitives.ReadUInt16BigEndian(frame[4..]) != Version || Text(ref frame, 6) != id
            || Text(ref frame, 0) is not { } type) return default;
        return frame.Length >= 4 && BinaryPrimitives.ReadUInt32BigEndian(frame) is var length && length <= frame.Length - 4 ? (type, Encoding.UTF8.GetString(frame.Slice(4, (int)length))) : (type, "");
    }

    /// <summary>The four numbers of a <see cref="HallOffer"/>, or null when it is not sound.</summary>
    static int[]? Offered(string text)
    {
        try
        {
            using JsonDocument json = JsonDocument.Parse(text);
            var laid = new int[4];
            string[] names = [nameof(HallOffer.UpperLeft), nameof(HallOffer.UpperRight), nameof(HallOffer.LowerLeft), nameof(HallOffer.LowerRight)];
            if (json.RootElement.ValueKind != JsonValueKind.Object) return null;
            foreach (JsonProperty p in json.RootElement.EnumerateObject())
                if (Array.FindIndex(names, n => n.Equals(p.Name, StringComparison.OrdinalIgnoreCase)) is >= 0 and var i && (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out laid[i]))) return null;
            return laid;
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

    internal Task SendAsync(Player player, HallSounds sounds) => SendAsync(player, nameof(HallSounds), json =>
    {
        json.WriteString(nameof(sounds.Play), sounds.Play);
        json.WriteNumber(nameof(sounds.AltarX), sounds.AltarX);
        json.WriteNumber(nameof(sounds.AltarY), sounds.AltarY);
        json.WriteNumber(nameof(sounds.GateX), sounds.GateX);
        json.WriteNumber(nameof(sounds.GateY), sounds.GateY);
    }, $"sounds of the hall: {(sounds.Play.Length > 0 ? sounds.Play : "what hums")}");

    internal Task SendAsync(Player player, HallOffering offering) => SendAsync(player, nameof(HallOffering), json =>
    {
        json.WriteString(nameof(offering.Say), offering.Say);
        json.WriteNumber(nameof(offering.Left), offering.Left);
        json.WriteNumber(nameof(offering.UpperLeft), offering.UpperLeft);
        json.WriteNumber(nameof(offering.UpperRight), offering.UpperRight);
        json.WriteNumber(nameof(offering.LowerLeft), offering.LowerLeft);
        json.WriteNumber(nameof(offering.LowerRight), offering.LowerRight);
    }, $"offering: {(offering.Say.Length > 0 ? offering.Say : "numbers")}");

    async Task SendAsync(Player player, string name, Action<Utf8JsonWriter> write, string what)
    {
        IClientChannel client = Client.For(player);
        if (!client.Connected || player.LeavingArea) return;
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }
        byte[] channel = Encoding.UTF8.GetBytes(id), type = Encoding.UTF8.GetBytes(name), text = stream.ToArray(), frame = new byte[22 + channel.Length + type.Length + text.Length];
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
        try { await client.SendRuleset(Client.DefaultRulesetId, frame, what); }
        catch (Exception ex) { log($"{what} not sent: {ex.GetType().Name}: {ex.Message}"); }
    }
}
