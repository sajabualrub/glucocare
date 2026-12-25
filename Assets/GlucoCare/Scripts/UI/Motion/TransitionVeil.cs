using System;
using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.Motion
{
    /// <summary>
    /// Softens theme and language switches: after the switch, a full-screen layer in the new
    /// background colour fades out over the freshly re-rendered UI (a cross-fade without capturing
    /// the old frame). Never blocks input.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("GlucoCare/Motion/Transition Veil")]
    public sealed class TransitionVeil : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float startOpacity = 0.85f;

        Image image;
        Action<float> apply;
        Color color;
        int handle = -1;

        void Awake()
        {
            image = GetComponent<Image>();
            image.raycastTarget = false;
            apply = p =>
            {
                color.a = startOpacity * (1f - p);
                image.color = color;
                image.enabled = color.a > 0.001f;
            };
            image.enabled = false;
        }

        void OnEnable()
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            Strings.LanguageChanged += OnLanguageChanged;
        }

        void OnDisable()
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            Strings.LanguageChanged -= OnLanguageChanged;
            Tweener.Stop(handle);
            image.enabled = false;
        }

        void OnThemeChanged(ThemeTokens tokens) => Play(tokens);
        void OnLanguageChanged() => Play(ThemeManager.Current);

        void Play(ThemeTokens tokens)
        {
            if (!Tweener.Animating || tokens == null || Time.frameCount < 3) return; // not on startup
            Tweener.Stop(handle);
            color = tokens.Get(ColorToken.Background);
            transform.SetAsLastSibling();
            handle = Tweener.Play(apply, MotionTokens.Standard);
        }
    }
}
