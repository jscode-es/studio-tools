using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Per-project settings of the Lighting and Rendering tools, stored in <c>ProjectSettings/StudioRendering.asset</c> so
    /// they are versioned with the project and shared by the whole team.
    /// </summary>
    [FilePath("ProjectSettings/StudioRendering.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class RenderingSettings : ScriptableSingleton<RenderingSettings>
    {
        [Tooltip("Scenes the bake manager bakes, in order.")]
        [SerializeField]
        private List<SceneAsset> _bakeScenes = new List<SceneAsset>();

        [Tooltip("A scene with more enabled realtime lights than this (the sun does not count) is flagged. 0 disables the check.")]
        [Min(0)]
        [SerializeField]
        private int _maxRealtimeLights = 8;

        [Tooltip("A scene with more realtime or mixed lights casting shadows than this is flagged. 0 disables the check.")]
        [Min(0)]
        [SerializeField]
        private int _maxShadowedLights = 4;

        [Tooltip("Flag materials that use Built-in pipeline shaders when the project renders with URP.")]
        [SerializeField]
        private bool _flagBuiltInShaders = true;

        [Tooltip("Mention materials whose Base Map slot is empty. Off by default: a plain colour material is normal.")]
        [SerializeField]
        private bool _flagEmptyBaseMap;

        [Tooltip("Flag static objects whose mesh has no lightmap UVs.")]
        [SerializeField]
        private bool _flagMissingLightmapUv = true;

        [Tooltip("Check the open scenes before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        [Tooltip("Also check every material of the project before a build. Slower on large projects.")]
        [SerializeField]
        private bool _preflightIncludeProjectMaterials;

        public IReadOnlyList<SceneAsset> BakeScenes => _bakeScenes;

        public bool PreflightEnabled => _preflightEnabled;

        public bool PreflightIncludeProjectMaterials => _preflightIncludeProjectMaterials;

        public bool FlagEmptyBaseMap => _flagEmptyBaseMap;

        public RenderRules ToRules()
        {
            return new RenderRules(_maxRealtimeLights, _maxShadowedLights, _flagBuiltInShaders, _flagEmptyBaseMap, _flagMissingLightmapUv);
        }

        /// <summary>The asset paths of the scenes to bake, skipping any that were deleted.</summary>
        public List<string> BakeScenePaths()
        {
            var paths = new List<string>();
            for (var i = 0; i < _bakeScenes.Count; i++)
            {
                if (_bakeScenes[i] != null)
                {
                    paths.Add(AssetDatabase.GetAssetPath(_bakeScenes[i]));
                }
            }

            return paths;
        }

        public bool AddBakeScene(SceneAsset scene)
        {
            if (scene == null || _bakeScenes.Contains(scene))
            {
                return false;
            }

            _bakeScenes.Add(scene);
            SaveSettings();
            return true;
        }

        public void RemoveBakeScene(int index)
        {
            if (index >= 0 && index < _bakeScenes.Count)
            {
                _bakeScenes.RemoveAt(index);
                SaveSettings();
            }
        }

        public void ClearBakeScenes()
        {
            _bakeScenes.Clear();
            SaveSettings();
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
