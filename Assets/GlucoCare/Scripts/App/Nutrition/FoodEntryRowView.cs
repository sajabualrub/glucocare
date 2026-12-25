using System;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Nutrition
{
    /// <summary>One logged food: category tile, name, portion and its carb estimate. Tap to edit.</summary>
    public sealed class FoodEntryRowView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] IconTile tile;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text carbs;
        [SerializeField] GameObject divider;

        string entryId;
        public event Action<string> Clicked;
        public string EntryId => entryId;
        public Button RowButton => button;

        void Awake() => button.onClick.AddListener(() => { if (entryId != null) Clicked?.Invoke(entryId); });

        public void Bind(FoodEntry entry, bool showDivider)
        {
            entryId = entry.Id;
            tile.SetIcon(DesignSystemSettings.Instance.Shapes.GetIcon(AppFormat.FoodIcon(entry.Category)));
            title.text = AppFormat.FoodName(entry);
            subtitle.text = AppFormat.EntryPortion(entry);
            carbs.text = AppFormat.Carbs(entry.Carbs);
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
