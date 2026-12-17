using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.Dialogue;

namespace Studio.Editor.Modules.Dialogue.Tests
{
    public sealed class DialogueValidatorTests
    {
        private TestData _data;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
        }

        [TearDown]
        public void TearDown()
        {
            _data.Dispose();
        }

        private static QuestObjective Manual(string id)
        {
            return new QuestObjective(id, id, QuestObjectiveKind.Manual, string.Empty, 1);
        }

        private static DialogueReport Check(IReadOnlyList<DialogueGraph> graphs, IReadOnlyList<QuestDefinition> quests = null, ISet<string> items = null)
        {
            return DialogueValidator.Analyze(graphs, quests, items);
        }

        private static bool Has(DialogueReport report, DialogueSeverity severity, string text)
        {
            return report.Findings.Any(finding => finding.Severity == severity && finding.Message.Contains(text));
        }

        [Test]
        public void ACorrectDialogue_HasNoProblems()
        {
            var graph = _data.Graph(
                "hello",
                TestData.Line("a", "Hi", "c"),
                TestData.Choice("c", "Well?", TestData.Answer("Bye", string.Empty)));

            var report = Check(new[] { graph });

            Assert.AreEqual(0, report.Count(DialogueSeverity.Error));
            Assert.AreEqual(0, report.Count(DialogueSeverity.Warning));
        }

        [Test]
        public void ALinkToAMissingNode_IsAnError()
        {
            var report = Check(new[] { _data.Graph("d", TestData.Line("a", "Hi", "nowhere")) });

            Assert.IsTrue(Has(report, DialogueSeverity.Error, "'nowhere'"));
        }

        [Test]
        public void ANodeNothingLeadsTo_IsAWarning()
        {
            var report = Check(new[] { _data.Graph("d", TestData.Line("a", "Hi", string.Empty), TestData.Line("orphan", "Lost", string.Empty)) });

            Assert.IsTrue(Has(report, DialogueSeverity.Warning, "never reached"));
        }

        [Test]
        public void ADialogueThatCanNeverEnd_IsAnError()
        {
            var report = Check(new[] { _data.Graph("d", TestData.Line("a", "One", "b"), TestData.Line("b", "Two", "a")) });

            Assert.IsTrue(Has(report, DialogueSeverity.Error, "can never end"));
        }

        [Test]
        public void BranchesThatLoopWithoutShowingAnything_AreAnError()
        {
            var report = Check(new[] { _data.Graph("d", TestData.Branch("a", "b", "b"), TestData.Branch("b", "a", "a")) });

            Assert.IsTrue(Has(report, DialogueSeverity.Error, "get stuck"));
        }

        [Test]
        public void DuplicateNodeIds_AndAMissingStart_AreErrors()
        {
            var duplicated = _data.Graph("d", TestData.Line("a", "One", string.Empty), TestData.Line("a", "Two", string.Empty));
            var noStart = _data.Graph("e", TestData.Line("a", "One", string.Empty));
            noStart.Configure("e", "e", "missing", new[] { TestData.Line("a", "One", string.Empty) });

            Assert.IsTrue(Has(Check(new[] { duplicated }), DialogueSeverity.Error, "same id"));
            Assert.IsTrue(Has(Check(new[] { noStart }), DialogueSeverity.Error, "start node 'missing'"));
        }

        [Test]
        public void ADialogueWithoutAValidId_IsAnError_AndTwoWithTheSameIdToo()
        {
            var noId = _data.Graph(string.Empty, TestData.Line("a", "Hi", string.Empty));
            var badId = _data.Graph("Has Spaces", TestData.Line("a", "Hi", string.Empty));
            var one = _data.Graph("same", TestData.Line("a", "Hi", string.Empty));
            var two = _data.Graph("same", TestData.Line("a", "Hi", string.Empty));

            Assert.IsTrue(Has(Check(new[] { noId }), DialogueSeverity.Error, "no id"));
            Assert.IsTrue(Has(Check(new[] { badId }), DialogueSeverity.Error, "cannot be typed"));
            Assert.IsTrue(Has(Check(new[] { one, two }), DialogueSeverity.Error, "another dialogue"));
        }

        [Test]
        public void AnEmptyChoiceAndAnEmptyLine_AreReported()
        {
            var report = Check(new[]
            {
                _data.Graph("d", TestData.Line("a", string.Empty, "c"), TestData.Choice("c", "Well?"))
            });

            Assert.IsTrue(Has(report, DialogueSeverity.Warning, "says nothing"));
            Assert.IsTrue(Has(report, DialogueSeverity.Error, "no answers"));
        }

        [Test]
        public void ActionsAndConditions_MustPointToQuestsAndObjectivesThatExist()
        {
            var quest = _data.Quest("find-key", true, Manual("search"));
            var graph = _data.Graph(
                "d",
                TestData.Line(
                    "a",
                    "Hi",
                    string.Empty,
                    string.Empty,
                    new[]
                    {
                        new DialogueAction(DialogueActionKind.StartQuest, "find-key"),
                        new DialogueAction(DialogueActionKind.StartQuest, "ghost"),
                        new DialogueAction(DialogueActionKind.AdvanceObjective, "find-key", "search"),
                        new DialogueAction(DialogueActionKind.AdvanceObjective, "find-key", "typo"),
                        new DialogueAction(DialogueActionKind.SetFlag, string.Empty)
                    }));

            var report = Check(new[] { graph }, new[] { quest });

            Assert.IsTrue(Has(report, DialogueSeverity.Error, "no quest 'ghost'"));
            Assert.IsTrue(Has(report, DialogueSeverity.Error, "no objective 'typo'"));
            Assert.IsTrue(Has(report, DialogueSeverity.Error, "no flag name"));
            Assert.AreEqual(3, report.Count(DialogueSeverity.Error));
        }

        [Test]
        public void Items_AreOnlyCheckedWhenThereIsAnItemDatabase()
        {
            var graph = _data.Graph(
                "d",
                TestData.Line("a", "Hi", string.Empty, string.Empty, new[] { new DialogueAction(DialogueActionKind.GiveItem, "sword") }));

            Assert.AreEqual(0, Check(new[] { graph }).Count(DialogueSeverity.Warning));
            Assert.IsTrue(Has(Check(new[] { graph }, null, new HashSet<string> { "shield" }), DialogueSeverity.Warning, "no item 'sword'"));
            Assert.AreEqual(0, Check(new[] { graph }, null, new HashSet<string> { "sword" }).Count(DialogueSeverity.Warning));
        }

        [Test]
        public void AKeyWithoutATable_IsAWarning()
        {
            var node = new DialogueNode("a", DialogueNodeType.Line).Configure(string.Empty, "Hi", string.Empty);
            node.SetTextKey("hello");

            var report = Check(new[] { _data.Graph("d", node) });

            Assert.IsTrue(Has(report, DialogueSeverity.Warning, "Localization Table"));
        }

        [Test]
        public void Quests_NeedIdsObjectivesAndTargets()
        {
            var noObjectives = _data.Quest("empty", true);
            var duplicated = _data.Quest("dup", true, Manual("a"), Manual("a"));
            var badCollect = _data.Quest("collect", true, new QuestObjective("keys", "Keys", QuestObjectiveKind.Collect, string.Empty, 2));
            var noId = _data.Quest(string.Empty, true, Manual("a"));
            var allOptional = _data.Quest("optional", true, new QuestObjective("a", "A", QuestObjectiveKind.Manual, string.Empty, 1, true));

            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { noObjectives }), DialogueSeverity.Warning, "no objectives"));
            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { duplicated }), DialogueSeverity.Error, "same id"));
            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { badCollect }), DialogueSeverity.Error, "id of the item"));
            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { noId }), DialogueSeverity.Error, "no id"));
            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { allOptional }), DialogueSeverity.Warning, "optional"));
        }

        [Test]
        public void TwoQuestsWithTheSameId_AreAnError()
        {
            var one = _data.Quest("same", true, Manual("a"));
            var two = _data.Quest("same", true, Manual("a"));

            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { one, two }), DialogueSeverity.Error, "another quest"));
        }

        [Test]
        public void RewardsWithAnUnknownItem_AreAWarning()
        {
            var quest = _data.QuestWithRewards("q", new[] { new QuestReward("gold", 5) }, Manual("a"));

            Assert.IsTrue(Has(Check(new DialogueGraph[0], new[] { quest }, new HashSet<string> { "silver" }), DialogueSeverity.Warning, "no item 'gold'"));
        }

        [Test]
        public void Summary_CountsWhatWasChecked()
        {
            var report = Check(new[] { _data.Graph("d", TestData.Line("a", "Hi", string.Empty)) }, new[] { _data.Quest("q", true, Manual("a")) });

            StringAssert.Contains("1 dialogue and 1 quest", report.Summary());
        }
    }

    public sealed class DialogueOutlineTests
    {
        private TestData _data;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
        }

        [TearDown]
        public void TearDown()
        {
            _data.Dispose();
        }

        [Test]
        public void Outline_ShowsNodesAnswersAndWhereTheyGo()
        {
            var graph = _data.Graph(
                "d",
                TestData.Line("a", "Hello", "c", "Mara"),
                TestData.Choice("c", "Well?", TestData.Answer("Yes", "end"), TestData.Answer("No", string.Empty)),
                TestData.End("end"));

            var text = DialogueOutline.Build(graph);

            StringAssert.Contains("[a] Mara: \"Hello\" -> c", text);
            StringAssert.Contains("- \"Yes\" -> end", text);
            StringAssert.Contains("- \"No\" -> end", text);
            StringAssert.Contains("[end] end", text);
        }

        [Test]
        public void Outline_StopsAtTheLimit_AndSurvivesLoops()
        {
            var graph = _data.Graph("d", TestData.Line("a", "One", "b"), TestData.Line("b", "Two", "a"));

            var text = DialogueOutline.Build(graph, 1);

            StringAssert.Contains("[a]", text);
            StringAssert.DoesNotContain("[b]", text);
            StringAssert.EndsWith("...", text);
            Assert.IsNotEmpty(DialogueOutline.Build(graph));
        }
    }

    public sealed class DialogueIdRulesTests
    {
        [TestCase("innkeeper", true)]
        [TestCase("find-the.key_2", true)]
        [TestCase("", false)]
        [TestCase("Upper", false)]
        [TestCase("has space", false)]
        [TestCase("-leading", false)]
        public void IsValid_FollowsTheRules(string id, bool expected)
        {
            Assert.AreEqual(expected, DialogueIdRules.IsValid(id));
        }

        [Test]
        public void IsValid_RefusesIdsThatAreTooLong()
        {
            Assert.IsFalse(DialogueIdRules.IsValid(new string('a', DialogueIdRules.MaxLength + 1)));
            Assert.IsTrue(DialogueIdRules.IsValid(new string('a', DialogueIdRules.MaxLength)));
        }

        [Test]
        public void Normalise_LowersCaseAndTurnsSpacesIntoDashes()
        {
            Assert.AreEqual("find-the-key", DialogueIdRules.Normalise("  Find The Key "));
            Assert.AreEqual(string.Empty, DialogueIdRules.Normalise("   "));
        }
    }
}
