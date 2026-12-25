using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Home
{
    /// <summary>Today's scheduled dose with a "Mark taken" action. Records only; never advises.</summary>
    public sealed class MedicationRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] Button markTaken;
        [SerializeField] GameObject takenGroup;
        [SerializeField] TMP_Text takenLabel;
        [SerializeField] GameObject divider;

        string doseId;

        public event Action<string> MarkTakenRequested;

        public string DoseId => doseId;
        public Button MarkTakenButton => markTaken;

        void OnEnable() => markTaken.onClick.AddListener(OnMarkTaken);
        void OnDisable() => markTaken.onClick.RemoveListener(OnMarkTaken);

        void OnMarkTaken()
        {
            if (!string.IsNullOrEmpty(doseId)) MarkTakenRequested?.Invoke(doseId);
        }

        public void Bind(MedicationDose dose, DateTime now, bool showDivider)
        {
            doseId = dose.Id;
            // Name and strength are the user's own text (data, not UI copy), so they are not looked up.
            title.text = AppFormat.MedicationTitle(dose.MedicationName, dose.Strength);
            var state = dose.StateAt(now);
            string when = AppFormat.Time(dose.ScheduledTime);
            switch (state)
            {
                case DoseState.Taken:
                    // Instructions (user text) on their own line: mixed-script lines reorder badly in RTL.
                    subtitle.text = string.IsNullOrEmpty(dose.Instructions) ? when : when + "\n" + dose.Instructions;
                    takenLabel.text = Strings.Format("home.meds.taken_at", AppFormat.Time(dose.TakenAt.Value));
                    break;
                case DoseState.Due:
                    subtitle.text = Strings.Format("home.meds.not_marked", when);
                    break;
                case DoseState.Upcoming:
                    subtitle.text = Strings.Format("home.meds.upcoming", when);
                    break;
                default: // Skipped / Missed: neutral wording, no warning styling
                    subtitle.text = Strings.Format("home.meds.scheduled", when, AppFormat.DoseStatusText(dose, now));
                    break;
            }
            bool taken = state == DoseState.Taken;
            markTaken.gameObject.SetActive(!taken && state != DoseState.Skipped);
            takenGroup.SetActive(taken);
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
