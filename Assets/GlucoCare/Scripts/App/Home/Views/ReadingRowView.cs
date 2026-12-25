using System;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Home
{
    /// <summary>
    /// Reading row: context, time, optional note, value with unit, and status as icon + word.
    /// Tapping it raises <see cref="Clicked"/> with the reading id (view / edit / delete).
    /// </summary>
    public sealed class ReadingRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text note;
        [SerializeField] TMP_Text value;
        [SerializeField] Image statusIcon;
        [SerializeField] ThemedGraphic statusIconTheme;
        [SerializeField] TMP_Text statusLabel;
        [SerializeField] ThemedText statusLabelTheme;
        [SerializeField] GameObject divider;
        [SerializeField] Button button;

        string readingId;

        public event Action<string> Clicked;

        public string ReadingId => readingId;

        void Awake()
        {
            if (button != null) button.onClick.AddListener(() => { if (readingId != null) Clicked?.Invoke(readingId); });
        }

        /// <param name="timeOnly">Show only the time (rows under a day heading).</param>
        public void Bind(GlucoseReading reading, GlucoseUnit unit, DateTime now, bool showDivider, bool timeOnly = false)
        {
            readingId = reading.Id;
            var status = GlucoseRange.Classify(reading);
            title.text = AppFormat.Context(reading.Context);
            subtitle.text = timeOnly ? AppFormat.Time(reading.Timestamp) : AppFormat.DayTime(reading.Timestamp, now);
            if (note != null)
            {
                bool hasNote = !string.IsNullOrEmpty(reading.Note);
                note.gameObject.SetActive(hasNote);
                if (hasNote) note.text = reading.Note;
            }
            value.text = AppFormat.ValueWithUnit(reading, unit);
            statusLabel.text = GlucoCare.Core.Localization.Strings.Get(AppFormat.StatusKey(status));
            var token = AppFormat.TextToken(status);
            statusLabelTheme.Color = token;
            statusIconTheme.Token = token;
            var shapes = DesignSystemSettings.Instance.Shapes;
            statusIcon.sprite = shapes.GetIcon(AppFormat.Icon(status));
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
