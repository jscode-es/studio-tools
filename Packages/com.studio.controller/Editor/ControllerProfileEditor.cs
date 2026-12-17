using System.Text;
using Studio.Editor.UI;
using Studio.Runtime.Controller;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>Inspector of a controller profile: the values, a reset to the recommended ones and a list of likely mistakes.</summary>
    [CustomEditor(typeof(ControllerProfile))]
    public sealed class ControllerProfileEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            StudioTheme.Apply(root);

            var problems = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            root.Add(problems);

            var reset = new Button(ResetToDefaults) { text = "Reset to the recommended values for this kind" };
            reset.style.marginBottom = 6f;
            root.Add(reset);

            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            RefreshProblems(problems);
            root.TrackSerializedObjectValue(serializedObject, _ => RefreshProblems(problems));
            return root;
        }

        private void RefreshProblems(HelpBox box)
        {
            var profile = target as ControllerProfile;
            if (profile == null)
            {
                return;
            }

            var list = profile.FindProblems();
            box.style.display = list.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            if (list.Count == 0)
            {
                return;
            }

            var text = new StringBuilder();
            foreach (var problem in list)
            {
                text.AppendLine("- " + problem);
            }

            box.text = text.ToString().TrimEnd();
        }

        private void ResetToDefaults()
        {
            var profile = target as ControllerProfile;
            if (profile == null)
            {
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Reset profile",
                    $"This replaces every value of '{profile.name}' with the recommended ones for {profile.Kind}. You can undo it.",
                    "Reset",
                    "Cancel"))
            {
                return;
            }

            Undo.RecordObject(profile, "Reset controller profile");
            profile.ResetToDefaults(profile.Kind);
            EditorUtility.SetDirty(profile);
            serializedObject.Update();
        }
    }
}
