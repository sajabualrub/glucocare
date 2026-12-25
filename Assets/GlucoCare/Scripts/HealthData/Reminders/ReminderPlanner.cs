using System;
using System.Collections.Generic;
using System.Linq;

namespace GlucoCare.HealthData
{
    public enum PlannedReminderKind { Medication = 0, GlucoseCheck = 1 }

    /// <summary>One local notification to schedule. Text is built by the App layer (localized, neutral).</summary>
    public readonly struct PlannedReminder
    {
        /// <summary>Stable identifier (same reminder → same id) so rescheduling replaces, not duplicates.</summary>
        public readonly int Id;
        public readonly DateTime FireAt;
        public readonly PlannedReminderKind Kind;
        /// <summary>Medication name only (no dose); null for glucose checks.</summary>
        public readonly string MedicationName;
        /// <summary>The scheduled time the reminder is for (dose time or check time).</summary>
        public readonly DateTime ForTime;

        public PlannedReminder(int id, DateTime fireAt, PlannedReminderKind kind, string medicationName, DateTime forTime)
        {
            Id = id;
            FireAt = fireAt;
            Kind = kind;
            MedicationName = medicationName;
            ForTime = forTime;
        }
    }

    /// <summary>
    /// Computes the next local reminders from the user's settings: each medication schedule time with
    /// its reminder switched on (minus its lead time) on the days the plan applies, and the optional
    /// glucose-check times. Skips anything already past, doses already recorded, and paused or
    /// finished plans. Capped (iOS allows 64 pending notifications).
    /// </summary>
    public static class ReminderPlanner
    {
        public const int DefaultHorizonDays = 7;
        public const int MaxPending = 60;

        public static List<PlannedReminder> Plan(IHealthRepository repo, DateTime now, int horizonDays = DefaultHorizonDays, int maxCount = MaxPending)
        {
            var settings = repo.GetReminderSettings();
            var result = new List<PlannedReminder>();
            if (settings.MedicationRemindersEnabled)
            {
                foreach (var med in repo.GetMedications())
                {
                    foreach (var time in med.Times)
                    {
                        if (!time.ReminderOn) continue;
                        for (int d = 0; d <= horizonDays; d++)
                        {
                            var day = now.Date.AddDays(d);
                            if (!med.IsScheduledOn(day)) continue;
                            var doseTime = day + time.TimeOfDay;
                            var fireAt = doseTime.AddMinutes(-Math.Max(0, time.ReminderLeadMinutes));
                            if (fireAt <= now) continue;
                            var dose = repo.GetDose(DoseSchedule.DoseId(med.Id, doseTime));
                            if (dose != null && dose.IsRecorded) continue; // already taken or skipped
                            result.Add(new PlannedReminder(StableId("med:" + med.Id + "@" + doseTime.ToString("yyyyMMddHHmm")),
                                fireAt, PlannedReminderKind.Medication, med.Name, doseTime));
                        }
                    }
                }
            }
            if (settings.GlucoseRemindersEnabled)
            {
                foreach (int minutes in settings.GlucoseCheckMinutes.Distinct())
                {
                    for (int d = 0; d <= horizonDays; d++)
                    {
                        var at = now.Date.AddDays(d).AddMinutes(minutes);
                        if (at <= now) continue;
                        result.Add(new PlannedReminder(StableId("glucose@" + at.ToString("yyyyMMddHHmm")), at, PlannedReminderKind.GlucoseCheck, null, at));
                    }
                }
            }
            return result.OrderBy(r => r.FireAt).Take(maxCount).ToList();
        }

        /// <summary>Deterministic positive 31-bit id (FNV-1a) so the same reminder keeps its id across runs.</summary>
        public static int StableId(string key)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in key) { hash ^= c; hash *= 16777619; }
                return (int)(hash & 0x7FFFFFFF) | 1;
            }
        }
    }
}
