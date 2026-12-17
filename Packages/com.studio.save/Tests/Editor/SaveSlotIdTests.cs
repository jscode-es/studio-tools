using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveSlotIdTests
    {
        [TestCase("slot1")]
        [TestCase("Quick_Save-2")]
        [TestCase("autosave_3")]
        public void IsValid_AcceptsLettersDigitsUnderscoreAndDash(string id)
        {
            Assert.IsTrue(SaveSlotId.IsValid(id));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("../outside")]
        [TestCase("a/b")]
        [TestCase("a\\b")]
        [TestCase("a.b")]
        [TestCase("with space")]
        [TestCase("con")]
        [TestCase("COM1")]
        public void IsValid_RejectsNamesThatCouldEscapeTheFolderOrBreakOnWindows(string id)
        {
            Assert.IsFalse(SaveSlotId.IsValid(id, out var error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void IsValid_RejectsNamesLongerThanTheLimit()
        {
            Assert.IsTrue(SaveSlotId.IsValid(new string('a', SaveSlotId.MaxLength)));
            Assert.IsFalse(SaveSlotId.IsValid(new string('a', SaveSlotId.MaxLength + 1)));
        }

        [Test]
        public void Sanitize_TurnsFreeTextIntoAValidName()
        {
            Assert.AreEqual("My_save_1", SaveSlotId.Sanitize("My save 1"));
            Assert.AreEqual("My_save__1", SaveSlotId.Sanitize("My save #1"));
            Assert.AreEqual(string.Empty, SaveSlotId.Sanitize("   "));
            Assert.AreEqual(string.Empty, SaveSlotId.Sanitize(null));
            Assert.IsTrue(SaveSlotId.IsValid(SaveSlotId.Sanitize("../../evil")));
        }
    }
}
