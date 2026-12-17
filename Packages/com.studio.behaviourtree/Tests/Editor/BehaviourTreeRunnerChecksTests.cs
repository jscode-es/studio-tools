using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BehaviourTreeRunnerChecksTests
    {
        private static StudioInspectorReport Run(bool tree, bool autoStart)
        {
            var report = new StudioInspectorReport();
            BehaviourTreeRunnerChecks.Evaluate(report, tree, autoStart);
            return report;
        }

        [Test]
        public void ATreeThatStartsByItself_HasNoMessages()
        {
            Assert.AreEqual(0, Run(true, true).Count);
        }

        [Test]
        public void WithoutATreeAndAutoStart_IsAWarning()
        {
            var report = Run(false, true);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }

        [Test]
        public void WithoutATreeAndWithoutAutoStart_IsOnlyInformation()
        {
            var report = Run(false, false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Info, report.Messages[0].Severity);
            Assert.IsFalse(report.HasProblems);
        }

        [Test]
        public void ATreeWithoutAutoStart_ExplainsHowToStartIt()
        {
            var report = Run(true, false);

            Assert.AreEqual(1, report.Count);
            StringAssert.Contains("StartTree", report.Messages[0].Text);
        }
    }
}
