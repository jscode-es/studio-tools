using System;
using NUnit.Framework;
using Studio.Runtime.SceneLoading;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class SceneLoadPlanTests
    {
        private static readonly string[] None = new string[0];

        [Test]
        public void NothingLoaded_LoadsTheMainSceneFirst()
        {
            var plan = SceneLoadPlan.Build(None, "A", new[] { "B", "C" }, None, false);

            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, plan.Load);
            Assert.AreEqual(0, plan.UnloadFirst.Count);
            Assert.AreEqual(0, plan.UnloadAfter.Count);
            Assert.AreEqual("A", plan.Main);
            Assert.AreEqual(3, plan.StepCount);
        }

        [Test]
        public void ScenesOfThePreviousGroup_AreUnloadedAfterwards_InTheOrderTheyWereLoaded()
        {
            var plan = SceneLoadPlan.Build(new[] { "Boot", "Old1", "Old2" }, "A", new[] { "B" }, new[] { "Boot" }, false);

            CollectionAssert.AreEqual(new[] { "A", "B" }, plan.Load);
            CollectionAssert.AreEqual(new[] { "Old1", "Old2" }, plan.UnloadAfter);
            Assert.AreEqual(4, plan.StepCount);
        }

        [Test]
        public void ScenesAlreadyLoadedThatTheGroupNeeds_AreKept()
        {
            var plan = SceneLoadPlan.Build(new[] { "A", "X" }, "A", new[] { "B" }, None, false);

            CollectionAssert.AreEqual(new[] { "B" }, plan.Load);
            CollectionAssert.AreEqual(new[] { "X" }, plan.UnloadAfter);
            Assert.AreEqual(0, plan.UnloadFirst.Count);
        }

        [Test]
        public void Reload_UnloadsTheSharedScenesFirstAndLoadsThemAgain()
        {
            var plan = SceneLoadPlan.Build(new[] { "A", "X" }, "A", new[] { "B" }, None, true);

            CollectionAssert.AreEqual(new[] { "A" }, plan.UnloadFirst);
            CollectionAssert.AreEqual(new[] { "A", "B" }, plan.Load);
            CollectionAssert.AreEqual(new[] { "X" }, plan.UnloadAfter);
        }

        [Test]
        public void PersistentScenes_AreNeverReloadedOrUnloaded()
        {
            var plan = SceneLoadPlan.Build(new[] { "Boot", "A" }, "A", new[] { "Boot" }, new[] { "Boot" }, true);

            CollectionAssert.AreEqual(new[] { "A" }, plan.UnloadFirst);
            CollectionAssert.AreEqual(new[] { "A" }, plan.Load);
            Assert.AreEqual(0, plan.UnloadAfter.Count);
        }

        [Test]
        public void APersistentSceneThatIsNotLoadedYet_IsLoadedWithTheGroup()
        {
            var plan = SceneLoadPlan.Build(None, "A", new[] { "P" }, new[] { "P" }, false);

            CollectionAssert.AreEqual(new[] { "A", "P" }, plan.Load);
        }

        [Test]
        public void RepeatedAndEmptyAdditiveScenes_AreIgnored()
        {
            var plan = SceneLoadPlan.Build(None, "A", new[] { "B", "A", string.Empty, "B", null }, None, false);

            CollectionAssert.AreEqual(new[] { "A", "B" }, plan.Load);
        }

        [Test]
        public void ANullAdditiveList_MeansOnlyTheMainScene()
        {
            var plan = SceneLoadPlan.Build(None, "A", null, None, false);

            CollectionAssert.AreEqual(new[] { "A" }, plan.Load);
        }

        [Test]
        public void ASingleSceneLoadedAgainWithoutReload_HasNothingToLoad()
        {
            var plan = SceneLoadPlan.Build(new[] { "A" }, "A", null, None, false);

            Assert.AreEqual(0, plan.Load.Count);
            Assert.AreEqual(0, plan.StepCount);
        }

        [Test]
        public void ABuildWithoutAMainScene_Throws()
        {
            Assert.Throws<ArgumentException>(() => SceneLoadPlan.Build(None, string.Empty, None, None, false));
            Assert.Throws<ArgumentNullException>(() => SceneLoadPlan.Build(null, "A", None, None, false));
        }
    }
}
