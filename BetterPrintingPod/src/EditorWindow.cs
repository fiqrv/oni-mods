using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterPrintingPod
{
    /// <summary>A modal window over the selection screen, with the building blocks both editors use. One is open at a time.</summary>
    internal abstract class EditorWindow : KScreen
    {
        protected static readonly Color Plum = Hex(0x7F3D5E);
        protected static readonly Color PlumHover = Hex(0x9B5079);
        protected static readonly Color PlumPressed = Hex(0x5E2C45);
        protected static readonly Color Navy = Hex(0x3A3E55);
        protected static readonly Color NavyDark = Hex(0x2E3146);
        protected static readonly Color NavyHover = Hex(0x4A5070);
        protected static readonly Color Dim = new Color(0.76f, 0.78f, 0.86f);

        private static EditorWindow current;

        protected CharacterSelectionController controller;
        protected KScrollRect scroll;
        private TMP_FontAsset titleFont, bodyFont;

        /// <summary>Fills the window. Runs before it is shown.</summary>
        protected abstract void Build();

        /// <summary>Runs once the window is on screen.</summary>
        protected virtual void Opened() { }

        protected static void Open<T>(CharacterSelectionController controller, Action<T> setup) where T : EditorWindow
        {
            CloseCurrent();
            var go = new GameObject("BetterPrintingPod" + typeof(T).Name, typeof(RectTransform));
            go.SetActive(false);
            go.layer = controller.gameObject.layer;
            go.transform.SetParent(controller.transform, false);
            go.transform.SetAsLastSibling();
            var window = go.AddComponent<T>();
            window.controller = controller;
            setup(window);
            current = window;
            try
            {
                var template = Traverse.Create(SelectionCards.Template(controller));
                window.titleFont = template.Field("traitHeaderLabel").GetValue<LocText>()?.font;
                window.bodyFont = template.Field("description").GetValue<LocText>()?.font ?? window.titleFont;
                window.Build();
                window.Activate();
                // Item pictures on care packages have their own sorted canvas; draw above them.
                // Only takes effect on an active object, so it comes after Activate.
                var canvas = go.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 100;
                window.Opened();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BetterPrintingPod] Could not open " + typeof(T).Name + ": " + e);
                CloseCurrent();
            }
        }

        public static void CloseCurrent()
        {
            var window = current;
            current = null;
            if (window == null)
                return;
            if (window.IsActive())
                window.Deactivate();
            else
                Destroy(window.gameObject);
        }

        // Above the selection screen (100), so Esc closes only this window.
        public override float GetSortKey() => 200f;
        public override bool IsModal() => true;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape) || e.TryConsume(Action.MouseRight))
                CloseCurrent();
            e.Consumed = true;
        }

        public override void OnKeyUp(KButtonEvent e) => e.Consumed = true;

        /// <summary>Dimmed backdrop, centred panel, and a title bar. Returns the panel.</summary>
        protected RectTransform Frame(string closeText, out TextMeshProUGUI title)
        {
            gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
            gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch((RectTransform)transform);
            gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f); // also blocks clicks behind

            var panel = Child("Panel", transform);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(860f, 700f);
            panel.gameObject.AddComponent<Image>().color = Navy;
            Vertical(panel, 0f, new RectOffset(0, 0, 0, 0));

            var header = Row(panel);
            header.gameObject.AddComponent<Image>().color = Plum;
            header.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(12, 6, 6, 6);
            title = Label(header, "", 20, Color.white);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            TextButton(header, closeText, 90, 30, CloseCurrent, PlumPressed);
            return panel;
        }

        /// <summary>A scrolling list that fills the space left in its parent. Returns where the rows go.</summary>
        protected RectTransform BuildScroll(Transform parent)
        {
            const float barWidth = 10f;
            var area = Child("Scroll", parent);
            var size = area.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 0f;
            size.flexibleHeight = 1f;

            var viewport = Child("Viewport", area);
            Stretch(viewport);
            viewport.offsetMax = new Vector2(-barWidth - 6f, 0f);
            viewport.gameObject.AddComponent<Image>().color = Color.clear; // catches the wheel between rows
            viewport.gameObject.AddComponent<RectMask2D>();

            var list = Child("Content", viewport);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1f);
            list.sizeDelta = Vector2.zero;
            Vertical(list, 4f, new RectOffset(0, 0, 0, 0));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var track = Child("Scrollbar", area);
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = Vector2.one;
            track.pivot = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(barWidth, 0f);
            track.gameObject.AddComponent<Image>().color = NavyDark;
            var handle = Child("Handle", track);
            Stretch(handle);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Dim;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.targetGraphic = handleImage;
            bar.handleRect = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;

            scroll = area.gameObject.AddComponent<KScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.verticalScrollbar = bar;
            return list;
        }

        protected static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        protected static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false); // Destroy waits until end of frame; leave the layout now
                Destroy(child);
            }
        }

        protected static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        protected static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        protected static void Vertical(Transform target, float spacing, RectOffset padding)
        {
            var v = target.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
        }

        protected static RectTransform Row(Transform parent)
        {
            var row = Child("Row", parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 4f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return row;
        }

        protected static Button Clickable(GameObject go, System.Action onClick, Color normal, Color hover)
        {
            var image = go.AddComponent<Image>();
            image.color = Color.white;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = normal;
            colours.highlightedColor = hover;
            colours.pressedColor = PlumPressed;
            colours.colorMultiplier = 1f;
            button.colors = colours;
            button.onClick.AddListener(() =>
            {
                KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click"));
                onClick();
            });
            return button;
        }

        /// <summary>A wide clickable row that stacks whatever labels are put in it.</summary>
        protected static Transform RowButton(Transform parent, System.Action onClick, Color normal, Color hover)
        {
            var row = Child("Option", parent);
            Clickable(row.gameObject, onClick, normal, hover);
            Vertical(row, 2f, new RectOffset(10, 10, 6, 6));
            row.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return row;
        }

        protected void TextButton(Transform parent, string text, float width, float height, System.Action onClick, Color? normal = null)
        {
            var rect = Child("Button", parent);
            Clickable(rect.gameObject, onClick, normal ?? Plum, PlumHover);
            var size = rect.gameObject.AddComponent<LayoutElement>();
            if (width > 0f)
                size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = height;
            var label = Label(rect, text, 16, Color.white);
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform);
        }

        protected TextMeshProUGUI Label(Transform parent, string text, float size, Color colour, bool body = false)
        {
            var label = Child("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            var font = body ? bodyFont : titleFont;
            if (font != null)
                label.font = font;
            label.fontSize = size;
            label.color = colour;
            label.richText = true;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.text = text;
            return label;
        }
    }
}
