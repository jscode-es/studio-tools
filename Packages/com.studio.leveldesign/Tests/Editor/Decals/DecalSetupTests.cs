using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class DecalSetupTests
    {
        private const string TestFolder = "Assets/_StudioDecalTests";

        private Material _material;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Assert.Ignore("The URP Unlit shader is not available.");
            }

            _material = new Material(shader) { name = "TestDecal" };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var spawned in _spawned)
            {
                if (spawned != null)
                {
                    Object.DestroyImmediate(spawned);
                }
            }

            _spawned.Clear();
            Object.DestroyImmediate(_material);
            if (AssetDatabase.IsValidFolder(TestFolder))
            {
                AssetDatabase.DeleteAsset(TestFolder);
            }
        }

        [Test]
        public void Options_AreClampedToWhatTheProjectorAccepts()
        {
            var clamped = new DecalOptions { Width = -1f, Height = 0f, Depth = 0f, DrawDistance = 0f, FadeScale = 5f, StartAngleFade = 400f, EndAngleFade = -4f, Folder = "  " }.Clamped();

            Assert.Greater(clamped.Width, 0f);
            Assert.Greater(clamped.Height, 0f);
            Assert.GreaterOrEqual(clamped.Depth, DecalGeometry.MinDepth);
            Assert.GreaterOrEqual(clamped.DrawDistance, 1f);
            Assert.AreEqual(1f, clamped.FadeScale);
            Assert.AreEqual(180f, clamped.StartAngleFade);
            Assert.AreEqual(0f, clamped.EndAngleFade);
            Assert.AreEqual(DecalOptions.DefaultFolder, clamped.Folder);
        }

        [Test]
        public void PrefabObject_HasAProjectorUnderARootThatScalesIt()
        {
            var options = new DecalOptions { Width = 3f, Height = 2f, Depth = 1.5f, DrawDistance = 40f };

            var root = DecalSetup.BuildPrefabObject(_material, options);
            _spawned.Add(root);

            Assert.AreEqual("Decal_TestDecal", root.name);
            var projector = root.GetComponentInChildren<DecalProjector>();
            Assert.IsNotNull(projector);
            Assert.AreEqual(new Vector3(3f, 2f, 1.5f), projector.size);
            Assert.AreEqual(0.75f, projector.pivot.z, 1e-5f);
            Assert.AreEqual(40f, projector.drawDistance);
            Assert.AreEqual(DecalScaleMode.InheritFromHierarchy, projector.scaleMode);
            Assert.AreEqual(-1f, (projector.transform.rotation * Vector3.forward).y, 1e-4f, "It projects down the root's -Y");
        }

        [Test]
        public void PlaceAt_LaysTheDecalOnTheSurfaceFacingIntoIt()
        {
            var normal = Vector3.up;

            var decal = DecalSetup.PlaceAt(_material, new DecalOptions { Depth = 1f }, new Vector3(1f, 2f, 3f), normal, 30f);
            _spawned.Add(decal);

            Assert.AreEqual(-1f, (decal.transform.rotation * Vector3.forward).y, 1e-4f);
            Assert.AreEqual(2f + DecalGeometry.Lift(1f), decal.transform.position.y, 1e-4f);
            Assert.AreEqual(DecalScaleMode.ScaleInvariant, decal.GetComponent<DecalProjector>().scaleMode);
        }

        [Test]
        public void CreatePrefabs_SavesOnePrefabPerMaterialWithoutOverwriting()
        {
            var options = new DecalOptions { Folder = TestFolder };
            var materialPath = TestFolder + "/TestDecal.mat";
            AssetDatabase.CreateFolder("Assets", "_StudioDecalTests");
            AssetDatabase.CreateAsset(new Material(_material), materialPath);
            var saved = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            var first = DecalSetup.CreatePrefabs(new[] { saved }, options);
            var second = DecalSetup.CreatePrefabs(new[] { saved }, options);

            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(1, second.Count);
            Assert.AreNotEqual(AssetDatabase.GetAssetPath(first[0]), AssetDatabase.GetAssetPath(second[0]));
            Assert.IsNotNull(first[0].GetComponentInChildren<DecalProjector>());
        }

        [Test]
        public void AddToPalette_AddsEachPrefabOnceAndLaysThemFlat()
        {
            var palette = ScriptableObject.CreateInstance<PrefabPalette>();
            var prefab = new GameObject("Decal_A");
            _spawned.Add(prefab);
            try
            {
                var added = DecalSetup.AddToPalette(palette, new[] { prefab, prefab });

                Assert.AreEqual(1, added);
                Assert.AreEqual(1, palette.Items.Count);
                Assert.AreEqual(1f, palette.AlignToNormal, 1e-5f);
                Assert.AreEqual(0f, palette.MaxTilt, 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(palette);
            }
        }

        [Test]
        public void AMaterialWithoutADecalPass_IsNotADecalMaterial()
        {
            Assert.IsFalse(DecalSetup.IsDecalMaterial(_material));
            Assert.IsFalse(DecalSetup.IsDecalMaterial(null));
        }
    }
}
