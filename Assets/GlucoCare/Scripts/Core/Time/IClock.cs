using System;

namespace GlucoCare.Core.Time
{
    /// <summary>Source of "now", injectable so time-dependent logic and tests are deterministic.</summary>
    public interface IClock
    {
        DateTime Now { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }

    public sealed class FixedClock : IClock
    {
        public FixedClock(DateTime now) => Now = now;
        public DateTime Now { get; set; }
    }
}
