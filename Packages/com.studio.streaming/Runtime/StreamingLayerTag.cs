using UnityEngine;

namespace Studio.Runtime.Streaming
{
    /// <summary>
    /// Tells the world splitter which layer an object belongs to (for example "Details" for props, or "Far" for big buildings).
    /// Objects without it go to the first layer. It has no effect while the game runs.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/World/Streaming Layer Tag")]
    public sealed class StreamingLayerTag : MonoBehaviour
    {
        [Tooltip("The name of a layer of the Streaming World.")]
        [SerializeField]
        private string _layerName = string.Empty;

        public string LayerName => _layerName ?? string.Empty;
    }
}
