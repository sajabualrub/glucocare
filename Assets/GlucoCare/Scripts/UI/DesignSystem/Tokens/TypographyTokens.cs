using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    public enum TextStyle
    {
        DisplayMetric = 0,
        H1 = 1,
        H2 = 2,
        H3 = 3,
        BodyLarge = 4,
        Body = 5,
        Label = 6,
        LabelStrong = 7,
        Caption = 8,
        LabelSmall = 9,
        LabelSmallStrong = 10
    }

    [Serializable]
    public struct TextStyleSpec
    {
        public TextStyle style;
        [Tooltip("Inter weight used for Latin script.")]
        public TMP_FontAsset latinFont;
        [Tooltip("IBM Plex Sans Arabic weight. Needs shaping/RTL support before use (localization phase).")]
        public TMP_FontAsset arabicFont;
        [Tooltip("Font size in sp (1 sp = DesignTokens.PxPerDp canvas units).")]
        public float sizeSp;
        [Tooltip("Target line height in sp, for documentation and layout (TMP derives line height from the font).")]
        public float lineHeightSp;
        [Tooltip("TMP character spacing (em / 100). Latin only; Arabic always uses 0 so letters stay joined.")]
        public float characterSpacing;
        [Tooltip("Arabic size in sp. Arabic letterforms read smaller than Latin at the same size, so this is usually 1 sp larger.")]
        public float arabicSizeSp;
        [Tooltip("Extra TMP line spacing (em / 100) for Arabic, leaving room for ascenders, dots and descenders.")]
        public float arabicLineSpacing;
        public string usage;
    }

    /// <summary>Type scale shared by both themes.</summary>
    [CreateAssetMenu(menuName = "GlucoCare/Design System/Typography Tokens", fileName = "TypographyTokens")]
    public sealed class TypographyTokens : ScriptableObject
    {
        [SerializeField] List<TextStyleSpec> styles = new List<TextStyleSpec>();

        public IReadOnlyList<TextStyleSpec> Styles => styles;

        public bool TryGet(TextStyle style, out TextStyleSpec spec)
        {
            foreach (var s in styles)
            {
                if (s.style != style) continue;
                spec = s;
                return true;
            }
            spec = default;
            return false;
        }

#if UNITY_EDITOR
        public void EditorSetStyles(List<TextStyleSpec> value) => styles = value;
#endif
    }
}
