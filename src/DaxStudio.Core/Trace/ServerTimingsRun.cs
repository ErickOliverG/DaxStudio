using System;
using System.Globalization;
using DaxStudio.Interfaces;

namespace DaxStudio.Core.Trace
{
    /// <summary>
    /// Immutable copy of the Server Timings totals of one query execution.
    /// </summary>
    public class ServerTimingsRun
    {
        public ServerTimingsRun(int number, DateTime startTime, bool isColdCache, IServerTimes timings)
        {
            if (timings == null) throw new ArgumentNullException(nameof(timings));

            Number = number;
            StartTime = startTime;
            IsColdCache = isColdCache;
            TotalDuration = timings.TotalDuration;
            StorageEngineCpu = timings.StorageEngineCpu;
            FormulaEngineDuration = timings.FormulaEngineDuration;
            StorageEngineDuration = timings.StorageEngineDuration;
            StorageEngineQueryCount = timings.StorageEngineQueryCount;
            VertipaqCacheMatches = timings.VertipaqCacheMatches;
        }

        public int Number { get; }
        public DateTime StartTime { get; }

        /// <summary>
        /// True when DAX Studio cleared the cache immediately before this execution.
        /// </summary>
        public bool IsColdCache { get; }
        public long TotalDuration { get; }
        public long StorageEngineCpu { get; }
        public long FormulaEngineDuration { get; }
        public long StorageEngineDuration { get; }
        public long StorageEngineQueryCount { get; }
        public int VertipaqCacheMatches { get; }

        public string DisplayName => string.Format(CultureInfo.CurrentCulture, "#{0} · {1:HH:mm:ss} · {2} · {3:N0} ms"
            , Number, StartTime, IsColdCache ? "cold" : "warm", TotalDuration);
    }
}
