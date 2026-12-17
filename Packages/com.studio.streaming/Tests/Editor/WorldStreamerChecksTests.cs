using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class WorldStreamerChecksTests
    {
        private static StudioInspectorReport Run(bool world = true, bool focus = true, bool floating = false, int shifted = 0, int streamers = 1)
        {
            var report = new StudioInspectorReport();
            WorldStreamerChecks.Evaluate(report, world, focus, floating, shifted, streamers);
            return report;
        }

        [Test]
        public void ACompleteStreamer_HasNoMessages()
        {
            Assert.AreEqual(0, Run().Count);
        }

        [Test]
        public void WithoutAWorld_IsAnError()
        {
            var report = Run(world: false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Error, report.Messages[0].Severity);
        }

        [Test]
        public void WithoutAFocus_IsAWarning()
        {
            var report = Run(focus: false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void FloatingOrigin_AsksForTheObjectsToShift_OnlyWhenTheListIsEmpty()
        {
            Assert.AreEqual(1, Run(floating: true, shifted: 0).Count);
            Assert.AreEqual(0, Run(floating: true, shifted: 2).Count);
            Assert.AreEqual(0, Run(floating: false, shifted: 0).Count);
        }

        [Test]
        public void SeveralStreamers_AreAWarningThatSaysHowMany()
        {
            var report = Run(streamers: 3);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
            StringAssert.Contains("3", report.Messages[0].Text);
        }

        [Test]
        public void EveryProblemIsReported()
        {
            var report = Run(world: false, focus: false, floating: true, shifted: 0, streamers: 2);

            Assert.AreEqual(4, report.Count);
            Assert.IsTrue(report.HasProblems);
        }
    }
}
