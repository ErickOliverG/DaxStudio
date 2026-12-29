using System;
using System.Globalization;

namespace DaxStudio.Core.Trace
{
    public enum ServerTimingsTrend
    {
        Neutral,
        Better,
        Worse
    }

    /// <summary>
    /// The difference in one Server Timings metric between two executions, ready for display.
    /// </summary>
    public class ServerTimingsDelta
    {
        // Duration differences below either of these limits are treated as noise
        public const long NoiseThresholdMs = 10;
        public const double NoiseThresholdRatio = 0.05;

        private ServerTimingsDelta(string name, long baseline, long current, string deltaText, ServerTimingsTrend trend)
        {
            Name = name;
            Baseline = baseline;
            Current = current;
            DeltaText = deltaText;
            Trend = trend;
        }

        public string Name { get; }
        public long Baseline { get; }
        public long Current { get; }
        public string DeltaText { get; }
        public ServerTimingsTrend Trend { get; }
        public string ValuesText => string.Format(CultureInfo.CurrentCulture, "{0:N0} → {1:N0}", Baseline, Current);

        /// <summary>
        /// Duration in milliseconds, where lower is better. Shown as a percentage of the baseline.
        /// </summary>
        public static ServerTimingsDelta ForDuration(string name, long baseline, long current)
        {
            var difference = Math.Abs(current - baseline);
            var isNoise = difference < NoiseThresholdMs || difference < baseline * NoiseThresholdRatio;
            // there is no meaningful percentage when the baseline is 0, so show the absolute difference
            var text = baseline == 0
                ? FormatDelta(baseline, current, difference.ToString("N0", CultureInfo.CurrentCulture))
                : FormatDelta(baseline, current, Math.Round(100.0 * difference / baseline).ToString("N0", CultureInfo.CurrentCulture) + "%");
            return new ServerTimingsDelta(name, baseline, current, text, isNoise ? ServerTimingsTrend.Neutral : GetTrend(baseline, current));
        }

        /// <summary>
        /// Counter where lower is better. Shown as an absolute difference.
        /// </summary>
        public static ServerTimingsDelta ForCount(string name, long baseline, long current)
        {
            return new ServerTimingsDelta(name, baseline, current, FormatCount(baseline, current), GetTrend(baseline, current));
        }

        /// <summary>
        /// Counter that is neither good nor bad on its own. Shown as an absolute difference.
        /// </summary>
        public static ServerTimingsDelta ForNeutralCount(string name, long baseline, long current)
        {
            return new ServerTimingsDelta(name, baseline, current, FormatCount(baseline, current), ServerTimingsTrend.Neutral);
        }

        private static ServerTimingsTrend GetTrend(long baseline, long current)
        {
            if (current == baseline) return ServerTimingsTrend.Neutral;
            return current < baseline ? ServerTimingsTrend.Better : ServerTimingsTrend.Worse;
        }

        private static string FormatCount(long baseline, long current)
        {
            return FormatDelta(baseline, current, Math.Abs(current - baseline).ToString("N0", CultureInfo.CurrentCulture));
        }

        private static string FormatDelta(long baseline, long current, string magnitude)
        {
            if (current == baseline) return "=";
            return (current < baseline ? "▼ −" : "▲ +") + magnitude;
        }
    }
}
