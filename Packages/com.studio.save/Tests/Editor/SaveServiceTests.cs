using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveServiceTests
    {
        private MemorySaveStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemorySaveStorage();
        }

        private SaveService Create(int dataVersion = 1, string passphrase = null, ISaveEntityProvider entities = null)
        {
            return new SaveService(_storage, new SaveOptions { DataVersion = dataVersion, Passphrase = passphrase, PrettyPrint = false }, entities);
        }

        [Test]
        public void SaveThenLoad_RestoresTheSections()
        {
            var service = Create();
            var player = new TestSection("player", "{\"hp\":7}");
            service.RegisterSection(player);

            Assert.IsTrue(service.Save("slot1").Success);
            player.Value = "{\"hp\":1}";
            var load = service.Load("slot1");

            Assert.IsTrue(load.Success, load.Message);
            Assert.AreEqual("{\"hp\":7}", player.Value);
        }

        [Test]
        public void Save_StoresLabelSceneAndPlayTime()
        {
            var service = Create();
            service.PlayTimeSeconds = 90f;
            service.UtcNow = () => new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            service.Save("slot1", "Checkpoint", "Level2");
            var info = service.Inspect("slot1");

            Assert.AreEqual(SaveSlotStatus.Ok, info.Status);
            Assert.AreEqual("Checkpoint", info.Label);
            Assert.AreEqual("Level2", info.Scene);
            Assert.AreEqual(90f, info.PlayTimeSeconds);
            Assert.AreEqual(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), info.SavedAtUtc.Value.ToUniversalTime());
        }

        [Test]
        public void Load_RestoresThePlayTime()
        {
            var service = Create();
            service.PlayTimeSeconds = 42f;
            service.Save("slot1");
            service.PlayTimeSeconds = 0f;

            service.Load("slot1");

            Assert.AreEqual(42f, service.PlayTimeSeconds);
        }

        [TestCase("../outside")]
        [TestCase("")]
        [TestCase("a b")]
        public void Save_RefusesInvalidSlotNames(string slot)
        {
            var result = Create().Save(slot);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(0, _storage.ListSlots().Count);
        }

        [Test]
        public void Load_FailsForAMissingSlot()
        {
            var result = Create().Load("nothing");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("no save", result.Message);
        }

        [Test]
        public void Load_RefusesASaveFromANewerGame()
        {
            Create(dataVersion: 2).Save("slot1");

            var result = Create(dataVersion: 1).Load("slot1");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("newer version", result.Message);
            Assert.AreEqual(SaveSlotStatus.NewerVersion, Create(dataVersion: 1).Inspect("slot1").Status);
        }

        [Test]
        public void Load_MigratesAnOldSave()
        {
            var old = Create(dataVersion: 1);
            old.RegisterSection(new TestSection("player", "{\"hp\":7}"));
            old.Save("slot1");

            var current = Create(dataVersion: 2);
            var player = new TestSection("player");
            current.RegisterSection(player);
            current.RegisterMigration(new DelegateSaveMigration(1, file => file.SetSection("player", "{\"health\":7}")));

            var result = current.Load("slot1");

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(1, result.MigratedFrom);
            Assert.AreEqual("{\"health\":7}", player.Value);
        }

        [Test]
        public void Load_FailsWhenAMigrationIsMissing()
        {
            Create(dataVersion: 1).Save("slot1");

            var result = Create(dataVersion: 3).Load("slot1");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("no migration", result.Message);
        }

        [Test]
        public void Load_UsesTheBackupWhenTheMainFileIsDamaged()
        {
            var service = Create();
            var player = new TestSection("player", "first");
            service.RegisterSection(player);
            service.Save("slot1");
            player.Value = "second";
            service.Save("slot1");
            _storage.Write("slot1", Encoding.UTF8.GetBytes("garbage"));
            player.Value = "changed";

            var result = service.Load("slot1");

            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(result.UsedBackup);
            Assert.AreEqual("second", player.Value);
        }

        [Test]
        public void Load_FailsWhenBothFilesAreDamaged()
        {
            _storage.Write("slot1", Encoding.UTF8.GetBytes("garbage"));

            var result = Create().Load("slot1");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(SaveSlotStatus.Corrupt, Create().Inspect("slot1").Status);
        }

        [Test]
        public void Load_WarnsAboutSectionsThatAreMissingOrUnknown()
        {
            var writer = Create();
            writer.RegisterSection(new TestSection("old-feature", "{}"));
            writer.Save("slot1");

            var reader = Create();
            reader.RegisterSection(new TestSection("new-feature"));
            var result = reader.Load("slot1");

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(2, result.Warnings.Count);
        }

        [Test]
        public void Encrypted_SavesAreNotPlainTextAndNeedThePassphrase()
        {
            var service = Create(passphrase: "secret");
            service.RegisterSection(new TestSection("player", "{\"hp\":7}"));
            service.Save("slot1");

            Assert.IsTrue(SaveCipher.IsEncrypted(_storage.Read("slot1")));
            Assert.IsTrue(Create(passphrase: "secret").Load("slot1").Success);
            Assert.IsFalse(Create(passphrase: "wrong").Load("slot1").Success);
            Assert.AreEqual(SaveSlotStatus.Encrypted, Create().Inspect("slot1").Status);
        }

        [Test]
        public void Save_CapturesAndLoadRestoresTheEntities()
        {
            var entities = new FakeEntities();
            entities.Entities.Add(new SaveEntity { Id = "door", Active = false });
            entities.MissingIds.Add("ghost");
            var service = Create(entities: entities);

            Assert.IsTrue(service.Save("slot1").Success);
            var result = service.Load("slot1");

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(1, entities.Restored.Count);
            Assert.AreEqual("door", entities.Restored[0].Id);
            Assert.IsTrue(result.Warnings.Exists(warning => warning.Contains("ghost")));
        }

        [Test]
        public void ListSlots_ReturnsTheNewestFirst()
        {
            var service = Create();
            var time = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            service.UtcNow = () => time;
            service.Save("old");
            time = time.AddHours(2);
            service.Save("new");
            time = time.AddHours(-1);
            service.Save("middle");

            var ids = service.ListSlots().ConvertAll(info => info.Id);

            CollectionAssert.AreEqual(new[] { "new", "middle", "old" }, ids);
        }

        [Test]
        public void Duplicate_CopiesTheSave()
        {
            var service = Create();
            var player = new TestSection("player", "{\"hp\":7}");
            service.RegisterSection(player);
            service.Save("original");

            var result = service.Duplicate("original", "copy");
            player.Value = null;
            var load = service.Load("copy");

            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(load.Success, load.Message);
            Assert.AreEqual("{\"hp\":7}", player.Value);
            Assert.IsTrue(service.Exists("original"));
        }

        [Test]
        public void Duplicate_FailsForAMissingSourceOrABadName()
        {
            var service = Create();
            service.Save("original");

            Assert.IsFalse(service.Duplicate("nothing", "copy").Success);
            Assert.IsFalse(service.Duplicate("original", "../copy").Success);
        }

        [Test]
        public void Delete_RemovesTheSlotAndItsBackup()
        {
            var service = Create();
            service.Save("slot1");
            service.Save("slot1");

            Assert.IsTrue(service.Delete("slot1"));

            Assert.IsFalse(service.Exists("slot1"));
            Assert.IsNull(_storage.ReadBackup("slot1"));
            Assert.IsFalse(service.Delete("slot1"));
            Assert.IsFalse(service.Delete("../slot1"));
        }

        [Test]
        public void WriteFile_WritesAnEditedFileThatLoadsAgain()
        {
            var service = Create();
            var player = new TestSection("player", "before");
            service.RegisterSection(player);
            service.Save("slot1");

            Assert.IsTrue(service.TryReadFile("slot1", out var file, out _, out var error), error);
            file.SetSection("player", "after");
            var write = service.WriteFile("slot1", file);
            service.Load("slot1");

            Assert.IsTrue(write.Success, write.Message);
            Assert.AreEqual("after", player.Value);
        }

        [Test]
        public void RegisterSection_RejectsDuplicateKeys()
        {
            var service = Create();
            service.RegisterSection(new TestSection("player"));

            Assert.Throws<ArgumentException>(() => service.RegisterSection(new TestSection("player")));
            Assert.Throws<ArgumentException>(() => service.RegisterSection(new TestSection(string.Empty)));
        }

        [Test]
        public void RegisterMigration_RejectsTwoStepsFromTheSameVersion()
        {
            var service = Create(dataVersion: 3);
            service.RegisterMigration(new DelegateSaveMigration(1, _ => { }));

            Assert.Throws<ArgumentException>(() => service.RegisterMigration(new DelegateSaveMigration(1, _ => { })));
        }

        [Test]
        public void Events_AreRaised()
        {
            var service = Create();
            var raised = new List<string>();
            service.BeforeSave += () => raised.Add("before");
            service.Saved += slot => raised.Add("saved:" + slot);
            service.Loaded += slot => raised.Add("loaded:" + slot);

            service.Save("slot1");
            service.Load("slot1");

            CollectionAssert.AreEqual(new[] { "before", "saved:slot1", "loaded:slot1" }, raised);
        }
    }
}
