using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Dialogue;

namespace Studio.Editor.Modules.Dialogue.Tests
{
    public sealed class DialogueSessionTests
    {
        private sealed class FakeContext : IDialogueContext
        {
            public readonly HashSet<string> Flags = new HashSet<string>();
            public readonly List<string> Executed = new List<string>();

            public bool Evaluate(DialogueCondition condition)
            {
                switch (condition.Kind)
                {
                    case DialogueConditionKind.FlagSet:
                        return Flags.Contains(condition.Key);
                    case DialogueConditionKind.FlagNotSet:
                        return !Flags.Contains(condition.Key);
                    default:
                        return false;
                }
            }

            public void Execute(DialogueAction action)
            {
                Executed.Add(action.Kind + ":" + action.Key);
                if (action.Kind == DialogueActionKind.SetFlag)
                {
                    Flags.Add(action.Key);
                }
            }

            public string Text(string table, string key, string fallback)
            {
                return string.IsNullOrEmpty(key) ? fallback : table + "/" + key;
            }
        }

        private TestData _data;
        private FakeContext _context;

        [SetUp]
        public void SetUp()
        {
            _data = new TestData();
            _context = new FakeContext();
        }

        [TearDown]
        public void TearDown()
        {
            _data.Dispose();
        }

        private DialogueSession Run(params DialogueNode[] nodes)
        {
            var session = new DialogueSession(_data.Graph("test", nodes), _context);
            session.Start();
            return session;
        }

        private static DialogueCondition Flag(string name) => new DialogueCondition(DialogueConditionKind.FlagSet, name);

        private static DialogueAction Do(DialogueActionKind kind, string key) => new DialogueAction(kind, key);

        [Test]
        public void Lines_ShowSpeakerAndText_AndAdvanceUntilTheEnd()
        {
            var session = Run(TestData.Line("a", "Hello", "b", "Mara"), TestData.Line("b", "Bye", string.Empty));

            Assert.IsTrue(session.IsRunning);
            Assert.AreEqual("a", session.Current.NodeId);
            Assert.AreEqual("Mara", session.Current.Speaker);
            Assert.AreEqual("Hello", session.Current.Text);
            Assert.IsTrue(session.Current.HasNext);

            session.Advance();
            Assert.AreEqual("b", session.Current.NodeId);
            Assert.IsFalse(session.Current.HasNext, "The last line can say Close instead of Next.");

            session.Advance();
            Assert.IsFalse(session.IsRunning);
            Assert.IsNull(session.Problem);
            Assert.IsNull(session.Current);
        }

        [Test]
        public void Choice_RoutesToTheAnswerThatWasPicked()
        {
            var session = Run(
                TestData.Choice("c", "Well?", TestData.Answer("Yes", "yes"), TestData.Answer("No", "no")),
                TestData.Line("yes", "Good", string.Empty),
                TestData.Line("no", "Pity", string.Empty));

            Assert.AreEqual(DialogueStepKind.Choice, session.Current.Kind);
            Assert.AreEqual(2, session.Current.Choices.Count);

            session.Choose(1);

            Assert.AreEqual("no", session.Current.NodeId);
        }

        [Test]
        public void Choice_HidesWhatIsNotAvailable_AndKeepsTheOriginalIndex()
        {
            var session = Run(
                TestData.Choice(
                    "c",
                    "Well?",
                    TestData.Answer("Secret", "secret", true, new[] { Flag("knows") }),
                    TestData.Answer("Open", "open")),
                TestData.Line("secret", "Shh", string.Empty),
                TestData.Line("open", "Hi", string.Empty));

            Assert.AreEqual(1, session.Current.Choices.Count);
            Assert.AreEqual(1, session.Current.Choices[0].Index);

            session.Choose(0);

            Assert.AreEqual("open", session.Current.NodeId);
        }

        [Test]
        public void Choice_ShowsADisabledAnswerThatCannotBePicked()
        {
            var session = Run(
                TestData.Choice(
                    "c",
                    "Well?",
                    TestData.Answer("Locked", "locked", false, new[] { Flag("key") }),
                    TestData.Answer("Open", "open")),
                TestData.Line("locked", "No", string.Empty),
                TestData.Line("open", "Yes", string.Empty));

            Assert.AreEqual(2, session.Current.Choices.Count);
            Assert.IsFalse(session.Current.Choices[0].Enabled);

            session.Choose(0);

            Assert.AreEqual("c", session.Current.NodeId, "A disabled answer does nothing.");
        }

        [Test]
        public void Choice_AvailableWhenItsConditionHolds()
        {
            _context.Flags.Add("knows");
            var session = Run(
                TestData.Choice("c", "Well?", TestData.Answer("Secret", "secret", true, new[] { Flag("knows") })),
                TestData.Line("secret", "Shh", string.Empty));

            Assert.AreEqual(1, session.Current.Choices.Count);
            Assert.IsTrue(session.Current.Choices[0].Enabled);
        }

        [Test]
        public void Branch_GoesWhereTheConditionsSay()
        {
            var nodes = new[]
            {
                TestData.Branch("b", "yes", "no", Flag("met")),
                TestData.Line("yes", "Again!", string.Empty),
                TestData.Line("no", "Hello", string.Empty)
            };

            Assert.AreEqual("no", Run(nodes).Current.NodeId);

            _context.Flags.Add("met");
            Assert.AreEqual("yes", Run(nodes).Current.NodeId);
        }

        [Test]
        public void Actions_RunWhenTheNodeIsReached_AndWhenAnAnswerIsPicked()
        {
            var session = Run(
                TestData.Line("a", "One", "c", string.Empty, new[] { Do(DialogueActionKind.SetFlag, "seen") }),
                TestData.Choice("c", "Two", TestData.Answer("Go", "end", true, null, new[] { Do(DialogueActionKind.StartQuest, "q") })),
                TestData.End("end", new[] { Do(DialogueActionKind.RaiseEvent, "done") }));

            CollectionAssert.AreEqual(new[] { "SetFlag:seen" }, _context.Executed);

            session.Advance();
            session.Choose(0);

            CollectionAssert.AreEqual(new[] { "SetFlag:seen", "StartQuest:q", "RaiseEvent:done" }, _context.Executed);
            Assert.IsFalse(session.IsRunning);
        }

        [Test]
        public void ActionNode_RunsAndContinuesWithoutShowingAnything()
        {
            var session = Run(
                TestData.Act("act", "line", Do(DialogueActionKind.SetFlag, "x")),
                TestData.Line("line", "After", string.Empty));

            Assert.AreEqual("line", session.Current.NodeId);
            CollectionAssert.AreEqual(new[] { "SetFlag:x" }, _context.Executed);
        }

        [Test]
        public void EndNode_EndsTheDialogue()
        {
            var session = Run(TestData.Line("a", "Bye", "end"), TestData.End("end"));

            session.Advance();

            Assert.IsFalse(session.IsRunning);
            Assert.IsNull(session.Problem);
        }

        [Test]
        public void MissingNode_EndsWithAProblem()
        {
            var session = Run(TestData.Line("a", "Hi", "nowhere"));

            session.Advance();

            Assert.IsFalse(session.IsRunning);
            StringAssert.Contains("nowhere", session.Problem);
        }

        [Test]
        public void SilentLoop_EndsWithAProblemInsteadOfHanging()
        {
            var session = Run(TestData.Branch("a", "b", "b"), TestData.Branch("b", "a", "a"));

            Assert.IsFalse(session.IsRunning);
            Assert.IsNotNull(session.Problem);
        }

        [Test]
        public void ChoiceWithoutAnswers_EndsWithAProblem()
        {
            var session = Run(TestData.Choice("c", "Well?"));

            Assert.IsFalse(session.IsRunning);
            Assert.IsNotNull(session.Problem);
        }

        [Test]
        public void Cancel_EndsAtOnce()
        {
            var session = Run(TestData.Line("a", "Hi", "a"));
            var ended = 0;
            session.Ended += () => ended++;

            session.Cancel();
            session.Cancel();

            Assert.IsFalse(session.IsRunning);
            Assert.AreEqual(1, ended);
        }

        [Test]
        public void Text_UsesTheKeyAndTheTableOfTheDialogue()
        {
            var graph = _data.Graph("test", new[] { TestData.Line("a", "Fallback", string.Empty) });
            var node = new DialogueNode("a", DialogueNodeType.Line).Configure(string.Empty, "Fallback", string.Empty);
            node.SetTextKey("greeting");
            graph.Configure("test", "test", "a", new[] { node }, "Story");
            var session = new DialogueSession(graph, _context);

            session.Start();

            Assert.AreEqual("Story/greeting", session.Current.Text);
        }

        [Test]
        public void Events_AreRaisedForEveryStepAndForTheEnd()
        {
            var session = new DialogueSession(_data.Graph("test", TestData.Line("a", "One", "b"), TestData.Line("b", "Two", string.Empty)), _context);
            var steps = 0;
            var ended = 0;
            session.StepChanged += _ => steps++;
            session.Ended += () => ended++;

            session.Start();
            session.Advance();
            session.Advance();

            Assert.AreEqual(2, steps);
            Assert.AreEqual(1, ended);
        }

        [Test]
        public void WithoutAGraph_EndsAtOnce()
        {
            var session = new DialogueSession(null, _context);

            session.Start();

            Assert.IsFalse(session.IsRunning);
            Assert.IsNotNull(session.Problem);
        }
    }
}
