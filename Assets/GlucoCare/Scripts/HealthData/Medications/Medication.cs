using System;
using System.Collections.Generic;
using System.Globalization;

namespace GlucoCare.HealthData
{
    public enum MedicationForm
    {
        Tablet = 0,
        Capsule = 1,
        InjectionPen = 2, // injection / insulin pen
        Liquid = 3,
        Other = 4
    }

    /// <summary>Days of the week a medication is scheduled on (bit = <see cref="DayOfWeek"/>).</summary>
    [Flags]
    public enum WeekDays
    {
        None = 0,
        Sunday = 1 << 0,
        Monday = 1 << 1,
        Tuesday = 1 << 2,
        Wednesday = 1 << 3,
        Thursday = 1 << 4,
        Friday = 1 << 5,
        Saturday = 1 << 6,
        Every = 127
    }

    public static class WeekDaysExtensions
    {
        public static WeekDays Of(DayOfWeek day) => (WeekDays)(1 << (int)day);
        public static bool Includes(this WeekDays days, DayOfWeek day) => (days & Of(day)) != 0;
    }

    /// <summary>One time of day from the prescriber's schedule, plus the user's reminder setting for it.</summary>
    public sealed class ScheduleTime
    {
        public int Hour { get; set; }
        public int Minute { get; set; }
        /// <summary>Stored preference only. Device notifications are not implemented yet.</summary>
        public bool ReminderOn { get; set; }
        /// <summary>How many minutes before the dose the reminder should appear (0 = at the dose time).</summary>
        public int ReminderLeadMinutes { get; set; }

        public ScheduleTime(int hour, int minute, bool reminderOn = true, int reminderLeadMinutes = 0)
        {
            Hour = hour;
            Minute = minute;
            ReminderOn = reminderOn;
            ReminderLeadMinutes = reminderLeadMinutes;
        }

        public TimeSpan TimeOfDay => new TimeSpan(Hour, Minute, 0);
        public ScheduleTime Clone() => new ScheduleTime(Hour, Minute, ReminderOn, ReminderLeadMinutes);
    }

    /// <summary>
    /// A medication exactly as the user's prescriber set it. Every text field is the user's own
    /// words: GlucoCare stores <see cref="DoseNote"/> as free text and never parses, calculates,
    /// suggests or changes a dose.
    /// </summary>
    public sealed class Medication
    {
        public string Id { get; }
        public string Name { get; set; }
        /// <summary>Free text as on the label, e.g. "500 mg".</summary>
        public string Strength { get; set; }
        public MedicationForm Form { get; set; }
        /// <summary>Free text, e.g. "As prescribed by your doctor". Never a number the app computes with.</summary>
        public string DoseNote { get; set; }
        /// <summary>Free text, e.g. "With food".</summary>
        public string Instructions { get; set; }
        public string PrescribedBy { get; set; }
        public List<ScheduleTime> Times { get; } = new List<ScheduleTime>();
        public WeekDays Days { get; set; } = WeekDays.Every;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool Paused { get; set; }

        public Medication(string id) => Id = id;

        /// <summary>True when the plan has doses on <paramref name="day"/> (paused medications have none).</summary>
        public bool IsScheduledOn(DateTime day)
        {
            var d = day.Date;
            return !Paused && d >= StartDate.Date && (!EndDate.HasValue || d <= EndDate.Value.Date) && Days.Includes(d.DayOfWeek);
        }

        public Medication Clone()
        {
            var copy = new Medication(Id)
            {
                Name = Name, Strength = Strength, Form = Form, DoseNote = DoseNote, Instructions = Instructions,
                PrescribedBy = PrescribedBy, Days = Days, StartDate = StartDate, EndDate = EndDate, Paused = Paused
            };
            foreach (var t in Times) copy.Times.Add(t.Clone());
            return copy;
        }
    }

    public enum DoseStatus
    {
        Taken = 0,
        Skipped = 1
    }

    /// <summary>Optional reason the user gives for skipping. Recorded as-is; never interpreted.</summary>
    public enum SkipReason
    {
        None = 0,
        NotWithMe = 1,
        RanOut = 2,
        CareTeamAdvice = 3,
        Other = 4
    }

    /// <summary>
    /// What the user recorded for one scheduled dose. Keeps a snapshot of the name and strength so
    /// history survives editing or deleting the medication.
    /// </summary>
    public sealed class DoseRecord
    {
        public string DoseId { get; }
        public string MedicationId { get; }
        public string MedicationName { get; }
        public string Strength { get; }
        public DateTime ScheduledTime { get; }
        public DoseStatus Status { get; }
        /// <summary>When it was taken (Taken) or when the skip was recorded (Skipped).</summary>
        public DateTime RecordedAt { get; }
        public SkipReason Reason { get; }

        public DoseRecord(string doseId, string medicationId, string medicationName, string strength, DateTime scheduledTime,
            DoseStatus status, DateTime recordedAt, SkipReason reason = SkipReason.None)
        {
            DoseId = doseId;
            MedicationId = medicationId;
            MedicationName = medicationName;
            Strength = strength;
            ScheduledTime = scheduledTime;
            Status = status;
            RecordedAt = recordedAt;
            Reason = reason;
        }
    }

    public enum DoseState
    {
        Upcoming = 0,
        Due = 1,      // scheduled time passed recently, nothing recorded yet
        Taken = 2,
        Skipped = 3,
        Missed = 4    // nothing recorded and the due window has passed
    }

    public enum DayPart
    {
        Morning = 0,   // 05:00–11:59
        Afternoon = 1, // 12:00–16:59
        Evening = 2,   // 17:00–20:59
        Night = 3      // 21:00–04:59
    }

    /// <summary>One scheduled dose on a given day, joined with what the user recorded for it (if anything).</summary>
    public sealed class MedicationDose
    {
        public string Id { get; }
        public string MedicationId { get; }
        public string MedicationName { get; }
        public string Strength { get; }
        public MedicationForm Form { get; }
        public string Instructions { get; }
        public string DoseNote { get; }
        public DateTime ScheduledTime { get; }
        public DoseRecord Record { get; }

        public MedicationDose(string id, string medicationId, string medicationName, string strength, MedicationForm form,
            string instructions, string doseNote, DateTime scheduledTime, DoseRecord record)
        {
            Id = id;
            MedicationId = medicationId;
            MedicationName = medicationName;
            Strength = strength;
            Form = form;
            Instructions = instructions;
            DoseNote = doseNote;
            ScheduledTime = scheduledTime;
            Record = record;
        }

        public DateTime? TakenAt => Record != null && Record.Status == DoseStatus.Taken ? Record.RecordedAt : (DateTime?)null;
        public bool IsRecorded => Record != null;

        public DoseState StateAt(DateTime now)
        {
            if (Record != null) return Record.Status == DoseStatus.Taken ? DoseState.Taken : DoseState.Skipped;
            if (ScheduledTime > now) return DoseState.Upcoming;
            return now - ScheduledTime <= DoseSchedule.DueWindow ? DoseState.Due : DoseState.Missed;
        }
    }

    public static class DoseSchedule
    {
        /// <summary>
        /// How long after its time an unrecorded dose shows as "Due" before it shows as "Missed".
        /// A display convention only (not clinical guidance); placeholder pending product review.
        /// </summary>
        public static readonly TimeSpan DueWindow = TimeSpan.FromHours(2);

        public static string DoseId(string medicationId, DateTime scheduled) =>
            medicationId + "@" + scheduled.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);

        public static bool TryParseDoseId(string doseId, out string medicationId, out DateTime scheduled)
        {
            medicationId = null;
            scheduled = default;
            int at = doseId?.LastIndexOf('@') ?? -1;
            if (at <= 0) return false;
            medicationId = doseId.Substring(0, at);
            return DateTime.TryParseExact(doseId.Substring(at + 1), "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out scheduled);
        }

        public static DayPart PartOf(DateTime t)
        {
            int h = t.Hour;
            if (h >= 5 && h < 12) return DayPart.Morning;
            if (h >= 12 && h < 17) return DayPart.Afternoon;
            if (h >= 17 && h < 21) return DayPart.Evening;
            return DayPart.Night;
        }
    }
}
