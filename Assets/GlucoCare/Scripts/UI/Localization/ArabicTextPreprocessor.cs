using GlucoCare.Core.Localization;
using TMPro;

namespace GlucoCare.UI.Localization
{
    /// <summary>
    /// TMP hook that runs every assigned string through <see cref="ArabicShaper"/>. The base direction
    /// is whatever right-to-left mode the owning text is in (set by ThemedText), so the source string
    /// (TMP_Text.text) always stays in logical order.
    /// </summary>
    public sealed class ArabicTextPreprocessor : ITextPreprocessor
    {
        readonly TMP_Text owner;

        public ArabicTextPreprocessor(TMP_Text owner) => this.owner = owner;

        public string PreprocessText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (Strings.IsArabicScript && Strings.UseArabicIndicDigits) text = ArabicShaper.ToArabicIndicDigits(text);
            return ArabicShaper.Process(text, owner != null && owner.isRightToLeftText);
        }
    }
}
