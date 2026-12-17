using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Takes the text of a line from a Unity Localization string table when the line has a key. It only exists when the
    /// official Unity Localization package is installed. A key that is missing in the table shows the "No translation
    /// found" text of Unity Localization; the Localization module finds those before a build.
    /// </summary>
    internal sealed class UnityTextResolver : IDialogueTextResolver
    {
        public string Resolve(string table, string key, string fallback)
        {
            if (string.IsNullOrEmpty(table) || string.IsNullOrEmpty(key) || !LocalizationSettings.HasSettings)
            {
                return fallback;
            }

            var text = new LocalizedString(table, key).GetLocalizedString();
            return string.IsNullOrEmpty(text) ? fallback : text;
        }
    }

    internal static class UnityTextResolverInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            DialogueServices.Text = new UnityTextResolver();
        }
    }
}
