using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryItems;

/// <summary>The unique items of The Hollow Reliquary.</summary>
public sealed class ReliquaryItemsMod : IMod, IDisposable
{
    internal sealed record Choices(bool TestCommand);

    const string Usage = "/girdle drops one, /girdle 3 with three Faces, /girdle echo die with these; /girdle turn [faces] wakes them while you wear it; /girdle faces lists them";

    readonly List<IDisposable> _handles = [];
    internal EightFaces Faces { get; private set; } = null!;

    public void Load(IModContext mod)
    {
        string owner = mod.Manifest.Id;
        void Log(string line) => mod.Log($"[{owner}] {line}");
        _handles.AddRange(Girdle.Register(owner));
        Faces = new EightFaces(Log);
        _handles.Add(GameEvents.AreaTick.Add(owner, Faces.Enter));
        _handles.Add(GameEvents.PlayerStatSources.Add(owner, Faces.Sources));
        _handles.Add(GameEvents.OutgoingDamage.Add(owner, Faces.Outgoing));
        _handles.Add(GameEvents.IncomingDamage.Add(owner, Faces.Incoming));
        _handles.Add(GameEvents.MonsterHitDealt.Add(owner, Faces.Dealt));
        _handles.Add(GameEvents.MonsterHitPlayer.Add(owner, Faces.HitBy));
        _handles.Add(GameEvents.MonsterKilled.Add(owner, Faces.Killed));
        _handles.Add(GameEvents.CurrencyCrafted.Add(owner, Girdle.Keep));
        if (mod.Settings<Choices>().TestCommand) _handles.Add(GameEvents.Command(owner, "girdle", Usage, CommandAsync));
        Log("loaded: Girdle of the Eight Faces.");
    }

    public void Dispose()
    {
        foreach (IDisposable handle in _handles) handle.Dispose();
        _handles.Clear();
        Faces?.EndAll();
    }

    async Task CommandAsync(Player player, string[] args)
    {
        Task Say(string text) => player.Commands!.Reply(text);
        static int Find(string key) => Array.FindIndex(ItemRows.Faces, f => f.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (args is ["faces"])
        {
            foreach (var rarity in ItemRows.Faces.Take(ItemRows.FaceCount).GroupBy(f => f.Rarity)) await Say($"{rarity.Key}: {string.Join(", ", rarity.Select(f => f.Key.ToLowerInvariant()))}");
            return;
        }
        if (args is ["turn", ..])
        {
            int[] faces = [.. args.Skip(1).Select(Find).Distinct()];
            if (faces.Length > ItemRows.MostFaces || faces.Contains(-1)) { await Say($"Usage: {Usage}"); return; }
            if (!EightFaces.Worn(player)) { await Say("Wear the Girdle of the Eight Faces first."); return; }
            if (Game.InTown(player)) { await Say("The Reliquary rests in towns."); return; }
            Faces.Want(player, faces);
            await Say(faces.Length == 0 ? "The belt's Faces wake." : $"{string.Join(", ", faces.Select(f => ItemRows.Faces[f].Name))}: now.");
            return;
        }
        int count = args is [var one] && int.TryParse(one, out int asked) && asked is >= 1 and <= ItemRows.MostFaces ? asked : 0;
        int[] wanted = count > 0 ? [] : [.. args.Select(Find)];
        if (wanted.Length > ItemRows.MostFaces || wanted.Contains(-1)) { await Say($"Usage: {Usage}"); return; }
        if (Girdle.Make(player, Random.Shared, count, wanted) is not { } girdle) { await Say("The Girdle of the Eight Faces cannot be made on this server."); return; }
        var at = player.Walk.Position(player.Clock.Elapsed.TotalSeconds);
        (int x, int y) = Game.ScatterDropPosition(player, (at.X, at.Y), Random.Shared);
        var item = new WorldItemObject(x, y, girdle);
        uint id = player.Instance.Ground.Add(item, player, shared: false);
        if (id == 0) { await Say("There is no room on the ground here."); return; }
        await Game.PresentDrops(player, [(id, item, $"0x02bb create world item 0x{id:x} Girdle of the Eight Faces at ({x}, {y})")]);
        await Say("An unidentified Girdle of the Eight Faces lies at your feet.");
    }
}
