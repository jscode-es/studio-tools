using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>The Workspace rules as a form. Shared by the Rules tab and the Project Settings page.</summary>
    internal static class WorkspaceSettingsPanel
    {
        internal static VisualElement Create()
        {
            var serialized = new SerializedObject(WorkspaceSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_decorateHierarchy"), "Tint and mark objects by rule"));
            container.Add(new PropertyField(serialized.FindProperty("_separators"), "Show separators as section headers"));
            container.Add(new PropertyField(serialized.FindProperty("_separatorColor"), "Header color"));
            container.Add(new PropertyField(serialized.FindProperty("_rules"), "Rules"));
            container.Add(new HelpBox(
                "The first enabled rule that matches an object decides its color and icon. An object whose name starts with two or more of - = _ # * ~ is a separator, for example '--- Environment ---'. Create one with GameObject > Studio > Hierarchy Separator.",
                HelpBoxMessageType.Info));

            var reset = new Button(() =>
            {
                var confirmed = EditorUtility.DisplayDialog(
                    "Reset Workspace rules",
                    "Replace every rule with the default ones? Your own rules will be lost.",
                    "Reset",
                    "Cancel");
                if (!confirmed)
                {
                    return;
                }

                WorkspaceSettings.instance.ResetRules();
                serialized.Update();
                EditorApplication.RepaintHierarchyWindow();
            })
            {
                text = "Reset rules",
            };
            container.Add(reset);

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ =>
            {
                WorkspaceSettings.instance.SaveSettings();
                EditorApplication.RepaintHierarchyWindow();
            });
            return container;
        }
    }
}
