using System.Collections.Generic;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>The shape of a collider, as far as the validator cares.</summary>
    public enum ColliderKind
    {
        Box,
        Sphere,
        Capsule,
        Mesh,
        CharacterController,
        Other
    }

    /// <summary>What the validator needs to know about a collider. Plain data, so the rules need no Unity objects.</summary>
    public sealed class ColliderInfo
    {
        public string Path = string.Empty;

        public string SceneName = string.Empty;

        public ColliderKind Kind = ColliderKind.Box;

        public bool IsTrigger;

        /// <summary>For a mesh collider: it is convex.</summary>
        public bool MeshConvex;

        /// <summary>The collider belongs to a Rigidbody (its own or a parent's).</summary>
        public bool HasBody;

        public bool BodyKinematic;

        /// <summary>An axis of the scale is negative.</summary>
        public bool NegativeScale;

        /// <summary>The scale differs between axes.</summary>
        public bool NonUniformScale;

        /// <summary>An Animator or Animation on this object or a parent moves it.</summary>
        public bool Animated;
    }

    /// <summary>What the validator needs to know about a Rigidbody.</summary>
    public sealed class BodyInfo
    {
        public string Path = string.Empty;

        public string SceneName = string.Empty;

        public bool IsKinematic;

        public float Mass = 1f;

        /// <summary>How many colliders belong to this Rigidbody.</summary>
        public int AttachedColliders;

        /// <summary>The object is marked Batching Static, which does not mix with a Rigidbody that moves.</summary>
        public bool BatchingStatic;
    }

    /// <summary>Everything the validator looks at, collected once so the rules are plain functions.</summary>
    public sealed class PhysicsSnapshot
    {
        public readonly List<ColliderInfo> Colliders = new List<ColliderInfo>();

        public readonly List<BodyInfo> Bodies = new List<BodyInfo>();
    }
}
