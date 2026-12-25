using System;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Activity
{
    /// <summary>Add / edit / delete an activity: type, duration, optional steps, date and time, optional note.</summary>
    public sealed class ActivityEditorSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] TMP_Text title;
        [SerializeField] Button close;
        [SerializeField] ChoiceChips kindChips;      // KindOrder
        [SerializeField] TMP_Text durationLabel;
        [SerializeField] Button durationLess;
        [SerializeField] Button durationMore;
        [SerializeField] TMP_InputField stepsInput;
        [SerializeField] TMP_Text dateLabel;
        [SerializeField] Button datePrevious;
        [SerializeField] Button dateNext;
        [SerializeField] TMP_Text timeLabel;
        [SerializeField] Button timeEarlier;
        [SerializeField] Button timeLater;
        [SerializeField] TMP_InputField noteInput;
        [SerializeField] GameObject errorRow;
        [SerializeField] TMP_Text errorText;
        [SerializeField] Button save;
        [SerializeField] Button cancel;
        [SerializeField] Button delete;
        [SerializeField] ScrollRect scroll;

        public static readonly ActivityKind[] KindOrder =
            { ActivityKind.Walk, ActivityKind.Running, ActivityKind.Cycling, ActivityKind.Swimming, ActivityKind.Strength, ActivityKind.Other };
        const int MinMinutes = 5, MaxMinutes = 600, StepMinutes = 5, MaxSteps = 100000;

        IHealthRepository repository;
        IClock clock;
        ConfirmDialog confirm;
        Snackbar snackbar;
        ActivityEntry editing;
        DateTime start;
        int minutes;

        public bool IsOpen => sheet.IsOpen;
        public string LastError { get; private set; }
        public ChoiceChips KindChips => kindChips;
        public Button DurationMore => durationMore;
        public Button DurationLess => durationLess;
        public TMP_InputField StepsInput => stepsInput;
        public TMP_InputField NoteInput => noteInput;
        public Button SaveButton => save;
        public Button DeleteButton => delete;
        public Button TimeEarlier => timeEarlier;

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
            durationLess.onClick.AddListener(() => SetMinutes(minutes - StepMinutes));
            durationMore.onClick.AddListener(() => SetMinutes(minutes + StepMinutes));
            datePrevious.onClick.AddListener(() => Shift(TimeSpan.FromDays(-1)));
            dateNext.onClick.AddListener(() => Shift(TimeSpan.FromDays(1)));
            timeEarlier.onClick.AddListener(() => Shift(TimeSpan.FromMinutes(-15)));
            timeLater.onClick.AddListener(() => Shift(TimeSpan.FromMinutes(15)));
            stepsInput.onValueChanged.AddListener(_ => ClearError());
            Strings.LanguageChanged += () => { if (sheet.IsOpen) Render(); };
        }

        public void OpenAdd()
        {
            editing = null;
            var now = clock.Now;
            start = Truncate(now.AddMinutes(-30));
            minutes = 30;
            kindChips.Select(0, notify: false);
            stepsInput.SetTextWithoutNotify(string.Empty);
            noteInput.SetTextWithoutNotify(string.Empty);
            Open();
        }

        public void OpenEdit(string id)
        {
            editing = repository.GetActivity(id);
            if (editing == null) return;
            start = editing.Start;
            minutes = editing.DurationMinutes;
            kindChips.Select(Mathf.Max(0, Array.IndexOf(KindOrder, editing.Kind)), notify: false);
            stepsInput.SetTextWithoutNotify(editing.Steps?.ToString(Strings.Culture) ?? string.Empty);
            noteInput.SetTextWithoutNotify(editing.Note ?? string.Empty);
            Open();
        }

        void Open()
        {
            delete.gameObject.SetActive(editing != null);
            ClearError();
            Render();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        void Render()
        {
            title.text = Strings.Get(editing == null ? "activity.editor.add" : "activity.editor.edit");
            durationLabel.text = AppFormat.Minutes(minutes);
            durationLess.interactable = minutes > MinMinutes;
            durationMore.interactable = minutes < MaxMinutes;
            var now = clock.Now;
            dateLabel.text = start.Date == now.Date ? Strings.Get("entry.today")
                : start.Date == now.Date.AddDays(-1) ? Strings.Get("entry.yesterday") : AppFormat.LongDate(start);
            timeLabel.text = AppFormat.Time(start);
            dateNext.interactable = start.Date < now.Date;
            timeLater.interactable = start.AddMinutes(15) <= now;
            Dim(dateNext);
        }

        static void Dim(Button b)
        {
            var icon = b.transform.Find("Icon");
            if (icon != null) icon.GetComponent<Graphic>().canvasRenderer.SetAlpha(b.interactable ? 1f : 0.35f);
        }

        void SetMinutes(int value)
        {
            minutes = Mathf.Clamp(value, MinMinutes, MaxMinutes);
            Render();
        }

        void Shift(TimeSpan delta)
        {
            var next = start + delta;
            if (next > clock.Now) next = Truncate(clock.Now); // never in the future
            start = next;
            Render();
        }

        void ClearError()
        {
            LastError = null;
            errorRow.SetActive(false);
        }

        void ShowError(string key)
        {
            LastError = key;
            errorText.text = Strings.Get(key);
            errorRow.SetActive(true);
        }

        void OnSave()
        {
            int? steps = null;
            if (!string.IsNullOrWhiteSpace(stepsInput.text))
            {
                if (!AppFormat.TryParseValue(stepsInput.text, out var s) || s < 0 || s > MaxSteps || s % 1 != 0)
                {
                    ShowError("activity.error.steps");
                    return;
                }
                steps = (int)s;
            }
            var kind = KindOrder[Mathf.Clamp(kindChips.SelectedIndex, 0, KindOrder.Length - 1)];
            string note = string.IsNullOrWhiteSpace(noteInput.text) ? null : noteInput.text.Trim();
            var entry = new ActivityEntry(editing?.Id ?? repository.NewActivityId(), kind, start, minutes, note, steps);
            bool isNew = editing == null;
            if (isNew) repository.AddActivity(entry);
            else repository.UpdateActivity(entry);
            sheet.Hide();
            if (isNew) snackbar.Show(Strings.Get("activity.saved"), Strings.Get("snackbar.undo"), () => repository.DeleteActivity(entry.Id));
            else snackbar.Show(Strings.Get("snackbar.food_saved"));
        }

        void OnDelete()
        {
            if (editing == null) return;
            string id = editing.Id;
            confirm.Show(Strings.Get("activity.delete.title"), AppFormat.ActivityKindName(editing.Kind) + " · " + AppFormat.Minutes(editing.DurationMinutes),
                Strings.Get("confirm.delete.confirm"), () =>
                {
                    var removed = repository.DeleteActivity(id);
                    sheet.Hide();
                    if (removed != null) snackbar.Show(Strings.Get("activity.deleted"), Strings.Get("snackbar.undo"), () => repository.AddActivity(removed));
                }, Strings.Get("common.cancel"), null);
        }

        static DateTime Truncate(DateTime t) => new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute - t.Minute % 5, 0, t.Kind);
    }
}
