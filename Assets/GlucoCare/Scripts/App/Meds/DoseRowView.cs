using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Meds
{
    /// <summary>
    /// One scheduled dose (today's timeline or history): name + strength, time and instructions, and
    /// its state as icon + word. Tapping opens the dose sheet; "Mark taken" records it directly.
    /// </summary>
    public sealed class DoseRowView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] Image statusIcon;
        [SerializeField] ThemedGraphic statusIconTheme;
        [SerializeField] TMP_Text statusLabel;
        [SerializeField] ThemedText statusLabelTheme;
        [SerializeField] Button markTaken;
        [SerializeField] GameObject divider;

        string doseId;

        public event Action<string> Clicked;
        public event Action<string> MarkTakenRequested;

        public string DoseId => doseId;
        public Button MarkTakenButton => markTaken;
        public Button RowButton => button;

        void Awake()
        {
            button.onClick.AddListener(() => { if (doseId != null) Clicked?.Invoke(doseId); });
            markTaken.onClick.AddListener(() => { if (doseId != null) MarkTakenRequested?.Invoke(doseId); });
        }

        public void Bind(MedicationDose dose, DateTime now, bool showDivider, bool allowQuickAction)
        {
            doseId = dose.Id;
            var state = dose.StateAt(now);
            title.text = AppFormat.MedicationTitle(dose.MedicationName, dose.Strength);
            string when = AppFormat.Time(dose.ScheduledTime);
            // Instructions are the user's own text, shown as typed on their own line: mixing them with
            // the localized time on one line reorders badly when the two scripts differ.
            subtitle.text = string.IsNullOrEmpty(dose.Instructions) ? when : when + "\n" + dose.Instructions;

            statusIcon.sprite = DesignSystemSettings.Instance.Shapes.GetIcon(AppFormat.DoseIcon(state));
            var token = AppFormat.DoseToken(state);
            statusIconTheme.Token = token;
            statusLabelTheme.Color = token;
            statusLabel.text = AppFormat.DoseStatusText(dose, now);

            markTaken.gameObject.SetActive(allowQuickAction && (state == DoseState.Due || state == DoseState.Upcoming || state == DoseState.Missed));
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
