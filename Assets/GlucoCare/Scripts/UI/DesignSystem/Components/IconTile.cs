using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>Content categories. Identity only; never used to express glucose status.</summary>
    public enum Category
    {
        Neutral = 0,
        Glucose = 1,
        Medication = 2,
        Nutrition = 3,
        Activity = 4
    }

    /// <summary>Rounded-square icon tile tinted by category (tint background + strong icon).</summary>
    [AddComponentMenu("GlucoCare/Design System/Icon Tile")]
    public sealed class IconTile : ThemedElement
    {
        [SerializeField] Category category = Category.Neutral;
        [SerializeField] Image background;
        [SerializeField] Image icon;
        [Tooltip("When set, the tile uses this status family instead of the category colours (cautionary notices).")]
        [SerializeField] bool useStatusTone;
        [SerializeField] StatusLevel statusTone = StatusLevel.High;

        public Category Category
        {
            get => category;
            set { category = value; Refresh(); }
        }

        /// <summary>Uses a status colour family (subtle tint + strong icon) instead of the category; null restores the category.</summary>
        public void SetStatusTone(StatusLevel? tone)
        {
            useStatusTone = tone.HasValue;
            if (tone.HasValue) statusTone = tone.Value;
            Refresh();
        }

        public void SetIcon(Sprite sprite)
        {
            if (icon != null) icon.sprite = sprite;
        }

        public static void TokensFor(Category value, out ColorToken tint, out ColorToken strong)
        {
            switch (value)
            {
                case Category.Glucose: tint = ColorToken.CategoryGlucoseTint; strong = ColorToken.CategoryGlucose; break;
                case Category.Medication: tint = ColorToken.CategoryMedicationTint; strong = ColorToken.CategoryMedication; break;
                case Category.Nutrition: tint = ColorToken.CategoryNutritionTint; strong = ColorToken.CategoryNutrition; break;
                case Category.Activity: tint = ColorToken.CategoryActivityTint; strong = ColorToken.CategoryActivity; break;
                default: tint = ColorToken.AccentSubtle; strong = ColorToken.AccentText; break;
            }
        }

        protected override void Apply(ThemeTokens tokens)
        {
            ColorToken tint, strong;
            if (useStatusTone && statusTone == StatusLevel.Low) { tint = ColorToken.StatusLowSubtle; strong = ColorToken.StatusLow; }
            else if (useStatusTone) { tint = ColorToken.StatusHighSubtle; strong = ColorToken.StatusHigh; }
            else TokensFor(category, out tint, out strong);
            if (background != null) background.color = tokens.Get(tint);
            if (icon != null) icon.color = tokens.Get(strong);
        }
    }
}
