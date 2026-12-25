using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Nutrition
{
    /// <summary>A food in search results, favourites or recent: category tile, name, carbs per 100 g, favourite star.</summary>
    public sealed class FoodResultRowView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] IconTile tile;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] GameObject favourite;
        [SerializeField] GameObject divider;

        string foodId;
        public event Action<string> Selected;
        public string FoodId => foodId;
        public Button RowButton => button;

        void Awake() => button.onClick.AddListener(() => { if (foodId != null) Selected?.Invoke(foodId); });

        public void Bind(FoodItem food, bool isFavourite, bool showDivider)
        {
            foodId = food.Id;
            tile.SetIcon(DesignSystemSettings.Instance.Shapes.GetIcon(AppFormat.FoodIcon(food.Category)));
            title.text = AppFormat.FoodName(food);
            subtitle.text = Strings.Format("food.result.detail", AppFormat.FoodCategoryName(food.Category),
                Strings.Format("food.per100", AppFormat.GramsWithUnit(food.CarbsPer100g)));
            favourite.SetActive(isFavourite);
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
