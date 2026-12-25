using System;
using System.Collections.Generic;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Meds
{
    /// <summary>
    /// Add / edit / delete a medication exactly as the prescriber set it. The dose is free text
    /// ("as prescribed"): there is no numeric dose field, no unit maths and nothing derived from
    /// glucose readings. Validation only checks that the plan is complete.
    /// </summary>
    public sealed class MedicationEditorSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] TMP_Text title;
        [SerializeField] Button close;
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] TMP_InputField strengthInput;
        [SerializeField] ChoiceChips formChips;          // MedicationForm order
        [SerializeField] TMP_InputField doseInput;
        [SerializeField] RectTransform timesList;
        [SerializeField] ScheduleTimeRowView timeRowPrefab;
        [SerializeField] Button addTime;
        [SerializeField] ChoiceChips daysMode;            // Every day / Specific days
        [SerializeField] GameObject weekdayBlock;
        [SerializeField] ChoiceChips weekdayChips;        // multi-select, AppFormat.WeekOrder
        [SerializeField] TMP_Text startLabel;
        [SerializeField] Button startPrevious;
        [SerializeField] Button startNext;
        [SerializeField] ChoiceChips endMode;             // No end date / Ends on a date
        [SerializeField] GameObject endRow;
        [SerializeField] TMP_Text endLabel;
        [SerializeField] Button endPrevious;
        [SerializeField] Button endNext;
        [SerializeField] TMP_InputField instructionsInput;
        [SerializeField] TMP_InputField prescriberInput;
        [SerializeField] SegmentedControl statusControl;  // Active / Paused
        [SerializeField] GameObject errorRow;
        [SerializeField] TMP_Text errorText;
        [SerializeField] Button save;
        [SerializeField] Button cancel;
        [SerializeField] Button delete;
        [SerializeField] ScrollRect scroll;
        [SerializeField] int maxTimes = 6;

        IHealthRepository repository;
        IClock clock;
        ConfirmDialog confirm;
        Snackbar snackbar;

        Medication working;
        bool isNew;
        DateTime endDate;
        readonly List<ScheduleTimeRowView> timeRows = new List<ScheduleTimeRowView>();

        public bool IsOpen => sheet.IsOpen;
        public string LastError { get; private set; }

        // Test hooks (Play-mode QC drives these real controls).
        public TMP_InputField NameInput => nameInput;
        public TMP_InputField StrengthInput => strengthInput;
        public TMP_InputField DoseInput => doseInput;
        public ChoiceChips FormChips => formChips;
        public Button AddTimeButton => addTime;
        public Button SaveButton => save;
        public Button DeleteButton => delete;
        public SegmentedControl StatusControl => statusControl;
        public IReadOnlyList<ScheduleTimeRowView> TimeRows => timeRows;

        public void Initialize(IHealthRepository repo, IClock time, ConfirmDialog dialog, Snackbar bar)
        {
            repository = repo;
            clock = time;
            confirm = dialog;
            snackbar = bar;

            close.onClick.AddListener(sheet.Hide);
            cancel.onClick.AddListener(sheet.Hide);
            save.onClick.AddListener(OnSave);
            delete.onClick.AddListener(OnDelete);
            addTime.onClick.AddListener(OnAddTime);
            daysMode.SelectionChanged += _ => { RenderDays(); ClearError(); };
            weekdayChips.MaskChanged += _ => ClearError();
            endMode.SelectionChanged += _ => { RenderDates(); ClearError(); };
            startPrevious.onClick.AddListener(() => ShiftStart(-1));
            startNext.onClick.AddListener(() => ShiftStart(1));
            endPrevious.onClick.AddListener(() => ShiftEnd(-1));
            endNext.onClick.AddListener(() => ShiftEnd(1));
            nameInput.onValueChanged.AddListener(_ => ClearError());
            Strings.LanguageChanged += OnLanguageChanged;
        }

        void OnDestroy() => Strings.LanguageChanged -= OnLanguageChanged;

        void OnLanguageChanged()
        {
            if (!sheet.IsOpen) return;
            title.text = Strings.Get(isNew ? "med.editor.add" : "med.editor.edit");
            foreach (var row in timeRows) row.Render();
            RenderDates();
        }

        public void OpenAdd()
        {
            isNew = true;
            working = new Medication(repository.NewMedicationId())
            {
                Form = MedicationForm.Tablet,
                StartDate = clock.Now.Date,
                Days = WeekDays.Every
            };
            working.Times.Add(new ScheduleTime(8, 0, reminderOn: true));
            Open();
        }

        public void OpenEdit(string medicationId)
        {
            var med = repository.GetMedication(medicationId);
            if (med == null) return;
            isNew = false;
            working = med;
            Open();
        }

        public void Close() => sheet.Hide();

        void Open()
        {
            title.text = Strings.Get(isNew ? "med.editor.add" : "med.editor.edit");
            nameInput.text = working.Name ?? string.Empty;
            strengthInput.text = working.Strength ?? string.Empty;
            doseInput.text = working.DoseNote ?? string.Empty;
            instructionsInput.text = working.Instructions ?? string.Empty;
            prescriberInput.text = working.PrescribedBy ?? string.Empty;
            formChips.Select((int)working.Form, notify: false);
            statusControl.Select(working.Paused ? 1 : 0, notify: false);

            bool every = working.Days == WeekDays.Every;
            daysMode.Select(every ? 0 : 1, notify: false);
            weekdayChips.SetMask(ToMask(every ? WeekDays.None : working.Days));
            endDate = working.EndDate ?? working.StartDate.AddDays(30);
            endMode.Select(working.EndDate.HasValue ? 1 : 0, notify: false);

            delete.gameObject.SetActive(!isNew);
            ClearError();
            RenderTimes();
            RenderDays();
            RenderDates();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        // ---------------- Times ----------------

        void RenderTimes()
        {
            for (int i = 0; i < working.Times.Count; i++)
            {
                var row = GetTimeRow(i);
                row.Bind(working.Times[i], canRemove: working.Times.Count > 1);
            }
            for (int i = working.Times.Count; i < timeRows.Count; i++) timeRows[i].gameObject.SetActive(false);
            addTime.gameObject.SetActive(working.Times.Count < maxTimes);
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }

        ScheduleTimeRowView GetTimeRow(int index)
        {
            while (timeRows.Count <= index)
            {
                var row = Instantiate(timeRowPrefab, timesList, false);
                row.RemoveRequested += OnRemoveTime;
                row.Changed += ClearError;
                timeRows.Add(row);
            }
            var r = timeRows[index];
            r.gameObject.SetActive(true);
            r.transform.SetSiblingIndex(index);
            return r;
        }

        void OnAddTime()
        {
            if (working.Times.Count >= maxTimes) return;
            // Start four hours after the last time (wrapping at midnight); the user adjusts it.
            var last = working.Times.Count > 0 ? working.Times[working.Times.Count - 1] : new ScheduleTime(4, 0);
            int minutes = (last.Hour * 60 + last.Minute + 240) % 1440;
            working.Times.Add(new ScheduleTime(minutes / 60, minutes % 60, reminderOn: true));
            ClearError();
            RenderTimes();
        }

        void OnRemoveTime(ScheduleTimeRowView row)
        {
            if (working.Times.Count <= 1) return;
            working.Times.Remove(row.Time);
            ClearError();
            RenderTimes();
        }

        // ---------------- Days & dates ----------------

        void RenderDays() => weekdayBlock.SetActive(daysMode.SelectedIndex == 1);

        void RenderDates()
        {
            startLabel.text = AppFormat.LongDate(working.StartDate);
            bool hasEnd = endMode.SelectedIndex == 1;
            endRow.SetActive(hasEnd);
            if (endDate < working.StartDate) endDate = working.StartDate;
            endLabel.text = AppFormat.LongDate(endDate);
            endPrevious.interactable = endDate > working.StartDate;
        }

        void ShiftStart(int days)
        {
            working.StartDate = working.StartDate.AddDays(days);
            ClearError();
            RenderDates();
        }

        void ShiftEnd(int days)
        {
            endDate = endDate.AddDays(days);
            if (endDate < working.StartDate) endDate = working.StartDate;
            ClearError();
            RenderDates();
        }

        static int ToMask(WeekDays days)
        {
            int mask = 0;
            for (int i = 0; i < AppFormat.WeekOrder.Length; i++)
                if (days.Includes(AppFormat.WeekOrder[i])) mask |= 1 << i;
            return mask;
        }

        static WeekDays FromMask(int mask)
        {
            var days = WeekDays.None;
            for (int i = 0; i < AppFormat.WeekOrder.Length; i++)
                if ((mask & (1 << i)) != 0) days |= WeekDaysExtensions.Of(AppFormat.WeekOrder[i]);
            return days;
        }

        // ---------------- Save / delete ----------------

        void ClearError()
        {
            LastError = null;
            if (errorRow != null) errorRow.SetActive(false);
        }

        void ShowError(string key)
        {
            LastError = key;
            errorText.text = Strings.Get(key);
            errorRow.SetActive(true);
        }

        void OnSave()
        {
            string name = nameInput.text?.Trim();
            if (string.IsNullOrEmpty(name)) { ShowError("med.error.name"); return; }
            if (working.Times.Count == 0) { ShowError("med.error.times"); return; }
            var seen = new HashSet<int>();
            foreach (var t in working.Times)
                if (!seen.Add(t.Hour * 60 + t.Minute)) { ShowError("med.error.duplicate"); return; }
            var days = daysMode.SelectedIndex == 0 ? WeekDays.Every : FromMask(weekdayChips.SelectedMask);
            if (days == WeekDays.None) { ShowError("med.error.days"); return; }
            bool hasEnd = endMode.SelectedIndex == 1;
            if (hasEnd && endDate < working.StartDate) { ShowError("med.error.end"); return; }

            working.Name = name;
            working.Strength = Clean(strengthInput.text);
            working.DoseNote = Clean(doseInput.text);
            working.Instructions = Clean(instructionsInput.text);
            working.PrescribedBy = Clean(prescriberInput.text);
            working.Form = (MedicationForm)Mathf.Clamp(formChips.SelectedIndex, 0, 4);
            working.Paused = statusControl.SelectedIndex == 1;
            working.Days = days;
            working.EndDate = hasEnd ? endDate : (DateTime?)null;
            working.Times.Sort((a, b) => (a.Hour * 60 + a.Minute).CompareTo(b.Hour * 60 + b.Minute));

            if (isNew) repository.AddMedication(working);
            else repository.UpdateMedication(working);
            sheet.Hide();
            snackbar.Show(Strings.Get("snackbar.med_saved"));
        }

        static string Clean(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        void OnDelete()
        {
            if (isNew || working == null) return;
            string id = working.Id;
            confirm.Show(Strings.Get("confirm.med_delete.title"),
                Strings.Format("confirm.med_delete.body", AppFormat.MedicationTitle(working.Name, working.Strength)),
                Strings.Get("confirm.delete.confirm"), () =>
                {
                    var removed = repository.DeleteMedication(id);
                    sheet.Hide();
                    if (removed != null)
                        snackbar.Show(Strings.Get("snackbar.med_deleted"), Strings.Get("snackbar.undo"), () => repository.AddMedication(removed));
                },
                Strings.Get("common.cancel"), null);
        }
    }
}
