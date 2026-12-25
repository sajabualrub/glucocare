using UnityEngine;

namespace GlucoCare.Core.Localization
{
    /// <summary>Persists the chosen display language (a cosmetic setting; never health data).</summary>
    public static class LanguagePreference
    {
        const string Key = "glucocare.ui.language";

        public static string Load(string fallback = StringTableEn.Code) =>
            PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetString(Key) : fallback;

        public static void Save(string code)
        {
            PlayerPrefs.SetString(Key, code);
            PlayerPrefs.Save();
        }
    }
}
