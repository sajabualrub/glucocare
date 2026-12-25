using System;
using System.Collections.Generic;
using System.Linq;
using GlucoCare.App.Persistence;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;

namespace GlucoCare.App.Engagement
{
    /// <summary>
    /// Gentle, factual notes about LOGGING over the last 7 days and optional personal goals. Never
    /// about glucose values, never streaks, loss or blame. The user can turn all of it off in Profile.
    /// </summary>
    public static class WeeklySummary
    {
        /// <summary>Logging milestones: total distinct days with at least one reading.</summary>
        public static readonly int[] MilestoneDays = { 7, 30, 100, 365 };

        public static bool Enabled => !AppState.Data.engagementDisabled;

        public static int? ReadingsPerDayGoal => AppState.Data.readingsPerDayGoal > 0 ? AppState.Data.readingsPerDayGoal : (int?)null;

        public static void SetEnabled(bool on)
        {
            AppState.Data.engagementDisabled = !on;
            AppState.MarkChanged();
        }

        public static void SetReadingsGoal(int? perDay)
        {
            AppState.Data.readingsPerDayGoal = perDay.HasValue && perDay.Value > 0 ? perDay.Value : -1;
            AppState.MarkChanged();
        }

        /// <summary>Localized lines for the Home card; empty when there is nothing logged this week.</summary>
        public static List<string> Lines(IHealthRepository repo, DateTime now)
        {
            var lines = new List<string>();
            var from = now.Date.AddDays(-6);
            var readings = repo.GetReadings(from, now);
            int readingDays = readings.Select(r => r.Timestamp.Date).Distinct().Count();
            if (readingDays > 0) lines.Add(Strings.Format("engage.readings_days", readingDays));

            int dosesTaken = 0;
            for (int back = 0; back < 7; back++)
                foreach (var d in repo.GetDoses(now.Date.AddDays(-back)))
                    if (d.StateAt(now) == DoseState.Taken) dosesTaken++;
            if (dosesTaken > 0) lines.Add(Strings.Format("engage.doses", dosesTaken));

            int mealDays = repo.GetFoodEntries(from, now).Select(f => f.Day).Distinct().Count();
            if (mealDays > 0) lines.Add(Strings.Format("engage.meal_days", mealDays));

            int minutes = repo.GetActivities(from, now).Sum(a => a.DurationMinutes);
            var activityGoal = repo.GetActivitySettings().WeeklyGoalMinutes;
            if (minutes > 0 || activityGoal.HasValue)
                lines.Add(activityGoal.HasValue
                    ? Strings.Format("engage.activity_goal", AppFormat.Minutes(minutes), AppFormat.Minutes(activityGoal.Value))
                    : Strings.Format("engage.activity", AppFormat.Minutes(minutes)));

            if (ReadingsPerDayGoal.HasValue)
            {
                int today = repo.GetReadings(now.Date, now).Count;
                lines.Add(Strings.Format("engage.readings_goal", today, ReadingsPerDayGoal.Value));
            }

            var milestone = MilestoneReachedThisWeek(repo, now);
            if (milestone.HasValue) lines.Add(Strings.Format("engage.milestone", milestone.Value));
            return lines;
        }

        /// <summary>A logging milestone crossed during the last 7 days (consistency only; never values).</summary>
        public static int? MilestoneReachedThisWeek(IHealthRepository repo, DateTime now)
        {
            var all = repo.GetReadings(DateTime.MinValue, now).Select(r => r.Timestamp.Date).Distinct().ToList();
            int total = all.Count;
            int before = all.Count(d => d < now.Date.AddDays(-6));
            foreach (int m in MilestoneDays.Reverse())
                if (total >= m && before < m) return m;
            return null;
        }
    }
}
