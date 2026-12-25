using System;
using GlucoCare.Core.Settings;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Owns the active theme and raises <see cref="ThemeChanged"/> when it switches.
    /// Themed components subscribe to the event; nothing polls.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class ThemeManager : MonoBehaviour
    {
        public static event Action<ThemeTokens> ThemeChanged;

        [SerializeField] ThemeMode defaultMode = ThemeMode.Light;
        [Tooltip("Remember the user's choice between sessions (cosmetic preference only).")]
        [SerializeField] bool persistPreference = true;

        static ThemeManager s_instance;
        ThemeMode mode;

        public static ThemeManager Instance => s_instance;

        /// <summary>Active mode; Light when no manager is running (e.g. edit mode).</summary>
        public static ThemeMode CurrentMode => s_instance != null ? s_instance.mode : ThemeMode.Light;

        /// <summary>Active tokens; falls back to the Light theme when no manager is running.</summary>
        public static ThemeTokens Current
        {
            get
            {
                var settings = DesignSystemSettings.Instance;
                if (settings == null) return null;
                return CurrentMode == ThemeMode.Dark ? settings.Dark : settings.Light;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ThemeChanged = null;
            s_instance = null;
        }

        void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Debug.LogWarning("[ThemeManager] Duplicate instance destroyed.", this);
                Destroy(this);
                return;
            }

            s_instance = this;
            mode = persistPreference ? ThemePreference.Load(defaultMode) : defaultMode;
        }

        void Start()
        {
            // Components enabled before Awake applied the fallback theme; bring them in line.
            ThemeChanged?.Invoke(Current);
        }

        void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
        }

        public void SetMode(ThemeMode value)
        {
            if (value == mode) return;
            mode = value;
            if (persistPreference) ThemePreference.Save(mode);
            ThemeChanged?.Invoke(Current);
        }

        public void SetDark(bool dark) => SetMode(dark ? ThemeMode.Dark : ThemeMode.Light);

        public void Toggle() => SetMode(mode == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
    }
}
