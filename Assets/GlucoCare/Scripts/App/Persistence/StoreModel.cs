using System;
using System.Collections.Generic;
using GlucoCare.HealthData;

namespace GlucoCare.App.Persistence
{
    // Serializable (JsonUtility) storage model. Dates are local DateTime ticks; "has" flags stand in
    // for nullable values. Change only together with LocalHealthStore.SchemaVersion + a migration.

    [Serializable] public sealed class StoreDto
    {
        public int schemaVersion;
        public long savedAtUtcTicks;
        public AppStateDto app = new AppStateDto();
        public string displayName;
        public int unit;
        public int source;
        public ReadingDto[] readings = Array.Empty<ReadingDto>();
        public MedicationDto[] medications = Array.Empty<MedicationDto>();
        public DoseDto[] doses = Array.Empty<DoseDto>();
        public ActivityDto[] activities = Array.Empty<ActivityDto>();
        public ReminderDto[] reminders = Array.Empty<ReminderDto>();
        public FoodDto[] foods = Array.Empty<FoodDto>();
        public MealNoteDto[] mealNotes = Array.Empty<MealNoteDto>();
        public string[] favouriteFoods = Array.Empty<string>();
        public bool carbTargetEnabled;
        public int carbTarget = -1;
        public int weeklyActivityGoal = -1;
        public bool medicationReminders = true;
        public bool glucoseReminders;
        public int[] glucoseReminderMinutes = Array.Empty<int>();
    }

    [Serializable] public sealed class AppStateDto
    {
        public bool onboardingCompleted;
        public int disclaimerVersion;
        public long disclaimerAcknowledgedUtcTicks;
        public bool demoOffered;
        public bool notificationsAsked;
        public bool notificationsAllowed;

        // Cloud (milestone 3). The refresh token lives only here: inside the encrypted store whose key is
        // held by the platform keystore. Never in PlayerPrefs. The access token is kept in memory only.
        public string cloudUserId;
        public string cloudEmail;
        public string cloudRefreshToken;
        public string syncStateJson;
        public long lastSuccessfulCloudRequestUtcTicks;

        // Care team (local until a backend is configured) and consent history (never deleted).
        public CareShareDto[] careShares = Array.Empty<CareShareDto>();
        public ConsentEventDto[] consentEvents = Array.Empty<ConsentEventDto>();

        // Engagement: weekly summary and logging notes (on by default; user can turn off).
        public bool engagementDisabled;
        public int readingsPerDayGoal = -1;
        public int[] milestonesShown = Array.Empty<int>();
    }

    /// <summary>Matches public.care_links (cloud-ready). Status: pending / active / revoked.</summary>
    [Serializable] public sealed class CareShareDto
    {
        public string id, inviteType, inviteValue, clinicianName, status, consentVersion;
        public string[] scopes = Array.Empty<string>();
        public long createdUtcTicks, expiresUtcTicks, revokedUtcTicks;
    }

    /// <summary>Matches public.consents: what was agreed, when, for how long; revocations are new events.</summary>
    [Serializable] public sealed class ConsentEventDto
    {
        public string shareId, action, consentVersion, textSha256;
        public string[] scopes = Array.Empty<string>();
        public long atUtcTicks, expiresUtcTicks;
    }

    [Serializable] public sealed class ReadingDto { public string id; public double value; public int unit; public long time; public int context; public string note; }
    [Serializable] public sealed class TimeDto { public int hour, minute; public bool reminderOn; public int lead; }
    [Serializable] public sealed class MedicationDto
    {
        public string id, name, strength, doseNote, instructions, prescribedBy;
        public int form, days;
        public long start; public bool hasEnd; public long end;
        public bool paused;
        public TimeDto[] times = Array.Empty<TimeDto>();
    }
    [Serializable] public sealed class DoseDto { public string doseId, medicationId, name, strength; public long scheduled, recordedAt; public int status, reason; }
    [Serializable] public sealed class ActivityDto { public string id, note; public int kind, minutes; public long start; public bool hasSteps; public int steps; }
    [Serializable] public sealed class ReminderDto { public string id, title; public long time; public int kind; }
    [Serializable] public sealed class FoodDto
    {
        public string id, foodId, nameEn, nameAr, portionEn, portionAr;
        public long day, loggedAt;
        public int meal; public bool hasCategory; public int category;
        public bool hasPortionGrams; public double portionGrams;
        public double quantity; public bool hasGrams; public double grams; public double carbs;
    }
    [Serializable] public sealed class MealNoteDto { public long day; public int meal; public string note; }

    /// <summary>App state that is not health data and not a display preference (kept in the encrypted store, not PlayerPrefs).</summary>
    public static class AppState
    {
        public static AppStateDto Data { get; private set; } = new AppStateDto();
        /// <summary>Raised when something should be saved.</summary>
        public static event Action Changed;
        public static void Replace(AppStateDto data) => Data = data ?? new AppStateDto();
        public static void MarkChanged() => Changed?.Invoke();
    }

    public static class StoreMapper
    {
        static string N(string s) => string.IsNullOrEmpty(s) ? null : s;

        public static StoreDto ToDto(HealthSnapshot s, int schemaVersion)
        {
            var d = new StoreDto
            {
                schemaVersion = schemaVersion,
                savedAtUtcTicks = DateTime.UtcNow.Ticks,
                app = AppState.Data,
                displayName = s.Profile?.DisplayName ?? string.Empty,
                unit = (int)(s.Profile?.PreferredUnit ?? GlucoseUnit.MgPerDl),
                source = (int)s.Source,
                favouriteFoods = s.FavouriteFoods.ToArray(),
                carbTargetEnabled = s.Nutrition.TargetEnabled,
                carbTarget = s.Nutrition.DailyCarbTargetGrams ?? -1,
                weeklyActivityGoal = s.Activity.WeeklyGoalMinutes ?? -1,
                medicationReminders = s.ReminderSettings.MedicationRemindersEnabled,
                glucoseReminders = s.ReminderSettings.GlucoseRemindersEnabled,
                glucoseReminderMinutes = s.ReminderSettings.GlucoseCheckMinutes.ToArray(),
            };
            d.readings = s.Readings.ConvertAll(r => new ReadingDto { id = r.Id, value = r.Value, unit = (int)r.Unit, time = r.Timestamp.Ticks, context = (int)r.Context, note = r.Note }).ToArray();
            d.medications = s.Medications.ConvertAll(m => new MedicationDto
            {
                id = m.Id, name = m.Name, strength = m.Strength, doseNote = m.DoseNote, instructions = m.Instructions, prescribedBy = m.PrescribedBy,
                form = (int)m.Form, days = (int)m.Days, start = m.StartDate.Ticks, hasEnd = m.EndDate.HasValue, end = m.EndDate?.Ticks ?? 0, paused = m.Paused,
                times = m.Times.ConvertAll(t => new TimeDto { hour = t.Hour, minute = t.Minute, reminderOn = t.ReminderOn, lead = t.ReminderLeadMinutes }).ToArray()
            }).ToArray();
            d.doses = s.DoseRecords.ConvertAll(r => new DoseDto
            {
                doseId = r.DoseId, medicationId = r.MedicationId, name = r.MedicationName, strength = r.Strength,
                scheduled = r.ScheduledTime.Ticks, recordedAt = r.RecordedAt.Ticks, status = (int)r.Status, reason = (int)r.Reason
            }).ToArray();
            d.activities = s.Activities.ConvertAll(a => new ActivityDto
            {
                id = a.Id, note = a.Note, kind = (int)a.Kind, minutes = a.DurationMinutes, start = a.Start.Ticks, hasSteps = a.Steps.HasValue, steps = a.Steps ?? 0
            }).ToArray();
            d.reminders = s.Reminders.ConvertAll(r => new ReminderDto { id = r.Id, title = r.Title, time = r.Time.Ticks, kind = (int)r.Kind }).ToArray();
            d.foods = s.FoodEntries.ConvertAll(f => new FoodDto
            {
                id = f.Id, foodId = f.FoodId, nameEn = f.NameEn, nameAr = f.NameAr, portionEn = f.PortionLabelEn, portionAr = f.PortionLabelAr,
                day = f.Day.Ticks, loggedAt = f.LoggedAt.Ticks, meal = (int)f.Meal, hasCategory = f.Category.HasValue, category = (int)(f.Category ?? 0),
                hasPortionGrams = f.PortionGrams.HasValue, portionGrams = f.PortionGrams ?? 0, quantity = f.Quantity,
                hasGrams = f.Grams.HasValue, grams = f.Grams ?? 0, carbs = f.Carbs
            }).ToArray();
            var notes = new List<MealNoteDto>();
            foreach (var kv in s.MealNotes) notes.Add(new MealNoteDto { day = kv.Key.day.Ticks, meal = (int)kv.Key.meal, note = kv.Value });
            d.mealNotes = notes.ToArray();
            return d;
        }

        public static HealthSnapshot FromDto(StoreDto d)
        {
            var s = new HealthSnapshot
            {
                Profile = new UserProfile(d.displayName ?? string.Empty, (GlucoseUnit)d.unit),
                Source = (DataSource)d.source,
            };
            foreach (var r in d.readings ?? Array.Empty<ReadingDto>())
                if (r.value > 0) s.Readings.Add(new GlucoseReading(r.id, r.value, (GlucoseUnit)r.unit, new DateTime(r.time), (GlucoseContext)r.context, N(r.note)));
            foreach (var m in d.medications ?? Array.Empty<MedicationDto>())
            {
                var med = new Medication(m.id)
                {
                    Name = m.name, Strength = N(m.strength), DoseNote = N(m.doseNote), Instructions = N(m.instructions), PrescribedBy = N(m.prescribedBy),
                    Form = (MedicationForm)m.form, Days = (WeekDays)m.days, StartDate = new DateTime(m.start),
                    EndDate = m.hasEnd ? new DateTime(m.end) : (DateTime?)null, Paused = m.paused
                };
                foreach (var t in m.times ?? Array.Empty<TimeDto>()) med.Times.Add(new ScheduleTime(t.hour, t.minute, t.reminderOn, t.lead));
                s.Medications.Add(med);
            }
            foreach (var r in d.doses ?? Array.Empty<DoseDto>())
                s.DoseRecords.Add(new DoseRecord(r.doseId, r.medicationId, r.name, N(r.strength), new DateTime(r.scheduled), (DoseStatus)r.status, new DateTime(r.recordedAt), (SkipReason)r.reason));
            foreach (var a in d.activities ?? Array.Empty<ActivityDto>())
                s.Activities.Add(new ActivityEntry(a.id, (ActivityKind)a.kind, new DateTime(a.start), a.minutes, N(a.note), a.hasSteps ? a.steps : (int?)null));
            foreach (var r in d.reminders ?? Array.Empty<ReminderDto>())
                s.Reminders.Add(new Reminder(r.id, N(r.title), new DateTime(r.time), (ReminderKind)r.kind));
            foreach (var f in d.foods ?? Array.Empty<FoodDto>())
                s.FoodEntries.Add(new FoodEntry(f.id, new DateTime(f.day), (MealType)f.meal, N(f.foodId), f.nameEn, f.nameAr,
                    f.hasCategory ? (FoodCategory)f.category : (FoodCategory?)null, N(f.portionEn), N(f.portionAr),
                    f.hasPortionGrams ? f.portionGrams : (double?)null, f.quantity, f.hasGrams ? f.grams : (double?)null, f.carbs, new DateTime(f.loggedAt)));
            foreach (var n in d.mealNotes ?? Array.Empty<MealNoteDto>())
                s.MealNotes[(new DateTime(n.day).Date, (MealType)n.meal)] = n.note;
            s.FavouriteFoods.AddRange(d.favouriteFoods ?? Array.Empty<string>());
            s.Nutrition = new NutritionSettings { TargetEnabled = d.carbTargetEnabled, DailyCarbTargetGrams = d.carbTarget > 0 ? d.carbTarget : (int?)null };
            s.Activity = new ActivitySettings { WeeklyGoalMinutes = d.weeklyActivityGoal > 0 ? d.weeklyActivityGoal : (int?)null };
            s.ReminderSettings = new ReminderSettings { MedicationRemindersEnabled = d.medicationReminders, GlucoseRemindersEnabled = d.glucoseReminders };
            s.ReminderSettings.GlucoseCheckMinutes.AddRange(d.glucoseReminderMinutes ?? Array.Empty<int>());
            return s;
        }
    }
}
