using System;
using System.IO;
using System.Linq;
using GlucoCare.App.Persistence;
using GlucoCare.HealthData;
using NUnit.Framework;

namespace GlucoCare.Tests
{
    public sealed class PersistenceTests
    {
        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "glucocare-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            AppState.Replace(new AppStateDto());
        }

        [TearDown]
        public void TearDown() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

        LocalHealthStore NewStore() => new LocalHealthStore(dir, new DevFileKeyStore(dir));

        static HealthSnapshot Sample()
        {
            var now = new DateTime(2026, 11, 1, 12, 0, 0);
            var s = HealthSnapshot.Empty("Sara");
            s.Readings.Add(new GlucoseReading("r1", 112, GlucoseUnit.MgPerDl, now, GlucoseContext.Fasting, "after walk"));
            var med = new Medication("m1") { Name = "Metformin", Strength = "500 mg", Form = MedicationForm.Tablet, StartDate = now.Date, DoseNote = "As prescribed" };
            med.Times.Add(new ScheduleTime(8, 0, true, 10));
            s.Medications.Add(med);
            s.DoseRecords.Add(new DoseRecord("m1@202611010800", "m1", "Metformin", "500 mg", now.Date.AddHours(8), DoseStatus.Skipped, now, SkipReason.RanOut));
            s.Activities.Add(new ActivityEntry("a1", ActivityKind.Walk, now, 30, "park", 4200));
            s.FoodEntries.Add(FoodEntry.QuickAdd("f1", now, MealType.Lunch, "Granola bar", 22, now));
            s.MealNotes[(now.Date, MealType.Lunch)] = "at work";
            s.FavouriteFoods.Add("banana");
            s.Activity.WeeklyGoalMinutes = 150;
            s.ReminderSettings.GlucoseRemindersEnabled = true;
            s.ReminderSettings.GlucoseCheckMinutes.Add(7 * 60);
            return s;
        }

        [Test]
        public void Envelope_RoundTrips_AndRejectsTampering()
        {
            var key = new byte[32];
            new Random(1).NextBytes(key);
            var plain = System.Text.Encoding.UTF8.GetBytes("hello glucose");
            var sealedBytes = SecureEnvelope.Seal(plain, key);
            Assert.AreEqual(plain, SecureEnvelope.Open(sealedBytes, key));
            Assert.IsFalse(sealedBytes.Skip(20).Take(8).SequenceEqual(plain.Take(8)), "ciphertext must not contain plaintext");

            sealedBytes[30] ^= 0x01;
            Assert.Throws<CorruptDataException>(() => SecureEnvelope.Open(sealedBytes, key));
            var otherKey = (byte[])key.Clone();
            otherKey[0] ^= 0xFF;
            Assert.Throws<CorruptDataException>(() => SecureEnvelope.Open(SecureEnvelope.Seal(plain, key), otherKey));
        }

        [Test]
        public void Store_SaveThenLoad_KeepsEverything()
        {
            AppState.Data.onboardingCompleted = true;
            NewStore().Save(Sample());
            var file = File.ReadAllBytes(Path.Combine(dir, "glucocare.store"));
            Assert.IsFalse(System.Text.Encoding.UTF8.GetString(file).Contains("Metformin"), "data on disk must be encrypted");

            var result = NewStore().Load();
            Assert.AreEqual(LoadOutcome.Loaded, result.Outcome);
            var s = result.Snapshot;
            Assert.AreEqual("Sara", s.Profile.DisplayName);
            Assert.AreEqual(112, s.Readings[0].Value);
            Assert.AreEqual("after walk", s.Readings[0].Note);
            Assert.AreEqual(10, s.Medications[0].Times[0].ReminderLeadMinutes);
            Assert.AreEqual(SkipReason.RanOut, s.DoseRecords[0].Reason);
            Assert.AreEqual(4200, s.Activities[0].Steps);
            Assert.IsTrue(s.FoodEntries[0].IsQuickAdd);
            Assert.AreEqual("at work", s.MealNotes.Values.Single());
            Assert.AreEqual(150, s.Activity.WeeklyGoalMinutes);
            Assert.AreEqual(420, s.ReminderSettings.GlucoseCheckMinutes.Single());
            Assert.IsTrue(result.App.onboardingCompleted);
        }

        [Test]
        public void Store_DamagedMainFile_RecoversFromBackup()
        {
            var store = NewStore();
            store.Save(Sample());          // becomes the backup on the next save
            var second = Sample();
            second.Readings.Add(new GlucoseReading("r2", 140, GlucoseUnit.MgPerDl, DateTime.Now, GlucoseContext.Other));
            store.Save(second);
            File.WriteAllBytes(store.DataPath, new byte[] { 1, 2, 3, 4, 5 });

            var result = NewStore().Load();
            Assert.AreEqual(LoadOutcome.RecoveredFromBackup, result.Outcome);
            Assert.AreEqual(1, result.Snapshot.Readings.Count, "previous good copy is used");
            Assert.IsTrue(Directory.GetFiles(dir, "glucocare.store.unreadable-*").Length == 1, "damaged file is kept aside, not deleted");
        }

        [Test]
        public void Store_NothingReadable_StartsEmptyWithoutThrowing()
        {
            var store = NewStore();
            store.Save(Sample());
            File.WriteAllText(store.DataPath, "not a store");
            var result = NewStore().Load();
            Assert.AreEqual(LoadOutcome.UnreadableQuarantined, result.Outcome);
            Assert.IsNull(result.Snapshot);
            Assert.IsFalse(File.Exists(store.DataPath));
        }

        [Test]
        public void Store_FirstLaunch_IsMissing()
        {
            Assert.AreEqual(LoadOutcome.Missing, NewStore().Load().Outcome);
        }

        [Test]
        public void Repository_ExportImport_RoundTrips()
        {
            var repo = new InMemoryHealthRepository(new UserProfile("", GlucoseUnit.MgPerDl), DataSource.LocalDevice);
            repo.ImportSnapshot(Sample());
            var again = repo.ExportSnapshot();
            Assert.AreEqual("Sara", again.Profile.DisplayName);
            Assert.AreEqual(1, repo.GetMedications().Count);
            Assert.AreEqual(150, repo.GetActivitySettings().WeeklyGoalMinutes);
        }
    }
}
