using System;
using System.IO;
using HarmonyLib;
using KMod;
using Newtonsoft.Json;
using UnityEngine;

namespace BiggerZoomOut
{
    public class Settings
    {
        /// <summary>Largest camera orthographic size the player can zoom out to. The game's own limit is 20.</summary>
        public float MaxZoomOut = 60f;
    }

    public sealed class Mod : UserMod2
    {
        public const float GameDefaultMax = 20f;
        public const float HardCap = 400f;

        public static float MaxZoomOut { get; private set; } = 60f;

        public override void OnLoad(Harmony harmony)
        {
            LoadSettings(path);
            base.OnLoad(harmony);
            Debug.Log($"[BiggerZoomOut] Loaded, max zoom out = {MaxZoomOut}");
        }

        private static void LoadSettings(string modFolder)
        {
            string file = Path.Combine(modFolder, "config.json");
            var settings = new Settings();
            try
            {
                if (File.Exists(file))
                    settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(file)) ?? new Settings();
                else
                    File.WriteAllText(file, JsonConvert.SerializeObject(settings, Formatting.Indented));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BiggerZoomOut] Could not read {file}, using defaults: {e.Message}");
                settings = new Settings();
            }
            MaxZoomOut = Mathf.Clamp(settings.MaxZoomOut, GameDefaultMax, HardCap);
        }
    }

    /// <summary>
    /// The game resets the zoom limit to 20 after story sequences (and sets 40 for the
    /// new-colony intro). Any "normal" limit of 20 or more is raised to ours; the smaller
    /// limits that cinematics set on purpose are left alone.
    /// </summary>
    [HarmonyPatch(typeof(CameraController), nameof(CameraController.SetMaxOrthographicSize))]
    public static class CameraController_SetMaxOrthographicSize_Patch
    {
        public static void Prefix(ref float size)
        {
            if (size >= Mod.GameDefaultMax)
                size = Mathf.Max(size, Mod.MaxZoomOut);
        }
    }

    /// <summary>
    /// Raise the limit right after the camera is created, before OnSpawn restores the
    /// saved zoom (which is clamped to the limit), so a far-out zoom survives a reload.
    /// </summary>
    [HarmonyPatch(typeof(CameraController), "OnPrefabInit")]
    public static class CameraController_OnPrefabInit_Patch
    {
        public static void Postfix(CameraController __instance)
        {
            __instance.SetMaxOrthographicSize(Mod.GameDefaultMax);
        }
    }
}
