using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.ProjectSetup.Tests
{
    public sealed class ProjectStructureDefinitionTests
    {
        [Test]
        public void Create_AddsParentsBeforeChildren()
        {
            var definition = ProjectStructureDefinition.Create(new[] { "A/B/C" }, out var errors);

            CollectionAssert.AreEqual(new[] { "A", "A/B", "A/B/C" }, definition.Folders);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Create_SharedParents_AreListedOnce()
        {
            var definition = ProjectStructureDefinition.Create(new[] { "A/B", "A/C" }, out _);

            CollectionAssert.AreEqual(new[] { "A", "A/B", "A/C" }, definition.Folders);
        }

        [TestCase("Assets/Art/Textures", "Art/Textures")]
        [TestCase("Art\\Textures", "Art/Textures")]
        [TestCase("/Art/Textures/", "Art/Textures")]
        [TestCase("  Art/Textures  ", "Art/Textures")]
        public void Create_NormalizesPaths(string input, string expectedLeaf)
        {
            var definition = ProjectStructureDefinition.Create(new[] { input }, out var errors);

            Assert.AreEqual(expectedLeaf, definition.Folders.Last());
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Create_DuplicatesIgnoringCase_AreKeptOnce()
        {
            var definition = ProjectStructureDefinition.Create(new[] { "Art/Textures", "art/textures" }, out _);

            CollectionAssert.AreEqual(new[] { "Art", "Art/Textures" }, definition.Folders);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        [TestCase("Assets")]
        [TestCase("A/../B")]
        [TestCase("A//B")]
        [TestCase("./A")]
        [TestCase("C:/Windows")]
        [TestCase("A/B?")]
        [TestCase("A/B.")]
        [TestCase("A /B")]
        public void Create_InvalidPath_IsSkippedWithError(string input)
        {
            var definition = ProjectStructureDefinition.Create(new[] { input, "Valid" }, out var errors);

            CollectionAssert.AreEqual(new[] { "Valid" }, definition.Folders);
            Assert.AreEqual(1, errors.Count);
        }

        [Test]
        public void Create_NullInput_ReturnsEmptyDefinition()
        {
            var definition = ProjectStructureDefinition.Create(null, out var errors);

            Assert.IsEmpty(definition.Folders);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Standard_IsValidAndGameAgnostic()
        {
            var definition = ProjectStructureDefinition.Create(ProjectStructureStandard.LeafFolders, out var errors);

            Assert.IsEmpty(errors);
            CollectionAssert.AllItemsAreUnique(definition.Folders);
            CollectionAssert.Contains(definition.Folders, "_Project");
            CollectionAssert.Contains(definition.Folders, "_Project/Scripts/Runtime");
            CollectionAssert.Contains(definition.Folders, "ThirdParty");
        }
    }
}
