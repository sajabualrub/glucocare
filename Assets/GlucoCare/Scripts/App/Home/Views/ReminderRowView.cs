using System;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Home
{
    /// <summary>A reminder row: category tile (bell), title and when.</summary>
    public sealed class ReminderRowView : MonoBehaviour
    {
        [SerializeField] IconTile tile;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] GameObject divider;

        public void Bind(Reminder reminder, DateTime now, bool showDivider)
        {
            title.text = reminder.Title ?? AppFormat.ReminderKind(reminder.Kind);
            subtitle.text = AppFormat.DayTime(reminder.Time, now);
            if (tile != null) tile.Category = CategoryFor(reminder.Kind);
            if (divider != null) divider.SetActive(showDivider);
        }

        static Category CategoryFor(ReminderKind kind)
        {
            switch (kind)
            {
                case ReminderKind.GlucoseCheck: return Category.Glucose;
                case ReminderKind.Medication: return Category.Medication;
                default: return Category.Neutral;
            }
        }
    }
}
