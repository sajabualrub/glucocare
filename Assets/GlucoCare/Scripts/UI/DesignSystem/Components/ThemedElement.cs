using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Base for anything that reads colour tokens. Applies the current theme on enable
    /// and again whenever <see cref="ThemeManager.ThemeChanged"/> fires.
    /// </summary>
    [ExecuteAlways]
    public abstract class ThemedElement : MonoBehaviour
    {
        [Tooltip("Always use the Light theme's tokens, e.g. for a light chip that sits on the dark-green hero card in both themes.")]
        [SerializeField] bool lightThemeOnly;

        public bool LightThemeOnly
        {
            get => lightThemeOnly;
            set { lightThemeOnly = value; Refresh(); }
        }

        protected virtual void OnEnable()
        {
            ThemeManager.ThemeChanged += HandleThemeChanged;
            // Elements that render copy (status labels, On/Off) re-apply when the language changes.
            GlucoCare.Core.Localization.Strings.LanguageChanged += Refresh;
            Refresh();
        }

        protected virtual void OnDisable()
        {
            ThemeManager.ThemeChanged -= HandleThemeChanged;
            GlucoCare.Core.Localization.Strings.LanguageChanged -= Refresh;
        }

        public void Refresh()
        {
            var tokens = Resolve(ThemeManager.Current);
            if (tokens != null) Apply(tokens);
        }

        protected abstract void Apply(ThemeTokens tokens);

        void HandleThemeChanged(ThemeTokens tokens)
        {
            tokens = Resolve(tokens);
            if (tokens != null) Apply(tokens);
        }

        ThemeTokens Resolve(ThemeTokens current)
        {
            if (!lightThemeOnly) return current;
            var settings = DesignSystemSettings.Instance;
            return settings != null && settings.Light != null ? settings.Light : current;
        }

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            // TMP and Graphic setters are not allowed inside OnValidate; defer one tick.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && isActiveAndEnabled) Refresh();
            };
        }
#endif
    }
}
