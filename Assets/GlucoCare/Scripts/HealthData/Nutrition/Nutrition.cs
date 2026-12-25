using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GlucoCare.HealthData
{
    public enum FoodCategory
    {
        Grains = 0,
        Fruit = 1,
        Dairy = 2,
        Protein = 3,
        Vegetables = 4,
        Drinks = 5,
        Sweets = 6,
        Dishes = 7
    }

    public sealed class FoodPortion
    {
        public string LabelEn { get; }
        public string LabelAr { get; }
        public double Grams { get; }

        public FoodPortion(string labelEn, string labelAr, double grams)
        {
            LabelEn = labelEn;
            LabelAr = labelAr;
            Grams = grams;
        }
    }

    /// <summary>
    /// One food from a food-composition source. Nutrients are per 100 g; optional ones are null when
    /// the source has no value. <see cref="Reviewed"/> is false for derived or stand-in values.
    /// </summary>
    public sealed class FoodItem
    {
        public string Id { get; }
        public string NameEn { get; }
        public string NameAr { get; }
        public FoodCategory Category { get; }
        public double CarbsPer100g { get; }
        public double? FibrePer100g { get; }
        public double? SugarPer100g { get; }
        public double? ProteinPer100g { get; }
        public double? FatPer100g { get; }
        public double? KcalPer100g { get; }
        public IReadOnlyList<FoodPortion> Portions { get; }
        /// <summary>Data source name, e.g. "USDA FoodData Central".</summary>
        public string Source { get; }
        /// <summary>Identifier in that source (FDC id), so every value can be traced.</summary>
        public string SourceId { get; }
        public string SourceDescription { get; }
        public bool Reviewed { get; }
        public string Note { get; }
        /// <summary>Reserved for licensed photography later; empty for now (no generated images).</summary>
        public string PhotoId { get; }

        public FoodItem(string id, string nameEn, string nameAr, FoodCategory category, double carbsPer100g,
            double? fibre, double? sugar, double? protein, double? fat, double? kcal, IReadOnlyList<FoodPortion> portions,
            string source, string sourceId, string sourceDescription, bool reviewed, string note = null, string photoId = null)
        {
            Id = id;
            NameEn = nameEn;
            NameAr = nameAr;
            Category = category;
            CarbsPer100g = carbsPer100g;
            FibrePer100g = fibre;
            SugarPer100g = sugar;
            ProteinPer100g = protein;
            FatPer100g = fat;
            KcalPer100g = kcal;
            Portions = portions ?? Array.Empty<FoodPortion>();
            Source = source;
            SourceId = sourceId;
            SourceDescription = sourceDescription;
            Reviewed = reviewed;
            Note = note;
            PhotoId = photoId;
        }
    }

    /// <summary>
    /// Read-only food-composition lookup. The bundled dataset implements it today; a remote or
    /// licensed database can replace it without changing the UI.
    /// </summary>
    public interface IFoodDatabase
    {
        /// <summary>Attribution shown to the user (e.g. "USDA FoodData Central").</summary>
        string Attribution { get; }
        IReadOnlyList<FoodItem> All { get; }
        FoodItem Get(string id);
        /// <summary>Matches English and Arabic names (case-, diacritic- and letter-variant-insensitive).</summary>
        IReadOnlyList<FoodItem> Search(string query, int maxResults);
    }

    public sealed class InMemoryFoodDatabase : IFoodDatabase
    {
        readonly List<FoodItem> items;
        readonly Dictionary<string, FoodItem> byId;
        readonly List<(FoodItem item, string en, string ar)> index;

        public InMemoryFoodDatabase(IEnumerable<FoodItem> foods, string attribution)
        {
            items = foods.ToList();
            byId = items.ToDictionary(f => f.Id);
            index = items.Select(f => (f, Normalize(f.NameEn), Normalize(f.NameAr))).ToList();
            Attribution = attribution;
        }

        public string Attribution { get; }
        public IReadOnlyList<FoodItem> All => items;
        public FoodItem Get(string id) => id != null && byId.TryGetValue(id, out var f) ? f : null;

        public IReadOnlyList<FoodItem> Search(string query, int maxResults)
        {
            string q = Normalize(query);
            if (q.Length == 0) return Array.Empty<FoodItem>();
            // Names that start with the query first, then any word starting with it, then contains.
            int Rank(string name)
            {
                if (string.IsNullOrEmpty(name)) return 99;
                if (name.StartsWith(q, StringComparison.Ordinal)) return 0;
                if (name.Contains(" " + q)) return 1;
                return name.Contains(q) ? 2 : 99;
            }
            return index
                .Select(e => (e.item, rank: Math.Min(Rank(e.en), Rank(e.ar))))
                .Where(e => e.rank < 99)
                .OrderBy(e => e.rank).ThenBy(e => e.item.NameEn, StringComparer.OrdinalIgnoreCase)
                .Take(maxResults).Select(e => e.item).ToList();
        }

        /// <summary>Lower-case, no Latin accents, Arabic letter variants folded (أإآ→ا, ة→ه, ى→ي), no harakat or tatweel.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat == UnicodeCategory.NonSpacingMark) continue;           // accents and Arabic harakat
                if (c == 'ـ') continue;                                     // tatweel
                if (c == 'أ' || c == 'إ' || c == 'آ') { sb.Append('ا'); continue; }
                if (c == 'ة') { sb.Append('ه'); continue; }
                if (c == 'ى') { sb.Append('ي'); continue; }
                sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }

    public enum MealType
    {
        Breakfast = 0,
        Lunch = 1,
        Dinner = 2,
        Snack = 3
    }

    /// <summary>
    /// One logged food. Name, portion and carbs are snapshots, so the diary stays the same if the
    /// food database changes. A quick add (from a label) has no <see cref="FoodId"/> and no grams.
    /// </summary>
    public sealed class FoodEntry
    {
        public string Id { get; }
        public DateTime Day { get; }
        public MealType Meal { get; }
        public string FoodId { get; }
        public string NameEn { get; }
        public string NameAr { get; }
        public FoodCategory? Category { get; }
        public string PortionLabelEn { get; }
        public string PortionLabelAr { get; }
        public double? PortionGrams { get; }
        /// <summary>Number of portions (e.g. 0.5, 1, 1.5, 2); 1 for custom grams and quick adds.</summary>
        public double Quantity { get; }
        /// <summary>Total grams eaten, or null for a quick add.</summary>
        public double? Grams { get; }
        /// <summary>Estimated carbohydrate in grams.</summary>
        public double Carbs { get; }
        public DateTime LoggedAt { get; }

        public FoodEntry(string id, DateTime day, MealType meal, string foodId, string nameEn, string nameAr, FoodCategory? category,
            string portionLabelEn, string portionLabelAr, double? portionGrams, double quantity, double? grams, double carbs, DateTime loggedAt)
        {
            Id = id;
            Day = day.Date;
            Meal = meal;
            FoodId = foodId;
            NameEn = nameEn;
            NameAr = nameAr;
            Category = category;
            PortionLabelEn = portionLabelEn;
            PortionLabelAr = portionLabelAr;
            PortionGrams = portionGrams;
            Quantity = quantity;
            Grams = grams;
            Carbs = carbs;
            LoggedAt = loggedAt;
        }

        public bool IsQuickAdd => FoodId == null;

        /// <summary>From the database: portion × quantity, or custom grams when <paramref name="portion"/> is null.</summary>
        public static FoodEntry FromFood(string id, DateTime day, MealType meal, FoodItem food, FoodPortion portion, double quantity,
            double grams, DateTime loggedAt) =>
            new FoodEntry(id, day, meal, food.Id, food.NameEn, food.NameAr, food.Category, portion?.LabelEn, portion?.LabelAr,
                portion?.Grams, portion != null ? quantity : 1, grams, NutritionMath.CarbsFor(food, grams), loggedAt);

        public static FoodEntry QuickAdd(string id, DateTime day, MealType meal, string name, double carbs, DateTime loggedAt) =>
            new FoodEntry(id, day, meal, null, name, name, null, null, null, null, 1, null, carbs, loggedAt);
    }

    public static class NutritionMath
    {
        /// <summary>Carbohydrate estimate: carbs per 100 g × grams / 100. Arithmetic only; no advice.</summary>
        public static double CarbsFor(FoodItem food, double grams) => food.CarbsPer100g * grams / 100.0;
    }

    /// <summary>
    /// Optional personal daily carb target the user copies from their care team. Off by default;
    /// the app never proposes a value.
    /// </summary>
    public sealed class NutritionSettings
    {
        public bool TargetEnabled { get; set; }
        /// <summary>Typed by the user; null until they enter one (no default is suggested).</summary>
        public int? DailyCarbTargetGrams { get; set; }
        public NutritionSettings Clone() => new NutritionSettings { TargetEnabled = TargetEnabled, DailyCarbTargetGrams = DailyCarbTargetGrams };
    }
}
