using Studio.Runtime.Save;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>The Save System settings as a block of UI, shared by the Project Settings page and the module window.</summary>
    internal static class SaveSettingsPanel
    {
        private const int ShortPassphraseLength = 8;

        private static readonly string[] s_fields =
        {
            "_dataVersion", "_folderName", "_prettyPrint", "_encrypt", "_passphrase",
            "_autosave", "_autosaveIntervalSeconds", "_autosaveSlots",
        };

        internal static VisualElement Create()
        {
            var container = new VisualElement();
            Fill(container);
            return container;
        }

        private static void Fill(VisualElement container)
        {
            container.Clear();

            var asset = SaveSettingsAsset.Find();
            if (asset == null)
            {
                container.Add(new HelpBox(
                    "There is no settings asset, so the Save System uses its defaults (data version 1, plain JSON, no autosave). Create one to change them.",
                    HelpBoxMessageType.Info));
                var create = new Button(() =>
                {
                    SaveSettingsAsset.FindOrCreate();
                    Fill(container);
                })
                {
                    text = "Create settings asset",
                };
                container.Add(create);
                return;
            }

            var path = AssetDatabase.GetAssetPath(asset);
            if (!SaveSettingsAsset.IsInResourcesFolder(path))
            {
                container.Add(new HelpBox(
                    $"The settings asset at '{path}' is not inside a Resources folder, so the game cannot load it and falls back to the defaults. Move it into one, for example {SaveSettingsAsset.ResourcesFolder}.",
                    HelpBoxMessageType.Warning));
            }

            var serialized = new SerializedObject(asset);
            foreach (var field in s_fields)
            {
                container.Add(new PropertyField(serialized.FindProperty(field)));
            }

            var hint = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            container.Add(hint);
            UpdateHint(hint, asset);
            container.TrackSerializedObjectValue(serialized, _ => UpdateHint(hint, asset));

            var select = new Button(() =>
            {
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            })
            {
                text = "Select settings asset",
            };
            container.Add(select);
            container.Bind(serialized);
        }

        private static void UpdateHint(HelpBox hint, SaveSettings asset)
        {
            var message = DescribePassphraseProblem(asset);
            hint.text = message ?? string.Empty;
            hint.style.display = message == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The problem with the encryption settings, or null when they are fine.</summary>
        internal static string DescribePassphraseProblem(SaveSettings asset)
        {
            if (!asset.Encrypt)
            {
                return null;
            }

            if (string.IsNullOrEmpty(asset.Passphrase))
            {
                return "Encryption is on but the passphrase is empty, so the saves are written in plain text.";
            }

            if (asset.Passphrase.Length < ShortPassphraseLength)
            {
                return $"The passphrase is shorter than {ShortPassphraseLength} characters. It ships inside the game, so it only stops casual editing; make it long anyway.";
            }

            return null;
        }
    }
}
