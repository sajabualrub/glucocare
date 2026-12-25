using System;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App.Persistence
{
    /// <summary>
    /// Saves the store after changes (coalesced to once per frame) and when the app is paused or
    /// quits. A failed save is logged and retried on the next change; it never crashes the app.
    /// </summary>
    public sealed class PersistenceController : MonoBehaviour
    {
        LocalHealthStore store;
        InMemoryHealthRepository repository;
        bool dirty;

        public int SaveCount { get; private set; }
        public string LastError { get; private set; }
        public LocalHealthStore Store => store;

        public void Initialize(LocalHealthStore localStore, InMemoryHealthRepository repo)
        {
            store = localStore;
            repository = repo;
            repository.Changed += _ => dirty = true;
            AppState.Changed += () => dirty = true;
        }

        void LateUpdate() { if (dirty) SaveNow(); }
        void OnApplicationPause(bool paused) { if (paused && dirty) SaveNow(); }
        void OnApplicationQuit() { if (dirty) SaveNow(); }

        public void SaveNow()
        {
            if (store == null) return;
            dirty = false;
            try
            {
                store.Save(repository.ExportSnapshot());
                SaveCount++;
                LastError = null;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogError($"[GlucoCare] Could not save data: {e.Message}");
            }
        }
    }

    /// <summary>The explicit "sample data" option: generated, clearly labelled, and clearable.</summary>
    public static class DemoData
    {
        public static HealthSnapshot Build(DateTime now, IFoodDatabase foods, bool arabicText, UserProfile keepProfile)
        {
            var temp = SyntheticHealthDataGenerator.CreateRepository(now, arabicSampleText: arabicText);
            SyntheticNutritionData.Seed(temp, foods, now);
            var snapshot = temp.ExportSnapshot();
            snapshot.Source = DataSource.SyntheticInMemory;
            if (keepProfile != null) snapshot.Profile = keepProfile;
            return snapshot;
        }

        public static bool IsEmpty(IHealthRepository repo, DateTime now) =>
            repo.GetLatestReading() == null && repo.GetMedications().Count == 0 &&
            repo.GetFoodEntries(DateTime.MinValue, now.AddDays(1)).Count == 0 &&
            repo.GetActivities(DateTime.MinValue, now.AddDays(1)).Count == 0;
    }
}
