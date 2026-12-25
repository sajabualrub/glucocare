using System.Collections.Generic;

namespace GlucoCare.HealthData
{
    /// <summary>Descriptive statistics for a period. Values are in mg/dL; the UI converts for display.</summary>
    public readonly struct GlucoseStats
    {
        public readonly int Count;
        public readonly double AverageMgDl;
        public readonly double LowestMgDl;
        public readonly double HighestMgDl;
        public readonly int WithinTargetBand;

        GlucoseStats(int count, double average, double lowest, double highest, int within)
        {
            Count = count;
            AverageMgDl = average;
            LowestMgDl = lowest;
            HighestMgDl = highest;
            WithinTargetBand = within;
        }

        /// <summary>Share of readings inside the (placeholder) target band, 0..1.</summary>
        public double WithinTargetShare => Count == 0 ? 0 : (double)WithinTargetBand / Count;

        public static GlucoseStats From(IReadOnlyList<GlucoseReading> readings)
        {
            if (readings == null || readings.Count == 0) return default;
            double sum = 0, lo = double.MaxValue, hi = double.MinValue;
            int within = 0;
            foreach (var r in readings)
            {
                double v = r.ValueIn(GlucoseUnit.MgPerDl);
                sum += v;
                if (v < lo) lo = v;
                if (v > hi) hi = v;
                if (GlucoseRange.Classify(v) == GlucoseRangeStatus.InRange) within++;
            }
            return new GlucoseStats(readings.Count, sum / readings.Count, lo, hi, within);
        }
    }
}
