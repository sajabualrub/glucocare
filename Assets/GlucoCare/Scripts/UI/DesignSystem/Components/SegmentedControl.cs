using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Mutually exclusive options in a pill track. The selected segment is shown by a raised
    /// surface and a heavier label weight, not only by colour.
    /// </summary>
    [AddComponentMenu("GlucoCare/Design System/Segmented Control")]
    public sealed class SegmentedControl : ThemedElement
    {
        [Serializable]
        public struct Segment
        {
            public Button button;
            public Image fill;
            public ThemedText label;
        }

        [SerializeField] Segment[] segments = Array.Empty<Segment>();
        [SerializeField] int selectedIndex;

        public event Action<int> SelectionChanged;

        public int SelectedIndex => selectedIndex;

        UnityEngine.Events.UnityAction[] handlers;

        protected override void OnEnable()
        {
            handlers = new UnityEngine.Events.UnityAction[segments.Length];
            for (int i = 0; i < segments.Length; i++)
            {
                int index = i;
                handlers[i] = () => Select(index);
                if (segments[i].button != null) segments[i].button.onClick.AddListener(handlers[i]);
            }
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            if (handlers != null)
                for (int i = 0; i < segments.Length && i < handlers.Length; i++)
                    if (segments[i].button != null) segments[i].button.onClick.RemoveListener(handlers[i]);
            handlers = null;
            base.OnDisable();
        }

        public void Select(int index) => Select(index, notify: true);

        /// <summary>Updates the visual selection; pass notify=false when syncing from the model.</summary>
        public void Select(int index, bool notify)
        {
            if (index < 0 || index >= segments.Length || index == selectedIndex) return;
            selectedIndex = index;
            Refresh();
            if (notify) SelectionChanged?.Invoke(index);
        }

        protected override void Apply(ThemeTokens tokens)
        {
            for (int i = 0; i < segments.Length; i++)
            {
                bool on = i == selectedIndex;
                var s = segments[i];
                if (s.fill != null)
                {
                    s.fill.enabled = on;
                    s.fill.color = tokens.Get(ColorToken.SurfaceElevated);
                }
                if (s.label != null)
                {
                    s.label.Style = on ? TextStyle.LabelStrong : TextStyle.Label;
                    s.label.Color = on ? ColorToken.TextPrimary : ColorToken.TextSecondary;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorSetSegments(Segment[] value) => segments = value;
#endif
    }
}
