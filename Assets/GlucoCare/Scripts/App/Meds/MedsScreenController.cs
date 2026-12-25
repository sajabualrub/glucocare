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

namespace GlucoCare.App.Meds
{
    /// <summary>
    /// Meds tab: today's doses by part of day, the medication list, recorded doses per medication and
    /// a per-day history. It records what the user logs against the prescriber's plan; it never
    /// calculates, suggests or changes doses, and uses no scores, streaks, rewards or blame.
    /// </summary>
    public sealed class MedsScreenController : MonoBehaviour
    {
        [Header("Actions")]
        [SerializeField] Button addMedication;

        [Header("Today")]
        [SerializeField] TMP_Text todaySummary;
        [SerializeField] RectTransform todayList;
        [SerializeField] GameObject todayEmpty;

        [Header("My medications")]
        [SerializeField] RectTransform medsGroup;
        [SerializeField] MedicationListRowView medRowPrefab;
        [SerializeField] GameObject medsEmpty;

        [Header("History")]
        [SerializeField] ChoiceChips rangeFilter;       // 7 / 30 days
        [SerializeField] RectTransform recordedGroup;
        [SerializeField] RecordedDosesRowView recordedRowPrefab;
        [SerializeField] TMP_Text recordedNote;
        [SerializeField] RectTransform historyList;
        [SerializeField] GameObject historyEmpty;

        [Header("Prefabs")]
        [SerializeField] DayGroupView dayGroupPrefab;
        [SerializeField] DoseRowView doseRowPrefab;

        static readonly int[] RangeDays = { 7, 30 };

        IHealthRepository repository;
        IClock clock;
        DoseSheet doseSheet;
        MedicationEditorSheet editor;
        bool initialized;
        int medsDecorations, recordedDecorations;

        readonly List<DayGroupView> todayGroups = new List<DayGroupView>();
        readonly List<DoseRowView> todayRows = new List<DoseRowView>();
        readonly List<MedicationListRowView> medRows = new List<MedicationListRowView>();
        readonly List<RecordedDosesRowView> recordedRows = new List<RecordedDosesRowView>();
        readonly List<DayGroupView> historyGroups = new List<DayGroupView>();
        readonly List<DoseRowView> historyRows = new List<DoseRowView>();

        // Test hooks (Play-mode QC drives the real controls).
        public ChoiceChips RangeFilter => rangeFilter;
        public IReadOnlyList<DoseRowView> TodayRows => todayRows;
        public IReadOnlyList<DoseRowView> HistoryRows => historyRows;
        public IReadOnlyList<MedicationListRowView> MedicationRows => medRows;
        public IReadOnlyList<RecordedDosesRowView> RecordedRows => recordedRows;
        public Button AddMedicationButton => addMedication;
        public int VisibleTodayRows { get; private set; }
        public int VisibleHistoryRows { get; private set; }
        public int VisibleMedicationRows { get; private set; }

        public void Initialize(IHealthRepository repo, IClock time, DoseSheet sheet, MedicationEditorSheet medicationEditor)
        {
            repository = repo;
            clock = time;
            doseSheet = sheet;
            editor = medicationEditor;
            // Group surfaces keep their Fill/Stroke layers first; rows are inserted after them.
            medsDecorations = medsGroup.childCount;
            recordedDecorations = recordedGroup.childCount;

            repository.Changed += OnDataChanged;
            Strings.LanguageChanged += Render;
            rangeFilter.SelectionChanged += _ => RenderHistory(clock.Now);
            addMedication.onClick.AddListener(editor.OpenAdd);
            initialized = true;
            Render();
        }

        void OnEnable() { if (initialized) Render(); }

        void OnDestroy()
        {
            if (!initialized) return;
            repository.Changed -= OnDataChanged;
            Strings.LanguageChanged -= Render;
        }

        void OnDataChanged(HealthDataChange change) { if ((change & HealthDataChange.Medications) != 0) Render(); }

        public void Render()
        {
            if (!initialized || !isActiveAndEnabled) return;
            var now = clock.Now;
            RenderToday(now);
            RenderMedications();
            RenderHistory(now);
        }

        // ---------------- Today ----------------

        void RenderToday(DateTime now)
        {
            var doses = repository.GetDoses(now);
            int taken = 0;
            foreach (var d in doses) if (d.StateAt(now) == DoseState.Taken) taken++;
            todaySummary.text = doses.Count == 0 ? Strings.Get("home.meds.none") : Strings.Format("home.meds.summary", taken, doses.Count);
            todayEmpty.SetActive(doses.Count == 0);

            int groupIndex = 0, rowIndex = 0;
            for (int part = 0; part < 4; part++)
            {
                DayGroupView group = null;
                int inGroup = 0, countInPart = 0;
                foreach (var d in doses) if ((int)DoseSchedule.PartOf(d.ScheduledTime) == part) countInPart++;
                if (countInPart == 0) continue;
                foreach (var d in doses)
                {
                    if ((int)DoseSchedule.PartOf(d.ScheduledTime) != part) continue;
                    if (group == null)
                    {
                        group = GetGroup(todayGroups, todayList, groupIndex++);
                        group.Heading.text = AppFormat.DayPartName((DayPart)part);
                    }
                    var row = GetRow(todayRows, rowIndex++);
                    PlaceRow(row.transform, group, inGroup++);
                    row.Bind(d, now, showDivider: inGroup < countInPart, allowQuickAction: true);
                }
            }
            Hide(todayGroups, groupIndex);
            Hide(todayRows, rowIndex);
            VisibleTodayRows = rowIndex;
            MirrorIfNeeded();
        }

        // ---------------- My medications ----------------

        void RenderMedications()
        {
            var meds = repository.GetMedications();
            medsEmpty.SetActive(meds.Count == 0);
            medsGroup.gameObject.SetActive(meds.Count > 0);
            for (int i = 0; i < meds.Count; i++)
            {
                while (medRows.Count <= i)
                {
                    var created = Instantiate(medRowPrefab, medsGroup, false);
                    created.Clicked += editor.OpenEdit;
                    medRows.Add(created);
                }
                var row = medRows[i];
                row.gameObject.SetActive(true);
                row.transform.SetSiblingIndex(medsDecorations + i);
                row.Bind(meds[i], showDivider: i < meds.Count - 1);
            }
            Hide(medRows, meds.Count);
            VisibleMedicationRows = meds.Count;
        }

        // ---------------- History & recorded doses ----------------

        void RenderHistory(DateTime now)
        {
            int days = RangeDays[Mathf.Clamp(rangeFilter.SelectedIndex, 0, RangeDays.Length - 1)];
            string period = Strings.Plural("period.last_days", days);
            recordedNote.text = Strings.Format("meds.recorded.note", period);

            // One pass over the period: per-day lists (newest first) and per-medication counts.
            var meds = repository.GetMedications();
            var taken = new Dictionary<string, int>();
            var total = new Dictionary<string, int>();
            int groupIndex = 0, rowIndex = 0;
            for (int back = 0; back < days; back++)
            {
                var day = now.Date.AddDays(-back);
                var doses = repository.GetDoses(day);
                int pastCount = 0;
                foreach (var d in doses) if (d.ScheduledTime <= now) pastCount++;
                if (pastCount == 0) continue;

                var group = GetGroup(historyGroups, historyList, groupIndex++);
                group.Heading.text = DayHeading(day, now);
                int inGroup = 0;
                for (int i = doses.Count - 1; i >= 0; i--) // latest first within the day
                {
                    var d = doses[i];
                    if (d.ScheduledTime > now) continue;
                    total[d.MedicationId] = (total.TryGetValue(d.MedicationId, out var t) ? t : 0) + 1;
                    if (d.StateAt(now) == DoseState.Taken) taken[d.MedicationId] = (taken.TryGetValue(d.MedicationId, out var k) ? k : 0) + 1;

                    var row = GetRow(historyRows, rowIndex++);
                    PlaceRow(row.transform, group, inGroup++);
                    row.Bind(d, now, showDivider: inGroup < pastCount, allowQuickAction: false);
                }
            }
            Hide(historyGroups, groupIndex);
            Hide(historyRows, rowIndex);
            VisibleHistoryRows = rowIndex;
            historyEmpty.SetActive(rowIndex == 0);

            for (int i = 0; i < meds.Count; i++)
            {
                while (recordedRows.Count <= i) recordedRows.Add(Instantiate(recordedRowPrefab, recordedGroup, false));
                var row = recordedRows[i];
                row.gameObject.SetActive(true);
                row.transform.SetSiblingIndex(recordedDecorations + i);
                var m = meds[i];
                row.Bind(m.Name, m.Strength, taken.TryGetValue(m.Id, out var x) ? x : 0, total.TryGetValue(m.Id, out var y) ? y : 0,
                    showDivider: i < meds.Count - 1);
            }
            Hide(recordedRows, meds.Count);
            recordedGroup.gameObject.SetActive(meds.Count > 0);
            MirrorIfNeeded();
        }

        static string DayHeading(DateTime day, DateTime now)
        {
            if (day == now.Date) return Strings.Get("entry.today");
            if (day == now.Date.AddDays(-1)) return Strings.Get("entry.yesterday");
            return AppFormat.LongDate(day);
        }

        // ---------------- Pools ----------------

        DayGroupView GetGroup(List<DayGroupView> pool, RectTransform parent, int index)
        {
            while (pool.Count <= index) pool.Add(Instantiate(dayGroupPrefab, parent, false));
            var g = pool[index];
            g.gameObject.SetActive(true);
            g.transform.SetSiblingIndex(index);
            return g;
        }

        DoseRowView GetRow(List<DoseRowView> pool, int index)
        {
            while (pool.Count <= index)
            {
                var row = Instantiate(doseRowPrefab, transform, false);
                row.Clicked += doseSheet.Open;
                row.MarkTakenRequested += doseSheet.QuickMarkTaken;
                pool.Add(row);
            }
            var r = pool[index];
            r.gameObject.SetActive(true);
            return r;
        }

        static void PlaceRow(Transform row, DayGroupView group, int indexInGroup)
        {
            int first = group.FirstRowIndex; // read before parenting: it counts the surface layers once
            row.SetParent(group.Rows, false);
            row.SetSiblingIndex(first + indexInGroup);
        }

        static void Hide<T>(List<T> pool, int from) where T : Component
        {
            for (int i = from; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
        }

        void MirrorIfNeeded()
        {
            // Newly instantiated rows/groups must follow the current layout direction.
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }
    }
}
