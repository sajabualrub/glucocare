using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlucoCare.UI.Motion
{
    /// <summary>Tactile press feedback: scales to 0.97 while pressed, eases back on release.</summary>
    [AddComponentMenu("GlucoCare/Motion/Press Scale")]
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] float pressedScale = 0.97f;

        Selectable selectable;
        Action<float> apply;
        float from, to;
        int handle = -1;
        bool pressed;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            apply = p => transform.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, p);
        }

        void OnDisable()
        {
            Tweener.Stop(handle);
            transform.localScale = Vector3.one;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable()) return;
            pressed = true;
            Animate(pressedScale, MotionTokens.Press);
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        void Release()
        {
            if (!pressed) return;
            pressed = false;
            Animate(1f, MotionTokens.Fast);
        }

        void Animate(float target, float duration)
        {
            Tweener.Stop(handle);
            from = transform.localScale.x;
            to = target;
            handle = Tweener.Play(apply, duration);
        }
    }
}
