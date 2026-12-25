using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Bottom navigation destination. Selection is shown by an indicator pill and a
    /// heavier label weight in addition to the accent colour.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [AddComponentMenu("GlucoCare/Design System/Bottom Nav Item")]
    public sealed class BottomNavItem : ThemedElement
    {
        [SerializeField] bool selected;
        [SerializeField] Image indicator;
        [SerializeField] Image icon;
        [SerializeField] ThemedText label;

        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        public Button Button => GetComponent<Button>();

        public RectTransform IndicatorRect => indicator != null ? indicator.rectTransform : (RectTransform)transform;

        /// <summary>When the bar has a sliding indicator, the item's own pill stays hidden.</summary>
        public bool UseSharedIndicator { get; set; }

        protected override void Apply(ThemeTokens tokens)
        {
            if (indicator != null)
            {
                indicator.enabled = selected && !UseSharedIndicator;
                indicator.color = tokens.Get(ColorToken.AccentSubtle);
            }
            if (icon != null) icon.color = tokens.Get(selected ? ColorToken.AccentText : ColorToken.TextSecondary);
            if (label != null)
            {
                label.Style = selected ? TextStyle.LabelSmallStrong : TextStyle.LabelSmall;
                label.Color = selected ? ColorToken.AccentText : ColorToken.TextSecondary;
            }
        }
    }
}
