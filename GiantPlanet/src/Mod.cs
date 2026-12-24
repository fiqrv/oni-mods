using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using KMod;
using Newtonsoft.Json;
using ProcGen;
using UnityEngine;

namespace GiantPlanet
{
    public class Settings
    {
        /// <summary>Extra multiplier for the starting planet, on top of making it at least Classic size (240 x 380).</summary>
        public float StartingPlanetScale = 1f;

        /// <summary>Width and height multiplier for the DLC fragment planets (Ceres, Relica, Marinea).</summary>
        public float DlcFragmentScale = 2f;

        /// <summary>Width and height multiplier for every other planet on the star map.</summary>
        public float OtherPlanetScale = 1.5f;

        /// <summary>Stop liquid, gas and heat physics on discovered planets with no duplicants, robots or buildings.</summary>
        public bool PauseEmptyPlanets = true;

        /// <summary>Give every Marinea Grand Tour planet the Geoactive trait on top of its own traits.</summary>
        public bool GrandTourGeoactive = true;

        /// <summary>Swap Metal Poor on Marinea Grand Tour planets for another trait the planet can roll.</summary>
        public bool GrandTourNoMetalPoor = true;
    }

    public sealed class Mod : UserMod2
    {
        public static Settings Settings { get; private set; } = new Settings();

        public override void OnLoad(Harmony harmony)
        {
            Settings = LoadSettings(path);
            base.OnLoad(harmony);
            Debug.Log($"[GiantPlanet] Loaded: starting planet x{Settings.StartingPlanetScale} (at least {PlanetSizer.ClassicWidth}x{PlanetSizer.ClassicHeight}), DLC fragments x{Settings.DlcFragmentScale}, other planets x{Settings.OtherPlanetScale}, pause empty planets {Settings.PauseEmptyPlanets}");
        }

        private static Settings LoadSettings(string modFolder)
        {
            string file = System.IO.Path.Combine(modFolder, "config.json");
            var settings = new Settings();
            try
            {
                if (File.Exists(file))
                    settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(file)) ?? new Settings();
                // Also adds settings that are new since the file was written.
                File.WriteAllText(file, JsonConvert.SerializeObject(settings, Formatting.Indented));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GiantPlanet] Could not read {file}, using defaults: {e.Message}");
                settings = new Settings();
            }
            settings.StartingPlanetScale = Mathf.Clamp(settings.StartingPlanetScale, 1f, 1.5f);
            settings.DlcFragmentScale = Mathf.Clamp(settings.DlcFragmentScale, 1f, 3f);
            settings.OtherPlanetScale = Mathf.Clamp(settings.OtherPlanetScale, 1f, 2f);
            return settings;
        }
    }

    /// <summary>
    /// The game reads every planet definition once and generates new colonies from that cache.
    /// A saved colony keeps its own size in the save file, so it is not affected.
    /// </summary>
    [HarmonyPatch(typeof(SettingsCache), nameof(SettingsCache.LoadFiles), new[] { typeof(List<Klei.YamlIO.Error>) })]
    public static class SettingsCache_LoadFiles_Patch
    {
        public static void Postfix(bool __result)
        {
            // False means the cache was already filled, so the planets are already resized.
            if (!__result)
                return;
            try
            {
                bool tour = GrandTour.CopyWorlds();
                PlanetSizer.Apply(Mod.Settings);
                if (tour)
                    GrandTour.AddCluster();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GiantPlanet] Could not resize the planets: {e}");
            }
        }
    }
}
