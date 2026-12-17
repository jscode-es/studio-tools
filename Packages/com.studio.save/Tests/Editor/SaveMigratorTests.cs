using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveMigratorTests
    {
        [Test]
        public void TryMigrate_RunsEveryStepInOrder()
        {
            var order = new List<int>();
            var migrations = new List<ISaveMigration>
            {
                new DelegateSaveMigration(2, _ => order.Add(2)),
                new DelegateSaveMigration(1, _ => order.Add(1)),
            };
            var file = new SaveFile { DataVersion = 1 };

            var ok = SaveMigrator.TryMigrate(file, 3, migrations, out var error);

            Assert.IsTrue(ok, error);
            CollectionAssert.AreEqual(new[] { 1, 2 }, order);
            Assert.AreEqual(3, file.DataVersion);
        }

        [Test]
        public void TryMigrate_DoesNothingWhenTheFileIsCurrent()
        {
            var file = new SaveFile { DataVersion = 2 };

            Assert.IsTrue(SaveMigrator.TryMigrate(file, 2, new List<ISaveMigration>(), out _));
            Assert.AreEqual(2, file.DataVersion);
        }

        [Test]
        public void TryMigrate_RefusesAFileFromANewerGame()
        {
            var file = new SaveFile { DataVersion = 5 };

            Assert.IsFalse(SaveMigrator.TryMigrate(file, 2, new List<ISaveMigration>(), out var error));
            StringAssert.Contains("newer version", error);
            Assert.AreEqual(5, file.DataVersion);
        }

        [Test]
        public void TryMigrate_FailsWhenAStepIsMissing()
        {
            var file = new SaveFile { DataVersion = 1 };
            var migrations = new List<ISaveMigration> { new DelegateSaveMigration(2, _ => { }) };

            Assert.IsFalse(SaveMigrator.TryMigrate(file, 3, migrations, out var error));
            StringAssert.Contains("from data version 1", error);
        }

        [Test]
        public void TryMigrate_ReportsAStepThatThrows()
        {
            var file = new SaveFile { DataVersion = 1 };
            var migrations = new List<ISaveMigration>
            {
                new DelegateSaveMigration(1, _ => throw new System.InvalidOperationException("boom")),
            };

            Assert.IsFalse(SaveMigrator.TryMigrate(file, 2, migrations, out var error));
            StringAssert.Contains("boom", error);
        }
    }
}
