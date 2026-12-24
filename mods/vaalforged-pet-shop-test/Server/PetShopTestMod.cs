using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.PetShopTest;

/// <summary>
/// Server half of the Pet Shop test: the pets equipped in the My Pets window walk beside the character. They are the game's
/// cosmetic pets, put into <see cref="Player.Pets"/>, so LocalExile's Cosmetics module walks them as it does a worn pet.
/// The choice is kept until the server stops; nothing is saved and no pet gives a bonus.
/// </summary>
public sealed class PetShopTestMod : IMod, IDisposable
{
    /// <summary>Cells beside the player, as the Cosmetics module's PetDistance, and the side of each slot: two pets flank the
    /// player as the two worn ones do, the others stand further out so that none stands in another. The last three are the battle slots.</summary>
    const int Distance = 6;
    static readonly int[] Sides = [1, -1, 2, -2, 3, -3];

    sealed class Company
    {
        internal readonly SemaphoreSlim Gate = new(1, 1);
        internal readonly Dictionary<int, (int Pet, uint Id)> BySlot = [];
    }

    readonly List<IDisposable> _handles = [];
    readonly ConditionalWeakTable<Player, Company> _companies = new();
    readonly ConcurrentDictionary<string, int[]> _worn = new(); // by character, so that a new area does not wait for the client
    IModContext _mod = null!;
    volatile bool _closed;

    public void Load(IModContext mod)
    {
        _mod = mod;
        string owner = mod.Manifest.Id;
        var bridge = new PetBridge(OnWornAsync, mod.Log);
        _handles.Add(GameEvents.Packet(InstanceRulesets.ActionId).Add(owner, bridge.HandleAsync));
        _handles.Add(GameEvents.ClientReady.Add(owner, ApplyAsync));
        // A change of a worn cosmetic pet removes every pet of the player.
        _handles.Add(GameEvents.CosmeticChanged.Add(owner, change => change.Slot is 18 or 19 ? ApplyAsync(change.Player) : Task.CompletedTask));
        mod.Log($"[{owner}] loaded (window test; equipped pets walk beside the character).");
    }

    public void Dispose()
    {
        _closed = true;
        foreach (IDisposable handle in _handles) handle.Dispose();
        _handles.Clear();
        foreach ((Player player, Company company) in _companies)
            foreach ((_, uint id) in company.BySlot.Values.ToArray())
                if (Forget(player, id) && !player.Closed && !player.LeavingArea)
                    _ = Game.SendWorldRemoval(player, id, $"remove pet 0x{id:x} (mod unloaded)");
    }

    static string Key(Player player) => string.Join('|', player.Character.Account, player.Character.League, Program.CharacterName(player));

    static bool Forget(Player player, uint id) { lock (player.Pets) return player.Pets.Remove(id); }

    static bool Walks(Player player, uint id) { lock (player.Pets) return player.Pets.ContainsKey(id); }

    bool Here(Player player) => !_closed && !player.Closed && !player.LeavingArea && player.Connection.PlayerSent;

    Task OnWornAsync(Player player, int[] slots)
    {
        _worn[Key(player)] = slots;
        return ApplyAsync(player);
    }

    /// <summary>Makes the pets beside the player those of the chosen slots. An exception would close the connection, so none leaves here.</summary>
    async Task ApplyAsync(Player player)
    {
        Company company = _companies.GetValue(player, _ => new());
        await company.Gate.WaitAsync();
        try
        {
            if (!Here(player) || !_worn.TryGetValue(Key(player), out int[]? slots)) return;
            foreach ((int slot, (int pet, uint id)) in company.BySlot.ToArray())
            {
                bool walks = Walks(player, id);
                if (walks && slots[slot] == pet) continue;
                company.BySlot.Remove(slot);
                if (walks && Forget(player, id)) await Game.SendWorldRemoval(player, id, $"remove pet 0x{id:x}");
            }
            for (int slot = 0; slot < Companions.Slots; slot++)
                if (!company.BySlot.ContainsKey(slot) && Companions.TypeOf(slots[slot]) is { } type && Here(player)
                    && await SpawnAsync(player, type, Sides[slot]) is { } made)
                    company.BySlot[slot] = (slots[slot], made);
        }
        catch (Exception ex) { _mod.Log($"[{_mod.Manifest.Id}] pets: {ex}"); }
        finally { company.Gate.Release(); }
    }

    /// <summary>As the Cosmetics module's SpawnPets does it for a worn pet.</summary>
    async Task<uint?> SpawnAsync(Player player, string type, int side)
    {
        (string? found, ClientRow row) = ObjectTypes.All().FirstOrDefault(t => t.Type == type);
        if (found is null) { _mod.Log($"[{_mod.Manifest.Id}] {type}: not in this game version."); return null; }
        IReadOnlyList<string> components = ObjectTypes.Components(row);
        StateMachineData? states = ObjectTypes.StateMachine(row, ObjectTypes.SharedStates());
        if (!PetObject.CanSerialize(components, states is not null)) { _mod.Log($"[{_mod.Manifest.Id}] {type}: its components are not supported."); return null; }

        var at = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
        (int X, int Y) spot = (at.X + side * Distance, at.Y + Distance / 2);
        if (player.Layout.Walkable is { } walkable && !walkable(spot.X, spot.Y)) spot = (at.X, at.Y);
        uint id = player.TakeObjectId();
        var pet = new PetObject(spot.X, spot.Y, player.Id, components, states);
        if (!await Game.SendWorldCreate(player, id, InstanceEntities.CreateObject(id, InstanceEntities.ObjectTypeHash(type), pet.Blob()),
            $"create pet 0x{id:x} {type} at ({spot.X}, {spot.Y})")) return null;
        var walk = new WalkEstimator(spot.X, spot.Y, Math.Max(1, player.Walk.Speed), player.Layout.Walkable,
            player.Layout.GridW > 0 ? player.Layout.GridW : 4096, player.Layout.GridH > 0 ? player.Layout.GridH : 4096,
            blockers: static () => [], size: 1, limit: ClientPathfinder.SearchLimit.Expansions1000);
        lock (player.Pets) player.Pets[id] = new SpawnedPet(walk, side);
        if (!Here(player)) // left, or the mod was unloaded, while the pet was made
        {
            if (Forget(player, id)) await Game.SendWorldRemoval(player, id, $"remove pet 0x{id:x}");
            return null;
        }
        await Game.SendWorldRecord(player, id, InstanceProtocol.EnterWakeZone(id), $"pet 0x{id:x} enters wake zone");
        _mod.Log($"[{_mod.Manifest.Id}] {Program.CharacterName(player)}: {type} walks along (0x{id:x}).");
        return id;
    }
}
