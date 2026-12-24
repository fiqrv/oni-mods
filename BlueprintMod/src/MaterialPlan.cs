using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlueprintMod
{
    /// <summary>All uses of one saved material that can be swapped together.</summary>
    internal class MaterialGroup
    {
        public Tag Original;
        public string Category;
        public int Count;      // buildings
        public float Needed;   // kg
        public List<Tag> Candidates = new List<Tag>();
        public List<Supply> Supplies = new List<Supply>();
        public int Choice = -1;

        public string Key => Original.Name + "|" + Category;
        public Tag Chosen => Choice >= 0 ? Candidates[Choice] : Original;
        public Supply ChosenSupply => Choice >= 0 ? Supplies[Choice] : new Supply();
        public bool Short => ChosenSupply.Stored < Needed;
    }

    /// <summary>Works out which material each building of a blueprint gets on the current world.</summary>
    internal static class MaterialPlan
    {
        // Manual picks per blueprint file, kept until the game is closed.
        private static readonly Dictionary<string, Dictionary<string, Tag>> picks = new Dictionary<string, Dictionary<string, Tag>>();

        public static string Name(Tag material) => material.ProperNameStripLink();

        public static void Remember(Blueprint bp, MaterialGroup group, int choice)
        {
            group.Choice = MaterialPick.Wrap(choice, group.Candidates.Count);
            if (!picks.TryGetValue(bp.FilePath, out var forBlueprint))
                picks[bp.FilePath] = forBlueprint = new Dictionary<string, Tag>();
            forBlueprint[group.Key] = group.Chosen;
        }

        public static void Renamed(string oldPath, string newPath)
        {
            if (oldPath != newPath && picks.TryGetValue(oldPath, out var forBlueprint))
            {
                picks.Remove(oldPath);
                picks[newPath] = forBlueprint;
            }
        }

        public static List<MaterialGroup> Build(Blueprint bp)
        {
            var groups = new Dictionary<string, MaterialGroup>();
            foreach (var b in bp.Buildings)
            {
                var def = Assets.GetBuildingDef(b.Id);
                if (def == null)
                    continue;
                for (int i = 0; i < b.Materials.Count && i < def.MaterialCategory.Length; i++)
                {
                    string key = new Tag(b.Materials[i]).Name + "|" + def.MaterialCategory[i];
                    if (!groups.TryGetValue(key, out var group))
                        groups[key] = group = new MaterialGroup { Original = new Tag(b.Materials[i]), Category = def.MaterialCategory[i] };
                    group.Count++;
                    group.Needed += def.Mass[i];
                }
            }

            var world = ClusterManager.Instance.activeWorld;
            var ground = InGround(world);
            picks.TryGetValue(bp.FilePath, out var chosen);
            foreach (var group in groups.Values)
            {
                group.Candidates = MaterialSelector.GetValidMaterials(new Tag(group.Category)).Distinct().ToList();
                foreach (var tag in group.Candidates)
                {
                    ground.TryGetValue(tag, out float mass);
                    group.Supplies.Add(new Supply(world.worldInventory.GetAmount(tag, false), mass));
                }
                int picked = chosen != null && chosen.TryGetValue(group.Key, out var tagPicked) ? group.Candidates.IndexOf(tagPicked) : -1;
                group.Choice = picked >= 0
                    ? picked
                    : MaterialPick.Choose(group.Supplies, group.Candidates.IndexOf(group.Original), group.Needed);
            }
            return groups.Values.ToList();
        }

        public static List<Tag> MaterialsFor(BlueprintBuilding b, BuildingDef def, List<MaterialGroup> groups)
        {
            var result = new List<Tag>();
            for (int i = 0; i < def.MaterialCategory.Length; i++)
            {
                if (i >= b.Materials.Count)
                {
                    result.Add(def.DefaultElements()[i]);
                    continue;
                }
                var saved = new Tag(b.Materials[i]);
                var group = groups.FirstOrDefault(g => g.Original == saved && g.Category == def.MaterialCategory[i]);
                result.Add(group != null ? group.Chosen : saved);
            }
            return result;
        }

        private static Dictionary<Tag, float> groundCache;
        private static int groundWorld = -1;
        private static float groundTime;

        public static void ForgetWorld() => groundCache = null;

        /// <summary>Natural tiles in the uncovered part of a world. Scanning takes a moment, so it is reused for a few seconds.</summary>
        private static Dictionary<Tag, float> InGround(WorldContainer world)
        {
            if (groundCache != null && groundWorld == world.id && Time.unscaledTime - groundTime < 10f)
                return groundCache;
            var found = new Dictionary<Tag, float>();
            for (int y = world.WorldOffset.y; y < world.WorldOffset.y + world.WorldSize.y; y++)
            {
                for (int x = world.WorldOffset.x; x < world.WorldOffset.x + world.WorldSize.x; x++)
                {
                    int cell = Grid.XYToCell(x, y);
                    if (!Grid.IsValidCell(cell) || !Grid.IsVisible(cell) || !Grid.Solid[cell] || Grid.Foundation[cell])
                        continue;
                    var tag = Grid.Element[cell].tag;
                    found.TryGetValue(tag, out float mass);
                    found[tag] = mass + Grid.Mass[cell];
                }
            }
            groundCache = found;
            groundWorld = world.id;
            groundTime = Time.unscaledTime;
            return found;
        }
    }
}
