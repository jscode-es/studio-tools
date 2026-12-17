#if UNITY_EDITOR || DEBUG
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine;
using UnityEngine.Scripting;

namespace Studio.Runtime.AnimationTools.DebugCommands
{
    /// <summary>
    /// Animator commands for the Debug Console (only present when the Studio Debug Console package is installed, and
    /// only in the Editor and development builds). Objects are found by name; an empty name means the first Animator.
    /// </summary>
    internal static class AnimationCommands
    {
        [Preserve]
        [StudioCommand("anim", Description = "Lists the Animators of the scene, or shows one: anim [object].")]
        private static string Anim(string target = "")
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                var animators = Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude);
                if (animators.Length == 0)
                {
                    return "There are no Animators in the scene.";
                }

                var builder = new StringBuilder();
                for (var i = 0; i < animators.Length; i++)
                {
                    var controller = animators[i].runtimeAnimatorController;
                    builder.Append(animators[i].name).Append("  ").Append(controller == null ? "(no controller)" : controller.name).Append('\n');
                }

                return builder.ToString().TrimEnd();
            }

            var animator = AnimatorProbe.Find(target);
            return animator == null ? NotFound(target) : AnimatorProbe.Describe(animator);
        }

        [Preserve]
        [StudioCommand("anim-play", Description = "Forces a state: anim-play <state> [object] [layer] [fadeSeconds].")]
        private static string AnimPlay(string state, string target = "", int layer = 0, float fade = 0f)
        {
            var animator = AnimatorProbe.Find(target);
            if (animator == null)
            {
                return NotFound(target);
            }

            AnimatorProbe.TryPlay(animator, state, layer, fade, out var message);
            return message;
        }

        [Preserve]
        [StudioCommand("anim-set", Description = "Sets a parameter: anim-set <parameter> <value> [object]. Triggers ignore the value.")]
        private static string AnimSet(string parameter, string value = "", string target = "")
        {
            var animator = AnimatorProbe.Find(target);
            if (animator == null)
            {
                return NotFound(target);
            }

            AnimatorProbe.TrySetParameter(animator, parameter, value, out var message);
            return message;
        }

        private static string NotFound(string target)
        {
            return string.IsNullOrWhiteSpace(target)
                ? "There is no Animator in the scene."
                : "There is no active object '" + target + "' with an Animator. Use 'anim' to list them.";
        }
    }
}
#endif
