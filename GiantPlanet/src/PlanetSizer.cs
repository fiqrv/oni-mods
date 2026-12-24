using System.Collections.Generic;
using HarmonyLib;
using ProcGen;
using UnityEngine;

namespace GiantPlanet
{
    public static class PlanetSizer
    {
        /// <summary>The Classic style starting planet in Spaced Out!.</summary>
        public const int ClassicWidth = 240;
        public const int ClassicHeight = 380;

        // The game parses these settings from text.
        private const string StartLayoutSpacing = "24";

        private const string MixingTag = "Mixing";

        public static void Apply(Settings settings)
        {
            var starts = new HashSet<string>();
            var others = new HashSet<string>();
            foreach (ClusterLayout cluster in SettingsCache.clusterLayouts.clusterCache.Values)
            {
                // The Lab scenarios are hand-tuned oddities; leave them as they are.
                if (cluster.clusterCategory == ClusterLayout.ClusterCategory.Special)
                    continue;
                for (int i = 0; i < cluster.worldPlacements.Count; i++)
                    (i == cluster.startWorldIndex ? starts : others).Add(cluster.worldPlacements[i].world);
            }

            int resized = 0;
            foreach (KeyValuePair<string, ProcGen.World> entry in SettingsCache.worlds.worldCache)
            {
                // The Grand Tour's copies are meant to keep the normal sizes.
                if (GrandTour.IsTourWorld(entry.Key))
                    continue;
                ProcGen.World world = entry.Value;
                Vector2I size = world.worldsize;
                Vector2I target;
                if (starts.Contains(entry.Key))
                    target = new Vector2I(
                        Scale(Mathf.Max(size.x, ClassicWidth), settings.StartingPlanetScale),
                        Scale(Mathf.Max(size.y, ClassicHeight), settings.StartingPlanetScale));
                else if (others.Contains(entry.Key))
                    target = new Vector2I(Scale(size.x, settings.OtherPlanetScale), Scale(size.y, settings.OtherPlanetScale));
                else if (world.worldTags != null && world.worldTags.Contains(MixingTag))
                    target = new Vector2I(Scale(size.x, settings.DlcFragmentScale), Scale(size.y, settings.DlcFragmentScale));
                else
                    continue;

                if (target.x == size.x && target.y == size.y)
                    continue;
                Resize(world, size, target);
                if (starts.Contains(entry.Key))
                    WidenStartLayout(world);
                resized++;
                Debug.Log($"[GiantPlanet] {entry.Key}: {size.x}x{size.y} -> {target.x}x{target.y}");
            }
            Debug.Log($"[GiantPlanet] Resized {resized} planets for new colonies");
        }

        private static int Scale(int value, float scale) => Mathf.RoundToInt(value * scale);

        /// <summary>
        /// The layout spacing of small starts leaves too little room in the start biome once the planet grows,
        /// so the game can fail to place its guaranteed buildings (Aquatic failed about 1 time in 3).
        /// Classic starts use a wider spacing for the same reason.
        /// </summary>
        private static void WidenStartLayout(ProcGen.World world)
        {
            Dictionary<string, object> data = world.defaultsOverrides?.data;
            if (data == null)
                return;
            data["OverworldDensityMin"] = StartLayoutSpacing;
            data["OverworldDensityMax"] = StartLayoutSpacing;
        }

        private static void Resize(ProcGen.World world, Vector2I from, Vector2I to)
        {
            float area = (float)(to.x * to.y) / (from.x * from.y);
            var edit = Traverse.Create(world);
            edit.Property("worldsize").SetValue(to);
            // World traits (geodes, volcanoes and so on) are placed in proportion to planet size.
            edit.Property("worldTraitScale").SetValue(world.worldTraitScale * area);

            // More room, more geysers, but in step with width rather than area so big planets are not
            // swamped with them. Only optional, repeatable rolls are raised: the game skips
            // those when there is no space, so they cannot make world generation fail.
            float length = Mathf.Sqrt(area);
            foreach (ProcGen.World.TemplateSpawnRules rule in world.worldTemplateRules)
                if (rule.allowDuplicates && !rule.IsGuaranteeRule())
                    Traverse.Create(rule).Property("times").SetValue(Mathf.RoundToInt(rule.times * length));
        }
    }
}
