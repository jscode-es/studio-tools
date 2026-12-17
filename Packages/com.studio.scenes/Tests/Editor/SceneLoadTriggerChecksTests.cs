using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class SceneLoadTriggerChecksTests
    {
        [Test]
        public void WithAGroup_HasNoMessages()
        {
            var report = new StudioInspectorReport();

            SceneLoadTriggerChecks.Evaluate(report, true);

            Assert.AreEqual(0, report.Count);
        }

        [Test]
        public void WithoutAGroup_IsOnlyInformation()
        {
            var report = new StudioInspectorReport();

            SceneLoadTriggerChecks.Evaluate(report, false);

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Info, report.Messages[0].Severity);
            Assert.IsFalse(report.HasProblems);
        }
    }
}
