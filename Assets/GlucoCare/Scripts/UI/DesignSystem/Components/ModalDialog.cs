using System;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Modal shell: scrim plus a centred panel. Content is supplied by the screen that
    /// opens it. Hidden by default; blocks input behind it while open.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [AddComponentMenu("GlucoCare/Design System/Modal Dialog")]
    public sealed class ModalDialog : MonoBehaviour
    {
        [Tooltip("Tapping the scrim closes the dialog. Keep off for confirmations that need an explicit choice.")]
        [SerializeField] bool closeOnScrimTap;

        CanvasGroup group;

        public event Action Opened;
        public event Action Closed;

        public bool IsOpen => Group.alpha > 0f;

        CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        void Awake() => SetVisible(false);

        public void Show()
        {
            transform.SetAsLastSibling();
            SetVisible(true);
            Opened?.Invoke();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            SetVisible(false);
            Closed?.Invoke();
        }

        public void OnScrimTapped()
        {
            if (closeOnScrimTap) Hide();
        }

        void SetVisible(bool visible)
        {
            Group.alpha = visible ? 1f : 0f;
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
        }
    }
}
