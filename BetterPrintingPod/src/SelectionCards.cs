using System;
using HarmonyLib;
using UnityEngine;

namespace BetterPrintingPod
{
    /// <summary>Gear buttons for the cards, copied from the game's own rename pencil so they look and sound the same.</summary>
    internal static class SelectionCards
    {
        private static readonly AccessTools.FieldRef<CharacterSelectionController, CharacterContainer> ContainerPrefab =
            AccessTools.FieldRefAccess<CharacterSelectionController, CharacterContainer>("containerPrefab");
        private static readonly AccessTools.FieldRef<CharacterContainer, EditableTitleBar> TitleBar =
            AccessTools.FieldRefAccess<CharacterContainer, EditableTitleBar>("characterNameTitle");

        /// <summary>The duplicant card the screen makes its cards from. Never shown, so only read or copy from it.</summary>
        public static CharacterContainer Template(CharacterSelectionController controller) => ContainerPrefab(controller);

        public static GameObject Pencil(CharacterContainer card) => TitleBar(card).editNameButton.gameObject;

        public static RectTransform AddGear(GameObject pencil, Transform parent, string tooltip, System.Action onClick)
        {
            var gear = Util.KInstantiateUI(pencil, parent.gameObject, true);
            gear.name = "BetterPrintingPodGear";
            var icon = gear.transform.Find("Image")?.GetComponent<KImage>();
            if (icon != null)
                icon.sprite = Assets.GetSprite("icon_gear");
            gear.GetComponent<ToolTip>()?.SetSimpleTooltip(tooltip);
            gear.GetComponent<KButton>().onClick += onClick;
            return (RectTransform)gear.transform;
        }
    }
}
