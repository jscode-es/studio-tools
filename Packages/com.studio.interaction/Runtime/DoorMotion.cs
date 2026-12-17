using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>The timing of doors and levers: how far open they are and how the movement is eased.</summary>
    public static class DoorMotion
    {
        /// <summary>Moves the progress (0 closed, 1 open) towards its goal. A zero duration jumps straight there.</summary>
        public static float Step(float progress, bool open, float deltaTime, float duration)
        {
            var goal = open ? 1f : 0f;
            if (duration <= 0f)
            {
                return goal;
            }

            return Mathf.MoveTowards(progress, goal, Mathf.Max(0f, deltaTime) / duration);
        }

        /// <summary>Smooth start and stop.</summary>
        public static float Ease(float progress)
        {
            var t = Mathf.Clamp01(progress);
            return t * t * (3f - 2f * t);
        }
    }
}
