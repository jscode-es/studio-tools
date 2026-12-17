using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.LightingRendering.Tests
{
    public sealed class LightingPresetControllerChecksTests
    {
        private static StudioInspectorReport Run(int count, bool hasStart, bool listed, bool applyOnStart)
        {
            var report = new StudioInspectorReport();
            LightingPresetControllerChecks.Evaluate(report, count, hasStart, listed, applyOnStart);
            return report;
        }

        [Test]
        public void AFullSetup_HasNoMessages()
        {
            Assert.AreEqual(0, Run(3, true, true, true).Count);
        }

        [Test]
        public void NoPresets_IsAWarning()
        {
            var report = Run(0, false, false, false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void AStartPresetOutsideTheList_IsAWarning()
        {
            var report = Run(2, true, false, true);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void ApplyOnStartWithoutAStartPreset_IsOnlyInformation()
        {
            var report = Run(2, false, false, true);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Info, report.Messages[0].Severity);
        }

        [Test]
        public void WithoutApplyOnStart_AMissingStartPresetIsFine()
        {
            Assert.AreEqual(0, Run(2, false, false, false).Count);
        }
    }
}
