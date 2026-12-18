using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// A spot on an interactable where the player reaches it: the handle of a door, a lever, a shelf. Put one on a child
    /// object, or several on the same interactable, and place it where the hand goes. Its position gives the height of the
    /// interaction and the prompt follows it; the way it faces (the blue arrow) decides from which side it can be used.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Interaction/Interaction Point")]
    public sealed class InteractionPoint : MonoBehaviour
    {
        [Tooltip("A name for this point, shown in the Scene view, such as 'Handle'.")]
        [SerializeField] private string _label = string.Empty;

        [Tooltip("The furthest the player can be from this point. 0 uses the Max Distance of the interactable.")]
        [SerializeField, Min(0f)] private float _radius;

        [Tooltip("How far to the side of the way this point faces the player may stand. 180 allows any side; 90 allows the front half only; 45 only straight in front.")]
        [SerializeField, Range(1f, 180f)] private float _approachAngle = 180f;

        [Tooltip("Show the prompt over this point. Turn it off for a point that only gives a height.")]
        [SerializeField] private bool _anchorsPrompt = true;

        public string Label => _label;

        public float Radius => _radius;

        public float ApproachAngle => _approachAngle;

        public bool AnchorsPrompt => _anchorsPrompt;

        public Vector3 Position => transform.position;

        public Vector3 Forward => transform.forward;

        public void Configure(string label, float radius, float approachAngle, bool anchorsPrompt)
        {
            _label = label ?? string.Empty;
            _radius = Mathf.Max(0f, radius);
            _approachAngle = Mathf.Clamp(approachAngle, 1f, 180f);
            _anchorsPrompt = anchorsPrompt;
        }

        private void OnDrawGizmos()
        {
            DrawGizmo(false);
        }

        private void OnDrawGizmosSelected()
        {
            DrawGizmo(true);
        }

        private void DrawGizmo(bool selected)
        {
            var position = transform.position;
            var color = selected ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(1f, 0.85f, 0.3f, 0.6f);
            Gizmos.color = color;
            Gizmos.DrawWireSphere(position, 0.06f);

            Gizmos.color = new Color(0.3f, 0.6f, 1f, selected ? 1f : 0.6f);
            Gizmos.DrawLine(position, position + transform.forward * 0.4f);

            if (selected && _approachAngle < 180f)
            {
                // The edges of the cone the player may approach from, flat on the ground plane of the point.
                var flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (flatForward.sqrMagnitude > 0.0001f)
                {
                    flatForward.Normalize();
                    var length = _radius > 0f ? _radius : 1f;
                    Gizmos.DrawLine(position, position + Quaternion.AngleAxis(_approachAngle, Vector3.up) * flatForward * length);
                    Gizmos.DrawLine(position, position + Quaternion.AngleAxis(-_approachAngle, Vector3.up) * flatForward * length);
                }
            }
        }
    }
}
