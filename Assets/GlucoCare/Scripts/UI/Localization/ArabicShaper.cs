using System;
using System.Collections.Generic;
using System.Text;

namespace GlucoCare.UI.Localization
{
    /// <summary>
    /// Arabic contextual shaping + a simplified Unicode Bidirectional Algorithm (UAX #9) for
    /// TextMeshPro, which renders codepoints one-to-one and has no OpenType shaping.
    ///
    /// 1. Shaping: Arabic letters are replaced by their Presentation Forms-B glyph (isolated / final /
    ///    initial / medial) from their joining neighbours; lam + alef becomes the mandatory ligature.
    ///    Requires a font that contains U+FE70–U+FEFF (IBM Plex Sans Arabic does).
    /// 2. Bidi: one paragraph per line, no explicit embeddings. Rules W1–W7, N1–N2, I1–I2, L2, L4.
    ///    Spaces inside embedded runs become no-break spaces so short opposite-direction runs
    ///    ("115 mg/dL", "GlucoCare") are never split across lines.
    /// 3. Output is visual order. For an RTL paragraph it is reversed, because TMP's right-to-left
    ///    mode places characters from the right in string order (which keeps wrapping in reading order).
    ///
    /// Not supported (not needed by the app's copy): explicit bidi controls, harakat positioning
    /// (the Arabic copy is unvocalised), Persian/Urdu letters outside the basic Arabic block.
    /// </summary>
    public static class ArabicShaper
    {
        enum Join : byte { None, Right, Dual, Causing }

        // Presentation Forms-B base (isolated form) and joining type per letter U+0621..U+064A.
        static readonly Dictionary<char, (char iso, Join join)> Letters = new Dictionary<char, (char, Join)>
        {
            { 'ء', ('ﺀ', Join.None) },
            { 'آ', ('ﺁ', Join.Right) }, { 'أ', ('ﺃ', Join.Right) }, { 'ؤ', ('ﺅ', Join.Right) },
            { 'إ', ('ﺇ', Join.Right) }, { 'ئ', ('ﺉ', Join.Dual) }, { 'ا', ('ﺍ', Join.Right) },
            { 'ب', ('ﺏ', Join.Dual) }, { 'ة', ('ﺓ', Join.Right) }, { 'ت', ('ﺕ', Join.Dual) },
            { 'ث', ('ﺙ', Join.Dual) }, { 'ج', ('ﺝ', Join.Dual) }, { 'ح', ('ﺡ', Join.Dual) },
            { 'خ', ('ﺥ', Join.Dual) }, { 'د', ('ﺩ', Join.Right) }, { 'ذ', ('ﺫ', Join.Right) },
            { 'ر', ('ﺭ', Join.Right) }, { 'ز', ('ﺯ', Join.Right) }, { 'س', ('ﺱ', Join.Dual) },
            { 'ش', ('ﺵ', Join.Dual) }, { 'ص', ('ﺹ', Join.Dual) }, { 'ض', ('ﺽ', Join.Dual) },
            { 'ط', ('ﻁ', Join.Dual) }, { 'ظ', ('ﻅ', Join.Dual) }, { 'ع', ('ﻉ', Join.Dual) },
            { 'غ', ('ﻍ', Join.Dual) }, { 'ف', ('ﻑ', Join.Dual) }, { 'ق', ('ﻕ', Join.Dual) },
            { 'ك', ('ﻙ', Join.Dual) }, { 'ل', ('ﻝ', Join.Dual) }, { 'م', ('ﻡ', Join.Dual) },
            { 'ن', ('ﻥ', Join.Dual) }, { 'ه', ('ﻩ', Join.Dual) }, { 'و', ('ﻭ', Join.Right) },
            { 'ى', ('ﻯ', Join.Right) }, { 'ي', ('ﻱ', Join.Dual) },
        };

        // Lam + alef variant -> isolated ligature (final = +1).
        static readonly Dictionary<char, char> LamAlef = new Dictionary<char, char>
        {
            { 'آ', 'ﻵ' }, { 'أ', 'ﻷ' }, { 'إ', 'ﻹ' }, { 'ا', 'ﻻ' },
        };

        const char Lam = 'ل';
        const char Tatweel = 'ـ';
        const char NoBreakSpace = ' ';

        public static bool ContainsRtl(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
                if (IsRtlLetter(c)) return true;
            return false;
        }

        static bool IsRtlLetter(char c) =>
            (c >= '֐' && c <= 'ࣿ' && !(c >= '٠' && c <= '٩') && !IsMark(c)) ||
            (c >= 'יִ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');

        static bool IsMark(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ' || (c >= '̀' && c <= 'ͯ');

        /// <summary>Converts Western digits to Arabic-Indic (and '.' between digits to the Arabic decimal separator).</summary>
        public static string ToArabicIndicDigits(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '0' && c <= '9') sb.Append((char)('٠' + (c - '0')));
                else if (c == '.' && i > 0 && i < text.Length - 1 && char.IsDigit(text[i - 1]) && char.IsDigit(text[i + 1])) sb.Append('٫');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Shapes and reorders <paramref name="text"/> for TMP in the given base direction.</summary>
        public static string Process(string text, bool rightToLeft)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!rightToLeft && !ContainsRtl(text)) return text;

            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = ProcessLine(Shape(lines[i]), rightToLeft);
            return string.Join("\n", lines);
        }

        // ---------------- Shaping ----------------

        public static string Shape(string text)
        {
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == Lam && i + 1 < text.Length && LamAlef.TryGetValue(text[i + 1], out char ligature))
                {
                    sb.Append(JoinsPrevious(text, i) ? (char)(ligature + 1) : ligature);
                    i++;
                    continue;
                }

                if (!Letters.TryGetValue(c, out var entry) || entry.join == Join.None)
                {
                    sb.Append(entry.join == Join.None && Letters.ContainsKey(c) ? entry.iso : c);
                    continue;
                }

                bool prev = JoinsPrevious(text, i);
                bool next = entry.join == Join.Dual && JoinsNext(text, i);
                int offset = entry.join == Join.Right
                    ? (prev ? 1 : 0)
                    : prev && next ? 3 : prev ? 1 : next ? 2 : 0;
                sb.Append((char)(entry.iso + offset));
            }
            return sb.ToString();
        }

        static Join JoinOf(char c)
        {
            if (c == Tatweel) return Join.Causing;
            return Letters.TryGetValue(c, out var e) ? e.join : Join.None;
        }

        /// <summary>The previous (non-mark) letter can connect forward to this one.</summary>
        static bool JoinsPrevious(string text, int i)
        {
            int j = i - 1;
            while (j >= 0 && IsMark(text[j])) j--;
            if (j < 0) return false;
            // A lam that formed a ligature with this alef is handled by the caller; alef never joins forward.
            var join = JoinOf(text[j]);
            return join == Join.Dual || join == Join.Causing;
        }

        /// <summary>The next (non-mark) letter can accept a connection from this one.</summary>
        static bool JoinsNext(string text, int i)
        {
            int k = i + 1;
            while (k < text.Length && IsMark(text[k])) k++;
            if (k >= text.Length) return false;
            var join = JoinOf(text[k]);
            return join == Join.Dual || join == Join.Right || join == Join.Causing;
        }

        // ---------------- Bidi ----------------

        enum Bidi : byte { L, R, AL, EN, AN, ES, ET, CS, NSM, WS, ON }

        static Bidi Classify(char c)
        {
            if (c >= '0' && c <= '9') return Bidi.EN;
            if ((c >= '٠' && c <= '٩') || c == '٫' || c == '٬') return Bidi.AN;
            if (c >= '۰' && c <= '۹') return Bidi.EN;
            if (IsMark(c)) return Bidi.NSM;
            if (c == '،') return Bidi.CS;
            if (c == '٪') return Bidi.ET;
            if (c >= '֐' && c <= '׿') return Bidi.R;
            if ((c >= '؀' && c <= 'ࣿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿')) return Bidi.AL;
            if (c >= 'יִ' && c <= 'ﭏ') return Bidi.R;
            switch (c)
            {
                case '+': case '-': return Bidi.ES;
                case '#': case '$': case '%': case '°': case '‰': case '£': case '€': return Bidi.ET;
                case ',': case '.': case ':': case '/': case NoBreakSpace: return Bidi.CS;
            }
            if (char.IsWhiteSpace(c)) return Bidi.WS;
            if (char.IsLetter(c)) return Bidi.L;
            return Bidi.ON;
        }

        static string ProcessLine(string line, bool rightToLeft)
        {
            int n = line.Length;
            if (n == 0) return line;
            int baseLevel = rightToLeft ? 1 : 0;
            var sos = rightToLeft ? Bidi.R : Bidi.L;
            var t = new Bidi[n];
            for (int i = 0; i < n; i++) t[i] = Classify(line[i]);

            // W1: NSM takes the type of the previous character.
            for (int i = 0; i < n; i++) if (t[i] == Bidi.NSM) t[i] = i == 0 ? sos : t[i - 1];
            // W2: EN after AL becomes AN.
            var lastStrong = sos;
            for (int i = 0; i < n; i++)
            {
                if (t[i] == Bidi.L || t[i] == Bidi.R || t[i] == Bidi.AL) lastStrong = t[i];
                else if (t[i] == Bidi.EN && lastStrong == Bidi.AL) t[i] = Bidi.AN;
            }
            // W3: AL -> R.
            for (int i = 0; i < n; i++) if (t[i] == Bidi.AL) t[i] = Bidi.R;
            // W4: single separators between numbers.
            for (int i = 1; i < n - 1; i++)
            {
                if (t[i] == Bidi.ES && t[i - 1] == Bidi.EN && t[i + 1] == Bidi.EN) t[i] = Bidi.EN;
                else if (t[i] == Bidi.CS && t[i - 1] == Bidi.EN && t[i + 1] == Bidi.EN) t[i] = Bidi.EN;
                else if (t[i] == Bidi.CS && t[i - 1] == Bidi.AN && t[i + 1] == Bidi.AN) t[i] = Bidi.AN;
            }
            // W5: ET adjacent to EN -> EN.
            for (int i = 0; i < n; i++)
            {
                if (t[i] != Bidi.ET) continue;
                int start = i, end = i;
                while (end + 1 < n && t[end + 1] == Bidi.ET) end++;
                bool adjacent = (start > 0 && t[start - 1] == Bidi.EN) || (end + 1 < n && t[end + 1] == Bidi.EN);
                if (adjacent) for (int k = start; k <= end; k++) t[k] = Bidi.EN;
                i = end;
            }
            // W6: remaining separators -> ON.
            for (int i = 0; i < n; i++) if (t[i] == Bidi.ES || t[i] == Bidi.ET || t[i] == Bidi.CS) t[i] = Bidi.ON;
            // W7: EN after L (or L sos) -> L.
            lastStrong = sos;
            for (int i = 0; i < n; i++)
            {
                if (t[i] == Bidi.L || t[i] == Bidi.R) lastStrong = t[i];
                else if (t[i] == Bidi.EN && lastStrong == Bidi.L) t[i] = Bidi.L;
            }
            // N1/N2: neutrals take the surrounding direction (numbers count as R), else the base direction.
            var embedding = rightToLeft ? Bidi.R : Bidi.L;
            for (int i = 0; i < n; i++)
            {
                if (t[i] != Bidi.WS && t[i] != Bidi.ON) continue;
                int end = i;
                while (end + 1 < n && (t[end + 1] == Bidi.WS || t[end + 1] == Bidi.ON)) end++;
                var before = i == 0 ? sos : Strong(t[i - 1]);
                var after = end + 1 >= n ? sos : Strong(t[end + 1]);
                var resolved = before == after ? before : embedding;
                for (int k = i; k <= end; k++) t[k] = resolved;
                i = end;
            }

            // I1/I2: levels.
            var levels = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (baseLevel == 0) levels[i] = t[i] == Bidi.R ? 1 : (t[i] == Bidi.AN || t[i] == Bidi.EN) ? 2 : 0;
                else levels[i] = t[i] == Bidi.R ? 1 : 2;
            }

            // Keep embedded runs together on one line.
            var chars = line.ToCharArray();
            for (int i = 0; i < n; i++)
                if (chars[i] == ' ' && levels[i] > baseLevel) chars[i] = NoBreakSpace;

            // L2: reverse runs from the highest level down to the lowest odd level.
            int max = 0, minOdd = int.MaxValue;
            foreach (int level in levels)
            {
                if (level > max) max = level;
                if ((level & 1) == 1 && level < minOdd) minOdd = level;
            }
            if (minOdd == int.MaxValue) minOdd = max + 1;
            for (int level = max; level >= minOdd; level--)
            {
                for (int i = 0; i < n; i++)
                {
                    if (levels[i] < level) continue;
                    int end = i;
                    while (end + 1 < n && levels[end + 1] >= level) end++;
                    Array.Reverse(chars, i, end - i + 1);
                    Array.Reverse(levels, i, end - i + 1);
                    i = end;
                }
            }

            // L4: mirror paired punctuation at odd (right-to-left) levels.
            for (int i = 0; i < n; i++)
                if ((levels[i] & 1) == 1) chars[i] = Mirror(chars[i]);

            if (rightToLeft) Array.Reverse(chars); // TMP RTL mode lays string order from the right
            return new string(chars);
        }

        static Bidi Strong(Bidi t) => t == Bidi.L ? Bidi.L : (t == Bidi.R || t == Bidi.EN || t == Bidi.AN) ? Bidi.R : t;

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }
    }
}
