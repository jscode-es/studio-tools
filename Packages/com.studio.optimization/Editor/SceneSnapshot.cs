using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>One mesh renderer of the scene, reduced to the numbers the audit needs.</summary>
    public sealed class SceneRenderableInfo
    {
        public SceneRenderableInfo(string name, string path, UnityEngine.Object target)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
            Target = target;
        }

        public string Name { get; }

        /// <summary>Hierarchy path, for example <c>Environment/Rocks/Rock_01</c>.</summary>
        public string Path { get; }

        /// <summary>The scene object, so a row can be selected. May be null in tests.</summary>
        public UnityEngine.Object Target { get; }

        public int Triangles { get; set; }

        public int Vertices { get; set; }

        /// <summary>Key of the mesh, so a mesh shared by many renderers is counted once in memory.</summary>
        public string MeshKey { get; set; } = string.Empty;

        /// <summary>One key per assigned material slot (empty slots are not included).</summary>
        public List<string> MaterialKeys { get; } = new List<string>();

        /// <summary>Keys of the distinct textures used by the renderer's materials.</summary>
        public List<string> TextureKeys { get; } = new List<string>();

        /// <summary>The object is marked Batching Static and its draws can be merged.</summary>
        public bool IsStaticBatched { get; set; }

        /// <summary>Not static, not skinned and not moved by physics or animation: marking it static could batch it.</summary>
        public bool IsBatchingCandidate { get; set; }

        public bool IsSkinned { get; set; }

        public bool IsInLodGroup { get; set; }

        /// <summary>Belongs to a LOD level other than the first. Only one level is drawn at a time, so it is not counted.</summary>
        public bool IsSecondaryLod { get; set; }
    }

    /// <summary>A light of the scene.</summary>
    public sealed class SceneLightInfo
    {
        public SceneLightInfo(string name, string path, UnityEngine.Object target)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
            Target = target;
        }

        public string Name { get; }

        public string Path { get; }

        public UnityEngine.Object Target { get; }

        /// <summary>Lit entirely at run time (not baked, not mixed).</summary>
        public bool IsRealtime { get; set; }

        /// <summary>Renders shadow maps at run time (real-time lights and mixed lights with shadows).</summary>
        public bool HasRealtimeShadows { get; set; }
    }

    /// <summary>A mesh collider of the scene.</summary>
    public sealed class SceneColliderInfo
    {
        public SceneColliderInfo(string name, string path, UnityEngine.Object target)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
            Target = target;
        }

        public string Name { get; }

        public string Path { get; }

        public UnityEngine.Object Target { get; }

        public int MeshTriangles { get; set; }

        public bool IsConvex { get; set; }
    }

    /// <summary>Everything the audit needs to know about the scenes, gathered once and then analysed as often as needed.</summary>
    public sealed class SceneSnapshot
    {
        public SceneSnapshot(string sceneName)
        {
            SceneName = string.IsNullOrEmpty(sceneName) ? "(no scene)" : sceneName;
        }

        public string SceneName { get; }

        public List<SceneRenderableInfo> Renderables { get; } = new List<SceneRenderableInfo>();

        public List<SceneLightInfo> Lights { get; } = new List<SceneLightInfo>();

        public List<SceneColliderInfo> MeshColliders { get; } = new List<SceneColliderInfo>();

        /// <summary>Memory of every mesh, by mesh key.</summary>
        public Dictionary<string, long> MeshBytes { get; } = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>Memory of every texture, by texture key.</summary>
        public Dictionary<string, long> TextureBytes { get; } = new Dictionary<string, long>(StringComparer.Ordinal);
    }
}
