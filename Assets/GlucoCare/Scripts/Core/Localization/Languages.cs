using System;
using System.Collections.Generic;
using System.Globalization;

namespace GlucoCare.Core.Localization
{
    public enum PluralCategory
    {
        Zero,
        One,
        Two,
        Few,
        Many,
        Other
    }

    /// <summary>Everything the UI needs to know about one supported language.</summary>
    public sealed class LanguageInfo
    {
        public string Code { get; }
        public IReadOnlyDictionary<string, string> Table { get; }
        public bool RightToLeft { get; }
        public bool ArabicScript { get; }
        public CultureInfo Culture { get; }
        readonly Func<long, PluralCategory> plural;

        public LanguageInfo(string code, IReadOnlyDictionary<string, string> table, bool rightToLeft, bool arabicScript,
            CultureInfo culture, Func<long, PluralCategory> pluralRule)
        {
            Code = code;
            Table = table;
            RightToLeft = rightToLeft;
            ArabicScript = arabicScript;
            Culture = culture;
            plural = pluralRule;
        }

        public PluralCategory Plural(long n) => plural(n);
    }

    /// <summary>Registry of supported languages.</summary>
    public static class Languages
    {
        public static readonly LanguageInfo English = new LanguageInfo(
            StringTableEn.Code, StringTableEn.Entries, false, false, CreateCulture("en-GB"),
            n => n == 1 ? PluralCategory.One : PluralCategory.Other);

        /// <summary>
        /// Arabic (Modern Standard). Culture ar-AE gives the Gregorian calendar with Arabic month names;
        /// "ar"/"ar-SA" default to the Umm al-Qura calendar, which this app does not use for health records.
        /// Number formatting is forced to invariant ('.' decimal); digit shapes are a separate setting
        /// (<see cref="Strings.UseArabicIndicDigits"/>).
        /// </summary>
        public static readonly LanguageInfo Arabic = new LanguageInfo(
            StringTableAr.Code, StringTableAr.Entries, true, true, CreateCulture("ar-AE"), ArabicPlural);

        public static IReadOnlyList<LanguageInfo> All { get; } = new[] { English, Arabic };

        public static LanguageInfo Find(string code)
        {
            foreach (var language in All)
                if (string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase)) return language;
            return English;
        }

        /// <summary>CLDR plural rules for Arabic.</summary>
        static PluralCategory ArabicPlural(long n)
        {
            if (n == 0) return PluralCategory.Zero;
            if (n == 1) return PluralCategory.One;
            if (n == 2) return PluralCategory.Two;
            long mod100 = n % 100;
            if (mod100 >= 3 && mod100 <= 10) return PluralCategory.Few;
            if (mod100 >= 11 && mod100 <= 99) return PluralCategory.Many;
            return PluralCategory.Other;
        }

        static CultureInfo CreateCulture(string name)
        {
            CultureInfo culture;
            try { culture = (CultureInfo)new CultureInfo(name).Clone(); }
            catch (CultureNotFoundException) { culture = (CultureInfo)CultureInfo.InvariantCulture.Clone(); }
            culture.NumberFormat = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
            if (!(culture.Calendar is GregorianCalendar)) culture.DateTimeFormat.Calendar = new GregorianCalendar();
            return culture;
        }
    }
}
