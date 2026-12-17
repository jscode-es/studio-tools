using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Gathers a <see cref="SceneSnapshot"/> from the open scenes in small slices, so a large scene never freezes the editor.
    /// It only reads: nothing in the scene is modified.
    /// </summary>
    /// <remarks>
    /// Counted: mesh renderers and skinned mesh renderers that are enabled and active, lights and mesh colliders.
    /// Not counted: particles, sprites, terrain, UI, trails and lines. Memory sizes are the ones the Editor reports for the
    /// loaded assets, so they follow the import settings of the platform currently selected in Build Settings.
    /// </remarks>
    public sealed class SceneSnapshotCollector
    {
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<MeshCollider> _colliders = new List<MeshCollider>();
        private readonly HashSet<Renderer> _primaryLod = new HashSet<Renderer>();
        private readonly HashSet<Renderer> _anyLod = new HashSet<Renderer>();
        private readonly Dictionary<Object, string> _keys = new Dictionary<Object, string>();
        private readonly Dictionary<Material, string[]> _materialTextures = new Dictionary<Material, string[]>();
        private readonly HashSet<string> _textureScratch = new HashSet<string>();
        private readonly StringBuilder _pathBuilder = new StringBuilder();
        private readonly int _total;
        private int _index;
        private int _keyCounter;

        public SceneSnapshotCollector(IReadOnlyList<Scene> scenes)
        {
            Snapshot = new SceneSnapshot(DescribeScenes(scenes));

            foreach (var scene in scenes)
            {
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    GatherFrom(root);
                }
            }

            _total = _renderers.Count + _lights.Count + _colliders.Count;
        }

        public SceneSnapshot Snapshot { get; }

        public int Total => _total;

        public int Processed => _index;

        public float Progress => _total == 0 ? 1f : (float)_index / _total;

        public bool IsDone => _index >= _total;

        /// <summary>The loaded scenes, in the order they appear in the Hierarchy.</summary>
        public static List<Scene> GetOpenScenes()
        {
            var scenes = new List<Scene>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    scenes.Add(scene);
                }
            }

            return scenes;
        }

        /// <summary>Works for at most <paramref name="budgetMilliseconds"/> and then returns, so the caller can yield to the editor.</summary>
        public void Step(double budgetMilliseconds)
        {
            var watch = Stopwatch.StartNew();
            while (_index < _total)
            {
                CollectItem(_index);
                _index++;

                if (watch.Elapsed.TotalMilliseconds >= budgetMilliseconds)
                {
                    break;
                }
            }
        }

        /// <summary>Triangles drawn by a mesh. Triangle lists and quads are counted; other topologies (lines, points) are not.</summary>
        public static int CountTriangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            var total = 0;
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                var indices = (int)mesh.GetIndexCount(i);
                switch (mesh.GetTopology(i))
                {
                    case MeshTopology.Triangles:
                        total += indices / 3;
                        break;
                    case MeshTopology.Quads:
                        total += indices / 2;
                        break;
                }
            }

            return total;
        }

        // ---- Gathering ----

        private void GatherFrom(GameObject root)
        {
            foreach (var group in root.GetComponentsInChildren<LODGroup>(false))
            {
                var levels = group.GetLODs();
                for (var level = 0; level < levels.Length; level++)
                {
                    var levelRenderers = levels[level].renderers;
                    if (levelRenderers == null)
                    {
                        continue;
                    }

                    foreach (var renderer in levelRenderers)
                    {
                        if (renderer == null)
                        {
                            continue;
                        }

                        _anyLod.Add(renderer);
                        if (level == 0)
                        {
                            _primaryLod.Add(renderer);
                        }
                    }
                }
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(false))
            {
                var isMesh = renderer is MeshRenderer || renderer is SkinnedMeshRenderer;
                if (isMesh && renderer.enabled)
                {
                    _renderers.Add(renderer);
                }
            }

            foreach (var light in root.GetComponentsInChildren<Light>(false))
            {
                if (light.enabled)
                {
                    _lights.Add(light);
                }
            }

            foreach (var collider in root.GetComponentsInChildren<MeshCollider>(false))
            {
                if (collider.enabled)
                {
                    _colliders.Add(collider);
                }
            }
        }

        private void CollectItem(int index)
        {
            if (index < _renderers.Count)
            {
                CollectRenderer(_renderers[index]);
                return;
            }

            index -= _renderers.Count;
            if (index < _lights.Count)
            {
                CollectLight(_lights[index]);
                return;
            }

            CollectCollider(_colliders[index - _lights.Count]);
        }

        private void CollectRenderer(Renderer renderer)
        {
            // The scene can change while the audit is sliced, so a destroyed object is skipped.
            if (renderer == null)
            {
                return;
            }

            Mesh mesh = null;
            var skinned = false;
            var skinnedRenderer = renderer as SkinnedMeshRenderer;
            if (skinnedRenderer != null)
            {
                mesh = skinnedRenderer.sharedMesh;
                skinned = true;
            }
            else
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter != null)
                {
                    mesh = filter.sharedMesh;
                }
            }

            if (mesh == null)
            {
                return;
            }

            var gameObject = renderer.gameObject;
            var info = new SceneRenderableInfo(gameObject.name, PathOf(gameObject.transform), gameObject)
            {
                Triangles = CountTriangles(mesh),
                Vertices = mesh.vertexCount,
                MeshKey = KeyOf(mesh, "mesh"),
                IsSkinned = skinned,
                IsInLodGroup = _anyLod.Contains(renderer),
                IsSecondaryLod = _anyLod.Contains(renderer) && !_primaryLod.Contains(renderer),
            };

            if (!Snapshot.MeshBytes.ContainsKey(info.MeshKey))
            {
                Snapshot.MeshBytes[info.MeshKey] = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
            }

            _textureScratch.Clear();
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null)
                {
                    continue;
                }

                info.MaterialKeys.Add(KeyOf(material, "mat"));
                foreach (var textureKey in TexturesOf(material))
                {
                    _textureScratch.Add(textureKey);
                }
            }

            info.TextureKeys.AddRange(_textureScratch);

            info.IsStaticBatched = (GameObjectUtility.GetStaticEditorFlags(gameObject) & StaticEditorFlags.BatchingStatic) != 0;
            info.IsBatchingCandidate = !info.IsStaticBatched
                                       && !skinned
                                       && gameObject.GetComponentInParent<Rigidbody>() == null
                                       && gameObject.GetComponentInParent<Animator>() == null
                                       && gameObject.GetComponentInParent<Animation>() == null;

            Snapshot.Renderables.Add(info);
        }

        private string[] TexturesOf(Material material)
        {
            if (_materialTextures.TryGetValue(material, out var cached))
            {
                return cached;
            }

            var keys = new List<string>();
            foreach (var propertyName in material.GetTexturePropertyNames())
            {
                var texture = material.GetTexture(propertyName);
                if (texture == null)
                {
                    continue;
                }

                var key = KeyOf(texture, "tex");
                if (!Snapshot.TextureBytes.ContainsKey(key))
                {
                    Snapshot.TextureBytes[key] = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
                }

                if (!keys.Contains(key))
                {
                    keys.Add(key);
                }
            }

            var result = keys.ToArray();
            _materialTextures[material] = result;
            return result;
        }

        private void CollectLight(Light light)
        {
            if (light == null)
            {
                return;
            }

            var bakeType = light.lightmapBakeType;
            var isRealtime = bakeType == LightmapBakeType.Realtime;
            var castsShadows = light.shadows != LightShadows.None;

            Snapshot.Lights.Add(new SceneLightInfo(light.gameObject.name, PathOf(light.transform), light.gameObject)
            {
                IsRealtime = isRealtime,
                HasRealtimeShadows = castsShadows && (isRealtime || bakeType == LightmapBakeType.Mixed),
            });
        }

        private void CollectCollider(MeshCollider collider)
        {
            if (collider == null || collider.sharedMesh == null)
            {
                return;
            }

            Snapshot.MeshColliders.Add(new SceneColliderInfo(collider.gameObject.name, PathOf(collider.transform), collider.gameObject)
            {
                MeshTriangles = CountTriangles(collider.sharedMesh),
                IsConvex = collider.convex,
            });
        }

        // ---- Helpers ----

        private string KeyOf(Object asset, string prefix)
        {
            if (_keys.TryGetValue(asset, out var key))
            {
                return key;
            }

            _keyCounter++;
            key = prefix + _keyCounter.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _keys[asset] = key;
            return key;
        }

        private string PathOf(Transform transform)
        {
            _pathBuilder.Clear();
            for (var current = transform; current != null; current = current.parent)
            {
                if (_pathBuilder.Length > 0)
                {
                    _pathBuilder.Insert(0, '/');
                }

                _pathBuilder.Insert(0, current.name);
            }

            return _pathBuilder.ToString();
        }

        private static string DescribeScenes(IReadOnlyList<Scene> scenes)
        {
            var loaded = new List<string>();
            foreach (var scene in scenes)
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    loaded.Add(string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name);
                }
            }

            if (loaded.Count == 0)
            {
                return null;
            }

            return loaded.Count == 1 ? loaded[0] : $"{loaded[0]} (+{loaded.Count - 1})";
        }
    }
}
