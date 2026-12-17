using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// The easy way to save an object's data: derive from it, say which data to keep, and put the component next to a
    /// <see cref="Saveable"/>. <typeparamref name="T"/> must be a <c>[Serializable]</c> class with fields Unity's JSON
    /// can store (numbers, strings, bools, vectors, lists of those).
    /// </summary>
    /// <example>
    /// <code>
    /// [Serializable] public class HealthData { public float Current; }
    ///
    /// public class SaveableHealth : SaveableState&lt;HealthData&gt;
    /// {
    ///     protected override HealthData Capture() =&gt; new HealthData { Current = health.Current };
    ///     protected override void Restore(HealthData data) =&gt; health.Current = data.Current;
    /// }
    /// </code>
    /// </example>
    public abstract class SaveableState<T> : MonoBehaviour, ISaveableState where T : class, new()
    {
        /// <summary>Unique among the state components of the same object. The type name by default.</summary>
        public virtual string StateKey => GetType().Name;

        protected abstract T Capture();

        protected abstract void Restore(T state);

        string ISaveableState.CaptureState()
        {
            var state = Capture();
            return state == null ? null : JsonUtility.ToJson(state);
        }

        void ISaveableState.RestoreState(string json)
        {
            var state = JsonUtility.FromJson<T>(json);
            if (state != null)
            {
                Restore(state);
            }
        }
    }
}
