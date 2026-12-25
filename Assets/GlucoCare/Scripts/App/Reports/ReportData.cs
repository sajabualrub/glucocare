using System;
using System.Collections.Generic;
using GlucoCare.HealthData;

namespace GlucoCare.App.Reports
{
    public enum ReportPeriod { Week = 0, Month = 1 }

    /// <summary>
    /// Descriptive summary of what was recorded in a period (last 7 or 30 days ending today).
    /// Counts and averages only: no scores, targets or advice.
    /// </summary>
    public sealed class ReportData
    {
        public ReportPeriod Period;
        public DateTime From, To, GeneratedAt;
        public int Days;
        public DataSource Source;
        public string Name;

        public GlucoseStats Glucose;
        public int LowCount, HighCount;

        public readonly List<(string name, string strength, int taken, int scheduled)> Medications = new List<(string, string, int, int)>();
        public readonly List<(DateTime day, double carbs, bool logged)> CarbsByDay = new List<(DateTime, double, bool)>();
        public int CarbDaysLogged;
        public double CarbsAveragePerLoggedDay;

        public int ActivityMinutes, ActivitySessions;

        public static ReportData Build(IHealthRepository repo, ReportPeriod period, DateTime now)
        {
            int days = period == ReportPeriod.Week ? 7 : 30;
            var d = new ReportData
            {
                Period = period, Days = days, To = now, From = now.Date.AddDays(-(days - 1)), GeneratedAt = now,
                Source = repo.Source, Name = repo.Profile.DisplayName
            };

            var readings = repo.GetReadings(d.From, now);
            d.Glucose = GlucoseStats.From(readings);
            foreach (var r in readings)
            {
                var s = GlucoseRange.Classify(r);
                if (s == GlucoseRangeStatus.Low || s == GlucoseRangeStatus.VeryLow) d.LowCount++;
                else if (s == GlucoseRangeStatus.High || s == GlucoseRangeStatus.VeryHigh) d.HighCount++;
            }

            // Medication: doses due so far in the period, and how many were recorded as taken.
            var taken = new Dictionary<string, int>();
            var total = new Dictionary<string, int>();
            for (int back = 0; back < days; back++)
                foreach (var dose in repo.GetDoses(now.Date.AddDays(-back)))
                {
                    if (dose.ScheduledTime > now) continue;
                    total[dose.MedicationId] = (total.TryGetValue(dose.MedicationId, out var t) ? t : 0) + 1;
                    if (dose.StateAt(now) == DoseState.Taken) taken[dose.MedicationId] = (taken.TryGetValue(dose.MedicationId, out var k) ? k : 0) + 1;
                }
            foreach (var m in repo.GetMedications())
                d.Medications.Add((m.Name, m.Strength, taken.TryGetValue(m.Id, out var x) ? x : 0, total.TryGetValue(m.Id, out var y) ? y : 0));

            // Carbs per day (estimates the user logged).
            double carbTotal = 0;
            for (int back = days - 1; back >= 0; back--)
            {
                var day = now.Date.AddDays(-back);
                var entries = repo.GetFoodEntries(day);
                double c = 0;
                foreach (var e in entries) c += e.Carbs;
                d.CarbsByDay.Add((day, c, entries.Count > 0));
                if (entries.Count > 0) { d.CarbDaysLogged++; carbTotal += c; }
            }
            d.CarbsAveragePerLoggedDay = d.CarbDaysLogged > 0 ? carbTotal / d.CarbDaysLogged : 0;

            foreach (var a in repo.GetActivities(d.From, now))
            {
                d.ActivityMinutes += a.DurationMinutes;
                d.ActivitySessions++;
            }
            return d;
        }
    }
}
