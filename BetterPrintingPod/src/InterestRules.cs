using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using TUNING;

namespace BetterPrintingPod
{
    /// <summary>Which interests a duplicant may have, and changing them. Like the game: 1 to 3, none for bionics.</summary>
    internal static class InterestRules
    {
        private static int Max => DUPLICANTSTATS.APTITUDE_ATTRIBUTE_BONUSES.Length;

        public static List<SkillGroup> Current(MinionStartingStats stats) => stats.skillAptitudes.Keys.ToList();
        public static bool CanAdd(MinionStartingStats stats) => stats.skillAptitudes.Count < Max;
        public static bool CanRemove(MinionStartingStats stats) => stats.skillAptitudes.Count > 1;

        public static List<SkillGroup> Options(MinionStartingStats stats)
        {
            var blocked = stats.Traits
                .Select(t => DUPLICANTSTATS.GetTraitVal(t.Id).mutuallyExclusiveAptitudes)
                .Where(list => list != null)
                .SelectMany(list => list)
                .ToList();
            return Db.Get().SkillGroups.resources
                .Where(g => g.allowAsAptitude && !stats.skillAptitudes.ContainsKey(g) && !blocked.Contains(g.IdHash))
                .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public static void Replace(MinionStartingStats stats, int index, SkillGroup group)
        {
            var groups = Current(stats);
            groups[index] = group;
            Set(stats, groups, -1);
        }

        public static void Add(MinionStartingStats stats, SkillGroup group)
        {
            var groups = Current(stats);
            groups.Add(group);
            Set(stats, groups, -1);
        }

        public static void Remove(MinionStartingStats stats, int index)
        {
            var groups = Current(stats);
            groups.RemoveAt(index);
            Set(stats, groups, index);
        }

        public static string Attribute(SkillGroup group) => group.relevantAttributes[0].Id;

        private static void Set(MinionStartingStats stats, List<SkillGroup> groups, int removed)
        {
            InterestMath.Update(stats.StartingLevels, Current(stats).Select(Attribute).ToList(),
                groups.Select(Attribute).ToList(), removed, DUPLICANTSTATS.APTITUDE_ATTRIBUTE_BONUSES);
            stats.skillAptitudes.Clear();
            foreach (var g in groups)
                stats.skillAptitudes.Add(g, DUPLICANTSTATS.APTITUDE_BONUS);
        }
    }
}
