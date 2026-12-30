using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using Vaalytics.Mods.ReliquaryBoss;

/// <summary>
/// The Hollow Bearer. His body and movements are the client's (client-assets/, a MonsterVarieties row this mod appends); this half tells the
/// server the same and fights the fight: <see cref="Fight"/> decides, <see cref="Arena"/> carries it out. In the league's arena he is taken over
/// as soon as the hall calls him; /bearer calls him anywhere, there without the climax unless it is ordered.
/// </summary>
public sealed class ReliquaryBossMod : IMod
{
    internal const string BearerId = "Metadata/Monsters/Mods/vaalforged-reliquary-boss/HollowBearer";
    internal const string StockId = "Metadata/Monsters/DemonFourLegged/BossFourLeggedDemonStandalone";
    internal const string RowKey = "hollow_bearer";
    /// <summary>His second body, with the doll on his shoulders: a row of its own, for a monster cannot change its model.</summary>
    internal const string JoinedId = BearerId + "Joined", JoinedKey = RowKey + "_joined";
    const int MeleeAtAnimationSpeedUnique = 420; // GrantedEffects row: the plain unique melee attack, as long as its clip

    // The rig's movements in the order of HollowBearer.amd, 30 pictures a second (art-src/build_mod.py).
    const int CutsMs = 4000, CutsContactMs = 1033, DeathMs = 4600;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        string? problem = Register(id);
        var channel = new BearerChannel(id, line => mod.Log($"[{id}] {line}"));
        mod.Log(problem is null ? $"[{id}] loaded" : $"[{id}] {problem}");
        Arena.Channel = channel;
        Arena.Log = line => mod.Log($"[{id}] {line}");
        Arena.Life = LifeOf(mod.Settings<Choices>().LifeMillions);
        GameEvents.AreaTick.Add(id, Arena.Work);
        mod.Lifetime.Own(new Leaving());
        GameEvents.Command(id, "bearer", Usage, async (player, args) =>
            await player.Commands!.Reply(problem ?? await Command(player, args, channel, mod)));
    }

    /// <summary>settings.json.</summary>
    public sealed record Choices(double LifeMillions = 60);

    sealed class Leaving : IDisposable { public void Dispose() => Arena.Unload(); }

    const string Usage = "/bearer (calls him; the fight begins), /bearer cuts|rush|doll|face|claws|rain|climax (one attack now), /bearer scream|dance|leash|puppet|web (her beam, the dance, the leash, the puppet, the web; she joins him first), /bearer change (he kneels and takes his second body), /bearer joined (his second body, at once), /bearer only (he waits for your orders) and /bearer fight, "
        + "/bearer life <millions>, /bearer slow, /bearer stop, /bearer floor, /bearer light, /bearer flame";

    static uint LifeOf(double millions) => (uint)(Math.Clamp(double.IsFinite(millions) ? millions : 60, .01, 4000) * 1_000_000);

    static async Task<string> Command(Player player, IReadOnlyList<string> args, BearerChannel channel, IModContext mod)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return "Not now.";
        string word = args.Count > 0 ? args[0].ToLowerInvariant() : "";
        switch (word)
        {
            case "": return FreeCell(player, 40) is { } at ? await Arena.Call(player, at) : "There is no room for him here.";
            case "floor": return Proof.Floor(player, mod.Lifetime, line => Arena.Log(line));
            case "light": return Proof.Light(player, channel, mod.Lifetime, line => Arena.Log(line));
            case "flame": return Proof.Flame(player, mod.Lifetime, line => Arena.Log(line));
            case "stop": return await Arena.Stop(player);
            case "slow": return await Arena.Command(player, (a, _) => (a.Slow = !a.Slow) ? "Half as fast." : "At full speed.");
            case "only": return await Arena.Command(player, (_, f) => { f.Passive = true; return "He waits for your orders. /bearer fight lets him go."; });
            case "change": return await Arena.Command(player, (_, f) => { f.ChangeNow(); return "He changes."; });
            case "joined": return await Arena.Command(player, (_, f) => { f.Join(); return "The doll sits on his shoulders."; });
            case "fight": return await Arena.Command(player, (_, f) => { f.Passive = false; return "He fights."; });
            case "life":
                return args.Count > 1 && double.TryParse(args[1], System.Globalization.CultureInfo.InvariantCulture, out double millions) && millions > 0
                    ? await Arena.Command(player, (a, _) => a.SetLife(LifeOf(millions))) : "How many millions? /bearer life 60";
        }
        if (!Enum.TryParse(word, true, out Attack attack) || attack == Attack.None || char.IsDigit(word[0])) return Usage;
        return await Arena.Command(player, (_, f) => { if (attack is Attack.Scream or Attack.Dance or Attack.Leash or Attack.Puppet or Attack.Web) f.Join(); f.Begin(attack); return $"{attack}."; });
    }

    /// <summary>Tells the server about the row the client has. Null when all went well, else what is wrong.</summary>
    internal static string? Register(string owner)
    {
        ContentRowMap? map;
        try { map = ContentRowMap.Load(); }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return $"The client's list of added rows cannot be read: {e.Message}";
        }
        foreach (var (key, name) in new[] { (RowKey, BearerId), (JoinedKey, JoinedId) })
            if (Register(owner, map, key, name) is { } wrong) return wrong;
        return null;
    }

    static string? Register(string owner, ContentRowMap? map, string key, string name)
    {
        if (map?.Find("MonsterVarieties", key) is not { Hash16: { } hash } row)
            return "The Hollow Bearer is not in the client's tables. Install the mod with the game closed, then restart the server.";
        if (Game.Monsters.Find(StockId) is not { } stock || stock.Id != StockId)
            return $"The monster he is made from ({StockId}) is missing.";
        MonsterCatalog.RegisterOverlay(owner, stock with
        {
            Row = row.RowIndex,
            Id = name,
            Name = "The Hollow Bearer",
            Hash16 = hash,
            TimingFrom = stock.Id,
            GrantedEffects = [MeleeAtAnimationSpeedUnique],
            // As HollowBearer.ot: a stock monster and the large life bar, in the order the client reads them.
            Components = [.. stock.ComponentsOrBase, "StateMachine"],
            StateMachine = new([0, 0, 0], 0, ["boss_life_bar", "disable_life_bar", "global_first_aggro"]),
            BossHealthBar = true,
            MovementSpeed = 48,
            AttackMs = CutsMs,
            AttackRange = 20,
            DamageMultiplier = 150,
            TakeHitClips = [],            // no blow breaks into his movements
            CorpseUnblockDelayMs = DeathMs,
        });
        SkillCatalog.RegisterMonsterClips(owner, name, "Melee",
            [new SkillCatalog.MonsterClipContact("cuts", (int)Clip.Cuts, CutsMs, CutsContactMs, null)]);
        return null;
    }

    static (int X, int Y)? FreeCell(Player player, double away)
    {
        var (px, py) = player.Walk.Position(Game.AreaTime(player));
        var (x0, y0) = ((double)px, (double)py);
        for (double r = away; r >= 8; r -= 3)
            for (int k = 0; k < 16; k++)
            {
                double a = Math.Tau * k / 16;
                int x = (int)Math.Round(x0 + Math.Cos(a) * r), y = (int)Math.Round(y0 + Math.Sin(a) * r);
                if (player.Layout.WalkableFor(x, y, 0) && !player.Barrier.Contains((x, y))) return (x, y);
            }
        return null;
    }
}
