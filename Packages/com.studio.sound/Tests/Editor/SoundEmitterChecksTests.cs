using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.SoundEvents.Tests
{
    public sealed class SoundEmitterChecksTests
    {
        private static StudioInspectorReport Run(bool hasEvent, float volume)
        {
            var report = new StudioInspectorReport();
            SoundEmitterChecks.Evaluate(report, hasEvent, volume);
            return report;
        }

        [Test]
        public void AnEventAtNormalVolume_HasNoMessages()
        {
            Assert.AreEqual(0, Run(true, 1f).Count);
        }

        [Test]
        public void WithoutAnEvent_IsAWarning()
        {
            var report = Run(false, 1f);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void ZeroVolume_IsAWarning()
        {
            var report = Run(true, 0f);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void ZeroVolumeWithoutAnEvent_OnlyReportsTheMissingEvent()
        {
            var report = Run(false, 0f);

            Assert.AreEqual(1, report.Count);
            StringAssert.Contains("Sound Event", report.Messages[0].Text);
        }
    }
}
