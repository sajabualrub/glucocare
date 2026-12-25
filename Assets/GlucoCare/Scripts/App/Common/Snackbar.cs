using System;
using System.Collections;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Common
{
    /// <summary>
    /// Short confirmation above the bottom navigation ("Reading deleted · Undo"). Fades in and out
    /// (instant with reduce motion) and never blocks the rest of the screen.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Snackbar : MonoBehaviour
    {
        [SerializeField] TMP_Text message;
        [SerializeField] Button action;
        [SerializeField] TMP_Text actionLabel;
        [SerializeField] float seconds = 6f;

        CanvasGroup group;
        TweenFloat fade;
        Coroutine timer;
        Action onAction;

        public bool IsVisible => group != null && group.alpha > 0.5f;
        public Button ActionButton => action;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            fade = new TweenFloat(v => group.alpha = v);
            action.onClick.AddListener(OnAction);
            SetVisible(false, instant: true);
        }

        public void Show(string text, string actionText = null, Action callback = null)
        {
            message.text = text;
            onAction = callback;
            action.gameObject.SetActive(actionText != null);
            if (actionText != null) actionLabel.text = actionText;
            transform.SetAsLastSibling();
            SetVisible(true, instant: false);
            if (timer != null) StopCoroutine(timer);
            timer = StartCoroutine(AutoHide());
        }

        public void Hide() => SetVisible(false, instant: false);

        void OnAction()
        {
            var callback = onAction;
            onAction = null;
            Hide();
            callback?.Invoke();
        }

        IEnumerator AutoHide()
        {
            yield return new WaitForSecondsRealtime(seconds);
            onAction = null;
            Hide();
        }

        void SetVisible(bool visible, bool instant)
        {
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (instant) group.alpha = visible ? 1f : 0f;
            else fade.To(group.alpha, visible ? 1f : 0f, MotionTokens.Fast);
        }
    }
}
