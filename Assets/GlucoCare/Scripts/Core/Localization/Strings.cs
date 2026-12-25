using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GlucoCare.Core.Localization
{
    /// <summary>
    /// Single lookup point for every user-facing string. Components never hardcode copy; they ask
    /// for a key. Missing keys fall back to English and are reported once.
    /// </summary>
    public static class Strings
    {
        static IReadOnlyDictionary<string, string> table = StringTableEn.Entries;
        static LanguageInfo language = Languages.English;
        static readonly HashSet<string> reportedMissing = new HashSet<string>();

        /// <summary>Raised after the active language changes; UI re-renders text and layout direction.</summary>
        public static event Action LanguageChanged;

        public static string Language { get; private set; } = StringTableEn.Code;

        /// <summary>Layout direction of the active language. Read by mirroring-aware components.</summary>
        public static bool IsRightToLeft { get; private set; }

        /// <summary>True when the active language is written in Arabic script (font + shaping).</summary>
        public static bool IsArabicScript { get; private set; }

        /// <summary>Culture used for dates and times in the active language.</summary>
        public static CultureInfo Culture { get; private set; } = Languages.English.Culture;

        /// <summary>
        /// Digit shapes for Arabic UI. Default false = Western digits (0–9), which match glucose meters
        /// and are unambiguous for medical values. True switches all digits to Arabic-Indic (٠–٩).
        /// This is the single setting for it; the text shaper applies it at render time.
        /// </summary>
        public static bool UseArabicIndicDigits { get; private set; }

        public static void SetLanguage(LanguageInfo info)
        {
            language = info ?? throw new ArgumentNullException(nameof(info));
            table = info.Table;
            Language = info.Code;
            IsRightToLeft = info.RightToLeft;
            IsArabicScript = info.ArabicScript;
            Culture = info.Culture;
            LanguageChanged?.Invoke();
        }

        public static void SetLanguage(string code) => SetLanguage(Languages.Find(code));

        /// <summary>Test hook: arbitrary table (e.g. a pseudo-locale) with a given direction.</summary>
        public static void SetLanguage(string code, IReadOnlyDictionary<string, string> entries, bool rightToLeft)
        {
            SetLanguage(new LanguageInfo(code, entries, rightToLeft, false, Languages.English.Culture, Languages.English.Plural));
        }

        public static void ResetToEnglish() => SetLanguage(Languages.English);

        public static void SetArabicIndicDigits(bool value)
        {
            if (value == UseArabicIndicDigits) return;
            UseArabicIndicDigits = value;
            LanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (table.TryGetValue(key, out var value)) return value;
            if (StringTableEn.Entries.TryGetValue(key, out value))
            {
                ReportMissing(key, Language);
                return value;
            }
            ReportMissing(key, "en");
            return key;
        }

        public static string Format(string key, params object[] args) => string.Format(Culture, Get(key), args);

        /// <summary>
        /// Plural-aware lookup: tries "{baseKey}.{category}" (zero/one/two/few/many/other) for the active
        /// language, then "{baseKey}.other". The count is passed as {0}.
        /// </summary>
        public static string Plural(string baseKey, long count)
        {
            string category = language.Plural(count).ToString().ToLowerInvariant();
            string key = baseKey + "." + category;
            string pattern = table.TryGetValue(key, out var v) ? v : Get(baseKey + ".other");
            return string.Format(Culture, pattern, count);
        }

        static void ReportMissing(string key, string lang)
        {
            if (reportedMissing.Add(lang + ":" + key))
                Debug.LogWarning($"[Strings] Missing key '{key}' for language '{lang}'.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LanguageChanged = null;
            language = Languages.English;
            table = StringTableEn.Entries;
            Language = StringTableEn.Code;
            IsRightToLeft = false;
            IsArabicScript = false;
            Culture = Languages.English.Culture;
            UseArabicIndicDigits = false;
            reportedMissing.Clear();
        }
    }
}
