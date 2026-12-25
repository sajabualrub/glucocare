using System;
using System.Collections.Generic;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Home
{
    /// <summary>
    /// Trend card with selectable time windows (dashboard: 24 h / 7 days; Glucose tab: 7 / 30 days),
    /// axis labels in the display unit and the target band legend.
    /// </summary>
    public sealed class GlucoseTrendView : MonoBehaviour
    {
        [SerializeField] TrendChartGraphic chart;
        [SerializeField] SegmentedControl windowControl;
        [SerializeField] RectTransform yAxis;
        [SerializeField] RectTransform xAxis;
        [SerializeField] TMP_Text unitLabel;
        [SerializeField] TMP_Text legend;
        [SerializeField] TMP_Text summary;
        [SerializeField] TMP_Text emptyState;
        [SerializeField] TMP_Text[] yLabels = Array.Empty<TMP_Text>();
        [SerializeField] TMP_Text[] xLabels = Array.Empty<TMP_Text>();
        [Tooltip("Window length in hours for each segment of the window control.")]
        [SerializeField] int[] windowHours = { 24, 168 };
        [SerializeField] int windowIndex = 1;

        static readonly float[] YTicksMgDl = { 70f, 180f, 250f };

        IHealthRepository repository;
        DateTime now;
        GlucoseUnit unit;

        /// <summary>Raised when the user picks another window (after re-rendering).</summary>
        public event Action<TimeSpan> WindowChanged;

        public TimeSpan CurrentSpan => TimeSpan.FromHours(windowHours[Mathf.Clamp(windowIndex, 0, windowHours.Length - 1)]);

        /// <summary>Line draw-in, played when the screen appears.</summary>
        public void PlayIntro() => chart.PlayReveal();

        void OnEnable()
        {
            if (windowControl != null) windowControl.SelectionChanged += OnWindowChanged;
        }

        void OnDisable()
        {
            if (windowControl != null) windowControl.SelectionChanged -= OnWindowChanged;
        }

        /// <summary>Selects a window without re-rendering (the report sets it, then calls Render).</summary>
        public void SetWindow(int index) => windowIndex = Mathf.Clamp(index, 0, windowHours.Length - 1);

        void OnWindowChanged(int index)
        {
            windowIndex = index;
            if (repository != null)
            {
                Render(repository, unit, now);
                chart.PlayReveal();
            }
            WindowChanged?.Invoke(CurrentSpan);
        }

        /// <summary>
        /// Optional fixed start (reports): when set, the chart spans exactly [start, now] so it matches
        /// the report period; otherwise it is the rolling window chosen by the control.
        /// </summary>
        public DateTime? FixedStart { get; set; }

        public void Render(IHealthRepository repo, GlucoseUnit displayUnit, DateTime currentTime)
        {
            repository = repo;
            unit = displayUnit;
            now = currentTime;
            windowControl.Select(windowIndex, notify: false);

            var span = FixedStart.HasValue && FixedStart.Value < now ? now - FixedStart.Value : CurrentSpan;
            bool hourly = span.TotalHours <= 24;
            var from = now - span;
            var readings = repo.GetReadings(from, now);

            var points = new List<TrendChartGraphic.Point>(readings.Count);
            int inRange = 0;
            float maxValue = 0f;
            foreach (var r in readings)
            {
                var status = GlucoseRange.Classify(r);
                if (status == GlucoseRangeStatus.InRange) inRange++;
                maxValue = Mathf.Max(maxValue, (float)r.ValueIn(GlucoseUnit.MgPerDl));
                points.Add(new TrendChartGraphic.Point
                {
                    x = (float)((r.Timestamp - from).TotalSeconds / span.TotalSeconds),
                    mgDl = (float)r.ValueIn(GlucoseUnit.MgPerDl),
                    status = status
                });
            }
            // Range hugs the data (less empty space above the plot) but always shows the whole target band.
            float top = Mathf.Clamp(Mathf.Ceil((Mathf.Max(maxValue, (float)GlucoseRange.TargetHighMgDl) + 10f) / 10f) * 10f, 190f, 320f);
            chart.SetRange(40f, top);
            chart.SetPoints(points);

            // Y axis: tick labels positioned by anchors so they track the chart at any resolution.
            for (int i = 0; i < yLabels.Length && i < YTicksMgDl.Length; i++)
            {
                float n = chart.Normalize(YTicksMgDl[i]);
                var rt = yLabels[i].rectTransform;
                rt.anchorMin = new Vector2(0, n);
                rt.anchorMax = new Vector2(1, n);
                // Labels hug the plot: the gap (negative sizeDelta) sits on the plot side, which is
                // left of the axis in RTL (the axis column is mirrored to the right by RectMirror).
                rt.pivot = new Vector2(Strings.IsRightToLeft ? 1f : 0f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                yLabels[i].gameObject.SetActive(YTicksMgDl[i] <= top);
                yLabels[i].text = AppFormat.Value(GlucoseUnits.Convert(YTicksMgDl[i], GlucoseUnit.MgPerDl, unit), unit);
            }
            unitLabel.text = AppFormat.UnitSymbol(unit);

            // X axis: evenly spaced time labels, last one is "Now".
            for (int i = 0; i < xLabels.Length; i++)
            {
                float f = xLabels.Length == 1 ? 1f : i / (float)(xLabels.Length - 1);
                var t = from + TimeSpan.FromSeconds(span.TotalSeconds * f);
                var rt = xLabels[i].rectTransform;
                rt.anchorMin = new Vector2(f, 0);
                rt.anchorMax = new Vector2(f, 1);
                rt.pivot = new Vector2(f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                xLabels[i].alignment = f <= 0f ? TextAlignmentOptions.MidlineLeft : f >= 1f ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Midline;
                xLabels[i].text = i == xLabels.Length - 1 ? Strings.Get("time.now")
                    : hourly ? AppFormat.Time(t) : AppFormat.AxisDay(t);
            }

            legend.text = Strings.Format("home.trend.legend", AppFormat.TargetBand(unit));
            summary.text = readings.Count == 0 ? "" : Strings.Format("home.trend.summary", AppFormat.ReadingCount(readings.Count), inRange);
            emptyState.gameObject.SetActive(readings.Count == 0);
            emptyState.text = Strings.Get(hourly ? "home.trend.empty_24h" : span.TotalDays <= 7 ? "home.trend.empty_7d" : "home.trend.empty_period");
        }
    }
}
