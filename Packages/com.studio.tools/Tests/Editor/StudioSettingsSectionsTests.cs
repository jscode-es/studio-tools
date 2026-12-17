using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Tests
{
    public sealed class StudioSettingsSectionsTests
    {
        private sealed class FakeSection : IStudioSettingsSection
        {
            public FakeSection(string id, string title, int order)
            {
                Id = id;
                Title = title;
                Order = order;
            }

            public string Id { get; }

            public string Title { get; }

            public int Order { get; }

            public VisualElement CreateContent() => new VisualElement();
        }

        [Test]
        public void Sort_OrdersByOrderThenTitle()
        {
            var sorted = StudioSettingsSections.Sort(new IStudioSettingsSection[]
            {
                new FakeSection("c", "Zeta", 10),
                new FakeSection("b", "beta", 100),
                new FakeSection("a", "Alpha", 100),
            });

            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, sorted.Select(section => section.Id));
        }

        [Test]
        public void Sort_DropsDuplicatedAndEmptyIds()
        {
            var sorted = StudioSettingsSections.Sort(new IStudioSettingsSection[]
            {
                new FakeSection("a", "First", 1),
                new FakeSection("a", "Second", 2),
                new FakeSection("", "NoId", 3),
                null,
            });

            Assert.AreEqual(1, sorted.Count);
            Assert.AreEqual("First", sorted[0].Title);
        }
    }
}
