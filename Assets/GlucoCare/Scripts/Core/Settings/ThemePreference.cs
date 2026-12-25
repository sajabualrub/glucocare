using UnityEngine;

namespace GlucoCare.Core.Settings
{
    /// <summary>
    /// Persists the user's colour-scheme choice. This is a cosmetic UI preference only;
    /// health data must never be stored in PlayerPrefs.
    /// </summary>
    public static class ThemePreference
    {
        const string Key = "glucocare.ui.theme_mode";

        public static ThemeMode Load(ThemeMode fallback = ThemeMode.Light)
        {
            return PlayerPrefs.HasKey(Key) ? (ThemeMode)PlayerPrefs.GetInt(Key) : fallback;
        }

        public static void Save(ThemeMode mode)
        {
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
        }
    }
}
