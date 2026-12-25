using System;

namespace GlucoCare.HealthData
{
    /// <summary>
    /// SYNTHETIC meal diary for demos: 7 days of plausible regional meals built from the bundled food
    /// database (so carbs come from its sourced values), a few favourites, and nothing after "now".
    /// Deterministic for a given seed and day.
    /// </summary>
    public static class SyntheticNutritionData
    {
        public const int Days = 7;

        // (meal, hour, options of [foodId, portion index (-1 = 100 g), quantity] per item)
        static readonly (MealType meal, int hour, (string id, int portion, double qty)[][] options)[] Plan =
        {
            (MealType.Breakfast, 8, new[]
            {
                new[] { ("pita_white", 1, 1.0), ("labneh", -1, 0.5), ("olives", 0, 5.0), ("tea_sugar", 0, 1.0) },
                new[] { ("ful", 0, 1.0), ("pita_white", 0, 1.0), ("tomato", 0, 1.0), ("tea_sugar", 0, 1.0) },
                new[] { ("oats", 0, 1.0), ("banana", 0, 1.0), ("milk_lowfat", 0, 1.0) },
                new[] { ("egg", 0, 2.0), ("pita_wholewheat", 0, 1.0), ("cucumber", 0, 1.0), ("tea_black", 0, 1.0) },
            }),
            (MealType.Lunch, 14, new[]
            {
                new[] { ("rice_white", 0, 1.0), ("chicken", 0, 1.0), ("tabbouleh", 0, 0.5) },
                new[] { ("falafel", 0, 4.0), ("hummus", 0, 3.0), ("pita_white", 1, 1.0), ("lettuce", 0, 1.0) },
                new[] { ("fish", 0, 1.0), ("potato", 1, 1.0), ("carrot", 0, 1.0) },
                new[] { ("bulgur", 0, 1.0), ("lentils", 0, 0.5), ("yogurt", 0, 0.5) },
            }),
            (MealType.Dinner, 20, new[]
            {
                new[] { ("lentil_soup", 0, 1.0), ("pita_white", 0, 1.0) },
                new[] { ("yogurt", 1, 1.0), ("feta", 0, 1.0), ("pita_wholewheat", 0, 1.0), ("tomato", 0, 1.0) },
                new[] { ("pasta", 0, 1.0), ("tuna", 0, 0.5) },
            }),
            (MealType.Snack, 17, new[]
            {
                new[] { ("dates_medjool", 0, 2.0) },
                new[] { ("apple", 1, 1.0) },
                new[] { ("almonds", 0, 1.0), ("orange", 1, 1.0) },
            }),
        };

        public static void Seed(InMemoryHealthRepository repo, IFoodDatabase foods, DateTime now, int seed = SyntheticHealthDataGenerator.DefaultSeed)
        {
            var rng = new Random(seed + 7);
            int id = 0;
            for (int back = Days - 1; back >= 0; back--)
            {
                var day = now.Date.AddDays(-back);
                foreach (var (meal, hour, options) in Plan)
                {
                    var loggedAt = day.AddHours(hour).AddMinutes(rng.Next(0, 40));
                    if (loggedAt > now) continue;
                    if (meal == MealType.Snack && rng.NextDouble() < 0.35) continue; // not every day has a snack
                    foreach (var (foodId, portionIndex, qty) in options[rng.Next(options.Length)])
                    {
                        var food = foods.Get(foodId);
                        if (food == null) continue;
                        FoodPortion portion = portionIndex >= 0 && portionIndex < food.Portions.Count ? food.Portions[portionIndex] : null;
                        double grams = portion != null ? portion.Grams * qty : 100 * qty;
                        repo.SeedFoodEntry(FoodEntry.FromFood($"food-{++id:0000}", day, meal, food, portion, qty, grams, loggedAt));
                    }
                }
            }
            foreach (var fav in new[] { "tea_sugar", "pita_white", "dates_medjool", "labneh" })
                if (foods.Get(fav) != null) repo.SeedFavouriteFood(fav);
        }
    }
}
