using System;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Activity
{
    /// <summary>One logged activity: type, duration, optional steps, time and note. Tap to edit.</summary>
    public sealed class ActivityRowView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text note;
        [SerializeField] TMP_Text minutes;
        [SerializeField] GameObject divider;

        string entryId;
        public event Action<string> Clicked;
        public string EntryId => entryId;
        public Button RowButton => button;

        void Awake() => button.onClick.AddListener(() => { if (entryId != null) Clicked?.Invoke(entryId); });

        public void Bind(ActivityEntry entry, bool showDivider)
        {
            entryId = entry.Id;
            title.text = AppFormat.ActivityKindName(entry.Kind);
            subtitle.text = entry.Steps.HasValue
                ? Strings.Format("activity.row.detail_steps", AppFormat.Time(entry.Start), AppFormat.Steps(entry.Steps.Value))
                : AppFormat.Time(entry.Start);
            bool hasNote = !string.IsNullOrWhiteSpace(entry.Note);
            note.gameObject.SetActive(hasNote);
            if (hasNote) note.text = entry.Note; // user's own text
            minutes.text = AppFormat.Minutes(entry.DurationMinutes);
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
