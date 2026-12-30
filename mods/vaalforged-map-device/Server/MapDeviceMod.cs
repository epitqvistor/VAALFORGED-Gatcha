using GameServer.Core;
using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.MapDevice;

/// <summary>
/// A map device of our own that stands in every hideout by default. It uses the server's own support for map device skins: our model is one more
/// skin (client-assets/patches), which a hideout gets when its owner has chosen none, on the very cell where the ordinary device stands. A click on it shows
/// our menu instead of the ordinary one, and the portals are opened by the server's own opener. Without this mod the server does not know the
/// skin any more and puts the ordinary device back in its place.
/// </summary>
public sealed class MapDeviceMod : IMod
{
    public const string DeviceType = "Metadata/Items/HideoutInteractables/Mods/vaalforged-map-device/MapDevice";

    /// <summary>The device's key in the client's tables: the hash of its MtxTypes row.</summary>
    public static readonly uint Hash = ItemCatalog.ComputeHash32(DeviceType);

    /// <summary>How wide our model is, in cells from its middle: the walk_circle of MapDevice.ao.</summary>
    const double Radius = 7.8;

    /// <summary>How far from the device the player may be when the button is pressed, in cells.</summary>
    const double Near = 40;

    sealed record Choices(bool ReplaceMapDevice);

    readonly ConcurrentDictionary<Player, bool> _ordinary = new(), _busy = new();
    IModContext _mod = null!;
    DeviceChannel _channel = null!;
    ProgressFiles _files = null!;
    readonly Opener _opener = new(() => OurPortals);
    readonly Hunt _hunt = new(TreeOf);
    string Id => _mod.Manifest.Id;

    public void Load(IModContext mod)
    {
        _mod = mod;
        _channel = new(Id, text => mod.Log($"[{Id}] {text}"));
        _files = new(Path.Combine("data", "mods", Id), text => mod.Log($"[{Id}] {text}"));
        _channel.Hook(Asked);
        _opener.Hook(Id);
        _hunt.Hook(Id);
        GameEvents.PlayerDeath.Add(Id, Struck);
        GameHooks.MapAtlas.Add(Id, OwnTree);
        GameHooks.AreaStatsComposed.Add(Id, NoStockTree);
        // The hideout is being furnished: before its device is made.
        GameEvents.HideoutReady.Add(Id, player => { Furnish(player); return Task.CompletedTask; });
        GameEvents.PlayerEntered.Add(Id, Entered);
        GameEvents.ClientReady.Add(Id, player => { _ = Sleep(player); return Tell(player, Replaces(player) ? "here" : "off"); });
        GameEvents.MapDeviceOpened.Add(Id, Clicked);
        GameEvents.MapCompleted.Add(Id, Completed);
        GameEvents.MonsterKilled.Add(Id, Slain);
        GameEvents.Command(Id, "mapdevice", "/mapdevice on|off (our map device, or the ordinary one)", async (player, args) => await Command(player, args));
        mod.Log($"[{Id}] loaded, device 0x{Hash:x8} {(Known ? "known" : "NOT in the server's tables: build the client half and restart the server")}");
    }

    static bool Known => HideoutCatalog.DoodadByHash(Hash) is not null;

    static bool InHideout(Player player) => HideoutCatalog.ByArea(player.Layout.Hash) is not null && !Game.IsGuildHideoutInstance(player);

    /// <summary>Whether our menu stands for the game's Atlas: from the moment on when the ordinary game would open it.</summary>
    bool Replaces(Player player) => _mod.Settings<Choices>().ReplaceMapDevice && player.Character.EarnedQuestFlag(Quests.EndGameAvailable);

    /// <summary>Gives the hideout our device if its owner chose no other (or <paramref name="anyway"/>), or takes ours away when the setting is off. True when something changed.</summary>
    bool Furnish(Player player, bool anyway = false)
    {
        if (!InHideout(player)) return false;
        var chosen = Game.AccountMapDevice(player);
        if (_mod.Settings<Choices>().ReplaceMapDevice)
        {
            if (chosen is not null && (!anyway || chosen.Hash == Hash) || HideoutCatalog.DoodadByHash(Hash) is not ({ } type, [{ } model, ..]) || Game.HideoutFurniture(player) is not { Device: var d }) return false;
            // Its cell is saved with it: the server looks for a free place only for the ordinary device.
            var (x, y) = Place(player.Layout.Walkable, d with { Hash = Hash, Type = type, Model = model, Variation = 0 });
            Game.SetAccountMapDevice(player, new(Game.MapDeviceKey, Hash, x, y, d.Rotation), new(x, y, d.Rotation));
        }
        else if (chosen?.Hash == Hash) Game.SetAccountMapDevice(player, null, null);
        else return false;
        player.Furniture = null;
        _mod.Log($"[{Id}] {player.Layout.Id}: {(_mod.Settings<Choices>().ReplaceMapDevice ? "our" : "the ordinary")} map device");
        return true;
    }

    /// <summary>The ordinary device's cell, or the nearest one with floor under the device and under all six portals: ours stand a little closer to it.</summary>
    static (int X, int Y) Place(Func<int, int, bool>? floor, HideoutCatalog.Doodad d)
    {
        if (floor is null) return (d.X, d.Y);
        bool Portals(HideoutCatalog.Doodad at) => Enumerable.Range(0, MapDevice.PortalCount).All(i => Game.HideoutPortalPlace(at, i) is var p
            && floor(p.X, p.Y) && floor(p.X - 1, p.Y) && floor(p.X + 1, p.Y) && floor(p.X, p.Y - 1) && floor(p.X, p.Y + 1));   // not at the very edge of a wall
        bool Stands(HideoutCatalog.Doodad at) => Enumerable.Range(0, 16).All(i => floor(at.X + (int)Math.Round(Radius * Math.Cos(i * Math.PI / 8)), at.Y + (int)Math.Round(Radius * Math.Sin(i * Math.PI / 8))));
        if (Portals(d)) return (d.X, d.Y);
        const int far = 8;
        (int X, int Y)[] near = [.. Enumerable.Range(-far, 2 * far + 1).SelectMany(a => Enumerable.Range(-far, 2 * far + 1).Select(b => (A: a, B: b))).OrderBy(c => c.A * c.A + c.B * c.B)
            .Select(c => (d.X + c.A, d.Y + c.B)).Where(c => Portals(d with { X = c.Item1, Y = c.Item2 }))];
        // In a tight corner the device may touch the wall, as the ordinary one does; a portal in it could not be used.
        return near.Where(c => Stands(d with { X = c.X, Y = c.Y })).Concat(near).Append((d.X, d.Y)).First();
    }

    /// <summary>After Kitava's death in Act 10 the device is there at once. The ordinary game waits for Kirac.</summary>
    async Task Entered(Player player)
    {
        if (_mod.Settings<Choices>().ReplaceMapDevice && player.Character.EarnedQuestFlag(Quests.EndGameAvailable)
            && !player.Character.LeagueQuestFlags.Contains(Quests.League.UnlockedMapDevice))
        {
            await Game.SetLeagueQuestFlags(player, [Quests.League.UnlockedMapDevice]);
            if (InHideout(player) && Game.MapDeviceHere(player) is null)   // a hideout that was already there before Kitava fell
            {
                Furnish(player);
                await Seen(player, () => Game.SpawnHideoutDevice(player));
            }
        }
        Block(player);
    }

    /// <summary>The server knows how wide only the game's own models are. The client reads it from our model's file (MapDevice.ao), and both have to stop
    /// the player at the same place.</summary>
    static void Block(Player player)
    {
        KeyValuePair<uint, HideoutCatalog.Doodad>[] ours;
        lock (player.HideoutDoodads) ours = [.. player.HideoutDoodads.Where(d => d.Value.Hash == Hash)];
        foreach (var (id, d) in ours)
        {
            player.SetBlocker(id, d.X, d.Y, 0, Radius);
            player.HideoutEditor.Register(id, Game.MapDeviceKey, d.X, d.Y, d.Rotation, 0, Radius);
        }
    }

    /// <summary>The client shows the device awake in every hideout once the player has opened a map. When no portals stand, the talons take the Cube again;
    /// the server's own opening wakes it.</summary>
    async Task Sleep(Player player)
    {
        try
        {
            var instance = player.InstanceNumber;
            await Task.Delay(700, _mod.Lifetime.Stopping);   // the client has just begun to draw
            if (player.Closed || player.LeavingArea || player.InstanceNumber != instance || !InHideout(player)
                || MapDevice.AtEntrance(player.Layout.Hash, player.InstanceNumber) is { PortalsLeft: > 0 }) return;
            KeyValuePair<uint, HideoutCatalog.Doodad> ours;
            lock (player.HideoutDoodads) ours = player.HideoutDoodads.FirstOrDefault(d => d.Value.Hash == Hash);
            if (ours.Key == 0 || HideoutCatalog.TypeOf(ours.Value.Type!) is not var (components, names) || !names.Contains("active")) return;
            int index = Array.IndexOf([.. components], "StateMachine");
            if (index < 0) return;
            StateMachineData asleep = new StateMachineData(new int[names.Count], HideoutCatalog.SharedTimers(ours.Value.Type!), names).Set("variation", ours.Value.Variation);
            await Seen(player, () => Game.SendWorldRecord(player, ours.Key, InstanceEntities.StateMachineUpdate(ours.Key, (byte)index, asleep), "map device asleep"));
        }
        catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException) { }   // the player left, or the mod was stopped
    }

    /// <summary>Our portals' row in the client's table; without it the player's own portals stand there.</summary>
    const ushort Cut = 411;
    static ushort OurPortals => ClientTables.TableOrNull("MicrotransactionPortalVariations") is { } rows && rows.Any(r => r.IntOrNull("Index") == Cut) ? Cut : (ushort)0;

    /// <summary>What is made here is this player's own view, as the server's own map device is.</summary>
    static async Task Seen(Player player, Func<Task> make)
    {
        var before = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try { await make(); }
        finally { Program.ViewOf.Value = before; }
    }

    static bool Ours(Player player)
    {
        lock (player.HideoutDoodads) return player.HideoutDoodads.Values.Any(d => d.Hash == Hash);
    }

    /// <summary>The player has walked up to the device, and the server is about to show the ordinary window. It does so only while that walk is still the
    /// player's current action; ours is the next one.</summary>
    async Task Clicked(Player player)
    {
        if (!Ours(player) || _ordinary.ContainsKey(player)) return;
        Interlocked.Increment(ref player.ActionCount);
        await Tell(player, "window");
    }

    static bool RoadHere => AreaTransitionCatalog.HashOf(Realm.RoadArea) is not null;

    /// <summary>The mapping belongs to the account, like the game's own Atlas: all its characters of a league share it.</summary>
    static string OwnerKey(Player player) => $"{player.Character.Account}|{player.Character.League}";

    /// <summary>Reads or changes the player's progress under its lock, and saves it when it was changed.</summary>
    T With<T>(Player player, Func<Progress, (T Answer, bool Changed)> what)
    {
        string key = OwnerKey(player);
        Progress progress = _files.Of(key, () =>
        {
            // A new account wears the highest Face, up to the Sixth, whose maps are not above the character's level.
            int level = GameServer.Core.World.Progression.LevelFor(player.Character.Experience, CharacterStats.LevelStarts), face = 0;
            while (face < 5 && Realm.AreaLevel(Realm.Faces[face + 1].Low) <= level) face++;
            Progress made = new();
            made.Wear(face, Random.Shared);
            return made;
        });
        lock (progress)
        {
            (T answer, bool changed) = what(progress);
            if (changed) _files.Save(key, progress);
            return answer;
        }
    }

    Task Tell(Player player, string say) => _channel.SendAsync(player, With(player, p => (p.Tell(say, RoadHere, Purse.Keys(player, p), Refusal(player) is null), false)));

    async Task Asked(Player player, DeviceAsk ask)
    {
        if (Gone(player)) return;
        switch (ask.Do)
        {
            case "open": await Portals(player, () => Open(player, ask.A, ask.B, ask.C)); return;
            case "way": await Portals(player, () => Go(player, ask.A, ask.B, ask.C == 1)); return;
            case "night": await Portals(player, () => Dream(player, ask.A)); return;
            case "stock": await Ordinary(player); return;
            case "lands" or "tree": await Tell(player, Replaces(player) ? ask.Do : "off"); return;
        }
        string? no = With<string?>(player, p =>
        {
            switch (ask.Do)
            {
                case "face" when ask.A is >= 0 and <= Realm.LastFace: p.Wear(ask.A, Random.Shared); return (null, true);
                case "face": return ("This Face cannot be worn yet.", false);
                case "deal" when ask.A is >= 0 and < 4:
                    if (!p.CanDeal(ask.A)) return ("There is no deal ready.", false);
                    p.Deals--; p.Deal(ask.A, Random.Shared, byHand: true); return (null, true);
                case "swap": string? kept = p.Swap(ask.A, Random.Shared); return (kept, kept is null);
                case "seen" when ask.A is >= 0 and < 4: p.Seen(ask.A); return (null, true);
                case "deck":
                    if (!Progress.DeckSound(ask.Deck)) return ("This deck cannot be played.", false);
                    p.Deck = ask.Deck; return (null, true);
                case "take":
                    string? why = p.Take(ask.Tree, Purse.Stones(player)); return (why, why is null);
                default: return ("The map device does not know that.", false);
            }
        });
        await Tell(player, no ?? "state");
    }

    /// <summary>Under this key a map remembers what it was opened as: "face;map", "night;map" or "way;code".</summary>
    const string Opened = "vaalforged-map-device";

    /// <summary>Under these keys a map keeps the tree of the moment when it was opened, the card that was taken into it, and what the tree gives the Hollow Reliquary: how much more
    /// often it is there, the shards and the number of the Hollowed, in per cent, "40;100;30". The Reliquary's own mod reads the last one.</summary>
    const string TreeNote = Opened + "/tree-2", CardNote = Opened + "/card", HollowNote = Opened + "/hollow", AgainNote = Opened + "/again";

    /// <summary>The rarer words for the Reliquary, in the order of <see cref="HollowMore"/>. A Reliquary that does not know them leaves them alone.</summary>
    const string HollowNoteMore = Opened + "/hollow-more";
    static readonly string[] HollowMore = ["hwait", "hwaitcap", "hlast", "hcall", "hcallcap", "htough", "hmight"];

    /// <summary>The nodes a map was opened with, and its land or -1; null for a map that was not opened from our menu.</summary>
    static (int[] Nodes, int Land)? TreeOf(IReadOnlyDictionary<string, string>? notes)
    {
        if (notes?.GetValueOrDefault(TreeNote) is not { } text) return null;
        int[] nodes = [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(n => int.TryParse(n, out int i) ? i : -1)];
        return (nodes, notes.GetValueOrDefault(Opened)?.Split(';') is [var f, var m] && int.TryParse(f, out _) && int.TryParse(m, out int map) ? map / Realm.PerLand : -1);
    }

    /// <summary>In a map of ours our tree gives its stats in the place of the game's own.</summary>
    static void OwnTree(string? league, MapDevice.Run run, IReadOnlyList<AtlasPassives.Node> stock, Dictionary<uint, int> stats)
    {
        if (TreeOf(run.ContentData) is not var (nodes, land)) return;
        stats.Clear();
        foreach (var (stat, value) in Roads.StatsOf(nodes, land)) stats[stat] = value;
    }

    /// <summary>The game's own tree also adds a few rules by the mere presence of its nodes (MapLeagueBlocks); in our maps only our nodes do so.</summary>
    static void NoStockTree(AreaStatsRequest request, Dictionary<uint, int> stats)
    {
        if (request.Map is not { Area.UsesAtlas: true } run || TreeOf(run.ContentData) is not var (nodes, land)) return;
        Dictionary<uint, int> ours = Roads.StatsOf(nodes, land);
        foreach (uint stat in (uint[])[Stat.MapIncursionLeague, Stat.MapHarvestSeedsAreTier1, Stat.MapHarvestSeedsOfOtherColoursHaveChanceToUpgradeOnCompletingPlot])
            if (ours.TryGetValue(stat, out int own)) stats[stat] = own; else stats.Remove(stat);
        // Straight to the Throne: the leagues ask for this stat themselves, the Rogue Exiles only for theirs.
        if (Throne(ours)) stats[Stat.MapNoExiles] = 1;
        if (nodes.Any(i => i > 0 && i < Roads.Nodes.Length && Roads.Nodes[i].Arm == "Blight")) stats[Stat.BlightPathPieceLengthModifierPct] = 20; else stats.Remove(Stat.BlightPathPieceLengthModifierPct);
    }

    /// <summary>What the server reads from the opening itself, not from the area's stats.</summary>
    static IEnumerable<KeyValuePair<uint, int>> Ways(int[] tree)
    {
        Dictionary<uint, int> all = Roads.StatsOf(tree, -1);
        foreach (uint stat in (uint[])[Stat.MapPortalLimit, Stat.MapPctChanceToNotConsumePortalOnEntry]) if (all.TryGetValue(stat, out int value)) yield return new(stat, value);
        if (Throne(all)) yield return new(Stat.MapNoExiles, 1);
    }

    static bool Throne(Dictionary<uint, int> tree) => tree.GetValueOrDefault(Stat.AtlasKeystoneNoExtraContent) > 0;

    /// <summary>What the map this player is in was opened as from our menu, by this player; null for any other map and for a guest.</summary>
    static string[]? Mine(Player player) => Game.MapRunOf(player) is { } run && run.ContentData?.GetValueOrDefault(Opened) is { } note && run.Owner.Equals(Program.CharacterName(player), StringComparison.OrdinalIgnoreCase)
        && note.Split(';') is { Length: 2 } parts ? parts : null;

    static bool Once(Player player, string what) => player.Instance?.SetState(Opened + "/" + what) == true;

    /// <summary>A map's boss has fallen. It counts for the one who opened the map from our menu, once for each map.</summary>
    async Task Completed(Player player)
    {
        if (Mine(player) is not [var f, var m] || !int.TryParse(m, out int map)) return;
        string said;
        if (f == "night")
        {
            if (map < 0 || map >= Thresholds.Night.Length || !Once(player, "counted")) return;
            int done = With(player, p => { p.Night |= 1 << map; return (System.Numerics.BitOperations.PopCount((uint)p.Night), true); });
            said = $"{Realm.Faces[Realm.Nightmares].Name}: {done} of {Thresholds.Night.Length} Nightmare Maps.";
        }
        else
        {
            if (!int.TryParse(f, out int face) || face is < 0 or >= Realm.Nightmares || map is < 0 or >= Realm.Count || !Once(player, "counted")) return;
            int stones = Purse.Stones(player), land = map / Realm.PerLand, tier = Game.MapRunOf(player)!.Area.Tier;
            (bool deal, bool call, int have, int left, int points, int before) = With(player, p => { int points = p.Points(stones); bool mute = p.Rules.Mute && Game.MapRunOf(player)!.ContentData!.GetValueOrDefault(CardNote) is { } key && Realm.CardOf(key) is { Rarity: 3 }; bool bare = !Game.MapRunOf(player)!.ContentData!.ContainsKey(CardNote); bool earned = p.Complete(face, map, mute, bare), heard = tier >= Thresholds.CallTier && p.Hear(land); return ((earned, heard, p.Faces[face].Have[land], p.Rules.Every - p.Steps, p.Points(stones), points), true); });
            said = $"{Realm.Lands[land].Name}: {have} of {Realm.PerLand} maps. " + (deal ? "New cards may be dealt." : $"{Math.Max(1, left)} more to a new deal.") + (points > before ? $" {points - before} Atlas points earned." : "") + (call ? " A call is ready at its Threshold." : "");
        }
        _mod.Log($"[{Id}] {player.Character.Name} completed {player.Layout.Id} on {(f == "night" ? Realm.Faces[Realm.Nightmares] : Realm.Faces[int.Parse(f)]).Name}");
        if (player.Commands is { } chat) await chat.Reply(said);
    }

    /// <summary>A Synthete has fallen: it counts for the one who called it, whoever struck the last blow.</summary>
    async Task Slain(MonsterKill kill)
    {
        if (kill.Player.Instance is not { } instance) return;
        if (kill.Monster.Rarity == GameServer.Core.Protocol.Instance.MonsterRarity.Unique && _hunt.Of(kill.Player) is { Guardian: true } map && Hunt.Boss(map, kill.Player, kill.Monster.VarietyId))
            foreach (Player player in instance.PlayersSnapshot)
                if (Mine(player) is ["way", var way] && LandOf(way) is >= 0 and var land && Once(player, "fell/" + kill.Monster.ObjectId) && (Once(player, "slain") || map["gpair"] > 0 && Once(player, "slain twice")))
                    With(player, p => { p.Slew(land, way); return (0, true); });
        if (!kill.Monster.VarietyId.Contains("/SynthesisSoulstealerGuardian", StringComparison.Ordinal)) return;
        foreach (Player player in instance.PlayersSnapshot)
        {
            if (Mine(player) is not ["way", ['y', >= '1' and <= '4'] code] || !Once(player, "counted")) continue;
            int slain = With(player, p => { p.Synthetes |= 1 << code[1] - '1'; return (System.Numerics.BitOperations.PopCount((uint)p.Synthetes), true); });
            if (player.Commands is { } chat) await chat.Reply(slain == 4 ? "All four Synthetes are slain. The way into the Cortex is open." : $"{slain} of 4 Synthetes are slain.");
        }
    }

    static int LandOf(string way) => Array.FindIndex(Thresholds.All, t => t.Ways.Any(w => w.Guards && w.Code == way));

    /// <summary>The Guardian a map was opened for, or null.</summary>
    internal static string? GuardOf(IReadOnlyDictionary<string, string> notes) => notes.GetValueOrDefault(Opened)?.Split(';') is ["way", var way] && LandOf(way) >= 0 ? way : null;

    /// <summary>The one who called a Guardian was struck down in its arena, before it fell.</summary>
    async Task Struck(PlayerDiedContext death)
    {
        Player player = death.Player;
        if (Mine(player) is not ["way", var way] || LandOf(way) is not (>= 0 and var land) || player.Instance?.HasState(Opened + "/slain") == true || !Once(player, "struck")) return;
        bool again = Game.MapRunOf(player)!.ContentData!.ContainsKey(AgainNote), lent = With(player, p => (p.Fell(land, way, again), true));
        if (lent && player.Commands is { } chat) await chat.Reply("Unfinished business: this Guardian may be called once more.");
    }

    static bool Gone(Player player) => player.Closed || player.LeavingArea || player.PendingTransfer is not null;

    static string? Refusal(Player player)
    {
        if (player.PlayerLife == 0) return "The dead open no maps.";
        if (Game.MapDeviceHere(player) is not { } device || !Game.OwnHideout(player)) return "Maps are opened in your own hideout.";
        var at = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
        return Math.Abs(at.X - device.X) > Near || Math.Abs(at.Y - device.Y) > Near ? "Stand before the map device." : null;
    }

    /// <summary>The way every wish for portals goes: one at a time, at the device, and the player is told how it went.</summary>
    async Task Portals(Player player, Func<Task<string?>> open)
    {
        if (!_busy.TryAdd(player, true)) return;
        try { await Tell(player, Refusal(player) ?? await open() ?? "opened"); }
        finally { _busy.TryRemove(player, out _); }
    }

    static MapDevice.MapArea? Area(string id, string name, int tier, bool atlas) => AreaTransitionCatalog.HashOf(id) is { } to
        ? new(to, id, name, tier) { Level = Realm.AreaLevel(tier), UsesAtlas = atlas, TierStats = true, IsMapArea = true } : null;

    static Dictionary<string, string> Note(string text, int[] tree, params Card[] cards)
    {
        Dictionary<string, string> notes = new() { [Opened] = text, [TreeNote] = string.Join(',', tree) };
        if (cards.Length > 0) notes[CardNote] = cards[0].Key;
        int[] rare = [.. HollowMore.Select(w => Roads.Sum(tree, w))];
        if (rare.Any(v => v != 0)) notes[HollowNoteMore] = string.Join(';', rare);
        // Straight to the Throne: no other content, the Reliquary neither.
        if (Throne(Roads.StatsOf(tree, -1))) { notes[HollowNote] = "-90;0;0"; return notes; }
        int chance = Roads.Sum(tree, "hchance") + (cards.Length > 0 ? Roads.Sum(tree, "hcard") : 0) + (cards.Any(c => c.Rarity == 3) ? Roads.Sum(tree, "hmythic") : 0), shards = Roads.Sum(tree, "hshards"), hollowed = Roads.Sum(tree, "hollowed");
        if ((chance, shards, hollowed) != (0, 0, 0)) notes[HollowNote] = $"{chance};{shards};{hollowed}";
        return notes;
    }

    /// <summary>Opens the portals to a map of the lands, with the card that lies on it, or to the Road.</summary>
    async Task<string?> Open(Player player, int index, int tier, int watcher)
    {
        bool road = index == Realm.Road;
        if (index is < 0 or > Realm.Road || road && !RoadHere) return "There is no such map.";
        (int worn, Card? card, int pair, Card? other, int[] tree, CardRules rules, int last) = With(player, p =>
        {
            Card? own = road || p.Face == Realm.Nightmares ? null : p.CardOn(index);
            int two = own is null ? -1 : p.PairOf(index, Random.Shared);
            return ((p.Face, own, two, two < 0 ? null : p.CardOn(two), p.Tree, p.Rules, p.Last), false);
        });
        if (worn == Realm.Nightmares) return "Only Nightmare Maps are left on this Face.";
        Face face = Realm.Faces[worn];
        (string id, string name) = road ? (Realm.RoadArea, Realm.RoadName) : (Realm.MapAt(index).Area, Realm.MapAt(index).Name);
        if (tier < face.Low || tier > face.High) return "This Face has no maps of that tier.";
        if (watcher is < 0 or > 3 || road && watcher != 0) return "Nobody of that name watches.";
        if (watcher != 0 && !Purse.Knows(player, watcher)) return $"{Thresholds.WatchersFull[watcher - 1]} does not know you yet.";
        if (watcher > 1 && tier < Thresholds.WatchTier) return $"{Thresholds.WatchersFull[watcher - 1]} watches maps from Tier {Thresholds.WatchTier} on.";
        // The server gives a map of the Atlas its tree, which is ours (OwnTree). The Road is no map of the Atlas.
        if (Area(id, name, tier, atlas: !road) is not { } area) return "There is no such map.";
        Card[] cards = [.. new[] { card, other }.OfType<Card>()];
        MapMods mods = road ? CardStats.Mods(worn) : CardStats.Mods(worn, cards.Select(c => (c, rules.EffectOf(c.Rarity, index / Realm.PerLand, last))), Ways(tree), Roads.Sum(tree, "faces") > 0);
        Dictionary<string, string>? note = road ? null : Note($"{worn};{index}", tree, cards);
        MapDevice.OpenMap? made = await _opener.Open(player, new(area, mods) { BossOption = (byte)watcher, ContentData = note });
        if (made is null) return "The portals did not open.";
        if (card is not null) With(player, p => (p.Spend(index, Random.Shared, pair), true));
        _mod.Log($"[{Id}] {player.Character.Name} opened {id}, tier {tier}, {face.Name}{(card is null ? "" : ", card " + string.Join(" and ", cards.Select(c => c.Key)))}, {tree.Length} passives{(watcher == 0 ? "" : ", watched by " + Thresholds.WatchersFull[watcher - 1])}");
        return null;
    }

    /// <summary>Opens the portals to a fight behind a Threshold: a guardian for a call, a boss for its keys.</summary>
    async Task<string?> Go(Player player, int land, int index, bool uber)
    {
        if (land is < 0 or > 3 || index < 0 || index >= Thresholds.All[land].Ways.Length || uber && Thresholds.All[land].Ways[index].Uber == "") return "There is no such way.";
        Way way = Thresholds.All[land].Ways[index];
        string log = $"map device: {way.Name}";
        MapDevice.Opening opening;
        List<(uint, int)> taken = [];
        int[] tree = [];
        if (way.Guards)
        {
            string id = way.Areas[Random.Shared.Next(way.Areas.Length)];
            // The Shaper's guardians stand in maps of the game's Atlas, the other arenas are none.
            if (Area(id, way.Name, Thresholds.CallTier, atlas: way.Code[0] == 's') is not { } area) return "The way does not open.";
            (int worn, tree, int trail, bool again) = With(player, p => ((p.Face, p.Tree, p.Trail, p.Lent == way.Code), false));
            Dictionary<uint, int> more = [];
            foreach (var (stat, own) in ((uint, string)[])[(Stat.MapBossDroppedItemQuantityPlusPct, "gquant"), (Stat.MapBossDropsAdditionalCurrencyItems, "gcoin"), (Stat.MapSpawnTwoBosses, "gpair")]) more[stat] = Roads.Sum(tree, own);
            more[Stat.MapBossDroppedItemQuantityPlusPct] += trail;
            Dictionary<string, string> notes = Note("way;" + way.Code, tree);
            if (again) notes[AgainNote] = "1";
            opening = new(area, CardStats.Mods(worn == Realm.Nightmares ? 0 : worn, null, more)) { ContentData = notes };
            if (!With(player, p => p.Calls[land] > 0 ? (true, Spent(p)) : (false, false))) return "No call is ready.";
            bool Spent(Progress p) { p.Calls[land]--; if (again) p.Lent = ""; return true; }
        }
        else
        {
            (int Key, int Amount)[] cost = uber ? [(Thresholds.IndexOf(way.Uber), Thresholds.Pieces)] : [.. way.Cost.Select(c => (Thresholds.IndexOf(c), Thresholds.Need(c, false)))];
            if (!With(player, p => (cost.All(c => Purse.Count(player, p, c.Key) >= c.Amount), false))) return "A part of the way in is missing.";
            string why = "";
            if ((way.Code == "cor" && !uber ? Cortex() : ByKeys(player, cost, uber, out why)) is not { } found) { _mod.Log($"[{Id}] {way.Name}: {why}"); return "The way does not open."; }
            opening = found;
            if (await Purse.Pay(player, cost, log) is not { } paid) return "A part of the way in is missing.";
            taken = paid;
        }
        if (await _opener.Open(player, opening) is null)
        {
            if (way.Guards) With(player, p => { p.Calls[land]++; if (opening.ContentData!.ContainsKey(AgainNote)) p.Lent = way.Code; return (0, true); });
            await Purse.Back(player, taken, log);
            return "The portals did not open.";
        }
        if (way.Guards && Random.Shared.Next(100) < Roads.Sum(tree, "gkeep")) With(player, p => { p.Calls[land]++; return (0, true); });   // the call was not used up
        if (way.Code == "cor" && !uber) With(player, p => { p.Synthetes = 0; return (0, true); });
        _mod.Log($"[{Id}] {player.Character.Name} opened {way.Name}{(uber ? " (uber)" : "")}: {opening.Area.Id}, level {opening.Area.Level}");
        return null;
    }

    /// <summary>The Cortex has no key of its own any more: it opens when all four Synthetes are slain.</summary>
    static MapDevice.Opening? Cortex() => AreaTransitionCatalog.HashOf("Synthesis_MapBoss") is { } to
        ? new(new(to, "Synthesis_MapBoss", "The Cortex", Thresholds.CallTier) { Level = 83, UsesAtlas = false, TierStats = true, IsMapArea = true }, MapMods.None) : null;

    /// <summary>What the server's own map device makes of these keys: the arena, its level, what the recipe gives it and how its portals look.</summary>
    static MapDevice.Opening? ByKeys(Player player, (int Key, int Amount)[] cost, bool uber, out string why)
    {
        List<MapDevice.Slot> slots = [];
        foreach (var (key, amount) in cost)
        {
            // A Writ stands for its splinters; of a quest's key and the one that can be traded, the last is the one of the recipe.
            string item = Thresholds.Keys[key].Code == "writ" ? Thresholds.Keys[key].Items[0] : Thresholds.Keys[key].Items[^1];
            if (Game.ItemsFor(player).ByHash(ItemCatalog.ComputeHash32(item)) is not { } type) { why = $"{item} is not in the server's tables"; return null; }
            for (int i = 0; i < (uber ? amount : 1); i++)
                slots.Add(new(type.Hash, type.Class, type.Name, type.Row, [], 0) { BaseId = type.Id, Components = type.Components, Identified = true });
        }
        return Game.MapDevices.Check(slots, Program.CharacterName(player), Game.ItemsFor(player).Mods, out why, player: player);
    }

    /// <summary>Opens the portals to one of the maps of the Eighth Face, for a Nightmare Map, whose own modifiers the map keeps.</summary>
    async Task<string?> Dream(Player player, int index)
    {
        if (index < 0 || index >= Thresholds.Night.Length) return "There is no such map.";
        (int worn, int[] tree) = With(player, p => ((p.Face, p.Tree), false));
        if (worn != Realm.Nightmares) return "Nightmare Maps are opened on the Eighth Face.";
        Nightmare night = Thresholds.Night[index];
        int key = Thresholds.IndexOf("night");
        uint type = ItemCatalog.ComputeHash32(Thresholds.NightmareItem);
        if (Area(night.Area, night.Name, Realm.Faces[Realm.Nightmares].High, atlas: true) is not { } area) return "There is no such map.";
        if (Game.ItemsFor(player).ByHash(type) is not { } made) return "There is no such map.";
        List<InventoryItem> before = Purse.Items(player, type);
        string log = $"map device: {night.Name}";
        if (await Purse.Pay(player, [(key, 1)], log) is not { } taken) return "You have no Nightmare Map.";
        HashSet<uint> left = [.. Purse.Items(player, type).Select(i => i.Id)];
        MapMods own = MapMods.None;
        if (before.FirstOrDefault(i => !left.Contains(i.Id)) is { Item: { } item })
            own = Game.MapDevices.Runs.Of([new MapDevice.Slot(type, made.Class, made.Name, made.Row, item.Mods, item.Quality) { AlternateQualityType = item.AlternateQualityType, Components = made.Components, Rarity = item.Rarity,
                Corrupted = item.Corrupted, Identified = item.Identified, BaseId = made.Id, NameWords = item.NameWords, SourceItem = item }], Game.ItemsFor(player).Mods);
        if (await _opener.Open(player, new(area, CardStats.On(own, Realm.Nightmares, Ways(tree), Roads.Sum(tree, "faces") > 0), made.Row) { ContentData = Note($"night;{index}", tree) }) is null)
        {
            await Purse.Back(player, taken, log);
            return "The portals did not open.";
        }
        _mod.Log($"[{Id}] {player.Character.Name} opened {night.Area}, a Nightmare Map with {own.ExplicitMods.Count} modifiers");
        return null;
    }

    /// <summary>The ordinary window, by the same way as a click on the device, which this time is let through.</summary>
    async Task Ordinary(Player player)
    {
        if (Refusal(player) is not null || Game.MapDeviceHere(player) is not { } device || !_ordinary.TryAdd(player, true)) return;
        try
        {
            await _channel.SendAsync(player, With(player, p => (p.Tell("stock", RoadHere, Purse.Keys(player, p)), false)));
            await GameEvents.AnyObjectUse(player, new InstanceTransfer.UseSkillOnObject(device.Id, 0, 0, 0), Game.AreaTime(player));
        }
        finally { _ordinary.TryRemove(player, out _); }
    }

    async Task Command(Player player, string[] args)
    {
        if (args is not ["on" or "off"])
        {
            string now = _mod.Settings<Choices>().ReplaceMapDevice ? "on" : "off";
            await player.Commands!.Reply($"Our map device is {now}. Usage: /mapdevice on|off");
            return;
        }
        bool on = args is ["on"];
        if (InHideout(player) && MapDevice.AtEntrance(player.Layout.Hash, player.InstanceNumber) is { PortalsLeft: > 0 })
        {
            await player.Commands!.Reply("Portals stand around the map device. Use them up first.");
            return;
        }
        _mod.SaveSettings(new Choices(on));
        bool skin = InHideout(player) && Game.OwnHideout(player) && Game.AccountMapDevice(player) is { } chosen && chosen.Hash != Hash, changed = InHideout(player) && Game.OwnHideout(player) && Furnish(player, anyway: true);
        if (changed)
            await Seen(player, async () => { await Game.RemoveHideoutDevice(player); player.Furniture = null; await Game.SpawnHideoutDevice(player); Block(player); });
        await player.Commands!.Reply(!on ? "The ordinary map device is back, and with it the game's own Atlas." : !changed && !Ours(player) ? "Our map device is on. Say it once more in your own hideout to put it there."
            : skin ? "Our map device stands here now. The skin you had chosen was taken off." : "Our map device stands here.");
    }
}
