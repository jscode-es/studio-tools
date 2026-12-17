using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildReportTests
    {
        [TestCase(0L, "0 B")]
        [TestCase(1023L, "1023 B")]
        [TestCase(1024L, "1 KB")]
        [TestCase(1536L, "1.5 KB")]
        [TestCase(5L * 1024 * 1024, "5 MB")]
        [TestCase(3L * 1024 * 1024 * 1024, "3 GB")]
        [TestCase(-5L, "0 B")]
        public void Size_FormatsHumanReadable(long bytes, string expected)
        {
            Assert.AreEqual(expected, BuildReportFormat.Size(bytes));
        }

        [TestCase(0d, "0s")]
        [TestCase(12.4d, "12s")]
        [TestCase(59.6d, "1m 00s")]
        [TestCase(125d, "2m 05s")]
        [TestCase(3725d, "1h 02m")]
        [TestCase(-3d, "0s")]
        public void Duration_FormatsHumanReadable(double seconds, string expected)
        {
            Assert.AreEqual(expected, BuildReportFormat.Duration(seconds));
        }

        [Test]
        public void History_AddPutsNewestFirstAndTrims()
        {
            var history = new BuildHistory();

            for (var i = 1; i <= 5; i++)
            {
                history.Add(new BuildReportData { buildNumber = i }, 3);
            }

            Assert.AreEqual(3, history.entries.Count);
            Assert.AreEqual(5, history.entries[0].buildNumber);
            Assert.AreEqual(3, history.entries[2].buildNumber);
        }

        [Test]
        public void History_SurvivesJsonRoundTrip()
        {
            var history = new BuildHistory();
            var report = new BuildReportData
            {
                profileName = "Windows Release",
                status = BuildStatus.Succeeded,
                buildNumber = 4,
                sizeBytes = 3L * 1024 * 1024 * 1024,
                durationSeconds = 90.5,
            };
            report.preflight.Add(new PreflightReportEntry { title = "Asset Validator", errors = 0, warnings = 2, summary = "ok" });
            history.Add(report);

            var loaded = BuildHistory.FromJson(history.ToJson());

            Assert.AreEqual(1, loaded.entries.Count);
            Assert.AreEqual("Windows Release", loaded.entries[0].profileName);
            Assert.AreEqual(3L * 1024 * 1024 * 1024, loaded.entries[0].sizeBytes);
            Assert.AreEqual(90.5, loaded.entries[0].durationSeconds, 0.0001);
            Assert.AreEqual("Asset Validator", loaded.entries[0].preflight[0].title);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{ this is not json")]
        public void History_InvalidJson_GivesEmptyHistory(string json)
        {
            var history = BuildHistory.FromJson(json);

            Assert.IsNotNull(history);
            Assert.AreEqual(0, history.entries.Count);
        }

        [Test]
        public void Report_SerializesToReadableJson()
        {
            var report = new BuildReportData { status = BuildStatus.Failed, profileName = "Dev" };

            var json = JsonUtility.ToJson(report);

            StringAssert.Contains("\"status\":\"Failed\"", json);
            StringAssert.Contains("\"profileName\":\"Dev\"", json);
        }
    }
}
