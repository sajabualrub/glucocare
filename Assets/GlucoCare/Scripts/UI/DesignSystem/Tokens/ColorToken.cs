namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Semantic colour roles. Components reference these, never raw colours.
    /// Values are explicit so serialized references survive reordering.
    /// </summary>
    public enum ColorToken
    {
        // Surfaces
        Background = 0,
        Surface = 1,
        SurfaceElevated = 2,
        SurfaceSunken = 3,
        Border = 4,          // decorative hairline (cards, dividers between sections)
        BorderStrong = 5,    // boundary of interactive controls, >= 3:1 against surfaces
        Divider = 6,
        Scrim = 7,
        Shadow = 8,
        ShadowStrong = 9,

        // Text
        TextPrimary = 20,
        TextSecondary = 21,
        TextTertiary = 22,
        TextDisabled = 23,
        TextOnAccent = 24,

        // Accent (muted green)
        Accent = 40,
        AccentPressed = 41,
        AccentSubtle = 42,
        AccentText = 43,
        FillDisabled = 44,

        // Glucose status (always paired with an icon and a label)
        StatusLow = 60,
        StatusLowSubtle = 61,
        StatusInRange = 62,
        StatusInRangeSubtle = 63,
        StatusHigh = 64,
        StatusHighSubtle = 65,
        StatusCritical = 66,
        TextOnCritical = 67,

        // Hero (filled accent card)
        Hero = 80,
        TextOnHero = 81,
        TextOnHeroMuted = 82,
        HeroLine = 83,

        // Category identity (tint background + strong icon/text). Never used for glucose status.
        CategoryGlucose = 100,
        CategoryGlucoseTint = 101,
        CategoryMedication = 102,
        CategoryMedicationTint = 103,
        CategoryNutrition = 104,
        CategoryNutritionTint = 105,
        CategoryActivity = 106,
        CategoryActivityTint = 107,

        // Charts
        ChartArea = 110
    }
}
