using System.Collections.Concurrent;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>Answers the window of the upgrades. Whether a tree may be is UpgradeBook's to say; here only who speaks with a Reliquary is heard.</summary>
internal sealed class UpgradeDesk(Func<Player, string> keyOf, Func<Player, bool> here, Func<Player, string?> barred, Func<Player, UpgradesState, Task> tell, Func<Player, Task> shut, Action<string> log)
{
    readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new();

    static UpgradesState State(Player player, int happened, string refused = "")
    {
        UpgradeSave save = UpgradeBook.Of(player);
        return new(happened, save.Total, save.Reborn, [.. UpgradeBook.Taken(player).Order().Select(i => Upgrades.All[i].Id)], refused, save.Gathered, UpgradeBook.Stones(player));
    }

    /// <summary>Answers an <see cref="UpgradesAsk"/>, an <see cref="UpgradesTake"/> or an <see cref="UpgradesRebirth"/>, one at a time for a character.
    /// No error leaves: it would close the connection.</summary>
    internal async Task AnswerAsync(Player player, object wish)
    {
        SemaphoreSlim gate = _gates.GetOrAdd(keyOf(player), _ => new(1, 1));
        await gate.WaitAsync();
        try
        {
            if (!here(player)) return;
            if (barred(player) is not { } refused) { await shut(player); return; }
            if (wish is UpgradesAsk) { await tell(player, State(player, 0)); return; }
            int happened = wish is UpgradesTake ? 1 : 2;
            try
            {
                if (refused.Length == 0)
                    switch (wish)
                    {
                        case UpgradesTake take: refused = UpgradeBook.Take(player, take.Taken.Select(Upgrades.Find)); break;
                        case UpgradesRebirth again when again.Reborn != UpgradeBook.Of(player).Reborn: happened = 0; break; // sent twice
                        case UpgradesRebirth: refused = UpgradeBook.Rebirth(player); break;
                    }
            }
            catch (Exception ex)
            {
                log($"Upgrades: {ex}");
                refused = "That did not work. Nothing was changed.";
            }
            if (refused.Length == 0 && happened == 2) log($"Upgrades: {keyOf(player).Split('|')[^1]} was reborn, the {UpgradeBook.Of(player).Reborn}. time.");
            await tell(player, State(player, refused.Length > 0 ? 0 : happened, refused));
        }
        catch (Exception ex) { log($"Upgrades: {ex}"); }
        finally { gate.Release(); }
    }
}
