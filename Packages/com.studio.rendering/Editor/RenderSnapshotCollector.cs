using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Turns the loaded scenes and, optionally, the project's materials into a <see cref="RenderSnapshot"/>. The scene
    /// objects are listed at once (one call), and then each renderer or material is read a few at a time by the caller,
    /// so a large scene never freezes the editor.
    /// </summary>
    public sealed class RenderSnapshotCollector
    {
        private const string BuiltInMeshPath = "Library/unity default resources";

        private readonly RenderSnapshot _snapshot = new RenderSnapshot();
        private readonly Dictionary<Material, MaterialInfo> _materials = new Dictionary<Material, MaterialInfo>();
        private readonly List<Action> _steps = new List<Action>();

        public RenderSnapshot Snapshot => _snapshot;

        /// <summary>The work still to do, one small step each. Run them all to finish the snapshot.</summary>
        public IList<Action> Steps => _steps;

        /// <summary>Lists what to read: loaded scenes, their renderers and lights, and the project materials when asked.</summary>
        public static RenderSnapshotCollector Prepare(bool includeProjectMaterials, bool flagEmptyBaseMap)
        {
            var collector = new RenderSnapshotCollector();
            collector.ReadGlobals();
            collector.ReadScenes();

            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                collector._steps.Add(() => collector.ReadRenderer(renderer, flagEmptyBaseMap));
            }

            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (var i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                collector._steps.Add(() => collector.ReadLight(light));
            }

            if (includeProjectMaterials)
            {
                var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
                for (var i = 0; i < guids.Length; i++)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    collector._steps.Add(() => collector.ReadMaterialAsset(path, flagEmptyBaseMap));
                }
            }

            return collector;
        }

        private void ReadGlobals()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            _snapshot.PipelineIsUniversal = pipeline != null && pipeline.GetType().Name.IndexOf("Universal", StringComparison.Ordinal) >= 0;
            _snapshot.AmbientUsesSkybox = RenderSettings.ambientMode == AmbientMode.Skybox;
            _snapshot.SkyboxAssigned = RenderSettings.skybox != null;
            _snapshot.ActiveSceneName = SceneManager.GetActiveScene().name;
        }

        private void ReadScenes()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                _snapshot.Scenes.Add(new SceneInfo
                {
                    Name = scene.name,
                    HasLightingData = Lightmapping.GetLightingDataAssetForScene(scene) != null,
                });
            }
        }

        private void ReadRenderer(Renderer renderer, bool flagEmptyBaseMap)
        {
            if (renderer == null || EditorUtility.IsPersistent(renderer))
            {
                return;
            }

            var info = new RendererInfo
            {
                Path = ObjectPath(renderer.transform),
                SceneName = renderer.gameObject.scene.name,
            };

            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    info.EmptySlots++;
                }
                else
                {
                    ReadMaterial(materials[i], AssetDatabase.GetAssetPath(materials[i]), info.Path, flagEmptyBaseMap);
                }
            }

            var meshRenderer = renderer as MeshRenderer;
            if (meshRenderer != null)
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                info.ReceivesLightmaps = (flags & StaticEditorFlags.ContributeGI) != 0 && meshRenderer.receiveGI == ReceiveGI.Lightmaps;
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (mesh != null)
                {
                    var meshPath = AssetDatabase.GetAssetPath(mesh);
                    info.MeshName = mesh.name;
                    info.MeshIsAsset = !string.IsNullOrEmpty(meshPath) && !string.Equals(meshPath, BuiltInMeshPath, StringComparison.Ordinal);
                    info.MeshHasLightmapUv = mesh.HasVertexAttribute(VertexAttribute.TexCoord1);
                }
            }

            _snapshot.Renderers.Add(info);
        }

        private void ReadLight(Light light)
        {
            if (light == null || EditorUtility.IsPersistent(light) || !light.enabled)
            {
                return;
            }

            var bake = light.lightmapBakeType;
            _snapshot.Lights.Add(new LightInfo
            {
                Path = ObjectPath(light.transform),
                SceneName = light.gameObject.scene.name,
                Type = light.type,
                Realtime = bake == LightmapBakeType.Realtime,
                Baked = bake == LightmapBakeType.Baked,
                Mixed = bake == LightmapBakeType.Mixed,
                CastsShadows = light.shadows != LightShadows.None,
            });
        }

        private void ReadMaterialAsset(string path, bool flagEmptyBaseMap)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                ReadMaterial(material, path, string.Empty, flagEmptyBaseMap);
            }
        }

        private void ReadMaterial(Material material, string assetPath, string usedBy, bool flagEmptyBaseMap)
        {
            if (_materials.ContainsKey(material))
            {
                return;
            }

            var shader = material.shader;
            var info = new MaterialInfo
            {
                Name = material.name,
                AssetPath = assetPath ?? string.Empty,
                UsedBy = usedBy ?? string.Empty,
                ShaderName = shader == null ? string.Empty : shader.name,
                ShaderBroken = shader == null || !shader.isSupported || ShaderNames.IsErrorShader(shader.name),
            };

            if (flagEmptyBaseMap && !info.ShaderBroken)
            {
                if (material.HasProperty("_BaseMap"))
                {
                    info.BaseMapEmpty = material.GetTexture("_BaseMap") == null;
                }
                else if (material.HasProperty("_MainTex"))
                {
                    info.BaseMapEmpty = material.GetTexture("_MainTex") == null;
                }
            }

            _materials[material] = info;
            _snapshot.Materials.Add(info);
        }

        private static string ObjectPath(Transform transform)
        {
            var path = transform.name;
            var parent = transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }
    }
}
