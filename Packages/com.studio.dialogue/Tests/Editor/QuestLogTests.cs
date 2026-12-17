using NUnit.Framework;
using Studio.Runtime.Dialogue;

namespace Studio.Editor.Modules.Dialogue.Tests
{
    public sealed class QuestLogTests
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

        private static QuestObjective Manual(string id, int required = 1, bool optional = false)
        {
            return new QuestObjective(id, id, QuestObjectiveKind.Manual, string.Empty, required, optional);
        }

        [Test]
        public void Start_MakesTheQuestActive_AndOnlyOnce()
        {
            var quest = _data.Quest("q", true, Manual("a", 2));
            var log = _data.Log(quest);
            var started = 0;
            log.QuestStarted += _ => started++;

            Assert.AreEqual(QuestState.NotStarted, log.GetState("q"));
            Assert.IsTrue(log.Start("q"));
            Assert.IsFalse(log.Start("q"));

            Assert.AreEqual(QuestState.Active, log.GetState("q"));
            Assert.AreEqual(1, started);
        }

        [Test]
        public void Start_RefusesAnUnknownQuest()
        {
            Assert.IsFalse(_data.Log().Start("nope"));
        }

        [Test]
        public void Advance_StopsAtWhatTheObjectiveRequires()
        {
            var log = _data.Log(_data.Quest("q", false, Manual("a", 3)));
            log.Start("q");

            Assert.IsTrue(log.Advance("q", "a", 2));
            Assert.IsTrue(log.Advance("q", "a", 5));
            Assert.IsFalse(log.Advance("q", "a", 1), "There is nothing left to add.");

            Assert.AreEqual(3, log.GetProgress("q", "a"));
            Assert.IsTrue(log.IsObjectiveDone("q", "a"));
        }

        [Test]
        public void Advance_IgnoresAQuestThatIsNotActive()
        {
            var log = _data.Log(_data.Quest("q", true, Manual("a")));

            Assert.IsFalse(log.Advance("q", "a"));
            Assert.AreEqual(0, log.GetProgress("q", "a"));
        }

        [Test]
        public void AutoComplete_FinishesTheQuestWhenTheLastRequiredObjectiveIsDone()
        {
            var log = _data.Log(_data.Quest("q", true, Manual("a"), Manual("b", 1, true)));
            var completed = string.Empty;
            log.QuestCompleted += id => completed = id;
            log.Start("q");

            log.Advance("q", "a");

            Assert.AreEqual(QuestState.Completed, log.GetState("q"));
            Assert.AreEqual("q", completed);
        }

        [Test]
        public void WithoutAutoComplete_TheQuestWaitsToBeHandedIn()
        {
            var log = _data.Log(_data.Quest("q", false, Manual("a")));
            log.Start("q");
            log.Advance("q", "a");

            Assert.AreEqual(QuestState.Active, log.GetState("q"));
            Assert.IsTrue(log.IsReady("q"));
            Assert.IsTrue(log.Complete("q"));
            Assert.AreEqual(QuestState.Completed, log.GetState("q"));
        }

        [Test]
        public void Complete_NeedsTheObjectivesUnlessForced()
        {
            var log = _data.Log(_data.Quest("q", false, Manual("a")));
            log.Start("q");

            Assert.IsFalse(log.IsReady("q"));
            Assert.IsFalse(log.Complete("q"));
            Assert.IsTrue(log.Complete("q", true));
        }

        [Test]
        public void Report_AdvancesTheCounterObjectivesThatTargetTheEvent()
        {
            var counter = new QuestObjective("kills", "Kill wolves", QuestObjectiveKind.Counter, "Wolf-Killed", 3);
            var log = _data.Log(_data.Quest("q", false, counter));
            log.Start("q");

            log.Report("wolf-killed", 2);
            log.Report("something-else", 5);

            Assert.AreEqual(2, log.GetProgress("q", "kills"), "Event names do not depend on case.");
        }

        [Test]
        public void SyncCollect_RaisesTheProgressFromTheInventory_AndNeverLowersIt()
        {
            var collect = new QuestObjective("keys", "Find keys", QuestObjectiveKind.Collect, "red-key", 2);
            var log = _data.Log(_data.Quest("q", false, collect));
            log.Start("q");

            log.SyncCollect(item => item == "red-key" ? 1 : 0);
            Assert.AreEqual(1, log.GetProgress("q", "keys"));

            log.SyncCollect(item => 7);
            Assert.AreEqual(2, log.GetProgress("q", "keys"), "It is capped at what is required.");

            log.SyncCollect(item => 0);
            Assert.AreEqual(2, log.GetProgress("q", "keys"), "Spending the items does not undo it.");
        }

        [Test]
        public void Fail_ThenStart_RestartsFromZero()
        {
            var log = _data.Log(_data.Quest("q", false, Manual("a", 2)));
            log.Start("q");
            log.Advance("q", "a");

            Assert.IsTrue(log.Fail("q"));
            Assert.AreEqual(QuestState.Failed, log.GetState("q"));
            Assert.IsTrue(log.Start("q"));
            Assert.AreEqual(0, log.GetProgress("q", "a"));
        }

        [Test]
        public void ActiveQuestIds_KeepTheOrderTheyWereStarted()
        {
            var log = _data.Log(_data.Quest("b", false, Manual("a")), _data.Quest("a", false, Manual("a")), _data.Quest("c", false, Manual("a")));
            log.Start("b");
            log.Start("a");
            log.Start("c");
            log.Complete("a", true);

            CollectionAssert.AreEqual(new[] { "b", "c" }, log.ActiveQuestIds);
        }

        [Test]
        public void Flags_AreSetAndCleared()
        {
            var log = _data.Log();
            var changes = 0;
            log.Changed += () => changes++;

            Assert.IsTrue(log.SetFlag("met-the-king"));
            Assert.IsFalse(log.SetFlag("met-the-king"));
            Assert.IsTrue(log.HasFlag("met-the-king"));
            Assert.IsTrue(log.ClearFlag("met-the-king"));
            Assert.IsFalse(log.HasFlag("met-the-king"));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Snapshot_RestoresQuestsProgressAndFlags()
        {
            var quest = _data.Quest("q", false, Manual("a", 3));
            var source = _data.Log(quest);
            source.Start("q");
            source.Advance("q", "a", 2);
            source.SetFlag("f");

            var target = _data.Log(quest);
            var dropped = target.Restore(source.ToSnapshot());

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(QuestState.Active, target.GetState("q"));
            Assert.AreEqual(2, target.GetProgress("q", "a"));
            Assert.IsTrue(target.HasFlag("f"));
        }

        [Test]
        public void Restore_DropsWhatNoLongerExists_AndClampsProgress()
        {
            var old = _data.Quest("q", false, Manual("a", 5), Manual("gone", 1));
            var source = _data.Log(old, _data.Quest("removed", false, Manual("x")));
            source.Start("q");
            source.Advance("q", "a", 5);
            source.Advance("q", "gone");
            source.Start("removed");

            var current = _data.Quest("q", false, Manual("a", 2));
            var target = _data.Log(current);
            var dropped = target.Restore(source.ToSnapshot());

            Assert.AreEqual(2, dropped, "One quest and one objective no longer exist.");
            Assert.AreEqual(2, target.GetProgress("q", "a"), "Progress is clamped to the new requirement.");
            Assert.AreEqual(QuestState.NotStarted, target.GetState("removed"));
        }

        [Test]
        public void Reset_ForgetsEverything()
        {
            var log = _data.Log(_data.Quest("q", false, Manual("a")));
            log.Start("q");
            log.SetFlag("f");

            log.Reset();

            Assert.AreEqual(QuestState.NotStarted, log.GetState("q"));
            Assert.IsFalse(log.HasFlag("f"));
        }
    }
}
