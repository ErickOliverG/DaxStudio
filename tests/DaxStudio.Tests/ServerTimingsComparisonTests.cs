using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using DaxStudio.Core.Trace;
using DaxStudio.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace DaxStudio.Tests
{
    [TestClass]
    public class ServerTimingsComparisonTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 29, 10, 0, 0);
        private CultureInfo _originalCulture;

        [TestInitialize]
        public void TestSetup()
        {
            _originalCulture = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Thread.CurrentThread.CurrentCulture = _originalCulture;
        }

        private static IServerTimes Timings(long total, long seCpu = 0, long fe = 0, long se = 0, long queries = 0, int cacheMatches = 0)
        {
            var timings = Substitute.For<IServerTimes>();
            timings.TotalDuration.Returns(total);
            timings.StorageEngineCpu.Returns(seCpu);
            timings.FormulaEngineDuration.Returns(fe);
            timings.StorageEngineDuration.Returns(se);
            timings.StorageEngineQueryCount.Returns(queries);
            timings.VertipaqCacheMatches.Returns(cacheMatches);
            return timings;
        }

        [TestMethod]
        public void PinnedBaselineIsComparedWithNextRun()
        {
            var comparison = new ServerTimingsComparison();
            comparison.AddRun(Start, true, Timings(1240, 4180, 310, 930, 6));
            comparison.SetBaseline();

            Assert.IsTrue(comparison.ShowHint, "There is nothing to compare until the next run");

            comparison.AddRun(Start, true, Timings(486, 1120, 96, 390, 4));

            Assert.IsTrue(comparison.HasComparison);
            Assert.AreEqual(1, comparison.Baseline.Number);
            Assert.AreEqual(2, comparison.Current.Number);
            CollectionAssert.AreEqual(new[] { "Total", "SE CPU", "FE", "SE", "SE Queries", "SE Cache" }, comparison.Deltas.Select(d => d.Name).ToArray());
            CollectionAssert.AreEqual(new[] { "▼ −61%", "▼ −73%", "▼ −69%", "▼ −58%", "▼ −2", "=" }, comparison.Deltas.Select(d => d.DeltaText).ToArray());
            Assert.AreEqual("1,240 → 486", comparison.Deltas[0].ValuesText);
            Assert.AreEqual(ServerTimingsTrend.Better, comparison.Deltas[0].Trend);

            comparison.AddRun(Start, true, Timings(400));
            Assert.AreEqual(1, comparison.Baseline.Number, "The baseline stays pinned");
        }

        [TestMethod]
        public void CompareWithoutBaselineUsesPreviousRun()
        {
            var comparison = new ServerTimingsComparison();
            comparison.IsComparing = true;
            comparison.AddRun(Start, false, Timings(100));
            Assert.IsFalse(comparison.HasComparison);

            comparison.AddRun(Start, false, Timings(200));

            Assert.AreEqual(1, comparison.Baseline.Number);
            Assert.AreEqual(ServerTimingsTrend.Worse, comparison.Deltas[0].Trend);
        }

        [TestMethod]
        public void SwapInvertsTheComparison()
        {
            var comparison = new ServerTimingsComparison();
            comparison.AddRun(Start, false, Timings(100));
            comparison.SetBaseline();
            comparison.AddRun(Start, false, Timings(200));

            comparison.Swap();

            Assert.AreEqual(2, comparison.Baseline.Number);
            Assert.AreEqual(1, comparison.Current.Number);
            Assert.AreEqual("▼ −50%", comparison.Deltas[0].DeltaText);
        }

        [TestMethod]
        public void ColdAndWarmRunsAreFlagged()
        {
            var comparison = new ServerTimingsComparison();
            comparison.AddRun(Start, true, Timings(100));
            comparison.SetBaseline();
            comparison.AddRun(Start, false, Timings(50));
            Assert.IsTrue(comparison.HasCacheMismatch);

            comparison.AddRun(Start, true, Timings(50));
            Assert.IsFalse(comparison.HasCacheMismatch);
        }

        [TestMethod]
        public void OldRunsAreDroppedButNotTheBaseline()
        {
            var comparison = new ServerTimingsComparison();
            comparison.AddRun(Start, false, Timings(1));
            comparison.SetBaseline();
            for (var i = 0; i < ServerTimingsComparison.MaxRuns + 5; i++) comparison.AddRun(Start, false, Timings(2));

            Assert.HasCount(ServerTimingsComparison.MaxRuns, comparison.Runs);
            Assert.IsTrue(comparison.Runs.Contains(comparison.Baseline));
            Assert.AreEqual(1, comparison.Baseline.Number);
        }

        [TestMethod]
        [DataRow(7L, 4L, ServerTimingsTrend.Neutral, "▼ −43%", DisplayName = "Less than 10 ms is noise")]
        [DataRow(1000L, 1040L, ServerTimingsTrend.Neutral, "▲ +4%", DisplayName = "Less than 5% is noise")]
        [DataRow(100L, 110L, ServerTimingsTrend.Worse, "▲ +10%", DisplayName = "At the limit it counts")]
        [DataRow(0L, 390L, ServerTimingsTrend.Worse, "▲ +390", DisplayName = "No percentage from a zero baseline")]
        [DataRow(50L, 50L, ServerTimingsTrend.Neutral, "=", DisplayName = "No difference")]
        public void DurationDelta(long baseline, long current, ServerTimingsTrend trend, string text)
        {
            var delta = ServerTimingsDelta.ForDuration("Total", baseline, current);
            Assert.AreEqual(trend, delta.Trend);
            Assert.AreEqual(text, delta.DeltaText);
        }

        [TestMethod]
        public void MoreCacheMatchesAreNeutral()
        {
            var delta = ServerTimingsDelta.ForNeutralCount("SE Cache", 0, 4);
            Assert.AreEqual(ServerTimingsTrend.Neutral, delta.Trend);
            Assert.AreEqual("▲ +4", delta.DeltaText);
        }
    }
}
