#if UNITY_EDITOR || DEBUG
using System.Globalization;
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine;
using UnityEngine.Scripting;

namespace Studio.Runtime.PhysicsTools.DebugCommands
{
    /// <summary>
    /// Physics commands for the Debug Console (only present when the Studio Debug Console package is installed, and only
    /// in the Editor and development builds): read the physics settings, change the time scale and switch the collider
    /// debugger. The debugger draws with Gizmos, so it only shows in the Editor.
    /// </summary>
    internal static class PhysicsCommands
    {
        private const float MaxTimeScale = 100f;

        [Preserve]
        [StudioCommand("physics", Description = "Shows the physics settings and how many bodies and colliders the scene has: physics.")]
        private static string PhysicsInfo()
        {
            var builder = new StringBuilder();
            builder.Append("Gravity: ").Append(Physics.gravity.ToString("0.##")).Append('\n');
            builder.Append("Solver iterations: ").Append(Physics.defaultSolverIterations).Append(" position, ")
                .Append(Physics.defaultSolverVelocityIterations).Append(" velocity\n");
            builder.Append("Fixed time step: ").Append(Time.fixedDeltaTime.ToString("0.####", CultureInfo.InvariantCulture))
                .Append(" s, time scale ").Append(Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("Bounce threshold: ").Append(Physics.bounceThreshold.ToString("0.##", CultureInfo.InvariantCulture))
                .Append(", sleep threshold: ").Append(Physics.sleepThreshold.ToString("0.####", CultureInfo.InvariantCulture))
                .Append(", contact offset: ").Append(Physics.defaultContactOffset.ToString("0.####", CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("Queries hit triggers: ").Append(Physics.queriesHitTriggers).Append('\n');
            builder.Append("Simulation mode: ").Append(Physics.simulationMode).Append('\n');

            var bodies = Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude);
            var asleep = 0;
            var kinematic = 0;
            for (var i = 0; i < bodies.Length; i++)
            {
                if (bodies[i].isKinematic)
                {
                    kinematic++;
                }
                else if (bodies[i].IsSleeping())
                {
                    asleep++;
                }
            }

            var colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            var triggers = 0;
            for (var i = 0; i < colliders.Length; i++)
            {
                if (colliders[i].isTrigger)
                {
                    triggers++;
                }
            }

            builder.Append("Rigidbodies: ").Append(bodies.Length).Append(" (").Append(kinematic).Append(" kinematic, ").Append(asleep).Append(" asleep)\n");
            builder.Append("Colliders: ").Append(colliders.Length).Append(" (").Append(triggers).Append(" triggers)");
            return builder.ToString();
        }

        [Preserve]
        [StudioCommand("timescale", Description = "Shows or sets the time scale: timescale [value]. 0 pauses, 1 is normal; up to 100.")]
        private static string TimeScale(float value = -1f)
        {
            if (value < 0f)
            {
                return "Time scale: " + Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture);
            }

            Time.timeScale = Mathf.Min(value, MaxTimeScale);
            return "Time scale set to " + Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture) + ".";
        }

        [Preserve]
        [StudioCommand("colliders", Description = "Turns the collider debugger on or off: colliders [on|off]. It draws with Gizmos, so it shows in the Editor only.")]
        private static string Colliders(string state = "")
        {
            var existing = Object.FindAnyObjectByType<PhysicsDebugger>();
            var wanted = state.Trim().ToLowerInvariant();
            if (wanted.Length == 0)
            {
                return existing != null && existing.enabled
                    ? "The collider debugger is on (" + existing.ColliderCount + " colliders)."
                    : "The collider debugger is off. Use 'colliders on'.";
            }

            if (wanted == "on")
            {
                var debugger = PhysicsDebugger.FindOrCreate();
                debugger.enabled = true;
#if UNITY_EDITOR
                return "The collider debugger is on. Look at the Scene view, or turn Gizmos on in the Game view.";
#else
                return "The collider debugger is on, but it draws with Gizmos and only shows in the Editor.";
#endif
            }

            if (wanted == "off")
            {
                if (existing != null)
                {
                    existing.enabled = false;
                }

                return "The collider debugger is off.";
            }

            return "Use 'colliders on' or 'colliders off'.";
        }
    }
}
#endif
