using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlueprintMod
{
    /// <summary>
    /// The paste tool's side panel, built from Unity UI in the game's own canvas and fonts,
    /// coloured like ONI's windows (plum header, navy body, plum buttons).
    /// Sits on the left side of the screen; drag the header to move it.
    /// </summary>
    internal class PastePanel
    {
        private static readonly Color Plum = Hex(0x7F3D5E);
        private static readonly Color PlumHover = Hex(0x9B5079);
        private static readonly Color PlumPressed = Hex(0x5E2C45);
        private static readonly Color Navy = Hex(0x3A3E55);
        private static readonly Color NavyDark = Hex(0x2E3146);
        private static readonly Color Dim = new Color(0.76f, 0.78f, 0.86f);
        private static readonly Color Warn = new Color(1f, 0.58f, 0.52f);
        private static readonly Color Swapped = new Color(0.62f, 0.88f, 1f);

        // Left edge, a little above the middle: clear of the top-left cycle/notification area,
        // the build category bar at the bottom, and the right-hand sidebar and tool bar.
        private static readonly Vector2 DefaultPosition = new Vector2(16f, 60f);
        private static Vector2? savedPosition; // where the player dragged it, for this game session

        /// <summary>The game's title font (VITALS, OVERLAYS...). Set from the area label prefab by the patch.</summary>
        internal static TMP_FontAsset TitleFontHint;

        public System.Action OnPrev, OnNext, OnClose, OnRename, OnDelete;
        private static readonly Color Danger = Hex(0xA8324A);
        public System.Action<MaterialGroup, int> OnPick;

        private GameObject root;
        private RectTransform materialList;
        private TextMeshProUGUI nameText, detailText, statusText, deleteLabel;
        private TMP_FontAsset bodyFont, titleFont;

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        public void Show(bool show)
        {
            if (show && root == null)
                Build();
            if (root != null)
                root.SetActive(show);
        }

        public void SetBlueprint(string name, string detail)
        {
            if (nameText != null) nameText.text = name;
            if (detailText != null) detailText.text = detail;
        }

        public void SetDeleteConfirm(bool confirming)
        {
            if (deleteLabel != null)
                deleteLabel.text = confirming ? "CONFIRM DELETE?" : "DELETE";
        }

        public void SetStatus(string text, bool warn = false)
        {
            if (statusText == null)
                return;
            statusText.text = text;
            statusText.color = warn ? Warn : Color.white;
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void SetMaterials(Blueprint bp, List<MaterialGroup> groups)
        {
            if (materialList == null)
                return;
            for (int i = materialList.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(materialList.GetChild(i).gameObject);

            if (groups.Count == 0)
            {
                Label(materialList, "No materials needed", 14, Dim);
                return;
            }
            foreach (var g in groups)
            {
                if (g.Candidates.Count == 0)
                    continue;
                var row = Row(materialList, NavyDark);
                var group = g;
                Button(row, "<", 26, 26, () => OnPick?.Invoke(group, group.Choice - 1));
                var col = Column(row);
                string from = MaterialPlan.Name(g.Original), to = MaterialPlan.Name(g.Chosen);
                Label(col, (g.Chosen == g.Original ? to : $"{from} → {to}") + $"  ×{g.Count}", 15,
                    g.Short ? Warn : (g.Chosen == g.Original ? Color.white : Swapped), title: true);
                Label(col, SupplyLine(g), 12, Dim);
                Button(row, ">", 26, 26, () => OnPick?.Invoke(group, group.Choice + 1));
            }
        }

        private static string SupplyLine(MaterialGroup g)
        {
            var s = g.ChosenSupply;
            return s.InGround > 0f && s.Stored < g.Needed
                ? $"{GameUtil.GetFormattedMass(s.Stored)} stored, {GameUtil.GetFormattedMass(s.InGround)} in ground"
                : $"{GameUtil.GetFormattedMass(s.Stored)} stored";
        }

        // ---- fonts ----

        private void FindFonts()
        {
            bodyFont = Localization.FontAsset;
            if (bodyFont == null)
            {
                var any = UnityEngine.Object.FindFirstObjectByType<LocText>();
                if (any != null) bodyFont = any.font;
            }

            TMP_FontAsset[] all = new TMP_FontAsset[0];
            try { all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>(); } catch (Exception) { }
            if (!loggedFonts)
            {
                loggedFonts = true;
                Debug.Log("[BlueprintMod] Loaded fonts: " + string.Join(", ", all.Select(f => f.name).Distinct().ToArray()));
            }
            titleFont = all.FirstOrDefault(f => f.name.IndexOf("graystroke", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? TitleFontHint
                ?? bodyFont;
        }

        private static bool loggedFonts;

        // ---- construction ----

        private void Build()
        {
            var canvas = GameScreenManager.Instance != null ? GameScreenManager.Instance.ssOverlayCanvas : null;
            if (canvas == null)
                return;
            FindFonts();

            root = new GameObject("BlueprintPastePanel", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = savedPosition ?? DefaultPosition;
            rt.sizeDelta = new Vector2(400f, 0f);
            root.AddComponent<Image>().color = Navy;
            var v = root.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            root.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Header bar: plum, title, close button. Drag it to move the panel.
            var header = Row(root.transform, Plum, 12, 6, 6, 6);
            header.GetComponent<LayoutElement>().minHeight = 40f;
            var drag = header.gameObject.AddComponent<DragHandle>();
            drag.Target = rt;
            drag.OnMoved = p => savedPosition = p;
            var title = Label(header, "PASTE BLUEPRINT", 20, Color.white, title: true);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Button(header, "X", 28, 28, () => OnClose?.Invoke(), PlumPressed);

            // Body
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(root.transform, false);
            var bv = body.AddComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(12, 12, 10, 12);
            bv.spacing = 6f;
            bv.childControlWidth = bv.childControlHeight = true;
            bv.childForceExpandWidth = true;
            bv.childForceExpandHeight = false;

            Label(body.transform, "BLUEPRINT", 14, Dim, title: true);
            var bpRow = Row(body.transform, NavyDark);
            Button(bpRow, "<", 26, 26, () => OnPrev?.Invoke());
            var bpCol = Column(bpRow);
            nameText = Label(bpCol, "", 17, Color.white, title: true);
            detailText = Label(bpCol, "", 12, Dim);
            Button(bpRow, ">", 26, 26, () => OnNext?.Invoke());

            var manage = Row(body.transform, Navy, 0, 0, 0, 0);
            manage.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(manage, false);
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1;
            Button(manage, "RENAME", 96, 26, () => OnRename?.Invoke());
            deleteLabel = Button(manage, "DELETE", 150, 26, () => OnDelete?.Invoke(), Danger);

            Label(body.transform, "MATERIALS", 14, Dim, title: true);
            var list = new GameObject("Materials", typeof(RectTransform));
            list.transform.SetParent(body.transform, false);
            var lv = list.AddComponent<VerticalLayoutGroup>();
            lv.spacing = 4f;
            lv.childControlWidth = lv.childControlHeight = true;
            lv.childForceExpandWidth = true;
            lv.childForceExpandHeight = false;
            materialList = (RectTransform)list.transform;

            statusText = Label(body.transform, "", 15, Color.white, title: true);
            statusText.gameObject.SetActive(false);
            Label(body.transform,
                "Left-click the map to place. Red: not enough stored on this world yet, dupes build once it's dug. Drag the title bar to move this panel. Esc or right-click to stop.",
                12, Dim);
        }

        private static Transform Row(Transform parent, Color colour, int left = 4, int right = 4, int top = 3, int bottom = 3)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = colour;
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(left, right, top, bottom);
            h.spacing = 6f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            go.AddComponent<LayoutElement>();
            return go.transform;
        }

        private static Transform Column(Transform parent)
        {
            var go = new GameObject("Column", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = 0f;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            go.AddComponent<LayoutElement>().flexibleWidth = 1;
            return go.transform;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color colour, bool title = false)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            var f = title ? titleFont : bodyFont;
            if (f != null) t.font = f;
            t.fontSize = size;
            t.color = colour;
            t.richText = true;
            t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = text;
            return t;
        }

        private TextMeshProUGUI Button(Transform parent, string text, float w, float h, System.Action onClick, Color? normal = null)
        {
            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Color.white;
            var b = go.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.normalColor = normal ?? Plum;
            c.highlightedColor = PlumHover;
            c.pressedColor = PlumPressed;
            c.selectedColor = normal ?? Plum;
            c.colorMultiplier = 1f;
            b.colors = c;
            b.onClick.AddListener(() =>
            {
                KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click"));
                onClick();
            });
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = w;
            le.minHeight = le.preferredHeight = h;

            var label = Label(go.transform, text, 16, Color.white, title: true);
            label.alignment = TextAlignmentOptions.Center;
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            return label;
        }
    }

    /// <summary>Lets the player drag the panel around by its header.</summary>
    internal class DragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public RectTransform Target;
        public System.Action<Vector2> OnMoved;
        private Canvas canvas;

        public void OnBeginDrag(PointerEventData eventData)
        {
            canvas = Target != null ? Target.GetComponentInParent<Canvas>() : null;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Target == null)
                return;
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            Target.anchoredPosition += eventData.delta / scale;
            OnMoved?.Invoke(Target.anchoredPosition);
        }
    }
}
