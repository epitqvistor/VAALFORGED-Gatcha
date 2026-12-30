using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>The bonuses of the Thornbound Bride: the numbers of each level, and that they reach drops, shards and the claimed rewards.</summary>
public static class BrideTest
{
    static string Worn(int slot, int level, int pet = 15)
    {
        int[] slots = [-1, -1, -1, -1, -1, -1], levels = [1, 1, 1, 1, 1, 1];
        slots[slot] = pet; levels[slot] = level;
        return $$"""{"Slots":[{{string.Join(',', slots)}}],"Levels":[{{string.Join(',', levels)}}],"Points":[0,0,0,0,0,0]}""";
    }

    public static async Task Run(Player player, PetShopTestMod mod, Func<string, Task> send, Action<bool, string> check)
    {
        // The rules alone.
        const int Many = 200000;
        var rng = new Random(7);
        foreach (var (level, two, three) in new[] { (0, 0.0, 0.0), (1, .22, 0.0), (2, .22, 0.0), (3, .78 * .22, .22), (4, .78 * .22, .22), (5, 0.0, .22 + .78 * .22), (6, 0, .30 + .70 * .22) })
        {
            int[] n = new int[4];
            for (int i = 0; i < Many; i++) n[BrideEffects.Rewards(level, rng)]++;
            check(Math.Abs(n[2] / (double)Many - two) < .006 && Math.Abs(n[3] / (double)Many - three) < .006, $"level {level}: doubled {n[2] / (double)Many:0.000}, tripled {n[3] / (double)Many:0.000}");
        }
        check(Enumerable.Range(1, 6).Select(BrideEffects.Quantity).SequenceEqual([1.15, 1.18, 1.18, 1.21, 1.21, 1.21]), "items: 15%, 18% from level 2, 21% from level 4");
        double shards = Enumerable.Range(0, Many).Average(_ => BrideEffects.MoreShards(1, 1, rng)); check(Math.Abs(shards - 1.2) < .006, $"one shard becomes {shards:0.000} on average");
        check(BrideEffects.MoreShards(5, 1, rng) == 6 && BrideEffects.MoreShards(0, 6, rng) == 0 && BrideEffects.MoreShards(3, 0, rng) == 3, "five shards are six, none stay none, and without her nothing changes");

        // Worn, through the game's own hooks.
        var monster = new MonsterInfo("x", "x", 83, MonsterRarity.Normal, 100, 100);
        (double Items, double Scarabs) Drops() { var roll = GameEvents.RunDrops(player, monster); return (Math.Round(roll?.Quantity ?? 1, 4), Math.Round(roll?.Weights.Scarabs ?? 1, 4)); }
        await send(Worn(0, 1, pet: 2)); check(Drops() == (1, 1), "another pet: drops as they were");
        await send(Worn(1, 1)); check(Drops() == (1.15, 1.2), "worn at level 1: more items and Scarabs");
        await send(Worn(2, 4)); check(Drops() == (1.21, 1.2), "at level 4: 21% more items");
        await send(Worn(3, 6)); check(Drops() == (1, 1), "a battle slot gives nothing");
        lock (player.Pets) check(player.Pets.Count == 0, "she has no model in the world");

        var reliquary = (Reliquary)typeof(PetShopTestMod).GetField("_reliquary", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(mod)!;
        await send(Worn(0, 5)); check(reliquary.BrideOf(player) == 5 && reliquary.Desk.BrideOf(player) == 5, "the Reliquary knows of her");
        await send(Worn(0, 1, pet: -1)); check(reliquary.BrideOf(player) == 0 && Drops() == (1, 1), "taken off: nothing is left of her");
    }
}
