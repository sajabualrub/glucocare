using System;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Common
{
    /// <summary>
    /// Reusable modal: title, body, a primary and an optional secondary action. Callers pass the
    /// already-localized text and what to do on each choice.
    /// </summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] ModalDialog dialog;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [SerializeField] Button primary;
        [SerializeField] TMP_Text primaryLabel;
        [SerializeField] Button secondary;
        [SerializeField] TMP_Text secondaryLabel;
        [SerializeField] IconTile icon;

        Action onPrimary;
        Action onSecondary;

        public bool IsOpen => dialog.IsOpen;
        public Button PrimaryButton => primary;
        public Button SecondaryButton => secondary;

        void Awake()
        {
            primary.onClick.AddListener(() => Close(onPrimary));
            secondary.onClick.AddListener(() => Close(onSecondary));
        }

        /// <param name="secondaryText">Null hides the secondary button.</param>
        /// <param name="category">Optional icon tile (null hides it).</param>
        /// <param name="tone">Optional status colour family for the icon tile (cautionary notices).</param>
        public void Show(string titleText, string bodyText, string primaryText, Action primaryAction,
            string secondaryText = null, Action secondaryAction = null, Category? category = null, Sprite iconSprite = null,
            StatusLevel? tone = null)
        {
            title.text = titleText;
            body.text = bodyText;
            primaryLabel.text = primaryText;
            onPrimary = primaryAction;
            onSecondary = secondaryAction;
            secondary.gameObject.SetActive(secondaryText != null);
            if (secondaryText != null) secondaryLabel.text = secondaryText;
            if (icon != null)
            {
                icon.gameObject.SetActive(category.HasValue);
                if (category.HasValue)
                {
                    icon.Category = category.Value;
                    icon.SetStatusTone(tone);
                    if (iconSprite != null) icon.SetIcon(iconSprite);
                }
            }
            dialog.Show();
        }

        void Close(Action action)
        {
            dialog.Hide();
            onPrimary = onSecondary = null;
            action?.Invoke();
        }
    }
}
