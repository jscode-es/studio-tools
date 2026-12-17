using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BtExecutionTests
    {
        private const BtStatus S = BtStatus.Success;
        private const BtStatus F = BtStatus.Failure;
        private const BtStatus R = BtStatus.Running;

        [Test]
        public void Sequence_Succeeds_WhenEveryChildSucceeds()
        {
            var a = new ScriptedNode(S);
            var b = new ScriptedNode(S);
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence, a, b);

            Assert.AreEqual(BtStatus.Success, sequence.Tick(BtTestSupport.Context()));
            Assert.AreEqual(1, a.Updates);
            Assert.AreEqual(1, b.Updates);
        }

        [Test]
        public void Sequence_StopsAtTheFirstFailure()
        {
            var a = new ScriptedNode(F);
            var b = new ScriptedNode(S);
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence, a, b);

            Assert.AreEqual(BtStatus.Failure, sequence.Tick(BtTestSupport.Context()));
            Assert.AreEqual(0, b.Updates);
        }

        [Test]
        public void Sequence_ResumesAtTheRunningChild_WithoutRerunningEarlierOnes()
        {
            var a = new ScriptedNode(S);
            var b = new ScriptedNode(R, S);
            var c = new ScriptedNode(S);
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence, a, b, c);
            var context = BtTestSupport.Context();

            Assert.AreEqual(BtStatus.Running, sequence.Tick(context));
            Assert.AreEqual(BtStatus.Success, sequence.Tick(context));
            Assert.AreEqual(1, a.Updates);
            Assert.AreEqual(2, b.Updates);
            Assert.AreEqual(1, c.Updates);
        }

        [Test]
        public void Sequence_WithoutChildren_Succeeds()
        {
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence);

            Assert.AreEqual(BtStatus.Success, sequence.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Selector_StopsAtTheFirstSuccess()
        {
            var a = new ScriptedNode(F);
            var b = new ScriptedNode(S);
            var c = new ScriptedNode(S);
            var selector = new BtSelector();
            BtTestSupport.Link(selector, a, b, c);

            Assert.AreEqual(BtStatus.Success, selector.Tick(BtTestSupport.Context()));
            Assert.AreEqual(0, c.Updates);
        }

        [Test]
        public void Selector_Fails_WhenEveryChildFails()
        {
            var selector = new BtSelector();
            BtTestSupport.Link(selector, new ScriptedNode(F), new ScriptedNode(F));

            Assert.AreEqual(BtStatus.Failure, selector.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Selector_StartsOverOnTheNextRun()
        {
            var a = new ScriptedNode(F);
            var b = new ScriptedNode(S);
            var selector = new BtSelector();
            BtTestSupport.Link(selector, a, b);
            var context = BtTestSupport.Context();

            selector.Tick(context);
            selector.Tick(context);

            Assert.AreEqual(2, a.Updates);
            Assert.AreEqual(2, b.Updates);
        }

        [Test]
        public void Parallel_RequireAll_KeepsFinishedChildrenFinished()
        {
            var x = new ScriptedNode(S);
            var y = new ScriptedNode(R, S);
            var parallel = new BtParallel { Policy = BtParallelPolicy.RequireAll };
            BtTestSupport.Link(parallel, x, y);
            var context = BtTestSupport.Context();

            Assert.AreEqual(BtStatus.Running, parallel.Tick(context));
            Assert.AreEqual(BtStatus.Success, parallel.Tick(context));
            Assert.AreEqual(1, x.Updates);
            Assert.AreEqual(2, y.Updates);
        }

        [Test]
        public void Parallel_RequireAll_FailsAtOnceWhenOneFails_AndAbortsTheOthers()
        {
            var x = new ScriptedNode(F);
            var y = new ScriptedNode(R);
            var parallel = new BtParallel { Policy = BtParallelPolicy.RequireAll };
            BtTestSupport.Link(parallel, x, y);

            Assert.AreEqual(BtStatus.Failure, parallel.Tick(BtTestSupport.Context()));
            Assert.IsFalse(y.IsRunning);
            Assert.AreEqual(1, y.Stops);
        }

        [Test]
        public void Parallel_RequireOne_SucceedsWhenAnyChildSucceeds_AndAbortsTheOthers()
        {
            var x = new ScriptedNode(R, S);
            var y = new ScriptedNode(R);
            var parallel = new BtParallel { Policy = BtParallelPolicy.RequireOne };
            BtTestSupport.Link(parallel, x, y);
            var context = BtTestSupport.Context();

            Assert.AreEqual(BtStatus.Running, parallel.Tick(context));
            Assert.AreEqual(BtStatus.Success, parallel.Tick(context));
            Assert.IsFalse(y.IsRunning);
        }

        [Test]
        public void Parallel_RequireOne_FailsWhenEveryChildFails()
        {
            var parallel = new BtParallel { Policy = BtParallelPolicy.RequireOne };
            BtTestSupport.Link(parallel, new ScriptedNode(F), new ScriptedNode(F));

            Assert.AreEqual(BtStatus.Failure, parallel.Tick(BtTestSupport.Context()));
        }

        [TestCase(BtStatus.Success, BtStatus.Failure)]
        [TestCase(BtStatus.Failure, BtStatus.Success)]
        [TestCase(BtStatus.Running, BtStatus.Running)]
        public void Inverter_SwapsTheResult(BtStatus child, BtStatus expected)
        {
            var inverter = new BtInverter();
            BtTestSupport.Link(inverter, new ScriptedNode(child));

            Assert.AreEqual(expected, inverter.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Succeeder_TurnsFailureIntoSuccess_ButLetsRunningRun()
        {
            var failing = new BtSucceeder();
            BtTestSupport.Link(failing, new ScriptedNode(F));
            var running = new BtSucceeder();
            BtTestSupport.Link(running, new ScriptedNode(R));

            Assert.AreEqual(BtStatus.Success, failing.Tick(BtTestSupport.Context()));
            Assert.AreEqual(BtStatus.Running, running.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Repeater_WithACount_RunsTheChildThatManyTimes()
        {
            var child = new ScriptedNode(S);
            var repeater = new BtRepeater { Count = 3 };
            BtTestSupport.Link(repeater, child);
            var context = BtTestSupport.Context();

            Assert.AreEqual(BtStatus.Running, repeater.Tick(context));
            Assert.AreEqual(BtStatus.Running, repeater.Tick(context));
            Assert.AreEqual(BtStatus.Success, repeater.Tick(context));
            Assert.AreEqual(3, child.Updates);
        }

        [Test]
        public void Repeater_WithCountZero_NeverFinishes_AndRunsOneIterationPerTick()
        {
            var child = new ScriptedNode(S);
            var repeater = new BtRepeater { Count = 0 };
            BtTestSupport.Link(repeater, child);
            var context = BtTestSupport.Context();

            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(BtStatus.Running, repeater.Tick(context));
            }

            Assert.AreEqual(5, child.Updates);
        }

        [Test]
        public void Cooldown_FailsUntilTheTimeHasPassed()
        {
            var child = new ScriptedNode(S);
            var cooldown = new BtCooldown { Seconds = 5f };
            BtTestSupport.Link(cooldown, child);

            Assert.AreEqual(BtStatus.Success, cooldown.Tick(BtTestSupport.Context(0f)));
            Assert.AreEqual(BtStatus.Failure, cooldown.Tick(BtTestSupport.Context(1f)));
            Assert.AreEqual(BtStatus.Failure, cooldown.Tick(BtTestSupport.Context(4.9f)));
            Assert.AreEqual(1, child.Updates);
            Assert.AreEqual(BtStatus.Success, cooldown.Tick(BtTestSupport.Context(5f)));
            Assert.AreEqual(2, child.Updates);
        }

        [Test]
        public void Cooldown_DoesNotBlockAChildThatIsStillRunning()
        {
            var child = new ScriptedNode(R, R, S);
            var cooldown = new BtCooldown { Seconds = 5f };
            BtTestSupport.Link(cooldown, child);

            Assert.AreEqual(BtStatus.Running, cooldown.Tick(BtTestSupport.Context(0f)));
            Assert.AreEqual(BtStatus.Running, cooldown.Tick(BtTestSupport.Context(1f)));
            Assert.AreEqual(BtStatus.Success, cooldown.Tick(BtTestSupport.Context(2f)));
        }

        [Test]
        public void Root_ReturnsTheChildResult_OrFailsWithoutChild()
        {
            var withChild = new BtRoot();
            BtTestSupport.Link(withChild, new ScriptedNode(S));
            var empty = new BtRoot();
            BtTestSupport.Link(empty);

            Assert.AreEqual(BtStatus.Success, withChild.Tick(BtTestSupport.Context()));
            Assert.AreEqual(BtStatus.Failure, empty.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Abort_StopsTheRunningChildren_AndResetsTheStatus()
        {
            var child = new ScriptedNode(R);
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence, child);
            var context = BtTestSupport.Context();
            sequence.Tick(context);

            sequence.Abort(context);

            Assert.IsFalse(sequence.IsRunning);
            Assert.IsFalse(child.IsRunning);
            Assert.AreEqual(1, child.Stops);
            Assert.AreEqual(BtStatus.Inactive, sequence.LastStatus);
        }

        [Test]
        public void Abort_OnANodeThatIsNotRunning_DoesNothing()
        {
            var child = new ScriptedNode(S);
            var sequence = new BtSequence();
            BtTestSupport.Link(sequence, child);

            sequence.Abort(BtTestSupport.Context());

            Assert.AreEqual(0, child.Stops);
        }

        [Test]
        public void Tick_StartsOnce_AndStopsWhenItFinishes()
        {
            var child = new ScriptedNode(R, R, S);
            var context = BtTestSupport.Context();

            child.Tick(context);
            child.Tick(context);
            child.Tick(context);

            Assert.AreEqual(1, child.Starts);
            Assert.AreEqual(3, child.Updates);
            Assert.AreEqual(1, child.Stops);
        }

        [Test]
        public void Tick_RecordsTheFrameAndStatusForTheDebugger()
        {
            var child = new ScriptedNode(F);

            child.Tick(BtTestSupport.Context(0f, 42));

            Assert.AreEqual(BtStatus.Failure, child.LastStatus);
            Assert.AreEqual(42, child.LastTickFrame);
        }

        [Test]
        public void Wait_SucceedsOnceTheTimeHasPassed()
        {
            var wait = new BtWait { Seconds = 2f };

            Assert.AreEqual(BtStatus.Running, wait.Tick(BtTestSupport.Context(10f)));
            Assert.AreEqual(BtStatus.Running, wait.Tick(BtTestSupport.Context(11.5f)));
            Assert.AreEqual(BtStatus.Success, wait.Tick(BtTestSupport.Context(12f)));
        }

        [Test]
        public void Conditions_ReadTheBlackboard()
        {
            var context = BtTestSupport.Context();
            var hasValue = new BtHasValue();
            var flag = new BtCheckFlag();

            Assert.AreEqual(BtStatus.Failure, hasValue.Tick(context));
            Assert.AreEqual(BtStatus.Failure, flag.Tick(context));

            context.Blackboard.SetVector3("target", UnityEngine.Vector3.one);
            context.Blackboard.SetBool("alerted", true);

            Assert.AreEqual(BtStatus.Success, hasValue.Tick(context));
            Assert.AreEqual(BtStatus.Success, flag.Tick(context));
        }

        [Test]
        public void Trigger_FailsWithoutARunner()
        {
            var trigger = new BtTrigger();

            Assert.AreEqual(BtStatus.Failure, trigger.Tick(BtTestSupport.Context()));
        }
    }
}
