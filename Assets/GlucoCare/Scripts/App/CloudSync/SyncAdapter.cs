using System;
using System.Collections.Generic;
using System.Globalization;
using GlucoCare.Cloud;
using GlucoCare.HealthData;

namespace GlucoCare.App.CloudSync
{
    /// <summary>
    /// Maps the local health store to the Supabase tables (column names match the migration) and
    /// applies remote rows back. Only the user's own records; nothing about other people.
    /// </summary>
    public sealed class HealthSyncAdapter : ISyncAdapter
    {
        readonly InMemoryHealthRepository repo;
        public HealthSyncAdapter(InMemoryHealthRepository repository) => repo = repository;

        public IReadOnlyList<string> Tables { get; } = new[] { "glucose_readings", "activities", "medications", "medication_doses", "meal_items", "meals" };

        static string Iso(DateTime local) => local.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        static DateTime Local(object iso) => DateTime.Parse((string)iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal).ToLocalTime();
        static string S(Dictionary<string, object> f, string k) => f.TryGetValue(k, out var v) ? v as string : null;
        static double N(Dictionary<string, object> f, string k) => f.TryGetValue(k, out var v) && v is double d ? d : 0;
        static string Unit(GlucoseUnit u) => u == GlucoseUnit.MgPerDl ? "mg/dL" : "mmol/L";

        public List<LocalRecord> CollectLocal()
        {
            var s = repo.ExportSnapshot();
            var list = new List<LocalRecord>();
            LocalRecord R(string table, string id, Dictionary<string, object> f) => new LocalRecord { Table = table, ClientId = id, Fields = f };

            foreach (var r in s.Readings)
                list.Add(R("glucose_readings", r.Id, new Dictionary<string, object>
                {
                    ["value"] = r.Value, ["unit"] = Unit(r.Unit), ["measured_at"] = Iso(r.Timestamp),
                    ["context"] = r.Context.ToString().ToLowerInvariant(), ["note"] = r.Note
                }));
            foreach (var a in s.Activities)
                list.Add(R("activities", a.Id, new Dictionary<string, object>
                {
                    ["kind"] = a.Kind.ToString().ToLowerInvariant(), ["started_at"] = Iso(a.Start), ["minutes"] = a.DurationMinutes,
                    ["steps"] = a.Steps.HasValue ? (object)a.Steps.Value : null, ["note"] = a.Note
                }));
            foreach (var m in s.Medications)
            {
                var times = new List<object>();
                foreach (var t in m.Times)
                    times.Add(new Dictionary<string, object> { ["h"] = t.Hour, ["m"] = t.Minute, ["reminder"] = t.ReminderOn, ["lead"] = t.ReminderLeadMinutes });
                list.Add(R("medications", m.Id, new Dictionary<string, object>
                {
                    ["name"] = m.Name, ["strength"] = m.Strength, ["form"] = m.Form.ToString().ToLowerInvariant(), ["dose_note"] = m.DoseNote,
                    ["instructions"] = m.Instructions, ["prescribed_by"] = m.PrescribedBy, ["paused"] = m.Paused,
                    ["schedule"] = new Dictionary<string, object>
                    {
                        ["times"] = times, ["days"] = (int)m.Days, ["start"] = m.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        ["end"] = m.EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    }
                }));
            }
            foreach (var d in s.DoseRecords)
                list.Add(R("medication_doses", d.DoseId, new Dictionary<string, object>
                {
                    ["medication_client_id"] = d.MedicationId, ["medication_name"] = d.MedicationName, ["scheduled_at"] = Iso(d.ScheduledTime),
                    ["status"] = d.Status == DoseStatus.Taken ? "taken" : "skipped", ["recorded_at"] = Iso(d.RecordedAt),
                    ["skip_reason"] = d.Reason == SkipReason.None ? null : d.Reason.ToString()
                }));
            foreach (var f in s.FoodEntries)
                list.Add(R("meal_items", f.Id, new Dictionary<string, object>
                {
                    ["meal_client_id"] = MealKey(f.Day, f.Meal), ["food_id"] = f.FoodId, ["name_en"] = f.NameEn, ["name_ar"] = f.NameAr,
                    ["portion_label"] = f.PortionLabelEn, ["quantity"] = f.Quantity, ["grams"] = f.Grams.HasValue ? (object)f.Grams.Value : null,
                    ["carbs_g"] = Math.Round(f.Carbs, 2), ["logged_at"] = Iso(f.LoggedAt)
                }));
            foreach (var kv in s.MealNotes)
                list.Add(R("meals", MealKey(kv.Key.day, kv.Key.meal), new Dictionary<string, object>
                {
                    ["day"] = kv.Key.day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["meal_type"] = kv.Key.meal.ToString().ToLowerInvariant(), ["note"] = kv.Value
                }));
            return list;
        }

        static string MealKey(DateTime day, MealType meal) => day.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + meal.ToString().ToLowerInvariant();

        public void ApplyRemote(IReadOnlyList<RemoteRecord> records)
        {
            var s = repo.ExportSnapshot();
            foreach (var r in records)
            {
                var f = r.Fields;
                switch (r.Table)
                {
                    case "glucose_readings":
                        s.Readings.RemoveAll(x => x.Id == r.ClientId);
                        if (!r.Deleted)
                            s.Readings.Add(new GlucoseReading(r.ClientId, N(f, "value"), S(f, "unit") == "mmol/L" ? GlucoseUnit.MmolPerL : GlucoseUnit.MgPerDl,
                                Local(f["measured_at"]), Enum.TryParse(S(f, "context"), true, out GlucoseContext c) ? c : GlucoseContext.Other, S(f, "note")));
                        break;
                    case "activities":
                        s.Activities.RemoveAll(x => x.Id == r.ClientId);
                        if (!r.Deleted)
                            s.Activities.Add(new ActivityEntry(r.ClientId, Enum.TryParse(S(f, "kind"), true, out ActivityKind k) ? k : ActivityKind.Other,
                                Local(f["started_at"]), (int)N(f, "minutes"), S(f, "note"), f.TryGetValue("steps", out var st) && st is double sd ? (int)sd : (int?)null));
                        break;
                    case "medication_doses":
                        s.DoseRecords.RemoveAll(x => x.DoseId == r.ClientId);
                        if (!r.Deleted)
                            s.DoseRecords.Add(new DoseRecord(r.ClientId, S(f, "medication_client_id"), S(f, "medication_name"), null, Local(f["scheduled_at"]),
                                S(f, "status") == "skipped" ? DoseStatus.Skipped : DoseStatus.Taken, Local(f["recorded_at"]),
                                Enum.TryParse(S(f, "skip_reason"), true, out SkipReason sr) ? sr : SkipReason.None));
                        break;
                    case "medications":
                        s.Medications.RemoveAll(x => x.Id == r.ClientId);
                        if (!r.Deleted) s.Medications.Add(MedicationFrom(r.ClientId, f));
                        break;
                    case "meal_items":
                        s.FoodEntries.RemoveAll(x => x.Id == r.ClientId);
                        if (!r.Deleted)
                        {
                            var meal = S(f, "meal_client_id") ?? "";
                            var parts = meal.Split('-');
                            var day = parts.Length == 2 ? DateTime.ParseExact(parts[0], "yyyyMMdd", CultureInfo.InvariantCulture) : Local(f["logged_at"]).Date;
                            var mealType = parts.Length == 2 && Enum.TryParse(parts[1], true, out MealType mt) ? mt : MealType.Snack;
                            s.FoodEntries.Add(new FoodEntry(r.ClientId, day, mealType, S(f, "food_id"), S(f, "name_en"), S(f, "name_ar"), null,
                                S(f, "portion_label"), null, null, N(f, "quantity"), f.TryGetValue("grams", out var g) && g is double gd ? gd : (double?)null,
                                N(f, "carbs_g"), Local(f["logged_at"])));
                        }
                        break;
                    case "meals":
                    {
                        var parts = r.ClientId.Split('-');
                        if (parts.Length != 2 || !Enum.TryParse(parts[1], true, out MealType mt)) break;
                        var key = (DateTime.ParseExact(parts[0], "yyyyMMdd", CultureInfo.InvariantCulture), mt);
                        if (r.Deleted || string.IsNullOrEmpty(S(f, "note"))) s.MealNotes.Remove(key);
                        else s.MealNotes[key] = S(f, "note");
                        break;
                    }
                }
            }
            repo.ImportSnapshot(s);
        }

        static Medication MedicationFrom(string id, Dictionary<string, object> f)
        {
            var m = new Medication(id)
            {
                Name = S(f, "name"), Strength = S(f, "strength"), DoseNote = S(f, "dose_note"), Instructions = S(f, "instructions"),
                PrescribedBy = S(f, "prescribed_by"), Paused = f.TryGetValue("paused", out var p) && p is bool pb && pb,
                Form = Enum.TryParse(S(f, "form"), true, out MedicationForm form) ? form : MedicationForm.Other
            };
            if (f.TryGetValue("schedule", out var sch) && sch is Dictionary<string, object> schedule)
            {
                m.Days = schedule.TryGetValue("days", out var d) && d is double dd ? (WeekDays)(int)dd : WeekDays.Every;
                m.StartDate = schedule.TryGetValue("start", out var st) && st is string ss ? DateTime.ParseExact(ss, "yyyy-MM-dd", CultureInfo.InvariantCulture) : DateTime.Today;
                m.EndDate = schedule.TryGetValue("end", out var en) && en is string es ? DateTime.ParseExact(es, "yyyy-MM-dd", CultureInfo.InvariantCulture) : (DateTime?)null;
                if (schedule.TryGetValue("times", out var t) && t is List<object> times)
                    foreach (Dictionary<string, object> time in times)
                        m.Times.Add(new ScheduleTime((int)(double)time["h"], (int)(double)time["m"], time.TryGetValue("reminder", out var rm) && rm is bool rb && rb,
                            time.TryGetValue("lead", out var l) && l is double ld ? (int)ld : 0));
            }
            return m;
        }
    }
}
