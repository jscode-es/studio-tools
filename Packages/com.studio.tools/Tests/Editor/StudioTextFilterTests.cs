using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioTextFilterTests
    {
        [Test]
        public void EmptyQuery_MatchesEverything()
        {
            Assert.IsTrue(StudioTextFilter.Matches(null, "anything"));
            Assert.IsTrue(StudioTextFilter.Matches("   ", "anything"));
            Assert.IsTrue(StudioTextFilter.Matches(string.Empty));
        }

        [Test]
        public void Match_IgnoresLetterCase()
        {
            Assert.IsTrue(StudioTextFilter.Matches("BRUSH", "Prefab brush radius"));
        }

        [Test]
        public void EveryWordMustAppear_InAnyText()
        {
            Assert.IsTrue(StudioTextFilter.Matches("brush radius", "Brush", "Change the radius"));
            Assert.IsFalse(StudioTextFilter.Matches("brush erase", "Brush", "Change the radius"));
        }

        [Test]
        public void NoTexts_MatchesNothing_WhenThereIsAQuery()
        {
            Assert.IsFalse(StudioTextFilter.Matches("a", (string[])null));
            Assert.IsFalse(StudioTextFilter.Matches("a", string.Empty, null));
        }
    }
}
