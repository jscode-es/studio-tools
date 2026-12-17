using System;
using UnityEngine;
using UnityEngine.AI;

namespace Studio.Runtime.Save
{
    [Serializable]
    public sealed class TransformState
    {
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public Vector3 LocalScale = Vector3.one;
    }

    /// <summary>Saves where an object is: position, rotation and scale. Needs a <see cref="Saveable"/> on the same object.</summary>
    [AddComponentMenu("Studio/Save/Saveable Transform")]
    public sealed class SaveableTransform : SaveableState<TransformState>
    {
        public override string StateKey => "transform";

        protected override TransformState Capture()
        {
            return new TransformState
            {
                Position = transform.position,
                Rotation = transform.rotation,
                LocalScale = transform.localScale,
            };
        }

        protected override void Restore(TransformState state)
        {
            // A character controller and a NavMesh agent both fight a direct move: park them for a moment.
            var controller = GetComponent<CharacterController>();
            var controllerWasOn = controller != null && controller.enabled;
            if (controllerWasOn)
            {
                controller.enabled = false;
            }

            transform.SetPositionAndRotation(state.Position, state.Rotation);
            transform.localScale = state.LocalScale;

            if (controllerWasOn)
            {
                controller.enabled = true;
            }

            var agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.Warp(state.Position);
            }
        }
    }
}
