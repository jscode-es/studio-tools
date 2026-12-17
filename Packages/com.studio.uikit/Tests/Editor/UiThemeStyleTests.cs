using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.UiKit.Tests
{
    public sealed class UiThemeStyleTests
    {
        [Test]
        public void IsValidValue_AcceptsColoursAndLengths()
        {
            Assert.IsTrue(UiThemeStyle.IsValidValue(UiTokenKind.Color, "#3B82F6"));
            Assert.IsTrue(UiThemeStyle.IsValidValue(UiTokenKind.Color, "#000000a0"));
            Assert.IsTrue(UiThemeStyle.IsValidValue(UiTokenKind.Length, "16px"));
            Assert.IsTrue(UiThemeStyle.IsValidValue(UiTokenKind.Length, "1.5px"));
        }

        [TestCase(UiTokenKind.Color, "red")]
        [TestCase(UiTokenKind.Color, "#FFF")]
        [TestCase(UiTokenKind.Color, "#12345G")]
        [TestCase(UiTokenKind.Color, "")]
        [TestCase(UiTokenKind.Length, "16")]
        [TestCase(UiTokenKind.Length, "-4px")]
        [TestCase(UiTokenKind.Length, "1em")]
        [TestCase(UiTokenKind.Length, null)]
        public void IsValidValue_RejectsMalformedValues(UiTokenKind kind, string value)
        {
            Assert.IsFalse(UiThemeStyle.IsValidValue(kind, value));
        }

        [Test]
        public void Tokens_AreUniqueAndTheirDefaultsAreValid()
        {
            var names = new HashSet<string>();
            foreach (var token in UiThemeTokens.All)
            {
                Assert.IsTrue(names.Add(token.Name), $"Duplicated token '{token.Name}'.");
                Assert.IsTrue(UiThemeStyle.IsValidValue(token.Kind, token.DefaultValue), $"Invalid default for '{token.Name}'.");
            }
        }

        [Test]
        public void Effective_DropsDefaultsUnknownAndInvalidValues()
        {
            var values = new Dictionary<string, string>
            {
                { "color-primary", "#FF0000" },
                { "color-danger", "#dc2626" },
                { "space-md", "20px" },
                { "space-lg", "big" },
                { "not-a-token", "#000000" },
            };

            var effective = UiThemeStyle.Effective(values);

            Assert.AreEqual(2, effective.Count);
            Assert.AreEqual("color-primary", effective[0].Key);
            Assert.AreEqual("space-md", effective[1].Key);
        }

        [Test]
        public void BuildBlock_WithoutOverrides_IsAnEmptyValidBlock()
        {
            var block = UiThemeStyle.BuildBlock(new Dictionary<string, string>());

            StringAssert.Contains(UiThemeStyle.BeginMarker, block);
            StringAssert.Contains(UiThemeStyle.EndMarker, block);
            Assert.AreEqual(0, UiThemeStyle.Parse(block).Count);
        }

        [Test]
        public void WriteThenParse_RoundTrips()
        {
            var values = new Dictionary<string, string>
            {
                { "color-primary", "#FF0000" },
                { "color-scrim", "#00000080" },
                { "radius-md", "12px" },
            };

            var parsed = UiThemeStyle.Parse(UiThemeStyle.BuildBlock(values));

            Assert.AreEqual(3, parsed.Count);
            Assert.AreEqual("#FF0000", parsed["color-primary"]);
            Assert.AreEqual("#00000080", parsed["color-scrim"]);
            Assert.AreEqual("12px", parsed["radius-md"]);
        }

        [Test]
        public void Parse_IgnoresVariablesOutsideTheMarkers()
        {
            var text = ":root { --sk-color-primary: #111111; }\n"
                       + UiThemeStyle.BeginMarker + "\n:root { --sk-color-danger: #222222; }\n" + UiThemeStyle.EndMarker + "\n";

            var parsed = UiThemeStyle.Parse(text);

            Assert.AreEqual(1, parsed.Count);
            Assert.AreEqual("#222222", parsed["color-danger"]);
        }

        [Test]
        public void Parse_WithoutMarkersOrWithEmptyText_ReturnsNothing()
        {
            Assert.AreEqual(0, UiThemeStyle.Parse(null).Count);
            Assert.AreEqual(0, UiThemeStyle.Parse(string.Empty).Count);
            Assert.AreEqual(0, UiThemeStyle.Parse(":root { --sk-color-primary: #111111; }").Count);
        }

        [Test]
        public void Merge_ReplacesTheBlockAndKeepsTheTeamsOwnStyles()
        {
            var first = UiThemeStyle.Merge(".mine { color: red; }\n", new Dictionary<string, string> { { "color-primary", "#FF0000" } });
            var second = UiThemeStyle.Merge(first, new Dictionary<string, string> { { "space-md", "20px" } });

            StringAssert.Contains(".mine { color: red; }", second);
            var parsed = UiThemeStyle.Parse(second);
            Assert.AreEqual(1, parsed.Count);
            Assert.AreEqual("20px", parsed["space-md"]);
            Assert.AreEqual(1, CountOccurrences(second, UiThemeStyle.BeginMarker));
        }

        [Test]
        public void Merge_KeepsTextWrittenAfterTheBlock()
        {
            var block = UiThemeStyle.BuildBlock(new Dictionary<string, string> { { "color-primary", "#FF0000" } });
            var existing = ".before {}\n" + block + ".after { color: blue; }\n";

            var merged = UiThemeStyle.Merge(existing, new Dictionary<string, string>());

            StringAssert.Contains(".before {}", merged);
            StringAssert.Contains(".after { color: blue; }", merged);
            Assert.AreEqual(0, UiThemeStyle.Parse(merged).Count);
        }

        [Test]
        public void Merge_IntoEmptyText_ReturnsJustTheBlock()
        {
            var merged = UiThemeStyle.Merge(string.Empty, new Dictionary<string, string> { { "space-xs", "6px" } });

            Assert.AreEqual("6px", UiThemeStyle.Parse(merged)["space-xs"]);
        }

        [Test]
        public void Merge_IsStableWhenAppliedTwice()
        {
            var values = new Dictionary<string, string> { { "color-primary", "#FF0000" }, { "radius-sm", "6px" } };
            var once = UiThemeStyle.Merge(".mine {}\n", values);
            var twice = UiThemeStyle.Merge(once, values);

            Assert.AreEqual(once, twice);
        }

        private static int CountOccurrences(string text, string value)
        {
            var count = 0;
            var index = 0;
            while ((index = text.IndexOf(value, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }
    }
}
