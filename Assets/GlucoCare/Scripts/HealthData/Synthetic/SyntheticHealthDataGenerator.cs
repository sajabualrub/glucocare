using System;

namespace GlucoCare.HealthData
{
    /// <summary>
    /// Deterministic SYNTHETIC data for development and demos: 90 days of plausible adult type-2
    /// self-monitoring (2–4 readings per day), three typical type-2 medications with 30 days of
    /// recorded doses (mostly taken, a few skipped or not recorded), activities and reminders. Same seed + same reference day => identical data. Not real patient data.
    /// </summary>
    public static class SyntheticHealthDataGenerator
    {
        public const int DefaultSeed = 20261031;
        /// <summary>Days of medication and activity history.</summary>
        public const int Days = 14;
        /// <summary>Days of glucose history (enough for the 90-day history filter).</summary>
        public const int ReadingDays = 90;
        /// <summary>Days of recorded medication doses (enough for the 30-day history filter).</summary>
        public const int MedicationDays = 30;

        /// <summary>
        /// Free text as a user would type it (user data, not UI copy). It is written once, in the
        /// language active when the sample data is generated, so an Arabic demo reads naturally.
        /// Drug names stay Latin, as printed on packs.
        /// </summary>
        sealed class SampleText
        {
            public string[] Notes;
            public string Prescriber, MetforminDose, MetforminInstructions, AtorvastatinDose, AtorvastatinInstructions,
                InsulinDose, InsulinInstructions;
        }

        static readonly SampleText English = new SampleText
        {
            Notes = new[] { "After a 20 minute walk", "Late dinner", "Felt tired", "New box of test strips",
                "Restaurant meal", "Busy day at work", "Slept badly", "Family lunch" },
            Prescriber = "Dr. Sara Haddad, family clinic",
            MetforminDose = "1 tablet, as prescribed", MetforminInstructions = "With breakfast and dinner",
            AtorvastatinDose = "As prescribed", AtorvastatinInstructions = "In the evening",
            InsulinDose = "As prescribed by your doctor", InsulinInstructions = "Same time each day",
        };

        static readonly SampleText Arabic = new SampleText
        {
            Notes = new[] { "بعد مشي 20 دقيقة", "عشاء متأخر", "شعرت بالتعب", "علبة شرائط قياس جديدة",
                "وجبة في مطعم", "يوم عمل مزدحم", "نوم متقطع", "غداء عائلي" },
            Prescriber = "د. سارة حداد، عيادة الأسرة",
            MetforminDose = "قرص واحد حسب وصف الطبيب", MetforminInstructions = "مع الفطور والعشاء",
            AtorvastatinDose = "حسب وصف الطبيب", AtorvastatinInstructions = "في المساء",
            InsulinDose = "حسب وصف الطبيب", InsulinInstructions = "في الوقت نفسه كل يوم",
        };

        /// <param name="arabicSampleText">Write the sample notes and instructions in Arabic (chosen once, at generation).</param>
        public static InMemoryHealthRepository CreateRepository(DateTime now, int seed = DefaultSeed, bool arabicSampleText = false)
        {
            var repo = new InMemoryHealthRepository(new UserProfile("Alex", GlucoseUnit.MgPerDl), DataSource.SyntheticInMemory);
            Seed(repo, now, seed, arabicSampleText);
            return repo;
        }

        public static void Seed(InMemoryHealthRepository repo, DateTime now, int seed = DefaultSeed, bool arabicSampleText = false)
        {
            var text = arabicSampleText ? Arabic : English;
            var rng = new Random(seed);
            var today = now.Date;
            int id = 0;
            string Next(string prefix) => $"{prefix}-{++id:0000}";

            for (int back = ReadingDays - 1; back >= 0; back--)
            {
                var day = today.AddDays(-back);

                // A few days without any log keep the consistency views honest.
                bool skipped = back == 3 || back % 23 == 17;
                if (!skipped) SeedReadings(repo, rng, day, now, back, Next, text.Notes);
                if (back >= Days) continue;

                if (back % 2 == 0)
                {
                    var start = day.AddHours(17).AddMinutes(rng.Next(0, 60));
                    if (start <= now) repo.SeedActivity(new ActivityEntry(Next("act"), ActivityKind.Walk, start, 25 + rng.Next(0, 4) * 5));
                }
            }

            SeedMedications(repo, rng, now, text);
            SeedReminders(repo, now, Next);
        }

        static void SeedReadings(InMemoryHealthRepository repo, Random rng, DateTime day, DateTime now, int back, Func<string, string> next, string[] notes)
        {
            int count = 2 + rng.Next(0, 3); // 2..4
            // (context, hour, minute jitter, mean mg/dL, spread)
            var slots = new (GlucoseContext ctx, double hour, int jitter, double mean, double spread)[]
            {
                (GlucoseContext.Fasting, 7.0, 40, 128, 12),
                (GlucoseContext.AfterMeal, 14.0, 30, 162, 22),
                (GlucoseContext.BeforeMeal, 18.5, 30, 126, 14),
                (GlucoseContext.Bedtime, 22.25, 30, 142, 16),
            };

            for (int i = 0; i < count; i++)
            {
                var s = slots[i];
                var time = day.AddHours(s.hour).AddMinutes(rng.Next(-s.jitter, s.jitter + 1));
                double value = s.mean + Gaussian(rng) * s.spread;

                // A few deliberate excursions so every status is represented.
                if (back == 5 && s.ctx == GlucoseContext.BeforeMeal) value = 66;
                if (back == 9 && s.ctx == GlucoseContext.AfterMeal) value = 231;
                if (back == 11 && s.ctx == GlucoseContext.Fasting) value = 52;

                value = Math.Round(Math.Max(45, Math.Min(320, value)));
                if (time > now) continue;
                string note = rng.NextDouble() < 0.12 ? notes[rng.Next(notes.Length)] : null;
                repo.SeedReading(new GlucoseReading(next("glu"), value, GlucoseUnit.MgPerDl, time, s.ctx, note));
            }
        }

        /// <summary>
        /// Three common adult type-2 medications as a prescriber might set them. Names, strengths and
        /// notes are sample user data (the app stores them as typed); doses are free text only.
        /// </summary>
        static void SeedMedications(InMemoryHealthRepository repo, Random rng, DateTime now, SampleText text)
        {
            var start = now.Date.AddDays(-200);
            string prescriber = text.Prescriber;

            var metformin = new Medication("med-0001")
            {
                Name = "Metformin", Strength = "500 mg", Form = MedicationForm.Tablet,
                DoseNote = text.MetforminDose, Instructions = text.MetforminInstructions,
                PrescribedBy = prescriber, StartDate = start
            };
            metformin.Times.Add(new ScheduleTime(8, 0, reminderOn: true));
            metformin.Times.Add(new ScheduleTime(19, 0, reminderOn: true));

            var atorvastatin = new Medication("med-0002")
            {
                Name = "Atorvastatin", Strength = "20 mg", Form = MedicationForm.Tablet,
                DoseNote = text.AtorvastatinDose, Instructions = text.AtorvastatinInstructions,
                PrescribedBy = prescriber, StartDate = start
            };
            atorvastatin.Times.Add(new ScheduleTime(21, 0, reminderOn: true, reminderLeadMinutes: 15));

            var insulin = new Medication("med-0003")
            {
                Name = "Insulin glargine (long-acting)", Strength = "100 units/mL pen", Form = MedicationForm.InjectionPen,
                DoseNote = text.InsulinDose, Instructions = text.InsulinInstructions,
                PrescribedBy = prescriber, StartDate = start
            };
            insulin.Times.Add(new ScheduleTime(22, 0, reminderOn: true));

            var meds = new[] { metformin, atorvastatin, insulin };
            foreach (var med in meds) repo.SeedMedication(med);

            var reasons = new[] { SkipReason.NotWithMe, SkipReason.None, SkipReason.RanOut, SkipReason.CareTeamAdvice };
            for (int back = MedicationDays - 1; back >= 0; back--)
            {
                var day = now.Date.AddDays(-back);
                foreach (var med in meds)
                {
                    foreach (var time in med.Times)
                    {
                        var scheduled = day + time.TimeOfDay;
                        // Today: doses more than an hour ago were taken; later ones are left for the user.
                        if (back == 0 && scheduled > now.AddHours(-1)) continue;
                        double roll = rng.NextDouble();
                        if (back > 0 && roll > 0.93) continue; // not recorded => shows as "Missed"
                        var id = DoseSchedule.DoseId(med.Id, scheduled);
                        if (back > 0 && roll > 0.89)
                        {
                            repo.SeedDoseRecord(new DoseRecord(id, med.Id, med.Name, med.Strength, scheduled, DoseStatus.Skipped,
                                scheduled.AddMinutes(rng.Next(10, 90)), reasons[rng.Next(reasons.Length)]));
                            continue;
                        }
                        repo.SeedDoseRecord(new DoseRecord(id, med.Id, med.Name, med.Strength, scheduled, DoseStatus.Taken,
                            scheduled.AddMinutes(rng.Next(-10, 40))));
                    }
                }
            }
        }

        static void SeedReminders(InMemoryHealthRepository repo, DateTime now, Func<string, string> next)
        {
            var today = now.Date;
            DateTime NextOccurrence(double hour)
            {
                var t = today.AddHours(hour);
                return t > now ? t : t.AddDays(1);
            }

            // App-generated reminders carry no title; the UI labels them by kind in the active language.
            repo.SeedReminder(new Reminder(next("rem"), null, NextOccurrence(18.5), ReminderKind.GlucoseCheck));
            repo.SeedReminder(new Reminder(next("rem"), null, today.AddDays(3).AddHours(10), ReminderKind.Appointment));
            repo.SeedReminder(new Reminder(next("rem"), null, NextOccurrence(7.0), ReminderKind.GlucoseCheck));
        }

        static double Gaussian(Random rng)
        {
            // Box–Muller, clamped to ±2.5 SD to keep values plausible.
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            return Math.Max(-2.5, Math.Min(2.5, z));
        }
    }
}
