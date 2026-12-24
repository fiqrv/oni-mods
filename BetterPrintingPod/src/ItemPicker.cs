using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterPrintingPod
{
    /// <summary>Lists every item the Printing Pod could offer right now. Clicking one puts it on the card.</summary>
    internal sealed class ItemPicker : EditorWindow
    {
        private const int Columns = 4;

        private CarePackageContainer card;

        public static void Open(CarePackageContainer card, CharacterSelectionController controller)
        {
            if (card.Info != null)
                Open<ItemPicker>(controller, picker => picker.card = card);
        }

        protected override void Build()
        {
            var panel = Frame("CANCEL", out var title);
            title.text = "CHOOSE AN ITEM";
            var body = Child("Body", panel);
            body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            Vertical(body, 0f, new RectOffset(12, 12, 12, 12));
            var list = BuildScroll(body);

            foreach (var group in ItemRules.Available().GroupBy(ItemRules.Group).OrderBy(g => g.Key))
            {
                Label(list, ItemRules.Groups[group.Key], 15, Dim);
                var grid = Child("Grid", list).gameObject.AddComponent<GridLayoutGroup>();
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = Columns;
                grid.cellSize = new Vector2(200f, 64f);
                grid.spacing = new Vector2(4f, 4f);
                foreach (var package in group.OrderBy(ItemRules.Name, StringComparer.CurrentCultureIgnoreCase))
                    Tile(grid.transform, package);
            }
        }

        private void Tile(Transform grid, CarePackageInfo package)
        {
            bool shown = package == card.Info;
            var tile = Row(grid);
            var layout = tile.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4);
            layout.spacing = 8f;
            Clickable(tile.gameObject, () => Pick(package), shown ? Plum : NavyDark, shown ? PlumHover : NavyHover);

            var icon = Child("Icon", tile).gameObject.AddComponent<Image>();
            var look = ItemRules.Icon(package);
            icon.sprite = look.first;
            icon.color = look.second;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var size = icon.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = 44f;

            var text = Child("Text", tile);
            Vertical(text, 0f, new RectOffset(0, 0, 0, 0));
            var textSize = text.gameObject.AddComponent<LayoutElement>();
            textSize.minWidth = textSize.preferredWidth = 0f;
            textSize.flexibleWidth = 1f;
            var name = Label(text, ItemRules.Name(package), 15, Color.white);
            name.maxVisibleLines = 2;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Label(text, ItemRules.Quantity(package), 13, Dim, body: true);
        }

        private void Pick(CarePackageInfo package)
        {
            CloseCurrent();
            if (card == null || package == card.Info)
                return;
            try
            {
                ItemRules.Put(card, controller, package);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BetterPrintingPod] Could not offer " + package.id + ": " + e);
            }
        }
    }
}
