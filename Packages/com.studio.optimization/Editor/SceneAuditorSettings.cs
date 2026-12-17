using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Per-project settings of the Scene Auditor, stored in <c>ProjectSettings/StudioSceneAuditor.asset</c>
    /// so the budgets are versioned with the project and shared by the whole team.
    /// </summary>
    [FilePath("ProjectSettings/StudioSceneAuditor.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class SceneAuditorSettings : ScriptableSingleton<SceneAuditorSettings>
    {
        [Tooltip("Budgets per platform. Add one per target the studio ships to. A limit of 0 means not measured.")]
        [SerializeField]
        private List<PlatformBudget> _platforms = DefaultPlatforms();

        [Tooltip("A metric turns yellow when it reaches this fraction of its limit.")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float _warningRatio = 0.75f;

        [Tooltip("How many objects the most-expensive list shows.")]
        [Min(1)]
        [SerializeField]
        private int _topCount = 20;

        [Tooltip("Objects with at least this many triangles and no LOD group are suggested for LODs. 0 disables the check.")]
        [Min(0)]
        [SerializeField]
        private int _lodTriangleThreshold = 5000;

        [Tooltip("Mesh colliders on meshes with at most this many triangles are suggested to become primitive colliders. 0 disables the check.")]
        [Min(0)]
        [SerializeField]
        private int _simpleColliderMaxTriangles = 24;

        [Tooltip("Non-convex mesh colliders above this many triangles are flagged as heavy. 0 disables the check.")]
        [Min(0)]
        [SerializeField]
        private int _heavyColliderTriangles = 10000;

        [Tooltip("Audit the open scene(s) before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        [Tooltip("Name of the platform whose budget the pre-build check and a new window start with.")]
        [SerializeField]
        private string _defaultPlatform = "PC";

        [Tooltip("Stop the build when a metric is over its budget. Off: the build continues and the report only warns.")]
        [SerializeField]
        private bool _blockBuildWhenOverBudget;

        public IReadOnlyList<PlatformBudget> Platforms => _platforms;

        public bool PreflightEnabled => _preflightEnabled;

        public bool BlockBuildWhenOverBudget => _blockBuildWhenOverBudget;

        public string DefaultPlatform => _defaultPlatform;

        /// <summary>The budget with the given name, or the first one when the name is unknown. Never null.</summary>
        public PlatformBudget FindPlatform(string name)
        {
            foreach (var platform in _platforms)
            {
                if (platform != null && string.Equals(platform.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return platform;
                }
            }

            foreach (var platform in _platforms)
            {
                if (platform != null)
                {
                    return platform;
                }
            }

            return new PlatformBudget();
        }

        /// <summary>Immutable copy of the current settings for one audit.</summary>
        public SceneAuditorRules ToRules(PlatformBudget budget, SceneObjectSort sort)
        {
            return new SceneAuditorRules(
                budget,
                _topCount,
                _lodTriangleThreshold,
                _simpleColliderMaxTriangles,
                _heavyColliderTriangles,
                _warningRatio,
                sort);
        }

        public void SaveSettings()
        {
            Save(true);
        }

        private static List<PlatformBudget> DefaultPlatforms()
        {
            return new List<PlatformBudget>
            {
                new PlatformBudget(),
                new PlatformBudget
                {
                    Name = "Mobile",
                    MaxTriangles = 300000,
                    MaxDrawCalls = 250,
                    MaxMaterials = 60,
                    MaxTextureMemoryMB = 256,
                    MaxMeshMemoryMB = 64,
                    MaxRealtimeLights = 2,
                    MaxShadowLights = 1,
                },
                new PlatformBudget
                {
                    Name = "Console",
                    MaxTriangles = 3000000,
                    MaxDrawCalls = 2000,
                    MaxMaterials = 300,
                    MaxTextureMemoryMB = 1024,
                    MaxMeshMemoryMB = 256,
                    MaxRealtimeLights = 8,
                    MaxShadowLights = 3,
                },
            };
        }
    }
}
