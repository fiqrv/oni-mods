using System;
using System.Collections.Generic;
using Database;
using Klei.AI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterPrintingPod
{
    /// <summary>
    /// Edits a duplicant. Left: its interests, traits and reactions. Right: what the selected one can
    /// become. Every click applies at once, so the card behind always shows what will be printed.
    /// </summary>
    internal sealed class TraitEditor : EditorWindow
    {
        private CharacterContainer card;
        private MinionStartingStats stats;
        private RectTransform slotList, optionList;
        private TextMeshProUGUI title, optionTitle;

        private enum Kind { GoodTrait, BadTrait, Interest, Stress, Joy }

        private Kind kind;       // what the right-hand list offers
        private int slot;        // which one it replaces (index in its list), or -1 while adding

        public static void Open(CharacterContainer card, CharacterSelectionController controller)
        {
            if (card.Stats == null)
                return;
            TraitRules.Remember(card.Stats);
            Open<TraitEditor>(controller, editor =>
            {
                editor.card = card;
                editor.stats = card.Stats;
            });
        }

        protected override void Opened() => SelectTrait(TraitRules.FirstSlot);

        // ---- editing ----

        private bool Adding => slot < 0;

        private void Select(Kind newKind, int index)
        {
            kind = newKind;
            slot = index;
            Refresh();
        }

        private void SelectTrait(int index)
        {
            index = Math.Min(index, stats.Traits.Count - 1);
            if (index >= TraitRules.FirstSlot)
                Select(stats.Traits[index].PositiveTrait ? Kind.GoodTrait : Kind.BadTrait, index);
            else
                Select(Kind.GoodTrait, -1);
        }

        private void PickTrait(Trait trait)
        {
            if (!Adding)
                stats.Traits[slot] = trait;
            else if (TraitRules.CanAdd(stats))
            {
                stats.Traits.Add(trait);
                slot = stats.Traits.Count - 1;
            }
            Apply();
        }

        private void PickInterest(SkillGroup group)
        {
            if (!Adding)
                InterestRules.Replace(stats, slot, group);
            else if (InterestRules.CanAdd(stats))
            {
                InterestRules.Add(stats, group);
                slot = stats.skillAptitudes.Count - 1;
            }
            Apply();
        }

        private void RemoveTrait(int index)
        {
            stats.Traits.RemoveAt(index);
            Redraw();
            SelectTrait(Math.Max(TraitRules.FirstSlot, index - 1));
        }

        private void RemoveInterest(int index)
        {
            InterestRules.Remove(stats, index);
            Redraw();
            Select(Kind.Interest, Math.Max(0, index - 1));
        }

        private void SwitchModel(Tag model)
        {
            if (card == null || stats.personality.model == model)
                return;
            try
            {
                ModelSwitch.To(card, controller, model);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BetterPrintingPod] Could not switch the duplicant's type: " + e);
            }
            stats = card.Stats;
            TraitRules.Remember(stats);
            SelectTrait(TraitRules.FirstSlot);
        }

        private void Apply()
        {
            Redraw();
            Refresh();
        }

        private void Redraw()
        {
            if (card != null)
                CardRefresh.Run(card, controller);
        }

        private void Refresh()
        {
            RefreshSlots();
            RefreshOptions();
        }

        private void RefreshSlots()
        {
            Clear(slotList);
            bool bionic = TraitRules.IsBionic(stats);
            title.text = "EDIT DUPLICANT: " + stats.Name.ToUpper();

            if (ModelSwitch.Available(controller))
            {
                Label(slotList, "TYPE", 15, Dim);
                var row = Row(slotList);
                ModelButton(row, "Standard", GameTags.Minions.Models.Standard);
                ModelButton(row, "Bionic", GameTags.Minions.Models.Bionic);
            }

            if (!bionic)
            {
                Label(slotList, "INTERESTS", 15, Dim);
                var interests = InterestRules.Current(stats);
                for (int i = 0; i < interests.Count; i++)
                {
                    int index = i;
                    Slot(interests[i].Name, Color.white, kind == Kind.Interest && slot == i, () => Select(Kind.Interest, index),
                        InterestRules.CanRemove(stats) ? () => RemoveInterest(index) : (System.Action)null);
                }
                if (InterestRules.CanAdd(stats))
                    TextButton(slotList, "+ INTEREST", 0, 30, () => Select(Kind.Interest, -1));
            }

            Label(slotList, "TRAITS", 15, Dim);
            for (int i = TraitRules.FirstSlot; i < stats.Traits.Count; i++)
            {
                int index = i;
                bool selected = slot == i && (kind == Kind.GoodTrait || kind == Kind.BadTrait);
                Slot(stats.Traits[i].GetName(), KindColour(stats.Traits[i].PositiveTrait), selected, () => SelectTrait(index),
                    TraitRules.CanRemove(stats) ? () => RemoveTrait(index) : (System.Action)null);
            }
            if (TraitRules.CanAdd(stats))
            {
                TextButton(slotList, "+ GOOD TRAIT", 0, 30, () => Select(Kind.GoodTrait, -1));
                TextButton(slotList, "+ BAD TRAIT", 0, 30, () => Select(Kind.BadTrait, -1));
            }

            if (!bionic && stats.stressTrait != null)
            {
                Label(slotList, "STRESS REACTION", 15, Dim);
                Slot(stats.stressTrait.GetName(), KindColour(false), kind == Kind.Stress, () => Select(Kind.Stress, 0), null);
            }
            if (stats.joyTrait != null)
            {
                Label(slotList, "OVERJOYED RESPONSE", 15, Dim);
                Slot(stats.joyTrait.GetName(), KindColour(true), kind == Kind.Joy, () => Select(Kind.Joy, 0), null);
            }
        }

        private void ModelButton(Transform row, string text, Tag model)
        {
            bool selected = stats.personality.model == model;
            var pick = RowButton(row, () => SwitchModel(model), selected ? Plum : NavyDark, selected ? PlumHover : NavyHover);
            Label(pick, text, 17, Color.white).alignment = TextAlignmentOptions.Top;
        }

        private void Slot(string text, Color colour, bool selected, System.Action onSelect, System.Action onRemove)
        {
            var row = Row(slotList);
            var pick = RowButton(row, onSelect, selected ? Plum : NavyDark, selected ? PlumHover : NavyHover);
            Label(pick, text, 17, colour);
            if (onRemove != null)
                TextButton(row, "X", 32, 32, onRemove);
        }

        private void RefreshOptions()
        {
            Clear(optionList);
            optionList.anchoredPosition = Vector2.zero;
            scroll.StopMovement();
            switch (kind)
            {
                case Kind.Interest:
                    if (Adding && !InterestRules.CanAdd(stats))
                        break;
                    optionTitle.text = Adding ? "ADD AN INTEREST" : ReplaceTitle(InterestRules.Current(stats)[slot].Name);
                    foreach (var option in InterestRules.Options(stats))
                    {
                        var group = option;
                        Option(group.Name, "Raises " + group.relevantAttributes[0].Name, Color.white, () => PickInterest(group));
                    }
                    return;
                case Kind.Stress:
                    optionTitle.text = ReplaceTitle(stats.stressTrait.GetName());
                    TraitOptions(TraitRules.StressOptions(stats), false, t => { stats.stressTrait = t; Apply(); });
                    return;
                case Kind.Joy:
                    optionTitle.text = ReplaceTitle(stats.joyTrait.GetName());
                    TraitOptions(TraitRules.JoyOptions(stats), true, t => { stats.joyTrait = t; Apply(); });
                    return;
                default:
                    if (Adding && !TraitRules.CanAdd(stats))
                        break;
                    bool good = kind == Kind.GoodTrait;
                    optionTitle.text = Adding ? (good ? "ADD A GOOD TRAIT" : "ADD A BAD TRAIT") : ReplaceTitle(stats.Traits[slot].GetName());
                    TraitOptions(TraitRules.Options(stats, good, slot, controller.IsStarterMinion), good, PickTrait);
                    return;
            }
            optionTitle.text = "";
        }

        private static string ReplaceTitle(string name) => "REPLACE " + name.ToUpper() + " WITH";

        private void TraitOptions(List<Trait> traits, bool good, Action<Trait> pick)
        {
            foreach (var option in traits)
            {
                var trait = option;
                Option(trait.GetName(), Describe(trait), KindColour(good), () => pick(trait));
            }
        }

        private void Option(string name, string detail, Color colour, System.Action onPick)
        {
            var row = RowButton(optionList, onPick, NavyDark, NavyHover);
            Label(row, name, 17, colour);
            Label(row, detail, 13, Dim, body: true);
        }

        private static string Describe(Trait trait)
        {
            try { return trait.GetTooltip().Trim(); }
            catch (Exception) { return trait.description ?? ""; }
        }

        private static Color KindColour(bool good) => good ? Constants.POSITIVE_COLOR : Constants.NEGATIVE_COLOR;

        // ---- construction ----

        protected override void Build()
        {
            var panel = Frame("DONE", out title);

            var body = Child("Body", panel);
            body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var h = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(12, 12, 12, 12);
            h.spacing = 14f;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            var left = Child("Current", body);
            var leftSize = left.gameObject.AddComponent<LayoutElement>();
            leftSize.minWidth = leftSize.preferredWidth = 290f;
            leftSize.flexibleWidth = 0f;
            Vertical(left, 6f, new RectOffset(0, 0, 0, 0));
            slotList = Child("Slots", left);
            Vertical(slotList, 6f, new RectOffset(0, 0, 0, 0));

            var right = Child("Options", body);
            var rightSize = right.gameObject.AddComponent<LayoutElement>();
            rightSize.minWidth = rightSize.preferredWidth = 0f;
            rightSize.flexibleWidth = 1f;
            Vertical(right, 6f, new RectOffset(0, 0, 0, 0));
            optionTitle = Label(right, "", 15, Dim);
            optionList = BuildScroll(right);
        }
    }
}
