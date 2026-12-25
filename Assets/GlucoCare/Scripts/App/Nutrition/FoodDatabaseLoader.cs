using System;
using System.Collections.Generic;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App.Nutrition
{
    /// <summary>
    /// Reads the bundled, read-only food dataset (Assets/GlucoCare/Data/foods.json, built from USDA
    /// FoodData Central) into an <see cref="IFoodDatabase"/>. Optional nutrients use -1 for "no value".
    /// </summary>
    public static class FoodDatabaseLoader
    {
        [Serializable]
        sealed class FileDto
        {
            public int version;
            public string source;
            public ItemDto[] items;
        }

        [Serializable]
        sealed class ItemDto
        {
            public string id, nameEn, nameAr, category;
            public double carbsPer100g, fibrePer100g = -1, sugarPer100g = -1, proteinPer100g = -1, fatPer100g = -1, kcalPer100g = -1;
            public PortionDto[] portions;
            public string source, sourceId, sourceDescription, note, photo;
            public bool reviewed;
        }

        [Serializable]
        sealed class PortionDto
        {
            public string labelEn, labelAr;
            public double grams;
        }

        public static IFoodDatabase Load(TextAsset json)
        {
            if (json == null) return new InMemoryFoodDatabase(Array.Empty<FoodItem>(), string.Empty);
            var file = JsonUtility.FromJson<FileDto>(json.text);
            var foods = new List<FoodItem>(file.items?.Length ?? 0);
            foreach (var d in file.items ?? Array.Empty<ItemDto>())
            {
                if (!Enum.TryParse(d.category, true, out FoodCategory category))
                {
                    Debug.LogWarning($"[GlucoCare] Food '{d.id}' has unknown category '{d.category}'; skipped.");
                    continue;
                }
                var portions = new List<FoodPortion>();
                foreach (var p in d.portions ?? Array.Empty<PortionDto>())
                    if (p.grams > 0) portions.Add(new FoodPortion(p.labelEn, p.labelAr, p.grams));
                foods.Add(new FoodItem(d.id, d.nameEn, d.nameAr, category, d.carbsPer100g,
                    Opt(d.fibrePer100g), Opt(d.sugarPer100g), Opt(d.proteinPer100g), Opt(d.fatPer100g), Opt(d.kcalPer100g),
                    portions, d.source, d.sourceId, d.sourceDescription, d.reviewed, d.note, string.IsNullOrEmpty(d.photo) ? null : d.photo));
            }
            return new InMemoryFoodDatabase(foods, "USDA FoodData Central");
        }

        static double? Opt(double v) => v < 0 ? (double?)null : v;
    }
}
