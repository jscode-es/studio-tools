using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// A terrain's shape as a base heightmap plus an ordered list of layers. Editing a layer and applying the stack
    /// again rebuilds the terrain from the base, so nothing is ever lost by changing your mind. The base heightmap is
    /// a binary file next to this asset (see <see cref="TerrainHeightStorage"/>).
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainLayerStack", menuName = "Studio/Terrain Layer Stack", order = 520)]
    public sealed class TerrainLayerStack : ScriptableObject
    {
        [SerializeField] private List<TerrainShapeLayer> _layers = new List<TerrainShapeLayer>();
        [SerializeField] private TextAsset _baseData;
        [SerializeField] private bool _hasResult;
        [SerializeField] private int _resultChecksum;

        public List<TerrainShapeLayer> Layers => _layers;

        /// <summary>The saved base heightmap, or null if it is missing.</summary>
        public TextAsset BaseData => _baseData;

        /// <summary>True once the stack has been applied: the terrain is expected to match <see cref="ResultChecksum"/>.</summary>
        public bool HasResult => _hasResult;

        public int ResultChecksum => _resultChecksum;

        public void SetBase(TextAsset baseData)
        {
            _baseData = baseData;
            ClearResult();
        }

        public void MarkApplied(int checksum)
        {
            _hasResult = true;
            _resultChecksum = checksum;
        }

        public void ClearResult()
        {
            _hasResult = false;
            _resultChecksum = 0;
        }
    }
}
