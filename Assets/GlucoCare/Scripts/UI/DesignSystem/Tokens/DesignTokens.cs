namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Theme-independent layout tokens, expressed in dp. The canvas reference is
    /// 1080 px wide, which maps to a 360 dp baseline phone, so 1 dp = 3 canvas units.
    /// </summary>
    public static class DesignTokens
    {
        public const float PxPerDp = 3f;

        public static float Dp(float dp) => dp * PxPerDp;

        /// <summary>4/8-based spacing scale (dp).</summary>
        public static class Spacing
        {
            public const float XXS = 4f;
            public const float XS = 8f;
            public const float SM = 12f;
            public const float MD = 16f;
            public const float LG = 24f;
            public const float XL = 32f;
            public const float XXL = 48f;
            public const float XXXL = 64f;

            /// <summary>Horizontal screen gutter.</summary>
            public const float Gutter = 20f;
        }

        /// <summary>Corner radii (dp). Full = pill / circle.</summary>
        public static class Radius
        {
            public const float None = 0f;
            public const float SM = 8f;
            public const float MD = 12f;
            public const float LG = 16f;
            public const float XL = 24f;
            public const float Full = 999f;
        }

        /// <summary>Component sizes (dp). Every interactive target is at least 48 dp.</summary>
        public static class Size
        {
            public const float TouchTargetMin = 48f;
            public const float ButtonHeight = 56f;
            public const float TextButtonHeight = 48f;
            public const float InputHeight = 56f;
            public const float ListRowMin = 72f;
            public const float AppBarHeight = 64f;
            public const float BottomNavHeight = 80f;
            public const float ChipHeight = 32f;
            public const float IconSm = 18f;
            public const float IconMd = 24f;
            public const float StrokeHairline = 1f;
            public const float StrokeFocus = 2f;
        }

        /// <summary>
        /// Elevation levels. Level 0 is flat with a hairline border; levels 1 and 2 add a
        /// soft, low-alpha shadow (no glows). In dark mode, depth also comes from lighter surfaces.
        /// </summary>
        public static class Elevation
        {
            public const float Level1OffsetY = 1f;
            public const float Level2OffsetY = 4f;
            public const float ShadowSpread = 10f; // matches the generated shadow sprite blur
        }
    }
}
