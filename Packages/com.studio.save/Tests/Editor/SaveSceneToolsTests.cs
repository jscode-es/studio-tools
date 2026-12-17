using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveSceneToolsTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _created)
            {
                if (gameObject != null)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }

            _created.Clear();
        }

        private Saveable Create(string name, string id, Transform parent = null)
        {
            var gameObject = new GameObject(name);
            _created.Add(gameObject);
            if (parent != null)
            {
                gameObject.transform.SetParent(parent, false);
            }

            var saveable = gameObject.AddComponent<Saveable>();
            saveable.AssignId(id);
            return saveable;
        }

        [Test]
        public void FindProblems_MapsTheListPositionToTheProblem()
        {
            var list = new List<Saveable> { Create("A", "same"), Create("B", "same"), Create("C", string.Empty), Create("D", "other") };

            var problems = SaveSceneTools.FindProblems(list);

            Assert.AreEqual(2, problems.Count);
            Assert.AreEqual(SaveIdProblemKind.Duplicate, problems[1]);
            Assert.AreEqual(SaveIdProblemKind.Missing, problems[2]);
        }

        [Test]
        public void Count_SplitsMissingFromDuplicates()
        {
            var list = new List<Saveable> { Create("A", "same"), Create("B", "same"), Create("C", null), Create("D", " ") };

            SaveSceneTools.Count(list, out var missing, out var duplicates);

            Assert.AreEqual(2, missing);
            Assert.AreEqual(1, duplicates);
        }

        [Test]
        public void FixIds_GivesNewIdsToTheProblemObjectsOnly()
        {
            var first = Create("A", "same");
            var second = Create("B", "same");
            var third = Create("C", string.Empty);
            var list = new List<Saveable> { first, second, third };

            var changed = SaveSceneTools.FixIds(list);

            Assert.AreEqual(2, changed);
            Assert.AreEqual("same", first.Id);
            Assert.AreNotEqual("same", second.Id);
            Assert.IsNotEmpty(third.Id);
            SaveSceneTools.Count(list, out var missing, out var duplicates);
            Assert.AreEqual(0, missing + duplicates);
        }

        [Test]
        public void FixIds_DoesNothingWhenEverythingIsFine()
        {
            var list = new List<Saveable> { Create("A", "one"), Create("B", "two") };

            Assert.AreEqual(0, SaveSceneTools.FixIds(list));
        }

        [Test]
        public void RegenerateId_ChangesTheId()
        {
            var saveable = Create("A", "old");

            SaveSceneTools.RegenerateId(saveable);

            Assert.AreNotEqual("old", saveable.Id);
            Assert.IsNotEmpty(saveable.Id);
        }

        [Test]
        public void HierarchyPath_JoinsTheNamesFromTheRoot()
        {
            var parent = Create("Level", "level");
            var child = Create("Door", "door", parent.transform);

            Assert.AreEqual("Level/Door", SaveSceneTools.HierarchyPath(child.transform));
        }

        [Test]
        public void FindInOpenScenes_FindsObjectsInTheScene()
        {
            var saveable = Create("Findable", "findable");

            CollectionAssert.Contains(SaveSceneTools.FindInOpenScenes(), saveable);
        }
    }
}
