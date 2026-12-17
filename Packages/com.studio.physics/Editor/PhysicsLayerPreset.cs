using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// The layer names and the collision matrix of a project saved as an asset, so every game of the studio can start from
    /// the same physics set-up. Applying it changes project settings, so the window shows a preview and asks first.
    /// </summary>
    [CreateAssetMenu(fileName = "PhysicsLayerPreset", menuName = "Studio/Physics Layer Preset")]
    public sealed class PhysicsLayerPreset : ScriptableObject
    {
        [Serializable]
        public sealed class LayerSlot
        {
            public int Index;
            public string Name = string.Empty;
        }

        [Tooltip("What this set-up is for.")]
        [TextArea(1, 3)]
        [SerializeField]
        private string _description = string.Empty;

        [Tooltip("The layers the preset names (8 to 31). Layers it does not list are left alone.")]
        [SerializeField]
        private List<LayerSlot> _layers = new List<LayerSlot>();

        [SerializeField]
        private uint[] _matrixRows = AllCollideRows();

        public string Description => _description;

        public int LayerCount => _layers.Count;

        public LayerPresetData ToData()
        {
            var data = new LayerPresetData();
            for (var i = 0; i < _layers.Count; i++)
            {
                var slot = _layers[i];
                if (slot != null && slot.Index >= 0 && slot.Index < CollisionMatrix.LayerCount)
                {
                    data.Names[slot.Index] = slot.Name ?? string.Empty;
                }
            }

            data.Matrix = CollisionMatrix.FromRows(_matrixRows);
            return data;
        }

        /// <summary>Stores the layers that have a name (8 to 31) and the matrix.</summary>
        public void Set(LayerPresetData data, string description)
        {
            _layers.Clear();
            for (var i = LayerPlan.FirstUserLayer; i < CollisionMatrix.LayerCount; i++)
            {
                if (!string.IsNullOrEmpty(data.Names[i]))
                {
                    _layers.Add(new LayerSlot { Index = i, Name = data.Names[i] });
                }
            }

            _matrixRows = data.Matrix.ToRows();
            _description = description ?? string.Empty;
        }

        private static uint[] AllCollideRows()
        {
            return CollisionMatrix.AllCollide().ToRows();
        }
    }
}
