using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class NoiseLogTests
    {
        private static bool Hear(NoiseLog log, Vector3 listener, float hearing, float now, out Noise heard, float afterTime = float.NegativeInfinity, GameObject ignore = null, System.Func<Vector3, Vector3, float> factor = null)
        {
            return log.TryHear(listener, hearing, now, 3f, afterTime, ignore, factor, out heard);
        }

        [Test]
        public void ANoiseWithinItsRadiusIsHeard()
        {
            var log = new NoiseLog();
            log.Add(new Noise(new Vector3(8f, 0f, 0f), 10f, 1f, null));

            Assert.IsTrue(Hear(log, Vector3.zero, 1f, 1.5f, out var heard));
            Assert.AreEqual(8f, heard.Position.x, 0.001f);
        }

        [Test]
        public void ANoiseBeyondItsRadiusIsNot()
        {
            var log = new NoiseLog();
            log.Add(new Noise(new Vector3(12f, 0f, 0f), 10f, 1f, null));

            Assert.IsFalse(Hear(log, Vector3.zero, 1f, 1.5f, out _));
        }

        [Test]
        public void GoodHearingReachesFarther()
        {
            var log = new NoiseLog();
            log.Add(new Noise(new Vector3(15f, 0f, 0f), 10f, 1f, null));

            Assert.IsFalse(Hear(log, Vector3.zero, 1f, 1.5f, out _));
            Assert.IsTrue(Hear(log, Vector3.zero, 2f, 1.5f, out _));
        }

        [Test]
        public void ZeroHearingHearsNothing()
        {
            var log = new NoiseLog();
            log.Add(new Noise(Vector3.zero, 10f, 1f, null));

            Assert.IsFalse(Hear(log, Vector3.zero, 0f, 1.5f, out _));
        }

        [Test]
        public void AnOldNoiseIsForgotten()
        {
            var log = new NoiseLog();
            log.Add(new Noise(Vector3.zero, 10f, 1f, null));

            Assert.IsTrue(Hear(log, Vector3.zero, 1f, 3.5f, out _));
            Assert.IsFalse(Hear(log, Vector3.zero, 1f, 4.5f, out _));
        }

        [Test]
        public void ANoiseIsHeardOnlyOnce_WhenTheLastHeardTimeIsPassed()
        {
            var log = new NoiseLog();
            log.Add(new Noise(Vector3.zero, 10f, 1f, null));

            Assert.IsTrue(Hear(log, Vector3.zero, 1f, 1.5f, out var first));
            Assert.IsFalse(Hear(log, Vector3.zero, 1f, 1.6f, out _, first.Time));

            log.Add(new Noise(Vector3.zero, 10f, 2f, null));
            Assert.IsTrue(Hear(log, Vector3.zero, 1f, 2.1f, out var second, first.Time));
            Assert.AreEqual(2f, second.Time, 0.001f);
        }

        [Test]
        public void TheListenersOwnNoiseCanBeIgnored()
        {
            var owner = new GameObject("Owner");
            try
            {
                var log = new NoiseLog();
                log.Add(new Noise(Vector3.zero, 10f, 1f, owner));

                Assert.IsFalse(Hear(log, Vector3.zero, 1f, 1.5f, out _, float.NegativeInfinity, owner));
                Assert.IsTrue(Hear(log, Vector3.zero, 1f, 1.5f, out _));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void TheNearestNoiseWins()
        {
            var log = new NoiseLog();
            log.Add(new Noise(new Vector3(9f, 0f, 0f), 20f, 1f, null));
            log.Add(new Noise(new Vector3(3f, 0f, 0f), 20f, 1.1f, null));

            Hear(log, Vector3.zero, 1f, 1.5f, out var heard);

            Assert.AreEqual(3f, heard.Position.x, 0.001f);
        }

        [Test]
        public void AWallMakesANoiseCountFarther()
        {
            var log = new NoiseLog();
            log.Add(new Noise(new Vector3(8f, 0f, 0f), 10f, 1f, null));

            Assert.IsFalse(Hear(log, Vector3.zero, 1f, 1.5f, out _, float.NegativeInfinity, null, (a, b) => 2f));
            Assert.IsTrue(Hear(log, Vector3.zero, 1f, 1.5f, out _, float.NegativeInfinity, null, (a, b) => 1f));
        }

        [Test]
        public void ANoiseWithoutRadiusIsNeverHeard()
        {
            var log = new NoiseLog();
            log.Add(new Noise(Vector3.zero, 0f, 1f, null));

            Assert.IsFalse(Hear(log, Vector3.zero, 5f, 1.5f, out _));
        }

        [Test]
        public void TheLogKeepsOnlyItsCapacity()
        {
            var log = new NoiseLog();
            for (var i = 0; i < NoiseLog.Capacity + 10; i++)
            {
                log.Add(new Noise(Vector3.zero, 1f, i, null));
            }

            Assert.AreEqual(NoiseLog.Capacity, log.Count);
            Assert.AreEqual(10f, log.Noises[0].Time, 0.001f);
        }

        [Test]
        public void PruneRemovesTheOldOnes()
        {
            var log = new NoiseLog();
            log.Add(new Noise(Vector3.zero, 1f, 1f, null));
            log.Add(new Noise(Vector3.zero, 1f, 9f, null));

            log.Prune(10f, 5f);

            Assert.AreEqual(1, log.Count);
            log.Clear();
            Assert.AreEqual(0, log.Count);
        }
    }

    public sealed class SightAndMemoryTests
    {
        [Test]
        public void InCone_SeesInFront()
        {
            Assert.IsTrue(SightMath.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 5f), 10f, 90f));
        }

        [Test]
        public void InCone_DoesNotSeeBehindOrOutOfRange()
        {
            Assert.IsFalse(SightMath.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -5f), 10f, 90f));
            Assert.IsFalse(SightMath.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 15f), 10f, 90f));
        }

        [Test]
        public void InCone_RespectsTheAngle()
        {
            var side = new Vector3(5f, 0f, 5f);

            Assert.IsTrue(SightMath.InCone(Vector3.zero, Vector3.forward, side, 20f, 100f));
            Assert.IsFalse(SightMath.InCone(Vector3.zero, Vector3.forward, side, 20f, 80f));
        }

        [Test]
        public void InCone_ASurroundingViewSeesBehind()
        {
            Assert.IsTrue(SightMath.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -5f), 10f, 360f));
        }

        [Test]
        public void InCone_ThePointOnTheEyeIsSeen()
        {
            Assert.IsTrue(SightMath.InCone(Vector3.one, Vector3.forward, Vector3.one, 1f, 10f));
        }

        [Test]
        public void Memory_HoldsThePositionUntilItIsForgotten()
        {
            var memory = new TargetMemory(5f);
            memory.Sees(new Vector3(1f, 2f, 3f), 10f);

            Assert.IsTrue(memory.Tick(12f));
            Assert.AreEqual(new Vector3(1f, 2f, 3f), memory.Position);
            Assert.IsFalse(memory.Tick(15.5f));
            Assert.IsFalse(memory.HasMemory);
        }

        [Test]
        public void Memory_SeeingAgainRestartsTheClock()
        {
            var memory = new TargetMemory(5f);
            memory.Sees(Vector3.zero, 0f);
            memory.Sees(Vector3.one, 4f);

            Assert.IsTrue(memory.Tick(8f));
            Assert.AreEqual(Vector3.one, memory.Position);
        }

        [Test]
        public void Memory_ZeroNeverForgets()
        {
            var memory = new TargetMemory(0f);
            memory.Sees(Vector3.zero, 0f);

            Assert.IsTrue(memory.Tick(100000f));
        }

        [Test]
        public void Memory_StartsEmptyAndCanBeCleared()
        {
            var memory = new TargetMemory(5f);
            Assert.IsFalse(memory.Tick(0f));

            memory.Sees(Vector3.zero, 0f);
            memory.Clear();

            Assert.IsFalse(memory.HasMemory);
        }
    }

    public sealed class BtUtilityMathTests
    {
        [Test]
        public void Compare_CoversEveryOperator()
        {
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.Less, 1f, 2f));
            Assert.IsFalse(BtUtilityMath.Compare(BtCompare.Less, 2f, 2f));
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.LessOrEqual, 2f, 2f));
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.Equal, 2f, 2f));
            Assert.IsFalse(BtUtilityMath.Compare(BtCompare.Equal, 2f, 3f));
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.NotEqual, 2f, 3f));
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.GreaterOrEqual, 3f, 3f));
            Assert.IsTrue(BtUtilityMath.Compare(BtCompare.Greater, 4f, 3f));
            Assert.IsFalse(BtUtilityMath.Compare(BtCompare.Greater, 3f, 3f));
        }

        [Test]
        public void Symbol_HasOneForEveryOperator()
        {
            var seen = new HashSet<string>();
            foreach (BtCompare comparison in System.Enum.GetValues(typeof(BtCompare)))
            {
                Assert.IsTrue(seen.Add(BtUtilityMath.Symbol(comparison)), comparison.ToString());
            }
        }

        [Test]
        public void Chance_FollowsTheRoll()
        {
            Assert.IsTrue(BtUtilityMath.Chance(0.5f, 0.2f));
            Assert.IsFalse(BtUtilityMath.Chance(0.5f, 0.7f));
            Assert.IsFalse(BtUtilityMath.Chance(0f, 0f));
            Assert.IsTrue(BtUtilityMath.Chance(1f, 1f));
            Assert.IsTrue(BtUtilityMath.Chance(5f, 1f));
            Assert.IsFalse(BtUtilityMath.Chance(-1f, 0f));
        }

        [Test]
        public void Shuffle_IsAPermutation()
        {
            var order = new List<int>();

            BtUtilityMath.Shuffle(order, 8, new System.Random(3));

            Assert.AreEqual(8, order.Count);
            var sorted = new List<int>(order);
            sorted.Sort();
            for (var i = 0; i < 8; i++)
            {
                Assert.AreEqual(i, sorted[i]);
            }
        }

        [Test]
        public void Shuffle_IsTheSameForTheSameSeed()
        {
            var a = new List<int>();
            var b = new List<int>();

            BtUtilityMath.Shuffle(a, 10, new System.Random(42));
            BtUtilityMath.Shuffle(b, 10, new System.Random(42));

            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void Shuffle_AcceptsZeroAndOne()
        {
            var order = new List<int> { 9, 9 };

            BtUtilityMath.Shuffle(order, 0, new System.Random(1));
            Assert.AreEqual(0, order.Count);

            BtUtilityMath.Shuffle(order, 1, new System.Random(1));
            CollectionAssert.AreEqual(new[] { 0 }, order);
        }

        [Test]
        public void TimedOut_AndOutOfAttempts()
        {
            Assert.IsFalse(BtUtilityMath.TimedOut(0f, 4.9f, 5f));
            Assert.IsTrue(BtUtilityMath.TimedOut(0f, 5f, 5f));
            Assert.IsFalse(BtUtilityMath.TimedOut(0f, 100f, 0f));
            Assert.IsFalse(BtUtilityMath.OutOfAttempts(2, 3));
            Assert.IsTrue(BtUtilityMath.OutOfAttempts(3, 3));
            Assert.IsFalse(BtUtilityMath.OutOfAttempts(99, 0));
        }
    }

    public sealed class BtUtilityNodeTests
    {
        private const BtStatus S = BtStatus.Success;
        private const BtStatus F = BtStatus.Failure;
        private const BtStatus R = BtStatus.Running;

        [Test]
        public void Timeout_StopsAChildThatRunsTooLong()
        {
            var child = new ScriptedNode(R, R, R);
            var timeout = new BtTimeout { Seconds = 5f };
            BtTestSupport.Link(timeout, child);

            Assert.AreEqual(R, timeout.Tick(BtTestSupport.Context(0f)));
            Assert.AreEqual(R, timeout.Tick(BtTestSupport.Context(3f)));
            Assert.AreEqual(F, timeout.Tick(BtTestSupport.Context(6f)));
            Assert.AreEqual(1, child.Stops);
        }

        [Test]
        public void Timeout_PassesTheChildResultThrough()
        {
            var child = new ScriptedNode(S);
            var timeout = new BtTimeout { Seconds = 5f };
            BtTestSupport.Link(timeout, child);

            Assert.AreEqual(S, timeout.Tick(BtTestSupport.Context(0f)));
        }

        [Test]
        public void Timeout_WithoutAChildFails()
        {
            var timeout = new BtTimeout();
            BtTestSupport.Link(timeout);

            Assert.AreEqual(F, timeout.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void Retry_TriesAgainUntilTheChildSucceeds()
        {
            var child = new ScriptedNode(F, F, S);
            var retry = new BtRetry { Attempts = 3 };
            BtTestSupport.Link(retry, child);
            var context = BtTestSupport.Context();

            Assert.AreEqual(R, retry.Tick(context));
            Assert.AreEqual(R, retry.Tick(context));
            Assert.AreEqual(S, retry.Tick(context));
            Assert.AreEqual(3, child.Updates);
        }

        [Test]
        public void Retry_FailsWhenTheAttemptsRunOut()
        {
            var child = new ScriptedNode(F, F, S);
            var retry = new BtRetry { Attempts = 2 };
            BtTestSupport.Link(retry, child);
            var context = BtTestSupport.Context();

            Assert.AreEqual(R, retry.Tick(context));
            Assert.AreEqual(F, retry.Tick(context));
            Assert.AreEqual(2, child.Updates);
        }

        [Test]
        public void Retry_ZeroAttemptsKeepsTrying()
        {
            var child = new ScriptedNode(F);
            var retry = new BtRetry { Attempts = 0 };
            BtTestSupport.Link(retry, child);
            var context = BtTestSupport.Context();

            for (var i = 0; i < 20; i++)
            {
                Assert.AreEqual(R, retry.Tick(context));
            }
        }

        [Test]
        public void Chance_ZeroNeverSucceedsAndOneAlwaysDoes()
        {
            var never = new BtChance { Probability = 0f };
            var always = new BtChance { Probability = 1f };

            for (var i = 0; i < 50; i++)
            {
                Assert.AreEqual(F, never.Tick(BtTestSupport.Context()));
                Assert.AreEqual(S, always.Tick(BtTestSupport.Context()));
            }
        }

        [Test]
        public void CompareNumber_ReadsTheBlackboard()
        {
            var node = new BtCompareNumber();
            var context = BtTestSupport.Context();

            Assert.AreEqual(F, node.Tick(context));

            context.Blackboard.SetFloat("health", 10f);
            Assert.AreEqual(S, node.Tick(context));

            context.Blackboard.SetFloat("health", 80f);
            Assert.AreEqual(F, node.Tick(context));
        }

        [Test]
        public void CompareNumber_ReadsWholeNumbersToo()
        {
            var node = new BtCompareNumber();
            var context = BtTestSupport.Context();
            context.Blackboard.SetInt("health", 3);

            Assert.AreEqual(S, node.Tick(context));
        }

        [Test]
        public void RandomSelector_RunsOnlyTheFirstSuccessfulChild()
        {
            var a = new ScriptedNode(S);
            var b = new ScriptedNode(S);
            var c = new ScriptedNode(S);
            var selector = new BtRandomSelector();
            BtTestSupport.Link(selector, a, b, c);

            Assert.AreEqual(S, selector.Tick(BtTestSupport.Context()));
            Assert.AreEqual(1, a.Updates + b.Updates + c.Updates);
        }

        [Test]
        public void RandomSelector_TriesEveryChildBeforeFailing()
        {
            var a = new ScriptedNode(F);
            var b = new ScriptedNode(F);
            var c = new ScriptedNode(F);
            var selector = new BtRandomSelector();
            BtTestSupport.Link(selector, a, b, c);

            Assert.AreEqual(F, selector.Tick(BtTestSupport.Context()));
            Assert.AreEqual(1, a.Updates);
            Assert.AreEqual(1, b.Updates);
            Assert.AreEqual(1, c.Updates);
        }

        [Test]
        public void RandomSelector_KeepsTheRunningChild()
        {
            var a = new ScriptedNode(R, S);
            var selector = new BtRandomSelector();
            BtTestSupport.Link(selector, a);
            var context = BtTestSupport.Context();

            Assert.AreEqual(R, selector.Tick(context));
            Assert.AreEqual(S, selector.Tick(context));
            Assert.AreEqual(2, a.Updates);
        }

        [Test]
        public void RandomSelector_WithoutChildrenFails()
        {
            var selector = new BtRandomSelector();
            BtTestSupport.Link(selector);

            Assert.AreEqual(F, selector.Tick(BtTestSupport.Context()));
        }
    }

    public sealed class BtSensorNodeTests
    {
        private GameObject _owner;

        [SetUp]
        public void SetUp()
        {
            NoiseBus.Log.Clear();
            _owner = new GameObject("Guard");
        }

        [TearDown]
        public void TearDown()
        {
            NoiseBus.Log.Clear();
            Object.DestroyImmediate(_owner);
        }

        private BtContext ContextAt(float time)
        {
            return new BtContext(new Blackboard(), _owner) { Time = time, Frame = (int)time };
        }

        [Test]
        public void HearNoise_StoresWhereTheNoiseCameFromAndHearsItOnce()
        {
            var node = new BtHearNoise();
            var context = ContextAt(1.5f);
            NoiseBus.Log.Add(new Noise(new Vector3(4f, 0f, 0f), 10f, 1f, null));

            Assert.AreEqual(BtStatus.Success, node.Tick(context));
            Assert.AreEqual(4f, context.Blackboard.GetVector3("noisePosition").x, 0.001f);

            context.Time = 1.6f;
            Assert.AreEqual(BtStatus.Failure, node.Tick(context));

            NoiseBus.Log.Add(new Noise(new Vector3(-3f, 0f, 0f), 10f, 2f, null));
            context.Time = 2.1f;
            Assert.AreEqual(BtStatus.Success, node.Tick(context));
            Assert.AreEqual(-3f, context.Blackboard.GetVector3("noisePosition").x, 0.001f);
        }

        [Test]
        public void HearNoise_FailsWhenThereIsNothingToHear()
        {
            Assert.AreEqual(BtStatus.Failure, new BtHearNoise().Tick(ContextAt(1f)));
        }

        [Test]
        public void HearNoise_IgnoresItsOwnNoise()
        {
            var node = new BtHearNoise();
            NoiseBus.Log.Add(new Noise(Vector3.zero, 10f, 1f, _owner));

            Assert.AreEqual(BtStatus.Failure, node.Tick(ContextAt(1.5f)));
        }

        [Test]
        public void HearNoise_ValidatesItsKey()
        {
            var problems = new List<string>();

            new BtHearNoise().Validate(problems);

            Assert.AreEqual(0, problems.Count);
        }

        [Test]
        public void CanSeeTarget_SeesInFrontOnly()
        {
            var node = new BtCanSeeTarget();
            var context = ContextAt(0f);

            context.Blackboard.SetVector3("target", new Vector3(0f, 1.6f, 5f));
            Assert.AreEqual(BtStatus.Success, node.Tick(context));

            context.Blackboard.SetVector3("target", new Vector3(0f, 1.6f, -5f));
            Assert.AreEqual(BtStatus.Failure, node.Tick(context));

            context.Blackboard.SetVector3("target", new Vector3(0f, 1.6f, 50f));
            Assert.AreEqual(BtStatus.Failure, node.Tick(context));
        }

        [Test]
        public void CanSeeTarget_FailsWithoutATarget()
        {
            Assert.AreEqual(BtStatus.Failure, new BtCanSeeTarget().Tick(ContextAt(0f)));
        }

        [Test]
        public void RememberTarget_KeepsTheLastPositionThenForgetsIt()
        {
            var node = new BtRememberTarget();
            var context = ContextAt(0f);

            context.Blackboard.SetVector3("target", new Vector3(2f, 0f, 7f));
            Assert.AreEqual(BtStatus.Success, node.Tick(context));
            Assert.AreEqual(7f, context.Blackboard.GetVector3("lastKnownPosition").z, 0.001f);

            context.Blackboard.Remove("target");
            context.Time = 5f;
            Assert.AreEqual(BtStatus.Success, node.Tick(context));
            Assert.IsTrue(context.Blackboard.Has("lastKnownPosition"));

            context.Time = 9f;
            Assert.AreEqual(BtStatus.Failure, node.Tick(context));
            Assert.IsFalse(context.Blackboard.Has("lastKnownPosition"));
        }

        [Test]
        public void RememberTarget_FailsWhenNothingWasEverSeen()
        {
            Assert.AreEqual(BtStatus.Failure, new BtRememberTarget().Tick(ContextAt(0f)));
        }
    }
}
