using System;
using System.Collections.Generic;
using System.Globalization;
using GlucoCare.App.Home;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Glucose
{
    /// <summary>
    /// Glucose tab: weekly/monthly overview (smoothed chart + descriptive statistics) and the reading
    /// history grouped by day, with context / period filters and note search. Descriptive only: no
    /// scores, rewards or judgement.
    /// </summary>
    public sealed class GlucoseScreenController : MonoBehaviour
    {
        [Header("Actions")]
        [SerializeField] Button addReading;

        [Header("Overview")]
        [SerializeField] GlucoseTrendView overview;
        [SerializeField] TMP_Text averageValue;
        [SerializeField] TMP_Text averageLabel;
        [SerializeField] TMP_Text countValue;
        [SerializeField] TMP_Text countLabel;
        [SerializeField] TMP_Text withinValue;
        [SerializeField] TMP_Text withinLabel;
        [SerializeField] TMP_Text lowestValue;
        [SerializeField] TMP_Text lowestLabel;
        [SerializeField] TMP_Text highestValue;
        [SerializeField] TMP_Text highestLabel;
        [SerializeField] TMP_Text caveat;

        [Header("History")]
        [SerializeField] ChoiceChips rangeFilter;     // 7 / 30 / 90 days
        [SerializeField] ChoiceChips contextFilter;   // All, Fasting, Before meal, After meal, Bedtime, Other
        [SerializeField] TMP_InputField search;
        [SerializeField] TMP_Text resultCount;
        [SerializeField] RectTransform list;
        [SerializeField] DayGroupView dayGroupPrefab;
        [SerializeField] ReadingRowView rowPrefab;
        [SerializeField] GameObject emptyState;
        [SerializeField] int maxRows = 150;

        static readonly int[] RangeDays = { 7, 30, 90 };
        static readonly GlucoseContext?[] ContextFilters =
            { null, GlucoseContext.Fasting, GlucoseContext.BeforeMeal, GlucoseContext.AfterMeal, GlucoseContext.Bedtime, GlucoseContext.Other };

        IHealthRepository repository;
        DisplayPreferences preferences;
        IClock clock;
        ReadingEditorSheet editor;
        bool initialized;

        readonly List<DayGroupView> groups = new List<DayGroupView>();
        readonly List<ReadingRowView> rows = new List<ReadingRowView>();
        readonly List<GlucoseReading> filtered = new List<GlucoseReading>();

        public int VisibleRowCount { get; private set; }

        public void Initialize(IHealthRepository repo, DisplayPreferences prefs, IClock time, ReadingEditorSheet sheet)
        {
            repository = repo;
            preferences = prefs;
            clock = time;
            editor = sheet;

            repository.Changed += OnDataChanged;
            preferences.UnitChanged += OnUnitChanged;
            Strings.LanguageChanged += Render;
            overview.WindowChanged += OnWindowChanged;
            rangeFilter.SelectionChanged += OnFilterChanged;
            contextFilter.SelectionChanged += OnFilterChanged;
            search.onValueChanged.AddListener(OnSearchChanged);
            addReading.onClick.AddListener(editor.OpenAdd);
            initialized = true;
            Render();
        }

        void OnEnable()
        {
            if (!initialized) return;
            Render();
            overview.PlayIntro();
        }

        void OnDestroy()
        {
            if (!initialized) return;
            repository.Changed -= OnDataChanged;
            preferences.UnitChanged -= OnUnitChanged;
            Strings.LanguageChanged -= Render;
        }

        void OnDataChanged(HealthDataChange change) { if ((change & HealthDataChange.Readings) != 0) Render(); }
        void OnUnitChanged(GlucoseUnit _) => Render();
        void OnWindowChanged(TimeSpan _) => RenderStats(clock.Now, preferences.Unit);
        void OnFilterChanged(int _) => RenderHistory(clock.Now, preferences.Unit);
        void OnSearchChanged(string _) => RenderHistory(clock.Now, preferences.Unit);

        public void Render()
        {
            if (!initialized || !isActiveAndEnabled) return;
            var now = clock.Now;
            var unit = preferences.Unit;
            overview.Render(repository, unit, now);
            RenderStats(now, unit);
            RenderHistory(now, unit);
        }

        // ---------------- Overview ----------------

        void RenderStats(DateTime now, GlucoseUnit unit)
        {
            var span = overview.CurrentSpan;
            int days = Mathf.RoundToInt((float)span.TotalDays);
            var stats = GlucoseStats.From(repository.GetReadings(now - span, now));
            string period = Strings.Plural("period.last_days", days);
            string symbol = AppFormat.UnitSymbol(unit);
            string Val(double mgDl) => AppFormat.Value(GlucoseUnits.Convert(mgDl, GlucoseUnit.MgPerDl, unit), unit) + " " + symbol;
            string dash = Strings.Get("today.carbs.value");

            averageValue.text = stats.Count > 0 ? Val(stats.AverageMgDl) : dash;
            countValue.text = stats.Count.ToString(Strings.Culture);
            withinValue.text = stats.Count > 0 ? Strings.Format("stats.percent", Math.Round(stats.WithinTargetShare * 100)) : dash;
            lowestValue.text = stats.Count > 0 ? Val(stats.LowestMgDl) : dash;
            highestValue.text = stats.Count > 0 ? Val(stats.HighestMgDl) : dash;

            averageLabel.text = Strings.Format("stats.label", Strings.Get("stats.average"), period);
            countLabel.text = Strings.Format("stats.label", Strings.Get("stats.count"), period);
            withinLabel.text = Strings.Format("stats.label", Strings.Get("stats.within"), period);
            lowestLabel.text = Strings.Format("stats.label", Strings.Get("stats.lowest"), period);
            highestLabel.text = Strings.Format("stats.label", Strings.Get("stats.highest"), period);
            caveat.text = Strings.Format("stats.caveat", AppFormat.TargetBand(unit));
        }

        // ---------------- History ----------------

        void RenderHistory(DateTime now, GlucoseUnit unit)
        {
            int days = RangeDays[Mathf.Clamp(rangeFilter.SelectedIndex, 0, RangeDays.Length - 1)];
            var context = ContextFilters[Mathf.Clamp(contextFilter.SelectedIndex, 0, ContextFilters.Length - 1)];
            string query = search.text?.Trim();

            filtered.Clear();
            var source = repository.GetReadings(now.Date.AddDays(-(days - 1)), now);
            for (int i = source.Count - 1; i >= 0; i--) // newest first
            {
                var r = source[i];
                if (context.HasValue && r.Context != context.Value) continue;
                if (!string.IsNullOrEmpty(query) && (r.Note == null ||
                    CultureInfo.InvariantCulture.CompareInfo.IndexOf(r.Note, query, CompareOptions.IgnoreCase) < 0)) continue;
                filtered.Add(r);
            }

            int shown = Mathf.Min(filtered.Count, maxRows);
            resultCount.text = filtered.Count > shown
                ? Strings.Format("history.count.capped", shown, filtered.Count)
                : AppFormat.ReadingCount(filtered.Count);
            emptyState.SetActive(filtered.Count == 0);

            int groupIndex = -1, rowIndex = 0, rowInGroup = 0;
            DateTime currentDay = DateTime.MinValue;
            DayGroupView group = null;
            for (int i = 0; i < shown; i++)
            {
                var r = filtered[i];
                if (group == null || r.Timestamp.Date != currentDay)
                {
                    currentDay = r.Timestamp.Date;
                    group = GetGroup(++groupIndex);
                    group.Heading.text = DayHeading(currentDay, now);
                    rowInGroup = group.FirstRowIndex;
                }
                var row = GetRow(rowIndex++);
                row.transform.SetParent(group.Rows, false);
                row.transform.SetSiblingIndex(rowInGroup++);
                bool lastInGroup = i + 1 >= shown || filtered[i + 1].Timestamp.Date != currentDay;
                row.Bind(r, unit, now, showDivider: !lastInGroup, timeOnly: true);
            }

            for (int g = groupIndex + 1; g < groups.Count; g++) groups[g].gameObject.SetActive(false);
            for (int k = rowIndex; k < rows.Count; k++) rows[k].gameObject.SetActive(false);
            VisibleRowCount = rowIndex;

            // Newly instantiated rows/groups must follow the current layout direction.
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }

        string DayHeading(DateTime day, DateTime now)
        {
            if (day == now.Date) return Strings.Get("entry.today");
            if (day == now.Date.AddDays(-1)) return Strings.Get("entry.yesterday");
            return AppFormat.LongDate(day);
        }

        DayGroupView GetGroup(int index)
        {
            while (groups.Count <= index) groups.Add(Instantiate(dayGroupPrefab, list, false));
            var g = groups[index];
            g.gameObject.SetActive(true);
            g.transform.SetSiblingIndex(index);
            return g;
        }

        ReadingRowView GetRow(int index)
        {
            while (rows.Count <= index)
            {
                var row = Instantiate(rowPrefab, list, false);
                row.Clicked += editor.OpenEdit;
                rows.Add(row);
            }
            var r = rows[index];
            r.gameObject.SetActive(true);
            return r;
        }

        // Test hooks (Play-mode QC drives the real UI; these just expose state).
        public ChoiceChips RangeFilter => rangeFilter;
        public ChoiceChips ContextFilter => contextFilter;
        public TMP_InputField Search => search;
        public IReadOnlyList<ReadingRowView> Rows => rows;
    }
}
