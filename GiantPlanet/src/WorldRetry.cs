using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Klei;
using ProcGen;
using ProcGenGame;

namespace GiantPlanet
{
    /// <summary>
    /// The game gives up on a whole colony when one planet can't fit its guaranteed parts. That is rare for one planet,
    /// but with 29 it stopped about half of all seeds. For the Grand Tour's planets, this tries the planet
    /// again with another seed instead. The new seeds come from the old one, so a colony seed always gives the same map.
    /// </summary>
    public static class WorldRetry
    {
        private const int MaxAttempts = 25;
        private const int SeedStep = 7919;

        private sealed class State
        {
            public int Attempt;
            public int WorldSeed, LayoutSeed, TerrainSeed, NoiseSeed;
            public List<WorldTrait> Stories;
        }

        private static readonly ConditionalWeakTable<WorldGen, State> states = new ConditionalWeakTable<WorldGen, State>();

        [ThreadStatic] private static bool running;
        [ThreadStatic] private static bool quiet;

        private static bool Applies(WorldGen world) => !running && !world.isRunningDebugGen && GrandTour.IsTourWorld(world.Settings.world.filePath);

        private static bool Generate(WorldGen world, State state)
        {
            for (; state.Attempt < MaxAttempts; state.Attempt++)
            {
                if (state.Attempt > 0)
                    StartOver(world, state);
                if (Try(world, state, world.GenerateOffline))
                    return true;
            }
            return false;
        }

        private static bool Try(WorldGen world, State state, Func<bool> step)
        {
            // The last attempt reports its failure the way the game always does.
            bool last = state.Attempt == MaxAttempts - 1;
            var callback = Traverse.Create(world).Field<WorldGen.OfflineCallbackFunction>("successCallbackFn");
            WorldGen.OfflineCallbackFunction original = callback.Value;
            running = true;
            quiet = !last;
            if (!last)
                callback.Value = (text, percent, stage) => stage == WorldGenProgressStages.Stages.Failure || original(text, percent, stage);
            try
            {
                return step();
            }
            finally
            {
                callback.Value = original;
                running = false;
                quiet = false;
            }
        }

        /// <summary>Puts the planet back to how the cluster set it up, keeping its place, traits and biome mixing.</summary>
        private static void StartOver(WorldGen world, State state)
        {
            Data old = world.data;
            var fresh = new Data
            {
                chunkEdgeSize = old.chunkEdgeSize,
                clusterLocation = old.clusterLocation,
                gameSpawnData = new GameSpawnData(),
            };
            Traverse.Create(world).Property("data").SetValue(fresh);
            world.SetWorldSize(old.world.size.x, old.world.size.y);
            world.SetPosition(old.world.offset);
            world.SetHiddenYOffset(old.world.hiddenY);
            world.ClearClaimedCells();
            world.claimedPOICells.Clear();
            world.POIBounds = new List<UnityEngine.RectInt>();
            world.POISpawners = null;
            world.Settings.SetStoryTraitCandidates(new List<WorldTrait>(state.Stories));
            BackwallManager.Clear();

            int shift = state.Attempt * SeedStep;
            world.InitRandom(state.WorldSeed + shift, state.LayoutSeed + shift, state.TerrainSeed + shift, state.NoiseSeed + shift);
            Debug.Log($"[GiantPlanet] {world.Settings.world.filePath} did not fit, trying again ({state.Attempt + 1})");
        }

        [HarmonyPatch(typeof(WorldGen), nameof(WorldGen.GenerateOffline))]
        public static class GenerateOffline_Patch
        {
            public static bool Prefix(WorldGen __instance, ref bool __result)
            {
                if (!Applies(__instance))
                    return true;
                Data data = __instance.data;
                var state = new State
                {
                    WorldSeed = data.globalWorldSeed,
                    LayoutSeed = data.globalWorldLayoutSeed,
                    TerrainSeed = data.globalTerrainSeed,
                    NoiseSeed = data.globalNoiseSeed,
                    Stories = new List<WorldTrait>(__instance.Settings.GetStoryTraitCandiates()),
                };
                states.Remove(__instance);
                states.Add(__instance, state);
                __result = Generate(__instance, state);
                return false;
            }
        }

        [HarmonyPatch(typeof(WorldGen), nameof(WorldGen.RenderOffline))]
        public static class RenderOffline_Patch
        {
            public static bool Prefix(WorldGen __instance, bool doSettle, uint simSeed, BinaryWriter writer, ref WorldgenSimData simData,
                int baseId, ref List<WorldTrait> placedStoryTraits, bool isStartingWorld, ref bool __result)
            {
                if (!Applies(__instance) || !states.TryGetValue(__instance, out State state))
                    return true;
                while (true)
                {
                    WorldgenSimData cells = simData;
                    var stories = new List<WorldTrait>();
                    // Failures come before the planet is written out, so nothing half done reaches the save.
                    __result = Try(__instance, state, () => __instance.RenderOffline(doSettle, simSeed, writer, ref cells, baseId, ref stories, isStartingWorld));
                    simData = cells;
                    placedStoryTraits = stories;
                    if (__result || ++state.Attempt >= MaxAttempts || !Generate(__instance, state))
                        return false;
                    __instance.FinalizeStartLocation();
                }
            }
        }

        [HarmonyPatch(typeof(WorldGen), nameof(WorldGen.ReportWorldGenError))]
        public static class ReportWorldGenError_Patch
        {
            public static bool Prefix(Exception e)
            {
                if (quiet)
                    Debug.Log($"[GiantPlanet] {e.Message}");
                return !quiet;
            }
        }

        [HarmonyPatch(typeof(WorldGenLogger), nameof(WorldGenLogger.LogException))]
        public static class LogException_Patch
        {
            public static bool Prefix() => !quiet;
        }
    }
}
