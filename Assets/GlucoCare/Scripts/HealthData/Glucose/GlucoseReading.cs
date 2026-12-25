using System;

namespace GlucoCare.HealthData
{
    public enum GlucoseContext
    {
        Fasting = 0,
        BeforeMeal = 1,
        AfterMeal = 2,
        Bedtime = 3,
        Other = 4
    }

    /// <summary>A single blood-glucose measurement, stored in the unit it was recorded in.</summary>
    public sealed class GlucoseReading
    {
        public string Id { get; }
        public double Value { get; }
        public GlucoseUnit Unit { get; }
        public DateTime Timestamp { get; }
        public GlucoseContext Context { get; }
        public string Note { get; }

        public GlucoseReading(string id, double value, GlucoseUnit unit, DateTime timestamp, GlucoseContext context, string note = null)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value), "Glucose values must be positive.");
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Value = value;
            Unit = unit;
            Timestamp = timestamp;
            Context = context;
            Note = note;
        }

        public double ValueIn(GlucoseUnit unit) => GlucoseUnits.Convert(Value, Unit, unit);
    }
}
