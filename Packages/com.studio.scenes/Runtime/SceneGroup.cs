using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// A main scene plus the additive scenes that go with it (UI, audio, lighting...). Loading the group loads all of
    /// them together and unloads the scenes of the previous group. Scenes are stored by asset path, which is what
    /// <c>SceneManager</c> and the Build Settings use; the inspector lets you pick them as scene assets.
    /// </summary>
    [CreateAssetMenu(fileName = "SceneGroup", menuName = "Studio/Scene Group")]
    public sealed class SceneGroup : ScriptableObject
    {
        [Tooltip("The name used to load the group from code, a UnityEvent or the Debug Console. Letters, numbers, '-' and '_'.")]
        [SerializeField]
        private string _id = string.Empty;

        [Tooltip("The scene that becomes the active scene: its lighting settings and new objects belong to it.")]
        [SerializeField]
        private string _mainScene = string.Empty;

        [Tooltip("Scenes loaded together with the main scene.")]
        [SerializeField]
        private List<string> _additiveScenes = new List<string>();

        /// <summary>The name used to load the group.</summary>
        public string Id => string.IsNullOrEmpty(_id) ? name : _id;

        /// <summary>Asset path of the scene that becomes the active scene.</summary>
        public string MainScene => _mainScene ?? string.Empty;

        /// <summary>Asset paths of the scenes loaded with the main scene.</summary>
        public IReadOnlyList<string> AdditiveScenes => _additiveScenes;

        /// <summary>The main scene followed by the additive ones, without repeats and without empty entries.</summary>
        public List<string> AllScenes()
        {
            var result = new List<string>();
            if (!string.IsNullOrEmpty(_mainScene))
            {
                result.Add(_mainScene);
            }

            for (var i = 0; i < _additiveScenes.Count; i++)
            {
                var path = _additiveScenes[i];
                if (!string.IsNullOrEmpty(path) && !result.Contains(path))
                {
                    result.Add(path);
                }
            }

            return result;
        }

        /// <summary>Sets the group's contents. Used by the editor tools that create groups.</summary>
        public void Configure(string id, string mainScene, IEnumerable<string> additiveScenes)
        {
            _id = id ?? string.Empty;
            _mainScene = mainScene ?? string.Empty;
            _additiveScenes = additiveScenes == null ? new List<string>() : new List<string>(additiveScenes);
        }
    }
}
