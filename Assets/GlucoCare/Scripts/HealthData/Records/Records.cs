using System;
using System.Collections.Generic;

namespace GlucoCare.HealthData
{
    public enum ActivityKind
    {
        Walk = 0,
        Cycling = 1,
        Strength = 2,
        Other = 3,
        Running = 4,
        Swimming = 5
    }

    /// <summary>Logged physical activity: what, when, how long, optional steps and note (the user's own words).</summary>
    public sealed class ActivityEntry
    {
        public string Id { get; }
        public ActivityKind Kind { get; }
        public DateTime Start { get; }
        public int DurationMinutes { get; }
        public int? Steps { get; }
        public string Note { get; }

        public ActivityEntry(string id, ActivityKind kind, DateTime start, int durationMinutes, string note = null, int? steps = null)
        {
            Id = id;
            Kind = kind;
            Start = start;
            DurationMinutes = durationMinutes;
            Steps = steps;
            Note = note;
        }
    }

    /// <summary>Optional personal weekly activity goal the user sets themselves. Off (null) by default.</summary>
    public sealed class ActivitySettings
    {
        public int? WeeklyGoalMinutes { get; set; }
        public ActivitySettings Clone() => new ActivitySettings { WeeklyGoalMinutes = WeeklyGoalMinutes };
    }

    /// <summary>
    /// Which local reminders the user wants. Medication reminders follow each schedule time's own
    /// switch; this adds a master switch and optional glucose-check times (minutes after midnight).
    /// </summary>
    public sealed class ReminderSettings
    {
        public bool MedicationRemindersEnabled { get; set; } = true;
        public bool GlucoseRemindersEnabled { get; set; }
        public List<int> GlucoseCheckMinutes { get; } = new List<int>();

        public ReminderSettings Clone()
        {
            var copy = new ReminderSettings { MedicationRemindersEnabled = MedicationRemindersEnabled, GlucoseRemindersEnabled = GlucoseRemindersEnabled };
            copy.GlucoseCheckMinutes.AddRange(GlucoseCheckMinutes);
            return copy;
        }
    }

    public enum ReminderKind
    {
        GlucoseCheck = 0,
        Medication = 1,
        Appointment = 2,
        Other = 3
    }

    public sealed class Reminder
    {
        public string Id { get; }
        /// <summary>User-written title, or null for app-generated reminders (the UI labels those by <see cref="Kind"/>).</summary>
        public string Title { get; }
        public DateTime Time { get; }
        public ReminderKind Kind { get; }

        public Reminder(string id, string title, DateTime time, ReminderKind kind)
        {
            Id = id;
            Title = title;
            Time = time;
            Kind = kind;
        }
    }

    public sealed class UserProfile
    {
        public string DisplayName { get; }
        public GlucoseUnit PreferredUnit { get; }

        public UserProfile(string displayName, GlucoseUnit preferredUnit)
        {
            DisplayName = displayName;
            PreferredUnit = preferredUnit;
        }
    }
}
