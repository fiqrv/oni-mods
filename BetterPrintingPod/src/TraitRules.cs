using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Database;
using HarmonyLib;
using Klei.AI;
using TUNING;

namespace BetterPrintingPod
{
    /// <summary>Which traits a duplicant may have, using the game's own generation rules.</summary>
    internal static class TraitRules
    {
        private delegate bool TraitsExclusive(MinionStartingStats stats, DUPLICANTSTATS.TraitVal trait, List<string> selected);
        private delegate bool AptitudesExclusive(MinionStartingStats stats, DUPLICANTSTATS.TraitVal trait, Dictionary<SkillGroup, float> aptitudes);

        private static readonly TraitsExclusive ConflictsWithTraits = AccessTools.MethodDelegate<TraitsExclusive>(
            AccessTools.Method(typeof(MinionStartingStats), "AreTraitsMutuallyExclusive"));
        private static readonly AptitudesExclusive ConflictsWithInterests = AccessTools.MethodDelegate<AptitudesExclusive>(
            AccessTools.Method(typeof(MinionStartingStats), "AreTraitAndAptitudesExclusive"));

        /// <summary>Traits[0] is the hidden base trait every duplicant of a model has. Never touch it.</summary>
        public const int FirstSlot = 1;

        public static bool IsBionic(MinionStartingStats stats) => stats.personality.model == GameTags.Minions.Models.Bionic;

        /// <summary>Bionics always have one bug and one starting booster, so theirs can only be swapped.</summary>
        public static bool CanAdd(MinionStartingStats stats) => !IsBionic(stats) && stats.Traits.Count <= DUPLICANTSTATS.MAX_TRAITS;
        public static bool CanRemove(MinionStartingStats stats) => !IsBionic(stats);

        /// <summary>Traits each duplicant was rolled with. These stay on offer, so an edit can always be undone.</summary>
        private static readonly ConditionalWeakTable<MinionStartingStats, List<string>> rolled =
            new ConditionalWeakTable<MinionStartingStats, List<string>>();

        public static void Remember(MinionStartingStats stats) =>
            rolled.GetValue(stats, s => s.Traits.Skip(FirstSlot).Select(t => t.Id).ToList());

        /// <summary>Traits that can go in a slot. <paramref name="slot"/> is the one being replaced, or -1 when adding.</summary>
        /// <param name="starter">On the new-colony screen the game leaves out traits that stop digging or building.</param>
        public static List<Trait> Options(MinionStartingStats stats, bool positive, int slot, bool starter)
        {
            var kept = stats.Traits.Where((t, i) => i != slot).Select(t => t.Id).ToList();
            var replaced = slot >= FirstSlot ? stats.Traits[slot] : null;
            if (IsBionic(stats))
                return Allowed(stats, positive ? DUPLICANTSTATS.BIONICUPGRADETRAITS : DUPLICANTSTATS.BIONICBUGTRAITS, kept, replaced);

            var own = rolled.TryGetValue(stats, out var ids) ? ids : new List<string>();
            // Some personalities come with a trait of their own that the random lists leave out.
            var pool = (positive ? DUPLICANTSTATS.GOODTRAITS : DUPLICANTSTATS.BADTRAITS)
                .Where(v => !v.doNotGenerateTrait && !own.Contains(v.id))
                .Concat(own.Select(DUPLICANTSTATS.GetTraitVal));
            return Allowed(stats, pool, kept, replaced)
                .Where(t => t.PositiveTrait == positive && (!starter || t.ValidStarterTrait || own.Contains(t.Id)))
                .ToList();
        }

        /// <summary>Bionics have their own fixed stress reaction, so this is for standard duplicants only.</summary>
        public static List<Trait> StressOptions(MinionStartingStats stats) =>
            Allowed(stats, DUPLICANTSTATS.STRESSTRAITS, stats.Traits.Select(t => t.Id).ToList(), stats.stressTrait);

        /// <summary>The Bionic Booster Pack responses are made for bionics; the others are for standard duplicants.</summary>
        public static List<Trait> JoyOptions(MinionStartingStats stats) =>
            Allowed(stats, DUPLICANTSTATS.JOYTRAITS.Where(v => IsBionic(stats) == (v.requiredDlcIds != null && v.requiredDlcIds.Contains(DlcManager.DLC3_ID))),
                stats.Traits.Select(t => t.Id).ToList(), stats.joyTrait);

        private static List<Trait> Allowed(MinionStartingStats stats, IEnumerable<DUPLICANTSTATS.TraitVal> pool, List<string> kept, Trait replaced)
        {
            return pool
                .Where(v => v.id != DUPLICANTSTATS.INVALID_TRAIT_VAL.id
                    && !kept.Contains(v.id)
                    && v.id != replaced?.Id
                    && Game.IsCorrectDlcActiveForCurrentSave(v)
                    && !ConflictsWithInterests(stats, v, stats.skillAptitudes)
                    && !ConflictsWithTraits(stats, v, kept))
                .Select(v => Db.Get().traits.TryGet(v.id))
                .Where(t => t != null)
                .OrderBy(t => t.GetName(), StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
