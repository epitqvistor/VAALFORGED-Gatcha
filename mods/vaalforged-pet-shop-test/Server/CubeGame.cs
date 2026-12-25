using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>So many of one reward. The key "gate" is The Reliquary Wakes, "skull" the Red Skull, "omen" the Hollow Omen.</summary>
internal readonly record struct Pile(string Key, int Count);

/// <summary>A Reliquary as it stands: the eight offers, and what was drawn and not claimed yet. Every step raises the turn.
/// By <paramref name="Times"/> its rewards are multiplied when they are claimed; 0 is not rolled yet.</summary>
internal sealed record CubeSave(string Map, int Turn, Pile[] Offers, bool GateUsed, int Wagers, Pile[] Haul, bool Ended, int Times = 0)
{
    internal string Write()
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            void Piles(string name, Pile[] piles)
            {
                json.WriteStartArray(name);
                foreach (Pile p in piles) { json.WriteStartObject(); json.WriteString("key", p.Key); json.WriteNumber("count", p.Count); json.WriteEndObject(); }
                json.WriteEndArray();
            }
            json.WriteStartObject();
            json.WriteString("map", Map); json.WriteNumber("turn", Turn); json.WriteBoolean("gateUsed", GateUsed); json.WriteNumber("wagers", Wagers); json.WriteBoolean("ended", Ended); json.WriteNumber("times", Times);
            Piles("offers", Offers); Piles("haul", Haul);
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>What Write made, or null for anything else.</summary>
    internal static CubeSave? Read(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        try
        {
            using var file = JsonDocument.Parse(text);
            JsonElement r = file.RootElement;
            static Pile[] Piles(JsonElement list) => [.. list.EnumerateArray().Select(p => new Pile(p.GetProperty("key").GetString()!, p.GetProperty("count").GetInt32()))];
            var save = new CubeSave(r.GetProperty("map").GetString()!, r.GetProperty("turn").GetInt32(), Piles(r.GetProperty("offers")), r.GetProperty("gateUsed").GetBoolean(),
                r.GetProperty("wagers").GetInt32(), Piles(r.GetProperty("haul")), r.GetProperty("ended").GetBoolean(), r.TryGetProperty("times", out JsonElement times) ? times.GetInt32() : 0);
            bool sound = save is { Map: not null, Turn: >= 0, Wagers: >= 0 and <= CubeGame.MostWagers, Times: >= 0 and <= CubeGame.MostTimes, Offers.Length: CubeGame.Places } && save.Offers.Concat(save.Haul).All(p => p is { Key: not null, Count: > 0 });
            return sound ? save : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { return null; }
    }
}

/// <summary>What a step did: the place the light stopped on, the rare offerings and which of them it was, how a wager went, whether it was the Red Skull,
/// and what the Hollow Omen gave.</summary>
internal sealed record CubeStep(CubeSave Save, int Hit = -1, Pile[]? Rare = null, int RareHit = -1, bool? Won = null, bool Doomed = false, Pile[]? Gifts = null);

/// <summary>The rules of the Reliquary. Nothing here knows the game: the caller takes the shards, saves and hands out.</summary>
internal static class CubeGame
{
    internal const string Gate = "gate", Skull = "skull", Omen = "omen";
    /// <summary>These are no rewards.</summary>
    internal static bool Sign(string? key) => key is Gate or Skull or Omen;
    internal const int MostWagers = 2, MostTimes = 3, Places = 8;

    /// <summary>The Reliquary of this map: as it was left, or a new one. What was not claimed in the last map is gone.</summary>
    internal static CubeSave Open(CubeSave? before, string map, RewardTable t, Random rng, Action<string> log)
    {
        if (before?.Map == map) return Known(before, t, rng, log);
        var offers = new Pile[Places];
        offers[rng.Next(Places)] = new(Gate, 1);
        for (int i = 0; i < Places; i++) if (offers[i].Key is null) offers[i] = Offer(offers, i, t, rng);
        return new(map, before is null ? 0 : before.Turn + 1, offers, false, 0, [], false);
    }

    /// <summary>A saved Reliquary without rewards that are no longer known, for instance after an update of the mod.</summary>
    static CubeSave Known(CubeSave s, RewardTable t, Random rng, Action<string> log)
    {
        bool Lost(Pile p) => !Sign(p.Key) && t.Find(p.Key) is null;
        foreach (Pile p in s.Haul.Where(Lost)) log($"Hollow Reliquary: the saved reward {p.Key} is no longer known and is left out.");
        Pile[] offers = [.. s.Offers];
        for (int i = 0; i < Places; i++) if (Lost(offers[i])) offers[i] = Offer(offers, i, t, rng);
        return s with { Offers = offers, Haul = [.. s.Haul.Where(p => !Lost(p))] };
    }

    /// <summary>A new tile for a place: unlike all the others and unlike what was there; seldom the Red Skull or the Hollow Omen, but never a second one.</summary>
    static Pile Offer(Pile[] offers, int place, RewardTable t, Random rng)
    {
        if (rng.NextDouble() < t.Skull && offers.All(o => o.Key != Skull)) return new(Skull, 1);
        if (rng.NextDouble() < t.Omen && offers.All(o => o.Key != Omen)) return new(Omen, 1);
        return Pick(t, rng, offers.Where(o => o.Key is not null).Select(o => o.Key), rare: false);
    }

    static Pile Pick(RewardTable t, Random rng, IEnumerable<string> not, bool rare)
    {
        var (reward, count) = t.Pick(rng, not.ToHashSet(), rare);
        return new(reward.Key, count);
    }

    /// <summary>One draw, or null if it is refused: not the turn the player saw, or over.</summary>
    internal static CubeStep? Draw(CubeSave s, int turn, RewardTable t, Random rng)
    {
        if (s.Ended || s.Turn != turn) return null;
        int hit = rng.Next(Places);
        Pile won = s.Offers[hit];
        if (won.Key == Skull) return new(Over(s), hit, Doomed: true);

        if (won.Key == Omen)
        {
            var gifts = new Pile[rng.Next(2, 4)];
            for (int i = 0; i < gifts.Length; i++) gifts[i] = Pick(t, rng, s.Offers.Concat(gifts.Take(i)).Select(o => o.Key), rare: false);
            Pile[] after = [.. s.Offers];
            after[hit] = Pick(t, rng, s.Offers.Concat(gifts).Select(o => o.Key), rare: false); // so that the omen is not there again at once
            return new(s with { Turn = s.Turn + 1, Offers = after, Haul = [.. s.Haul, .. gifts] }, hit, Gifts: gifts);
        }

        Pile[]? rare = null;
        int rareHit = -1;
        if (won.Key == Gate)
        {
            rare = new Pile[Places];
            for (int i = 0; i < Places; i++) rare[i] = Pick(t, rng, rare.Take(i).Select(r => r.Key), rare: true);
            won = rare[rareHit = rng.Next(Places)];
        }
        Pile[] offers = [.. s.Offers];
        offers[hit] = Offer(offers, hit, t, rng);
        return new(s with { Turn = s.Turn + 1, Offers = offers, GateUsed = s.GateUsed || rare is not null, Haul = [.. s.Haul, won] }, hit, rare, rareHit);
    }

    /// <summary>All that was drawn, double or nothing. Null if it is refused.</summary>
    internal static CubeStep? Wager(CubeSave s, int turn, Random rng)
    {
        if (s.Ended || s.Turn != turn || s.Wagers >= MostWagers || s.Haul.Length == 0) return null;
        if (rng.Next(2) == 0) return new(Over(s), Won: false);
        return new(s with { Turn = s.Turn + 1, Wagers = s.Wagers + 1, Haul = [.. s.Haul.Select(p => p with { Count = p.Count * 2 })] }, Won: true);
    }

    /// <summary>The Reliquary after its rewards were claimed. Null if it is refused.</summary>
    internal static CubeSave? End(CubeSave s, int turn) => s.Ended || s.Turn != turn || s.Haul.Length == 0 ? null : Over(s);

    static CubeSave Over(CubeSave s) => s with { Turn = s.Turn + 1, Haul = [], Ended = true };
}
