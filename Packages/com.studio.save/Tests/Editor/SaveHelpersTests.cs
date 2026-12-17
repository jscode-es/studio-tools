using System;
using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class AutosaveRotationTests
    {
        private static SaveSlotInfo Info(string id, DateTime? savedAt, SaveSlotStatus status = SaveSlotStatus.Ok)
        {
            return new SaveSlotInfo { Id = id, SavedAtUtc = savedAt, Status = status };
        }

        [Test]
        public void SlotName_UsesOneNameForOneSlotAndNumbersForMore()
        {
            Assert.AreEqual("autosave", AutosaveRotation.SlotName(1, 1));
            Assert.AreEqual("autosave_2", AutosaveRotation.SlotName(2, 3));
            CollectionAssert.AreEqual(new[] { "autosave_1", "autosave_2", "autosave_3" }, AutosaveRotation.AllSlots(3));
        }

        [Test]
        public void IsAutosaveSlot_RecognisesOnlyAutosaveNames()
        {
            Assert.IsTrue(AutosaveRotation.IsAutosaveSlot("autosave"));
            Assert.IsTrue(AutosaveRotation.IsAutosaveSlot("autosave_2"));
            Assert.IsFalse(AutosaveRotation.IsAutosaveSlot("autosaved"));
            Assert.IsFalse(AutosaveRotation.IsAutosaveSlot("manual"));
            Assert.IsFalse(AutosaveRotation.IsAutosaveSlot(null));
        }

        [Test]
        public void NextSlot_FillsTheFirstEmptySlotFirst()
        {
            var existing = new List<SaveSlotInfo> { Info("autosave_1", DateTime.UtcNow) };

            Assert.AreEqual("autosave_2", AutosaveRotation.NextSlot(existing, 3));
        }

        [Test]
        public void NextSlot_ReusesADamagedSlot()
        {
            var now = DateTime.UtcNow;
            var existing = new List<SaveSlotInfo>
            {
                Info("autosave_1", now),
                Info("autosave_2", null, SaveSlotStatus.Corrupt),
            };

            Assert.AreEqual("autosave_2", AutosaveRotation.NextSlot(existing, 2));
        }

        [Test]
        public void NextSlot_ReplacesTheOldestWhenAllAreFull()
        {
            var now = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);
            var existing = new List<SaveSlotInfo>
            {
                Info("autosave_1", now),
                Info("autosave_2", now.AddMinutes(-30)),
                Info("autosave_3", now.AddMinutes(-10)),
            };

            Assert.AreEqual("autosave_2", AutosaveRotation.NextSlot(existing, 3));
        }
    }

    public sealed class SaveIdValidatorTests
    {
        [Test]
        public void Find_ReportsMissingIdsAndLaterDuplicates()
        {
            var problems = SaveIdValidator.Find(new List<string> { "a", string.Empty, "a", null, "b", "b" });

            Assert.AreEqual(4, problems.Count);
            Assert.AreEqual(1, problems[0].Index);
            Assert.AreEqual(SaveIdProblemKind.Missing, problems[0].Kind);
            Assert.AreEqual(2, problems[1].Index);
            Assert.AreEqual(SaveIdProblemKind.Duplicate, problems[1].Kind);
            Assert.AreEqual(3, problems[2].Index);
            Assert.AreEqual(SaveIdProblemKind.Missing, problems[2].Kind);
            Assert.AreEqual(5, problems[3].Index);
            Assert.AreEqual(SaveIdProblemKind.Duplicate, problems[3].Kind);
        }

        [Test]
        public void Find_ReturnsNothingWhenEveryIdIsUnique()
        {
            Assert.AreEqual(0, SaveIdValidator.Find(new List<string> { "a", "b", "c" }).Count);
            Assert.AreEqual(0, SaveIdValidator.Find(new List<string>()).Count);
        }

        [Test]
        public void NewId_IsUniqueAndNotEmpty()
        {
            var first = SaveIdValidator.NewId();

            Assert.IsNotEmpty(first);
            Assert.AreNotEqual(first, SaveIdValidator.NewId());
        }
    }

    public sealed class SaveServiceFactoryTests
    {
        [Test]
        public void SanitizeFolderName_FallsBackToTheDefault()
        {
            Assert.AreEqual(SaveSettings.DefaultFolder, SaveServiceFactory.SanitizeFolderName(null));
            Assert.AreEqual(SaveSettings.DefaultFolder, SaveServiceFactory.SanitizeFolderName("   "));
        }

        [Test]
        public void SanitizeFolderName_KeepsItASingleFolder()
        {
            Assert.AreEqual("a_b", SaveServiceFactory.SanitizeFolderName("a/b"));

            var cleaned = SaveServiceFactory.SanitizeFolderName("../escape");
            Assert.That(cleaned, Does.Not.Contain(".."));
            Assert.That(cleaned, Does.Not.Contain("/"));
        }

        [Test]
        public void FolderFor_WithoutSettingsUsesTheDefaultFolder()
        {
            StringAssert.EndsWith(SaveSettings.DefaultFolder, SaveServiceFactory.FolderFor(null));
        }
    }

    public sealed class SaveFormatTests
    {
        [Test]
        public void PlayTime_IsHoursMinutesSeconds()
        {
            Assert.AreEqual("0:00:00", SaveFormat.PlayTime(0f));
            Assert.AreEqual("1:02:05", SaveFormat.PlayTime(3725f));
            Assert.AreEqual("0:00:00", SaveFormat.PlayTime(-5f));
        }

        [Test]
        public void Size_UsesTheRightUnit()
        {
            Assert.AreEqual("512 B", SaveFormat.Size(512));
            Assert.AreEqual("2 KB", SaveFormat.Size(2048));
            Assert.AreEqual("1.5 KB", SaveFormat.Size(1536));
            Assert.AreEqual("3 MB", SaveFormat.Size(3L * 1024L * 1024L));
        }

        [Test]
        public void Date_HandlesAMissingDate()
        {
            Assert.AreEqual("unknown date", SaveFormat.Date(null));
            Assert.AreEqual(16, SaveFormat.Date(DateTime.UtcNow).Length);
        }
    }
}
