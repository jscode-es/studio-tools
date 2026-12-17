using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioInspectorReportTests
    {
        [Test]
        public void NewReport_IsEmptyAndHasNoProblems()
        {
            var report = new StudioInspectorReport();

            Assert.AreEqual(0, report.Count);
            Assert.IsFalse(report.HasProblems);
            Assert.AreEqual(string.Empty, report.Signature());
        }

        [Test]
        public void Info_IsNotAProblem()
        {
            var report = new StudioInspectorReport().Info("Good to know");

            Assert.AreEqual(1, report.Count);
            Assert.IsFalse(report.HasProblems);
        }

        [Test]
        public void WarningAndError_AreProblems()
        {
            Assert.IsTrue(new StudioInspectorReport().Warning("Careful").HasProblems);
            Assert.IsTrue(new StudioInspectorReport().Error("Broken").HasProblems);
        }

        [Test]
        public void Add_IgnoresEmptyText()
        {
            var report = new StudioInspectorReport().Warning(null).Error(string.Empty).Info("   ");

            Assert.AreEqual(0, report.Count);
        }

        [Test]
        public void When_AddsOnlyIfTheConditionHolds()
        {
            var report = new StudioInspectorReport()
                .When(false, StudioMessageSeverity.Error, "Not added")
                .When(true, StudioMessageSeverity.Warning, "Added");

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual("Added", report.Messages[0].Text);
        }

        [Test]
        public void Sorted_PutsTheMostSeriousFirstAndKeepsTheOrderWithinALevel()
        {
            var report = new StudioInspectorReport()
                .Info("info 1")
                .Warning("warning 1")
                .Error("error 1")
                .Warning("warning 2")
                .Error("error 2")
                .Info("info 2");

            var sorted = report.Sorted();

            Assert.AreEqual("error 1", sorted[0].Text);
            Assert.AreEqual("error 2", sorted[1].Text);
            Assert.AreEqual("warning 1", sorted[2].Text);
            Assert.AreEqual("warning 2", sorted[3].Text);
            Assert.AreEqual("info 1", sorted[4].Text);
            Assert.AreEqual("info 2", sorted[5].Text);
        }

        [Test]
        public void Sorted_KeepsRepeatedMessages()
        {
            var report = new StudioInspectorReport().Warning("same").Warning("same");

            Assert.AreEqual(2, report.Sorted().Count);
        }

        [Test]
        public void Signature_ChangesWithTheTextTheSeverityAndTheOrder()
        {
            var a = new StudioInspectorReport().Warning("one").Error("two");

            Assert.AreEqual(a.Signature(), new StudioInspectorReport().Warning("one").Error("two").Signature());
            Assert.AreNotEqual(a.Signature(), new StudioInspectorReport().Warning("one").Warning("two").Signature());
            Assert.AreNotEqual(a.Signature(), new StudioInspectorReport().Warning("one").Error("three").Signature());
            Assert.AreNotEqual(a.Signature(), new StudioInspectorReport().Error("two").Warning("one").Signature());
        }
    }
}
