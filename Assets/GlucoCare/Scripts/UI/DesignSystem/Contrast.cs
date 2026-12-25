using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>WCAG 2.x relative luminance and contrast ratio.</summary>
    public static class Contrast
    {
        public const float AANormalText = 4.5f;
        public const float AALargeText = 3f;
        public const float AANonText = 3f;

        public static float Ratio(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            if (la < lb) (la, lb) = (lb, la);
            return (la + 0.05f) / (lb + 0.05f);
        }

        /// <summary>Composites a translucent foreground over an opaque background first.</summary>
        public static float RatioOver(Color foreground, Color background)
        {
            var composite = Color.Lerp(background, foreground, foreground.a);
            composite.a = 1f;
            return Ratio(composite, background);
        }

        public static float Luminance(Color c)
        {
            return 0.2126f * Channel(c.r) + 0.7152f * Channel(c.g) + 0.0722f * Channel(c.b);
        }

        static float Channel(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
    }
}
