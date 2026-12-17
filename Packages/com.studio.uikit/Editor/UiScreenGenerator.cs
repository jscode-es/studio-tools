using System.IO;
using System.Text;
using Studio.Runtime.UIKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.UiKit
{
    public readonly struct UiGenerateResult
    {
        public UiGenerateResult(bool success, string message, string uxmlPath)
        {
            Success = success;
            Message = message;
            UxmlPath = uxmlPath;
        }

        public bool Success { get; }

        public string Message { get; }

        public string UxmlPath { get; }
    }

    /// <summary>Creates a screen from a template: the UXML file and, optionally, a ready object in the open scene.</summary>
    public static class UiScreenGenerator
    {
        private static readonly UTF8Encoding s_utf8NoBom = new UTF8Encoding(false);

        /// <summary>Never overwrites: if the screen already exists it reports it and changes nothing.</summary>
        public static UiGenerateResult Generate(UiScreenTemplate template, string screenName, string title, bool addToScene)
        {
            if (template == null)
            {
                return new UiGenerateResult(false, "Choose a template first.", null);
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return new UiGenerateResult(false, "Exit Play Mode before creating a screen.", null);
            }

            var name = UiTemplates.SanitizeName(screenName);
            if (name.Length == 0)
            {
                return new UiGenerateResult(false, "Give the screen a name (letters and numbers).", null);
            }

            var folder = UiKitProject.ScreensFolder + "/" + name;
            var uxmlPath = folder + "/" + name + ".uxml";
            if (File.Exists(UiKitProject.ToDiskPath(uxmlPath)))
            {
                return new UiGenerateResult(false, $"'{uxmlPath}' already exists. Choose another name; nothing was changed.", uxmlPath);
            }

            UiKitProject.EnsureFolder(folder);
            UiKitProject.EnsureOverridesFile();
            File.WriteAllText(UiKitProject.ToDiskPath(uxmlPath), UiTemplates.Render(template, title), s_utf8NoBom);
            AssetDatabase.ImportAsset(uxmlPath, ImportAssetOptions.ForceUpdate);

            var message = $"Created '{uxmlPath}'.";
            if (addToScene)
            {
                var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
                if (tree == null)
                {
                    return new UiGenerateResult(false, $"'{uxmlPath}' was written but Unity could not import it. Check the Console.", uxmlPath);
                }

                AddToScene(template, name, tree);
                message += " The object was added to the open scene.";
            }

            var asset = AssetDatabase.LoadAssetAtPath<Object>(uxmlPath);
            if (asset != null)
            {
                EditorGUIUtility.PingObject(asset);
            }

            return new UiGenerateResult(true, message, uxmlPath);
        }

        private static void AddToScene(UiScreenTemplate template, string name, VisualTreeAsset tree)
        {
            var settings = UiKitProject.EnsurePanelSettings();
            var gameObject = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(gameObject, "Create UI screen");

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = tree;

            var controller = gameObject.AddComponent<StudioScreenController>();
            var serialized = new SerializedObject(controller);
            FillNames(serialized.FindProperty("_buttons"), template.Buttons);
            FillNames(serialized.FindProperty("_sliders"), template.Sliders);
            FillNames(serialized.FindProperty("_toggles"), template.Toggles);
            serialized.FindProperty("_defaultFocus").stringValue = template.DefaultFocus ?? string.Empty;
            serialized.FindProperty("_startHidden").boolValue = template.StartHidden;
            serialized.FindProperty("_pauseTimeWhileVisible").boolValue = template.PauseTime;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (template.BindsOptions)
            {
                gameObject.AddComponent<StudioOptionsScreen>();
            }

            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Selection.activeGameObject = gameObject;
        }

        private static void FillNames(SerializedProperty list, string[] names)
        {
            list.arraySize = names.Length;
            for (var i = 0; i < names.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("ElementName").stringValue = names[i];
            }
        }
    }
}
