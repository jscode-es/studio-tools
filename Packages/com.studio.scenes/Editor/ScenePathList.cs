using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// Edits a list of scene paths stored as strings (the way groups and settings keep them) with scene asset fields: Unity
    /// shows the scene's name, and moving a scene updates the path the next time the asset is picked again.
    /// </summary>
    internal static class ScenePathList
    {
        public static VisualElement Create(SerializedObject serialized, string propertyName, string addLabel)
        {
            var container = new VisualElement();
            Rebuild(container, serialized, propertyName, addLabel);
            return container;
        }

        private static void Rebuild(VisualElement container, SerializedObject serialized, string propertyName, string addLabel)
        {
            container.Clear();
            serialized.Update();
            var list = serialized.FindProperty(propertyName);
            for (var i = 0; i < list.arraySize; i++)
            {
                var index = i;
                var row = new VisualElement();
                row.AddToClassList("sscn-list-row");

                var field = new ObjectField { objectType = typeof(SceneAsset), allowSceneObjects = false };
                field.SetValueWithoutNotify(AssetDatabase.LoadAssetAtPath<SceneAsset>(list.GetArrayElementAtIndex(i).stringValue));
                field.RegisterValueChangedCallback(evt =>
                {
                    serialized.Update();
                    serialized.FindProperty(propertyName).GetArrayElementAtIndex(index).stringValue = PathOf(evt.newValue);
                    serialized.ApplyModifiedProperties();
                });
                row.Add(field);

                row.Add(new Button(() =>
                {
                    serialized.Update();
                    serialized.FindProperty(propertyName).DeleteArrayElementAtIndex(index);
                    serialized.ApplyModifiedProperties();
                    Rebuild(container, serialized, propertyName, addLabel);
                }) { text = "Remove" });
                container.Add(row);
            }

            var add = new ObjectField(addLabel) { objectType = typeof(SceneAsset), allowSceneObjects = false };
            add.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue == null)
                {
                    return;
                }

                serialized.Update();
                var property = serialized.FindProperty(propertyName);
                property.arraySize++;
                property.GetArrayElementAtIndex(property.arraySize - 1).stringValue = PathOf(evt.newValue);
                serialized.ApplyModifiedProperties();
                Rebuild(container, serialized, propertyName, addLabel);
            });
            container.Add(add);
        }

        public static string PathOf(Object scene)
        {
            return scene == null ? string.Empty : AssetDatabase.GetAssetPath(scene);
        }
    }
}
