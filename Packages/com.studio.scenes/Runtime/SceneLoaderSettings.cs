using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// The scene loader's configuration for a project: the Bootstrap scene, the scenes that are never unloaded, the scene
    /// groups and the default transition. It is loaded from <c>Resources/StudioSceneLoaderSettings</c> so it is part of
    /// every build.
    /// </summary>
    public sealed class SceneLoaderSettings : ScriptableObject
    {
        /// <summary>Name of the asset under a <c>Resources</c> folder.</summary>
        public const string ResourceName = "StudioSceneLoaderSettings";

        [Tooltip("The scene that starts first and stays loaded: it holds the services every scene needs (loader, audio, screens).")]
        [SerializeField]
        private string _bootstrapScene = string.Empty;

        [Tooltip("Scenes that are never unloaded when a group changes, besides the Bootstrap scene.")]
        [SerializeField]
        private List<string> _persistentScenes = new List<string>();

        [Tooltip("The scene groups that can be loaded by name.")]
        [SerializeField]
        private List<SceneGroup> _groups = new List<SceneGroup>();

        [Tooltip("The group the Bootstrap scene loads when the game starts.")]
        [SerializeField]
        private SceneGroup _startGroup;

        [Tooltip("Length of the fade out and of the fade in, in seconds. 0 switches without a fade.")]
        [Min(0f)]
        [SerializeField]
        private float _fadeSeconds = 0.35f;

        [Tooltip("A load never ends sooner than this, so a loading screen does not flash for a frame. 0 disables it.")]
        [Min(0f)]
        [SerializeField]
        private float _minimumLoadSeconds;

        public string BootstrapScene => _bootstrapScene ?? string.Empty;

        public IReadOnlyList<string> PersistentScenes => _persistentScenes;

        public IReadOnlyList<SceneGroup> Groups => _groups;

        public SceneGroup StartGroup => _startGroup;

        public float FadeSeconds => _fadeSeconds;

        public float MinimumLoadSeconds => _minimumLoadSeconds;

        /// <summary>The settings of the project, or null when none exists yet.</summary>
        public static SceneLoaderSettings Load()
        {
            return Resources.Load<SceneLoaderSettings>(ResourceName);
        }

        /// <summary>The Bootstrap scene followed by the other persistent scenes, without repeats.</summary>
        public List<string> AllPersistentScenes()
        {
            var result = new List<string>();
            if (!string.IsNullOrEmpty(_bootstrapScene))
            {
                result.Add(_bootstrapScene);
            }

            for (var i = 0; i < _persistentScenes.Count; i++)
            {
                if (!string.IsNullOrEmpty(_persistentScenes[i]) && !result.Contains(_persistentScenes[i]))
                {
                    result.Add(_persistentScenes[i]);
                }
            }

            return result;
        }

        /// <summary>Finds a group by id, ignoring case.</summary>
        public SceneGroup FindGroup(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (var i = 0; i < _groups.Count; i++)
            {
                var group = _groups[i];
                if (group != null && string.Equals(group.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return group;
                }
            }

            return null;
        }

        /// <summary>The first group that has the scene as its main scene, or null.</summary>
        public SceneGroup FindGroupWithMain(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                return null;
            }

            for (var i = 0; i < _groups.Count; i++)
            {
                var group = _groups[i];
                if (group != null && string.Equals(group.MainScene, scenePath, StringComparison.Ordinal))
                {
                    return group;
                }
            }

            return null;
        }

        /// <summary>Sets the contents. Used by the editor tools.</summary>
        public void Configure(string bootstrapScene, IEnumerable<string> persistentScenes, IEnumerable<SceneGroup> groups, SceneGroup startGroup)
        {
            _bootstrapScene = bootstrapScene ?? string.Empty;
            _persistentScenes = persistentScenes == null ? new List<string>() : new List<string>(persistentScenes);
            _groups = groups == null ? new List<SceneGroup>() : new List<SceneGroup>(groups);
            _startGroup = startGroup;
        }
    }
}
