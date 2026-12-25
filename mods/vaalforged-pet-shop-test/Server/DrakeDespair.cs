using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// The Level 21 Despair a level 6 Withering Drake grants. LocalExile lets a mod list a skill (GameEvents.GrantedSkills) but casts only the
/// skills of gems, items and passives, so the use is served here: the same cost, cast time, area and curse, without supports.
/// </summary>
internal sealed class DrakeDespair(Func<Player, DrakePower?> powerOf, Func<Player, string> keyOf, Action<string> log)
{
    const string Effect = "Despair";
    const int Level = 21, ManaCost = 34; // GrantedEffectsPerLevel of Despair at level 21
    const int FirstFreeSlot = 3;         // the mouse buttons come before it

    sealed class Casting { public double Until; }

    /// <summary>Above the ids of gem skills, and far from those the Survivors mod takes (0x0300 on).</summary>
    public ushort Id { get; } = Program.Skills.SkillIds().First(id => id >= 0x0E00);

    readonly ConcurrentDictionary<string, byte> _slots = new(); // where the player has put it
    readonly ConditionalWeakTable<Player, Casting> _casting = new();

    bool Has(Player player) => powerOf(player) is { Last: true };

    static Dictionary<uint, int> StatsOf(Player player)
    {
        SkillCatalog skills = Game.SkillsFor(player);
        var stats = skills.EffectStats(skills.EffectRow(Effect), Level).ToDictionary(s => s.Item1, s => s.Item2);
        stats[Stat.BaseManaCost] = stats[Stat.ManaCost] = ManaCost;
        return stats;
    }

    /// <summary>GameEvents.GrantedSkills.</summary>
    public IReadOnlyList<GrantedSkill> Skills(Player player) =>
        Has(player) && Game.SkillsFor(player).Find(Id, Effect, Level, [.. StatsOf(player).Select(s => (s.Key, s.Value))]) is { } skill ? [skill] : [];

    /// <summary>GameEvents.SkillBarBuilding: where the player put it, else the first free slot after the mouse buttons.</summary>
    public void OnBar(Player player, ushort[] ids)
    {
        if (!Has(player) || ids.Contains(Id)) return;
        int slot = _slots.TryGetValue(keyOf(player), out byte own) && own < ids.Length ? own : Array.IndexOf(ids, (ushort)0, FirstFreeSlot);
        if (slot >= 0) ids[slot] = Id;
    }

    /// <summary>LocalExile saves only skills it knows, so this one's slot is kept here until the server stops.</summary>
    public async Task<bool> OnBindAsync(Player player, byte[] message)
    {
        (byte slot, ushort skill) = InstanceProtocol.ReadBindSkill(message);
        string key = keyOf(player);
        if (skill != Id)
        {
            if (_slots.TryGetValue(key, out byte own) && own == slot) _slots.TryRemove(key, out _); // another skill takes its place
            return false;
        }
        if (slot < InstanceProtocol.SkillBarSlots) _slots[key] = slot;
        await Game.SendSkillBar(player);
        return true;
    }

    public Task<bool> OnUseAtLocation(Player player, byte[] message)
    {
        var use = InstanceProtocol.ReadUseSkillAtLocation(message);
        if (use.SkillId != Id) return Task.FromResult(false);
        Begin(player, (use.X, use.Y), use.Slot, use.Flags, null);
        return Task.FromResult(true);
    }

    public Task<bool> OnUseOnObject(Player player, byte[] message)
    {
        var use = InstanceTransfer.ReadUseSkillOnObject(message);
        if (use.SkillId != Id) return Task.FromResult(false);
        Begin(player, AimAt(player, use.TargetId), use.Sequence, use.Flags, use.TargetId);
        return Task.FromResult(true);
    }

    /// <summary>A client in lockstep asks for a skill on a monster: LocalExile's frames would take an unknown skill for a click on an object,
    /// so it is asked for again at the monster's place and comes back through <see cref="OnUseAtLocation"/>.</summary>
    public Task<bool> OnLockstepUseOnObject(Player player, byte[] message)
    {
        (uint target, ushort skill, ushort flags, _) = InstanceProtocol.ReadLockstepUseOnObject(message);
        if (skill != Id) return Task.FromResult(false);
        player.LockstepInteractionTarget = null;
        player.LockstepUse = null;
        player.LockstepHold.Clear();
        player.LockstepSkill.Press(AimAt(player, target), null, skill, flags, repeats: true);
        return Task.FromResult(true);
    }

    static (int X, int Y) AimAt(Player player, uint target)
    {
        double now = Game.AreaTime(player);
        return player.Area.Monsters.GetValueOrDefault(target)?.Walk.Position(now) ?? player.Walk.Position(now);
    }

    void Begin(Player player, (int X, int Y) aim, ushort sequence, ushort flags, uint? target) => _ = AreaFrames.Start(async () =>
    {
        try { await CastAsync(player, aim, sequence, flags, target); }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException) { } // the player left
        catch (Exception e) { log($"Despair: {e}"); }
    });

    internal async Task CastAsync(Player player, (int X, int Y) aim, ushort sequence, ushort flags, uint? target)
    {
        if (!Has(player) || player.Closed || player.LeavingArea) return;
        int row = Game.SkillsFor(player).EffectRow(Effect);
        int cost = Game.CharacterPlayerStats(player).GetValueOrDefault(Stat.NoManaCost) != 0 ? 0 : ManaCost;
        Casting casting = _casting.GetOrCreateValue(player);
        int action = 0;
        double seconds = 0;
        (int X, int Y) from = default;
        using (Game.ProjectileMutation(player))
        {
            double now = Game.ProjectileWorldTime(player);
            if (!Game.InTown(player) && player.PlayerLife > 0 && !player.Paused && !Game.PlayerActionBlocked(player, now, now)
                && now >= casting.Until - 0.05 && player.PlayerMana >= cost && Game.CastMs(player, row) is int wait)
            {
                Game.CancelMeleeRepeats(player, now);
                action = Interlocked.Increment(ref player.ActionCount);
                from = player.Walk.Position(now);
                if (player.Connection.LockstepClient) player.Walk.Cancel(now); else player.Walk.Order(from.X, from.Y, now);
                player.Walk.Face(from, aim);
                player.PlayerMana -= (uint)cost;
                seconds = wait / 1000d;
                casting.Until = now + seconds;
                if (player.Connection.LockstepClient) player.LockstepBusyUntil = casting.Until;
            }
        }
        await Game.SendPlayerMana(player, "0x01b1 player mana (Despair of the Withering Drake)"); // after a refusal too: the client took the cost off itself
        if (action == 0) return;
        await Game.EndGracePeriod(player, action: true);
        await Game.SendWorldRecords(player, player.Id, () =>
            [InstanceProtocol.ActionStarted(player.Id, from.X, from.Y, aim.X, aim.Y, Id, sequence, flags, targetObjectId: target), InstanceProtocol.ActionEnded(player.Id)],
            $"0x01ab Despair of the Withering Drake at ({aim.X}, {aim.Y})", still: () => Game.PlayerActionCurrent(player, action));
        await Game.AreaDelay(player, seconds);
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || !Game.PlayerActionCurrent(player, action)) return;
        using (Game.ProjectileMutation(player)) Curse(player, aim, row);
        await Game.EnemyDebuffsTick(player, Game.AreaTime(player));
    }

    void Curse(Player player, (int X, int Y) aim, int row)
    {
        var gem = new Game.SupportedGem(row, Level, 0, [], StatsOf(player), Granted: true);
        double now = Game.AreaTime(player);
        long radius = Game.CurseRadius(player, Id, false, gem);
        foreach (SpawnedMonster monster in player.Area.Monsters.Values)
        {
            if (monster.Dead || monster.Life == 0 || !monster.Hostile) continue;
            (int x, int y) = monster.Walk.Position(now);
            long dx = x - aim.X, dy = y - aim.Y;
            if (dx * dx + dy * dy <= radius * radius) Game.ApplyCurseLocked(player, monster, Id, now, aura: false, captured: gem);
        }
    }
}
