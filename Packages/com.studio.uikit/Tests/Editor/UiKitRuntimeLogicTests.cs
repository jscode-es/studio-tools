using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.UIKit;

namespace Studio.Editor.Modules.UiKit.Tests
{
    public sealed class UiKitRuntimeLogicTests
    {
        [Test]
        public void ScreenNavigator_PushPopAndCurrent()
        {
            var navigator = new ScreenNavigator();
            navigator.Push("Menu");
            navigator.Push("Options");

            Assert.AreEqual("Options", navigator.Current);
            Assert.AreEqual(2, navigator.Depth);
            Assert.IsTrue(navigator.CanGoBack);
            Assert.IsTrue(navigator.Pop());
            Assert.AreEqual("Menu", navigator.Current);
        }

        [Test]
        public void ScreenNavigator_CannotPopTheLastScreen()
        {
            var navigator = new ScreenNavigator();
            navigator.Push("Menu");

            Assert.IsFalse(navigator.Pop());
            Assert.AreEqual("Menu", navigator.Current);
            Assert.IsFalse(new ScreenNavigator().Pop());
        }

        [Test]
        public void ScreenNavigator_IgnoresEmptyNamesAndTheScreenOnTop()
        {
            var navigator = new ScreenNavigator();
            var changes = 0;
            navigator.Changed += (from, to) => changes++;

            navigator.Push("Menu");
            navigator.Push("Menu");
            navigator.Push(string.Empty);
            navigator.Push(null);
            navigator.Replace("Menu");

            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, navigator.Depth);
        }

        [Test]
        public void ScreenNavigator_ReportsPreviousAndNewScreen()
        {
            var navigator = new ScreenNavigator();
            var log = new List<string>();
            navigator.Changed += (from, to) => log.Add((from ?? "-") + ">" + (to ?? "-"));

            navigator.Push("Menu");
            navigator.Push("Options");
            navigator.Pop();
            navigator.Replace("Pause");
            navigator.Reset(null);

            CollectionAssert.AreEqual(new[] { "->Menu", "Menu>Options", "Options>Menu", "Menu>Pause", "Pause>-" }, log);
        }

        [Test]
        public void ScreenNavigator_ReplaceKeepsTheDepth()
        {
            var navigator = new ScreenNavigator();
            navigator.Push("Menu");
            navigator.Push("Options");
            navigator.Replace("Credits");

            Assert.AreEqual(2, navigator.Depth);
            Assert.AreEqual("Credits", navigator.Current);
        }

        [Test]
        public void ScreenNavigator_ResetForgetsTheHistory()
        {
            var navigator = new ScreenNavigator();
            navigator.Push("Menu");
            navigator.Push("Options");
            navigator.Reset("Loading");

            Assert.AreEqual(1, navigator.Depth);
            Assert.AreEqual("Loading", navigator.Current);
        }

        [TestCase(50f, 100f, 0.5f)]
        [TestCase(150f, 100f, 1f)]
        [TestCase(-5f, 100f, 0f)]
        [TestCase(10f, 0f, 0f)]
        [TestCase(10f, -3f, 0f)]
        [TestCase(float.NaN, 100f, 0f)]
        public void HealthBarState_Fraction_IsClampedAndSafe(float value, float max, float expected)
        {
            Assert.AreEqual(expected, HealthBarState.Fraction(value, max), 0.0001f);
        }

        [TestCase(0.9f, HealthLevel.Normal)]
        [TestCase(0.5f, HealthLevel.Low)]
        [TestCase(0.3f, HealthLevel.Low)]
        [TestCase(0.25f, HealthLevel.Critical)]
        [TestCase(0f, HealthLevel.Critical)]
        public void HealthBarState_Classify_UsesTheThresholds(float fraction, HealthLevel expected)
        {
            Assert.AreEqual(expected, HealthBarState.Classify(fraction, 0.5f, 0.25f));
        }
    }
}
