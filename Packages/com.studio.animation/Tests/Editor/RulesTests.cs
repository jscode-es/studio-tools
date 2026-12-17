using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.AnimationTools;

namespace Studio.Editor.Modules.AnimationTools.Tests
{
    public sealed class RulesTests
    {
        private static ConditionModel C(string parameter, ConditionMode mode, float value) => new ConditionModel(parameter, mode, value);

        private static string Contradiction(ParameterKind kind, params ConditionModel[] conditions)
        {
            return ConditionSolver.FindContradiction(conditions, new[] { new ParameterModel("P", kind) });
        }

        [Test]
        public void Solver_FindsContradictionsOnBooleans()
        {
            Assert.AreEqual("P", Contradiction(ParameterKind.Bool, C("P", ConditionMode.If, 0), C("P", ConditionMode.IfNot, 0)));
            Assert.IsNull(Contradiction(ParameterKind.Bool, C("P", ConditionMode.If, 0)));
        }

        [Test]
        public void Solver_HandlesRangesOnFloats()
        {
            Assert.AreEqual("P", Contradiction(ParameterKind.Float, C("P", ConditionMode.Greater, 5), C("P", ConditionMode.Less, 3)));
            Assert.IsNull(Contradiction(ParameterKind.Float, C("P", ConditionMode.Greater, 3), C("P", ConditionMode.Less, 5)));
        }

        [Test]
        public void Solver_KnowsThatIntegersNeedAWholeNumberBetween()
        {
            Assert.AreEqual("P", Contradiction(ParameterKind.Int, C("P", ConditionMode.Greater, 2), C("P", ConditionMode.Less, 3)));
            Assert.IsNull(Contradiction(ParameterKind.Int, C("P", ConditionMode.Greater, 2), C("P", ConditionMode.Less, 4)));
            Assert.AreEqual("P", Contradiction(ParameterKind.Int, C("P", ConditionMode.Greater, 2), C("P", ConditionMode.Less, 5), C("P", ConditionMode.NotEqual, 3), C("P", ConditionMode.NotEqual, 4)));
        }

        [Test]
        public void Solver_HandlesEqualsAndNotEqual()
        {
            Assert.AreEqual("P", Contradiction(ParameterKind.Int, C("P", ConditionMode.Equals, 1), C("P", ConditionMode.Equals, 2)));
            Assert.AreEqual("P", Contradiction(ParameterKind.Int, C("P", ConditionMode.Equals, 1), C("P", ConditionMode.NotEqual, 1)));
            Assert.AreEqual("P", Contradiction(ParameterKind.Int, C("P", ConditionMode.Equals, 1), C("P", ConditionMode.Greater, 4)));
            Assert.IsNull(Contradiction(ParameterKind.Int, C("P", ConditionMode.Equals, 3), C("P", ConditionMode.Greater, 1), C("P", ConditionMode.Less, 5)));
        }

        [Test]
        public void Solver_JudgesEachParameterOnItsOwn()
        {
            var parameters = new[] { new ParameterModel("A", ParameterKind.Float), new ParameterModel("B", ParameterKind.Float) };
            var conditions = new[] { C("A", ConditionMode.Greater, 1), C("B", ConditionMode.Less, 2) };

            Assert.IsNull(ConditionSolver.FindContradiction(conditions, parameters));
        }

        [Test]
        public void LoopNames_ReadsWordsInAnyStyle()
        {
            Assert.AreEqual(LoopExpectation.Loop, LoopNames.Expect("Idle"));
            Assert.AreEqual(LoopExpectation.Loop, LoopNames.Expect("combat_run_01"));
            Assert.AreEqual(LoopExpectation.OneShot, LoopNames.Expect("SwordAttack"));
            Assert.AreEqual(LoopExpectation.None, LoopNames.Expect("RunJump"));
            Assert.AreEqual(LoopExpectation.None, LoopNames.Expect("Dance"));
            Assert.AreEqual(LoopExpectation.None, LoopNames.Expect(string.Empty));
            CollectionAssert.AreEqual(new[] { "run", "jump", "up" }, LoopNames.Words("RunJump_Up2"));
        }

        [Test]
        public void LoopNames_RecognisesPlaceholders()
        {
            Assert.IsTrue(LoopNames.IsPlaceholder("Empty"));
            Assert.IsTrue(LoopNames.IsPlaceholder("Upper Body None"));
            Assert.IsFalse(LoopNames.IsPlaceholder("Idle"));
        }

        [Test]
        public void EventRules_FindsBadTimesEmptyNamesAndDuplicates()
        {
            var events = new List<ClipEventData>
            {
                new ClipEventData { Time = 0.5f, Function = "OnAnimationEvent", StringParameter = "step" },
                new ClipEventData { Time = 0.5f, Function = "OnAnimationEvent", StringParameter = "step" },
                new ClipEventData { Time = 2f, Function = "Late" },
                new ClipEventData { Time = 0.1f, Function = " " }
            };

            var problems = EventRules.Check(events, 1f);

            Assert.AreEqual(1, problems.Count(p => p.Index == 1 && !p.IsError));
            Assert.AreEqual(1, problems.Count(p => p.Index == 2 && p.IsError));
            Assert.AreEqual(1, problems.Count(p => p.Index == 3 && p.IsError));
            Assert.AreEqual(0, EventRules.Check(new[] { new ClipEventData { Time = 1f, Function = "End" } }, 1f).Count);
        }

        [Test]
        public void EventRules_SortsByTimeKeepingTheOrderOfTies()
        {
            var sorted = EventRules.Sorted(new[]
            {
                new ClipEventData { Time = 1f, Function = "b" },
                new ClipEventData { Time = 0f, Function = "a" },
                new ClipEventData { Time = 1f, Function = "c" }
            });

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, sorted.Select(e => e.Function));
        }

        [Test]
        public void EventRules_SearchesClipNamesFunctionsAndKeys()
        {
            var events = new[] { new ClipEventData { Function = "OnAnimationEvent", StringParameter = "footstep" } };

            Assert.IsTrue(EventRules.Matches(string.Empty, "Walk", events));
            Assert.IsTrue(EventRules.Matches("walk footstep", "Walk", events));
            Assert.IsTrue(EventRules.Matches("ONANIMATION", "Walk", events));
            Assert.IsFalse(EventRules.Matches("swing", "Walk", events));
            Assert.IsFalse(EventRules.Matches("x", "Walk", null));
        }

        [Test]
        public void ClipImportRules_TheFirstMatchingRuleDecides()
        {
            var rules = new[]
            {
                new ClipImportRule { NameContains = "idle, walk", Loop = Choice.On, InPlace = Choice.On },
                new ClipImportRule { NameContains = "jump", Loop = Choice.Off },
                new ClipImportRule { NameContains = "walk", Loop = Choice.Off }
            };

            var walk = ClipImportRules.Resolve(rules, "Hero_WALK_fwd", Choice.Keep, Choice.Keep);
            var jump = ClipImportRules.Resolve(rules, "Jump", Choice.Keep, Choice.Keep);
            var other = ClipImportRules.Resolve(rules, "Dance", Choice.On, Choice.Off);

            Assert.AreEqual(Choice.On, walk.Loop);
            Assert.AreEqual(Choice.On, walk.InPlace);
            Assert.AreEqual(Choice.Off, jump.Loop);
            Assert.AreEqual(Choice.Keep, jump.InPlace);
            Assert.AreEqual(Choice.On, other.Loop);
            Assert.AreEqual(Choice.Off, other.InPlace);
        }

        [Test]
        public void ClipImportRules_IgnoreEmptyWordsAndNames()
        {
            Assert.IsFalse(ClipImportRules.Matches(" , ", "Idle"));
            Assert.IsFalse(ClipImportRules.Matches("idle", string.Empty));
            Assert.AreEqual(Choice.Keep, ClipImportRules.Resolve(null, "Idle", Choice.Keep, Choice.Keep).Loop);
        }

        [Test]
        public void AnimatorProbe_ParsesBooleans()
        {
            Assert.IsTrue(AnimatorProbe.TryParseBool("TRUE", out var yes));
            Assert.IsTrue(yes);
            Assert.IsTrue(AnimatorProbe.TryParseBool("off", out var no));
            Assert.IsFalse(no);
            Assert.IsFalse(AnimatorProbe.TryParseBool("maybe", out _));
            Assert.IsFalse(AnimatorProbe.TryParseBool(null, out _));
        }
    }
}
