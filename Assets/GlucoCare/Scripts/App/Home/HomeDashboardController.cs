using System;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.Charts;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Home
{
    /// <summary>
    /// Renders the Home dashboard from the repository and re-renders on data or unit changes.
    /// Display only: it labels readings against a target band and records doses the user
    /// marks as taken. It never diagnoses, recommends or calculates doses.
    /// </summary>
    public sealed class HomeDashboardController : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] TMP_Text greeting;
        [SerializeField] TMP_Text date;
        [SerializeField] TMP_Text dataSource;

        [Header("Latest reading")]
        [SerializeField] TMP_Text latestValue;
        [SerializeField] TMP_Text latestUnit;
        [SerializeField] TMP_Text latestMeta;
        [SerializeField] StatusChip latestStatus;
        [SerializeField] GameObject latestEmpty;
        [SerializeField] GameObject latestContent;
        [SerializeField] FadeRiseText latestReveal;
        [SerializeField] SparklineGraphic latestSparkline;

        [Header("Today summary")]
        [SerializeField] TMP_Text todayMedsValue;
        [SerializeField] TMP_Text todayCarbsValue;
        [SerializeField] ThemedText todayCarbsValueTheme;
        [SerializeField] TMP_Text todayCarbsLabel;
        [SerializeField] TMP_Text todayActivityValue;
        [SerializeField] TMP_Text todayDaysValue;

        [Header("Sections")]
        [SerializeField] GlucoseTrendView trend;
        [SerializeField] ReadingRowView[] recentRows = Array.Empty<ReadingRowView>();
        [SerializeField] MedicationRowView[] doseRows = Array.Empty<MedicationRowView>();
        [SerializeField] TMP_Text dosesSummary;
        [SerializeField] ReminderRowView[] reminderRows = Array.Empty<ReminderRowView>();
        [SerializeField] DayDotView[] weekDots = Array.Empty<DayDotView>();
        [SerializeField] TMP_Text weekSummary;
        [Tooltip("Weekly logging summary (engagement). Hidden when turned off in Profile or when empty.")]
        [SerializeField] GameObject thisWeekCard;
        [SerializeField] TMP_Text thisWeekLines;

        [Header("Actions & settings")]
        [SerializeField] Button addReading;
        [SerializeField] Button logMeal;
        [SerializeField] Button logMedication;
        [SerializeField] ComingSoonSheet comingSoon;
        [Tooltip("Log medication opens the Meds tab.")]
        [SerializeField] GlucoCare.App.Navigation.ScreenNavigator navigator;
        [SerializeField] GlucoCare.App.Nutrition.LogFoodSheet logFoodSheet;
        [Tooltip("Today grid Activity tile: opens the Activity screen.")]
        [SerializeField] Button activityTile;
        [SerializeField] Button logActivity;
        [SerializeField] GlucoCare.App.Activity.ActivityScreen activityScreen;
        [SerializeField] GlucoCare.App.Activity.ActivityEditorSheet activityEditor;
        [SerializeField] Button openReports;
        [SerializeField] GlucoCare.App.Reports.ReportsScreen reportsScreen;
        [SerializeField] GlucoCare.App.Glucose.ReadingEditorSheet readingEditor;
        [Tooltip("Tapping the hero card opens Add reading.")]
        [SerializeField] Button heroButton;
        [SerializeField] SegmentedControl unitControl;
        [Tooltip("Segment 0 = English, 1 = Arabic.")]
        [SerializeField] SegmentedControl languageControl;

        IHealthRepository repository;
        DisplayPreferences preferences;
        IClock clock;
        bool playIntro = true;
        string animatedReadingId;
        GlucoseUnit animatedUnit;
        readonly System.Collections.Generic.List<float> sparkValues = new System.Collections.Generic.List<float>(8);

        void OnEnable()
        {
            // Screen shown again (tab switch): replay the entrance motion once data is rendered.
            playIntro = true;
            if (repository != null) Render();
        }

        public void Initialize(IHealthRepository repo, DisplayPreferences prefs, IClock time)
        {
            Teardown();
            repository = repo;
            preferences = prefs;
            clock = time;

            repository.Changed += OnDataChanged;
            preferences.UnitChanged += OnUnitChanged;
            if (unitControl != null) unitControl.SelectionChanged += OnUnitSelected;
            Strings.LanguageChanged += OnLanguageChanged;
            if (languageControl != null) languageControl.SelectionChanged += OnLanguageSelected;
            foreach (var row in doseRows) row.MarkTakenRequested += OnMarkTaken;
            addReading.onClick.AddListener(readingEditor.OpenAdd);
            heroButton.onClick.AddListener(readingEditor.OpenAdd);
            foreach (var row in recentRows) row.Clicked += readingEditor.OpenEdit;
            logMeal.onClick.AddListener(() => logFoodSheet.OpenAdd(null, clock.Now));
            if (activityTile != null) activityTile.onClick.AddListener(activityScreen.Open);
            if (logActivity != null) logActivity.onClick.AddListener(activityEditor.OpenAdd);
            if (openReports != null) openReports.onClick.AddListener(reportsScreen.Open);
            logMedication.onClick.AddListener(() => navigator.Show(GlucoCare.App.Navigation.ScreenId.Meds));

            Render();
        }

        void OnDestroy() => Teardown();

        void Teardown()
        {
            if (repository != null) repository.Changed -= OnDataChanged;
            if (preferences != null) preferences.UnitChanged -= OnUnitChanged;
            if (unitControl != null) unitControl.SelectionChanged -= OnUnitSelected;
            Strings.LanguageChanged -= OnLanguageChanged;
            if (languageControl != null) languageControl.SelectionChanged -= OnLanguageSelected;
            foreach (var row in doseRows) if (row != null) row.MarkTakenRequested -= OnMarkTaken;
            if (addReading != null) addReading.onClick.RemoveAllListeners();
            if (heroButton != null) heroButton.onClick.RemoveAllListeners();
            if (readingEditor != null) foreach (var row in recentRows) if (row != null) row.Clicked -= readingEditor.OpenEdit;
            if (logMeal != null) logMeal.onClick.RemoveAllListeners();
            if (logMedication != null) logMedication.onClick.RemoveAllListeners();
            if (activityTile != null) activityTile.onClick.RemoveAllListeners();
            if (logActivity != null) logActivity.onClick.RemoveAllListeners();
            if (openReports != null) openReports.onClick.RemoveAllListeners();
        }

        void OnDataChanged(HealthDataChange _) => Render(); // includes Nutrition (Today carbs tile)
        void OnLanguageChanged() => Render();

        void OnLanguageSelected(int index)
        {
            var language = index == 1 ? Languages.Arabic : Languages.English;
            LanguagePreference.Save(language.Code);
            Strings.SetLanguage(language);
        }
        void OnUnitChanged(GlucoseUnit _) => Render();
        void OnUnitSelected(int index) => preferences.Unit = index == 0 ? GlucoseUnit.MgPerDl : GlucoseUnit.MmolPerL;
        void OnMarkTaken(string doseId) => repository.MarkDoseTaken(doseId, clock.Now);

        public void Render()
        {
            if (repository == null) return;
            var now = clock.Now;
            var unit = preferences.Unit;

            greeting.text = AppFormat.Greeting(now, repository.Profile.DisplayName);
            date.text = AppFormat.LongDate(now);
            dataSource.text = AppFormat.SourceLabel(repository.Source);
            // Optional: display settings moved to Profile; kept null-safe if a layout still includes them.
            if (unitControl != null) unitControl.Select(unit == GlucoseUnit.MgPerDl ? 0 : 1, notify: false);
            if (languageControl != null) languageControl.Select(Strings.Language == Languages.Arabic.Code ? 1 : 0, notify: false);

            RenderLatest(now, unit);
            trend.Render(repository, unit, now);
            RenderRecent(now, unit);
            RenderDoses(now);
            RenderReminders(now);
            RenderWeek(now);
            RenderToday(now);
            RenderThisWeek(now);

            if (playIntro)
            {
                playIntro = false;
                trend.PlayIntro();
                latestSparkline.PlayReveal();
            }
        }

        void RenderThisWeek(DateTime now)
        {
            if (thisWeekCard == null) return;
            var lines = GlucoCare.App.Engagement.WeeklySummary.Enabled
                ? GlucoCare.App.Engagement.WeeklySummary.Lines(repository, now)
                : new System.Collections.Generic.List<string>();
            thisWeekCard.SetActive(lines.Count > 0);
            if (lines.Count > 0) thisWeekLines.text = "• " + string.Join("\n• ", lines);
        }

        void RenderToday(DateTime now)
        {
            var doses = repository.GetDoses(now);
            int taken = 0;
            foreach (var d in doses) if (d.TakenAt.HasValue) taken++;
            todayMedsValue.text = Strings.Format("today.fraction", taken, doses.Count);

            // Carbs: today's logged total from the same diary as the Nutrition tab, or the no-data state.
            var food = repository.GetFoodEntries(now);
            double carbs = 0;
            foreach (var f in food) carbs += f.Carbs;
            bool anyFood = food.Count > 0;
            todayCarbsValue.text = anyFood ? AppFormat.Carbs(carbs) : Strings.Get("today.carbs.value");
            todayCarbsValueTheme.Color = anyFood ? ColorToken.TextPrimary : ColorToken.TextTertiary;
            todayCarbsLabel.text = Strings.Get(anyFood ? "today.carbs.logged" : "today.carbs.label");

            int minutes = 0;
            foreach (var a in repository.GetActivities(now.Date.AddDays(-6), now)) minutes += a.DurationMinutes;
            todayActivityValue.text = AppFormat.Minutes(minutes);

            int logged = 0;
            for (int i = 0; i < 7; i++)
            {
                var day = now.Date.AddDays(-i);
                if (repository.GetReadings(day, day.AddDays(1).AddTicks(-1)).Count > 0) logged++;
            }
            todayDaysValue.text = Strings.Format("today.fraction", logged, 7);
        }

        void RenderLatest(DateTime now, GlucoseUnit unit)
        {
            var latest = repository.GetLatestReading();
            latestEmpty.SetActive(latest == null);
            latestContent.SetActive(latest != null);
            if (latest == null) return;

            var status = GlucoseRange.Classify(latest);
            double value = latest.ValueIn(unit);
            string final = AppFormat.Value(value, unit);
            // Clinical value: always the exact final number. It only fades/rises in when the screen
            // appears or the reading/unit changes (never a count-up through intermediate values).
            latestReveal.Show(final, playIntro || latest.Id != animatedReadingId || unit != animatedUnit);
            animatedReadingId = latest.Id;
            animatedUnit = unit;

            // Sparkline: the last 8 readings in mg/dL (shape only; the value itself is the text above).
            var recent = repository.GetReadings(now.AddDays(-SyntheticHealthDataGenerator.Days), now);
            sparkValues.Clear();
            for (int i = Math.Max(0, recent.Count - 8); i < recent.Count; i++) sparkValues.Add((float)recent[i].ValueIn(GlucoseUnit.MgPerDl));
            latestSparkline.SetValues(sparkValues);
            latestUnit.text = AppFormat.UnitSymbol(unit);
            latestMeta.text = Strings.Format("home.latest.meta", AppFormat.Context(latest.Context), AppFormat.DayTime(latest.Timestamp, now), AppFormat.Ago(latest.Timestamp, now));
            latestStatus.Set(AppFormat.Level(status), AppFormat.StatusKey(status));
        }

        void RenderRecent(DateTime now, GlucoseUnit unit)
        {
            var readings = repository.GetReadings(now.AddDays(-SyntheticHealthDataGenerator.Days), now);
            for (int i = 0; i < recentRows.Length; i++)
            {
                int index = readings.Count - 1 - i; // newest first
                bool has = index >= 0;
                recentRows[i].gameObject.SetActive(has);
                if (!has) continue;
                recentRows[i].Bind(readings[index], unit, now, showDivider: i < recentRows.Length - 1 && index > 0);
            }
        }

        void RenderDoses(DateTime now)
        {
            var doses = repository.GetDoses(now);
            int taken = 0;
            for (int i = 0; i < doseRows.Length; i++)
            {
                bool has = i < doses.Count;
                doseRows[i].gameObject.SetActive(has);
                if (!has) continue;
                if (doses[i].TakenAt.HasValue) taken++;
                doseRows[i].Bind(doses[i], now, showDivider: i < Math.Min(doses.Count, doseRows.Length) - 1);
            }
            dosesSummary.text = doses.Count == 0 ? Strings.Get("home.meds.none") : Strings.Format("home.meds.summary", taken, doses.Count);
        }

        void RenderReminders(DateTime now)
        {
            var reminders = repository.GetUpcomingReminders(now, reminderRows.Length);
            for (int i = 0; i < reminderRows.Length; i++)
            {
                bool has = i < reminders.Count;
                reminderRows[i].gameObject.SetActive(has);
                if (has) reminderRows[i].Bind(reminders[i], now, showDivider: i < reminders.Count - 1);
            }
        }

        void RenderWeek(DateTime now)
        {
            // Consistency only: counts days with at least one reading. Values do not affect it.
            int logged = 0;
            for (int i = 0; i < weekDots.Length; i++)
            {
                var day = now.Date.AddDays(i - (weekDots.Length - 1));
                bool any = repository.GetReadings(day, day.AddDays(1).AddTicks(-1)).Count > 0;
                if (any) logged++;
                weekDots[i].Bind(any, day == now.Date, AppFormat.WeekdayShort(day));
            }
            weekSummary.text = Strings.Format("home.week.summary", logged, weekDots.Length);
        }
    }
}
