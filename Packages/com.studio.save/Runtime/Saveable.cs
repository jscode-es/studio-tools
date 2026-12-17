using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// Marks a scene object as saveable. It has a unique id, and it saves and restores every component on the same
    /// object that implements <see cref="ISaveableState"/> (derive from <see cref="SaveableState{T}"/>), plus whether
    /// the object was active. The id lets the save find the object again when the scene is loaded.
    /// </summary>
    /// <remarks>
    /// Only objects that exist in the scene are saved and restored. Objects created while playing are the game's job:
    /// record them in an <see cref="ISaveSection"/> and recreate them when it is restored.
    /// </remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Save/Saveable")]
    public sealed class Saveable : MonoBehaviour
    {
        [Tooltip("Unique in the scene and stable between sessions. Created automatically; do not copy it by hand.")]
        [SerializeField]
        private string _id;

        [Tooltip("Also save whether the object was active, and restore it.")]
        [SerializeField]
        private bool _saveActiveState = true;

        private readonly List<ISaveableState> _states = new List<ISaveableState>();

        public string Id => _id;

        public bool SaveActiveState => _saveActiveState;

        /// <summary>Sets the id. Used by the editor tools and tests; a saved object must keep its id.</summary>
        public void AssignId(string id)
        {
            _id = id;
        }

        /// <summary>Collects the state of this object. Problems found are added to the list.</summary>
        public SaveEntity Capture(IList<string> problems)
        {
            var entity = new SaveEntity { Id = _id, Active = gameObject.activeSelf };
            var keys = new HashSet<string>();

            GetComponents(_states);
            foreach (var state in _states)
            {
                var key = state.StateKey;
                if (string.IsNullOrEmpty(key) || !keys.Add(key))
                {
                    problems.Add($"'{name}' has two state components with the key '{key}'. Override StateKey in one of them.");
                    continue;
                }

                string json;
                try
                {
                    json = state.CaptureState();
                }
                catch (Exception exception)
                {
                    problems.Add($"'{name}' could not capture '{key}': {exception.Message}");
                    continue;
                }

                if (json != null)
                {
                    entity.States.Add(new SaveBlock { Key = key, Json = json });
                }
            }

            return entity;
        }

        /// <summary>Puts the saved state back. Problems found are added to the list.</summary>
        public void Restore(SaveEntity entity, IList<string> problems)
        {
            GetComponents(_states);
            foreach (var block in entity.States)
            {
                if (block == null)
                {
                    continue;
                }

                ISaveableState target = null;
                foreach (var state in _states)
                {
                    if (state.StateKey == block.Key)
                    {
                        target = state;
                        break;
                    }
                }

                if (target == null)
                {
                    problems.Add($"'{name}' has saved data for '{block.Key}' but no component handles it now.");
                    continue;
                }

                try
                {
                    target.RestoreState(block.Json);
                }
                catch (Exception exception)
                {
                    problems.Add($"'{name}' could not restore '{block.Key}': {exception.Message}");
                }
            }

            if (_saveActiveState && gameObject.activeSelf != entity.Active)
            {
                gameObject.SetActive(entity.Active);
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _id = SaveIdValidator.NewId();
        }
#endif
    }
}
