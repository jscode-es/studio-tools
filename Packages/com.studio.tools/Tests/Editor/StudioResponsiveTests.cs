using NUnit.Framework;
using Studio.Editor.UI;
using UnityEngine.UIElements;

namespace Studio.Editor.Tests
{
    public sealed class StudioResponsiveTests
    {
        [TestCase(0f, StudioWidthClass.Regular)]
        [TestCase(-5f, StudioWidthClass.Regular)]
        [TestCase(300f, StudioWidthClass.Compact)]
        [TestCase(379f, StudioWidthClass.Compact)]
        [TestCase(380f, StudioWidthClass.Narrow)]
        [TestCase(559f, StudioWidthClass.Narrow)]
        [TestCase(560f, StudioWidthClass.Regular)]
        [TestCase(1200f, StudioWidthClass.Regular)]
        public void Classify_UsesTheBreakpoints(float width, StudioWidthClass expected)
        {
            Assert.AreEqual(expected, StudioResponsive.Classify(width));
        }

        [Test]
        public void Refresh_TogglesTheWidthClasses()
        {
            var root = new VisualElement();

            StudioResponsive.Refresh(root, 450f);
            Assert.IsTrue(root.ClassListContains(StudioResponsive.NarrowClass));
            Assert.IsFalse(root.ClassListContains(StudioResponsive.CompactClass));

            StudioResponsive.Refresh(root, 300f);
            Assert.IsTrue(root.ClassListContains(StudioResponsive.NarrowClass));
            Assert.IsTrue(root.ClassListContains(StudioResponsive.CompactClass));

            StudioResponsive.Refresh(root, 900f);
            Assert.IsFalse(root.ClassListContains(StudioResponsive.NarrowClass));
            Assert.IsFalse(root.ClassListContains(StudioResponsive.CompactClass));
        }

        [Test]
        public void Install_MarksTheRootOnlyOnce()
        {
            var root = new VisualElement();

            StudioResponsive.Install(root);
            StudioResponsive.Install(root);

            Assert.IsTrue(root.ClassListContains(StudioResponsive.WindowClass));
            Assert.AreEqual(1, CountOf(root, StudioResponsive.WindowClass));
        }

        [Test]
        public void KeepScrollingVertical_HidesTheHorizontalScroller()
        {
            var root = new VisualElement();
            var plain = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            var canvas = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            canvas.AddToClassList(StudioResponsive.ScrollBothClass);
            root.Add(plain);
            root.Add(canvas);

            StudioResponsive.KeepScrollingVertical(root);

            Assert.AreEqual(ScrollViewMode.Vertical, plain.mode);
            Assert.AreEqual(ScrollerVisibility.Hidden, plain.horizontalScrollerVisibility);
            Assert.AreEqual(ScrollViewMode.VerticalAndHorizontal, canvas.mode);
        }

        private static int CountOf(VisualElement element, string className)
        {
            var count = 0;
            foreach (var name in element.GetClasses())
            {
                if (name == className)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
