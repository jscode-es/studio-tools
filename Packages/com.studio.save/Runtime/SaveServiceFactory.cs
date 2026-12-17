using System.IO;
using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>Builds the save engine the game uses from the project settings. The editor window builds the same one.</summary>
    public static class SaveServiceFactory
    {
        public static string FolderFor(SaveSettings settings)
        {
            var folder = settings != null ? settings.FolderName : SaveSettings.DefaultFolder;
            return Path.Combine(Application.persistentDataPath, SanitizeFolderName(folder));
        }

        public static SaveService Create(SaveSettings settings, ISaveEntityProvider entities)
        {
            var options = new SaveOptions();
            if (settings != null)
            {
                options.DataVersion = settings.DataVersion;
                options.Passphrase = settings.EffectivePassphrase;
                options.PrettyPrint = settings.PrettyPrint;
            }

            return new SaveService(new FileSaveStorage(FolderFor(settings)), options, entities);
        }

        /// <summary>Keeps the folder name a single folder: no separators, no '..'.</summary>
        public static string SanitizeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return SaveSettings.DefaultFolder;
            }

            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = name.Trim();
            foreach (var character in invalid)
            {
                cleaned = cleaned.Replace(character, '_');
            }

            cleaned = cleaned.Replace("..", "_").Trim('.', ' ');
            return cleaned.Length == 0 ? SaveSettings.DefaultFolder : cleaned;
        }
    }
}
