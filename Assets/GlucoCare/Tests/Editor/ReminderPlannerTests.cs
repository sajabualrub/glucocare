using System;
using System.Linq;
using GlucoCare.HealthData;
using NUnit.Framework;

namespace GlucoCare.Tests
{
    public sealed class ReminderPlannerTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 2, 9, 30, 0); // Monday 09:30

        static InMemoryHealthRepository Repo(Action<Medication> configure = null, Action<ReminderSettings> settings = null)
        {
            var repo = new InMemoryHealthRepository(new UserProfile("", GlucoseUnit.MgPerDl), DataSource.LocalDevice);
            var med = new Medication("m1") { Name = "Metformin", Strength = "500 mg", StartDate = Now.Date.AddDays(-10) };
            med.Times.Add(new ScheduleTime(8, 0, reminderOn: true));
            med.Times.Add(new ScheduleTime(19, 0, reminderOn: true, reminderLeadMinutes: 15));
            configure?.Invoke(med);
            repo.AddMedication(med);
            if (settings != null)
            {
                var s = repo.GetReminderSettings();
                settings(s);
                repo.SetReminderSettings(s);
            }
            return repo;
        }

        [Test]
        public void NextFire_IsTodaysLaterDose_MinusLead()
        {
            var plan = ReminderPlanner.Plan(Repo(), Now);
            Assert.AreEqual(new DateTime(2026, 11, 2, 18, 45, 0), plan[0].FireAt, "19:00 dose with 15 min lead");
            Assert.AreEqual(new DateTime(2026, 11, 3, 8, 0, 0), plan[1].FireAt, "08:00 already passed today -> tomorrow");
            Assert.AreEqual("Metformin", plan[0].MedicationName);
        }

        [Test]
        public void SkipsDosesAlreadyRecorded()
        {
            var repo = Repo();
            var doseId = DoseSchedule.DoseId("m1", Now.Date.AddHours(19));
            Assert.IsTrue(repo.MarkDoseTaken(doseId, Now));
            var plan = ReminderPlanner.Plan(repo, Now);
            Assert.AreEqual(new DateTime(2026, 11, 3, 8, 0, 0), plan[0].FireAt);
        }

        [Test]
        public void RespectsSwitches_PausedPlans_AndSpecificDays()
        {
            Assert.IsEmpty(ReminderPlanner.Plan(Repo(m => m.Paused = true), Now));
            Assert.IsEmpty(ReminderPlanner.Plan(Repo(settings: s => s.MedicationRemindersEnabled = false), Now));
            Assert.IsEmpty(ReminderPlanner.Plan(Repo(m => { foreach (var t in m.Times) t.ReminderOn = false; }), Now));

            var wednesdaysOnly = ReminderPlanner.Plan(Repo(m => m.Days = WeekDays.Wednesday), Now);
            Assert.IsTrue(wednesdaysOnly.All(r => r.ForTime.DayOfWeek == DayOfWeek.Wednesday));
            Assert.AreEqual(new DateTime(2026, 11, 4, 8, 0, 0), wednesdaysOnly[0].FireAt);
        }

        [Test]
        public void EndDate_StopsReminders()
        {
            var plan = ReminderPlanner.Plan(Repo(m => m.EndDate = Now.Date.AddDays(1)), Now);
            Assert.IsTrue(plan.All(r => r.ForTime.Date <= Now.Date.AddDays(1)));
            Assert.AreEqual(3, plan.Count, "today 19:00, tomorrow 08:00 and 19:00");
        }

        [Test]
        public void GlucoseChecks_DailyAtChosenTimes()
        {
            var plan = ReminderPlanner.Plan(Repo(m => m.Paused = true, s => { s.GlucoseRemindersEnabled = true; s.GlucoseCheckMinutes.Add(7 * 60); }), Now);
            Assert.AreEqual(PlannedReminderKind.GlucoseCheck, plan[0].Kind);
            Assert.AreEqual(new DateTime(2026, 11, 3, 7, 0, 0), plan[0].FireAt, "07:00 passed today -> tomorrow");
            Assert.AreEqual(7, plan.Count, "one per day for the 7-day horizon");
        }

        [Test]
        public void Ids_AreStable_AndCapped()
        {
            var a = ReminderPlanner.Plan(Repo(), Now);
            var b = ReminderPlanner.Plan(Repo(), Now);
            CollectionAssert.AreEqual(a.Select(r => r.Id), b.Select(r => r.Id));
            Assert.AreEqual(a.Count, a.Select(r => r.Id).Distinct().Count());
            Assert.IsTrue(a.All(r => r.Id > 0));
            Assert.LessOrEqual(ReminderPlanner.Plan(Repo(), Now, horizonDays: 60).Count, ReminderPlanner.MaxPending);
        }

        [Test]
        public void CrossesMidnight_WithLeadTime()
        {
            var plan = ReminderPlanner.Plan(Repo(m => { m.Times.Clear(); m.Times.Add(new ScheduleTime(0, 10, true, 30)); }), Now);
            Assert.AreEqual(new DateTime(2026, 11, 2, 23, 40, 0), plan[0].FireAt, "00:10 dose tomorrow with 30 min lead fires 23:40 today");
        }
    }
}
