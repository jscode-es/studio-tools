using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>Adds the Lighting and Rendering settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class RenderingSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.rendering.settings";

        public string Title => "Lighting and Rendering";

        public int Order => 410;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(RenderingSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_bakeScenes"), "Scenes to bake"));
            container.Add(new PropertyField(serialized.FindProperty("_maxRealtimeLights"), "Realtime lights per scene"));
            container.Add(new PropertyField(serialized.FindProperty("_maxShadowedLights"), "Lights with shadows per scene"));
            container.Add(new PropertyField(serialized.FindProperty("_flagBuiltInShaders"), "Flag Built-in shaders under URP"));
            container.Add(new PropertyField(serialized.FindProperty("_flagMissingLightmapUv"), "Flag static meshes without lightmap UVs"));
            container.Add(new PropertyField(serialized.FindProperty("_flagEmptyBaseMap"), "Mention empty Base Maps"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Check before a build"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightIncludeProjectMaterials"), "Include every project material in that check"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => RenderingSettings.instance.SaveSettings());
            return container;
        }
    }
}
