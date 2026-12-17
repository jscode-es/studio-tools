using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Adds the Asset Validator settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class AssetValidatorSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.assets.validator";

        public string Title => "Asset Validator";

        public int Order => 100;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(AssetValidatorSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_namingRules"), "Naming prefixes"));
            container.Add(new PropertyField(serialized.FindProperty("_requireSafeNames"), "Require safe names"));
            container.Add(new PropertyField(serialized.FindProperty("_maxTextureSize"), "Max texture size"));
            container.Add(new PropertyField(serialized.FindProperty("_flagUncompressedTextures"), "Flag uncompressed textures"));
            container.Add(new PropertyField(serialized.FindProperty("_flagReadWriteEnabled"), "Flag Read/Write enabled"));
            container.Add(new PropertyField(serialized.FindProperty("_allowedRootFolders"), "Allowed root folders"));
            container.Add(new PropertyField(serialized.FindProperty("_ignoredFolders"), "Ignored folders"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => AssetValidatorSettings.instance.SaveSettings());
            return container;
        }
    }
}
