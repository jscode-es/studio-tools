using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    public enum BlackboardValueType
    {
        Bool,
        Int,
        Float,
        Vector3,
        Object,
    }

    /// <summary>A value declared in the tree asset: its name, type and starting value.</summary>
    [Serializable]
    public sealed class BlackboardEntry
    {
        public string Name = "key";
        public BlackboardValueType Type = BlackboardValueType.Object;
        public bool BoolValue;
        public int IntValue;
        public float FloatValue;
        public Vector3 VectorValue;
        public UnityEngine.Object ObjectValue;
    }

    /// <summary>
    /// The shared memory of a running tree: named values that nodes read and write (the target, a destination, a flag).
    /// Plain C#, one per <see cref="BehaviourTreeRunner"/>.
    /// </summary>
    public sealed class Blackboard
    {
        private struct Slot
        {
            public BlackboardValueType Type;
            public float Number;
            public Vector3 Vector;
            public UnityEngine.Object Object;
        }

        private readonly Dictionary<string, Slot> _slots = new Dictionary<string, Slot>();

        public int Count => _slots.Count;

        public IEnumerable<string> Keys => _slots.Keys;

        /// <summary>A blackboard with the values the tree asset declares. Entries without a name are skipped.</summary>
        public static Blackboard FromEntries(IEnumerable<BlackboardEntry> entries)
        {
            var blackboard = new Blackboard();
            if (entries == null)
            {
                return blackboard;
            }

            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Name))
                {
                    continue;
                }

                switch (entry.Type)
                {
                    case BlackboardValueType.Bool:
                        blackboard.SetBool(entry.Name, entry.BoolValue);
                        break;
                    case BlackboardValueType.Int:
                        blackboard.SetInt(entry.Name, entry.IntValue);
                        break;
                    case BlackboardValueType.Float:
                        blackboard.SetFloat(entry.Name, entry.FloatValue);
                        break;
                    case BlackboardValueType.Vector3:
                        blackboard.SetVector3(entry.Name, entry.VectorValue);
                        break;
                    default:
                        blackboard.SetObject(entry.Name, entry.ObjectValue);
                        break;
                }
            }

            return blackboard;
        }

        /// <summary>True when the key holds a value. An Object key whose object is missing or destroyed counts as empty.</summary>
        public bool Has(string key)
        {
            if (string.IsNullOrEmpty(key) || !_slots.TryGetValue(key, out var slot))
            {
                return false;
            }

            return slot.Type != BlackboardValueType.Object || slot.Object != null;
        }

        public bool TryGetType(string key, out BlackboardValueType type)
        {
            if (!string.IsNullOrEmpty(key) && _slots.TryGetValue(key, out var slot))
            {
                type = slot.Type;
                return true;
            }

            type = BlackboardValueType.Object;
            return false;
        }

        public void SetBool(string key, bool value) => Set(key, new Slot { Type = BlackboardValueType.Bool, Number = value ? 1f : 0f });

        public void SetInt(string key, int value) => Set(key, new Slot { Type = BlackboardValueType.Int, Number = value });

        public void SetFloat(string key, float value) => Set(key, new Slot { Type = BlackboardValueType.Float, Number = value });

        public void SetVector3(string key, Vector3 value) => Set(key, new Slot { Type = BlackboardValueType.Vector3, Vector = value });

        public void SetObject(string key, UnityEngine.Object value) => Set(key, new Slot { Type = BlackboardValueType.Object, Object = value });

        public bool GetBool(string key, bool fallback = false)
        {
            return TryGetSlot(key, out var slot) && IsNumeric(slot.Type) ? slot.Number != 0f : fallback;
        }

        public int GetInt(string key, int fallback = 0)
        {
            return TryGetSlot(key, out var slot) && IsNumeric(slot.Type) ? (int)slot.Number : fallback;
        }

        public float GetFloat(string key, float fallback = 0f)
        {
            return TryGetSlot(key, out var slot) && IsNumeric(slot.Type) ? slot.Number : fallback;
        }

        public Vector3 GetVector3(string key, Vector3 fallback = default)
        {
            return TryGetSlot(key, out var slot) && slot.Type == BlackboardValueType.Vector3 ? slot.Vector : fallback;
        }

        /// <summary>The object stored under the key, or null when it is missing, destroyed or of another type.</summary>
        public T GetObject<T>(string key) where T : UnityEngine.Object
        {
            if (TryGetSlot(key, out var slot) && slot.Type == BlackboardValueType.Object)
            {
                return slot.Object as T;
            }

            return null;
        }

        /// <summary>
        /// A world position for the key: a Vector3 as it is, a Transform, Component or GameObject through its position.
        /// </summary>
        public bool TryGetPosition(string key, out Vector3 position)
        {
            position = default;
            if (!TryGetSlot(key, out var slot))
            {
                return false;
            }

            if (slot.Type == BlackboardValueType.Vector3)
            {
                position = slot.Vector;
                return true;
            }

            if (slot.Type != BlackboardValueType.Object || slot.Object == null)
            {
                return false;
            }

            if (slot.Object is Component component)
            {
                position = component.transform.position;
                return true;
            }

            if (slot.Object is GameObject gameObject)
            {
                position = gameObject.transform.position;
                return true;
            }

            return false;
        }

        public bool Remove(string key)
        {
            return !string.IsNullOrEmpty(key) && _slots.Remove(key);
        }

        /// <summary>A short text with the value, for the debugger.</summary>
        public string Describe(string key)
        {
            if (!TryGetSlot(key, out var slot))
            {
                return "(not set)";
            }

            switch (slot.Type)
            {
                case BlackboardValueType.Bool:
                    return slot.Number != 0f ? "true" : "false";
                case BlackboardValueType.Int:
                    return ((int)slot.Number).ToString(CultureInfo.InvariantCulture);
                case BlackboardValueType.Float:
                    return slot.Number.ToString("0.###", CultureInfo.InvariantCulture);
                case BlackboardValueType.Vector3:
                    return slot.Vector.ToString("0.##");
                default:
                    return slot.Object != null ? slot.Object.name : "(none)";
            }
        }

        private static bool IsNumeric(BlackboardValueType type)
        {
            return type == BlackboardValueType.Bool || type == BlackboardValueType.Int || type == BlackboardValueType.Float;
        }

        private bool TryGetSlot(string key, out Slot slot)
        {
            if (string.IsNullOrEmpty(key))
            {
                slot = default;
                return false;
            }

            return _slots.TryGetValue(key, out slot);
        }

        private void Set(string key, Slot slot)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            _slots[key] = slot;
        }
    }
}
