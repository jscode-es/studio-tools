using System.Globalization;
using System.Text;
using UnityEngine;

namespace Studio.Runtime.AnimationTools
{
    /// <summary>
    /// Looks at and drives Animators by name while the game runs: the base of the Debug Console commands. It uses only
    /// the native Animator API.
    /// </summary>
    public static class AnimatorProbe
    {
        /// <summary>
        /// The Animator of the active object with that name (or of one of its children). An empty name gives the first
        /// active Animator of the scene. Null when there is none.
        /// </summary>
        public static Animator Find(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                return Object.FindAnyObjectByType<Animator>();
            }

            var found = GameObject.Find(objectName.Trim());
            return found == null ? null : found.GetComponentInChildren<Animator>();
        }

        /// <summary>Plays a state right away, or fades into it when <paramref name="fadeSeconds"/> is above zero.</summary>
        public static bool TryPlay(Animator animator, string state, int layer, float fadeSeconds, out string message)
        {
            if (animator.runtimeAnimatorController == null)
            {
                message = animator.name + " has no Animator Controller.";
                return false;
            }

            if (layer < 0 || layer >= animator.layerCount)
            {
                message = "The layer must be between 0 and " + (animator.layerCount - 1) + ".";
                return false;
            }

            var hash = Animator.StringToHash(state);
            if (!animator.HasState(layer, hash))
            {
                hash = Animator.StringToHash(animator.GetLayerName(layer) + "." + state);
                if (!animator.HasState(layer, hash))
                {
                    message = "There is no state '" + state + "' in layer " + layer + " (" + animator.GetLayerName(layer) + ").";
                    return false;
                }
            }

            if (fadeSeconds > 0f)
            {
                animator.CrossFadeInFixedTime(hash, fadeSeconds, layer);
            }
            else
            {
                animator.Play(hash, layer, 0f);
            }

            message = animator.name + ": playing '" + state + "'.";
            return true;
        }

        /// <summary>Sets a parameter from text. Triggers ignore the value; booleans accept true, false, 1, 0, on and off.</summary>
        public static bool TrySetParameter(Animator animator, string parameter, string value, out string message)
        {
            var parameters = animator.parameters;
            for (var i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name != parameter)
                {
                    continue;
                }

                return Apply(animator, parameters[i], value, out message);
            }

            message = "There is no parameter '" + parameter + "'. Use 'anim <object>' to list them.";
            return false;
        }

        /// <summary>A short report: the parameters with their values, and the clips each layer is playing.</summary>
        public static string Describe(Animator animator)
        {
            var builder = new StringBuilder();
            var controller = animator.runtimeAnimatorController;
            builder.Append(animator.name).Append(": ").Append(controller == null ? "no controller" : controller.name).Append('\n');

            var parameters = animator.parameters;
            for (var i = 0; i < parameters.Length; i++)
            {
                builder.Append("  ").Append(parameters[i].name).Append(" (").Append(parameters[i].type).Append(") = ")
                    .Append(ReadValue(animator, parameters[i])).Append('\n');
            }

            for (var layer = 0; layer < animator.layerCount; layer++)
            {
                builder.Append("  layer ").Append(layer).Append(' ').Append(animator.GetLayerName(layer))
                    .Append(" weight ").Append(animator.GetLayerWeight(layer).ToString("0.##", CultureInfo.InvariantCulture)).Append(": ");
                var clips = animator.GetCurrentAnimatorClipInfo(layer);
                for (var c = 0; c < clips.Length; c++)
                {
                    builder.Append(c > 0 ? ", " : string.Empty).Append(clips[c].clip == null ? "?" : clips[c].clip.name);
                }

                if (animator.IsInTransition(layer))
                {
                    builder.Append(" (in transition)");
                }

                builder.Append('\n');
            }

            return builder.ToString().TrimEnd();
        }

        private static bool Apply(Animator animator, AnimatorControllerParameter parameter, string value, out string message)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Trigger:
                    animator.SetTrigger(parameter.name);
                    message = parameter.name + ": trigger set.";
                    return true;

                case AnimatorControllerParameterType.Bool:
                    if (!TryParseBool(value, out var flag))
                    {
                        message = "'" + value + "' is not a boolean. Use true or false.";
                        return false;
                    }

                    animator.SetBool(parameter.name, flag);
                    message = parameter.name + " = " + flag;
                    return true;

                case AnimatorControllerParameterType.Int:
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                    {
                        message = "'" + value + "' is not a whole number.";
                        return false;
                    }

                    animator.SetInteger(parameter.name, number);
                    message = parameter.name + " = " + number;
                    return true;

                default:
                    if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
                    {
                        message = "'" + value + "' is not a number.";
                        return false;
                    }

                    animator.SetFloat(parameter.name, amount);
                    message = parameter.name + " = " + amount.ToString(CultureInfo.InvariantCulture);
                    return true;
            }
        }

        private static string ReadValue(Animator animator, AnimatorControllerParameter parameter)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Float:
                    return animator.GetFloat(parameter.name).ToString("0.###", CultureInfo.InvariantCulture);
                case AnimatorControllerParameterType.Int:
                    return animator.GetInteger(parameter.name).ToString(CultureInfo.InvariantCulture);
                case AnimatorControllerParameterType.Bool:
                    return animator.GetBool(parameter.name) ? "true" : "false";
                default:
                    return "-";
            }
        }

        /// <summary>Reads true/false, 1/0 and on/off. Public so it can be tested.</summary>
        public static bool TryParseBool(string text, out bool value)
        {
            value = false;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            switch (text.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "on":
                case "yes":
                    value = true;
                    return true;
                case "false":
                case "0":
                case "off":
                case "no":
                    value = false;
                    return true;
                default:
                    return false;
            }
        }
    }
}
