using GlucoCare.Core.Localization;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Applies a type-scale style and a colour token to a TextMeshPro text, plus script/direction:
    /// - Arabic UI: IBM Plex Sans Arabic at the Arabic size/line-height for the style.
    /// - Every string goes through the Arabic shaper (so Arabic words also render in the English UI).
    /// - In RTL languages, Left/Right alignment is mirrored and texts that contain Arabic switch TMP to
    ///   right-to-left mode; pure Latin/number texts stay left-to-right so they wrap naturally.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("GlucoCare/Design System/Themed Text")]
    public sealed class ThemedText : ThemedElement
    {
        [SerializeField] TextStyle style = TextStyle.Body;
        [SerializeField] ColorToken color = ColorToken.TextPrimary;
        [Tooltip("Mirror Left/Right alignment in right-to-left languages. Off for texts whose alignment is set by code (e.g. chart time labels).")]
        [SerializeField] bool mirrorAlignment = true;

        TMP_Text text;
        HorizontalAlignmentOptions ltrAlignment;
        bool alignmentCaptured;
        string lastText;

        public TextStyle Style
        {
            get => style;
            set { style = value; Refresh(); }
        }

        public ColorToken Color
        {
            get => color;
            set { color = value; Refresh(); }
        }

        protected override void Apply(ThemeTokens tokens)
        {
            if (text == null) text = GetComponent<TMP_Text>();
            if (!(text.textPreprocessor is ArabicTextPreprocessor)) text.textPreprocessor = new ArabicTextPreprocessor(text);

            bool arabic = Strings.IsArabicScript;
            var typography = DesignSystemSettings.Instance != null ? DesignSystemSettings.Instance.Typography : null;
            if (typography != null && typography.TryGet(style, out var spec))
            {
                var font = arabic && spec.arabicFont != null ? spec.arabicFont : spec.latinFont;
                if (font != null && text.font != font) text.font = font;
                text.fontSize = DesignTokens.Dp(arabic && spec.arabicSizeSp > 0 ? spec.arabicSizeSp : spec.sizeSp);
                text.characterSpacing = arabic ? 0f : spec.characterSpacing; // tracking breaks Arabic joins
                text.lineSpacing = arabic ? spec.arabicLineSpacing : 0f;
            }

            if (!alignmentCaptured)
            {
                ltrAlignment = text.horizontalAlignment;
                alignmentCaptured = true;
            }
            if (mirrorAlignment) text.horizontalAlignment = Strings.IsRightToLeft ? Mirror(ltrAlignment) : ltrAlignment;

            UpdateDirection(forceReparse: true);
            text.color = tokens.Get(color);
        }

        void LateUpdate()
        {
            // Strings set by controllers change at runtime; pick the direction for the new content
            // before the canvas rebuild parses it.
            if (text != null && !ReferenceEquals(text.text, lastText)) UpdateDirection(forceReparse: false);
        }

        void UpdateDirection(bool forceReparse)
        {
            lastText = text.text;
            bool hasArabic = ArabicShaper.ContainsRtl(lastText);
            bool rtl = Strings.IsRightToLeft && hasArabic;
            bool changed = text.isRightToLeftText != rtl;
            text.isRightToLeftText = rtl;

            // TMP applies the font's pair kerning in left-to-right terms; for pre-shaped Arabic that
            // pushes glyphs into each other (e.g. after ra). Arabic joins need no kerning.
            bool wantKerning = !hasArabic;
            bool hasKerning = text.fontFeatures != null && text.fontFeatures.Contains(OTL_FeatureTag.kern);
            if (wantKerning != hasKerning)
            {
                var features = new System.Collections.Generic.List<OTL_FeatureTag>(text.fontFeatures ?? new System.Collections.Generic.List<OTL_FeatureTag>());
                if (wantKerning) features.Add(OTL_FeatureTag.kern);
                else features.Remove(OTL_FeatureTag.kern);
                text.fontFeatures = features;
            }
            if ((changed || (forceReparse && Application.isPlaying)) && !string.IsNullOrEmpty(lastText))
            {
                // Re-run the preprocessor (direction, font or digit setting changed).
                var current = lastText;
                text.text = string.Empty;
                text.text = current;
                lastText = text.text;
            }
        }

        static HorizontalAlignmentOptions Mirror(HorizontalAlignmentOptions a)
        {
            switch (a)
            {
                case HorizontalAlignmentOptions.Left: return HorizontalAlignmentOptions.Right;
                case HorizontalAlignmentOptions.Right: return HorizontalAlignmentOptions.Left;
                default: return a;
            }
        }
    }
}
