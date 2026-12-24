using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

// usage: WorldGenCheck <gameDir> <scratchDir> <vanilla|mod> <seedCount> [clusterFilter] [mix,fast,start,load,pause,stories,counts,traits] [firstSeed]
// mix: add the DLC fragment planets. fast: skip settling liquids and gases (layout and placement failures still show).
// start: only generate the starting planet.
// load: then load the whole star map into the simulation, as starting the colony does, and time it with every planet active.
// stories: ask for five story traits, as the game usually does.
// counts: average geysers per planet. traits: list the traits each planet can roll by itself.
// pause: also check that planets left out of the physics keep their contents and carry on properly afterwards.
static class Program
{
    static int Main(string[] a)
    {
        string work = Path.GetFullPath(a[1]);
        if (!File.Exists(Path.Combine(work, "ready")))
        {
            Stubber.Prepare(a[0], work);
            File.WriteAllText(Path.Combine(work, "ready"), "");
        }
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            string p = Path.Combine(work, name.Name + ".dll");
            if (name.Name == "GiantPlanet") p = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "GiantPlanet.dll"));
            return File.Exists(p) ? ctx.LoadFromAssemblyPath(p) : null;
        };
        AssemblyLoadContext.Default.ResolvingUnmanagedDll += (asm, name) =>
            name.StartsWith("SimDLL") ? NativeLibrary.Load(Path.Combine(work, "SimDLL.dll")) : IntPtr.Zero;
        return Runner.Run(a);
    }
}

static class Runner
{
    static TextWriter Out;
    static bool pause;

    public static int Run(string[] a)
    {
        Out = Console.Out;
        bool mod = a[2] == "mod";
        int seeds = int.Parse(a[3]);
        string filter = a.Length > 4 ? a[4] : "";
        bool mix = a.Length > 5 && a[5].Contains("mix");
        bool fast = a.Length > 5 && a[5].Contains("fast");
        bool load = a.Length > 5 && a[5].Contains("load");
        pause = a.Length > 5 && a[5].Contains("pause");
        bool startOnly = a.Length > 5 && a[5].Contains("start");
        int first = a.Length > 6 ? int.Parse(a[6]) : 1000;
        var log = new StreamWriter(Path.Combine(Path.GetFullPath(a[1]), $"log-{Environment.ProcessId}.txt")) { AutoFlush = true };
        Console.SetOut(log);

        LocString.CreateLocStringKeys(typeof(STRINGS.UI));
        KSerialization.Manager.Initialize();
        LoadElements();
        if (mod) new HarmonyLib.Harmony("check").PatchAll(typeof(GiantPlanet.PlanetSizer).Assembly);
        ProcGenGame.WorldGen.LoadSettings();
        Klei.GenericGameSettings.instance.devSubworldMixing = Array.Empty<string>();

        var stories = a.Length > 5 && a[5].Contains("stories") ? ((Dictionary<string, ProcGen.WorldTrait>)typeof(ProcGen.SettingsCache).GetField("storyTraits", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Keys.OrderBy(k => k).Take(5).ToList() : new List<string>();
        int failed = 0, total = 0;
        foreach (var kv in ProcGen.SettingsCache.clusterLayouts.clusterCache.OrderBy(k => k.Key))
        {
            var c = kv.Value;
            if (c.clusterCategory == ProcGen.ClusterLayout.ClusterCategory.Special || c.worldPlacements.Count < 2 && filter == "") continue;
            if (filter != "" && !filter.Split(',').Any(f => kv.Key.Contains(f))) continue;
            // Like the game, leave out a DLC pack's own fragment when its own planet is the start.
            Klei.GenericGameSettings.instance.devWorldMixing = !mix ? Array.Empty<string>() : ProcGen.SettingsCache.worldMixingSettings
                .Where(m => !c.HasAnyTags(m.Value.forbiddenClusterTags)).Select(m => m.Key).ToArray();
            if (a.Length > 5 && a[5].Contains("traits"))
            {
                LocString.CreateLocStringKeys(typeof(STRINGS.WORLDS));
                LocString.CreateLocStringKeys(typeof(STRINGS.WORLD_TRAITS));
                var all = ((Dictionary<string, ProcGen.WorldTrait>)typeof(ProcGen.SettingsCache).GetField("worldTraits", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Values.ToList();
                foreach (var p in c.worldPlacements)
                {
                    var w = ProcGen.SettingsCache.worlds.GetWorldData(p.world);
                    string rolls = w.disableWorldTraits ? "none" : string.Join(" + ", w.worldTraitRules.Select(r => $"{r.min}-{r.max}"));
                    // Over many seeds: how often each unwanted or wanted trait shows up, and whether every roll is allowed.
                    int geo = 0, dormant = 0, poor = 0, rich = 0, notAllowed = 0, repeats = 0, rollsMade = 2000; double count = 0;
                    for (int s = 1; s <= rollsMade; s++)
                    {
                        var t = ProcGen.SettingsCache.GetRandomTraits(s, w);
                        if (!t.SequenceEqual(ProcGen.SettingsCache.GetRandomTraits(s, w)) || t.Distinct().Count() != t.Count) repeats++;
                        if (t.Contains("traits/GeoActive")) geo++;
                        if (t.Contains("traits/GeoDormant")) dormant++;
                        if (t.Contains("traits/MetalPoor")) poor++;
                        if (t.Contains("traits/MetalRich")) rich++;
                        if (t.Any(x => x != "traits/GeoActive" && !w.IsValidTrait(all.First(y => y.filePath == x)))) notAllowed++;
                        count += t.Count;
                    }
                    Out.WriteLine($"CHECK {Strings.Get(w.name)}: Geoactive {geo}/{rollsMade}, Geodormant {dormant}, Metal Poor {poor}, Metal Rich {rich}, not allowed {notAllowed}, unstable or repeated {repeats}, average {count / rollsMade:F2} traits");
                    Out.WriteLine($"{Strings.Get(w.name)} | {w.worldsize.x}x{w.worldsize.y} | rolls {rolls} | {string.Join(", ", all.Where(w.IsValidTrait).Select(t => (t.filePath.StartsWith("exp") ? "*" : "") + Strings.Get(t.name)).OrderBy(n => n))}");
                }
                continue;
            }
            int bad = 0, geoactive = 0; string grid = ""; var counts = new Dictionary<string, int>(); string geysers = "", pois = ""; double secs = 0; var why = new List<string>();
            for (int s = first; s < first + seeds; s++)
            {
                var errors = new List<string>();
                var sw = Stopwatch.StartNew();
                ProcGenGame.Cluster cluster = null;
                try
                {
                    cluster = new ProcGenGame.Cluster(kv.Key, s, stories, true, false);
                    if (startOnly) cluster.ShouldSkipWorldCallback = (i, w) => !w.isStartingWorld;
                    cluster.Generate((k, p, st) => true, e => errors.Add(e.exception?.Message ?? e.errorDesc), s, s, s, s, !fast);
                    cluster.Join();
                }
                catch (Exception e) { errors.Add(e.ToString()); }
                secs += sw.Elapsed.TotalSeconds;
                total++;
                if (cluster == null || cluster.Status != ProcGenGame.Cluster.WorldGenStatus.Complete || errors.Count > 0)
                {
                    bad++; failed++;
                    why.Add($"seed {s}: " + (errors.FirstOrDefault() ?? "status " + cluster?.Status));
                }
                else
                {
                    foreach (var w in cluster.worlds.Where(w => w.POISpawners != null))
                    {
                        string key = w.Settings.world.filePath.Split('/').Last();
                        counts[key] = counts.GetValueOrDefault(key) + w.POISpawners.Count(p => p.container.name.Contains("geysers/"));
                        if (w.Settings.GetWorldTraitIDs().Contains("traits/GeoActive")) geoactive++;
                    }
                    grid = $"{cluster.size.x}x{cluster.size.y}";
                    pois = $"{cluster.worlds.Count} planets, {cluster.poiPlacements.Values.Where(p => p.StartsWith("Harvestable")).Distinct().Count()} kinds of harvestable, {cluster.poiPlacements.Count} POIs, tear {cluster.poiPlacements.Values.Contains("TemporalTear")}, Demolior {cluster.worlds.Count(w => w.Settings.world.seasons.Contains("LargeImpactor"))}, teleporters {cluster.worlds.Count(w => w.POISpawners != null && w.POISpawners.Any(p => p.container.name.Contains("warp/receiver")))}";
                    geysers = string.Join(" ", cluster.worlds.Where(w => w.POISpawners != null).Select(w => $"{w.WorldSize.x}x{w.WorldSize.y}:{w.POISpawners.Count(p => p.container.name.Contains("geyser"))}"));
                }
            }
            if (load && bad == 0) Out.WriteLine("      " + LoadAll());
            Out.WriteLine($"{(bad == 0 ? "OK  " : "FAIL")} {kv.Key} {seeds - bad}/{seeds} grid {grid} {secs / seeds:F1}s | star map: {pois} | size:geysers {geysers}");
            if (a.Length > 5 && a[5].Contains("counts")) Out.WriteLine($"      geoactive planets {geoactive}; geysers per map: " + string.Join(" ", counts.Select(c => $"{c.Key}={(double)c.Value / Math.Max(1, seeds - bad):F1}")));
            foreach (string w in why) Out.WriteLine("      " + w.Replace("\n", " "));
        }
        Out.WriteLine($"{(mod ? "mod" : "vanilla")}: {total - failed}/{total} generated");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>The simulation part of SaveLoader.LoadFromWorldGen, then 100 steps.</summary>
    static string LoadAll()
    {
        var reader = new FastReader(File.ReadAllBytes(ProcGenGame.WorldGen.WORLDGEN_SAVE_FILENAME));
        var cluster = ProcGenGame.Cluster.Load(reader);
        var sims = new List<Klei.SimSaveFileStructure>();
        cluster.LoadClusterSim(sims, reader);
        GridSettings.Reset(cluster.size.x, cluster.size.y);
        Sim.SIM_Initialize(Sim.DLL_MessageHandler);
        SimMessages.CreateSimElementsTable(ElementLoader.elements);
        Sim.AllocateCells(cluster.size.x, cluster.size.y);
        SimMessages.DefineWorldOffsets(cluster.worlds.Select(w => new SimMessages.WorldOffsetData {
            worldOffsetX = w.WorldOffset.x, worldOffsetY = w.WorldOffset.y, worldSizeX = w.WorldSize.x, worldSizeY = w.WorldSize.y }).ToList());
        SimMessages.CreateDiseaseTable(ProcGenGame.WorldGen.diseaseStats);
        Sim.HandleMessage(SimMessageHashes.ClearUnoccupiedCells, 0, null);
        foreach (var s in sims)
            if (Sim.Load(new FastReader(s.Sim)) != 0) { Sim.Shutdown(); return "LOAD FAILED"; }
        Sim.Start();
        double Time(IEnumerable<ProcGenGame.WorldGen> active)
        {
            var regions = active.Select(w => new Game.SimActiveRegion { region = new Pair<Vector2I, Vector2I>(w.WorldOffset, w.WorldOffset + w.WorldSize) }).ToList();
            byte[] vis = Enumerable.Repeat(byte.MaxValue, Grid.CellCount).ToArray();
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++)
            {
                SimMessages.NewGameFrame(0.2f, regions);
                Sim.HandleMessage(SimMessageHashes.PrepareGameData, vis.Length, vis);
            }
            return sw.Elapsed.TotalMilliseconds / 100;
        }
        double start = Time(cluster.worlds.Where(w => w.isStartingWorld)), all = Time(cluster.worlds);
        string paused = pause ? "\n      " + CheckPause(cluster) : "";
        Sim.Shutdown();
        return paused.Contains("FAIL") ? "FAIL" + paused : $"loaded {sims.Count}/{cluster.worlds.Count} planets, grid {Grid.CellCount} cells, sim step {start:F1} ms start only, {all:F1} ms all planets{paused}";
    }

    static unsafe string CheckPause(ProcGenGame.Cluster cluster)
    {
        var start = cluster.worlds.First(w => w.isStartingWorld);
        var other = cluster.worlds.First(w => !w.isStartingWorld);
        byte[] vis = Enumerable.Repeat(byte.MaxValue, Grid.CellCount).ToArray();
        var callbacks = new HashSet<int>();
        int emitter = -1;
        Sim.GameDataUpdate* Step(bool pauseOthers)
        {
            var regions = cluster.worlds.Select(w => new Game.SimActiveRegion { region = new Pair<Vector2I, Vector2I>(w.WorldOffset, w.WorldOffset + w.WorldSize) }).ToList();
            if (pauseOthers)
                foreach (var w in cluster.worlds.Where(w => w != start)) GiantPlanet.EmptyPlanets.RemoveRegion(regions, w.WorldOffset);
            if (regions.Count != (pauseOthers ? 1 : cluster.worlds.Count)) throw new Exception("wrong regions");
            SimMessages.NewGameFrame(0.2f, regions);
            var u = (Sim.GameDataUpdate*)(void*)Sim.HandleMessage(SimMessageHashes.PrepareGameData, vis.Length, vis);
            for (int i = 0; i < u->numCallbackInfo; i++) callbacks.Add(u->callbackInfo[i].callbackIdx);
            for (int i = 0; i < u->numComponentStateChangedMessages; i++)
                if (u->componentStateChangedMessages[i].callbackIdx == 7001) emitter = u->componentStateChangedMessages[i].simHandle;
            return u;
        }
        (double mass, double heat, bool sane) Total(Sim.GameDataUpdate* u, ProcGenGame.WorldGen w)
        {
            double m = 0, h = 0; bool sane = true;
            for (int y = 0; y < w.WorldSize.y; y++)
                for (int x = 0; x < w.WorldSize.x; x++)
                {
                    int c = (w.WorldOffset.y + y) * cluster.size.x + w.WorldOffset.x + x;
                    m += u->mass[c]; h += u->mass[c] * (double)u->temperature[c];
                    sane &= float.IsFinite(u->mass[c]) && u->mass[c] >= 0 && float.IsFinite(u->temperature[c]) && u->temperature[c] < 10000;
                }
            return (m, h, sane);
        }
        var problems = new List<string>();
        var before = Total(Step(true), other);
        for (int i = 0; i < 50; i++) Step(true);
        var frozen = Total(Step(true), other);
        if (before != frozen) problems.Add($"paused planet changed: {before} -> {frozen}");

        // Meteors, critters and geysers still act on a paused planet. Their changes must land and be answered.
        var u0 = Step(true);
        int cell = -1;
        for (int y = other.WorldSize.y - 40; y > 20 && cell < 0; y--)
        {
            int c = (other.WorldOffset.y + y) * cluster.size.x + other.WorldOffset.x + other.WorldSize.x / 2;
            if (!ElementLoader.elements[u0->elementIdx[c]].IsSolid) cell = c;
        }
        float had = u0->mass[cell];
        SimMessages.ModifyCell(cell, ElementLoader.GetElementIndex(SimHashes.Sand), 300f, 500f, byte.MaxValue, 0, SimMessages.ReplaceType.Replace, false, 7000);
        SimMessages.AddElementEmitter(1000f, 7001);
        for (int i = 0; i < 5; i++) u0 = Step(true);
        if (!callbacks.Contains(7000)) problems.Add("change on a paused planet was not answered");
        if (u0->mass[cell] != 500f) problems.Add($"change on a paused planet did not land ({had} -> {u0->mass[cell]} kg)");
        if (emitter < 0) problems.Add("geyser could not register");
        double emittedPaused = 0, emittedRunning = 0;
        if (emitter >= 0)
        {
            int vent = cell + 3 * cluster.size.x;
            SimMessages.ModifyElementEmitter(emitter, vent, 4, SimHashes.Oxygen, 1f, 2f, 300f, 1000f, byte.MaxValue, 0);
            var b = Total(Step(true), other);
            for (int i = 0; i < 100; i++) Step(true);
            var c1 = Total(Step(true), other);
            emittedPaused = c1.mass - b.mass;
        }
        // Coming back: switch the planets on and off, as visiting them does.
        var resume = Total(Step(false), other);
        for (int i = 0; i < 100; i++) Step(i / 5 % 2 == 0);
        for (int i = 0; i < 50; i++) Step(false);
        foreach (var w in cluster.worlds)
            if (!Total(Step(false), w).sane) problems.Add($"bad values on {w.Settings.world.filePath}");
        emittedRunning = Total(Step(false), other).mass - resume.mass;
        return (problems.Count == 0 ? "pause OK" : "pause FAIL: " + string.Join("; ", problems)) + $" | vent mass change: {emittedPaused:F1} kg in 20 s paused, {emittedRunning:F1} kg in 30 s after";
    }

    static void LoadElements()
    {
        var tables = new Dictionary<string, SubstanceTable>();
        foreach (string id in DlcManager.RELEASED_VERSIONS)
        {
            var t = (SubstanceTable)RuntimeHelpers.GetUninitializedObject(typeof(SubstanceTable));
            typeof(SubstanceTable).GetField("list", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(t, new List<Substance>());
            tables[id] = t;
        }
        var list = new Hashtable();
        ElementLoader.Load(ref list, tables);
    }
}
