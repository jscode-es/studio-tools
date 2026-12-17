using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// Put on an art prefab that replaced a blockout piece. It remembers the piece, which stays in the scene
    /// deactivated, so the swap can be undone at any time.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Level Design/Blockout Art Link")]
    public sealed class BlockoutArtLink : MonoBehaviour
    {
        [SerializeField]
        private BlockoutPiece _source;

        /// <summary>The blockout piece this art replaced. Null if it was deleted.</summary>
        public BlockoutPiece Source
        {
            get => _source;
            set => _source = value;
        }
    }
}
