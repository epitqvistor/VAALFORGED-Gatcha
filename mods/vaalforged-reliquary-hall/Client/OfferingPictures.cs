using System.IO.Compression;
using System.Text;
using LocalExile.Client.Sdk.Engine;

namespace Vaalytics.Mods.ReliquaryHall.Client;

/// <summary>The pictures of the offering, from offering.bin (art-src/pack_offering.py): read and decoded beside the game, then given to the graphics card one a frame, and let go on leaving the hall.</summary>
internal sealed class OfferingPictures(IOverlayService overlay, string file, Action<string> warn)
{
    /// <summary>A picture and the part of the common 1000 px picture that it covers.</summary>
    internal readonly record struct Picture(OverlayTextureHandle Texture, float X0, float Y0, float X1, float Y1);
    sealed record Decoded(string Name, float[] Box, int Width, int Height, byte[] Pixels);

    readonly Dictionary<string, Picture> _made = [];
    Queue<Decoded>? _waiting;
    Task<Queue<Decoded>>? _reading;

    internal bool Ready { get; private set; }
    internal bool Failed => _reading is { IsFaulted: true };
    internal Picture this[string name] => _made.GetValueOrDefault(name);

    /// <summary>One step a frame; the first starts it.</summary>
    internal void Step()
    {
        if (Ready || !overlay.IsAvailable) return;
        _reading ??= Task.Run(Read);
        if (!_reading.IsCompleted) return;
        if (_reading.IsFaulted) { if (_waiting is null) warn($"the pictures of the offering cannot be read: {_reading.Exception!.GetBaseException().Message}"); _waiting ??= []; return; }
        _waiting ??= _reading.Result;
        if (_waiting.TryDequeue(out Decoded? next))
        {
            _made[next.Name] = new(overlay.CreateOrUpdateTexture((uint)next.Width, (uint)next.Height, next.Pixels), next.Box[0], next.Box[1], next.Box[2], next.Box[3]);
            return;
        }
        Ready = true;
    }

    internal void Release()
    {
        foreach (Picture p in _made.Values) if (p.Texture.IsValid) overlay.DestroyTexture(p.Texture);
        _made.Clear();
        (_waiting, _reading, Ready) = (null, null, false);
    }

    Queue<Decoded> Read()
    {
        byte[] all = File.ReadAllBytes(file);
        using var from = new BinaryReader(new MemoryStream(all));
        var made = new Queue<Decoded>();
        var jpeg = new Jpeg();
        for (int left = from.ReadInt32(); left > 0; left--)
        {
            string name = Encoding.ASCII.GetString(from.ReadBytes(from.ReadByte()));
            float[] box = [from.ReadSingle(), from.ReadSingle(), from.ReadSingle(), from.ReadSingle()];
            int width = from.ReadUInt16(), height = from.ReadUInt16(), colours = from.ReadInt32(), clear = from.ReadInt32(), at = (int)from.BaseStream.Position;
            byte[] pixels = new byte[width * height * 4], alpha = new byte[width * height];
            jpeg.Decode(all, at, colours, width, height, pixels);
            using (var packed = new DeflateStream(new MemoryStream(all, at + colours, clear), CompressionMode.Decompress)) packed.ReadExactly(alpha);
            for (int i = 0; i < alpha.Length; i++) pixels[i * 4 + 3] = alpha[i];
            made.Enqueue(new(name, box, width, height, pixels));
            from.BaseStream.Position = at + colours + clear;
        }
        made.Enqueue(Round("glow", d => MathF.Pow(1 - d, 2.2f), 255));
        made.Enqueue(Round("shade", d => .45f + .40f * d, 0));
        return made;
    }

    /// <summary>A round light, or the dark of a socket: one colour, its strength by the distance from the middle.</summary>
    static Decoded Round(string name, Func<float, float> strength, byte grey)
    {
        const int size = 128;
        byte[] pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1, d = MathF.Min(1, MathF.Sqrt(dx * dx + dy * dy));
                int at = (y * size + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = grey;
                pixels[at + 3] = (byte)(255 * strength(d) + .5f);
            }
        return new(name, [0, 0, 1, 1], size, size, pixels);
    }
}
