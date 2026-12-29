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

    /// <summary>Answers the client half's <see cref="HallAsk"/>.</summary>
    internal void Hook(Func<Player, Task> asked) => Client.OnRuleset(id, Client.DefaultRulesetId, async (client, payload) =>
    {
        switch (TypeOf(payload.Span))
        {
            case nameof(HallAsk): await asked(client.Player); return true;
            default: return false;
        }
    });

    string? TypeOf(ReadOnlySpan<byte> frame) =>
        frame.Length >= 6 && BinaryPrimitives.ReadUInt32BigEndian(frame) == Magic && BinaryPrimitives.ReadUInt16BigEndian(frame[4..]) == Version
        && Text(ref frame, 6) == id ? Text(ref frame, 0) : null;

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
