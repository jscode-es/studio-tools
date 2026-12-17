using NUnit.Framework;

namespace Studio.Editor.Modules.LightingRendering.Tests
{
    public sealed class BakePlanTests
    {
        private static BakePlan ThreeScenes()
        {
            return new BakePlan(new[] { "Assets/Scenes/A.unity", "Assets/Scenes/B.unity", "Assets/Scenes/C.unity" });
        }

        [Test]
        public void Constructor_SkipsEmptyAndRepeatedPaths()
        {
            var plan = new BakePlan(new[] { "Assets/A.unity", "", null, "assets/a.unity", "Assets/B.unity" });

            Assert.AreEqual(2, plan.Items.Count);
        }

        [Test]
        public void Name_IsTheFileNameWithoutTheExtension()
        {
            Assert.AreEqual("A", new BakeItem("Assets/Scenes/A.unity").Name);
        }

        [Test]
        public void Next_GoesInOrder()
        {
            var plan = ThreeScenes();
            Assert.AreEqual("A", plan.Next.Name);

            plan.Items[0].State = BakeItemState.Done;
            Assert.AreEqual("B", plan.Next.Name);
        }

        [Test]
        public void Current_IsTheSceneBaking()
        {
            var plan = ThreeScenes();
            plan.Items[1].State = BakeItemState.Baking;

            Assert.AreEqual("B", plan.Current.Name);
        }

        [Test]
        public void Progress_AddsTheCurrentSceneToTheFinishedOnes()
        {
            var plan = ThreeScenes();
            plan.Items[0].State = BakeItemState.Done;
            plan.Items[1].State = BakeItemState.Baking;

            Assert.AreEqual(0.5f, plan.Progress(0.5f), 0.0001f);
        }

        [Test]
        public void Progress_IgnoresTheCurrentSceneWhenNothingIsBaking()
        {
            var plan = ThreeScenes();
            plan.Items[0].State = BakeItemState.Done;

            Assert.AreEqual(1f / 3f, plan.Progress(0.9f), 0.0001f);
        }

        [Test]
        public void Progress_OfAnEmptyPlanIsComplete()
        {
            Assert.AreEqual(1f, new BakePlan(new string[0]).Progress(0f), 0.0001f);
        }

        [Test]
        public void IsFinished_OnlyWhenNothingWaitsOrBakes()
        {
            var plan = ThreeScenes();
            Assert.IsFalse(plan.IsFinished);

            plan.Items[0].State = BakeItemState.Done;
            plan.Items[1].State = BakeItemState.Failed;
            plan.Items[2].State = BakeItemState.Baking;
            Assert.IsFalse(plan.IsFinished);

            plan.Items[2].State = BakeItemState.Done;
            Assert.IsTrue(plan.IsFinished);
        }

        [Test]
        public void SkipWaiting_MarksOnlyTheScenesThatHaveNotStarted()
        {
            var plan = ThreeScenes();
            plan.Items[0].State = BakeItemState.Baking;

            plan.SkipWaiting("Cancelled.");

            Assert.AreEqual(BakeItemState.Baking, plan.Items[0].State);
            Assert.AreEqual(BakeItemState.Skipped, plan.Items[1].State);
            Assert.AreEqual("Cancelled.", plan.Items[2].Message);
        }

        [Test]
        public void Summary_CountsDoneFailedAndSkipped()
        {
            var plan = ThreeScenes();
            plan.Items[0].State = BakeItemState.Done;
            plan.Items[1].State = BakeItemState.Failed;
            plan.Items[2].State = BakeItemState.Skipped;

            Assert.AreEqual("1 of 3 scene(s) baked, 1 failed, 1 skipped.", plan.Summary());
        }
    }
}
