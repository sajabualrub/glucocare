using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Meds
{
    /// <summary>One dose time in the medication editor: ‹ time ›, reminder setting, remove.</summary>
    public sealed class ScheduleTimeRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text timeLabel;
        [SerializeField] Button earlier;
        [SerializeField] Button later;
        [SerializeField] Button reminder;
        [SerializeField] TMP_Text reminderLabel;
        [SerializeField] Button remove;

        /// <summary>Reminder choices cycled by the reminder button: off, at the time, 10 / 30 min before.</summary>
        static readonly int[] LeadOptions = { -1, 0, 10, 30 };

        ScheduleTime time;
        public event Action<ScheduleTimeRowView> RemoveRequested;
        public event Action Changed;
        public ScheduleTime Time => time;
        public Button ReminderButton => reminder;

        void Awake()
        {
            earlier.onClick.AddListener(() => Step(-15));
            later.onClick.AddListener(() => Step(15));
            reminder.onClick.AddListener(CycleReminder);
            remove.onClick.AddListener(() => RemoveRequested?.Invoke(this));
        }

        public void Bind(ScheduleTime value, bool canRemove)
        {
            time = value;
            remove.gameObject.SetActive(canRemove);
            Render();
        }

        void Step(int minutes)
        {
            int total = ((time.Hour * 60 + time.Minute + minutes) % 1440 + 1440) % 1440;
            time.Hour = total / 60;
            time.Minute = total % 60;
            Render();
            Changed?.Invoke();
        }

        void CycleReminder()
        {
            int current = time.ReminderOn ? Array.IndexOf(LeadOptions, time.ReminderLeadMinutes) : 0;
            int next = (Mathf.Max(current, 0) + 1) % LeadOptions.Length;
            time.ReminderOn = LeadOptions[next] >= 0;
            time.ReminderLeadMinutes = Mathf.Max(0, LeadOptions[next]);
            Render();
        }

        public void Render()
        {
            if (time == null) return;
            timeLabel.text = AppFormat.ClockTime(time.Hour, time.Minute);
            reminderLabel.text = AppFormat.ReminderSetting(time);
        }
    }
}
