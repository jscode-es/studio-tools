using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.PhysicsTools
{
    /// <summary>
    /// Draws what the physics engine sees: every collider (coloured by what it is), the contact points of collisions,
    /// the triggers that something is inside, and the queries made through <see cref="PhysicsDebug"/>. It draws with
    /// Gizmos, so it shows in the Scene view (also while editing) and in the Game view when Gizmos is on. It is for the
    /// editor: in a build the component does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Physics/Physics Debugger")]
    public sealed class PhysicsDebugger : MonoBehaviour
    {
        [Tooltip("Only colliders on these layers are drawn.")]
        [SerializeField]
        private LayerMask _layers = ~0;

        [SerializeField]
        private bool _drawStatic = true;

        [Tooltip("Colliders with a Rigidbody that moves (awake or asleep).")]
        [SerializeField]
        private bool _drawDynamic = true;

        [Tooltip("Kinematic Rigidbodies and Character Controllers.")]
        [SerializeField]
        private bool _drawKinematic = true;

        [SerializeField]
        private bool _drawTriggers = true;

        [Tooltip("Contact points of collisions (Play mode, Rigidbodies and Character Controllers).")]
        [SerializeField]
        private bool _drawContacts = true;

        [Tooltip("Queries made through PhysicsDebug.Raycast, SphereCast and Linecast.")]
        [SerializeField]
        private bool _drawQueries = true;

        [Tooltip("The most colliders drawn at once. A scene with more is cut, to keep the editor responsive.")]
        [Min(1)]
        [SerializeField]
        private int _maxColliders = 1500;

        [Tooltip("How often the list of colliders is read again.")]
        [Min(0.1f)]
        [SerializeField]
        private float _refreshSeconds = 0.5f;

        [Tooltip("How long contacts and queries stay on screen.")]
        [Min(0.1f)]
        [SerializeField]
        private float _markSeconds = 1.5f;

        public LayerMask Layers
        {
            get => _layers;
            set => _layers = value;
        }

        public bool DrawContacts
        {
            get => _drawContacts;
            set => _drawContacts = value;
        }

        public bool DrawTriggers
        {
            get => _drawTriggers;
            set => _drawTriggers = value;
        }

        /// <summary>How many colliders were found at the last refresh.</summary>
        public int ColliderCount { get; private set; }

        /// <summary>Finds the debugger of the scene, or creates a hidden one that is never saved.</summary>
        public static PhysicsDebugger FindOrCreate()
        {
            var existing = FindAnyObjectByType<PhysicsDebugger>();
            if (existing != null)
            {
                return existing;
            }

            var host = new GameObject("Physics Debugger (Studio)") { hideFlags = HideFlags.DontSave };
            return host.AddComponent<PhysicsDebugger>();
        }

#if UNITY_EDITOR
        private enum Kind
        {
            Static,
            Dynamic,
            Sleeping,
            Kinematic,
            Trigger,
            ActiveTrigger
        }

        private const float ActiveTriggerWindow = 0.25f;

        private readonly List<Collider> _colliders = new List<Collider>();
        private float _nextRefresh;

        private void OnEnable()
        {
            PhysicsDebugData.Recording = true;
            _nextRefresh = 0f;
        }

        private void OnDisable()
        {
            PhysicsDebugData.Recording = false;
            PhysicsDebugData.Clear();
            RemoveRelays();
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                PhysicsDebugData.Prune(_markSeconds);
            }
        }

        private void OnDrawGizmos()
        {
            var now = Time.realtimeSinceStartup;
            if (now >= _nextRefresh)
            {
                Refresh();
                _nextRefresh = now + _refreshSeconds;
            }

            var previousMatrix = Gizmos.matrix;
            var previousColor = Gizmos.color;
            for (var i = 0; i < _colliders.Count; i++)
            {
                var collider = _colliders[i];
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy || collider is TerrainCollider)
                {
                    continue;
                }

                if ((_layers.value & (1 << collider.gameObject.layer)) == 0)
                {
                    continue;
                }

                var kind = Classify(collider);
                if (!ShouldDraw(kind))
                {
                    continue;
                }

                Gizmos.color = ColorOf(kind);
                DrawCollider(collider);
            }

            Gizmos.matrix = Matrix4x4.identity;
            if (_drawContacts)
            {
                DrawContactMarks(now);
            }

            if (_drawQueries)
            {
                DrawQueryMarks(now);
            }

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        private void Refresh()
        {
            _colliders.Clear();
            var found = FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            var count = Mathf.Min(found.Length, _maxColliders);
            for (var i = 0; i < count; i++)
            {
                _colliders.Add(found[i]);
            }

            ColliderCount = found.Length;

            if (Application.isPlaying && (_drawContacts || _drawTriggers))
            {
                AddRelays();
            }
        }

        private static void AddRelays()
        {
            var bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude);
            for (var i = 0; i < bodies.Length; i++)
            {
                EnsureRelay(bodies[i].gameObject);
            }

            var controllers = FindObjectsByType<CharacterController>(FindObjectsInactive.Exclude);
            for (var i = 0; i < controllers.Length; i++)
            {
                EnsureRelay(controllers[i].gameObject);
            }
        }

        private static void EnsureRelay(GameObject target)
        {
            if (target.GetComponent<PhysicsContactRelay>() == null)
            {
                var relay = target.AddComponent<PhysicsContactRelay>();
                relay.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
            }
        }

        private static void RemoveRelays()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            var relays = FindObjectsByType<PhysicsContactRelay>(FindObjectsInactive.Include);
            for (var i = 0; i < relays.Length; i++)
            {
                Destroy(relays[i]);
            }
        }

        private static Kind Classify(Collider collider)
        {
            if (collider.isTrigger)
            {
                return PhysicsDebugData.IsTriggerActive(collider, ActiveTriggerWindow) ? Kind.ActiveTrigger : Kind.Trigger;
            }

            if (collider is CharacterController)
            {
                return Kind.Kinematic;
            }

            var body = collider.attachedRigidbody;
            if (body == null)
            {
                return Kind.Static;
            }

            if (body.isKinematic)
            {
                return Kind.Kinematic;
            }

            return body.IsSleeping() ? Kind.Sleeping : Kind.Dynamic;
        }

        private bool ShouldDraw(Kind kind)
        {
            switch (kind)
            {
                case Kind.Static:
                    return _drawStatic;
                case Kind.Dynamic:
                case Kind.Sleeping:
                    return _drawDynamic;
                case Kind.Kinematic:
                    return _drawKinematic;
                default:
                    return _drawTriggers;
            }
        }

        private static Color ColorOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Static:
                    return new Color(0.3f, 0.85f, 0.4f, 0.9f);
                case Kind.Dynamic:
                    return new Color(0.3f, 0.7f, 1f, 0.95f);
                case Kind.Sleeping:
                    return new Color(0.55f, 0.6f, 0.7f, 0.8f);
                case Kind.Kinematic:
                    return new Color(1f, 0.85f, 0.25f, 0.95f);
                case Kind.ActiveTrigger:
                    return new Color(1f, 0.25f, 0.9f, 1f);
                default:
                    return new Color(0.75f, 0.4f, 0.95f, 0.8f);
            }
        }

        private static void DrawCollider(Collider collider)
        {
            var t = collider.transform;
            var box = collider as BoxCollider;
            if (box != null)
            {
                Gizmos.matrix = Matrix4x4.TRS(t.position, t.rotation, t.lossyScale);
                Gizmos.DrawWireCube(box.center, box.size);
                return;
            }

            var sphere = collider as SphereCollider;
            if (sphere != null)
            {
                var scale = t.lossyScale;
                var largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawWireSphere(t.TransformPoint(sphere.center), sphere.radius * largest);
                return;
            }

            var capsule = collider as CapsuleCollider;
            if (capsule != null)
            {
                Gizmos.matrix = Matrix4x4.identity;
                DrawCapsule(capsule);
                return;
            }

            Gizmos.matrix = Matrix4x4.identity;
            var bounds = collider.bounds;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }

        private static void DrawCapsule(CapsuleCollider capsule)
        {
            var t = capsule.transform;
            var scale = t.lossyScale;
            var direction = capsule.direction;
            var axisScale = Mathf.Abs(scale[direction]);
            var radialScale = 0f;
            for (var i = 0; i < 3; i++)
            {
                if (i != direction)
                {
                    radialScale = Mathf.Max(radialScale, Mathf.Abs(scale[i]));
                }
            }

            var radius = capsule.radius * radialScale;
            var height = Mathf.Max(capsule.height * axisScale, radius * 2f);
            var axis = direction == 0 ? t.right : direction == 1 ? t.up : t.forward;
            var centre = t.TransformPoint(capsule.center);
            var half = axis * (height * 0.5f - radius);
            var top = centre + half;
            var bottom = centre - half;

            Gizmos.DrawWireSphere(top, radius);
            Gizmos.DrawWireSphere(bottom, radius);

            var side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 0.0001f)
            {
                side = Vector3.Cross(axis, Vector3.right);
            }

            side = side.normalized * radius;
            var other = Vector3.Cross(axis, side).normalized * radius;
            Gizmos.DrawLine(top + side, bottom + side);
            Gizmos.DrawLine(top - side, bottom - side);
            Gizmos.DrawLine(top + other, bottom + other);
            Gizmos.DrawLine(top - other, bottom - other);
        }

        private void DrawContactMarks(float now)
        {
            var contacts = PhysicsDebugData.Contacts;
            for (var i = 0; i < contacts.Count; i++)
            {
                var mark = contacts[i];
                if ((_layers.value & (1 << mark.Layer)) == 0)
                {
                    continue;
                }

                var fade = Mathf.Clamp01(1f - (now - mark.Stamp) / _markSeconds);
                Gizmos.color = new Color(1f, 0.35f, 0.25f, fade);
                Gizmos.DrawSphere(mark.Point, 0.05f);
                Gizmos.DrawLine(mark.Point, mark.Point + mark.Normal * 0.4f);
            }
        }

        private void DrawQueryMarks(float now)
        {
            var rays = PhysicsDebugData.Rays;
            for (var i = 0; i < rays.Count; i++)
            {
                var mark = rays[i];
                var fade = Mathf.Clamp01(1f - (now - mark.Stamp) / _markSeconds);
                Gizmos.color = mark.Hit ? new Color(1f, 0.3f, 0.25f, fade) : new Color(0.4f, 0.9f, 0.4f, fade);
                Gizmos.DrawLine(mark.Start, mark.End);
                if (mark.Radius > 0f)
                {
                    Gizmos.DrawWireSphere(mark.End, mark.Radius);
                }
                else if (mark.Hit)
                {
                    Gizmos.DrawSphere(mark.End, 0.06f);
                }
            }
        }
#endif
    }
}
