using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GiantPlanet
{
    /// <summary>
    /// The game runs liquid, gas and heat physics on every discovered planet, even when nobody is there.
    /// This leaves out planets with no duplicants, robots or player-made buildings, the same way the game
    /// already leaves out undiscovered ones. The starting planet, rocket interiors and the planet on screen always run.
    /// </summary>
    [HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
    public static class EmptyPlanets
    {
        // Physics steps between searches for occupied planets: once per second of game time.
        private const int StepsBetweenChecks = 5;

        private static readonly HashSet<int> occupied = new HashSet<int>();
        private static Game checkedGame;
        private static int stepsUntilCheck;
        private static int lastPaused = -1;
        private static bool failed;

        public static void Prefix(float elapsed_seconds, List<Game.SimActiveRegion> activeRegions)
        {
            // World generation also steps the simulation, one planet at a time and without a running game.
            if (failed || !Mod.Settings.PauseEmptyPlanets || activeRegions.Count < 2 || Game.Instance == null || ClusterManager.Instance == null)
                return;
            try
            {
                if (checkedGame != Game.Instance || (elapsed_seconds > 0f && --stepsUntilCheck <= 0))
                {
                    if (checkedGame != Game.Instance)
                        lastPaused = -1;
                    checkedGame = Game.Instance;
                    stepsUntilCheck = StepsBetweenChecks;
                    FindOccupied();
                }

                int paused = 0;
                int activeWorld = ClusterManager.Instance.activeWorldId;
                foreach (WorldContainer world in ClusterManager.Instance.WorldContainers)
                {
                    if (!world.IsDiscovered || world.IsStartWorld || world.IsModuleInterior || world.id == activeWorld || occupied.Contains(world.id))
                        continue;
                    paused += RemoveRegion(activeRegions, world.WorldOffset);
                }

                if (paused != lastPaused)
                {
                    lastPaused = paused;
                    Debug.Log($"[GiantPlanet] Physics paused on {paused} empty planets, running on {activeRegions.Count} others");
                }
            }
            catch (Exception e)
            {
                // Never risk the colony over a speed-up: go back to the game's own behaviour.
                failed = true;
                Debug.LogError($"[GiantPlanet] Pausing empty planets is now off: {e}");
            }
        }

        /// <summary>Takes a planet out of this physics step. The simulation needs at least one region.</summary>
        public static int RemoveRegion(List<Game.SimActiveRegion> regions, Vector2I offset)
        {
            for (int i = 0; i < regions.Count && regions.Count > 1; i++)
            {
                Vector2I corner = regions[i].region.first;
                if (corner.x != offset.x || corner.y != offset.y)
                    continue;
                regions.RemoveAt(i);
                return 1;
            }
            return 0;
        }

        private static void FindOccupied()
        {
            occupied.Clear();
            foreach (MinionIdentity duplicant in Components.LiveMinionIdentities.Items)
                if (duplicant != null)
                    occupied.Add(duplicant.GetMyWorldId());
            foreach (RobotAi.Instance robot in Components.LiveRobotsIdentities.Items)
                if (robot != null && robot.gameObject != null)
                    occupied.Add(robot.gameObject.GetMyWorldId());
            // Ruins placed by world generation have no creation time; anything built in play does, rocket parts included.
            foreach (BuildingComplete building in Components.BuildingCompletes.Items)
                if (building != null && building.creationTime > 0f)
                    occupied.Add(building.GetMyWorldId());
        }
    }
}
