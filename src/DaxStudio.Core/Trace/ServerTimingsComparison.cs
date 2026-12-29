using System;
using System.Collections.Generic;
using System.Linq;
using Caliburn.Micro;
using DaxStudio.Interfaces;

namespace DaxStudio.Core.Trace
{
    /// <summary>
    /// Keeps the totals of the most recent executions and compares any two of them.
    /// </summary>
    public class ServerTimingsComparison : PropertyChangedBase
    {
        public const int MaxRuns = 20;

        private int _lastRunNumber;
        private bool _isComparing;
        private ServerTimingsRun _baseline;
        private ServerTimingsRun _current;

        /// <summary>
        /// The captured executions, newest first.
        /// </summary>
        public BindableCollection<ServerTimingsRun> Runs { get; } = new BindableCollection<ServerTimingsRun>();

        public ServerTimingsRun Baseline
        {
            get => _baseline;
            set
            {
                if (ReferenceEquals(_baseline, value)) return;
                _baseline = value;
                NotifyOfPropertyChange();
                NotifyComparisonChanged();
            }
        }

        public ServerTimingsRun Current
        {
            get => _current;
            set
            {
                if (ReferenceEquals(_current, value)) return;
                _current = value;
                NotifyOfPropertyChange();
                NotifyOfPropertyChange(nameof(CanSetBaseline));
                NotifyComparisonChanged();
            }
        }

        public bool IsComparing
        {
            get => _isComparing;
            set
            {
                if (_isComparing == value) return;
                _isComparing = value;
                if (_isComparing) EnsureBaseline();
                NotifyOfPropertyChange();
                NotifyComparisonChanged();
            }
        }

        public bool CanSetBaseline => Current != null;

        public bool HasComparison => IsComparing && Baseline != null && Current != null && !ReferenceEquals(Baseline, Current);
        public bool ShowHint => IsComparing && !HasComparison;

        /// <summary>
        /// Timings of a cold cache and a warm cache execution are not comparable.
        /// </summary>
        public bool HasCacheMismatch => HasComparison && Baseline.IsColdCache != Current.IsColdCache;

        public IReadOnlyList<ServerTimingsDelta> Deltas
        {
            get
            {
                if (!HasComparison) return Array.Empty<ServerTimingsDelta>();
                return new[]
                {
                    ServerTimingsDelta.ForDuration("Total", Baseline.TotalDuration, Current.TotalDuration),
                    ServerTimingsDelta.ForDuration("SE CPU", Baseline.StorageEngineCpu, Current.StorageEngineCpu),
                    ServerTimingsDelta.ForDuration("FE", Baseline.FormulaEngineDuration, Current.FormulaEngineDuration),
                    ServerTimingsDelta.ForDuration("SE", Baseline.StorageEngineDuration, Current.StorageEngineDuration),
                    ServerTimingsDelta.ForCount("SE Queries", Baseline.StorageEngineQueryCount, Current.StorageEngineQueryCount),
                    ServerTimingsDelta.ForNeutralCount("SE Cache", Baseline.VertipaqCacheMatches, Current.VertipaqCacheMatches)
                };
            }
        }

        /// <summary>
        /// Stores a finished execution and makes it the current one.
        /// </summary>
        public void AddRun(DateTime startTime, bool isColdCache, IServerTimes timings)
        {
            AddRun(CreateRun(startTime, isColdCache, timings));
        }

        /// <summary>
        /// Copies the totals without touching any bound property, so that it can run on the trace thread.
        /// </summary>
        public ServerTimingsRun CreateRun(DateTime startTime, bool isColdCache, IServerTimes timings)
        {
            return new ServerTimingsRun(++_lastRunNumber, startTime, isColdCache, timings);
        }

        public void AddRun(ServerTimingsRun run)
        {
            Runs.Insert(0, run);
            Current = run;
            if (IsComparing) EnsureBaseline();

            // drop the oldest executions, but never the baseline
            while (Runs.Count > MaxRuns)
            {
                Runs.Remove(Runs.Last(r => !ReferenceEquals(r, Baseline)));
            }
        }

        /// <summary>
        /// Pins the current execution as the baseline, so that the next one is compared with it.
        /// </summary>
        public void SetBaseline()
        {
            if (Current == null) return;
            Baseline = Current;
            IsComparing = true;
        }

        public void Swap()
        {
            var previousBaseline = Baseline;
            Baseline = Current;
            Current = previousBaseline;
        }

        // Without an explicit baseline, compare with the execution before the current one
        private void EnsureBaseline()
        {
            if (Baseline != null || Current == null) return;
            Baseline = Runs.SkipWhile(r => !ReferenceEquals(r, Current)).Skip(1).FirstOrDefault();
        }

        private void NotifyComparisonChanged()
        {
            NotifyOfPropertyChange(nameof(HasComparison));
            NotifyOfPropertyChange(nameof(ShowHint));
            NotifyOfPropertyChange(nameof(HasCacheMismatch));
            NotifyOfPropertyChange(nameof(Deltas));
        }
    }
}
