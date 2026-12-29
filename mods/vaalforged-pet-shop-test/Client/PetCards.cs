using System.IO.Compression;
using System.Runtime.Intrinsics;

namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>What is painted on a card: the pet in its niche, its name and its words. Colours as light (not as screen values), multiplied by alpha.</summary>
sealed class Painting(int width, int height)
{
    public readonly int Width = width, Height = height;
    public readonly Half[] Data = new Half[width * height * 4];

    Vector128<float>[]? _ready;

    /// <summary>The same as vectors, only while the painting is being laid into pictures: this way it takes twice the memory.</summary>
    public Vector128<float>[] Ready()
    {
        if (_ready is { } made) return made;
        made = new Vector128<float>[Width * Height];
        for (int i = 0; i < made.Length; i++) made[i] = Vector128.Create((float)Data[4 * i], (float)Data[4 * i + 1], (float)Data[4 * i + 2], (float)Data[4 * i + 3]);
        return _ready = made;
    }

    public void Rest() => _ready = null;
}

/// <summary>
/// The cards. Their metal, the ground of the painting and the films are our own work and come with the mod; so are the paintings of the pets, which are laid into the niche as old,
/// cracked pictures. Only the letters are read from the player's own game. Nothing of the game is shipped.
/// </summary>
sealed partial class GameArt
{
    /// <summary>Where a file of the mod lies.</summary>
    public Func<string, string> Home { get; set; } = name => name;
    /// <summary>The paintings by pet, once the pictures are ready.</summary>
    public Painting[] Paintings { get; private set; } = [];
    Lazy<Pix>[] _cards = [];

    void CardRecipes()
    {
        for (int i = 0; i < PetShopTestClientMod.Pets.Length; i++)
        {
            int pet = i;
            Make("pets_card" + pet, 495, 755, c => c.Image(_cards[pet].Value, 0, 0, 495, 747.5f));
            Make("shop_card" + pet, 296, 451.4f, c => c.Image(_cards[pet].Value, 0, 0, 296, 447));
            Make("card" + pet, 420, 640, c => { c.Shadow(42, 52, 336, 520, 12, 0.85f); c.Image(_cards[pet].Value, 35, 56, 350, 528.5f); });
            Make("pets_art" + pet, 137, 149, c => c.Image(Niche(pet, 137 / 149f), 0, 0, 137, 149));
            Make("shop_face" + pet, 262, 262, c => Medal(c, pet, 131));
            Make("pact_face" + pet, 186, 186, c => Medal(c, pet, 93));
        }
        Button("plaque_back", 312, 66, "Back", 27, 64); Button("plaque_continue", 312, 66, "Draw Again", 27, 64);
    }

    /// <summary>The pet alone, cut from its card.</summary>
    Pix Niche(int pet, float shape)
    {
        Pix card = _cards[pet].Value;
        const float unit = 1510 / 6.80f;
        int h = (int)(2.44f * unit), w = (int)(h * shape), x0 = (card.Width - w) / 2, y0 = (int)(card.Height / 2 - 0.86f * unit - h / 2f);
        Pix made = new(w, h);
        for (int y = 0; y < h; y++) card.Data.AsSpan(((y0 + y) * card.Width + x0) * 4, w * 4).CopyTo(made.Data.AsSpan(y * w * 4));
        return made;
    }

    /// <summary>The pet in a round frame of worn gold.</summary>
    void Medal(GameCanvas c, int pet, float radius)
    {
        float edge = radius * 0.055f;
        c.Image(Niche(pet, 1), edge, edge, 2 * (radius - edge), 2 * (radius - edge), round: true, shade: 14, inset: 4);
        c.Ring(radius, radius, radius - edge * 0.55f, edge * 0.95f, 0x1A120BFF); c.Ring(radius, radius, radius - edge * 0.62f, edge * 0.50f, 0x8A6530FF); c.Ring(radius, radius, radius - edge * 0.70f, edge * 0.20f, 0xD9B06AFF, 0.8f);
    }

    /// <summary>Paints the pets, then lays them into the cards as they stand in the shop. The cards themselves are made only as they are asked for.</summary>
    void PaintPets()
    {
        Tone.Read(Home("tone.lut"));
        byte[][] ground = Ground(Home("niche.map"), out int w, out int h);
        Painting[] made = new Painting[PetShopTestClientMod.Pets.Length];
        Parallel.For(0, made.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, pet => made[pet] = PaintPet(pet, ground, w, h));
        FramePack bare = new(Home("cards.bin"));
        CardLight light = new(Home("cards.light"));
        _cards = [.. made.Select((face, pet) => new Lazy<Pix>(() =>
        {
            // The upper half of a picture is its colour, the lower half how opaque it is.
            byte[] rgba = new byte[bare.Width * bare.Height * 4];
            bare.Decode(new Jpeg(), PetShopTestClientMod.TierOf(pet), rgba);
            light.Lay(face, PetShopTestClientMod.TierOf(pet), rgba, 1);
            face.Rest();
            Pix card = new(bare.Width, bare.Height / 2);
            for (int i = 0; i < card.Data.Length; i += 4)
            {
                int a = rgba[card.Data.Length + i + 1]; a = a < 8 ? 0 : a > 247 ? 255 : a;
                for (int c = 0; c < 3; c++) card.Data[i + c] = (byte)((rgba[i + c] * a + 127) / 255);
                card.Data[i + 3] = (byte)a;
            }
            return card;
        }))];
        _nextPaintings = made;
    }
    Painting[] _nextPaintings = [];

    /// <summary>The ground of the paintings: planes of bytes, deflated. 0-2 colour, 3 how much of the pet's light, 4 brush and cracks, 5 where the paint is gone, 6 dark towards the edge, 7 the bare wood, 8 where the niche is, 9 worn letters.</summary>
    static byte[][] Ground(string path, out int w, out int h)
    {
        byte[] file = File.ReadAllBytes(path);
        (w, h) = (BitConverter.ToInt32(file, 0), BitConverter.ToInt32(file, 4));
        if (w is <= 0 or > 4096 || h is <= 0 or > 4096 || BitConverter.ToInt32(file, 8) != 10) throw new InvalidDataException("damaged ground of the paintings");
        byte[][] planes = new byte[10][];
        using DeflateStream packed = new(new MemoryStream(file, 12, file.Length - 12), CompressionMode.Decompress);
        for (int i = 0; i < planes.Length; i++) packed.ReadExactly(planes[i] = new byte[w * h]);
        return planes;
    }

    static float Smooth(float from, float to, float v) { v = Math.Clamp((v - from) / (to - from), 0, 1); return v * v * (3 - 2 * v); }

    Painting PaintPet(int pet, byte[][] ground, int w, int h)
    {
        Pix own = OwnPicture(pet);
        // Letters: beaten gold on the plate, bone on the slab. They are painted into a picture of the card's own size first.
        int tier = PetShopTestClientMod.TierOf(pet);
        float u = w / 4.4f;
        float Y(float y) => (3.355f - y) * u;
        GameCanvas words = new(1, w, h);
        string name = PetShopTestClientMod.Pets[pet], what = CardWords(pet);
        float size = Math.Min(0.345f * u, 2.88f * u / _caps.Width(name));
        words.Text(_caps, size, name, 0, Y(-1.17f) - 40, 80, Colour(.90f, .68f, .36f), w, middle: true);
        words.Text(_caps, 0.205f * u, Tiers[tier].Name + (Companions.IsBattle(pet) ? " Battle Pet" : " Pet"), 0, Y(-1.80f) - 25, 50, tier switch { 0 => Colour(.50f, .66f, .90f), 1 => Colour(.78f, .62f, .95f), _ => Colour(.95f, .60f, .27f) }, w, middle: true);
        List<string> lines = [""];
        foreach (string word in what.Split(' ')) { string longer = lines[^1].Length == 0 ? word : lines[^1] + " " + word; if (_plain.Width(longer) * 0.235f * u < 3.15f * u) lines[^1] = longer; else lines.Add(word); }
        for (int i = 0; i < lines.Count; i++) words.Text(_plain, 0.235f * u, lines[i], 0, Y(-2.36f) + (i - lines.Count / 2f) * 0.29f * u, 0.29f * u, Colour(.84f, .78f, .67f), w, middle: true);

        (int x0, int y0, int w, int h) part = NicheBox(ground[8], w, h);
        GameCanvas scene = new(1, part.w, part.h);
        scene.Image(own, 0, 0, part.w, part.h);
        Painting made = new(w, h);
        float[] worn = [.085f, .060f, .040f];
        for (int i = 0; i < w * h; i++)
        {
            float niche = ground[8][i] / 255f, letter = words.Pix.Data[i * 4 + 3] / 255f, alpha = Math.Max(niche, letter * ground[9][i] / 255f * 1.12f);
            if (alpha <= 0) continue;
            alpha = Math.Min(1, alpha);
            float dark = ground[6][i] / 255f;
            for (int c = 0; c < 3; c++)
            {
                float v;
                if (niche > 0)
                {
                    // Our own painting fills the niche; time has gone over it lightly: thin cracks, a little paint lost at the rim.
                    float cracks = 1 - (1 - Math.Min(1, ground[4][i] / 255f * 1.4f)) * 0.55f, lost = ground[5][i] / 255f * (1 - dark) * 0.8f;
                    v = scene.Pix.Data[((i / w - part.y0) * part.w + i % w - part.x0) * 4 + c] / 255f;
                    v = (v * cracks * (1 - lost) + worn[c] * 2 * ground[7][i] / 255f * lost) * (0.35f + 0.65f * dark);
                }
                else v = words.Pix.Data[i * 4 + c] / 255f / Math.Max(letter, 0.004f);
                v = Math.Clamp(v, 0, 1);
                made.Data[i * 4 + c] = (Half)((v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f)) * alpha);
            }
            made.Data[i * 4 + 3] = (Half)alpha;
        }
        return made;
    }

    /// <summary>Our own picture of a pet.</summary>
    Pix OwnPicture(int pet)
    {
        FramePack file = new(Home("pet" + pet + ".bin"));
        Pix made = new(file.Width, file.Height);
        file.Decode(new Jpeg(), 0, made.Data);
        return made;
    }

    static (int, int, int, int) NicheBox(byte[] niche, int w, int h)
    {
        (int l, int t, int r, int b) = (w, h, 0, 0);
        for (int i = 0; i < niche.Length; i++) if (niche[i] > 0) (l, t, r, b) = (Math.Min(l, i % w), Math.Min(t, i / w), Math.Max(r, i % w), Math.Max(b, i / w));
        return (l, t, r - l + 1, b - t + 1);
    }

    static uint Colour(float r, float g, float b) => (uint)(r * 255) << 24 | (uint)(g * 255) << 16 | (uint)(b * 255) << 8 | 255;

    static string CardWords(int pet) => pet == Companions.ThornboundBride ? "22% chance to double Hollow Reliquary rewards" : Companions.IsBattle(pet) ? "Gain " + Paths.First(p => p.Pet == pet).Word : Perks(pet)[0];
}
