using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Everything the decal tools do to the project and the scene: check and enable the renderer feature, make decal prefabs, place a decal.</summary>
    public static class DecalSetup
    {
        // ---- The renderer feature ----

        public static DecalFacts GatherFacts(IReadOnlyList<Material> materials)
        {
            var invalid = 0;
            if (materials != null)
            {
                foreach (var material in materials)
                {
                    if (material != null && !IsDecalMaterial(material))
                    {
                        invalid++;
                    }
                }
            }

            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null)
            {
                return new DecalFacts(false, 0, 0, invalid);
            }

            var renderers = 0;
            var withDecals = 0;
            var list = asset.rendererDataList;
            for (var i = 0; i < list.Length; i++)
            {
                if (list[i] is UniversalRendererData data)
                {
                    renderers++;
                    if (data.TryGetRendererFeature<DecalRendererFeature>(out _))
                    {
                        withDecals++;
                    }
                }
            }

            return new DecalFacts(true, renderers, withDecals, invalid);
        }

        /// <summary>True when the material has a pass a decal projector can use.</summary>
        public static bool IsDecalMaterial(Material material)
        {
            if (material == null)
            {
                return false;
            }

            var holder = new GameObject("Studio decal check") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var projector = holder.AddComponent<DecalProjector>();
                projector.material = material;
                return projector.IsValid();
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        /// <summary>Adds the Decal Renderer Feature to every Universal Renderer that lacks it. Returns how many it changed.</summary>
        public static int EnableDecals()
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null)
            {
                return 0;
            }

            var added = 0;
            var list = asset.rendererDataList;
            for (var i = 0; i < list.Length; i++)
            {
                if (list[i] is UniversalRendererData data && !data.TryGetRendererFeature<DecalRendererFeature>(out _))
                {
                    AddFeature(data);
                    added++;
                }
            }

            return added;
        }

        /// <summary>The same steps as the "Add Renderer Feature" button of the renderer's Inspector.</summary>
        private static void AddFeature(ScriptableRendererData data)
        {
            var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
            feature.name = "Decal";
            feature.hideFlags |= HideFlags.HideInHierarchy;
            Undo.RegisterCreatedObjectUndo(feature, "Studio Decals: Enable decals");

            if (EditorUtility.IsPersistent(data))
            {
                AssetDatabase.AddObjectToAsset(feature, data);
            }

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var serialized = new SerializedObject(data);
            var features = serialized.FindProperty("m_RendererFeatures");
            var map = serialized.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            serialized.ApplyModifiedProperties();

            EditorUtility.SetDirty(data);
            if (EditorUtility.IsPersistent(data))
            {
                AssetDatabase.SaveAssetIfDirty(data);
            }
        }

        // ---- Making decals ----

        /// <summary>Sets a projector up from the options. The box starts at the projector and goes <c>Depth</c> metres along +Z.</summary>
        public static void Configure(DecalProjector projector, Material material, DecalOptions options, DecalScaleMode scaleMode)
        {
            var o = options.Clamped();
            projector.material = material;
            projector.size = new Vector3(o.Width, o.Height, o.Depth);
            projector.pivot = DecalGeometry.BoxPivot(o.Depth);
            projector.drawDistance = o.DrawDistance;
            projector.fadeScale = o.FadeScale;
            projector.startAngleFade = o.StartAngleFade;
            projector.endAngleFade = o.EndAngleFade;
            projector.scaleMode = scaleMode;
        }

        /// <summary>
        /// A prefab-ready object: an empty root with the projector below it, turned to project along the root's -Y.
        /// With the Prefab Painter's Align to Normal at 1 the root's up is the surface normal, so the decal lies flat.
        /// Scaling the root scales the decal.
        /// </summary>
        public static GameObject BuildPrefabObject(Material material, DecalOptions options)
        {
            var o = options.Clamped();
            var root = new GameObject("Decal_" + material.name);
            var child = new GameObject("Projector");
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = DecalGeometry.PrefabProjectorPosition(o.Depth);
            child.transform.localRotation = DecalGeometry.PrefabProjectorRotation();
            Configure(child.AddComponent<DecalProjector>(), material, o, DecalScaleMode.InheritFromHierarchy);
            return root;
        }

        /// <summary>Saves one prefab per material in the folder of the options and returns them.</summary>
        public static List<GameObject> CreatePrefabs(IReadOnlyList<Material> materials, DecalOptions options)
        {
            var o = options.Clamped();
            EnsureFolder(o.Folder);

            var result = new List<GameObject>();
            foreach (var material in materials)
            {
                if (material == null)
                {
                    continue;
                }

                var root = BuildPrefabObject(material, o);
                try
                {
                    var path = AssetDatabase.GenerateUniqueAssetPath($"{o.Folder}/{root.name}.prefab");
                    result.Add(PrefabUtility.SaveAsPrefabAsset(root, path));
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            return result;
        }

        /// <summary>
        /// Puts a decal on the surface in the middle of the Scene view, lying flat and facing away from it. When there
        /// is no surface it goes on the ground plane. Returns null when there is no Scene view.
        /// </summary>
        public static GameObject PlaceInSceneView(Material material, DecalOptions options)
        {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null || sceneView.camera == null)
            {
                return null;
            }

            var ray = sceneView.camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!PrefabSurface.TryHit(ray, null, out var point, out var normal))
            {
                point = sceneView.pivot;
                normal = Vector3.up;
            }

            return PlaceAt(material, options, point, normal, Random.Range(0f, 360f));
        }

        public static GameObject PlaceAt(Material material, DecalOptions options, Vector3 point, Vector3 normal, float rollDegrees)
        {
            var o = options.Clamped();
            DecalGeometry.FreePose(point, normal, o.Depth, rollDegrees, out var position, out var rotation);

            var gameObject = new GameObject(material != null ? "Decal " + material.name : "Decal");
            Undo.RegisterCreatedObjectUndo(gameObject, "Studio Decals: Place decal");
            gameObject.transform.SetPositionAndRotation(position, rotation);
            Configure(Undo.AddComponent<DecalProjector>(gameObject), material, o, DecalScaleMode.ScaleInvariant);
            Selection.activeGameObject = gameObject;
            return gameObject;
        }

        // ---- Palettes ----

        /// <summary>
        /// Adds decal prefabs to a Prefab Painter palette and sets its Align to Normal to 1, so they lie flat on whatever
        /// is painted. Returns how many were added.
        /// </summary>
        public static int AddToPalette(PrefabPalette palette, IReadOnlyList<GameObject> prefabs)
        {
            Undo.RecordObject(palette, "Studio Decals: Add to palette");
            var added = 0;
            foreach (var prefab in prefabs)
            {
                if (palette.Add(prefab))
                {
                    added++;
                }
            }

            var serialized = new SerializedObject(palette);
            var align = serialized.FindProperty("_alignToNormal");
            if (align != null)
            {
                align.floatValue = 1f;
            }

            var tilt = serialized.FindProperty("_maxTilt");
            if (tilt != null)
            {
                tilt.floatValue = 0f;
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(palette);
            return added;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            var parent = slash > 0 ? path.Substring(0, slash) : "Assets";
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
