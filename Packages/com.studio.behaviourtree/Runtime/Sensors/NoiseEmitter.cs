using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// Makes noises that the Hear Noise nodes can hear. Call <see cref="Emit()"/> from an animation event, a UnityEvent
    /// (a door, a footstep, a gunshot) or from code. Without it a game can still call <c>NoiseBus.Emit</c> directly.
    /// </summary>
    [AddComponentMenu("Studio/AI/Noise Emitter")]
    public sealed class NoiseEmitter : MonoBehaviour
    {
        [Tooltip("How far the noise carries, in metres, for a listener with normal hearing.")]
        [SerializeField, Min(0f)]
        private float _radius = 10f;

        [Tooltip("Lets the listeners on this same object ignore its own noise.")]
        [SerializeField]
        private bool _ignoredByOwnListeners = true;

        public float Radius
        {
            get => _radius;
            set => _radius = Mathf.Max(0f, value);
        }

        public void Emit()
        {
            Emit(_radius);
        }

        public void Emit(float radius)
        {
            NoiseBus.Emit(transform.position, radius, _ignoredByOwnListeners ? gameObject : null);
        }
    }
}
