using System;
using System.Collections;
using HarmonyLib;

namespace BetterPrintingPod
{
    /// <summary>
    /// Redraws a duplicant's card after its traits changed. Same steps as the game's SetMinion, minus the
    /// parts that would drop the player's selection and the outfit they picked.
    /// </summary>
    internal static class CardRefresh
    {
        private static readonly AccessTools.FieldRef<CharacterContainer, KBatchedAnimController> Anim =
            AccessTools.FieldRefAccess<CharacterContainer, KBatchedAnimController>("animController");
        private static readonly Action<CharacterContainer> SetAnimator =
            AccessTools.MethodDelegate<Action<CharacterContainer>>(AccessTools.Method(typeof(CharacterContainer), "SetAnimator"));
        private static readonly Action<CharacterContainer> SetInfoText =
            AccessTools.MethodDelegate<Action<CharacterContainer>>(AccessTools.Method(typeof(CharacterContainer), "SetInfoText"));
        private static readonly Func<CharacterContainer, IEnumerator> SetAttributes =
            AccessTools.MethodDelegate<Func<CharacterContainer, IEnumerator>>(AccessTools.Method(typeof(CharacterContainer), "SetAttributes"));

        public static void Run(CharacterContainer card, CharacterSelectionController controller)
        {
            if (Anim(card) != null)
            {
                UnityEngine.Object.Destroy(Anim(card).gameObject);
                Anim(card) = null;
            }
            SetAnimator(card);
            SetInfoText(card);
            card.StartCoroutine(SetAttributes(card));
            if (controller.IsSelected(card.Stats))
                Anim(card).Play("cheer_loop", KAnim.PlayMode.Loop);
        }
    }
}
