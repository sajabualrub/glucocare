using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>Visual status levels. Display only; classification logic belongs to the health-data module.</summary>
    public enum StatusLevel
    {
        Low = 0,
        InRange = 1,
        High = 2,
        Critical = 3
    }

    /// <summary>
    /// Status pill: every level has its own icon shape and text label as well as colour,
    /// so the meaning survives colour-blindness and greyscale.
    /// </summary>
    [AddComponentMenu("GlucoCare/Design System/Status Chip")]
    public sealed class StatusChip : ThemedElement
    {
        [SerializeField] StatusLevel level = StatusLevel.InRange;
        [SerializeField] ThemedGraphic background;
        [SerializeField] ThemedGraphic icon;
        [SerializeField] ThemedText label;
        [Tooltip("Optional Strings key; defaults to the level's key.")]
        [SerializeField] string labelKeyOverride;

        public StatusLevel Level
        {
            get => level;
            set { level = value; Refresh(); }
        }

        /// <summary>Sets level and (optionally) a more specific label key, e.g. "status.very_low" for Critical.</summary>
        public void Set(StatusLevel value, string labelKey = null)
        {
            level = value;
            labelKeyOverride = labelKey;
            Refresh();
        }

        public static string DefaultLabelKey(StatusLevel value)
        {
            switch (value)
            {
                case StatusLevel.Low: return "status.low";
                case StatusLevel.High: return "status.high";
                case StatusLevel.Critical: return "status.critical";
                default: return "status.in_range";
            }
        }

        public static IconId IconFor(StatusLevel value)
        {
            switch (value)
            {
                case StatusLevel.Low: return IconId.ArrowDown;
                case StatusLevel.High: return IconId.ArrowUp;
                case StatusLevel.Critical: return IconId.Alert;
                default: return IconId.Check;
            }
        }

        public static void TokensFor(StatusLevel value, out ColorToken background, out ColorToken foreground)
        {
            switch (value)
            {
                case StatusLevel.Low: background = ColorToken.StatusLowSubtle; foreground = ColorToken.StatusLow; break;
                case StatusLevel.High: background = ColorToken.StatusHighSubtle; foreground = ColorToken.StatusHigh; break;
                case StatusLevel.Critical: background = ColorToken.StatusCritical; foreground = ColorToken.TextOnCritical; break;
                default: background = ColorToken.StatusInRangeSubtle; foreground = ColorToken.StatusInRange; break;
            }
        }

        protected override void Apply(ThemeTokens tokens)
        {
            TokensFor(level, out var bg, out var fg);

            if (background != null && background.Token != bg) background.Token = bg;
            if (icon != null)
            {
                if (icon.Token != fg) icon.Token = fg;
                var shapes = DesignSystemSettings.Instance != null ? DesignSystemSettings.Instance.Shapes : null;
                var image = icon.GetComponent<Image>();
                if (shapes != null && image != null) image.sprite = shapes.GetIcon(IconFor(level));
            }
            if (label != null)
            {
                if (label.Color != fg) label.Color = fg;
                var text = label.GetComponent<TMPro.TMP_Text>();
                text.text = GlucoCare.Core.Localization.Strings.Get(string.IsNullOrEmpty(labelKeyOverride) ? DefaultLabelKey(level) : labelKeyOverride);
            }
        }
    }
}
