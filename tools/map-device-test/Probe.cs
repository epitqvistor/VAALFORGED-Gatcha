using System.Reflection;
/// <summary>Asks the server's own code, for each arena behind the Thresholds: is its ground made, and which bosses does the server put there. Run with the seventh argument "probe", then the areas.</summary>
static class Probe
{
    internal static void Run(Func<string, AreaLayout, uint, Player> make, string[] areas)
    {
        const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var packsOf = typeof(Game).GetMethod("PopulationPacks", any)!; var plan = typeof(Game).GetMethod("PlanPopulation", any)!;
        // "guardians": every arena a call may open, each as it is and with twin bosses.
        bool twins = areas is ["guardians"];
        if (twins) areas = [.. Vaalytics.Mods.MapDevice.Thresholds.All.SelectMany(t => t.Ways).Where(w => w.Guards).SelectMany(w => w.Areas).Distinct().SelectMany(a => new[] { a, a + ":7:2" })];
        foreach (string asked in areas)
        {
            string id = asked.Split(':')[0]; uint seed = asked.Contains(':') ? uint.Parse(asked.Split(':')[1]) : 7; bool two = asked.Split(':').Length > 2;
            try
            {
                if (AreaTransitionCatalog.HashOf(id) is not { } hash) { Console.WriteLine($"probe {id}: no such area"); continue; }
                var watch = System.Diagnostics.Stopwatch.StartNew(); var layout = AreaLayouts.For(hash, seed); var player = make("Probe" + id + seed, layout, seed);
                player.Instance!.OpenedWith(MapDevice.Run.Of(player.Character.Name, new MapDevice.OpenMap(new MapDevice.MapArea(hash, id, id, 16) { Level = 83, IsMapArea = true }, 1, [0, 1, 2, 3, 4, 5], two ? MapMods.None.WithFragmentStats(new Dictionary<uint, int> { [Stat.MapSpawnTwoBosses] = 1 }) : MapMods.None)));
                string who = "no packs";
                if (layout.Walkable is null) who = "NO GROUND";
                else if (packsOf.Invoke(null, [player]) is PackCatalog.AreaPacks packs)
                {
                    object made = plan.Invoke(null, [player, layout, packs])!; var spawns = (List<AreaPopulation.Spawn>)made.GetType().GetProperty("Spawns")!.GetValue(made)!;
                    who = $"should hold {string.Join(",", packs.Bosses.Select(Name))}; {spawns.Count} monsters, " + string.Join(" ", spawns.Where(s => packs.Bosses.Contains(s.Variety)).Select(s => $"[{Name(s.Variety)} at {s.X},{s.Y}]")) + " | notes: " + string.Join(" / ", ((List<string>)made.GetType().GetProperty("Notes")!.GetValue(made)!).Where(n => n.Contains("boss", StringComparison.OrdinalIgnoreCase)).Take(4));
                }
                Console.WriteLine($"probe {asked} ({watch.ElapsedMilliseconds} ms, starts {layout.SpawnX},{layout.SpawnY}): {who}");
            }
            catch (Exception e) { Console.WriteLine($"probe {id}: {(e.InnerException ?? e).GetType().Name}: {(e.InnerException ?? e).Message}"); }
        }
        static string Name(int row) => Game.Monsters.Find(row.ToString()) is { } v ? $"{v.Id.Split('/')[^1]}{(v.Supported ? "" : " UNSUPPORTED")}" : "?" + row;
    }
}
