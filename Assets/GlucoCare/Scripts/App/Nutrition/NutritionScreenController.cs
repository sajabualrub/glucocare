using System;
using System.Collections.Generic;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Nutrition
{
    /// <summary>
    /// Nutrition tab: the meal diary for one day (switchable back from today), carbs by meal, a
    /// 7-day summary and an optional personal target the user copies from their care team. Wording
    /// is descriptive: no good/bad foods, no calorie talk, nothing linking carbs to doses.
    /// </summary>
    public sealed class NutritionScreenController : MonoBehaviour
    {
        [SerializeField] Button logFood;

        [Header("Day")]
        [SerializeField] TMP_Text dayLabel;
        [SerializeField] Button previousDay;
        [SerializeField] Button nextDay;
        [SerializeField] TMP_Text dayTotal;
        [SerializeField] TMP_Text mealsLogged;
        [SerializeField] MealSectionView[] meals = Array.Empty<MealSectionView>();   // MealType order
        [SerializeField] FoodEntryRowView entryRowPrefab;

        [Header("Summaries")]
        [SerializeField] MealBarRowView[] mealBars = Array.Empty<MealBarRowView>(); // MealType order
        [SerializeField] TMP_Text weekAverage;
        [SerializeField] TMP_Text weekMeals;

        [Header("Personal target (optional)")]
        [SerializeField] SegmentedControl targetToggle;   // Off / On
        [SerializeField] GameObject targetInputBlock;
        [SerializeField] TMP_InputField targetInput;
        [SerializeField] TMP_Text targetLine;

        [Header("Notes")]
        [SerializeField] TMP_Text footnote;

        IHealthRepository repository;
        IFoodDatabase foods;
        IClock clock;
        LogFoodSheet sheet;
        bool initialized;
        DateTime day;

        public DateTime Day => day;
        public IReadOnlyList<MealSectionView> Meals => meals;
        public Button LogFoodButton => logFood;
        public Button PreviousDayButton => previousDay;
        public Button NextDayButton => nextDay;
        public string DayTotalText => dayTotal.text;

        public void Initialize(IHealthRepository repo, IFoodDatabase database, IClock time, LogFoodSheet logSheet)
        {
            repository = repo;
            foods = database;
            clock = time;
            sheet = logSheet;
            day = clock.Now.Date;

            for (int i = 0; i < meals.Length; i++)
            {
                meals[i].Initialize((MealType)i, entryRowPrefab, sheet.OpenEdit);
                meals[i].AddRequested += meal => sheet.OpenAdd(meal, day);
                meals[i].NoteEdited += (meal, text) => repository.SetMealNote(day, meal, text);
            }
            logFood.onClick.AddListener(() => sheet.OpenAdd(null, day));
            previousDay.onClick.AddListener(() => ShiftDay(-1));
            nextDay.onClick.AddListener(() => ShiftDay(1));
            targetToggle.SelectionChanged += OnTargetToggled;
            targetInput.onEndEdit.AddListener(OnTargetEdited);

            repository.Changed += OnDataChanged;
            Strings.LanguageChanged += Render;
            initialized = true;
            Render();
        }

        void OnEnable() { if (initialized) Render(); }

        void OnDestroy()
        {
            if (!initialized) return;
            repository.Changed -= OnDataChanged;
            Strings.LanguageChanged -= Render;
        }

        void OnDataChanged(HealthDataChange change) { if ((change & HealthDataChange.Nutrition) != 0) Render(); }

        public void ShiftDay(int days)
        {
            var next = day.AddDays(days);
            if (next > clock.Now.Date) next = clock.Now.Date; // no future days
            day = next;
            Render();
        }

        public void Render()
        {
            if (!initialized || !isActiveAndEnabled) return;
            var today = clock.Now.Date;
            dayLabel.text = day == today ? Strings.Get("entry.today")
                : day == today.AddDays(-1) ? Strings.Get("entry.yesterday")
                : AppFormat.LongDate(day);
            nextDay.interactable = day < today;
            var nextIcon = nextDay.transform.Find("Icon");
            if (nextIcon != null) nextIcon.GetComponent<Graphic>().canvasRenderer.SetAlpha(nextDay.interactable ? 1f : 0.35f);

            var entries = repository.GetFoodEntries(day);
            double total = 0;
            var perMeal = new double[4];
            var hasMeal = new bool[4];
            foreach (var e in entries)
            {
                total += e.Carbs;
                perMeal[(int)e.Meal] += e.Carbs;
                hasMeal[(int)e.Meal] = true;
            }
            int mealsCount = 0;
            foreach (var h in hasMeal) if (h) mealsCount++;
            dayTotal.text = Strings.Format("nutrition.day.total", AppFormat.Carbs(total));
            mealsLogged.text = Strings.Plural("nutrition.meals_logged", mealsCount);

            for (int i = 0; i < meals.Length; i++) meals[i].Bind(entries, repository.GetMealNote(day, (MealType)i));

            // Bars share one scale (the largest meal that day); values are always printed beside them.
            double max = 0;
            foreach (var v in perMeal) max = Math.Max(max, v);
            for (int i = 0; i < mealBars.Length && i < 4; i++) mealBars[i].Bind((MealType)i, perMeal[i], max);

            RenderWeek(today);
            RenderTarget(today);
            footnote.text = Strings.Format("nutrition.footnote", foods.Attribution);
            MirrorIfNeeded();
        }

        void RenderWeek(DateTime today)
        {
            var entries = repository.GetFoodEntries(today.AddDays(-6), today);
            var days = new HashSet<DateTime>();
            var mealsSet = new HashSet<(DateTime, MealType)>();
            double total = 0;
            foreach (var e in entries)
            {
                total += e.Carbs;
                days.Add(e.Day);
                mealsSet.Add((e.Day, e.Meal));
            }
            weekAverage.text = days.Count > 0 ? AppFormat.Carbs(total / days.Count) : Strings.Get("today.carbs.value");
            weekMeals.text = mealsSet.Count.ToString(Strings.Culture);
        }

        void RenderTarget(DateTime today)
        {
            var settings = repository.GetNutritionSettings();
            targetToggle.Select(settings.TargetEnabled ? 1 : 0, notify: false);
            targetInputBlock.SetActive(settings.TargetEnabled);
            if (!targetInput.isFocused)
                targetInput.SetTextWithoutNotify(settings.DailyCarbTargetGrams?.ToString(Strings.Culture) ?? string.Empty);
            bool show = settings.TargetEnabled && settings.DailyCarbTargetGrams.HasValue;
            targetLine.gameObject.SetActive(show);
            if (show)
            {
                double logged = 0;
                foreach (var e in repository.GetFoodEntries(today)) logged += e.Carbs;
                // Neutral: the user's own target beside what was logged; no colours, verdicts or advice.
                targetLine.text = Strings.Format("nutrition.target.line", AppFormat.GramsWithUnit(settings.DailyCarbTargetGrams.Value), AppFormat.Carbs(logged));
            }
        }

        void OnTargetToggled(int index)
        {
            var settings = repository.GetNutritionSettings();
            settings.TargetEnabled = index == 1;
            repository.SetNutritionSettings(settings);
        }

        void OnTargetEdited(string text)
        {
            var settings = repository.GetNutritionSettings();
            settings.DailyCarbTargetGrams = AppFormat.TryParseValue(text, out var g) && g >= 1 && g <= 1000 ? (int?)(int)Math.Round(g) : null;
            repository.SetNutritionSettings(settings);
        }

        void MirrorIfNeeded()
        {
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }
    }
}
