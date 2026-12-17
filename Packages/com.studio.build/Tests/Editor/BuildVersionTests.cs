using NUnit.Framework;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildVersionTests
    {
        [TestCase("1.2.3", "1.2.3")]
        [TestCase("0.1", "0.1.0")]
        [TestCase("2", "2.0.0")]
        [TestCase("  4.5.6  ", "4.5.6")]
        [TestCase("0.0.0", "0.0.0")]
        public void TryParse_AcceptsValidVersions(string text, string expected)
        {
            Assert.IsTrue(BuildVersion.TryParse(text, out var version));
            Assert.AreEqual(expected, version.ToString());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("alpha")]
        [TestCase("1.2.3.4")]
        [TestCase("1..3")]
        [TestCase("-1.0.0")]
        [TestCase("1.0.0-beta")]
        [TestCase("1.x.0")]
        [TestCase("99999999999.0.0")]
        public void TryParse_RejectsInvalidVersions(string text)
        {
            Assert.IsFalse(BuildVersion.TryParse(text, out _));
        }

        [Test]
        public void BumpPatch_IncrementsOnlyPatch()
        {
            Assert.AreEqual("1.2.4", new BuildVersion(1, 2, 3).BumpPatch().ToString());
        }

        [Test]
        public void BumpMinor_ResetsPatch()
        {
            Assert.AreEqual("1.3.0", new BuildVersion(1, 2, 3).BumpMinor().ToString());
        }

        [Test]
        public void BumpMajor_ResetsMinorAndPatch()
        {
            Assert.AreEqual("2.0.0", new BuildVersion(1, 2, 3).BumpMajor().ToString());
        }

        [Test]
        public void Equality_ComparesAllParts()
        {
            Assert.AreEqual(new BuildVersion(1, 2, 3), new BuildVersion(1, 2, 3));
            Assert.AreNotEqual(new BuildVersion(1, 2, 3), new BuildVersion(1, 2, 4));
        }

        [Test]
        public void Constructor_RejectsNegativeNumbers()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new BuildVersion(-1, 0, 0));
        }
    }
}
