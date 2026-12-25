using System;
using System.Collections.Generic;

namespace GlucoCare.HealthData
{
    /// <summary>Everything in the health store at one moment (used to save, load, load sample data or clear).</summary>
    public sealed class HealthSnapshot
    {
        public UserProfile Profile;
        public DataSource Source = DataSource.LocalDevice;
        public readonly List<GlucoseReading> Readings = new List<GlucoseReading>();
        public readonly List<Medication> Medications = new List<Medication>();
        public readonly List<DoseRecord> DoseRecords = new List<DoseRecord>();
        public readonly List<ActivityEntry> Activities = new List<ActivityEntry>();
        public readonly List<Reminder> Reminders = new List<Reminder>();
        public readonly List<FoodEntry> FoodEntries = new List<FoodEntry>();
        public readonly Dictionary<(DateTime day, MealType meal), string> MealNotes = new Dictionary<(DateTime, MealType), string>();
        public readonly List<string> FavouriteFoods = new List<string>();
        public NutritionSettings Nutrition = new NutritionSettings();
        public ActivitySettings Activity = new ActivitySettings();
        public ReminderSettings ReminderSettings = new ReminderSettings();

        /// <summary>A new, empty store for the user's own data.</summary>
        public static HealthSnapshot Empty(string displayName) =>
            new HealthSnapshot { Profile = new UserProfile(displayName ?? string.Empty, GlucoseUnit.MgPerDl), Source = DataSource.LocalDevice };
    }
}
