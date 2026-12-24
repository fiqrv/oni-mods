using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BlueprintMod
{
    public class BlueprintModMain : KMod.UserMod2
    {
        public static string ModPath;

        public override void OnLoad(Harmony harmony)
        {
            ModPath = path;
            base.OnLoad(harmony);
            Debug.Log("[BlueprintMod] Loaded. Blueprints folder: " + BlueprintStore.Folder);
        }
    }

    [HarmonyPatch(typeof(PlayerController), "OnPrefabInit")]
    public static class PlayerController_OnPrefabInit_Patch
    {
        public static void Postfix(PlayerController __instance)
        {
            try { AddTools(__instance); }
            catch (System.Exception e) { Debug.LogWarning("[BlueprintMod] Could not add blueprint tools: " + e); }
        }

        private static void AddTools(PlayerController __instance)
        {
            // Borrow the dig tool's box graphics, cursor and area label so ours look native.
            DragTool template = __instance.tools.OfType<DigTool>().FirstOrDefault()
                ?? __instance.tools.OfType<DragTool>().FirstOrDefault();
            if (template == null)
            {
                Debug.LogWarning("[BlueprintMod] No drag tool found to copy visuals from; tools not added.");
                return;
            }
            var t = Traverse.Create(template);
            var areaVisualizer = t.Field("areaVisualizer").GetValue<GameObject>();
            var areaText = t.Field("areaVisualizerTextPrefab").GetValue<GameObject>();
            var boxCursor = t.Field("boxCursor").GetValue<Texture2D>();
            var cursor = t.Field("cursor").GetValue<Texture2D>();

            var tools = new List<InterfaceTool>(__instance.tools);

            var copyGo = new GameObject("BlueprintCopyTool");
            copyGo.SetActive(false);
            copyGo.transform.SetParent(__instance.gameObject.transform);
            var copy = copyGo.AddComponent<BlueprintCopyTool>();
            var ct = Traverse.Create(copy);
            ct.Field("areaVisualizer").SetValue(areaVisualizer);
            ct.Field("areaVisualizerTextPrefab").SetValue(areaText);
            ct.Field("boxCursor").SetValue(boxCursor);
            ct.Field("cursor").SetValue(cursor);
            ct.Field("areaColour").SetValue((Color32)new Color(0.35f, 0.75f, 1f, 0.5f));
            copy.visualizer = template.visualizer;
            copyGo.SetActive(true);
            copyGo.SetActive(false);
            tools.Add(copy);

            PastePanel.TitleFontHint = areaText != null ? areaText.GetComponentInChildren<LocText>(true)?.font : null;
            BlueprintPasteTool.AreaTemplate = areaVisualizer;
            BlueprintPasteTool.TextTemplate = areaText;
            var pasteGo = new GameObject("BlueprintPasteTool");
            pasteGo.SetActive(false);
            pasteGo.transform.SetParent(__instance.gameObject.transform);
            var paste = pasteGo.AddComponent<BlueprintPasteTool>();
            Traverse.Create(paste).Field("cursor").SetValue(cursor);
            pasteGo.SetActive(true);
            pasteGo.SetActive(false);
            tools.Add(paste);

            __instance.tools = tools.ToArray();
            __instance.gameObject.AddComponent<HotkeyListener>();
        }
    }

    [HarmonyPatch(typeof(Game), "DestroyInstances")]
    public static class Game_DestroyInstances_Patch
    {
        public static void Postfix()
        {
            BlueprintCopyTool.Instance = null;
            BlueprintPasteTool.Instance = null;
            BlueprintPasteTool.AreaTemplate = BlueprintPasteTool.TextTemplate = null;
            MaterialPlan.ForgetWorld();
        }
    }

    /// <summary>
    /// The tool bar checks every button's hotkey on each key press, and fails on buttons without one
    /// (Action.NumActions is past the end of its list). Such a button can't match any key.
    /// Checks the list's real length, because other mods make it longer to add their own hotkeys.
    /// </summary>
    [HarmonyPatch(typeof(KButtonEvent), nameof(KButtonEvent.IsAction))]
    public static class KButtonEvent_IsAction_Patch
    {
        public static bool Prefix(Action action, bool[] ___mIsAction, ref bool __result)
        {
            if (___mIsAction == null || (int)action < ___mIsAction.Length)
                return true;
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// While a tool is selected, the tool bar also compares key bindings. For a button without a hotkey the game
    /// logs an error and uses its first binding, Escape, instead.
    /// </summary>
    [HarmonyPatch(typeof(GameInputMapping), nameof(GameInputMapping.CompareActionKeyCodes))]
    public static class GameInputMapping_CompareActionKeyCodes_Patch
    {
        public static bool Prefix(Action a, Action b, ref bool __result)
        {
            if (a != Action.NumActions && b != Action.NumActions)
                return true;
            __result = false;
            return false;
        }
    }
}
