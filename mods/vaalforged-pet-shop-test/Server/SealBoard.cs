using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using static Vaalytics.Mods.PetShopTest.SealItems;

namespace Vaalytics.Mods.PetShopTest;

/// <summary>
/// The Seals on the Pact Page. They lie in two inventories of the character that nothing else uses, so LocalExile saves them with the
/// character; the cell is the place on the page. The client half shows them and sends wishes; the command /seals does the same without a window.
/// </summary>
internal sealed class SealBoard(Func<Player, string> keyOf, Func<Player, string, Task> refresh, Func<Player, SealsState, Task> tell, Action<string> log)
{
    /// <summary>MapRelics2: 27 passives (place x 9 + passive), then the three Codicils. MapRelics3: the Codicils' slots (place x 5 + slot).</summary>
    const byte Page = 90, Slots = 91;
    const int Width = 6, Places = Companions.BattleSlots, Passives = SealsState.Passives, Codicils = SealsState.Codicils, SlotsEach = SealsState.SlotsEach;
    const int MostLesser = SealsState.MostLesser, MostGreater = SealsState.MostGreater;
    const string NotHere = "Seals change only in a town or in your hideout.";
    const string Usage = "/seals give | give mythic | give magic | give rare | list | put <pet 1-3> <passive 1-9 | codicil | slot 1-5> | take <the same> | destroy";

    sealed record Working(long Changes, PetsWorn? Worn, Dictionary<uint, int> Stats);

    readonly ConcurrentDictionary<string, PetsWorn> _worn = new();
    readonly ConditionalWeakTable<Player, Working> _working = new();
    readonly ConditionalWeakTable<PlayerInventories, SemaphoreSlim> _gates = new();

    internal IEnumerable<IDisposable> Hooks(string owner)
    {
        yield return GameEvents.PlayerStatSources.Add(owner, AddStats);
        yield return GameEvents.InventoryPlacementRefusal.Add(owner, p => IsOurs(p.Row) ? "only the Pact Page puts Seals there" : null);
        yield return GameEvents.RowHoldsItems.Add(owner, (_, row) => IsOurs(row));
        // The client keeps these inventories for Idols, so it is never told what lies in them.
        yield return GameEvents.InventoryItems.Add(owner, (_, row) => IsOurs(row) ? [] : null);
        yield return GameEvents.Command(owner, "seals", Usage, CommandAsync);
    }

    static bool IsOurs(byte row) => row is Page or Slots;

    static int CellOf(InventoryItem item) => item.Y * Width + item.X;

    static InventoryItem? At(PlayerInventories items, byte row, int cell) => items.Items(row).FirstOrDefault(i => CellOf(i) == cell);

    PetsWorn? WornBy(Player player) => _worn.GetValueOrDefault(keyOf(player));

    /// <summary>Tells the board which pets, levels and points the character has; true when that changes what its Seals give.</summary>
    internal bool SetWorn(Player player, PetsWorn worn)
    {
        var before = StatsOf(player);
        _worn[keyOf(player)] = worn;
        var now = StatsOf(player);
        return before.Count != now.Count || before.Except(now).Any();
    }

    /// <summary>Whether a Seal lies on this passive, which then gives nothing of its own.</summary>
    internal bool Covers(Player player, int place, int passive) => At(Game.ItemsOf(player), Page, place * Passives + passive) is not null;

    static bool Reaches(PetsWorn? worn, int place, int passive) =>
        worn is not null && worn.Slots[Companions.Slots - Places + place] >= 0 && worn.Points[Companions.Slots - Places + place] > passive;

    /// <summary>GameEvents.PlayerStatSources: runs in every build of the character's stats.</summary>
    internal Dictionary<uint, int> AddStats(Player player, Dictionary<uint, int> sources)
    {
        foreach ((uint stat, int value) in StatsOf(player)) sources[stat] = sources.GetValueOrDefault(stat) + value;
        return sources;
    }

    /// <summary>The Seals whose place the pets of the character reach.</summary>
    static List<Item> Reached(PlayerInventories items, PetsWorn? worn)
    {
        List<Item> working = [];
        foreach (var seal in items.Items(Page))
            if (CellOf(seal) is var cell && cell < Codicils && Reaches(worn, cell / Passives, cell % Passives)) working.Add(seal.Item);
        foreach (var seal in items.Items(Slots))
            if (CellOf(seal) / SlotsEach is var place && Reaches(worn, place, Passives) && At(items, Page, Codicils + place) is not null) working.Add(seal.Item);
        return working;
    }

    internal Dictionary<uint, int> StatsOf(Player player)
    {
        var items = Game.ItemsOf(player);
        long changes = items.Changes; // read first: a change while we count makes the next call count again
        var worn = WornBy(player);
        if (_working.TryGetValue(player, out var last) && last.Changes == changes && ReferenceEquals(last.Worn, worn)) return last.Stats;
        var mods = Game.ItemsFor(player).Mods;
        List<Item> working = Reached(items, worn);
        var stats = working.Count == 0 ? [] : Bonuses(working, mods);
        _working.AddOrUpdate(player, new(changes, worn, stats));
        return stats;
    }

    async Task CommandAsync(Player player, string[] args)
    {
        string Arg(int n) => args.Length > n ? args[n].ToLowerInvariant() : "";
        var gate = _gates.GetValue(Game.ItemsOf(player), _ => new(1, 1));
        await gate.WaitAsync();
        string answer;
        try
        {
            answer = Arg(0) switch
            {
                "list" => List(player),
                "" or "help" => Usage,
                _ when !CanChange(player) => NotHere,
                "give" => await GiveAsync(player, Arg(1)),
                "put" => Parse(Arg(1), Arg(2), Arg(3)) is { } target ? await PutAsync(player, target) : Usage,
                "take" => Parse(Arg(1), Arg(2), Arg(3)) is { } target ? await TakeAsync(player, target) : Usage,
                "destroy" => await DestroyAsync(player, Arg(1) == "confirm"),
                _ => Usage,
            };
        }
        finally { gate.Release(); }
        await player.Commands!.Reply(answer);
        await tell(player, StateOf(player, ""));
    }

    static bool CanChange(Player player) => AreaInstances.RecreatedOnEntry(player.Layout.Hash);

    /// <summary>Does what the window asks and answers with all the Seals as they are then. An exception would close the connection, so none leaves here.</summary>
    internal async Task AnswerAsync(Player player, object wish)
    {
        try
        {
            string refused = "";
            var gate = _gates.GetValue(Game.ItemsOf(player), _ => new(1, 1));
            await gate.WaitAsync();
            try
            {
                refused = wish switch
                {
                    SealPut or SealTake when !CanChange(player) => NotHere,
                    SealPut put => Of(put.Place) is { } target ? (await PlaceAsync(player, target, put.Id)).Refused : "There is no such place.",
                    SealTake take => Of(take.Place) is { } target ? (await RemoveAsync(player, target)).Refused : "There is no such place.",
                    _ => "",
                };
            }
            finally { gate.Release(); }
            await tell(player, StateOf(player, refused));
        }
        catch (Exception ex) { log($"{wish}: {ex}"); }
    }

    static Target? Of(int place) => place is < 0 or >= SealsState.Places ? null
        : place >= SealsState.OwnSlots ? new(Slots, place - SealsState.OwnSlots, (place - SealsState.OwnSlots) / SlotsEach)
        : new(Page, place, place >= Codicils ? place - Codicils : place / Passives);

    internal SealsState StateOf(Player player, string refused)
    {
        var items = Game.ItemsOf(player);
        var mods = Game.ItemsFor(player).Mods;
        List<SealItem> all = [.. items.Items(Page).Select(i => Shown(i, CellOf(i), mods)), .. items.Items(Slots).Select(i => Shown(i, SealsState.OwnSlots + CellOf(i), mods)),
            .. items.Items(PlayerInventories.MainInventory).Where(i => KindOf(i.Item) != Kind.None).OrderBy(i => i.X).ThenBy(i => i.Y).Select(i => Shown(i, -1, mods))];
        int[] greater = new int[Places], lesser = new int[Places];
        for (int place = 0; place < Places; place++)
            if (At(items, Page, Codicils + place) is { } codicil) (greater[place], lesser[place]) = SlotsOf(codicil.Item, mods);
        return new(CanChange(player), [.. all], greater, lesser, refused);
    }

    internal static SealItem Shown(InventoryItem item, int place, ModCatalog mods)
    {
        var (name, type) = Title(item.Item, mods);
        return new(item.Id, place, (int)KindOf(item.Item), (int)item.Item.Rarity, item.Item.Identified, item.Item.ItemLevel, name, type, Lines(item.Item, mods), HasCharges(item.Item) ? 1 : 0);
    }

    /// <summary>A place on the page: a passive (0 to 8), the Codicil Slot, or one of the Codicil's own slots.</summary>
    readonly record struct Target(byte Row, int Cell, int Place)
    {
        internal bool IsCodicil => Row == Page && Cell >= Codicils;
        internal string Name => Row == Slots ? $"pet {Place + 1}, slot {Cell % SlotsEach + 1} of its Codicil"
            : IsCodicil ? $"pet {Place + 1}, Codicil Slot" : $"pet {Place + 1}, passive {Cell % Passives + 1}";
    }

    static Target? Parse(string pet, string where, string slot)
    {
        if (!int.TryParse(pet, out int place) || place is < 1 or > Places) return null;
        place--;
        if (where == "codicil") return new(Page, Codicils + place, place);
        if (where == "slot") return int.TryParse(slot, out int s) && s is >= 1 and <= SlotsEach ? new(Slots, place * SlotsEach + s - 1, place) : null;
        return int.TryParse(where, out int passive) && passive is >= 1 and <= Passives ? new(Page, place * Passives + passive - 1, place) : null;
    }

    static string Named(Kind kind) => kind switch { Kind.Lesser => "a Lesser Seal", Kind.Greater => "a Greater Seal", _ => "a Codicil" };

    /// <summary>What goes there: every third passive is a notable one; a Codicil's Greater slots come first. None: there is no such slot.</summary>
    static Kind Wanted(PlayerInventories items, ModCatalog mods, Target target)
    {
        if (target.IsCodicil) return Kind.Codicil;
        if (target.Row == Page) return target.Cell % Passives % 3 == 2 ? Kind.Greater : Kind.Lesser;
        if (At(items, Page, Codicils + target.Place) is not { } codicil) return Kind.None;
        var (greater, lesser) = SlotsOf(codicil.Item, mods);
        int slot = target.Cell % SlotsEach;
        return slot < greater ? Kind.Greater : slot < greater + lesser ? Kind.Lesser : Kind.None;
    }

    static bool SlotsUsed(PlayerInventories items, int place) => items.Items(Slots).Any(i => CellOf(i) / SlotsEach == place);

    static string? OverLimit(PlayerInventories items, Item seal, Target target, InventoryItem? leaves)
    {
        var passives = items.Items(Page).Where(i => CellOf(i) < Codicils && i.Id != leaves?.Id).ToArray();
        var kind = KindOf(seal);
        if (target.Row == Page && Fits(kind, Kind.Lesser) && passives.Count(i => Fits(KindOf(i.Item), Kind.Lesser)) >= MostLesser) return $"At most {MostLesser} Lesser Seals fit on the passives.";
        if (target.Row == Page && Fits(kind, Kind.Greater) && passives.Count(i => Fits(KindOf(i.Item), Kind.Greater)) >= MostGreater) return $"At most {MostGreater} Greater Seals fit on the passives; Mythic and Lion Seals count, too.";
        var others = passives.Concat(items.Items(Slots).Where(i => i.Id != leaves?.Id)).ToArray();
        if (HasCharges(seal) && others.Any(i => HasCharges(i.Item))) return "Limited to: 1. A Seal with Maximum Charges is already on the page.";
        if (Alike(seal).Any(mod => others.Count(i => Alike(i.Item).Contains(mod)) >= MostAlike)) return $"At most {MostAlike} Seals with the same modifier fit on the page.";
        return (kind == Kind.Greater || IsMythic(kind)) && others.Count(i => KindOf(i.Item) == kind && NameOf(i.Item) == NameOf(seal)) >= SetOf(kind)
            ? IsMythic(kind) ? "At most 3 of the same Mythic Seal fit on the page." : "At most 2 of the same Twin Oath fit on the page." : null;
    }

    async Task<string> PutAsync(Player player, Target target)
    {
        var (placed, refused) = await PlaceAsync(player, target, null);
        return placed is null ? refused : $"Placed: {Describe(player, placed.Item)} ({target.Name}).";
    }

    /// <summary>Puts a Seal from the inventory on the page: the one with this number, which changes places with one that lies there, or without a number the first that fits.</summary>
    async Task<(InventoryItem? Placed, string Refused)> PlaceAsync(Player player, Target target, long? id)
    {
        var items = Game.ItemsOf(player);
        var mods = Game.ItemsFor(player).Mods;
        string answer = "";
        InventoryItem? moved = null, back = null;
        Saves.Atomically(() =>
        {
            var wanted = Wanted(items, mods, target);
            if (wanted == Kind.None) { answer = "There is no such slot: its Codicil does not add it."; return; }
            var there = At(items, target.Row, target.Cell);
            if (there is not null && id is null) { answer = "Something is there already. Take it out first."; return; }
            if (there is not null && target.IsCodicil && SlotsUsed(items, target.Place)) { answer = "Take the Seals out of its slots first."; return; }
            var fitting = items.Items(PlayerInventories.MainInventory).Where(i => Fits(KindOf(i.Item), wanted)).OrderBy(i => i.X).ThenBy(i => i.Y).ToArray();
            if (fitting.Length == 0) { answer = $"This place takes {Named(wanted)}, and there is none in your inventory."; return; }
            if (id is not null) fitting = [.. fitting.Where(i => i.Id == id)];
            if (fitting.Length == 0) { answer = "That Seal is no longer in your inventory."; return; }
            if (fitting.FirstOrDefault(i => i.Item.Identified) is not { } seal) { answer = "Identify it first."; return; }
            if (OverLimit(items, seal.Item, target, there) is { } refusal) { answer = refusal; return; }
            if (items.Remove(PlayerInventories.MainInventory, seal.Id) is not { } taken) { answer = "It could not be taken from your inventory."; return; }
            if (there is not null)
            {
                if (items.Remove(target.Row, there.Id) is not { } old) { items.Put(PlayerInventories.MainInventory, taken); answer = "The Seal there could not be taken out."; return; }
                back = items.Put(PlayerInventories.MainInventory, old with { X = taken.X, Y = taken.Y }); // both take one cell
            }
            moved = items.Put(target.Row, taken with { X = (byte)(target.Cell % Width), Y = (byte)(target.Cell / Width) });
        });
        if (moved is null) return (null, answer);
        await ChangedAsync(player, PlayerInventories.MainInventory, [moved.Id], back is null ? [] : [back]);
        await refresh(player, "a Seal was placed");
        return (moved, "");
    }

    async Task<string> TakeAsync(Player player, Target target)
    {
        var (taken, refused) = await RemoveAsync(player, target);
        return taken is null ? refused : $"Taken out: {Describe(player, taken.Item)}.";
    }

    async Task<(InventoryItem? Taken, string Refused)> RemoveAsync(Player player, Target target)
    {
        var items = Game.ItemsOf(player);
        string answer = "";
        InventoryItem? moved = null;
        Saves.Atomically(() =>
        {
            if (At(items, target.Row, target.Cell) is not { } seal) { answer = "Nothing is there."; return; }
            if (target.IsCodicil && SlotsUsed(items, target.Place)) { answer = "Take the Seals out of its slots first."; return; }
            if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, Game.ShapeOf) is not { } free) { answer = "Your inventory is full."; return; }
            if (items.Remove(target.Row, seal.Id) is not { } taken) { answer = "It could not be taken out."; return; }
            moved = items.Put(PlayerInventories.MainInventory, taken with { X = free.X, Y = free.Y });
        });
        if (moved is null) return (null, answer);
        await ChangedAsync(player, PlayerInventories.MainInventory, [], [moved]);
        await refresh(player, "a Seal was taken out");
        return (moved, "");
    }

    async Task<string> GiveAsync(Player player, string what)
    {
        var items = Game.ItemsOf(player);
        var random = Random.Shared;
        // One of each modifier, so that all of them can be tried.
        Item?[] Each(string[] pool, Func<Item?> make) => [.. pool.Select(id => Enumerable.Range(0, 2000).Select(_ => make()).FirstOrDefault(i => i is null || Game.ItemsFor(player).Mods.ByHash(i.Mods[0].Hash)?.Id == id))];
        (Item?[] made, string name) = what switch
        {
            "mythic" => ([MakeCrown(player), MakeCrown(player), MakeCrown(player), MakeFlame(player), MakeFlame(player), MakeFlame(player)], "Three of each Mythic Seal"),
            "magic" => (Each(SealRows.Magic, () => MakeDrake(player, random)), "Twelve Drake Seals, one with each modifier,"),
            "rare" => (Each(SealRows.Rare, () => MakeLion(player, random)), "Twelve Lion Seals, each modifier on one or more of them,"),
            _ => (new[] { MakeDrake(player, random), MakeDrake(player, random), MakeLion(player, random), MakeLion(player, random), MakeGate(player), MakeGate(player), MakeCodicil(player, random) },
                "Two Drake Seals, two Lion Seals, two Twin Oaths and a Codicil"),
        };
        if (made.Contains(null)) return "The Seals are not registered on the server; see the Gateway's log.";
        List<InventoryItem> added = [];
        Saves.Atomically(() =>
        {
            foreach (var item in made)
                if (items.FreeCell(PlayerInventories.MainInventory, 1, 1, Game.ShapeOf) is { } free) added.Add(items.Add(PlayerInventories.MainInventory, free.X, free.Y, item!));
        });
        if (added.Count > 0) await ChangedAsync(player, PlayerInventories.MainInventory, [], added);
        return added.Count == made.Length ? name + " are in your inventory. Test items: keep them out of the stash."
            : $"Your inventory is full: only {added.Count} of {made.Length} fit.";
    }

    string List(Player player)
    {
        var items = Game.ItemsOf(player);
        var worn = WornBy(player);
        List<string> lines = [];
        foreach (byte row in new[] { Page, Slots })
            foreach (var seal in items.Items(row).OrderBy(CellOf))
            {
                int cell = CellOf(seal), place = row == Slots ? cell / SlotsEach : cell >= Codicils ? cell - Codicils : cell / Passives;
                bool works = Reaches(worn, place, row == Slots || cell >= Codicils ? Passives : cell % Passives);
                lines.Add($"{new Target(row, cell, place).Name}: {Describe(player, seal.Item)}{(works ? "" : " (off: no pet there or too few passives)")}");
            }
        if (lines.Count == 0) return "No Seal is on your Pact Page.";
        if (items.Items(Page).Concat(items.Items(Slots)).Any(i => KindOf(i.Item) == Kind.Greater) && !StatsOf(player).ContainsKey(Stat.ImmuneToElementalAilments))
            lines.Add("A Twin Oath gives nothing until two of it work.");
        foreach (var (kind, name) in new[] { (Kind.Mythic, SealRows.CrownName), (Kind.Flame, SealRows.FlameName) })
            if (items.Items(Page).Concat(items.Items(Slots)).Any(i => KindOf(i.Item) == kind) && Reached(items, worn).Count(i => KindOf(i) == kind) < SetOf(kind)) lines.Add($"{name} gives nothing until three of it work.");
        return string.Join('\n', lines);
    }

    static string Describe(Player player, Item item)
    {
        var mods = Game.ItemsFor(player).Mods;
        if (KindOf(item) == Kind.Greater) return SealRows.GateName;
        if (KindOf(item) == Kind.Mythic) return SealRows.CrownName;
        if (KindOf(item) == Kind.Flame) return SealRows.FlameName;
        if (KindOf(item) == Kind.Codicil) return SlotsOf(item, mods) is var (greater, lesser) ? $"Codicil with {greater} Greater and {lesser} Lesser slots" : "";
        var stats = ItemModStats.Sum([item], mods);
        return SealRows.Bases[(int)KindOf(item) - 1].Name + (stats.Count == 0 ? " without modifiers" : ": " + string.Join(", ", stats.Select(s => $"{Program.Stats.Name(s.Key)} {s.Value}")));
    }

    /// <summary>Destroys every Seal of the character and of its account's stash: a saved item the server does not know stops the login,
    /// so this comes before the mod is removed.</summary>
    async Task<string> DestroyAsync(Player player, bool confirmed)
    {
        var items = Game.ItemsOf(player);
        AccountStash[] stashes = player.Character.Ssf ? [Game.PersonalStashOf(player)] : [Game.PersonalStashOf(player), Game.TradeStashOf(player)];
        (byte Row, uint Id)[] Carried() => [.. Enumerable.Range(0, InstanceInventories.PlayerDefaults.Length)
            .SelectMany(row => items.Items((byte)row).Where(i => KindOf(i.Item) != Kind.None).Select(i => ((byte)row, i.Id)))];
        (AccountStash Stash, int Tab, uint Id)[] Stored() => [.. stashes.SelectMany(stash => Enumerable.Range(0, stash.Count)
            .SelectMany(tab => stash.Inventory(tab).Items.Where(i => KindOf(i.Item) != Kind.None).Select(i => (stash, tab, i.Id))))];
        int all = Carried().Length + Stored().Length;
        if (all == 0) return "This character and its stash have no Seals. Look into the guild stash and at your other characters yourself.";
        if (!confirmed) return $"This destroys {all} Seals and Codicils for good: on the Pact Page, in the inventory and in the stash. Type /seals destroy confirm to do it.";
        IReadOnlyList<(byte Row, InventoryItem Item)> gone = [];
        Saves.Atomically(() =>
        {
            gone = items.RemoveMany(Carried());
            foreach (var (stash, tab, id) in Stored()) stash.Take(tab, id);
        });
        foreach (var row in gone.Where(g => !IsOurs(g.Row)).GroupBy(g => g.Row)) await ChangedAsync(player, row.Key, [.. row.Select(g => g.Item.Id)], []);
        await refresh(player, "the Seals were destroyed");
        int left = Carried().Length + Stored().Length;
        log($"{Program.CharacterName(player)}: destroyed {all - left} of {all} Seals.");
        return left > 0 ? $"{left} could not be destroyed: close trade windows and try again."
            : $"Destroyed: {all}. Seals that were in the stash disappear from view when you open the game again. Look into the guild stash and at your other characters yourself.";
    }

    static Task ChangedAsync(Player player, byte row, IReadOnlyList<uint> removed, IReadOnlyList<InventoryItem> added) => Program.Send(player,
        InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), Game.ItemsOf(player).NextRevision(row), removed, added), $"0x00bf Seals: {removed.Count} removed, {added.Count} added");
}
