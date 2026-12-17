using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// The one entry point for loading scenes in a Studio game: asynchronous, with a transition and with events other
    /// modules can listen to. It works on the native <see cref="SceneManager"/>.
    /// </summary>
    public static class StudioScenes
    {
        /// <summary>Key of the editor session value that remembers the scene Play was pressed from.</summary>
        public const string EditorStartKey = "Studio.SceneLoading.StartedFrom";

        private static readonly Dictionary<string, int> s_kept = new Dictionary<string, int>();
        private static SceneLoader s_loader;
        private static SceneLoaderSettings s_settings;
        private static ISceneTransition s_transition;

        /// <summary>A load began. The argument is the group id, or the scene path when a single scene is loaded.</summary>
        public static event Action<string> LoadStarted;

        /// <summary>Overall progress from 0 to 1 while loading.</summary>
        public static event Action<float> ProgressChanged;

        /// <summary>A load finished and the new scenes are active. The argument is what <see cref="LoadStarted"/> reported.</summary>
        public static event Action<string> LoadCompleted;

        /// <summary>A load could not finish: the name of what was loaded and the reason.</summary>
        public static event Action<string, string> LoadFailed;

        /// <summary>True while a load is running. A second request is refused until it ends.</summary>
        public static bool IsLoading => s_loader != null && s_loader.IsLoading;

        /// <summary>The id of the group that was loaded last, or the scene path for a single scene. Empty before the first load.</summary>
        public static string Current { get; private set; } = string.Empty;

        /// <summary>The settings asset of the project, or null when the project has none.</summary>
        public static SceneLoaderSettings Settings
        {
            get
            {
                if (s_settings == null)
                {
                    s_settings = SceneLoaderSettings.Load();
                }

                return s_settings;
            }
        }

        /// <summary>
        /// What is shown while loading. Null means the default fade. A transition component registers itself here when it is
        /// enabled and clears itself when it is disabled.
        /// </summary>
        public static ISceneTransition Transition
        {
            get => s_transition;
            set => s_transition = value;
        }

        /// <summary>
        /// Keeps a scene loaded when a group changes, the way a persistent scene is. Other modules use it for scenes they
        /// load themselves (the cells of World Streaming, for example). Calls are counted: release it as many times as you
        /// kept it.
        /// </summary>
        public static void KeepLoaded(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                return;
            }

            s_kept.TryGetValue(scenePath, out var count);
            s_kept[scenePath] = count + 1;
        }

        /// <summary>Lets a scene kept with <see cref="KeepLoaded"/> be unloaded by the next group load again.</summary>
        public static void ReleaseKept(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath) || !s_kept.TryGetValue(scenePath, out var count))
            {
                return;
            }

            if (count <= 1)
            {
                s_kept.Remove(scenePath);
            }
            else
            {
                s_kept[scenePath] = count - 1;
            }
        }

        internal static IEnumerable<string> KeptScenes => s_kept.Keys;

        /// <summary>Loads a group: its scenes are loaded together and the scenes of the previous group are unloaded.</summary>
        /// <returns>False when the request was refused (a load is running, or the group is not valid); the reason is logged.</returns>
        public static bool Load(SceneGroup group, bool reload = false)
        {
            if (group == null)
            {
                Debug.LogWarning("[Studio Scenes] Cannot load a group that is null.");
                return false;
            }

            if (string.IsNullOrEmpty(group.MainScene))
            {
                Debug.LogWarning("[Studio Scenes] The group '" + group.Id + "' has no main scene.");
                return false;
            }

            return Run(group.Id, group.MainScene, group.AdditiveScenes, reload);
        }

        /// <summary>Loads a group by its id, or a single scene by its path or name when no group has that id.</summary>
        public static bool Load(string idOrScene, bool reload = false)
        {
            var group = Settings == null ? null : Settings.FindGroup(idOrScene);
            if (group != null)
            {
                return Load(group, reload);
            }

            return LoadScene(idOrScene);
        }

        /// <summary>Loads one scene on its own: it becomes the active scene and everything else is unloaded except the persistent scenes.</summary>
        public static bool LoadScene(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                Debug.LogWarning("[Studio Scenes] Cannot load an empty scene name.");
                return false;
            }

            return Run(scenePath, scenePath, null, false);
        }

        /// <summary>Loads the current group (or scene) again.</summary>
        public static bool Reload()
        {
            if (string.IsNullOrEmpty(Current))
            {
                Debug.LogWarning("[Studio Scenes] Nothing has been loaded yet, so there is nothing to reload.");
                return false;
            }

            return Load(Current, true);
        }

        internal static void RaiseStarted(string id)
        {
            Current = id;
            LoadStarted?.Invoke(id);
        }

        internal static void RaiseProgress(float progress)
        {
            ProgressChanged?.Invoke(progress);
        }

        internal static void RaiseCompleted(string id)
        {
            LoadCompleted?.Invoke(id);
        }

        internal static void RaiseFailed(string id, string reason)
        {
            Debug.LogWarning("[Studio Scenes] Could not load '" + id + "': " + reason);
            LoadFailed?.Invoke(id, reason);
        }

        private static bool Run(string id, string main, IReadOnlyList<string> additive, bool reload)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Studio Scenes] Scenes are loaded in Play mode. Use the Scenes window to open them in the editor.");
                return false;
            }

            if (s_loader == null)
            {
                var host = new GameObject("Studio Scene Loader");
                host.hideFlags = HideFlags.HideInHierarchy;
                DontDestroyOnLoad(host);
                s_loader = host.AddComponent<SceneLoader>();
            }

            return s_loader.Begin(id, main, additive, reload);
        }

        private static void DontDestroyOnLoad(GameObject host)
        {
            UnityEngine.Object.DontDestroyOnLoad(host);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_loader = null;
            s_settings = null;
            s_transition = null;
            s_kept.Clear();
            Current = string.Empty;
            LoadStarted = null;
            ProgressChanged = null;
            LoadCompleted = null;
            LoadFailed = null;
        }
    }
}
