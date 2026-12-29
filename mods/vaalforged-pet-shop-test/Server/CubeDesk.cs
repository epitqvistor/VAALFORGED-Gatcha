using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// Answers what the client half wishes of the Reliquary. The rules are CubeGame's; here the shards are taken, each step is saved with
/// the character before anyone is told of it, and the rewards are handed out. Nothing the client says is believed but which button it pressed.
/// </summary>
internal sealed class CubeDesk(Func<Player, RewardTable> tableOf, Func<Player, UpgradeRules> rulesOf, Func<Player, (string Map, (int X, int Y) At, uint Id)?> cubeOf, Func<Player, string> keyOf,
    Func<Player, bool> here, Func<Player, CubeState, Task> tell, Func<Player, Task> shut, Func<Player, Task> count, Action<string> log)
{
    const string SaveKey = "vaalforged-pet-shop-test.hollow-cube", BeforeKey = "vaalforged-pet-shop-test.hollow-cubes-before";
    /// <summary>How far from the Reliquary its window still works, in cells, and how many of the newest rewards the client is told of.</summary>
    const int Reach = 60, Shown = 40;

    readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new();
    /// <summary>The level of a player's Thornbound Bride, which may multiply the rewards, and how that is rolled: once, when a Reliquary is first opened.</summary>
    internal Func<Player, int> BrideOf = _ => 0;
    internal Func<int, int> Multiply = level => BrideEffects.Rewards(level, Random.Shared);
    /// <summary>Claimed rewards that lie on the ground and are not shown yet: they fall when the window of their player is gone.</summary>
    readonly ConcurrentDictionary<string, Fall> _falls = new();

    sealed record Fall(Player Player, InstanceState Where, List<(uint Id, WorldItemObject Item, string Log)> Drops, string Word, CancellationTokenSource Stop);

    /// <summary>So long after a claim the rewards fall without a word from the window. Its end takes about five seconds.</summary>
    internal TimeSpan Late { get; set; } = TimeSpan.FromSeconds(12);

    static ISavedData Data(Player player) => Program.WorldOf(Program.PlayerOf(player)).CharacterData;

    internal static string? SaveOf(Player player) => Data(player).Get(SaveKey);

    static void Save(Player player, CubeSave save)
    {
        if (!Data(player).Change(SaveKey, _ => save.Write())) throw new InvalidOperationException("the character's data was not saved");
    }

    /// <summary>The Reliquaries of the maps before, one in each line, the latest first. What was not claimed in them is gone, but no draw and no wager comes back.</summary>
    static IEnumerable<CubeSave> Before(string? text) => (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(CubeSave.Read).OfType<CubeSave>();

    /// <summary>The Reliquary of this map as the character left it, or null.</summary>
    static CubeSave? Left(Player player, string map) => CubeSave.Read(SaveOf(player)) is { } last && last.Map == map ? last : Before(Data(player).Get(BeforeKey)).FirstOrDefault(s => s.Map == map);

    /// <summary>Saves the Reliquary of another map than the last one, which is kept among those before.</summary>
    static void Turn(Player player, CubeSave last, CubeSave save) => Saves.Atomically(() =>
    {
        if (!Data(player).Change(BeforeKey, text => string.Join('\n', Before(text).Where(s => s.Map != last.Map && s.Map != save.Map).Prepend(last with { Haul = [] }).Take(UpgradeBook.MostMaps).Select(s => s.Write()))))
            throw new InvalidOperationException("the character's data was not saved");
        Save(player, save);
    });

    /// <summary>How many draws the character has made in this map.</summary>
    internal static int Drawn(Player player, string map) => Left(player, map)?.Drawn ?? 0;

    /// <summary>Whether the character is done with the Reliquary of this map.</summary>
    internal static bool Ended(Player player, string map) => Left(player, map) is { Ended: true };

    /// <summary>The player used the Reliquary: its window opens as it was left, or as a new one. False when it is empty.</summary>
    internal async Task<bool> OpenAsync(Player player)
    {
        bool open = false;
        await AloneAsync(player, async () =>
        {
            if (cubeOf(player) is not { } cube) return;
            CubeSave? last = CubeSave.Read(SaveOf(player)), before = last;
            if (last is not null && last.Map != cube.Map && Left(player, cube.Map) is { } left) before = left with { Turn = Math.Max(left.Turn, last.Turn) + 1 };
            CubeSave save = CubeGame.Open(before, cube.Map, tableOf(player), Random.Shared, log, rulesOf(player));
            if (save.Ended)
            {
                if (before?.Map == save.Map) return;
                Saves.Atomically(() => { Keep(save); Reliquary.Pay(player, Reliquary.ShardsOf(player)); }); // Empty Promise: it was empty from the start, takes the shards, and stays so
                await count(player);
                return;
            }
            if (save.Times == 0) save = save with { Times = Math.Clamp(Multiply(BrideOf(player)), 1, CubeGame.MostTimes) };
            if (save != last) Keep(save);
            open = true;
            await tell(player, State(player, save, 1));

            void Keep(CubeSave now) { if (last is null || last.Map == now.Map) Save(player, now); else Turn(player, last, now); }
        });
        return open;
    }

    /// <summary>Answers a <see cref="CubeAsk"/> or a <see cref="CubeWish"/>.</summary>
    internal Task AnswerAsync(Player player, object wish) => AloneAsync(player, async () =>
    {
        if (wish is CubeWish { Kind: 4 }) { await FallAsync(keyOf(player)); return; }
        if (cubeOf(player) is not { } cube || CubeSave.Read(SaveOf(player)) is not { } save || save.Map != cube.Map) { await shut(player); return; }
        if (wish is not CubeWish { Turn: var turn, Kind: var kind } || save.Turn != turn) { await tell(player, State(player, save, 0)); return; }
        string refused = Refusal(player, cube.At, save, kind);
        CubeState? answer = null;
        if (refused.Length == 0)
            try { answer = kind switch { 1 => Draw(player, save), 2 => Wager(player, save), 3 => await ClaimAsync(player, save, cube.At), _ => null }; }
            catch (Exception ex)
            {
                log($"Hollow Reliquary: {ex}");
                refused = "That did not work. Nothing was taken.";
            }
        await tell(player, answer ?? State(player, CubeSave.Read(SaveOf(player)) ?? save, 0, refused: refused));
        if (answer is not null) await count(player);
    });

    string Refusal(Player player, (int X, int Y) at, CubeSave save, int kind)
    {
        if (save.Ended) return "The Reliquary is empty.";
        if (player.PlayerLife == 0) return "The dead cannot use it.";
        var (x, y) = player.Walk.Position(Game.AreaTime(player));
        if (Math.Pow(x - at.X, 2) + Math.Pow(y - at.Y, 2) > Reach * Reach) return "The Reliquary is too far away.";
        return kind == 1 && Reliquary.ShardsOf(player) < CostOf(player, save) ? "Not enough Hollow Shards." : "";
    }

    int CostOf(Player player, CubeSave save) => CubeGame.CostOf(save, rulesOf(player), UpgradeBook.Of(player).Draws);

    CubeState? Draw(Player player, CubeSave save)
    {
        UpgradeRules rules = rulesOf(player);
        if (CubeGame.Draw(save, save.Turn, tableOf(player), Random.Shared, rules) is not { } step) return null;
        int cost = rules.FreeDraw > 0 && Random.Shared.NextDouble() < rules.FreeDraw ? 0 : CostOf(player, save);
        Saves.Atomically(() =>
        {
            if (!Reliquary.Pay(player, cost)) throw new InvalidOperationException("the shards were gone");
            UpgradeBook.Change(player, s => s with { Draws = s.Draws == int.MaxValue ? 0 : s.Draws + 1 });
            Save(player, step.Save);
        });
        return State(player, step.Save, step.Doomed ? 6 : 2, step);
    }

    CubeState? Wager(Player player, CubeSave save)
    {
        if (CubeGame.Wager(save, save.Turn, Random.Shared, rulesOf(player)) is not { } step) return null;
        Save(player, step.Save);
        return State(player, step.Save, step.Won == true ? 3 : 4);
    }

    async Task<CubeState?> ClaimAsync(Player player, CubeSave save, (int X, int Y) at)
    {
        if (CubeGame.End(save, save.Turn) is not { } ended) return null;
        RewardTable table = tableOf(player);
        byte level = (byte)Math.Clamp((int)ServerLevels.AreaLevel(player.Layout.Id), 1, 100);
        int times = Math.Max(1, save.Times);
        List<Item> items = [];
        foreach (Pile pile in save.Haul)
            try { if (table.Find(pile.Key) is { } reward) items.AddRange(RewardItems.Make(player, reward, pile.Count * times, level, Random.Shared)); }
            catch (InvalidOperationException ex) { log($"Hollow Reliquary: {ex.Message}"); }
        if (items.Count == 0) throw new InvalidOperationException("none of the rewards could be made");
        Save(player, ended); // first, so that nothing can be claimed twice
        await FallAsync(keyOf(player)); // those of a Reliquary before, if they still wait
        var drops = RewardItems.Lay(player, at, items, Random.Shared);
        _ = FallLateAsync(keyOf(player), _falls[keyOf(player)] = new(player, player.Instance, drops, times switch { 3 => "The Thornbound Bride triples your rewards.", 2 => "The Thornbound Bride doubles your rewards.", _ => "" }, new()));
        log($"Hollow Reliquary: {keyOf(player).Split('|')[^1]} claimed {save.Haul.Length} rewards{(times > 1 ? $" x{times} (Thornbound Bride)" : "")}, {drops.Count} items on the ground: {string.Join(", ", save.Haul.Select(p => $"{p.Count} {table.Find(p.Key)?.Name}"))}.");
        return State(player, ended, 5);
    }

    /// <summary>Shows the rewards that wait. Who has left the map meanwhile sees them there on coming back.</summary>
    async Task FallAsync(string key, Fall? only = null)
    {
        if (!(only is null ? _falls.TryRemove(key, out Fall? fall) : _falls.TryRemove(new(key, fall = only)))) return;
        fall!.Stop.Cancel();
        if (fall.Player.Closed || fall.Player.LeavingArea || !ReferenceEquals(fall.Player.Instance, fall.Where)) return;
        try
        {
            await RewardItems.ShowAsync(fall.Player, fall.Drops, log);
            if (fall.Word != "") await Program.PlayerOf(fall.Player).Tell(fall.Word);
        }
        catch (Exception ex) { log($"Hollow Reliquary: {fall.Drops.Count} rewards lie on the ground, but were not shown: {ex}"); }
    }

    async Task FallLateAsync(string key, Fall fall)
    {
        try { await Task.Delay(Late, fall.Stop.Token); }
        catch (OperationCanceledException) { return; }
        await FallAsync(key, fall);
    }

    /// <summary>The mod is unloaded: nothing may wait any longer.</summary>
    internal void FallAll() { foreach (string key in _falls.Keys) _ = FallAsync(key); }

    CubeState State(Player player, CubeSave save, int happened, CubeStep? step = null, string refused = "")
    {
        RewardTable table = tableOf(player);
        CubeTile[] Tiles(IEnumerable<Pile> piles, bool rare = false) => [.. piles.Select(p => Tile(table, p, rare))];
        return new(save.Turn, happened, Reliquary.ShardsOf(player), CostOf(player, save), save.Wagers, Tiles(save.Offers), Tiles(save.Haul.TakeLast(Shown)), save.Haul.Length,
            step?.Hit ?? -1, Tiles(step?.Rare ?? [], rare: true), step?.RareHit ?? -1, refused, Math.Max(1, save.Times), Tiles(step?.Gifts ?? []), rulesOf(player).Wagers);
    }

    static CubeTile Tile(RewardTable table, Pile pile, bool rare) => pile.Key switch
    {
        CubeGame.Gate => new("The Reliquary Wakes", "Tears the veil open: one draw from eight rare offerings", "x", "", 1, 3, 0, false),
        CubeGame.Skull => new("The Red Skull", "Takes everything and ends the Reliquary", "s", "", 1, 3, 0, false),
        CubeGame.Omen => new("The Hollow Omen", "Grants two or three rewards at once", "o", "", 1, 3, 0, false),
        _ => (rare ? table.FindRare(pile.Key) : table.Find(pile.Key)) is { } r ? new(r.Name, r.Kind, r.Look.ToString(), r.Art, pile.Count, r.Tier, r.Chance, rare) : new(pile.Key, "", "c", "", pile.Count, 3, 0, rare),
    };

    /// <summary>For /hollow skull and /hollow omen: the sign in place of one of the offers. False without an open Reliquary, or when it is there already.</summary>
    internal async Task<bool> SignAsync(Player player, string sign)
    {
        bool done = false;
        await AloneAsync(player, async () =>
        {
            if (cubeOf(player) is not { } cube || CubeSave.Read(SaveOf(player)) is not { Ended: false } save || save.Map != cube.Map || save.Offers.Any(o => o.Key == sign)) return;
            Pile[] offers = [.. save.Offers];
            offers[Array.FindIndex(offers, o => !CubeGame.Sign(o.Key))] = new(sign, 1);
            save = save with { Turn = save.Turn + 1, Offers = offers };
            Save(player, save);
            done = true;
            await tell(player, State(player, save, 0));
        });
        return done;
    }

    /// <summary>For /hollow times: by what the rewards of the open Reliquary are multiplied. False without one.</summary>
    internal async Task<bool> TimesAsync(Player player, int times)
    {
        bool done = false;
        await AloneAsync(player, async () =>
        {
            if (cubeOf(player) is not { } cube || CubeSave.Read(SaveOf(player)) is not { Ended: false } save || save.Map != cube.Map) return;
            Save(player, save with { Times = times });
            done = true;
            await shut(player);
        });
        return done;
    }

    /// <summary>One thing at a time for a character, however many messages come. No error leaves: it would close the connection.</summary>
    async Task AloneAsync(Player player, Func<Task> work)
    {
        SemaphoreSlim gate = _gates.GetOrAdd(keyOf(player), _ => new(1, 1));
        await gate.WaitAsync();
        try { if (here(player)) await work(); }
        catch (Exception ex) { log($"Hollow Reliquary: {ex}"); }
        finally { gate.Release(); }
    }
}
