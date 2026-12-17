using UnityEngine;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// Lets a UnityEvent load scenes without writing code: connect a button's On Click (for example in a UI Kit Screen
    /// Controller) to one of these methods.
    /// </summary>
    [AddComponentMenu("Studio/Scenes/Scene Load Trigger")]
    public sealed class SceneLoadTrigger : MonoBehaviour
    {
        [Tooltip("The group the Load Group method loads.")]
        [SerializeField]
        private SceneGroup _group;

        /// <summary>Loads the group set on this component.</summary>
        public void LoadGroup()
        {
            StudioScenes.Load(_group);
        }

        /// <summary>Loads a group by id, or a scene by path or name.</summary>
        public void Load(string idOrScene)
        {
            StudioScenes.Load(idOrScene);
        }

        /// <summary>Loads the current group (or scene) again.</summary>
        public void Reload()
        {
            StudioScenes.Reload();
        }
    }
}
