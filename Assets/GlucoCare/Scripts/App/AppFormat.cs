using System;
using System.Globalization;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;

namespace GlucoCare.App
{
    /// <summary>
    /// Presentation helpers. All wording comes from <see cref="Strings"/>; numbers and dates use the
    /// current culture, so localization can swap both without touching views.
    /// </summary>
    public static class AppFormat
    {
        // Culture of the active language (en-GB / ar-AE with Gregorian calendar and invariant number format).
        static CultureInfo Culture => Strings.Culture;

        // ---- Time & date ----

        public static string Time(DateTime t) => t.ToString(Strings.Get("format.time"), Culture);

        /// <summary>"Today, 13:10" / "Yesterday, 22:05" / "Tue 28 Oct, 07:12".</summary>
        public static string DayTime(DateTime t, DateTime now)
        {
            if (t.Date == now.Date) return Strings.Format("time.today", Time(t));
            if (t.Date == now.Date.AddDays(-1)) return Strings.Format("time.yesterday", Time(t));
            if (t.Date == now.Date.AddDays(1)) return Strings.Format("time.tomorrow", Time(t));
            return Strings.Format("time.date_time", t.ToString(Strings.Get("format.short_date"), Culture), Time(t));
        }

        public static string Ago(DateTime t, DateTime now)
        {
            var span = now - t;
            if (span.TotalMinutes < 1) return Strings.Get("time.just_now");
            if (span.TotalMinutes < 60) return Strings.Plural("time.minutes_ago", (int)span.TotalMinutes);
            if (span.TotalHours < 24) return Strings.Plural("time.hours_ago", (int)span.TotalHours);
            return Strings.Plural("time.days_ago", (int)span.TotalDays);
        }

        public static string ShortDate(DateTime t) => t.ToString(Strings.Get("format.short_date"), Culture);
        public static string LongDate(DateTime t) => t.ToString(Strings.Get("format.long_date"), Culture);
        public static string AxisDay(DateTime t) => t.ToString(Strings.Get("format.axis_day"), Culture);
        /// <summary>Short weekday from the string table (Arabic uses single-letter calendar initials).</summary>
        public static string WeekdayShort(DateTime t) => Strings.Get("weekday.short." + (int)t.DayOfWeek);

        public static string ReadingCount(int count) => Strings.Plural("count.readings", count);

        public static string Greeting(DateTime now, string name)
        {
            string key = now.Hour < 12 ? "home.greeting.morning" : now.Hour < 18 ? "home.greeting.afternoon" : "home.greeting.evening";
            // No name yet (new user): greeting without a name.
            return string.IsNullOrWhiteSpace(name) ? Strings.Get(key + ".plain") : Strings.Format(key, name);
        }

        // ---- Glucose ----

        public static string UnitSymbol(GlucoseUnit unit) => Strings.Get(unit == GlucoseUnit.MgPerDl ? "unit.mg_dl" : "unit.mmol_l");

        public static string Value(double value, GlucoseUnit unit) => GlucoseUnits.FormatValue(value, unit, Culture);

        /// <summary>Value with its unit, e.g. "115 mg/dL".</summary>
        public static string ValueWithUnit(GlucoseReading reading, GlucoseUnit unit) =>
            Value(reading.ValueIn(unit), unit) + " " + UnitSymbol(unit);

        /// <summary>
        /// Parses a typed glucose value. Accepts Western or Arabic-Indic digits and '.', ',' or '٫' as
        /// the decimal separator (whatever keyboard the user has).
        /// </summary>
        public static bool TryParseValue(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var sb = new System.Text.StringBuilder(text.Length);
            foreach (char c in text.Trim())
            {
                if (c >= '٠' && c <= '٩') sb.Append((char)('0' + (c - '٠')));
                else if (c >= '۰' && c <= '۹') sb.Append((char)('0' + (c - '۰')));
                else if (c == ',' || c == '٫') sb.Append('.');
                else if (char.IsWhiteSpace(c)) continue;
                else sb.Append(c);
            }
            return double.TryParse(sb.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
        }

        public static string TargetBand(GlucoseUnit unit) => Strings.Format("home.trend.band",
            Value(GlucoseUnits.Convert(GlucoseRange.TargetLowMgDl, GlucoseUnit.MgPerDl, unit), unit),
            Value(GlucoseUnits.Convert(GlucoseRange.TargetHighMgDl, GlucoseUnit.MgPerDl, unit), unit),
            UnitSymbol(unit));

        public static string Context(GlucoseContext context)
        {
            switch (context)
            {
                case GlucoseContext.Fasting: return Strings.Get("context.fasting");
                case GlucoseContext.BeforeMeal: return Strings.Get("context.before_meal");
                case GlucoseContext.AfterMeal: return Strings.Get("context.after_meal");
                case GlucoseContext.Bedtime: return Strings.Get("context.bedtime");
                default: return Strings.Get("context.other");
            }
        }

        public static string ReminderKind(HealthData.ReminderKind kind)
        {
            switch (kind)
            {
                case HealthData.ReminderKind.GlucoseCheck: return Strings.Get("reminder.glucose_check");
                case HealthData.ReminderKind.Medication: return Strings.Get("reminder.medication");
                case HealthData.ReminderKind.Appointment: return Strings.Get("reminder.appointment");
                default: return Strings.Get("reminder.other");
            }
        }

        public static string SourceLabel(HealthData.DataSource source) =>
            Strings.Get(source == HealthData.DataSource.SyntheticInMemory ? "home.data_source.synthetic" : "home.data_source.local");

        // ---- Activity ----

        public static string ActivityKindName(ActivityKind kind) => Strings.Get("activity.kind." + (int)kind);
        public static string Minutes(int minutes) => Strings.Format("minutes.value", minutes.ToString("0", Culture));
        public static string Steps(int steps) => Strings.Format("steps.value", steps.ToString("#,0", Culture));

        // ---- Nutrition (estimates; always shown with the gram unit) ----

        /// <summary>Carbs with unit, rounded sensibly: whole grams from 10 g, one decimal below, "&lt;1 g" for traces.</summary>
        public static string Carbs(double grams)
        {
            if (grams > 0 && grams < 1) return Strings.Get("carbs.less_than_one");
            return Strings.Format("carbs.value", Grams(grams));
        }

        /// <summary>Gram amount without unit: integer from 10, otherwise one decimal (trailing .0 dropped).</summary>
        public static string Grams(double grams)
        {
            double rounded = grams >= 10 ? Math.Round(grams) : Math.Round(grams, 1);
            return rounded.ToString(rounded % 1 == 0 ? "0" : "0.0", Culture);
        }

        public static string GramsWithUnit(double grams) => Strings.Format("carbs.value", Grams(grams));

        public static string FoodName(FoodItem food) => Strings.IsArabicScript && !string.IsNullOrEmpty(food.NameAr) ? food.NameAr : food.NameEn;
        public static string FoodName(FoodEntry entry) => Strings.IsArabicScript && !string.IsNullOrEmpty(entry.NameAr) ? entry.NameAr : entry.NameEn;
        public static string PortionLabel(FoodPortion portion) => Strings.IsArabicScript && !string.IsNullOrEmpty(portion.LabelAr) ? portion.LabelAr : portion.LabelEn;
        public static string MealName(MealType meal) => Strings.Get("meal." + (int)meal);
        public static string FoodCategoryName(FoodCategory category) => Strings.Get("food.category." + (int)category);

        public static IconId FoodIcon(FoodCategory? category)
        {
            switch (category)
            {
                case FoodCategory.Grains: return IconId.Grains;
                case FoodCategory.Fruit: return IconId.Fruit;
                case FoodCategory.Dairy: return IconId.Dairy;
                case FoodCategory.Protein: return IconId.Protein;
                case FoodCategory.Vegetables: return IconId.Vegetables;
                case FoodCategory.Drinks: return IconId.Drink;
                case FoodCategory.Sweets: return IconId.Sweets;
                case FoodCategory.Dishes: return IconId.Dish;
                default: return IconId.Bowl; // quick add
            }
        }

        /// <summary>½, 1, 1½, 2 … as household fractions.</summary>
        public static string Quantity(double quantity)
        {
            double whole = Math.Floor(quantity);
            bool half = Math.Abs(quantity - whole - 0.5) < 0.01;
            string w = whole.ToString("0", Culture);
            if (!half) return Math.Round(quantity, 2).ToString("0.##", Culture);
            return whole == 0 ? "½" : w + "½";
        }

        /// <summary>"1 medium · 118 g", "1½ × 1 medium · 177 g", "150 g" or "Quick add".</summary>
        public static string EntryPortion(FoodEntry entry)
        {
            if (entry.IsQuickAdd) return Strings.Get("food.quick_add");
            if (entry.PortionLabelEn == null) return GramsWithUnit(entry.Grams ?? 0);
            string label = Strings.IsArabicScript && !string.IsNullOrEmpty(entry.PortionLabelAr) ? entry.PortionLabelAr : entry.PortionLabelEn;
            string portion = Math.Abs(entry.Quantity - 1) < 0.001 ? label : Strings.Format("food.portion.times", Quantity(entry.Quantity), label);
            return PortionWithGrams(portion, entry.Grams ?? 0);
        }

        /// <summary>"1 medium · 118 g", or just "100 g" when the label already is the weight.</summary>
        public static string PortionWithGrams(string label, double grams)
        {
            string weight = GramsWithUnit(grams);
            return label == weight ? label : Strings.Format("food.portion.with_grams", label, weight);
        }

        // ---- Medications (user-entered text is shown as typed, never looked up or interpreted) ----

        public static string FormName(MedicationForm form) => Strings.Get("med.form." + (int)form);
        public static string DayPartName(DayPart part) => Strings.Get("daypart." + (int)part);
        public static string DoseStateName(DoseState state) => Strings.Get("dose.state." + (int)state);
        public static string SkipReasonName(SkipReason reason) => Strings.Get("skip." + (int)reason);
        public static string WeekdayName(DayOfWeek day) => Strings.Get("weekday.name." + (int)day);

        /// <summary>"Metformin 500 mg" (strength omitted when empty).</summary>
        public static string MedicationTitle(string name, string strength) =>
            string.IsNullOrWhiteSpace(strength) ? name : Strings.Format("dose.row.title", name, strength);

        public static string Days(WeekDays days)
        {
            if (days == WeekDays.Every) return Strings.Get("med.days.every");
            var parts = new System.Collections.Generic.List<string>(7);
            // Week starts on Monday in the schedule summary (Sunday last), matching the chip order.
            foreach (var d in WeekOrder) if (days.Includes(d)) parts.Add(WeekdayName(d));
            return string.Join(Strings.Get("list.separator"), parts);
        }

        /// <summary>Display order of weekdays in schedules and day chips.</summary>
        public static readonly DayOfWeek[] WeekOrder =
            { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

        /// <summary>"Tablet · Twice a day · Every day".</summary>
        public static string ScheduleSummary(Medication med) => Strings.Format("med.summary",
            FormName(med.Form), Strings.Plural("med.times_per_day", med.Times.Count), Days(med.Days));

        public static string ClockTime(int hour, int minute) => Time(new DateTime(2000, 1, 1, hour, minute, 0));

        public static string ReminderSetting(ScheduleTime time)
        {
            if (!time.ReminderOn) return Strings.Get("med.reminder.off");
            return time.ReminderLeadMinutes <= 0 ? Strings.Get("med.reminder.on_time") : Strings.Format("med.reminder.before", time.ReminderLeadMinutes);
        }

        /// <summary>Status word plus detail: "Taken at 08:12", "Skipped · Ran out", "Missed".</summary>
        public static string DoseStatusText(MedicationDose dose, DateTime now)
        {
            var state = dose.StateAt(now);
            if (state == DoseState.Taken) return Strings.Format("dose.status.taken_at", Time(dose.TakenAt.Value));
            if (state == DoseState.Skipped && dose.Record.Reason != SkipReason.None)
                return Strings.Format("dose.status.with_reason", DoseStateName(state), SkipReasonName(dose.Record.Reason));
            return DoseStateName(state);
        }

        /// <summary>Icon per dose state, so the state never relies on colour alone.</summary>
        public static IconId DoseIcon(DoseState state)
        {
            switch (state)
            {
                case DoseState.Taken: return IconId.Check;
                case DoseState.Due: return IconId.Bell;
                case DoseState.Skipped: return IconId.Close;
                case DoseState.Missed: return IconId.Clock;
                default: return IconId.Calendar;
            }
        }

        /// <summary>Neutral colours: recorded doses use the accent, everything else stays calm grey (no alarm red).</summary>
        public static ColorToken DoseToken(DoseState state) =>
            state == DoseState.Taken ? ColorToken.AccentText : state == DoseState.Due ? ColorToken.TextPrimary : ColorToken.TextSecondary;

        // ---- Status presentation (icon + label + colour, never colour alone) ----

        public static string StatusKey(GlucoseRangeStatus status)
        {
            switch (status)
            {
                case GlucoseRangeStatus.VeryLow: return "status.very_low";
                case GlucoseRangeStatus.Low: return "status.low";
                case GlucoseRangeStatus.High: return "status.high";
                case GlucoseRangeStatus.VeryHigh: return "status.very_high";
                default: return "status.in_range";
            }
        }

        public static StatusLevel Level(GlucoseRangeStatus status)
        {
            switch (status)
            {
                case GlucoseRangeStatus.Low: return StatusLevel.Low;
                case GlucoseRangeStatus.High: return StatusLevel.High;
                case GlucoseRangeStatus.VeryLow:
                case GlucoseRangeStatus.VeryHigh: return StatusLevel.Critical;
                default: return StatusLevel.InRange;
            }
        }

        /// <summary>Colour token for status used as text/icon on a surface.</summary>
        public static ColorToken TextToken(GlucoseRangeStatus status)
        {
            switch (status)
            {
                case GlucoseRangeStatus.Low: return ColorToken.StatusLow;
                case GlucoseRangeStatus.High: return ColorToken.StatusHigh;
                case GlucoseRangeStatus.VeryLow:
                case GlucoseRangeStatus.VeryHigh: return ColorToken.StatusCritical;
                default: return ColorToken.StatusInRange;
            }
        }

        public static IconId Icon(GlucoseRangeStatus status) => StatusChip.IconFor(Level(status));
    }
}
