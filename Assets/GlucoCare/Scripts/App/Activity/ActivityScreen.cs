using System;
using System.Collections.Generic;
using GlucoCare.App.Glucose;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Activity
{
    /// <summary>
    /// Activity (opened from Home): last-7-days summary, an optional weekly goal the user sets
    /// themselves, and the history by day. Descriptive only: no praise, streaks or judgement.
    /// </summary>
    public sealed class ActivityScreen : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [SerializeField] Button logActivity;
        [SerializeField] TMP_Text weekMinutes;
        [SerializeField] TMP_Text weekSessions;
        [SerializeField] GameObject goalProgress;
        [SerializeField] TMP_Text goalLine;
        [SerializeField] PillBar goalBar;
        [SerializeField] TMP_InputField goalInput;
        [SerializeField] RectTransform historyList;
        [SerializeField] GameObject historyEmpty;
        [SerializeField] DayGroupView dayGroupPrefab;
        [SerializeField] ActivityRowView rowPrefab;
        [SerializeField] int historyDays = 30;

        IHealthRepository repository;
        IClock clock;
        ActivityEditorSheet editor;
        readonly List<DayGroupView> groups = new List<DayGroupView>();
        readonly List<ActivityRowView> rows = new List<ActivityRowView>();

        public bool IsOpen => sheet.IsOpen;
        public Button LogActivityButton => logActivity;
        public TMP_InputField GoalInput => goalInput;
        public string WeekMinutesText => weekMinutes.text;
        public string GoalLineText => goalLine.text;
        public IReadOnlyList<ActivityRowView> Rows => rows;
        public int VisibleRows { get; private set; }

        public void Initialize(IHealthRepository repo, IClock time, ActivityEditorSheet activityEditor)
        {
            repository = repo;
            clock = time;
            editor = activityEditor;
            close.onClick.AddListener(sheet.Hide);
            logActivity.onClick.AddListener(editor.OpenAdd);
            goalInput.onEndEdit.AddListener(OnGoalEdited);
            repository.Changed += c => { if (sheet.IsOpen && (c & HealthDataChange.Activities) != 0) Render(); };
            Strings.LanguageChanged += () => { if (sheet.IsOpen) Render(); };
        }

        public void Open()
        {
            Render();
            sheet.Show();
        }

        void OnGoalEdited(string text)
        {
            var settings = repository.GetActivitySettings();
            settings.WeeklyGoalMinutes = AppFormat.TryParseValue(text, out var v) && v >= 1 && v <= 3000 ? (int?)(int)Math.Round(v) : null;
            repository.SetActivitySettings(settings);
        }

        public void Render()
        {
            var now = clock.Now;
            int total = 0, sessions = 0;
            foreach (var a in repository.GetActivities(now.Date.AddDays(-6), now))
            {
                total += a.DurationMinutes;
                sessions++;
            }
            weekMinutes.text = AppFormat.Minutes(total);
            weekSessions.text = Strings.Plural("activity.sessions", sessions);

            var settings = repository.GetActivitySettings();
            if (!goalInput.isFocused) goalInput.SetTextWithoutNotify(settings.WeeklyGoalMinutes?.ToString(Strings.Culture) ?? string.Empty);
            bool hasGoal = settings.WeeklyGoalMinutes.HasValue;
            goalProgress.SetActive(hasGoal);
            if (hasGoal)
            {
                // The user's own goal beside what was logged: no praise, colours or verdicts.
                goalLine.text = Strings.Format("activity.goal.line", AppFormat.Minutes(total), AppFormat.Minutes(settings.WeeklyGoalMinutes.Value));
                goalBar.Value = (float)total / settings.WeeklyGoalMinutes.Value;
            }
            RenderHistory(now);
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }

        void RenderHistory(DateTime now)
        {
            var entries = repository.GetActivities(now.Date.AddDays(-(historyDays - 1)), now);
            int groupIndex = 0, rowIndex = 0;
            for (int back = 0; back < historyDays; back++)
            {
                var day = now.Date.AddDays(-back);
                var dayEntries = new List<ActivityEntry>();
                for (int i = entries.Count - 1; i >= 0; i--) if (entries[i].Start.Date == day) dayEntries.Add(entries[i]);
                if (dayEntries.Count == 0) continue;
                var group = GetGroup(groupIndex++);
                int dayMinutes = 0;
                foreach (var e in dayEntries) dayMinutes += e.DurationMinutes;
                string heading = day == now.Date ? Strings.Get("entry.today") : day == now.Date.AddDays(-1) ? Strings.Get("entry.yesterday") : AppFormat.LongDate(day);
                group.Heading.text = Strings.Format("activity.day.heading", heading, AppFormat.Minutes(dayMinutes));
                int first = group.FirstRowIndex;
                for (int i = 0; i < dayEntries.Count; i++)
                {
                    var row = GetRow(rowIndex++);
                    row.transform.SetParent(group.Rows, false);
                    row.transform.SetSiblingIndex(first + i);
                    row.Bind(dayEntries[i], showDivider: i < dayEntries.Count - 1);
                }
            }
            for (int g = groupIndex; g < groups.Count; g++) groups[g].gameObject.SetActive(false);
            for (int r = rowIndex; r < rows.Count; r++) rows[r].gameObject.SetActive(false);
            VisibleRows = rowIndex;
            historyEmpty.SetActive(rowIndex == 0);
        }

        DayGroupView GetGroup(int index)
        {
            while (groups.Count <= index) groups.Add(Instantiate(dayGroupPrefab, historyList, false));
            var g = groups[index];
            g.gameObject.SetActive(true);
            g.transform.SetSiblingIndex(index);
            return g;
        }

        ActivityRowView GetRow(int index)
        {
            while (rows.Count <= index)
            {
                var row = Instantiate(rowPrefab, historyList, false);
                row.Clicked += editor.OpenEdit;
                rows.Add(row);
            }
            rows[index].gameObject.SetActive(true);
            return rows[index];
        }
    }
}
