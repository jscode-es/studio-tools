using System;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Limits for one platform. A limit of 0 means "not measured": that metric is shown but never turns yellow or red.
    /// </summary>
    [Serializable]
    public sealed class PlatformBudget
    {
        public string Name = "PC";

        [Tooltip("Triangles drawn by the scene (only the first LOD level of every LOD group).")]
        public int MaxTriangles = 5000000;

        [Tooltip("Estimated draw calls: one per material slot, and one per material for statically batched objects.")]
        public int MaxDrawCalls = 3000;

        public int MaxMaterials = 500;

        [Tooltip("Memory of the distinct textures in use, in megabytes.")]
        public int MaxTextureMemoryMB = 2048;

        [Tooltip("Memory of the distinct meshes in use, in megabytes.")]
        public int MaxMeshMemoryMB = 512;

        public int MaxRealtimeLights = 8;

        [Tooltip("Lights that render shadow maps at run time.")]
        public int MaxShadowLights = 4;

        public PlatformBudget Clone() => (PlatformBudget)MemberwiseClone();
    }
}
