using NUnit.Framework;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildCommandLineArgsTests
    {
        [Test]
        public void TryGetProfileName_SeparateValue()
        {
            var args = new[] { "Unity.exe", "-batchmode", "-studioProfile", "Windows Release", "-quit" };

            Assert.IsTrue(BuildCommandLineArgs.TryGetProfileName(args, out var name));
            Assert.AreEqual("Windows Release", name);
        }

        [Test]
        public void TryGetProfileName_EqualsForm()
        {
            Assert.IsTrue(BuildCommandLineArgs.TryGetProfileName(new[] { "-studioProfile=Android Dev" }, out var name));
            Assert.AreEqual("Android Dev", name);
        }

        [Test]
        public void TryGetProfileName_IsCaseInsensitiveOnTheFlag()
        {
            Assert.IsTrue(BuildCommandLineArgs.TryGetProfileName(new[] { "-STUDIOPROFILE", "X" }, out var name));
            Assert.AreEqual("X", name);
        }

        [Test]
        public void TryGetProfileName_MissingValue_Fails()
        {
            Assert.IsFalse(BuildCommandLineArgs.TryGetProfileName(new[] { "-studioProfile" }, out _));
            Assert.IsFalse(BuildCommandLineArgs.TryGetProfileName(new[] { "-studioProfile", "  " }, out _));
            Assert.IsFalse(BuildCommandLineArgs.TryGetProfileName(new[] { "-studioProfile=" }, out _));
        }

        [Test]
        public void TryGetProfileName_NoFlag_Fails()
        {
            Assert.IsFalse(BuildCommandLineArgs.TryGetProfileName(new[] { "-batchmode", "-quit" }, out _));
            Assert.IsFalse(BuildCommandLineArgs.TryGetProfileName(null, out _));
        }
    }
}
