using System;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>How much room Studio windows leave around their content.</summary>
    public enum StudioDensity
    {
        /// <summary>The default spacing.</summary>
        Comfortable = 0,

        /// <summary>Less padding and smaller gaps, to fit more on screen.</summary>
        Compact = 1,
    }

    /// <summary>
    /// The user's own interface choices. They are stored in the editor preferences, so they follow the person and not
    /// the project, and they are never committed or shared with the team.
    /// </summary>
    public static class StudioInterfacePreferences
    {
        public const string DensityKey = "Studio.Interface.Density";

        /// <summary>Raised after a preference changes, so open windows can follow it without being reopened.</summary>
        public static event Action Changed;

        public static StudioDensity Density
        {
            get => ParseDensity(EditorPrefs.GetString(DensityKey, nameof(StudioDensity.Comfortable)));
            set
            {
                if (value == Density)
                {
                    return;
                }

                EditorPrefs.SetString(DensityKey, value.ToString());
                Changed?.Invoke();
            }
        }

        /// <summary>The density written in <paramref name="text"/>. Anything that is not a known name is Comfortable.</summary>
        public static StudioDensity ParseDensity(string text)
        {
            return Enum.TryParse(text, true, out StudioDensity density) && Enum.IsDefined(typeof(StudioDensity), density)
                ? density
                : StudioDensity.Comfortable;
        }
    }
}
