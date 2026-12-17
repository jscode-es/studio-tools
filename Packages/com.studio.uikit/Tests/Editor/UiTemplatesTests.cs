using System.Collections.Generic;
using System.Xml;
using NUnit.Framework;

namespace Studio.Editor.Modules.UiKit.Tests
{
    public sealed class UiTemplatesTests
    {
        [Test]
        public void Templates_HaveUniqueIds()
        {
            var ids = new HashSet<string>();
            foreach (var template in UiTemplates.All)
            {
                Assert.IsTrue(ids.Add(template.Id), $"Duplicated template '{template.Id}'.");
                Assert.AreSame(template, UiTemplates.Find(template.Id));
            }

            Assert.IsNull(UiTemplates.Find("nope"));
            Assert.IsNull(UiTemplates.Find(null));
        }

        [Test]
        public void EveryTemplate_RendersWellFormedXml()
        {
            foreach (var template in UiTemplates.All)
            {
                var document = new XmlDocument();
                Assert.DoesNotThrow(() => document.LoadXml(UiTemplates.Render(template, "Title")), template.Id);
                Assert.AreEqual("UXML", document.DocumentElement.LocalName, template.Id);
            }
        }

        [Test]
        public void EveryTemplate_ReferencesBothStyleSheetsInOrder()
        {
            foreach (var template in UiTemplates.All)
            {
                var uxml = UiTemplates.Render(template, "Title");
                var kit = uxml.IndexOf(UiTemplates.KitStylePath, System.StringComparison.Ordinal);
                var overrides = uxml.IndexOf(UiTemplates.OverridesStylePath, System.StringComparison.Ordinal);

                Assert.GreaterOrEqual(kit, 0, template.Id);
                Assert.Greater(overrides, kit, $"The overrides must come after the kit in '{template.Id}'.");
            }
        }

        [Test]
        public void BoundNames_ExistInTheUxml()
        {
            foreach (var template in UiTemplates.All)
            {
                var uxml = UiTemplates.Render(template, "Title");
                foreach (var name in Join(template.Buttons, template.Sliders, template.Toggles))
                {
                    StringAssert.Contains("name=\"" + name + "\"", uxml, $"'{name}' is bound but missing in '{template.Id}'.");
                }
            }
        }

        [Test]
        public void DefaultFocus_PointsToAnExistingElement()
        {
            foreach (var template in UiTemplates.All)
            {
                if (template.DefaultFocus == null)
                {
                    continue;
                }

                StringAssert.Contains("name=\"" + template.DefaultFocus + "\"", UiTemplates.Render(template, "Title"), template.Id);
            }
        }

        [Test]
        public void Render_EscapesTheTitle()
        {
            var template = UiTemplates.Find("main-menu");

            var uxml = UiTemplates.Render(template, "Fish & <Chips>");

            StringAssert.Contains("Fish &amp; &lt;Chips&gt;", uxml);
            Assert.DoesNotThrow(() => new XmlDocument().LoadXml(uxml));
        }

        [Test]
        public void Render_WithoutTitle_UsesTheTemplateName()
        {
            var template = UiTemplates.Find("pause");

            StringAssert.Contains("text=\"Pause menu\"", UiTemplates.Render(template, "  "));
        }

        [Test]
        public void Pause_StartsHiddenAndPausesTime()
        {
            var pause = UiTemplates.Find("pause");

            Assert.IsTrue(pause.StartHidden);
            Assert.IsTrue(pause.PauseTime);
            Assert.IsFalse(UiTemplates.Find("main-menu").PauseTime);
        }

        [TestCase("Main Menu!", "MainMenu")]
        [TestCase("pause", "Pause")]
        [TestCase("game over", "GameOver")]
        [TestCase("  options  ", "Options")]
        [TestCase("2nd", "Screen2nd")]
        [TestCase("../evil", "Evil")]
        [TestCase("???", "")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void SanitizeName_ProducesASafeIdentifier(string input, string expected)
        {
            Assert.AreEqual(expected, UiTemplates.SanitizeName(input));
        }

        private static IEnumerable<string> Join(params string[][] lists)
        {
            foreach (var list in lists)
            {
                foreach (var item in list)
                {
                    yield return item;
                }
            }
        }
    }
}
