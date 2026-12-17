using System;
using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Runtime.Save;
using UnityEditor;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>
    /// Checks the Save System before a build: the settings the game will load, and the Saveable ids of the open
    /// scenes. It only reads; it never opens or changes scenes.
    /// </summary>
    public sealed class SavePreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.save";

        public string Title => "Save System";

        public int Order => 400;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var errors = 0;
            var warnings = 0;
            var notes = new List<string>();

            var settings = SaveSettingsAsset.Find();
            if (settings != null)
            {
                var path = AssetDatabase.GetAssetPath(settings);
                if (!SaveSettingsAsset.IsInResourcesFolder(path))
                {
                    if (settings.Encrypt)
                    {
                        errors++;
                        notes.Add("the settings are outside a Resources folder, so the game would write plain saves");
                    }
                    else
                    {
                        warnings++;
                        notes.Add("the settings are outside a Resources folder, so the game uses the defaults");
                    }
                }

                if (settings.Encrypt && string.IsNullOrEmpty(settings.Passphrase))
                {
                    errors++;
                    notes.Add("encryption is on with an empty passphrase");
                }
                else if (SaveSettingsPanel.DescribePassphraseProblem(settings) != null)
                {
                    warnings++;
                    notes.Add("the passphrase is short");
                }
            }

            reportProgress?.Invoke(0.5f);

            var saveables = SaveSceneTools.FindInOpenScenes();
            SaveSceneTools.Count(saveables, out var missing, out var duplicates);
            if (missing > 0)
            {
                errors += missing;
                notes.Add($"{missing} Saveable object(s) without an id");
            }

            if (duplicates > 0)
            {
                errors += duplicates;
                notes.Add($"{duplicates} Saveable object(s) sharing an id");
            }

            reportProgress?.Invoke(1f);

            var summary = $"{saveables.Count} saveable object(s) in the open scenes";
            summary += notes.Count == 0 ? ", no problems." : ": " + string.Join("; ", notes) + ".";
            return new StudioPreflightResult(errors, warnings, summary);
        }
    }
}
