using NUnit.Framework;
using Studio.Editor.UI;
using UnityEngine.UIElements;

namespace Studio.Editor.Tests
{
    public sealed class StudioSectionsTests
    {
        private static VisualElement Build(out Foldout audio, out Foldout build)
        {
            var host = new VisualElement();
            audio = new Foldout { text = "Audio", value = false };
            audio.Add(new Label("Master volume"));
            build = new Foldout { text = "Build", value = true };
            build.Add(new Label("Output folder"));
            build.Add(new Button { text = "Choose" });
            host.Add(audio);
            host.Add(build);
            return host;
        }

        [Test]
        public void Filter_HidesTheSectionsThatDoNotMatch()
        {
            var host = Build(out var audio, out var build);

            var shown = StudioSections.Filter(host, "volume");

            Assert.AreEqual(1, shown);
            Assert.AreEqual(DisplayStyle.Flex, audio.style.display.value);
            Assert.AreEqual(DisplayStyle.None, build.style.display.value);
        }

        [Test]
        public void Filter_OpensTheMatchingSections()
        {
            var host = Build(out var audio, out _);

            StudioSections.Filter(host, "volume");

            Assert.IsTrue(audio.value);
        }

        [Test]
        public void Filter_MatchesTheTitleAndButtons()
        {
            var host = Build(out _, out _);

            Assert.AreEqual(1, StudioSections.Filter(host, "build"));
            Assert.AreEqual(1, StudioSections.Filter(host, "choose"));
        }

        [Test]
        public void Filter_WithAnEmptyQuery_RestoresWhatTheUserHadOpen()
        {
            var host = Build(out var audio, out var build);

            StudioSections.Filter(host, "volume");
            var shown = StudioSections.Filter(host, string.Empty);

            Assert.AreEqual(2, shown);
            Assert.IsFalse(audio.value);
            Assert.IsTrue(build.value);
            Assert.AreEqual(DisplayStyle.Flex, build.style.display.value);
        }

        [Test]
        public void Filter_WithNoMatch_ShowsNothing()
        {
            var host = Build(out _, out _);

            Assert.AreEqual(0, StudioSections.Filter(host, "zzz"));
        }

        [Test]
        public void Filter_WithANullContainer_ReturnsZero()
        {
            Assert.AreEqual(0, StudioSections.Filter(null, "x"));
        }
    }
}
