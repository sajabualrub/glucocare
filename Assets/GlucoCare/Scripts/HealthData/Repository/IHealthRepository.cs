using System;
using System.Collections.Generic;

namespace GlucoCare.HealthData
{
    [Flags]
    public enum HealthDataChange
    {
        None = 0,
        Readings = 1,
        Medications = 2,
        Activities = 4,
        Reminders = 8,
        Profile = 16,
        Nutrition = 32
    }

    /// <summary>Where records come from. The UI turns this into user-facing wording.</summary>
    public enum DataSource
    {
        /// <summary>Generated sample data (clearly labelled; the user can clear it).</summary>
        SyntheticInMemory = 0,
        /// <summary>The user's own records, saved on this device.</summary>
        LocalDevice = 1
    }

    /// <summary>
    /// Read/write access to the user's health records. Implementations decide where data lives;
    /// the UI only talks to this interface and reacts to <see cref="Changed"/>.
    /// </summary>
    public interface IHealthRepository
    {
        event Action<HealthDataChange> Changed;

        /// <summary>Where the data comes from; always shown to the user.</summary>
        DataSource Source { get; }

        UserProfile Profile { get; }
        /// <summary>Changes the name used in greetings (kept in memory in this version).</summary>
        void SetDisplayName(string name);

        GlucoseReading GetLatestReading();
        IReadOnlyList<GlucoseReading> GetReadings(DateTime from, DateTime to);
        void AddReading(GlucoseReading reading);
        GlucoseReading GetReading(string id);
        /// <summary>Replaces the reading with the same Id. Returns false if it no longer exists.</summary>
        bool UpdateReading(GlucoseReading reading);
        /// <summary>Removes a reading and returns it (so the caller can offer undo), or null.</summary>
        GlucoseReading DeleteReading(string id);
        /// <summary>A new unique reading id.</summary>
        string NewReadingId();

        // Medications: the plan exactly as the prescriber set it. Never calculated or changed by the app.
        IReadOnlyList<Medication> GetMedications();
        /// <summary>A copy of the medication (edit it, then pass it to <see cref="UpdateMedication"/>), or null.</summary>
        Medication GetMedication(string id);
        string NewMedicationId();
        void AddMedication(Medication medication);
        bool UpdateMedication(Medication medication);
        /// <summary>Removes the medication but keeps its recorded doses; returns it for undo, or null.</summary>
        Medication DeleteMedication(string id);

        /// <summary>Scheduled doses on <paramref name="day"/> plus any recorded doses that day, by time.</summary>
        IReadOnlyList<MedicationDose> GetDoses(DateTime day);
        MedicationDose GetDose(string doseId);
        bool MarkDoseTaken(string doseId, DateTime takenAt);
        bool SkipDose(string doseId, DateTime recordedAt, SkipReason reason);
        /// <summary>Removes what was recorded for the dose and returns it (for undo), or null.</summary>
        DoseRecord ClearDoseRecord(string doseId);
        /// <summary>Puts back a record returned by <see cref="ClearDoseRecord"/> (undo).</summary>
        void RestoreDoseRecord(DoseRecord record);

        // Nutrition diary (estimates the user logs; never linked to doses).
        IReadOnlyList<FoodEntry> GetFoodEntries(DateTime day);
        IReadOnlyList<FoodEntry> GetFoodEntries(DateTime from, DateTime to);
        FoodEntry GetFoodEntry(string id);
        string NewFoodEntryId();
        void AddFoodEntry(FoodEntry entry);
        bool UpdateFoodEntry(FoodEntry entry);
        /// <summary>Removes the entry and returns it (for undo), or null.</summary>
        FoodEntry DeleteFoodEntry(string id);
        string GetMealNote(DateTime day, MealType meal);
        void SetMealNote(DateTime day, MealType meal, string note);
        bool IsFavouriteFood(string foodId);
        void SetFavouriteFood(string foodId, bool favourite);
        IReadOnlyList<string> GetFavouriteFoodIds();
        /// <summary>Most recently logged database foods, newest first, without duplicates.</summary>
        IReadOnlyList<string> GetRecentFoodIds(int maxCount);
        NutritionSettings GetNutritionSettings();
        void SetNutritionSettings(NutritionSettings settings);

        IReadOnlyList<ActivityEntry> GetActivities(DateTime from, DateTime to);
        ActivityEntry GetActivity(string id);
        string NewActivityId();
        void AddActivity(ActivityEntry entry);
        bool UpdateActivity(ActivityEntry entry);
        /// <summary>Removes the entry and returns it (for undo), or null.</summary>
        ActivityEntry DeleteActivity(string id);
        ActivitySettings GetActivitySettings();
        void SetActivitySettings(ActivitySettings settings);
        ReminderSettings GetReminderSettings();
        void SetReminderSettings(ReminderSettings settings);
        IReadOnlyList<Reminder> GetUpcomingReminders(DateTime from, int maxCount);
    }
}
