using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioPreflightTests
    {
        private sealed class FakeCheck : IStudioPreflightCheck
        {
            public FakeCheck(string id, string title, int order)
            {
                Id = id;
                Title = title;
                Order = order;
            }

            public string Id { get; }

            public string Title { get; }

            public int Order { get; }

            public StudioPreflightResult Run(Action<float> reportProgress) => new StudioPreflightResult(0, 0, string.Empty);
        }

        [Test]
        public void Sort_OrdersByOrderThenTitle()
        {
            var checks = new List<IStudioPreflightCheck>
            {
                new FakeCheck("c", "Zeta", 10),
                new FakeCheck("b", "beta", 100),
                new FakeCheck("a", "Alpha", 100),
            };

            StudioPreflightChecks.Sort(checks);

            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, checks.Select(check => check.Id));
        }

        [Test]
        public void Result_WithoutErrors_Passes()
        {
            var result = new StudioPreflightResult(0, 3, "3 warnings");

            Assert.IsTrue(result.Passed);
            Assert.AreEqual(3, result.WarningCount);
            Assert.AreEqual("3 warnings", result.Summary);
        }

        [Test]
        public void Result_WithErrors_Fails()
        {
            Assert.IsFalse(new StudioPreflightResult(1, 0, "1 error").Passed);
        }

        [Test]
        public void Result_NullSummary_BecomesEmpty()
        {
            Assert.AreEqual(string.Empty, new StudioPreflightResult(0, 0, null).Summary);
        }

        [Test]
        public void Result_NegativeCounts_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StudioPreflightResult(-1, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StudioPreflightResult(0, -1, null));
        }
    }
}
