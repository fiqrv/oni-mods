using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace BetterPrintingPod
{
    /// <summary>
    /// Switches a card between a standard and a bionic duplicant. Each personality is tied to one of the two, so
    /// this rolls a different duplicant the game's own way. Switching back returns the earlier one, edits included.
    /// </summary>
    internal static class ModelSwitch
    {
        private static readonly AccessTools.FieldRef<CharacterContainer, List<Tag>> PermittedModels =
            AccessTools.FieldRefAccess<CharacterContainer, List<Tag>>("permittedModels");
        private static readonly Func<CharacterContainer, bool> IsInvalid =
            AccessTools.MethodDelegate<Func<CharacterContainer, bool>>(AccessTools.Method(typeof(CharacterContainer), "IsCharacterInvalid"));

        /// <summary>The duplicant each one was switched from. Keyed by duplicant, so a reroll starts afresh.</summary>
        private static readonly ConditionalWeakTable<MinionStartingStats, MinionStartingStats> counterpart =
            new ConditionalWeakTable<MinionStartingStats, MinionStartingStats>();

        /// <summary>
        /// Printing Pod only: the new-colony screen has the game's own type dropdown. Also needs duplicants of both
        /// kinds in this save (bionics come with the Bionic Booster Pack).
        /// </summary>
        public static bool Available(CharacterSelectionController controller)
        {
            if (controller.IsStarterMinion)
                return false;
            var all = Db.Get().Personalities.GetAll(true, false);
            return Game.IsDlcActiveForCurrentSave(DlcManager.DLC3_ID)
                && all.Exists(p => p.model == GameTags.Minions.Models.Bionic)
                && all.Exists(p => p.model == GameTags.Minions.Models.Standard);
        }

        public static void To(CharacterContainer card, CharacterSelectionController controller, Tag model)
        {
            var from = card.Stats;
            if (from.personality.model == model)
                return;
            bool selected = controller.IsSelected(from);

            bool restored = false;
            if (counterpart.TryGetValue(from, out var earlier))
            {
                card.SetMinion(earlier);
                restored = !IsInvalid(card); // another card may have rolled the same duplicant since
            }
            if (!restored)
                Roll(card, controller, model);

            if (card.Stats != from)
            {
                Pair(from, card.Stats);
                Pair(card.Stats, from);
            }
            if (selected)
                card.SelectDeliverable(); // both ways of changing the duplicant drop the selection
        }

        private static void Roll(CharacterContainer card, CharacterSelectionController controller, Tag model)
        {
            var permitted = PermittedModels(card);
            PermittedModels(card) = new List<Tag> { model };
            try { card.Reshuffle(controller.IsStarterMinion); }
            finally { PermittedModels(card) = permitted; }
        }

        private static void Pair(MinionStartingStats a, MinionStartingStats b)
        {
            counterpart.Remove(a);
            counterpart.Add(a, b);
        }
    }
}
