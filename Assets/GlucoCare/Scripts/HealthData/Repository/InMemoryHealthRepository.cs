using System;
using System.Collections.Generic;
using System.Linq;

namespace GlucoCare.HealthData
{
    /// <summary>
    /// The working store. It keeps everything in memory and never sends data anywhere; the App
    /// layer saves it to an encrypted file on the device (see <see cref="ExportSnapshot"/>).
    /// </summary>
    public sealed class InMemoryHealthRepository : IHealthRepository
    {
        readonly List<GlucoseReading> readings = new List<GlucoseReading>();
        readonly List<Medication> medications = new List<Medication>();
        readonly Dictionary<string, DoseRecord> doseRecords = new Dictionary<string, DoseRecord>();
        readonly List<ActivityEntry> activities = new List<ActivityEntry>();
        readonly List<FoodEntry> foodEntries = new List<FoodEntry>();
        readonly Dictionary<(DateTime, MealType), string> mealNotes = new Dictionary<(DateTime, MealType), string>();
        readonly List<string> favouriteFoods = new List<string>();
        NutritionSettings nutritionSettings = new NutritionSettings();
        ActivitySettings activitySettings = new ActivitySettings();
        ReminderSettings reminderSettings = new ReminderSettings();
        readonly List<Reminder> reminders = new List<Reminder>();

        public event Action<HealthDataChange> Changed;

        public InMemoryHealthRepository(UserProfile profile, DataSource source)
        {
            Profile = profile;
            Source = source;
        }

        public DataSource Source { get; private set; }
        public UserProfile Profile { get; private set; }

        public void SetDisplayName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Trim() == Profile.DisplayName) return;
            Profile = new UserProfile(name.Trim(), Profile.PreferredUnit);
            Changed?.Invoke(HealthDataChange.Profile);
        }

        public GlucoseReading GetLatestReading()
        {
            GlucoseReading latest = null;
            foreach (var r in readings)
                if (latest == null || r.Timestamp > latest.Timestamp) latest = r;
            return latest;
        }

        public IReadOnlyList<GlucoseReading> GetReadings(DateTime from, DateTime to) =>
            readings.Where(r => r.Timestamp >= from && r.Timestamp <= to).OrderBy(r => r.Timestamp).ToList();

        public void AddReading(GlucoseReading reading)
        {
            readings.Add(reading ?? throw new ArgumentNullException(nameof(reading)));
            Changed?.Invoke(HealthDataChange.Readings);
        }

        public GlucoseReading GetReading(string id) => readings.FirstOrDefault(r => r.Id == id);

        public bool UpdateReading(GlucoseReading reading)
        {
            if (reading == null) throw new ArgumentNullException(nameof(reading));
            int index = readings.FindIndex(r => r.Id == reading.Id);
            if (index < 0) return false;
            readings[index] = reading;
            Changed?.Invoke(HealthDataChange.Readings);
            return true;
        }

        public GlucoseReading DeleteReading(string id)
        {
            int index = readings.FindIndex(r => r.Id == id);
            if (index < 0) return null;
            var removed = readings[index];
            readings.RemoveAt(index);
            Changed?.Invoke(HealthDataChange.Readings);
            return removed;
        }

        int nextId;
        public string NewReadingId() => $"user-{++nextId:00000}-{Guid.NewGuid():N}".Substring(0, 20);

        public IReadOnlyList<Medication> GetMedications() =>
            medications.OrderBy(m => m.Paused).ThenBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).Select(m => m.Clone()).ToList();

        public Medication GetMedication(string id) => medications.FirstOrDefault(m => m.Id == id)?.Clone();

        int nextMedicationId;
        public string NewMedicationId() => $"med-user-{++nextMedicationId:0000}-{Guid.NewGuid():N}".Substring(0, 24);

        public void AddMedication(Medication medication)
        {
            if (medication == null) throw new ArgumentNullException(nameof(medication));
            medications.RemoveAll(m => m.Id == medication.Id);
            medications.Add(medication.Clone());
            Changed?.Invoke(HealthDataChange.Medications | HealthDataChange.Reminders);
        }

        public bool UpdateMedication(Medication medication)
        {
            if (medication == null) throw new ArgumentNullException(nameof(medication));
            int index = medications.FindIndex(m => m.Id == medication.Id);
            if (index < 0) return false;
            medications[index] = medication.Clone();
            Changed?.Invoke(HealthDataChange.Medications | HealthDataChange.Reminders);
            return true;
        }

        public Medication DeleteMedication(string id)
        {
            int index = medications.FindIndex(m => m.Id == id);
            if (index < 0) return null;
            var removed = medications[index];
            medications.RemoveAt(index);
            // Recorded doses stay in doseRecords: history is kept.
            Changed?.Invoke(HealthDataChange.Medications | HealthDataChange.Reminders);
            return removed.Clone();
        }

        public IReadOnlyList<MedicationDose> GetDoses(DateTime day)
        {
            var date = day.Date;
            var result = new List<MedicationDose>();
            var seen = new HashSet<string>();
            foreach (var med in medications)
            {
                if (!med.IsScheduledOn(date)) continue;
                foreach (var time in med.Times)
                {
                    var scheduled = date + time.TimeOfDay;
                    var id = DoseSchedule.DoseId(med.Id, scheduled);
                    if (!seen.Add(id)) continue;
                    doseRecords.TryGetValue(id, out var record);
                    result.Add(new MedicationDose(id, med.Id, med.Name, med.Strength, med.Form, med.Instructions, med.DoseNote, scheduled, record));
                }
            }
            // Recorded doses no longer in the plan (deleted / paused medication, changed times) stay visible.
            foreach (var record in doseRecords.Values)
            {
                if (record.ScheduledTime.Date != date || seen.Contains(record.DoseId)) continue;
                result.Add(FromRecord(record));
            }
            result.Sort((a, b) =>
            {
                int c = a.ScheduledTime.CompareTo(b.ScheduledTime);
                return c != 0 ? c : string.Compare(a.MedicationName, b.MedicationName, StringComparison.CurrentCultureIgnoreCase);
            });
            return result;
        }

        MedicationDose FromRecord(DoseRecord record)
        {
            var med = medications.FirstOrDefault(m => m.Id == record.MedicationId);
            return new MedicationDose(record.DoseId, record.MedicationId, record.MedicationName, record.Strength,
                med?.Form ?? MedicationForm.Other, med?.Instructions, med?.DoseNote, record.ScheduledTime, record);
        }

        public MedicationDose GetDose(string doseId)
        {
            if (!DoseSchedule.TryParseDoseId(doseId, out _, out var scheduled)) return null;
            foreach (var dose in GetDoses(scheduled.Date))
                if (dose.Id == doseId) return dose;
            return null;
        }

        public bool MarkDoseTaken(string doseId, DateTime takenAt) => Record(doseId, DoseStatus.Taken, takenAt, SkipReason.None);

        public bool SkipDose(string doseId, DateTime recordedAt, SkipReason reason) => Record(doseId, DoseStatus.Skipped, recordedAt, reason);

        bool Record(string doseId, DoseStatus status, DateTime at, SkipReason reason)
        {
            var dose = GetDose(doseId);
            if (dose == null) return false;
            doseRecords[doseId] = new DoseRecord(doseId, dose.MedicationId, dose.MedicationName, dose.Strength, dose.ScheduledTime, status, at, reason);
            Changed?.Invoke(HealthDataChange.Medications);
            return true;
        }

        public DoseRecord ClearDoseRecord(string doseId)
        {
            if (doseId == null || !doseRecords.TryGetValue(doseId, out var record)) return null;
            doseRecords.Remove(doseId);
            Changed?.Invoke(HealthDataChange.Medications);
            return record;
        }

        public void RestoreDoseRecord(DoseRecord record)
        {
            if (record == null) return;
            doseRecords[record.DoseId] = record;
            Changed?.Invoke(HealthDataChange.Medications);
        }

        // ---------------- Nutrition ----------------

        public IReadOnlyList<FoodEntry> GetFoodEntries(DateTime day) =>
            foodEntries.Where(e => e.Day == day.Date).OrderBy(e => e.Meal).ThenBy(e => e.LoggedAt).ToList();

        public IReadOnlyList<FoodEntry> GetFoodEntries(DateTime from, DateTime to) =>
            foodEntries.Where(e => e.Day >= from.Date && e.Day <= to.Date).OrderBy(e => e.Day).ThenBy(e => e.Meal).ThenBy(e => e.LoggedAt).ToList();

        public FoodEntry GetFoodEntry(string id) => foodEntries.FirstOrDefault(e => e.Id == id);

        int nextFoodEntryId;
        public string NewFoodEntryId() => $"food-user-{++nextFoodEntryId:0000}-{Guid.NewGuid():N}".Substring(0, 24);

        public void AddFoodEntry(FoodEntry entry)
        {
            foodEntries.Add(entry ?? throw new ArgumentNullException(nameof(entry)));
            Changed?.Invoke(HealthDataChange.Nutrition);
        }

        public bool UpdateFoodEntry(FoodEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            int index = foodEntries.FindIndex(e => e.Id == entry.Id);
            if (index < 0) return false;
            foodEntries[index] = entry;
            Changed?.Invoke(HealthDataChange.Nutrition);
            return true;
        }

        public FoodEntry DeleteFoodEntry(string id)
        {
            int index = foodEntries.FindIndex(e => e.Id == id);
            if (index < 0) return null;
            var removed = foodEntries[index];
            foodEntries.RemoveAt(index);
            Changed?.Invoke(HealthDataChange.Nutrition);
            return removed;
        }

        public string GetMealNote(DateTime day, MealType meal) => mealNotes.TryGetValue((day.Date, meal), out var n) ? n : null;

        public void SetMealNote(DateTime day, MealType meal, string note)
        {
            var key = (day.Date, meal);
            string clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (GetMealNote(day, meal) == clean) return;
            if (clean == null) mealNotes.Remove(key);
            else mealNotes[key] = clean;
            Changed?.Invoke(HealthDataChange.Nutrition);
        }

        public bool IsFavouriteFood(string foodId) => foodId != null && favouriteFoods.Contains(foodId);

        public void SetFavouriteFood(string foodId, bool favourite)
        {
            if (foodId == null || IsFavouriteFood(foodId) == favourite) return;
            if (favourite) favouriteFoods.Add(foodId);
            else favouriteFoods.Remove(foodId);
            Changed?.Invoke(HealthDataChange.Nutrition);
        }

        public IReadOnlyList<string> GetFavouriteFoodIds() => favouriteFoods.ToList();

        public IReadOnlyList<string> GetRecentFoodIds(int maxCount) =>
            foodEntries.Where(e => e.FoodId != null).OrderByDescending(e => e.Day).ThenByDescending(e => e.LoggedAt)
                .Select(e => e.FoodId).Distinct().Take(maxCount).ToList();

        public NutritionSettings GetNutritionSettings() => nutritionSettings.Clone();

        public void SetNutritionSettings(NutritionSettings settings)
        {
            nutritionSettings = (settings ?? new NutritionSettings()).Clone();
            Changed?.Invoke(HealthDataChange.Nutrition);
        }

        public IReadOnlyList<ActivityEntry> GetActivities(DateTime from, DateTime to) =>
            activities.Where(a => a.Start >= from && a.Start <= to).OrderBy(a => a.Start).ToList();

        public ActivityEntry GetActivity(string id) => activities.FirstOrDefault(a => a.Id == id);

        int nextActivityId;
        public string NewActivityId() => $"act-user-{++nextActivityId:0000}-{Guid.NewGuid():N}".Substring(0, 24);

        public void AddActivity(ActivityEntry entry)
        {
            activities.Add(entry ?? throw new ArgumentNullException(nameof(entry)));
            Changed?.Invoke(HealthDataChange.Activities);
        }

        public bool UpdateActivity(ActivityEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            int index = activities.FindIndex(a => a.Id == entry.Id);
            if (index < 0) return false;
            activities[index] = entry;
            Changed?.Invoke(HealthDataChange.Activities);
            return true;
        }

        public ActivityEntry DeleteActivity(string id)
        {
            int index = activities.FindIndex(a => a.Id == id);
            if (index < 0) return null;
            var removed = activities[index];
            activities.RemoveAt(index);
            Changed?.Invoke(HealthDataChange.Activities);
            return removed;
        }

        public ActivitySettings GetActivitySettings() => activitySettings.Clone();

        public void SetActivitySettings(ActivitySettings settings)
        {
            activitySettings = (settings ?? new ActivitySettings()).Clone();
            Changed?.Invoke(HealthDataChange.Activities);
        }

        public ReminderSettings GetReminderSettings() => reminderSettings.Clone();

        public void SetReminderSettings(ReminderSettings settings)
        {
            reminderSettings = (settings ?? new ReminderSettings()).Clone();
            Changed?.Invoke(HealthDataChange.Reminders);
        }

        // ---------------- Snapshot (persistence) ----------------

        public const HealthDataChange AllChanges = HealthDataChange.Readings | HealthDataChange.Medications | HealthDataChange.Activities |
            HealthDataChange.Reminders | HealthDataChange.Profile | HealthDataChange.Nutrition;

        /// <summary>A copy of everything in the store, for saving.</summary>
        public HealthSnapshot ExportSnapshot()
        {
            var s = new HealthSnapshot { Profile = Profile, Source = Source };
            s.Readings.AddRange(readings);
            foreach (var m in medications) s.Medications.Add(m.Clone());
            s.DoseRecords.AddRange(doseRecords.Values);
            s.Activities.AddRange(activities);
            s.Reminders.AddRange(reminders);
            s.FoodEntries.AddRange(foodEntries);
            foreach (var kv in mealNotes) s.MealNotes[kv.Key] = kv.Value;
            s.FavouriteFoods.AddRange(favouriteFoods);
            s.Nutrition = nutritionSettings.Clone();
            s.Activity = activitySettings.Clone();
            s.ReminderSettings = reminderSettings.Clone();
            return s;
        }

        /// <summary>Replaces everything with <paramref name="s"/> (load from disk, load sample data, clear all).</summary>
        public void ImportSnapshot(HealthSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            Profile = s.Profile ?? Profile;
            Source = s.Source;
            readings.Clear(); readings.AddRange(s.Readings);
            medications.Clear(); foreach (var m in s.Medications) medications.Add(m.Clone());
            doseRecords.Clear(); foreach (var r in s.DoseRecords) doseRecords[r.DoseId] = r;
            activities.Clear(); activities.AddRange(s.Activities);
            reminders.Clear(); reminders.AddRange(s.Reminders);
            foodEntries.Clear(); foodEntries.AddRange(s.FoodEntries);
            mealNotes.Clear(); foreach (var kv in s.MealNotes) mealNotes[kv.Key] = kv.Value;
            favouriteFoods.Clear(); favouriteFoods.AddRange(s.FavouriteFoods);
            nutritionSettings = (s.Nutrition ?? new NutritionSettings()).Clone();
            activitySettings = (s.Activity ?? new ActivitySettings()).Clone();
            reminderSettings = (s.ReminderSettings ?? new ReminderSettings()).Clone();
            Changed?.Invoke(AllChanges);
        }

        /// <summary>
        /// Stored reminders plus the next medication reminders derived from each active schedule
        /// (times with the reminder switched on). Display only: no notification is scheduled.
        /// </summary>
        public IReadOnlyList<Reminder> GetUpcomingReminders(DateTime from, int maxCount)
        {
            var list = reminders.Where(r => r.Time >= from).ToList();
            foreach (var med in medications)
            {
                foreach (var time in med.Times)
                {
                    if (!time.ReminderOn || !reminderSettings.MedicationRemindersEnabled) continue;
                    for (int d = 0; d < 8; d++)
                    {
                        var day = from.Date.AddDays(d);
                        if (!med.IsScheduledOn(day)) continue;
                        var at = day + time.TimeOfDay - TimeSpan.FromMinutes(time.ReminderLeadMinutes);
                        if (at < from) continue;
                        list.Add(new Reminder("rem-" + DoseSchedule.DoseId(med.Id, day + time.TimeOfDay), med.Name, at, ReminderKind.Medication));
                        break;
                    }
                }
            }
            if (reminderSettings.GlucoseRemindersEnabled)
                foreach (int minutes in reminderSettings.GlucoseCheckMinutes)
                {
                    var at = from.Date.AddMinutes(minutes);
                    if (at < from) at = at.AddDays(1);
                    list.Add(new Reminder("rem-glucose-" + minutes, null, at, ReminderKind.GlucoseCheck));
                }
            return list.OrderBy(r => r.Time).Take(maxCount).ToList();
        }

        // Seeding without raising change events (used by the synthetic generator).
        internal void SeedReading(GlucoseReading r) => readings.Add(r);
        internal void SeedMedication(Medication m) => medications.Add(m);
        internal void SeedDoseRecord(DoseRecord r) => doseRecords[r.DoseId] = r;
        internal void SeedActivity(ActivityEntry a) => activities.Add(a);
        internal void SeedFoodEntry(FoodEntry e) => foodEntries.Add(e);
        internal void SeedFavouriteFood(string id) { if (!favouriteFoods.Contains(id)) favouriteFoods.Add(id); }
        internal void SeedReminder(Reminder r) => reminders.Add(r);
    }
}
