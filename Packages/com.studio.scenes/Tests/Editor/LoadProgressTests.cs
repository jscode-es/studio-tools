using NUnit.Framework;
using Studio.Runtime.SceneLoading;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class LoadProgressTests
    {
        private const float Tolerance = 1e-5f;

        [Test]
        public void Normalize_TreatsPointNineAsDone()
        {
            Assert.AreEqual(1f, LoadProgress.Normalize(0.9f), Tolerance);
            Assert.AreEqual(0.5f, LoadProgress.Normalize(0.45f), Tolerance);
            Assert.AreEqual(0f, LoadProgress.Normalize(0f), Tolerance);
        }

        [Test]
        public void Normalize_IsClamped()
        {
            Assert.AreEqual(1f, LoadProgress.Normalize(2f), Tolerance);
            Assert.AreEqual(0f, LoadProgress.Normalize(-1f), Tolerance);
        }

        [Test]
        public void Overall_SplitsTheBarBetweenTheSteps()
        {
            Assert.AreEqual(0.25f, LoadProgress.Overall(0, 0.5f, 2), Tolerance);
            Assert.AreEqual(0.75f, LoadProgress.Overall(1, 0.5f, 2), Tolerance);
            Assert.AreEqual(0f, LoadProgress.Overall(0, 0f, 4), Tolerance);
        }

        [Test]
        public void Overall_IsOneWhenEveryStepIsDone_OrThereAreNone()
        {
            Assert.AreEqual(1f, LoadProgress.Overall(2, 0f, 2), Tolerance);
            Assert.AreEqual(1f, LoadProgress.Overall(5, 0f, 2), Tolerance);
            Assert.AreEqual(1f, LoadProgress.Overall(0, 0f, 0), Tolerance);
        }

        [Test]
        public void Overall_ClampsBadInput()
        {
            Assert.AreEqual(0f, LoadProgress.Overall(-1, 0f, 2), Tolerance);
            Assert.AreEqual(0.5f, LoadProgress.Overall(0, 5f, 2), Tolerance);
        }
    }
}
