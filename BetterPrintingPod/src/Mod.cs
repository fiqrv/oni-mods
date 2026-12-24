using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace BetterPrintingPod
{
    public sealed class Mod : KMod.UserMod2
    {
        public const int CarePackages = 1;
        public const int Choices = 2; // the rest are duplicants

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            Debug.Log("[BetterPrintingPod] Loaded");
        }
    }

    /// <summary>
    /// The game rolls 1 or 2 care packages, then fills up to 4 choices with duplicants. This makes it 1 package
    /// and fills up to 2 choices, which leaves 1 duplicant. The new-colony screen, and colonies with care packages
    /// switched off, take a branch that sets 3 duplicants and 0 packages; that passes through untouched.
    /// </summary>
    [HarmonyPatch(typeof(CharacterSelectionController), "InitializeContainers")]
    public static class CharacterSelectionController_InitializeContainers_Patch
    {
        public static int PackageCount(int rolled) => rolled > 0 ? Mod.CarePackages : rolled;

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var field = AccessTools.Field(typeof(CharacterSelectionController), "numberOfCarePackageOptions");
            var original = new List<CodeInstruction>(instructions);
            var result = new List<CodeInstruction>();
            int stores = 0, totals = 0;
            foreach (var source in original)
            {
                var ins = new CodeInstruction(source);
                if (ins.StoresField(field))
                {
                    // Take over the store's labels so both branches of the roll reach the call.
                    result.Add(CodeInstruction.Call(typeof(CharacterSelectionController_InitializeContainers_Patch), nameof(PackageCount))
                        .MoveLabelsFrom(ins));
                    stores++;
                }
                else if (ins.LoadsConstant(4)) // "4 - packages"
                {
                    ins.opcode = OpCodes.Ldc_I4;
                    ins.operand = Mod.Choices;
                    totals++;
                }
                result.Add(ins);
            }
            if (stores == 2 && totals == 1)
                return result;
            Debug.LogWarning("[BetterPrintingPod] The Printing Pod code has changed; the game's own mix is used.");
            return original;
        }
    }

    /// <summary>Adds the edit gear next to the rename pencil, on Printing Pod and new-colony duplicants.</summary>
    [HarmonyPatch(typeof(CharacterContainer), "OnSpawn")]
    public static class CharacterContainer_OnSpawn_Patch
    {
        public static void Postfix(CharacterContainer __instance, CharacterSelectionController ___controller)
        {
            if (!(___controller is ImmigrantScreen || ___controller is MinionSelectScreen))
                return;
            try
            {
                var pencil = SelectionCards.Pencil(__instance);
                var pencilRect = (RectTransform)pencil.transform;
                var gear = SelectionCards.AddGear(pencil, pencil.transform.parent, "Edit this duplicant",
                    () => TraitEditor.Open(__instance, ___controller));
                gear.anchoredPosition = pencilRect.anchoredPosition - new Vector2(pencilRect.rect.width + 4f, 0f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BetterPrintingPod] Could not add the edit button: " + e);
            }
        }
    }

    /// <summary>Adds the same gear to the item card. Item cards have no pencil, so it is pinned to the title bar's right end.</summary>
    [HarmonyPatch(typeof(CarePackageContainer), "OnSpawn")]
    public static class CarePackageContainer_OnSpawn_Patch
    {
        public static void Postfix(CarePackageContainer __instance, CharacterSelectionController ___controller, Image ___titleBar)
        {
            if (!(___controller is ImmigrantScreen))
                return;
            try
            {
                var gear = SelectionCards.AddGear(SelectionCards.Pencil(SelectionCards.Template(___controller)), ___titleBar.transform,
                    "Choose another item", () => ItemPicker.Open(__instance, ___controller));
                gear.gameObject.AddOrGet<LayoutElement>().ignoreLayout = true;
                gear.anchorMin = new Vector2(1f, 0f);
                gear.anchorMax = Vector2.one;
                gear.pivot = new Vector2(1f, 0.5f);
                gear.sizeDelta = new Vector2(0f, -6f);
                gear.anchoredPosition = new Vector2(-4f, 0f);
                var square = gear.gameObject.AddOrGet<AspectRatioFitter>();
                square.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
                square.aspectRatio = 1f;
                gear.SetAsLastSibling();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BetterPrintingPod] Could not add the item button: " + e);
            }
        }
    }

    /// <summary>The editors never outlive the selection screen they belong to.</summary>
    [HarmonyPatch(typeof(ImmigrantScreen), "OnShow")]
    public static class ImmigrantScreen_OnShow_Patch
    {
        public static void Postfix(bool show)
        {
            if (!show)
                EditorWindow.CloseCurrent();
        }
    }
}
