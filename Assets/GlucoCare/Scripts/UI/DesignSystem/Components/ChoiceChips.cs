using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Single-select chips (filters, reading context). The selected chip shows a check icon and a
    /// heavier label on an accent tint, so selection never relies on colour alone.
    /// </summary>
    [AddComponentMenu("GlucoCare/Design System/Choice Chips")]
    public sealed class ChoiceChips : ThemedElement
    {
        [Serializable]
        public struct Chip
        {
            public Button button;
            public Image fill;
            public Image stroke;
            public GameObject check;
            public ThemedText label;
        }

        [SerializeField] Chip[] chips = Array.Empty<Chip>();
        [SerializeField] int selectedIndex;
        [Tooltip("Multi-select (weekdays): each chip toggles independently; bit i of the mask = chip i.")]
        [SerializeField] bool multiple;
        [SerializeField] int selectedMask;

        public event Action<int> SelectionChanged;
        /// <summary>Multi-select only: raised with the new mask.</summary>
        public event Action<int> MaskChanged;

        public int SelectedMask => selectedMask;
        public bool IsSelected(int index) => multiple ? (selectedMask & (1 << index)) != 0 : index == selectedIndex;

        public void SetMask(int mask, bool notify = false)
        {
            bool changed = mask != selectedMask;
            selectedMask = mask;
            Refresh();
            if (notify && changed) MaskChanged?.Invoke(mask);
        }

        public int SelectedIndex => selectedIndex;
        public int Count => chips.Length;

        UnityEngine.Events.UnityAction[] handlers;

        protected override void OnEnable()
        {
            handlers = new UnityEngine.Events.UnityAction[chips.Length];
            for (int i = 0; i < chips.Length; i++)
            {
                int index = i;
                handlers[i] = () => Select(index);
                if (chips[i].button != null) chips[i].button.onClick.AddListener(handlers[i]);
            }
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            if (handlers != null)
                for (int i = 0; i < chips.Length && i < handlers.Length; i++)
                    if (chips[i].button != null) chips[i].button.onClick.RemoveListener(handlers[i]);
            handlers = null;
            base.OnDisable();
        }

        public void Select(int index) => Select(index, true);

        public void Select(int index, bool notify)
        {
            if (index < 0 || index >= chips.Length) return;
            if (multiple)
            {
                SetMask(selectedMask ^ (1 << index), notify);
                return;
            }
            bool changed = index != selectedIndex;
            selectedIndex = index;
            Refresh();
            if (notify && changed) SelectionChanged?.Invoke(index);
        }

        protected override void Apply(ThemeTokens tokens)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                bool on = IsSelected(i);
                var c = chips[i];
                if (c.fill != null) c.fill.color = tokens.Get(on ? ColorToken.AccentSubtle : ColorToken.Surface);
                if (c.stroke != null) c.stroke.color = tokens.Get(on ? ColorToken.Accent : ColorToken.BorderStrong);
                if (c.check != null) c.check.SetActive(on);
                if (c.label != null)
                {
                    c.label.Style = on ? TextStyle.LabelStrong : TextStyle.Label;
                    c.label.Color = on ? ColorToken.AccentText : ColorToken.TextPrimary;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorSetChips(Chip[] value) => chips = value;
#endif
    }
}
