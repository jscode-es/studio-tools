using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.PhysicsTools
{
    /// <summary>
    /// Short-lived records of what the physics engine did, so the <see cref="PhysicsDebugger"/> can draw it: contact
    /// points, triggers that are being entered and the raycasts that went through <see cref="PhysicsDebug"/>. Old records
    /// are dropped, and nothing is stored while no debugger is enabled.
    /// </summary>
    public static class PhysicsDebugData
    {
        private const int MaxMarks = 256;

        private static readonly List<ContactMark> s_contacts = new List<ContactMark>();
        private static readonly List<RayMark> s_rays = new List<RayMark>();
        private static readonly Dictionary<Collider, float> s_triggers = new Dictionary<Collider, float>();
        private static readonly List<Collider> s_expired = new List<Collider>();

        /// <summary>One point where two colliders touched.</summary>
        public struct ContactMark
        {
            public Vector3 Point;
            public Vector3 Normal;
            public int Layer;
            public float Stamp;
        }

        /// <summary>One physics query: where it started, where it ended and whether it hit something.</summary>
        public struct RayMark
        {
            public Vector3 Start;
            public Vector3 End;
            public float Radius;
            public bool Hit;
            public float Stamp;
        }

        /// <summary>True while a debugger is enabled. Records are only kept then.</summary>
        public static bool Recording { get; set; }

        public static IReadOnlyList<ContactMark> Contacts => s_contacts;

        public static IReadOnlyList<RayMark> Rays => s_rays;

        public static void AddContact(Vector3 point, Vector3 normal, int layer)
        {
            if (!Recording)
            {
                return;
            }

            if (s_contacts.Count >= MaxMarks)
            {
                s_contacts.RemoveAt(0);
            }

            s_contacts.Add(new ContactMark { Point = point, Normal = normal, Layer = layer, Stamp = Time.realtimeSinceStartup });
        }

        public static void AddRay(Vector3 start, Vector3 end, float radius, bool hit)
        {
            if (!Recording)
            {
                return;
            }

            if (s_rays.Count >= MaxMarks)
            {
                s_rays.RemoveAt(0);
            }

            s_rays.Add(new RayMark { Start = start, End = end, Radius = radius, Hit = hit, Stamp = Time.realtimeSinceStartup });
        }

        public static void MarkTrigger(Collider trigger)
        {
            if (Recording && trigger != null)
            {
                s_triggers[trigger] = Time.realtimeSinceStartup;
            }
        }

        /// <summary>True when something has been inside the trigger during the last <paramref name="window"/> seconds.</summary>
        public static bool IsTriggerActive(Collider trigger, float window)
        {
            return trigger != null && s_triggers.TryGetValue(trigger, out var stamp) && Time.realtimeSinceStartup - stamp <= window;
        }

        /// <summary>Drops the records older than <paramref name="lifetime"/> seconds.</summary>
        public static void Prune(float lifetime)
        {
            var now = Time.realtimeSinceStartup;
            s_contacts.RemoveAll(mark => now - mark.Stamp > lifetime);
            s_rays.RemoveAll(mark => now - mark.Stamp > lifetime);

            s_expired.Clear();
            foreach (var pair in s_triggers)
            {
                if (pair.Key == null || now - pair.Value > lifetime)
                {
                    s_expired.Add(pair.Key);
                }
            }

            for (var i = 0; i < s_expired.Count; i++)
            {
                s_triggers.Remove(s_expired[i]);
            }
        }

        public static void Clear()
        {
            s_contacts.Clear();
            s_rays.Clear();
            s_triggers.Clear();
        }
    }
}
