using System.Text;
using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveSerializerTests
    {
        private static SaveFile Sample()
        {
            var file = new SaveFile { DataVersion = 3, Label = "Before the boss", PlayTimeSeconds = 125.5f };
            file.SetSection("player", "{\"hp\":10}");
            file.Entities.Add(new SaveEntity { Id = "door-1", Active = false });
            return file;
        }

        [TestCase(false, null)]
        [TestCase(true, null)]
        [TestCase(false, "secret")]
        public void RoundTrip_KeepsTheData(bool pretty, string passphrase)
        {
            var bytes = SaveSerializer.Serialize(Sample(), pretty, passphrase);
            var read = SaveSerializer.Deserialize(bytes, passphrase);

            Assert.IsTrue(read.Ok, read.Error);
            Assert.AreEqual(3, read.File.DataVersion);
            Assert.AreEqual("Before the boss", read.File.Label);
            Assert.AreEqual("{\"hp\":10}", read.File.FindSection("player").Json);
            Assert.AreEqual("door-1", read.File.Entities[0].Id);
            Assert.IsFalse(read.File.Entities[0].Active);
            Assert.AreEqual(!string.IsNullOrEmpty(passphrase), SaveCipher.IsEncrypted(bytes));
        }

        [Test]
        public void Serialize_StampsTheCurrentFormat()
        {
            var file = Sample();
            SaveSerializer.Serialize(file, false, null);

            Assert.AreEqual(SaveFile.CurrentFormat, file.Format);
        }

        [Test]
        public void Deserialize_RejectsEmptyAndGarbage()
        {
            Assert.IsFalse(SaveSerializer.Deserialize(null, null).Ok);
            Assert.IsFalse(SaveSerializer.Deserialize(new byte[0], null).Ok);
            Assert.IsFalse(SaveSerializer.Deserialize(Encoding.UTF8.GetBytes("not json at all"), null).Ok);
        }

        [Test]
        public void Deserialize_RejectsJsonThatIsNotASave()
        {
            Assert.IsFalse(SaveSerializer.Deserialize(Encoding.UTF8.GetBytes("{}"), null).Ok);
        }

        [Test]
        public void Deserialize_RejectsAFormatFromTheFuture()
        {
            var read = SaveSerializer.Deserialize(Encoding.UTF8.GetBytes("{\"Format\":99}"), null);

            Assert.IsFalse(read.Ok);
            StringAssert.Contains("newer version", read.Error);
        }

        [Test]
        public void Deserialize_ReplacesMissingListsWithEmptyOnes()
        {
            var read = SaveSerializer.Deserialize(Encoding.UTF8.GetBytes("{\"Format\":1}"), null);

            Assert.IsTrue(read.Ok, read.Error);
            Assert.IsNotNull(read.File.Sections);
            Assert.IsNotNull(read.File.Entities);
        }

        [Test]
        public void Deserialize_ReportsAnEncryptedFileWithoutPassphrase()
        {
            var bytes = SaveSerializer.Serialize(Sample(), false, "secret");
            var read = SaveSerializer.Deserialize(bytes, null);

            Assert.IsFalse(read.Ok);
            Assert.IsTrue(read.WasEncrypted);
        }
    }
}
