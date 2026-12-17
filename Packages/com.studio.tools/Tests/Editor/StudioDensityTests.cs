using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioDensityTests
    {
        [TestCase("Compact", StudioDensity.Compact)]
        [TestCase("compact", StudioDensity.Compact)]
        [TestCase("Comfortable", StudioDensity.Comfortable)]
        public void ParseDensity_ReadsTheNames(string text, StudioDensity expected)
        {
            Assert.AreEqual(expected, StudioInterfacePreferences.ParseDensity(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("nonsense")]
        [TestCase("7")]
        public void ParseDensity_FallsBackToComfortable(string text)
        {
            Assert.AreEqual(StudioDensity.Comfortable, StudioInterfacePreferences.ParseDensity(text));
        }
    }
}
