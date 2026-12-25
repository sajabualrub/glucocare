using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Nutrition
{
    /// <summary>Carbs for one meal as a simple bar, always with the value as text.</summary>
    public sealed class MealBarRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] PillBar bar;
        [SerializeField] TMP_Text value;

        /// <summary>Generic use (reports): any label, value text and bar share.</summary>
        public void BindRaw(string labelText, string valueText, float share)
        {
            label.text = labelText;
            value.text = valueText;
            bar.Value = share;
        }

        public void Bind(MealType meal, double carbs, double scaleMax)
        {
            label.text = AppFormat.MealName(meal);
            value.text = AppFormat.Carbs(carbs);
            bar.Value = scaleMax > 0 ? (float)(carbs / scaleMax) : 0f;
        }
    }
}
