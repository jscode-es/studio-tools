using System;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioCategoriesTests
    {
        [Test]
        public void EveryCategory_HasExactlyOneInfo()
        {
            var values = (StudioCategory[])Enum.GetValues(typeof(StudioCategory));

            Assert.AreEqual(values.Length, StudioCategories.All.Count);
            foreach (var value in values)
            {
                Assert.AreEqual(value, StudioCategories.Get(value).Category);
            }
        }

        [Test]
        public void Priorities_AreStrictlyAscendingInMenuOrder()
        {
            var previous = StudioMenuPriority.Dashboard;
            foreach (var info in StudioCategories.All)
            {
                Assert.Greater(info.Priority, previous, $"Priority of '{info.DisplayName}' breaks the menu order.");
                previous = info.Priority;
            }
        }

        [Test]
        public void MenuPaths_AreUniqueSubmenusOfStudio()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var info in StudioCategories.All)
            {
                StringAssert.StartsWith(StudioMenuPaths.Root + "/", info.MenuPath);
                StringAssert.EndsWith("/", info.MenuPath);
                Assert.IsTrue(seen.Add(info.MenuPath), $"Duplicated menu path '{info.MenuPath}'.");
            }
        }
    }
}
