using System;

namespace GlucoCare.HealthData
{
    public enum EntryIssue
    {
        None = 0,
        MissingValue = 1,
        OutsideMeasurableRange = 2, // reject: not a value a meter can report
        InFuture = 3,               // reject
        TooOld = 4,                 // reject
        ExtremeLow = 10,            // possible: ask the user to double-check, then allow
        ExtremeHigh = 11            // possible: ask the user to double-check, then allow
    }

    /// <summary>
    /// Plausibility checks for a manually entered reading. This only catches typing mistakes; it never
    /// interprets the value medically.
    /// </summary>
    public static class GlucoseEntryValidation
    {
        // ------------------------------------------------------------------------------------
        // PLACEHOLDER LIMITS — REQUIRE CLINICAL REVIEW.
        // Measurable range is a generic meter range; "extreme" limits only trigger a double-check
        // prompt so a mistyped value is not saved silently.
        // ------------------------------------------------------------------------------------
        public const double MinMeasurableMgDl = 10;
        public const double MaxMeasurableMgDl = 900;
        public const double ExtremeLowMgDl = 40;
        public const double ExtremeHighMgDl = 400;
        public static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(5);
        public static readonly TimeSpan MaxAge = TimeSpan.FromDays(365);

        /// <summary>Hard errors that block saving.</summary>
        public static EntryIssue Validate(double? value, GlucoseUnit unit, DateTime timestamp, DateTime now)
        {
            if (!value.HasValue || double.IsNaN(value.Value) || double.IsInfinity(value.Value)) return EntryIssue.MissingValue;
            double mgDl = GlucoseUnits.Convert(value.Value, unit, GlucoseUnit.MgPerDl);
            if (mgDl < MinMeasurableMgDl || mgDl > MaxMeasurableMgDl) return EntryIssue.OutsideMeasurableRange;
            if (timestamp > now + FutureTolerance) return EntryIssue.InFuture;
            if (now - timestamp > MaxAge) return EntryIssue.TooOld;
            return EntryIssue.None;
        }

        /// <summary>Values that are possible but unusual enough to confirm before saving.</summary>
        public static EntryIssue NeedsConfirmation(double value, GlucoseUnit unit)
        {
            double mgDl = GlucoseUnits.Convert(value, unit, GlucoseUnit.MgPerDl);
            if (mgDl < ExtremeLowMgDl) return EntryIssue.ExtremeLow;
            if (mgDl > ExtremeHighMgDl) return EntryIssue.ExtremeHigh;
            return EntryIssue.None;
        }
    }
}
