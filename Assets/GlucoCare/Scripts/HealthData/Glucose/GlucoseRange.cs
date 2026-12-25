namespace GlucoCare.HealthData
{
    public enum GlucoseRangeStatus
    {
        VeryLow = 0,
        Low = 1,
        InRange = 2,
        High = 3,
        VeryHigh = 4
    }

    /// <summary>
    /// Classifies a reading against display thresholds. This only labels where a value sits
    /// relative to a target band; it does not diagnose and must never drive dosing.
    /// </summary>
    public static class GlucoseRange
    {
        // ------------------------------------------------------------------------------------
        // PLACEHOLDER THRESHOLDS — REQUIRE CLINICAL REVIEW BEFORE ANY RELEASE.
        // Generic adult values used only so the UI can be built and tested. Targets must become
        // per-user and clinician-configurable; these constants must not ship as medical guidance.
        // ------------------------------------------------------------------------------------
        public const double TargetLowMgDl = 70;
        public const double TargetHighMgDl = 180;
        public const double VeryLowMgDl = 54;
        public const double VeryHighMgDl = 250;

        public static GlucoseRangeStatus Classify(GlucoseReading reading) => Classify(reading.ValueIn(GlucoseUnit.MgPerDl));

        public static GlucoseRangeStatus Classify(double mgDl)
        {
            if (mgDl < VeryLowMgDl) return GlucoseRangeStatus.VeryLow;
            if (mgDl < TargetLowMgDl) return GlucoseRangeStatus.Low;
            if (mgDl <= TargetHighMgDl) return GlucoseRangeStatus.InRange;
            if (mgDl <= VeryHighMgDl) return GlucoseRangeStatus.High;
            return GlucoseRangeStatus.VeryHigh;
        }
    }
}
