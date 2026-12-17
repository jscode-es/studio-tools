using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Shows the installed Studio version and the environment it runs in.</summary>
    public sealed class StudioAboutWindow : EditorWindow
    {
        private const string UxmlPath = StudioPaths.PackageRoot + "/Editor/Modules/Help/StudioAbout.uxml";

        [MenuItem(StudioMenuPaths.Help + "About Studio", false, StudioMenuPriority.Help)]
        public static void Open()
        {
            var window = GetWindow<StudioAboutWindow>(true, "About Studio");
            window.minSize = new Vector2(320f, 160f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                root.Add(new HelpBox($"Could not load '{UxmlPath}'.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);
            StudioTheme.Apply(root);

            root.Q<Label>("version-label").text = $"Version {StudioPackage.Version}";
            root.Q<Label>("unity-label").text = $"Unity {Application.unityVersion}";
            root.Q<Button>("repository-button").clicked += () => Application.OpenURL(StudioPaths.RepositoryUrl);
        }
    }
}
