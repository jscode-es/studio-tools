using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioModuleRegistryTests
    {
        // Private nested type: invisible to automatic discovery, so it never shows up in the real Dashboard.
        private sealed class FakeModule : IStudioModule
        {
            public FakeModule(string id, StudioCategory category = StudioCategory.Project, string displayName = "Fake")
            {
                Id = id;
                Category = category;
                DisplayName = displayName;
            }

            public string Id { get; }

            public string DisplayName { get; }

            public string Description => string.Empty;

            public StudioCategory Category { get; }

            public void Open()
            {
            }
        }

        [Test]
        public void TryRegister_ValidModule_IsAdded()
        {
            var registry = new StudioModuleRegistry();
            var module = new FakeModule("studio.test.a");

            var added = registry.TryRegister(module, out var error);

            Assert.IsTrue(added);
            Assert.IsNull(error);
            Assert.AreEqual(1, registry.Modules.Count);
            Assert.AreSame(module, registry.Find("studio.test.a"));
        }

        [Test]
        public void TryRegister_DuplicateId_IsRejectedAndRecorded()
        {
            var registry = new StudioModuleRegistry();
            registry.TryRegister(new FakeModule("studio.test.a"), out _);

            var added = registry.TryRegister(new FakeModule("studio.test.a"), out var error);

            Assert.IsFalse(added);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(1, registry.Modules.Count);
            Assert.AreEqual(1, registry.Errors.Count);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void TryRegister_EmptyId_IsRejected(string id)
        {
            var registry = new StudioModuleRegistry();

            var added = registry.TryRegister(new FakeModule(id), out var error);

            Assert.IsFalse(added);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(0, registry.Modules.Count);
        }

        [Test]
        public void TryRegister_EmptyDisplayName_IsRejected()
        {
            var registry = new StudioModuleRegistry();

            var added = registry.TryRegister(new FakeModule("studio.test.a", displayName: ""), out _);

            Assert.IsFalse(added);
        }

        [Test]
        public void TryRegister_NullModule_IsRejected()
        {
            var registry = new StudioModuleRegistry();

            Assert.IsFalse(registry.TryRegister(null, out var error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void GetByCategory_ReturnsOnlyModulesOfThatCategory()
        {
            var registry = new StudioModuleRegistry();
            registry.TryRegister(new FakeModule("studio.test.a", StudioCategory.Assets), out _);
            registry.TryRegister(new FakeModule("studio.test.b", StudioCategory.Audio), out _);
            registry.TryRegister(new FakeModule("studio.test.c", StudioCategory.Assets), out _);

            var assets = registry.GetByCategory(StudioCategory.Assets);

            Assert.AreEqual(2, assets.Count);
            Assert.AreEqual(0, registry.GetByCategory(StudioCategory.Physics).Count);
        }

        [Test]
        public void Find_UnknownOrNullId_ReturnsNull()
        {
            var registry = new StudioModuleRegistry();

            Assert.IsNull(registry.Find("studio.unknown"));
            Assert.IsNull(registry.Find(null));
        }
    }
}
