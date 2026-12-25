using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// What the Thornbound Bride does while it is worn in a drop slot: more items, Scarabs and Hollow Shards, and a chance that the rewards
/// of a Hollow Reliquary are doubled or tripled. The numbers are those of the window's texts.
/// </summary>
internal static class BrideEffects
{
    internal const double Shards = 1.20, Scarabs = 1.20;

    /// <summary>The level of the Bride in the drop slots, 0 when it is not worn there.</summary>
    internal static int LevelOf(PetsWorn worn)
    {
        int slot = Array.IndexOf(worn.Slots, Companions.ThornboundBride, 0, Companions.DropSlots);
        return slot < 0 ? 0 : worn.Levels[slot];
    }

    /// <summary>How many items a monster drops, as a factor.</summary>
    internal static double Quantity(int level) => level switch { <= 0 => 1, 1 => 1.15, < 4 => 1.18, _ => 1.21 };

    /// <summary>GameEvents.Drops.</summary>
    internal static void OnDrops(DropRoll roll, int level)
    {
        if (level <= 0) return;
        roll.Quantity *= Quantity(level);
        roll.Weights.Scarabs *= Scarabs;
    }

    /// <summary>The shards of one monster. What is left of a whole shard is the chance of one more.</summary>
    internal static int MoreShards(int gain, int level, Random rng)
    {
        if (level <= 0 || gain <= 0) return gain;
        double more = gain * Shards;
        int whole = (int)Math.Floor(more + 1e-9);
        return whole + (rng.NextDouble() < more - whole ? 1 : 0);
    }

    /// <summary>By what the rewards of a Reliquary are multiplied: 1, 2 or 3. The first chance doubles, from level 3 on it triples; from there on there
    /// is a second one when it fails, which doubles, and triples from level 5.</summary>
    internal static int Rewards(int level, Random rng)
    {
        if (level <= 0) return 1;
        if (rng.Next(100) < (level >= 6 ? 30 : 22)) return level >= 3 ? 3 : 2;
        return level >= 3 && rng.Next(100) < 22 ? level >= 5 ? 3 : 2 : 1;
    }
}
