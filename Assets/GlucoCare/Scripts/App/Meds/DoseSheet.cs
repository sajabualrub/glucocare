using System;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Meds
{
    /// <summary>
    /// Record what happened with one scheduled dose: taken (time editable), skipped (optional reason)
    /// or clear the record. Every change offers Undo. It only records; it never comments on the dose,
    /// the timing or the plan.
    /// </summary>
    public sealed class DoseSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [Tooltip("Medication name + strength, in the body so long names can wrap.")]
        [SerializeField] TMP_Text medicationName;
        [SerializeField] TMP_Text scheduled;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text doseNote;
        [SerializeField] TMP_Text timeLabel;
        [SerializeField] Button timeEarlier;
        [SerializeField] Button timeLater;
        [SerializeField] Button timeNow;
        [SerializeField] Button markTaken;
        [SerializeField] ChoiceChips reasonChips;
        [SerializeField] Button skip;
        [SerializeField] Button clear;
        [SerializeField] ScrollRect scroll;

        IHealthRepository repository;
        IClock clock;
        Snackbar snackbar;

        MedicationDose dose;
        DateTime takenAt;

        /// <summary>Chip order in the sheet (flattened rows: No reason, Ran out / Not with me / Care team / Other).</summary>
        static readonly SkipReason[] Reasons = { SkipReason.None, SkipReason.RanOut, SkipReason.NotWithMe, SkipReason.CareTeamAdvice, SkipReason.Other };

        public bool IsOpen => sheet.IsOpen;
        public Button MarkTakenButton => markTaken;
        public Button SkipButton => skip;
        public Button ClearButton => clear;
        public ChoiceChips ReasonChips => reasonChips;
        public Button TimeEarlierButton => timeEarlier;

        public void Initialize(IHealthRepository repo, IClock time, Snackbar bar)
        {
            repository = repo;
            clock = time;
            snackbar = bar;
            close.onClick.AddListener(sheet.Hide);
            markTaken.onClick.AddListener(OnMarkTaken);
            skip.onClick.AddListener(OnSkip);
            clear.onClick.AddListener(OnClear);
            timeEarlier.onClick.AddListener(() => ShiftTime(-15));
            timeLater.onClick.AddListener(() => ShiftTime(15));
            timeNow.onClick.AddListener(() => { takenAt = Truncate(clock.Now); RenderTime(); });
            Strings.LanguageChanged += OnLanguageChanged;
        }

        void OnDestroy() => Strings.LanguageChanged -= OnLanguageChanged;
        void OnLanguageChanged() { if (sheet.IsOpen && dose != null) Render(); }

        public void Open(string doseId)
        {
            dose = repository.GetDose(doseId);
            if (dose == null) return;
            var now = clock.Now;
            // Default "taken at": what was recorded, else now for today's doses, else the scheduled time.
            takenAt = dose.TakenAt ?? (dose.ScheduledTime.Date == now.Date ? Truncate(now) : dose.ScheduledTime);
            if (takenAt > now) takenAt = Truncate(now);
            reasonChips.Select(Mathf.Max(0, Array.IndexOf(Reasons, dose.Record?.Reason ?? SkipReason.None)), notify: false);
            Render();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        void Render()
        {
            var now = clock.Now;
            medicationName.text = AppFormat.MedicationTitle(dose.MedicationName, dose.Strength);
            scheduled.text = Strings.Format("dose.sheet.scheduled", AppFormat.DayTime(dose.ScheduledTime, now));
            status.text = Strings.Format("dose.sheet.status", AppFormat.DoseStatusText(dose, now));
            bool hasNote = !string.IsNullOrWhiteSpace(dose.DoseNote);
            doseNote.gameObject.SetActive(hasNote);
            if (hasNote) doseNote.text = Strings.Format("dose.sheet.dose", dose.DoseNote); // user's own text
            clear.gameObject.SetActive(dose.IsRecorded);
            RenderTime();
        }

        void RenderTime()
        {
            timeLabel.text = AppFormat.DayTime(takenAt, clock.Now);
            timeLater.interactable = takenAt.AddMinutes(15) <= clock.Now;
            // Icon buttons have no tint transition; dim the icon so "can't go later than now" is visible.
            var icon = timeLater.transform.Find("Icon");
            if (icon != null) icon.GetComponent<Graphic>().canvasRenderer.SetAlpha(timeLater.interactable ? 1f : 0.35f);
        }

        void ShiftTime(int minutes)
        {
            var next = takenAt.AddMinutes(minutes);
            var now = clock.Now;
            if (next > now) next = Truncate(now);
            // Keep the recorded time near its scheduled day; this is a log, not a schedule change.
            var earliest = dose.ScheduledTime.AddHours(-12);
            if (next < earliest) next = earliest;
            takenAt = next;
            RenderTime();
        }

        void OnMarkTaken()
        {
            var previous = dose.Record;
            string id = dose.Id;
            if (!repository.MarkDoseTaken(id, takenAt)) return;
            sheet.Hide();
            ShowUndo("snackbar.dose_taken", id, previous);
        }

        void OnSkip()
        {
            var previous = dose.Record;
            string id = dose.Id;
            var reason = Reasons[Mathf.Clamp(reasonChips.SelectedIndex, 0, Reasons.Length - 1)];
            if (!repository.SkipDose(id, Truncate(clock.Now), reason)) return;
            sheet.Hide();
            ShowUndo("snackbar.dose_skipped", id, previous);
        }

        void OnClear()
        {
            var removed = repository.ClearDoseRecord(dose.Id);
            sheet.Hide();
            if (removed != null)
                snackbar.Show(Strings.Get("snackbar.dose_cleared"), Strings.Get("snackbar.undo"), () => repository.RestoreDoseRecord(removed));
        }

        /// <summary>Records a dose as taken now (row button) with Undo, without opening the sheet.</summary>
        public void QuickMarkTaken(string doseId)
        {
            var target = repository.GetDose(doseId);
            if (target == null) return;
            var previous = target.Record;
            if (repository.MarkDoseTaken(doseId, Truncate(clock.Now))) ShowUndo("snackbar.dose_taken", doseId, previous);
        }

        void ShowUndo(string messageKey, string doseId, DoseRecord previous)
        {
            snackbar.Show(Strings.Get(messageKey), Strings.Get("snackbar.undo"), () =>
            {
                repository.ClearDoseRecord(doseId);
                if (previous != null) repository.RestoreDoseRecord(previous);
            });
        }

        static DateTime Truncate(DateTime t) => new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, t.Kind);
    }
}
