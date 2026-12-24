namespace Vaalytics.Mods.PetShopTest;

/// <summary>What the client half tells the server half: the pet of every slot, three drop slots and then three battle slots, as an index into the window's list (-1: empty).</summary>
public sealed record PetsWorn(int[] Slots);

/// <summary>The pets that walk beside the character in this test, with the game's own small models of the same pets.</summary>
public static class Companions
{
    public const string Channel = "vaalforged-pet-shop-test";
    public const int Slots = 6;

    /// <summary>The object type of a pet of the window's list; null: this test has no walking model for it yet.</summary>
    public static string? TypeOf(int pet) => pet switch
    {
        0 => "Metadata/Pet/GraspingHands/BreachSpawner",       // Breach Core
        2 => "Metadata/Pet/BabyVaalOversoul/BabyVaalOversoul", // Baby Vaal Oversoul
        3 => "Metadata/Pet/VoidLarge/VoidLarge",               // Madness Propagator
        12 => "Metadata/Pet/Dragon/TwilightNightfallDragon", // Withering Drake, a battle pet
        _ => null,
    };
}
