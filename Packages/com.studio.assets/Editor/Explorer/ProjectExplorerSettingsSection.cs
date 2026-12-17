using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>Adds the Project Explorer settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class ProjectExplorerSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.assets.explorer";

        public string Title => "Project Explorer";

        public int Order => 120;

        public VisualElement CreateContent() => ProjectExplorerSettingsPanel.Create();
    }

    internal static class ProjectExplorerSettingsPanel
    {
        internal static VisualElement Create()
        {
            var serialized = new SerializedObject(ProjectExplorerSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_everySceneIsUsed"), "Every scene counts as used"));
            container.Add(new PropertyField(serialized.FindProperty("_extraRoots"), "Always in use"));
            container.Add(new PropertyField(serialized.FindProperty("_ignoredFolders"), "Ignored folders"));
            container.Add(new PropertyField(serialized.FindProperty("_ignoredExtensions"), "Ignored extensions"));
            container.Add(new PropertyField(serialized.FindProperty("_minimumDuplicateKilobytes"), "Smallest duplicate (KB)"));
            container.Add(new HelpBox(
                "Only references that Unity can see are followed. Assets loaded by name from code, or by Addressables, look unused unless they are in a Resources folder or listed under Always in use.",
                HelpBoxMessageType.Info));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => ProjectExplorerSettings.instance.SaveSettings());
            return container;
        }
    }
}
