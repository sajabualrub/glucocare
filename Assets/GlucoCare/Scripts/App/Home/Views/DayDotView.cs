using System;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Home
{
    /// <summary>One day in the weekly consistency strip: filled disc + check when logged, empty ring otherwise.</summary>
    public sealed class DayDotView : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] Image ring;
        [SerializeField] Image check;
        [SerializeField] ThemedText dayLabel;

        public void Bind(bool logged, bool isToday, string label)
        {
            fill.enabled = logged;
            check.enabled = logged;
            ring.enabled = !logged;
            dayLabel.GetComponent<TMP_Text>().text = label;
            dayLabel.Style = isToday ? TextStyle.LabelSmallStrong : TextStyle.LabelSmall;
            dayLabel.Color = isToday ? ColorToken.TextPrimary : ColorToken.TextSecondary;
        }
    }
}
