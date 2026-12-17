using System;
using System.Collections.Generic;
using Studio.Runtime.Sound;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Helpers that turn a bunch of selected clips into Sound Events.</summary>
    public static class SoundNaming
    {
        /// <summary>
        /// The name shared by the variations of a sound: <c>footstep_01</c>, <c>footstep-02</c> and <c>footstep 3</c> all give <c>footstep</c>.
        /// A name that is only a number is kept as it is.
        /// </summary>
        public static string GroupName(string clipName)
        {
            if (string.IsNullOrEmpty(clipName))
            {
                return string.Empty;
            }

            var end = clipName.Length;
            while (end > 0 && char.IsDigit(clipName[end - 1]))
            {
                end--;
            }

            while (end > 0 && (clipName[end - 1] == '_' || clipName[end - 1] == '-' || clipName[end - 1] == ' '))
            {
                end--;
            }

            return end == 0 ? clipName : clipName.Substring(0, end);
        }

        /// <summary>Groups clip names by <see cref="GroupName"/>, keeping the order of the input.</summary>
        public static List<KeyValuePair<string, List<string>>> Group(IEnumerable<string> clipNames)
        {
            var groups = new List<KeyValuePair<string, List<string>>>();
            var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var clipName in clipNames)
            {
                var group = GroupName(clipName);
                if (!index.TryGetValue(group, out var members))
                {
                    members = new List<string>();
                    index[group] = members;
                    groups.Add(new KeyValuePair<string, List<string>>(group, members));
                }

                members.Add(clipName);
            }

            return groups;
        }

        /// <summary>Guesses the bus from the folder or file name (music, ui, amb...). Everything else is SFX.</summary>
        public static SoundBus GuessBus(string assetPath)
        {
            var path = (assetPath ?? string.Empty).Replace('\\', '/').ToLowerInvariant();

            if (path.Contains("music") || path.Contains("/bgm") || path.Contains("soundtrack"))
            {
                return SoundBus.Music;
            }

            if (path.Contains("ambien") || path.Contains("/amb_") || path.Contains("/amb/"))
            {
                return SoundBus.Ambience;
            }

            if (path.Contains("/ui/") || path.Contains("/ui_") || path.Contains("_ui_") || path.Contains("/gui/") || path.Contains("/menu"))
            {
                return SoundBus.Ui;
            }

            return SoundBus.Sfx;
        }

        /// <summary>Music and ambience loop by default; effects do not.</summary>
        public static bool LoopsByDefault(SoundBus bus) => bus == SoundBus.Music || bus == SoundBus.Ambience;

        /// <summary>The asset name of a new event, for example <c>SE_Footstep</c>.</summary>
        public static string EventAssetName(string groupName)
        {
            var cleaned = (groupName ?? string.Empty).Trim().Replace(' ', '_');
            return "SE_" + (cleaned.Length == 0 ? "Sound" : cleaned);
        }
    }
}
