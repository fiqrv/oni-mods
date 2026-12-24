using System;
using UnityEngine;

namespace BlueprintMod
{
    /// <summary>Drag a box, type a name, get a blueprint file.</summary>
    public class BlueprintCopyTool : DragTool
    {
        public static BlueprintCopyTool Instance;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Instance = this;
        }

        protected override void OnDragTool(int cell, int distFromOrigin) { }

        protected override void OnDragComplete(Vector3 cursorDown, Vector3 cursorUp)
        {
            try
            {
                Grid.PosToXY(cursorDown, out int x1, out int y1);
                Grid.PosToXY(cursorUp, out int x2, out int y2);
                var bp = BlueprintOps.Capture(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
                if (bp == null)
                {
                    Notice.Show("No buildings in the box", cursorUp);
                    return;
                }
                NameDialog.Ask("Blueprint " + System.DateTime.Now.ToString("yyyy-MM-dd HHmm"), name =>
                {
                    bp.Name = name;
                    BlueprintStore.Save(bp);
                    Notice.Show($"Saved {bp.Name} ({bp.Buildings.Count} buildings)", cursorUp);
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BlueprintMod] Save failed: " + e);
                Notice.Show("Save failed (details in Player.log)", cursorUp);
            }
        }
    }

    internal static class Notice
    {
        public static void Show(string text, Vector3 position)
        {
            if (PopFXManager.Instance != null)
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Plus, text, null, position, 3f);
        }
    }

    /// <summary>The game's own "save as" box.</summary>
    internal static class NameDialog
    {
        public static void Ask(string suggestion, System.Action<string> onName)
        {
            var dialog = Util.KInstantiateUI<FileNameDialog>(ScreenPrefabs.Instance.FileNameDialog.gameObject,
                GameScreenManager.Instance.ssOverlayCanvas.gameObject, true);
            dialog.onConfirm = text =>
            {
                try
                {
                    // The dialog is made for save games and adds their extension.
                    if (text.EndsWith(".sav", StringComparison.OrdinalIgnoreCase))
                        text = text.Substring(0, text.Length - 4);
                    if (text.Trim().Length > 0)
                        onName(text.Trim());
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[BlueprintMod] Could not use that name: " + e);
                }
            };
            dialog.SetTextAndSelect(suggestion);
        }
    }

    /// <summary>Ctrl+Shift+C and Ctrl+Shift+V.</summary>
    internal class HotkeyListener : MonoBehaviour
    {
        /// <summary>A text box has the keyboard. (The game has its own global EventSystem class, hence the full name.)</summary>
        internal static bool Typing
        {
            get
            {
                var events = UnityEngine.EventSystems.EventSystem.current;
                var focused = events != null ? events.currentSelectedGameObject : null;
                return focused != null && focused.GetComponent<TMPro.TMP_InputField>() != null;
            }
        }

        private void Update()
        {
            bool copy = Input.GetKeyDown(KeyCode.C), paste = Input.GetKeyDown(KeyCode.V);
            if (!copy && !paste)
                return;
            if (!(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                || !(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
                return;
            if (Typing)
                return;
            var tool = copy ? (InterfaceTool)BlueprintCopyTool.Instance : BlueprintPasteTool.Instance;
            if (tool != null && PlayerController.Instance != null)
                PlayerController.Instance.ActivateTool(tool);
        }
    }
}
