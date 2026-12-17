using NUnit.Framework;
using Studio.Runtime.SceneLoading;
using UnityEngine;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class SceneDataTests
    {
        private Object _created;

        [TearDown]
        public void TearDown()
        {
            if (_created != null)
            {
                Object.DestroyImmediate(_created);
            }
        }

        private SceneGroup Group(string id, string main, params string[] additive)
        {
            var group = ScriptableObject.CreateInstance<SceneGroup>();
            group.Configure(id, main, additive);
            return group;
        }

        [Test]
        public void AllScenes_ListsTheMainSceneFirstWithoutRepeatsOrEmptyEntries()
        {
            var group = Group("g", "A", "B", "A", string.Empty, "C", "B");
            _created = group;

            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, group.AllScenes());
        }

        [Test]
        public void AGroupWithoutAMainScene_ListsOnlyTheAdditiveOnes()
        {
            var group = Group("g", string.Empty, "B");
            _created = group;

            CollectionAssert.AreEqual(new[] { "B" }, group.AllScenes());
            Assert.AreEqual(string.Empty, group.MainScene);
        }

        [Test]
        public void TheId_FallsBackToTheAssetName()
        {
            var group = Group(string.Empty, "A");
            group.name = "Level1";
            _created = group;

            Assert.AreEqual("Level1", group.Id);
        }

        [Test]
        public void Settings_ListTheBootstrapSceneFirstAmongThePersistentOnes()
        {
            var settings = ScriptableObject.CreateInstance<SceneLoaderSettings>();
            _created = settings;
            settings.Configure("Boot", new[] { "Audio", "Boot", string.Empty, "Audio" }, null, null);

            CollectionAssert.AreEqual(new[] { "Boot", "Audio" }, settings.AllPersistentScenes());
        }

        [Test]
        public void FindGroup_IgnoresCase_AndFindsByMainScene()
        {
            var level = Group("Level1", "Scenes/Level1.unity", "Scenes/Hud.unity");
            var menu = Group("menu", "Scenes/Menu.unity");
            var settings = ScriptableObject.CreateInstance<SceneLoaderSettings>();
            _created = settings;
            settings.Configure(string.Empty, null, new[] { level, menu }, null);

            try
            {
                Assert.AreSame(level, settings.FindGroup("level1"));
                Assert.AreSame(menu, settings.FindGroupWithMain("Scenes/Menu.unity"));
                Assert.IsNull(settings.FindGroup("missing"));
                Assert.IsNull(settings.FindGroup(null));
                Assert.IsNull(settings.FindGroupWithMain("Scenes/Hud.unity"));
            }
            finally
            {
                Object.DestroyImmediate(level);
                Object.DestroyImmediate(menu);
            }
        }

        [Test]
        public void IdFromName_ReplacesOtherCharacters()
        {
            Assert.AreEqual("Level-1", SceneValidator.IdFromName("Level 1"));
            Assert.AreEqual("Main_Menu", SceneValidator.IdFromName("Main_Menu"));
            Assert.AreEqual("a-b", SceneValidator.IdFromName("a/b"));
        }
    }
}
