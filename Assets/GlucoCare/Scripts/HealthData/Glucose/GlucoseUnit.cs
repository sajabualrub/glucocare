using System;
using System.Globalization;

namespace GlucoCare.HealthData
{
    public enum GlucoseUnit
    {
        MgPerDl = 0,
        MmolPerL = 1
    }

    public static class GlucoseUnits
    {
        /// <summary>mg/dL per mmol/L for glucose (molar mass 180.16 g/mol).</summary>
        public const double MgPerDlPerMmol = 18.0182;

        public static double Convert(double value, GlucoseUnit from, GlucoseUnit to)
        {
            if (from == to) return value;
            return from == GlucoseUnit.MgPerDl ? value / MgPerDlPerMmol : value * MgPerDlPerMmol;
        }

        public static string Symbol(GlucoseUnit unit) => unit == GlucoseUnit.MgPerDl ? "mg/dL" : "mmol/L";

        /// <summary>Display value only: mg/dL as a whole number, mmol/L to one decimal place.</summary>
        public static string FormatValue(double value, GlucoseUnit unit, IFormatProvider culture = null)
        {
            culture ??= CultureInfo.CurrentCulture;
            return unit == GlucoseUnit.MgPerDl
                ? Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", culture)
                : value.ToString("0.0", culture);
        }

        public static string Format(double value, GlucoseUnit unit, IFormatProvider culture = null) =>
            FormatValue(value, unit, culture) + " " + Symbol(unit);
    }
}
