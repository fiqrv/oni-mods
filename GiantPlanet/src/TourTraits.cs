using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProcGen;

namespace GiantPlanet
{
    /// <summary>
    /// Traits on the Grand Tour: every planet is Geoactive, and none is Geodormant or Metal Poor.
    /// The planet's own roll is otherwise untouched, so a colony seed keeps its other traits.
    /// The destination screen and world generation both read traits from here.
    /// </summary>
    [HarmonyPatch(typeof(SettingsCache), nameof(SettingsCache.GetRandomTraits))]
    public static class TourTraits
    {
        private const string Geoactive = "traits/GeoActive";
        private const string Geodormant = "traits/GeoDormant";
        private const string MetalPoor = "traits/MetalPoor";

        public static void Postfix(int seed, ProcGen.World world, List<string> __result, Dictionary<string, WorldTrait> ___worldTraits)
        {
            if (!GrandTour.IsTourWorld(world.filePath))
                return;

            if (Mod.Settings.GrandTourGeoactive)
            {
                // The two are opposites and can't be combined. Only the start can roll Geodormant.
                __result.Remove(Geodormant);
                if (!__result.Contains(Geoactive))
                    __result.Add(Geoactive);
            }

            int slot = Mod.Settings.GrandTourNoMetalPoor ? __result.IndexOf(MetalPoor) : -1;
            if (slot < 0)
                return;
            __result.RemoveAt(slot);
            List<WorldTrait> kept = __result.Select(t => ___worldTraits[t]).ToList();
            List<string> options = ___worldTraits.Values
                .Where(t => t.filePath != MetalPoor && t.filePath != Geodormant && t.filePath != Geoactive
                    && world.IsValidTrait(t) && !kept.Any(k => k.filePath == t.filePath || Conflict(k, t)))
                .Select(t => t.filePath)
                .OrderBy(t => t, System.StringComparer.Ordinal)
                .ToList();
            // Picked from the seed, so the destination screen and the generated planet agree.
            if (options.Count > 0)
                __result.Insert(slot, options[new KRandom(seed).Next(options.Count)]);
        }

        private static bool Conflict(WorldTrait a, WorldTrait b) =>
            a.exclusiveWith.Contains(b.filePath) || b.exclusiveWith.Contains(a.filePath)
            || a.exclusiveWithTags.Any(b.exclusiveWithTags.Contains);
    }
}
