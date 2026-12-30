using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Vaalytics.Mods.ReliquaryBoss;

/// <summary>
/// Messages to the client half, in the envelope of LECE's HostRuleset channel (0xA0): "NMOD", version u16 BE, channel and type (u16 length and
/// UTF-8 each), JSON (u32 length and UTF-8), sequence i64 BE; as the bridges of LocalExile-Mods do (siphon-orb NativeBridgeProtocol, Apache-2.0).
/// </summary>
internal sealed class BearerChannel(string id, Action<string> log)
{
    const uint Magic = 0x4E4D4F44;
    const ushort Version = 1;
    long _sequence;

    internal Task SendAsync(Player player, BearerLight light) => SendAsync(player, nameof(BearerLight), json =>
    {
        json.WriteNumber(nameof(light.X), light.X);
        json.WriteNumber(nameof(light.Y), light.Y);
        json.WriteNumber(nameof(light.Direction), light.Direction);
        json.WriteNumber(nameof(light.Beams), light.Beams);
    }, light.X != 0 ? "the light's sound" : "the end of the light's sound");

    internal Task SendAsync(Player player, BearerScream scream) => SendAsync(player, nameof(BearerScream), json =>
    {
        json.WriteNumber(nameof(scream.X), scream.X);
        json.WriteNumber(nameof(scream.Y), scream.Y);
        json.WriteNumber(nameof(scream.Direction), scream.Direction);
        json.WriteNumber(nameof(scream.Side), scream.Side);
    }, scream.X != 0 ? "her scream" : "the end of her scream");

    internal Task SendAsync(Player player, BearerSound sound) => SendAsync(player, nameof(BearerSound), json =>
    {
        json.WriteNumber(nameof(sound.X), sound.X);
        json.WriteNumber(nameof(sound.Y), sound.Y);
        json.WriteNumber(nameof(sound.Cue), (int)sound.Cue);
    }, "a sound");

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
