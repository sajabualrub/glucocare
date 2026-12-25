using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.Motion
{
    /// <summary>
    /// Entrance for clinical values: the final, exact text fades and rises into place. Unlike a
    /// count-up, no intermediate (wrong) number is ever displayed.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("GlucoCare/Motion/Fade Rise Text")]
    public sealed class FadeRiseText : MonoBehaviour
    {
        [SerializeField] float rise = 24f; // canvas units (8 dp)

        TMP_Text text;
        Action<float> apply;
        Vector2 basePosition;
        int handle = -1;

        void Awake()
        {
            text = GetComponent<TMP_Text>();
            apply = p =>
            {
                text.alpha = p;
                if (p >= 1f)
                {
                    // Hand the position back to the layout group.
                    if (transform.parent is RectTransform parent) LayoutRebuilder.MarkLayoutForRebuild(parent);
                    return;
                }
                text.rectTransform.anchoredPosition = basePosition - new Vector2(0f, rise * (1f - p));
            };
        }

        void OnDisable()
        {
            Tweener.Stop(handle);
            if (text != null) text.alpha = 1f;
        }

        /// <summary>Sets the final text and plays the entrance (instant when motion is reduced).</summary>
        public void Show(string finalText, bool animate)
        {
            if (text == null) Awake();
            Tweener.Stop(handle);
            text.text = finalText;
            if (!animate || !Tweener.Animating)
            {
                text.alpha = 1f;
                return;
            }
            Canvas.ForceUpdateCanvases();
            basePosition = text.rectTransform.anchoredPosition;
            handle = Tweener.Play(apply, MotionTokens.Standard, MotionTokens.Fast);
        }
    }
}
