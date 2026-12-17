using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Adds the Blockout Kit settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class BlockoutSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.leveldesign.blockout";

        public string Title => "Blockout Kit";

        public int Order => 300;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(BlockoutSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_gridSize"), "Grid size (m)"));
            container.Add(new PropertyField(serialized.FindProperty("_materialFolder"), "Material folder"));
            container.Add(new PropertyField(serialized.FindProperty("_rootName"), "Scene root name"));
            container.Add(new PropertyField(serialized.FindProperty("_floorColor"), "Floor colour"));
            container.Add(new PropertyField(serialized.FindProperty("_wallColor"), "Wall colour"));
            container.Add(new PropertyField(serialized.FindProperty("_coverColor"), "Cover colour"));
            container.Add(new PropertyField(serialized.FindProperty("_interactiveColor"), "Interactive colour"));
            container.Add(new PropertyField(serialized.FindProperty("_zoneColor"), "Zone colour"));
            container.Add(new PropertyField(serialized.FindProperty("_triggerColor"), "Trigger colour"));
            container.Add(new PropertyField(serialized.FindProperty("_genericColor"), "Generic colour"));
            container.Add(new PropertyField(serialized.FindProperty("_palette"), "Colour palette"));
            container.Add(new PropertyField(serialized.FindProperty("_metrics"), "Player measures"));

            var hint = new HelpBox(
                "After changing the grid size or the role colours, use 'Update colours and materials' in the Blockout Kit window.",
                HelpBoxMessageType.Info);
            container.Add(hint);

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => BlockoutSettings.instance.SaveSettings());
            return container;
        }
    }
}
