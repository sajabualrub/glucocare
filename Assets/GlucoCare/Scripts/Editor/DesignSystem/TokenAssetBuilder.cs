using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GlucoCare.Core.Settings;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>Source of truth for the Minimal Scandinavian palette and type scale.</summary>
    static class TokenAssetBuilder
    {
        // Light ("Warm Scandinavian"): warm off-white canvas, deeper sage/forest accent, soft category tints.
        static readonly Dictionary<ColorToken, string> LightPalette = new Dictionary<ColorToken, string>
        {
            { ColorToken.Background, "#F6F5F1" },
            { ColorToken.Surface, "#FFFFFF" },
            { ColorToken.SurfaceElevated, "#FFFFFF" },
            { ColorToken.SurfaceSunken, "#EFEDE7" },
            { ColorToken.Border, "#E4E2DB" },
            { ColorToken.BorderStrong, "#7D837F" },
            { ColorToken.Divider, "#EAE8E1" },
            { ColorToken.Scrim, "#1D201E73" },
            { ColorToken.Shadow, "#1D201E14" },
            { ColorToken.ShadowStrong, "#1D201E24" },

            { ColorToken.TextPrimary, "#1D201E" },
            { ColorToken.TextSecondary, "#4A504C" },
            { ColorToken.TextTertiary, "#646A66" },
            { ColorToken.TextDisabled, "#8C918D" },
            { ColorToken.TextOnAccent, "#FFFFFF" },

            { ColorToken.Accent, "#3F6B57" },
            { ColorToken.AccentPressed, "#335849" },
            { ColorToken.AccentSubtle, "#E2ECE5" },
            { ColorToken.AccentText, "#3A6450" },
            { ColorToken.FillDisabled, "#E3E4E0" },

            { ColorToken.StatusLow, "#A3352C" },
            { ColorToken.StatusLowSubtle, "#F8E6E3" },
            { ColorToken.StatusInRange, "#2F6A4B" },
            { ColorToken.StatusInRangeSubtle, "#E3F0E8" },
            { ColorToken.StatusHigh, "#8A5A0B" },
            { ColorToken.StatusHighSubtle, "#F7EDDA" },
            { ColorToken.StatusCritical, "#8E1B33" },
            { ColorToken.TextOnCritical, "#FFFFFF" },

            { ColorToken.Hero, "#335C4A" },
            { ColorToken.TextOnHero, "#FFFFFF" },
            { ColorToken.TextOnHeroMuted, "#D5E4DB" },
            { ColorToken.HeroLine, "#BFDCCB" },

            { ColorToken.CategoryGlucose, "#2E6A4D" },
            { ColorToken.CategoryGlucoseTint, "#E0EEE5" },
            { ColorToken.CategoryMedication, "#7A5F12" },
            { ColorToken.CategoryMedicationTint, "#F5ECD3" },
            { ColorToken.CategoryNutrition, "#9A4A36" },
            { ColorToken.CategoryNutritionTint, "#F7E3DB" },
            { ColorToken.CategoryActivity, "#33638F" },
            { ColorToken.CategoryActivityTint, "#E0EAF4" },

            { ColorToken.ChartArea, "#3F6B5724" },
        };

        // Dark: optional, low-glare charcoal with desaturated green.
        static readonly Dictionary<ColorToken, string> DarkPalette = new Dictionary<ColorToken, string>
        {
            { ColorToken.Background, "#111312" },
            { ColorToken.Surface, "#191C1A" },
            { ColorToken.SurfaceElevated, "#222624" },
            { ColorToken.SurfaceSunken, "#0C0E0D" },
            { ColorToken.Border, "#2E3330" },
            { ColorToken.BorderStrong, "#878E89" },
            { ColorToken.Divider, "#2A2E2B" },
            { ColorToken.Scrim, "#000000A6" },
            { ColorToken.Shadow, "#00000059" },
            { ColorToken.ShadowStrong, "#00000080" },

            { ColorToken.TextPrimary, "#ECEEEB" },
            { ColorToken.TextSecondary, "#B9BFBB" },
            { ColorToken.TextTertiary, "#959C97" },
            { ColorToken.TextDisabled, "#6E7470" },
            { ColorToken.TextOnAccent, "#0F1F17" },

            { ColorToken.Accent, "#86BE9E" },
            { ColorToken.AccentPressed, "#9DCDB1" },
            { ColorToken.AccentSubtle, "#21352A" },
            { ColorToken.AccentText, "#93C7A9" },
            { ColorToken.FillDisabled, "#2C302D" },

            { ColorToken.StatusLow, "#F2A49B" },
            { ColorToken.StatusLowSubtle, "#3A2421" },
            { ColorToken.StatusInRange, "#93CDAA" },
            { ColorToken.StatusInRangeSubtle, "#1E3328" },
            { ColorToken.StatusHigh, "#E6BE72" },
            { ColorToken.StatusHighSubtle, "#372D19" },
            { ColorToken.StatusCritical, "#FFB2C0" },
            { ColorToken.TextOnCritical, "#4A0D1C" },

            { ColorToken.Hero, "#24473A" },
            { ColorToken.TextOnHero, "#F2F6F3" },
            { ColorToken.TextOnHeroMuted, "#C2D6CA" },
            { ColorToken.HeroLine, "#8FC4A5" },

            { ColorToken.CategoryGlucose, "#93CDAA" },
            { ColorToken.CategoryGlucoseTint, "#1C3127" },
            { ColorToken.CategoryMedication, "#E2C67A" },
            { ColorToken.CategoryMedicationTint, "#352D16" },
            { ColorToken.CategoryNutrition, "#F0A792" },
            { ColorToken.CategoryNutritionTint, "#3A251F" },
            { ColorToken.CategoryActivity, "#9CC2E6" },
            { ColorToken.CategoryActivityTint, "#1B2B3A" },

            { ColorToken.ChartArea, "#86BE9E2E" },
        };

        /// <summary>Foreground/background pairs that must meet WCAG AA, with the required ratio.</summary>
        public static readonly (ColorToken fg, ColorToken bg, float min, string use)[] ContrastPairs =
        {
            (ColorToken.TextPrimary, ColorToken.Background, Contrast.AANormalText, "Body text on page"),
            (ColorToken.TextPrimary, ColorToken.Surface, Contrast.AANormalText, "Body text on card"),
            (ColorToken.TextPrimary, ColorToken.SurfaceElevated, Contrast.AANormalText, "Text in dialog"),
            (ColorToken.TextPrimary, ColorToken.SurfaceSunken, Contrast.AANormalText, "Text on sunken fill"),
            (ColorToken.TextSecondary, ColorToken.Background, Contrast.AANormalText, "Secondary text on page"),
            (ColorToken.TextSecondary, ColorToken.Surface, Contrast.AANormalText, "Secondary text on card"),
            (ColorToken.TextSecondary, ColorToken.SurfaceElevated, Contrast.AANormalText, "Secondary text in dialog"),
            (ColorToken.TextTertiary, ColorToken.Background, Contrast.AANormalText, "Captions / placeholders on page"),
            (ColorToken.TextTertiary, ColorToken.Surface, Contrast.AANormalText, "Captions / placeholders on card"),
            (ColorToken.TextTertiary, ColorToken.SurfaceElevated, Contrast.AANormalText, "Captions in dialog"),
            (ColorToken.TextOnAccent, ColorToken.Accent, Contrast.AANormalText, "Primary button label"),
            (ColorToken.TextOnAccent, ColorToken.AccentPressed, Contrast.AANormalText, "Primary button label, pressed"),
            (ColorToken.AccentText, ColorToken.Background, Contrast.AANormalText, "Text button / link on page"),
            (ColorToken.AccentText, ColorToken.Surface, Contrast.AANormalText, "Text button / link on card"),
            (ColorToken.AccentText, ColorToken.AccentSubtle, Contrast.AANormalText, "Selected nav label on indicator"),
            (ColorToken.StatusLow, ColorToken.StatusLowSubtle, Contrast.AANormalText, "Low chip"),
            (ColorToken.StatusInRange, ColorToken.StatusInRangeSubtle, Contrast.AANormalText, "In-range chip"),
            (ColorToken.StatusHigh, ColorToken.StatusHighSubtle, Contrast.AANormalText, "High chip"),
            (ColorToken.TextOnCritical, ColorToken.StatusCritical, Contrast.AANormalText, "Critical chip"),
            (ColorToken.StatusLow, ColorToken.Surface, Contrast.AANormalText, "Low value text on card"),
            (ColorToken.StatusInRange, ColorToken.Surface, Contrast.AANormalText, "In-range value text on card"),
            (ColorToken.StatusHigh, ColorToken.Surface, Contrast.AANormalText, "High value text on card"),
            (ColorToken.BorderStrong, ColorToken.Surface, Contrast.AANonText, "Input / control boundary (non-text)"),
            (ColorToken.BorderStrong, ColorToken.Background, Contrast.AANonText, "Control boundary on page (non-text)"),
            (ColorToken.Accent, ColorToken.Surface, Contrast.AANonText, "Primary button / switch fill (non-text)"),
            (ColorToken.StatusCritical, ColorToken.Surface, Contrast.AANonText, "Critical chip fill (non-text)"),
            (ColorToken.TextOnHero, ColorToken.Hero, Contrast.AANormalText, "Hero card value and title"),
            (ColorToken.TextOnHeroMuted, ColorToken.Hero, Contrast.AANormalText, "Hero card unit and metadata"),
            (ColorToken.HeroLine, ColorToken.Hero, Contrast.AANonText, "Hero sparkline (non-text)"),
            (ColorToken.CategoryGlucose, ColorToken.CategoryGlucoseTint, Contrast.AANormalText, "Glucose icon tile"),
            (ColorToken.CategoryMedication, ColorToken.CategoryMedicationTint, Contrast.AANormalText, "Medication icon tile"),
            (ColorToken.CategoryNutrition, ColorToken.CategoryNutritionTint, Contrast.AANormalText, "Nutrition icon tile"),
            (ColorToken.CategoryActivity, ColorToken.CategoryActivityTint, Contrast.AANormalText, "Activity icon tile"),
            (ColorToken.CategoryGlucose, ColorToken.Surface, Contrast.AANormalText, "Glucose category text on card"),
            (ColorToken.CategoryMedication, ColorToken.Surface, Contrast.AANormalText, "Medication category text on card"),
            (ColorToken.CategoryNutrition, ColorToken.Surface, Contrast.AANormalText, "Nutrition category text on card"),
            (ColorToken.CategoryActivity, ColorToken.Surface, Contrast.AANormalText, "Activity category text on card"),
        };

        public static ThemeTokens BuildTheme(string assetName, ThemeMode mode)
        {
            DesignSystemPaths.Ensure(DesignSystemPaths.Themes);
            string path = $"{DesignSystemPaths.Themes}/{assetName}.asset";
            var tokens = AssetDatabase.LoadAssetAtPath<ThemeTokens>(path);
            if (tokens == null)
            {
                tokens = ScriptableObject.CreateInstance<ThemeTokens>();
                AssetDatabase.CreateAsset(tokens, path);
            }

            tokens.EditorSetMode(mode);
            var palette = mode == ThemeMode.Dark ? DarkPalette : LightPalette;
            foreach (var pair in palette)
                tokens.EditorSet(pair.Key, Hex(pair.Value));

            EditorUtility.SetDirty(tokens);
            return tokens;
        }

        public static TypographyTokens BuildTypography(TMP_FontAsset regular, TMP_FontAsset medium, TMP_FontAsset semiBold,
            TMP_FontAsset arRegular, TMP_FontAsset arMedium, TMP_FontAsset arSemiBold)
        {
            DesignSystemPaths.Ensure(DesignSystemPaths.Typography);
            string path = $"{DesignSystemPaths.Typography}/TypographyTokens.asset";
            var typography = AssetDatabase.LoadAssetAtPath<TypographyTokens>(path);
            if (typography == null)
            {
                typography = ScriptableObject.CreateInstance<TypographyTokens>();
                AssetDatabase.CreateAsset(typography, path);
            }

            // Arabic sizes are ~1 sp larger than Latin (Arabic x-height reads smaller) and get extra line
            // spacing for dots, hamza and descenders. The display metric is digits only, so it keeps its size.
            TextStyleSpec S(TextStyle style, TMP_FontAsset latin, TMP_FontAsset arabic, float size, float lineHeight, float tracking,
                float arabicSize, float arabicLineSpacing, string usage) =>
                new TextStyleSpec
                {
                    style = style, latinFont = latin, arabicFont = arabic, sizeSp = size, lineHeightSp = lineHeight,
                    characterSpacing = tracking, arabicSizeSp = arabicSize, arabicLineSpacing = arabicLineSpacing, usage = usage
                };

            typography.EditorSetStyles(new List<TextStyleSpec>
            {
                S(TextStyle.DisplayMetric, semiBold, arSemiBold, 44, 48, -1.5f, 44, 0, "Primary glucose reading"),
                S(TextStyle.H1, semiBold, arSemiBold, 30, 36, -0.5f, 31, 4, "Screen titles"),
                S(TextStyle.H2, semiBold, arSemiBold, 24, 30, -0.25f, 25, 4, "Section titles, app bar"),
                S(TextStyle.H3, medium, arMedium, 20, 26, 0f, 21, 6, "Card and dialog titles"),
                S(TextStyle.BodyLarge, regular, arRegular, 18, 26, 0f, 19, 8, "Lead paragraphs"),
                S(TextStyle.Body, regular, arRegular, 17, 24, 0f, 18, 8, "Default body text"),
                S(TextStyle.Label, medium, arMedium, 16, 20, 0f, 17, 4, "Buttons, chips, field labels"),
                S(TextStyle.LabelStrong, semiBold, arSemiBold, 16, 20, 0f, 17, 4, "Selected navigation, emphasis"),
                S(TextStyle.Caption, regular, arRegular, 14, 20, 0f, 15, 8, "Metadata, helper text (smallest size)"),
                S(TextStyle.LabelSmall, medium, arMedium, 14, 18, 0f, 15, 4, "Bottom navigation labels, compact metadata"),
                S(TextStyle.LabelSmallStrong, semiBold, arSemiBold, 14, 18, 0f, 15, 4, "Selected navigation label"),
            });

            EditorUtility.SetDirty(typography);
            return typography;
        }

        public static ShapeLibrary GetOrCreateShapeLibrary()
        {
            string path = $"{DesignSystemPaths.DesignSystem}/ShapeLibrary.asset";
            var library = AssetDatabase.LoadAssetAtPath<ShapeLibrary>(path);
            if (library != null) return library;
            library = ScriptableObject.CreateInstance<ShapeLibrary>();
            AssetDatabase.CreateAsset(library, path);
            return library;
        }

        public static DesignSystemSettings BuildSettings(ThemeTokens light, ThemeTokens dark, TypographyTokens typography, ShapeLibrary shapes)
        {
            DesignSystemPaths.Ensure(DesignSystemPaths.Resources);
            string path = $"{DesignSystemPaths.Resources}/{DesignSystemSettings.ResourceName}.asset";
            var settings = AssetDatabase.LoadAssetAtPath<DesignSystemSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DesignSystemSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.EditorAssign(light, dark, typography, shapes);
            EditorUtility.SetDirty(settings);
            return settings;
        }

        /// <summary>Writes the WCAG contrast table for both themes. Returns the number of failing pairs.</summary>
        public static int WriteContrastReport(ThemeTokens light, ThemeTokens dark)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# GlucoCare contrast report (WCAG 2.x)");
            sb.AppendLine();
            sb.AppendLine("Generated by `GlucoCare > Design System > Write Contrast Report`. Text pairs need 4.5:1 (AA, normal text); non-text UI boundaries need 3:1.");
            sb.AppendLine("`Border` and `Divider` are decorative hairlines and are intentionally excluded; interactive boundaries use `BorderStrong`.");
            sb.AppendLine();
            sb.AppendLine("| Foreground | Background | Use | Min | Light | Dark |");
            sb.AppendLine("|---|---|---|---|---|---|");

            int failures = 0;
            foreach (var (fg, bg, min, use) in ContrastPairs)
            {
                float l = Contrast.Ratio(light.Get(fg), light.Get(bg));
                float d = Contrast.Ratio(dark.Get(fg), dark.Get(bg));
                if (l < min) failures++;
                if (d < min) failures++;
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "| {0} | {1} | {2} | {3:0.0} | {4:0.00} {5} | {6:0.00} {7} |",
                    fg, bg, use, min, l, l >= min ? "Pass" : "**FAIL**", d, d >= min ? "Pass" : "**FAIL**"));
            }

            sb.AppendLine();
            sb.AppendLine(failures == 0 ? "All pairs pass." : $"{failures} failing pair(s).");
            File.WriteAllText(Path.GetFullPath(DesignSystemPaths.ContrastReport), sb.ToString());
            AssetDatabase.ImportAsset(DesignSystemPaths.ContrastReport);
            return failures;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
