using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace BetterPrintingPod
{
    /// <summary>Which care packages can be picked, how they read, and putting one on a card.</summary>
    internal static class ItemRules
    {
        private static readonly AccessTools.FieldRef<Immigration, List<CarePackageInfo>> AllPackages =
            AccessTools.FieldRefAccess<Immigration, List<CarePackageInfo>>("carePackages");
        private static readonly AccessTools.FieldRef<CarePackageContainer, CarePackageInfo> Info =
            AccessTools.FieldRefAccess<CarePackageContainer, CarePackageInfo>("info");
        private static readonly Action<CarePackageContainer> ClearEntryIcons = Method("ClearEntryIcons");
        private static readonly Action<CarePackageContainer> SetAnimator = Method("SetAnimator");
        private static readonly Action<CarePackageContainer> SetInfoText = Method("SetInfoText");

        private static Action<CarePackageContainer> Method(string name) =>
            AccessTools.MethodDelegate<Action<CarePackageContainer>>(AccessTools.Method(typeof(CarePackageContainer), name));

        public static readonly string[] Groups = { "MATERIALS", "FOOD", "SEEDS", "CRITTERS AND EGGS", "OTHER" };

        /// <summary>The packages the game could roll right now (cycle, discoveries and DLC), as in RandomCarePackage.</summary>
        public static List<CarePackageInfo> Available() =>
            AllPackages(Immigration.Instance).Where(p => p.requirement == null || p.requirement()).ToList();

        public static int Group(CarePackageInfo package)
        {
            if (ElementLoader.GetElement(package.id.ToTag()) != null)
                return 0;
            var prefab = Assets.GetPrefab(package.id);
            if (prefab == null)
                return 4;
            if (prefab.GetComponent<PlantableSeed>() != null)
                return 2;
            if (prefab.HasTag(GameTags.Egg) || prefab.GetComponent<CreatureBrain>() != null)
                return 3;
            return IsFood(package) ? 1 : 4;
        }

        private static bool IsFood(CarePackageInfo package)
        {
            var food = EdiblesManager.GetFoodInfo(package.id);
            return food != null && food.CaloriesPerUnit > 0f;
        }

        public static string Name(CarePackageInfo package)
        {
            var element = ElementLoader.GetElement(package.id.ToTag());
            string name = element != null ? element.name : Assets.GetPrefab(package.id)?.GetProperName();
            return STRINGS.UI.StripLinkFormatting(name ?? package.id);
        }

        public static string Quantity(CarePackageInfo package)
        {
            if (ElementLoader.GetElement(package.id.ToTag()) != null)
                return GameUtil.GetFormattedMass(package.quantity);
            return IsFood(package) ? GameUtil.GetFormattedCaloriesForItem(package.id, package.quantity) : "x " + package.quantity;
        }

        public static Tuple<Sprite, Color> Icon(CarePackageInfo package)
        {
            var prefab = Assets.GetPrefab(package.id);
            return Def.GetUISprite(prefab != null ? (object)prefab : ElementLoader.GetElement(package.id.ToTag()));
        }

        /// <summary>Same steps as the game's own roll, with the chosen package. Keeps the card selected if it was.</summary>
        public static void Put(CarePackageContainer card, CharacterSelectionController controller, CarePackageInfo package)
        {
            bool selected = controller.IsSelected(card.carePackageInstanceData);
            if (selected)
                card.DeselectDeliverable();
            Info(card) = package;
            card.carePackageInstanceData = new CarePackageContainer.CarePackageInstanceData
            {
                info = package,
                facadeID = package.facadeID == Immigration.FACADE_SELECT_RANDOM
                    ? Db.GetEquippableFacades().resources.FindAll(f => f.DefID == package.id).GetRandom().Id
                    : package.facadeID
            };
            ClearEntryIcons(card);
            SetAnimator(card);
            SetInfoText(card);
            if (selected)
                card.SelectDeliverable();
        }
    }
}
