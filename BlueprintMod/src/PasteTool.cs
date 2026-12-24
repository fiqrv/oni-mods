using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlueprintMod
{
    /// <summary>A box the size of the blueprint follows the cursor; left-click places build orders.</summary>
    public class BlueprintPasteTool : InterfaceTool
    {
        public static BlueprintPasteTool Instance;
        internal static GameObject AreaTemplate, TextTemplate;

        private const float ConfirmSeconds = 3f, RefreshSeconds = 2f;

        private readonly PastePanel panel = new PastePanel();
        private List<Blueprint> blueprints = new List<Blueprint>();
        private List<MaterialGroup> groups = new List<MaterialGroup>();
        private int index;
        private float confirmUntil, nextRefresh;
        private bool active;
        private GameObject box, label;
        private int cornerX, cornerY;

        private Blueprint Current => index >= 0 && index < blueprints.Count ? blueprints[index] : null;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Instance = this;
            panel.OnPrev = () => Guard("switch", () => Select(index - 1));
            panel.OnNext = () => Guard("switch", () => Select(index + 1));
            panel.OnClose = Close;
            panel.OnRename = () => Guard("rename", Rename);
            panel.OnDelete = () => Guard("delete", Delete);
            panel.OnPick = (group, choice) => Guard("material", () =>
            {
                MaterialPlan.Remember(Current, group, choice);
                panel.SetMaterials(Current, groups);
            });
        }

        protected override void OnActivateTool()
        {
            base.OnActivateTool();
            active = true;
            Guard("open", () =>
            {
                string last = Current?.FilePath;
                blueprints = BlueprintStore.LoadAll();
                if (blueprints.Count == 0)
                {
                    NothingSaved();
                    return;
                }
                panel.Show(true);
                panel.SetStatus(null);
                Select(Math.Max(0, blueprints.FindIndex(b => b.FilePath == last)));
            });
        }

        protected override void OnDeactivateTool(InterfaceTool new_tool)
        {
            active = false;
            panel.Show(false);
            DestroyBox();
            base.OnDeactivateTool(new_tool);
        }

        private void NothingSaved()
        {
            Notice.Show("No blueprints saved", PlayerController.GetCursorPos(KInputManager.GetMousePos()));
            // Not from inside the activation itself. The UI scheduler also runs while the game is paused.
            UIScheduler.Instance.ScheduleNextFrame("BlueprintPasteClose", _ => Close());
        }

        private static void Close()
        {
            if (PlayerController.Instance != null && PlayerController.Instance.ActiveTool == Instance)
                SelectTool.Instance.Activate();
        }

        private void Select(int i)
        {
            index = MaterialPick.Wrap(i, blueprints.Count);
            CancelConfirm();
            var bp = Current;
            panel.SetBlueprint(bp.Name, $"{index + 1} of {blueprints.Count} · {bp.Width}×{bp.Height} · {bp.Buildings.Count} buildings");
            RefreshMaterials();
            BuildBox();
            MoveBox(PlayerController.GetCursorPos(KInputManager.GetMousePos()));
        }

        private void RefreshMaterials()
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            groups = MaterialPlan.Build(Current);
            panel.SetMaterials(Current, groups);
        }

        private void Rename()
        {
            CancelConfirm();
            var bp = Current;
            NameDialog.Ask(bp.Name, name =>
            {
                string old = bp.FilePath;
                BlueprintStore.Rename(bp, name);
                MaterialPlan.Renamed(old, bp.FilePath);
                if (active)
                    Select(blueprints.IndexOf(bp));
            });
        }

        private void Delete()
        {
            if (Time.unscaledTime > confirmUntil)
            {
                confirmUntil = Time.unscaledTime + ConfirmSeconds;
                panel.SetDeleteConfirm(true);
                return;
            }
            CancelConfirm();
            string name = Current.Name;
            BlueprintStore.Delete(Current);
            blueprints.RemoveAt(index);
            if (blueprints.Count == 0)
            {
                NothingSaved();
                return;
            }
            Select(index);
            panel.SetStatus("Deleted " + name);
        }

        private void CancelConfirm()
        {
            confirmUntil = 0f;
            panel.SetDeleteConfirm(false);
        }

        private void Update()
        {
            if (!active || Current == null)
                return;
            Guard("update", () =>
            {
                if (confirmUntil > 0f && Time.unscaledTime > confirmUntil)
                    CancelConfirm();
                if (HotkeyListener.Typing)
                    return;
                if (Input.GetKeyDown(KeyCode.LeftBracket))
                    Select(index - 1);
                else if (Input.GetKeyDown(KeyCode.RightBracket))
                    Select(index + 1);
                else if (Time.unscaledTime > nextRefresh && !Input.GetMouseButton(0)) // rebuilding under a press would eat the click
                    RefreshMaterials();
            });
        }

        public override void OnMouseMove(Vector3 cursorPos)
        {
            base.OnMouseMove(cursorPos);
            Guard("move", () => MoveBox(cursorPos));
        }

        public override void OnLeftClickDown(Vector3 cursor_pos)
        {
            if (Current == null || (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                return;
            try
            {
                MoveBox(cursor_pos);
                RefreshMaterials();
                var result = BlueprintOps.Paste(Current, cornerX, cornerY, groups);
                panel.SetStatus(result.ToString(), result.Placed == 0);
                PlaySound(GlobalAssets.GetSound(result.Placed > 0 ? "HUD_Click" : "Negative"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BlueprintMod] Paste failed: " + e);
                panel.SetStatus("Paste failed (details in Player.log)", true);
            }
        }

        // ---- the box ----

        private void BuildBox()
        {
            DestroyBox();
            if (AreaTemplate == null || Current == null)
                return;
            box = Util.KInstantiate(AreaTemplate, gameObject, "BlueprintPasteBox");
            var sprite = box.GetComponent<SpriteRenderer>();
            sprite.size = new Vector2(Current.Width, Current.Height);
            sprite.color = new Color(0.35f, 0.75f, 1f, 0.5f);
            box.SetActive(true);
            if (TextTemplate == null)
                return;
            label = Util.KInstantiateUI(TextTemplate, GameScreenManager.Instance.worldSpaceCanvas, true);
            var text = label.GetComponentInChildren<LocText>();
            text.text = Current.Name;
            text.fontSize *= 0.5f;
        }

        private void MoveBox(Vector3 cursor)
        {
            if (Current == null)
                return;
            Grid.PosToXY(cursor, out int x, out int y);
            cornerX = x - Current.Width / 2;
            cornerY = y - Current.Height / 2;
            float z = Grid.GetLayerZ(Grid.SceneLayer.FXFront2);
            var centre = new Vector3(cornerX + Current.Width / 2f, cornerY + Current.Height / 2f, z);
            if (box != null)
                box.transform.SetPosition(centre);
            if (label != null)
                label.transform.SetPosition(new Vector3(centre.x, cornerY + Current.Height + 0.4f, z));
        }

        private void DestroyBox()
        {
            if (box != null) Destroy(box);
            if (label != null) Destroy(label);
            box = label = null;
        }

        private static void Guard(string what, System.Action action)
        {
            try { action(); }
            catch (Exception e) { Debug.LogWarning($"[BlueprintMod] Paste panel, {what}: {e}"); }
        }
    }
}
