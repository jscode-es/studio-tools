using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Dialogue.Tests
{
    public sealed class DialogueTriggerChecksTests
    {
        private static StudioInspectorReport Run(bool dialogue, bool id, bool runner)
        {
            var report = new StudioInspectorReport();
            DialogueTriggerChecks.Evaluate(report, dialogue, id, runner);
            return report;
        }

        [Test]
        public void ADialogueAndARunner_HaveNoMessages()
        {
            Assert.AreEqual(0, Run(true, false, true).Count);
        }

        [Test]
        public void NothingToPlay_IsAnError()
        {
            var report = Run(false, false, true);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Error, report.Messages[0].Severity);
        }

        [Test]
        public void AnId_IsInformationAboutTheDatabaseLookup()
        {
            var report = Run(false, true, true);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Info, report.Messages[0].Severity);
        }

        [Test]
        public void WithoutARunner_IsAWarning()
        {
            var report = Run(true, false, false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void ADialogueAndAnId_ReportNoLookupNote()
        {
            Assert.AreEqual(0, Run(true, true, true).Count);
        }
    }
}
