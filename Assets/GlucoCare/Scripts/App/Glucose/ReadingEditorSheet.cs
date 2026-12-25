using System;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Glucose
{
    /// <summary>
    /// Full-screen form to add, view/edit or delete a glucose reading. Validation only catches
    /// impossible or mistyped values; it never interprets the value medically.
    /// </summary>
    public sealed class ReadingEditorSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] TMP_Text title;
        [SerializeField] Button close;
        [SerializeField] TMP_InputField valueInput;
        [Tooltip("Unit shown inside the value field; follows the unit switch.")]
        [SerializeField] TMP_Text valueUnit;
        [SerializeField] SegmentedControl unitControl;
        [SerializeField] TMP_Text dateLabel;
        [SerializeField] Button datePrevious;
        [SerializeField] Button dateNext;
        [SerializeField] TMP_Text timeLabel;
        [SerializeField] Button timeEarlier;
        [SerializeField] Button timeLater;
        [SerializeField] Button timeNow;
        [SerializeField] ChoiceChips contextChips;
        [SerializeField] TMP_InputField noteInput;
        [SerializeField] GameObject errorRow;
        [SerializeField] TMP_Text errorText;
        [SerializeField] Button save;
        [SerializeField] Button cancel;
        [SerializeField] Button delete;
        [SerializeField] ScrollRect scroll;

        IHealthRepository repository;
        DisplayPreferences preferences;
        IClock clock;
        ConfirmDialog confirm;
        Snackbar snackbar;

        GlucoseReading editing;
        DateTime timestamp;
        GlucoseUnit unit;

        static readonly GlucoseContext[] ContextOrder =
            { GlucoseContext.Fasting, GlucoseContext.BeforeMeal, GlucoseContext.AfterMeal, GlucoseContext.Bedtime, GlucoseContext.Other };

        public bool IsOpen => sheet.IsOpen;
        public event Action<GlucoseReading> Saved;

        public void Initialize(IHealthRepository repo, DisplayPreferences prefs, IClock time, ConfirmDialog dialog, Snackbar bar)
        {
            repository = repo;
            preferences = prefs;
            clock = time;
            confirm = dialog;
            snackbar = bar;

            close.onClick.AddListener(sheet.Hide);
            cancel.onClick.AddListener(sheet.Hide);
            save.onClick.AddListener(OnSave);
            delete.onClick.AddListener(OnDelete);
            datePrevious.onClick.AddListener(() => ShiftTime(TimeSpan.FromDays(-1)));
            dateNext.onClick.AddListener(() => ShiftTime(TimeSpan.FromDays(1)));
            timeEarlier.onClick.AddListener(() => ShiftTime(TimeSpan.FromMinutes(-15)));
            timeLater.onClick.AddListener(() => ShiftTime(TimeSpan.FromMinutes(15)));
            timeNow.onClick.AddListener(() => { timestamp = Truncate(clock.Now); RenderTime(); });
            unitControl.SelectionChanged += i => { unit = i == 0 ? GlucoseUnit.MgPerDl : GlucoseUnit.MmolPerL; RenderUnit(); };
            valueInput.onValueChanged.AddListener(_ => ClearError());
            Strings.LanguageChanged += OnLanguageChanged;
        }

        void OnDestroy() => Strings.LanguageChanged -= OnLanguageChanged;

        void OnLanguageChanged()
        {
            if (!sheet.IsOpen) return;
            title.text = Strings.Get(editing == null ? "entry.title.add" : "entry.title.edit");
            RenderTime();
        }

        public void OpenAdd()
        {
            editing = null;
            unit = preferences.Unit;
            timestamp = Truncate(clock.Now);
            valueInput.text = string.Empty;
            noteInput.text = string.Empty;
            contextChips.Select(Array.IndexOf(ContextOrder, GuessContext(timestamp)), notify: false);
            Open("entry.title.add");
        }

        public void OpenEdit(string readingId)
        {
            var reading = repository.GetReading(readingId);
            if (reading == null) return;
            editing = reading;
            unit = preferences.Unit;
            timestamp = reading.Timestamp;
            valueInput.text = AppFormat.Value(reading.ValueIn(unit), unit);
            noteInput.text = reading.Note ?? string.Empty;
            contextChips.Select(Array.IndexOf(ContextOrder, reading.Context), notify: false);
            Open("entry.title.edit");
        }

        void Open(string titleKey)
        {
            title.text = Strings.Get(titleKey);
            unitControl.Select(unit == GlucoseUnit.MgPerDl ? 0 : 1, notify: false);
            delete.gameObject.SetActive(editing != null);
            RenderUnit();
            ClearError();
            RenderTime();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        public void Close() => sheet.Hide();

        void RenderUnit()
        {
            if (valueUnit != null) valueUnit.text = AppFormat.UnitSymbol(unit);
        }

        void ShiftTime(TimeSpan delta)
        {
            var now = clock.Now;
            var next = timestamp + delta;
            if (next > now) next = Truncate(now); // never in the future
            timestamp = next;
            RenderTime();
        }

        void RenderTime()
        {
            var now = clock.Now;
            dateLabel.text = timestamp.Date == now.Date ? Strings.Get("entry.today")
                : timestamp.Date == now.Date.AddDays(-1) ? Strings.Get("entry.yesterday")
                : AppFormat.LongDate(timestamp);
            timeLabel.text = AppFormat.Time(timestamp);
            dateNext.interactable = timestamp.Date < now.Date;
            timeLater.interactable = timestamp.AddMinutes(15) <= now;
            // Icon buttons have no tint transition; dim the icon so "can't go later than today" is visible.
            var nextIcon = dateNext.transform.Find("Icon");
            if (nextIcon != null) nextIcon.GetComponent<Graphic>().canvasRenderer.SetAlpha(dateNext.interactable ? 1f : 0.35f);
        }

        void ClearError()
        {
            if (errorRow != null) errorRow.SetActive(false);
        }

        void ShowError(string text)
        {
            errorText.text = text;
            errorRow.SetActive(true);
        }

        void OnSave()
        {
            double? value = AppFormat.TryParseValue(valueInput.text, out var parsed) ? parsed : (double?)null;
            var issue = GlucoseEntryValidation.Validate(value, unit, timestamp, clock.Now);
            switch (issue)
            {
                case EntryIssue.MissingValue:
                    ShowError(Strings.Get("entry.error.missing"));
                    return;
                case EntryIssue.OutsideMeasurableRange:
                    ShowError(Strings.Format("entry.error.range",
                        AppFormat.Value(GlucoseUnits.Convert(GlucoseEntryValidation.MinMeasurableMgDl, GlucoseUnit.MgPerDl, unit), unit),
                        AppFormat.Value(GlucoseUnits.Convert(GlucoseEntryValidation.MaxMeasurableMgDl, GlucoseUnit.MgPerDl, unit), unit) + " " + AppFormat.UnitSymbol(unit)));
                    return;
                case EntryIssue.InFuture:
                    ShowError(Strings.Get("entry.error.future"));
                    return;
                case EntryIssue.TooOld:
                    ShowError(Strings.Get("entry.error.old"));
                    return;
            }

            var extreme = GlucoseEntryValidation.NeedsConfirmation(value.Value, unit);
            if (extreme != EntryIssue.None)
            {
                string shown = AppFormat.Value(value.Value, unit) + " " + AppFormat.UnitSymbol(unit);
                confirm.Show(Strings.Get("confirm.extreme.title"),
                    Strings.Format(extreme == EntryIssue.ExtremeLow ? "confirm.extreme.low" : "confirm.extreme.high", shown),
                    Strings.Get("confirm.extreme.save"), () => Commit(value.Value),
                    Strings.Get("confirm.extreme.check"), () => valueInput.Select());
                return;
            }
            Commit(value.Value);
        }

        void Commit(double value)
        {
            var context = ContextOrder[Mathf.Clamp(contextChips.SelectedIndex, 0, ContextOrder.Length - 1)];
            string note = string.IsNullOrWhiteSpace(noteInput.text) ? null : noteInput.text.Trim();
            var reading = new GlucoseReading(editing?.Id ?? repository.NewReadingId(), value, unit, timestamp, context, note);
            if (editing != null) repository.UpdateReading(reading);
            else repository.AddReading(reading);

            sheet.Hide();
            Saved?.Invoke(reading);
            // The safety notice already confirms the save; don't stack a snackbar behind it.
            if (!ShowSafetyNoticeIfNeeded(reading)) snackbar.Show(Strings.Get("snackbar.saved"));
        }

        /// <summary>
        /// Educational safety notice for readings beyond the very-low / very-high display thresholds.
        /// THRESHOLDS AND WORDING REQUIRE CLINICAL REVIEW (see GlucoseRange). No dosing advice is given.
        /// </summary>
        bool ShowSafetyNoticeIfNeeded(GlucoseReading reading)
        {
            var status = GlucoseRange.Classify(reading);
            if (status != GlucoseRangeStatus.VeryLow && status != GlucoseRangeStatus.VeryHigh) return false;
            bool low = status == GlucoseRangeStatus.VeryLow;
            double threshold = low ? GlucoseRange.VeryLowMgDl : GlucoseRange.VeryHighMgDl;
            var shownUnit = preferences.Unit;
            string limit = AppFormat.Value(GlucoseUnits.Convert(threshold, GlucoseUnit.MgPerDl, shownUnit), shownUnit) + " " + AppFormat.UnitSymbol(shownUnit);
            confirm.Show(Strings.Format(low ? "safety.title.low" : "safety.title.high", limit),
                Strings.Get("safety.body") + "\n\n" + Strings.Get("safety.note"),
                Strings.Get("safety.ok"), null,
                category: Category.Neutral, iconSprite: DesignSystemSettings.Instance.Shapes.GetIcon(IconId.Alert),
                tone: low ? StatusLevel.Low : StatusLevel.High);
            return true;
        }

        void OnDelete()
        {
            if (editing == null) return;
            var target = editing;
            confirm.Show(Strings.Get("confirm.delete.title"),
                Strings.Format("confirm.delete.body", AppFormat.ValueWithUnit(target, preferences.Unit), AppFormat.DayTime(target.Timestamp, clock.Now)),
                Strings.Get("confirm.delete.confirm"), () =>
                {
                    var removed = repository.DeleteReading(target.Id);
                    sheet.Hide();
                    if (removed != null)
                        snackbar.Show(Strings.Get("snackbar.deleted"), Strings.Get("snackbar.undo"), () => repository.AddReading(removed));
                },
                Strings.Get("common.cancel"), null);
        }

        static DateTime Truncate(DateTime t) => new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, t.Kind);

        /// <summary>Sensible default context from the time of day; the user can change it.</summary>
        static GlucoseContext GuessContext(DateTime t)
        {
            if (t.Hour < 10) return GlucoseContext.Fasting;
            if (t.Hour >= 21) return GlucoseContext.Bedtime;
            return GlucoseContext.Other;
        }
    }
}
