using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Turns the colliders and Rigidbodies of the loaded scenes into a <see cref="PhysicsSnapshot"/>. The objects are
    /// listed at once (one call), and then each one is read a few at a time by the caller, so a large scene never freezes
    /// the editor.
    /// </summary>
    public sealed class PhysicsSnapshotCollector
    {
        private const float UniformTolerance = 1.001f;

        private readonly PhysicsSnapshot _snapshot = new PhysicsSnapshot();
        private readonly List<Action> _steps = new List<Action>();

        public PhysicsSnapshot Snapshot => _snapshot;

        /// <summary>The work still to do, one small step each. Run them all to finish the snapshot.</summary>
        public IList<Action> Steps => _steps;

        public static PhysicsSnapshotCollector Prepare()
        {
            var collector = new PhysicsSnapshotCollector();

            var colliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
            for (var i = 0; i < colliders.Length; i++)
            {
                var collider = colliders[i];
                collector._steps.Add(() => collector.ReadCollider(collider));
            }

            var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include);
            for (var i = 0; i < bodies.Length; i++)
            {
                var body = bodies[i];
                collector._steps.Add(() => collector.ReadBody(body));
            }

            return collector;
        }

        private void ReadCollider(Collider collider)
        {
            if (collider == null || EditorUtility.IsPersistent(collider))
            {
                return;
            }

            var body = collider.attachedRigidbody;
            var scale = collider.transform.lossyScale;
            var meshCollider = collider as MeshCollider;
            _snapshot.Colliders.Add(new ColliderInfo
            {
                Path = ObjectPath(collider.transform),
                SceneName = collider.gameObject.scene.name,
                Kind = KindOf(collider),
                IsTrigger = collider.isTrigger,
                MeshConvex = meshCollider != null && meshCollider.convex,
                HasBody = body != null,
                BodyKinematic = body != null && body.isKinematic,
                NegativeScale = scale.x < 0f || scale.y < 0f || scale.z < 0f,
                NonUniformScale = IsNonUniform(scale),
                Animated = collider.GetComponentInParent<Animator>(true) != null || collider.GetComponentInParent<Animation>(true) != null,
            });
        }

        private void ReadBody(Rigidbody body)
        {
            if (body == null || EditorUtility.IsPersistent(body))
            {
                return;
            }

            var attached = 0;
            var colliders = body.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                if (colliders[i].attachedRigidbody == body)
                {
                    attached++;
                }
            }

            var flags = GameObjectUtility.GetStaticEditorFlags(body.gameObject);
            _snapshot.Bodies.Add(new BodyInfo
            {
                Path = ObjectPath(body.transform),
                SceneName = body.gameObject.scene.name,
                IsKinematic = body.isKinematic,
                Mass = body.mass,
                AttachedColliders = attached,
                BatchingStatic = (flags & StaticEditorFlags.BatchingStatic) != 0,
            });
        }

        private static ColliderKind KindOf(Collider collider)
        {
            if (collider is CharacterController)
            {
                return ColliderKind.CharacterController;
            }

            if (collider is BoxCollider)
            {
                return ColliderKind.Box;
            }

            if (collider is SphereCollider)
            {
                return ColliderKind.Sphere;
            }

            if (collider is CapsuleCollider)
            {
                return ColliderKind.Capsule;
            }

            return collider is MeshCollider ? ColliderKind.Mesh : ColliderKind.Other;
        }

        private static bool IsNonUniform(Vector3 scale)
        {
            var x = Mathf.Abs(scale.x);
            var y = Mathf.Abs(scale.y);
            var z = Mathf.Abs(scale.z);
            var min = Mathf.Min(x, Mathf.Min(y, z));
            var max = Mathf.Max(x, Mathf.Max(y, z));
            return min > 0f && max / min > UniformTolerance;
        }

        private static string ObjectPath(Transform transform)
        {
            var path = transform.name;
            var parent = transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }
    }
}
