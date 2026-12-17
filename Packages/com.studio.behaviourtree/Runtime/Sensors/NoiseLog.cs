using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>A sound that something in the world made: where, how far it carries and when.</summary>
    public readonly struct Noise
    {
        public Noise(Vector3 position, float radius, float time, GameObject source)
        {
            Position = position;
            Radius = Mathf.Max(radius, 0f);
            Time = time;
            Source = source;
        }

        public Vector3 Position { get; }

        /// <summary>How far the sound carries, in metres, for a listener with normal hearing.</summary>
        public float Radius { get; }

        /// <summary>When it was made, in the same clock as the behaviour trees (<c>Time.time</c>).</summary>
        public float Time { get; }

        /// <summary>The object that made it, so its own listeners can ignore it. May be null.</summary>
        public GameObject Source { get; }
    }

    /// <summary>
    /// The recent noises, kept in a small ring so a game with many sources never grows it. The logic is plain C# (no scene
    /// needed), so what a listener hears can be tested exactly.
    /// </summary>
    public sealed class NoiseLog
    {
        public const int Capacity = 64;

        private readonly List<Noise> _noises = new List<Noise>(Capacity);

        public int Count => _noises.Count;

        public IReadOnlyList<Noise> Noises => _noises;

        public void Add(Noise noise)
        {
            if (_noises.Count >= Capacity)
            {
                _noises.RemoveAt(0);
            }

            _noises.Add(noise);
        }

        public void Clear()
        {
            _noises.Clear();
        }

        /// <summary>Forgets the noises older than <paramref name="maxAge"/> seconds.</summary>
        public void Prune(float now, float maxAge)
        {
            _noises.RemoveAll(noise => now - noise.Time > maxAge);
        }

        /// <summary>
        /// Finds the noise a listener hears: made after <paramref name="afterTime"/>, no older than <paramref name="maxAge"/>,
        /// not made by <paramref name="ignore"/>, and close enough. The distance is multiplied by what
        /// <paramref name="distanceFactor"/> returns (for example 2 behind a wall). The nearest one wins.
        /// </summary>
        public bool TryHear(
            Vector3 listener,
            float hearing,
            float now,
            float maxAge,
            float afterTime,
            GameObject ignore,
            Func<Vector3, Vector3, float> distanceFactor,
            out Noise heard)
        {
            heard = default;
            var best = float.MaxValue;
            var found = false;

            for (var i = 0; i < _noises.Count; i++)
            {
                var noise = _noises[i];
                if (noise.Time <= afterTime || now - noise.Time > maxAge || noise.Radius <= 0f)
                {
                    continue;
                }

                if (ignore != null && noise.Source == ignore)
                {
                    continue;
                }

                var distance = Vector3.Distance(listener, noise.Position);
                if (distanceFactor != null)
                {
                    distance *= Mathf.Max(distanceFactor(listener, noise.Position), 0f);
                }

                if (distance > noise.Radius * Mathf.Max(hearing, 0f) || distance >= best)
                {
                    continue;
                }

                best = distance;
                heard = noise;
                found = true;
            }

            return found;
        }
    }

    /// <summary>The world's noises. Anything can call <see cref="Emit"/>; listeners are the Hear Noise nodes of the behaviour trees.</summary>
    public static class NoiseBus
    {
        /// <summary>Noises older than this are dropped from the log, whatever the listeners ask for.</summary>
        public const float MaxAge = 30f;

        public static NoiseLog Log { get; } = new NoiseLog();

        /// <summary>Makes a noise now. <paramref name="source"/> lets its own listeners ignore it.</summary>
        public static void Emit(Vector3 position, float radius, GameObject source = null)
        {
            Log.Prune(Time.time, MaxAge);
            Log.Add(new Noise(position, radius, Time.time, source));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Log.Clear();
        }
    }
}
