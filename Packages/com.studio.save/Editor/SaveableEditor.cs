using System.Collections.Generic;
using Studio.Runtime.Save;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>Inspector of <see cref="Saveable"/>: shows the id, the components that will be saved, and id problems.</summary>
    [CustomEditor(typeof(Saveable))]
    internal sealed class SaveableEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var saveable = (Saveable)target;
            var root = new VisualElement();

            var hint = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            root.Add(hint);

            var idField = new PropertyField(serializedObject.FindProperty("_id"));
            idField.SetEnabled(false);
            root.Add(idField);

            root.Add(new PropertyField(serializedObject.FindProperty("_saveActiveState")));

            var regenerate = new Button(() =>
            {
                var confirmed = EditorUtility.DisplayDialog(
                    "Regenerate id",
                    "Saves made with the old id will no longer find this object. Continue?",
                    "Regenerate",
                    "Cancel");
                if (confirmed)
                {
                    SaveSceneTools.RegenerateId(saveable);
                    serializedObject.Update();
                    UpdateHint(hint, saveable);
                }
            })
            {
                text = "Regenerate id",
            };
            root.Add(regenerate);

            root.Add(new Label(DescribeStates(saveable)));

            UpdateHint(hint, saveable);
            root.TrackSerializedObjectValue(serializedObject, _ => UpdateHint(hint, saveable));
            root.Bind(serializedObject);
            return root;
        }

        private static string DescribeStates(Saveable saveable)
        {
            var states = saveable.GetComponents<ISaveableState>();
            if (states.Length == 0)
            {
                return "No component with state yet. Add Saveable Transform, or derive a component from SaveableState<T>.";
            }

            var keys = new List<string>(states.Length);
            foreach (var state in states)
            {
                keys.Add(state.StateKey);
            }

            return "Saved components: " + string.Join(", ", keys) + ".";
        }

        private static void UpdateHint(HelpBox hint, Saveable saveable)
        {
            string message = null;
            if (EditorUtility.IsPersistent(saveable))
            {
                message = "This is a prefab. Each instance in a scene needs its own id: use Studio > Gameplay > Save System > Scene to fix them.";
                hint.messageType = HelpBoxMessageType.Info;
            }
            else
            {
                hint.messageType = HelpBoxMessageType.Warning;
                if (string.IsNullOrWhiteSpace(saveable.Id))
                {
                    message = "This object has no id, so it will not be saved. Use Regenerate id.";
                }
                else
                {
                    foreach (var other in SaveSceneTools.FindInOpenScenes())
                    {
                        if (other != saveable && other.Id == saveable.Id)
                        {
                            message = $"'{other.name}' has the same id. Only one of them will be saved. Fix them in Studio > Gameplay > Save System > Scene.";
                            break;
                        }
                    }
                }
            }

            hint.text = message ?? string.Empty;
            hint.style.display = message == null ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
