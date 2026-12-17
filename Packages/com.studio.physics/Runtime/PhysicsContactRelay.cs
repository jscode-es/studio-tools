using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.PhysicsTools
{
    /// <summary>
    /// Listens to the collisions of one object and passes them to <see cref="PhysicsDebugData"/>. The
    /// <see cref="PhysicsDebugger"/> adds it, hidden and never saved, to Rigidbodies and Character Controllers while it
    /// runs, and removes it when it is disabled.
    /// </summary>
    internal sealed class PhysicsContactRelay : MonoBehaviour
    {
        private const int MaxPointsPerCollision = 4;

        private static readonly List<Collider> s_ownColliders = new List<Collider>();

        private void OnCollisionEnter(Collision collision)
        {
            Record(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            Record(collision);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.isTrigger)
            {
                PhysicsDebugData.MarkTrigger(other);
                return;
            }

            GetComponents(s_ownColliders);
            for (var i = 0; i < s_ownColliders.Count; i++)
            {
                if (s_ownColliders[i].isTrigger)
                {
                    PhysicsDebugData.MarkTrigger(s_ownColliders[i]);
                }
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            PhysicsDebugData.AddContact(hit.point, hit.normal, gameObject.layer);
        }

        private void Record(Collision collision)
        {
            var count = Mathf.Min(collision.contactCount, MaxPointsPerCollision);
            for (var i = 0; i < count; i++)
            {
                var contact = collision.GetContact(i);
                PhysicsDebugData.AddContact(contact.point, contact.normal, gameObject.layer);
            }
        }
    }
}
