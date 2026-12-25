using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Meds
{
    /// <summary>A medication in "My medications": name + strength, schedule summary, prescriber, paused badge.</summary>
    public sealed class MedicationListRowView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text detail;
        [SerializeField] GameObject pausedBadge;
        [SerializeField] GameObject divider;

        string medicationId;

        public event Action<string> Clicked;
        public string MedicationId => medicationId;
        public Button RowButton => button;

        void Awake() => button.onClick.AddListener(() => { if (medicationId != null) Clicked?.Invoke(medicationId); });

        public void Bind(Medication med, bool showDivider)
        {
            medicationId = med.Id;
            title.text = AppFormat.MedicationTitle(med.Name, med.Strength);
            subtitle.text = AppFormat.ScheduleSummary(med);
            bool hasPrescriber = !string.IsNullOrWhiteSpace(med.PrescribedBy);
            detail.gameObject.SetActive(hasPrescriber);
            if (hasPrescriber) detail.text = Strings.Format("meds.prescribed_by", med.PrescribedBy);
            pausedBadge.SetActive(med.Paused);
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
