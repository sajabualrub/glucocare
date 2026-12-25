using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Meds
{
    /// <summary>
    /// "x of y doses recorded as taken" for one medication, with a simple bar. Descriptive only:
    /// no score, reward or penalty. The number is always in the text, so the bar is never the only cue.
    /// </summary>
    public sealed class RecordedDosesRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text detail;
        [SerializeField] PillBar bar;
        [SerializeField] GameObject divider;

        public void Bind(string name, string strength, int taken, int total, bool showDivider)
        {
            title.text = AppFormat.MedicationTitle(name, strength);
            // Nothing scheduled (paused, or not due in the period): say so instead of "0 of 0", and no bar.
            bool any = total > 0;
            detail.text = any ? Strings.Format("meds.recorded.row", taken, total) : Strings.Get("meds.recorded.none");
            bar.gameObject.SetActive(any);
            if (any) bar.Value = (float)taken / total;
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
