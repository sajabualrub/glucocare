using System;
using System.Collections.Generic;
using GlucoCare.App.Home;
using GlucoCare.App.Meds;
using GlucoCare.App.Nutrition;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Reports
{
    /// <summary>
    /// The report layout (on screen and in the exported image): period, glucose summary with chart,
    /// recorded medication doses, carbs per day and activity minutes, plus the default-band caveat.
    /// </summary>
    public sealed class ReportView : MonoBehaviour
    {
        [SerializeField] TMP_Text period;
        [SerializeField] TMP_Text meta;
        [SerializeField] TMP_Text glucoseAverage;
        [SerializeField] TMP_Text glucoseCount;
        [SerializeField] TMP_Text glucoseWithin;
        [SerializeField] TMP_Text glucoseLowHigh;
        [SerializeField] GlucoseTrendView trend;
        [SerializeField] TMP_Text caveat;
        [SerializeField] RecordedDosesRowView[] medicationRows = Array.Empty<RecordedDosesRowView>();
        [SerializeField] GameObject medicationEmpty;
        [SerializeField] TMP_Text carbsSummary;
        [SerializeField] MealBarRowView[] carbDays = Array.Empty<MealBarRowView>();   // 7 rows, weekly report only
        [SerializeField] GameObject carbDaysBlock;
        [SerializeField] TMP_Text activitySummary;

        public string PeriodText => period.text;
        public string GlucoseAverageText => glucoseAverage.text;

        public void Bind(ReportData d, IHealthRepository repo, GlucoseUnit unit)
        {
            period.text = Strings.Format(d.Period == ReportPeriod.Week ? "report.period.week" : "report.period.month",
                AppFormat.ShortDate(d.From), AppFormat.ShortDate(d.To));
            string source = Strings.Get(d.Source == DataSource.SyntheticInMemory ? "report.source.sample" : "report.source.local");
            meta.text = string.IsNullOrWhiteSpace(d.Name)
                ? Strings.Format("report.meta", AppFormat.LongDate(d.GeneratedAt), source)
                : Strings.Format("report.meta.name", d.Name, AppFormat.LongDate(d.GeneratedAt), source);

            string dash = Strings.Get("today.carbs.value");
            string Val(double mgDl) => AppFormat.Value(GlucoseUnits.Convert(mgDl, GlucoseUnit.MgPerDl, unit), unit) + " " + AppFormat.UnitSymbol(unit);
            var g = d.Glucose;
            glucoseAverage.text = g.Count > 0 ? Val(g.AverageMgDl) : dash;
            glucoseCount.text = AppFormat.ReadingCount(g.Count);
            glucoseWithin.text = g.Count > 0 ? Strings.Format("stats.percent", Math.Round(g.WithinTargetShare * 100)) : dash;
            glucoseLowHigh.text = Strings.Format("report.glucose.low_high", d.LowCount, d.HighCount);
            trend.SetWindow(d.Period == ReportPeriod.Week ? 0 : 1);
            trend.FixedStart = d.From; // chart covers exactly the report period (calendar days to now)
            trend.Render(repo, unit, d.To);
            caveat.text = Strings.Format("report.caveat", AppFormat.TargetBand(unit));

            for (int i = 0; i < medicationRows.Length; i++)
            {
                bool has = i < d.Medications.Count;
                medicationRows[i].gameObject.SetActive(has);
                if (has)
                {
                    var m = d.Medications[i];
                    medicationRows[i].Bind(m.name, m.strength, m.taken, m.scheduled, showDivider: i < Math.Min(d.Medications.Count, medicationRows.Length) - 1);
                }
            }
            medicationEmpty.SetActive(d.Medications.Count == 0);

            carbsSummary.text = d.CarbDaysLogged > 0
                ? Strings.Format("report.carbs.summary", AppFormat.Carbs(d.CarbsAveragePerLoggedDay), d.CarbDaysLogged, d.Days)
                : Strings.Get("report.carbs.none");
            bool weekly = d.Period == ReportPeriod.Week && d.CarbDaysLogged > 0;
            carbDaysBlock.SetActive(weekly);
            if (weekly)
            {
                double max = 0;
                foreach (var c in d.CarbsByDay) max = Math.Max(max, c.carbs);
                for (int i = 0; i < carbDays.Length; i++)
                {
                    bool has = i < d.CarbsByDay.Count;
                    carbDays[i].gameObject.SetActive(has);
                    if (!has) continue;
                    var c = d.CarbsByDay[i];
                    carbDays[i].BindRaw(AppFormat.ShortDate(c.day), c.logged ? AppFormat.Carbs(c.carbs) : Strings.Get("report.not_logged"),
                        max > 0 ? (float)(c.carbs / max) : 0f);
                }
            }

            activitySummary.text = Strings.Format("report.activity.summary", AppFormat.Minutes(d.ActivityMinutes), Strings.Plural("activity.sessions", d.ActivitySessions));

            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }
    }
}
