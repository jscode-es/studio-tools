using Studio.Runtime.SceneLoading;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>Inspector of a scene group: scene assets instead of path strings.</summary>
    [CustomEditor(typeof(SceneGroup))]
    internal sealed class SceneGroupInspector : UnityEditor.Editor
    {
        private const string StylePath = "Packages/com.studio.scenes/Editor/SceneWindow.uss";

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style != null)
            {
                root.styleSheets.Add(style);
            }

            root.Add(new PropertyField(serializedObject.FindProperty("_id"), "Id"));

            var mainProperty = serializedObject.FindProperty("_mainScene");
            var main = new ObjectField("Main scene") { objectType = typeof(SceneAsset), allowSceneObjects = false };
            main.SetValueWithoutNotify(AssetDatabase.LoadAssetAtPath<SceneAsset>(mainProperty.stringValue));
            main.RegisterValueChangedCallback(evt =>
            {
                serializedObject.Update();
                serializedObject.FindProperty("_mainScene").stringValue = ScenePathList.PathOf(evt.newValue);
                serializedObject.ApplyModifiedProperties();
            });
            root.Add(main);

            var title = new Label("Additive scenes");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginTop = 6f;
            root.Add(title);
            root.Add(ScenePathList.Create(serializedObject, "_additiveScenes", "Add scene"));

            var help = new Label("The main scene becomes the active scene. The others load with it and unload with it.");
            help.style.whiteSpace = WhiteSpace.Normal;
            help.style.opacity = 0.7f;
            help.style.marginTop = 6f;
            root.Add(help);
            return root;
        }
    }
}
