using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioVersionTests
    {
        [TestCase("1.2.3", 1, 2, 3, "")]
        [TestCase("0.1.0", 0, 1, 0, "")]
        [TestCase("1.0.0-beta.2", 1, 0, 0, "beta.2")]
        [TestCase("2.0.1+build.5", 2, 0, 1, "")]
        [TestCase(" 3.4.5 ", 3, 4, 5, "")]
        public void TryParse_ValidText_ReadsEachPart(string text, int major, int minor, int patch, string preRelease)
        {
            Assert.IsTrue(StudioVersion.TryParse(text, out var version));
            Assert.AreEqual(major, version.Major);
            Assert.AreEqual(minor, version.Minor);
            Assert.AreEqual(patch, version.Patch);
            Assert.AreEqual(preRelease, version.PreRelease);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("1")]
        [TestCase("1.2")]
        [TestCase("1.2.3.4")]
        [TestCase("01.2.3")]
        [TestCase("1.2.x")]
        [TestCase("-1.2.3")]
        [TestCase("1.2.3-")]
        [TestCase("1.2.3-a..b")]
        [TestCase("v1.2.3")]
        public void TryParse_InvalidText_Fails(string text)
        {
            Assert.IsFalse(StudioVersion.TryParse(text, out _));
        }

        [TestCase("1.0.0", "2.0.0")]
        [TestCase("1.1.0", "1.2.0")]
        [TestCase("1.1.1", "1.1.2")]
        [TestCase("1.9.0", "1.10.0")]
        [TestCase("1.0.0-alpha", "1.0.0")]
        [TestCase("1.0.0-alpha", "1.0.0-alpha.1")]
        [TestCase("1.0.0-alpha.1", "1.0.0-alpha.beta")]
        [TestCase("1.0.0-alpha.beta", "1.0.0-beta")]
        [TestCase("1.0.0-beta.2", "1.0.0-beta.11")]
        public void Comparison_FollowsSemVerPrecedence(string lower, string higher)
        {
            Assert.IsTrue(StudioVersion.TryParse(lower, out var low));
            Assert.IsTrue(StudioVersion.TryParse(higher, out var high));

            Assert.Less(low.CompareTo(high), 0);
            Assert.Greater(high.CompareTo(low), 0);
            Assert.IsTrue(low < high);
            Assert.IsTrue(high >= low);
        }

        [Test]
        public void BuildMetadata_IsIgnoredForEquality()
        {
            StudioVersion.TryParse("1.0.0+a", out var first);
            StudioVersion.TryParse("1.0.0+b", out var second);

            Assert.AreEqual(first, second);
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
        }

        [Test]
        public void ToString_UsesInvariantFormat()
        {
            StudioVersion.TryParse("1.2.3-rc.1", out var version);

            Assert.AreEqual("1.2.3-rc.1", version.ToString());
        }
    }
}
