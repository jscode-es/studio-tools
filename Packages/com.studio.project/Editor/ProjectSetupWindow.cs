using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>Shows how the project compares with the standard folder structure and creates the missing folders.</summary>
    public sealed class ProjectSetupWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.project/Editor/ProjectSetupWindow.uxml";

        private ScrollView _list;
        private Label _sourceLabel;
        private Label _summaryLabel;
        private Button _createButton;
        private Button _customizeButton;

        private ResolvedProjectStructure _structure;
        private ProjectStructureReport _report;
        private List<string> _applyErrors = new List<string>();

        [MenuItem(StudioMenuPaths.Project + "Project Setup", false, StudioMenuPriority.Project)]
        public static void Open()
        {
            var window = GetWindow<ProjectSetupWindow>();
            window.titleContent = new GUIContent("Project Setup");
            window.minSize = new Vector2(380f, 320f);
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

            _list = root.Q<ScrollView>("folder-list");
            _sourceLabel = root.Q<Label>("source-label");
            _summaryLabel = root.Q<Label>("summary-label");
            _createButton = root.Q<Button>("create-button");
            _customizeButton = root.Q<Button>("customize-button");

            root.Q<Button>("rescan-button").clicked += () =>
            {
                _applyErrors.Clear();
                Scan();
            };
            _createButton.clicked += CreateMissingFolders;
            _customizeButton.clicked += CustomizeStructure;

            Scan();
        }

        private void OnFocus()
        {
            // The user may have created or removed folders elsewhere.
            if (_list != null)
            {
                Scan();
            }
        }

        private void Scan()
        {
            _structure = ProjectStructureSource.Resolve();
            _report = ProjectStructurePlanner.Analyze(_structure.Definition, UnityProjectFolders.GetState);
            Rebuild();
        }

        private void Rebuild()
        {
            _list.Clear();
            _sourceLabel.text = _structure.Description;

            if (_structure.Warnings.Count > 0)
            {
                _list.Add(new HelpBox(string.Join("\n", _structure.Warnings), HelpBoxMessageType.Warning));
            }

            if (_applyErrors.Count > 0)
            {
                _list.Add(new HelpBox(string.Join("\n", _applyErrors), HelpBoxMessageType.Error));
            }

            _customizeButton.text = _structure.Asset != null ? "Select structure asset" : "Create editable copy";
            _createButton.text = $"Create {_report.MissingCount} missing";
            _createButton.SetEnabled(_report.MissingCount > 0);

            if (_report.Items.Count == 0)
            {
                _summaryLabel.text = "No folders defined";
                _list.Add(new StudioEmptyState(
                    "No folders defined",
                    "The structure asset has no valid folders. Edit it, or delete it to use the standard structure."));
                return;
            }

            _summaryLabel.text = BuildSummary();
            foreach (var item in _report.Items)
            {
                _list.Add(CreateRow(item));
            }
        }

        private string BuildSummary()
        {
            if (_report.IsComplete)
            {
                return $"All {_report.Items.Count} folders are in place.";
            }

            var summary = $"{_report.PresentCount} of {_report.Items.Count} folders present";
            if (_report.ProblemCount > 0)
            {
                summary += $", {_report.ProblemCount} blocked by a file with the same name";
            }

            return summary;
        }

        private static VisualElement CreateRow(FolderStatus item)
        {
            var row = new VisualElement();
            row.AddToClassList("project-setup-row");

            var name = new Label(item.Name);
            name.AddToClassList("project-setup-row__name");
            name.style.marginLeft = item.Depth * 14f;
            name.tooltip = "Assets/" + item.Path;
            row.Add(name);

            var state = new Label(DescribeState(item.State));
            state.AddToClassList("project-setup-row__state");
            if (item.State == FolderState.Missing)
            {
                state.AddToClassList("project-setup-row__state--missing");
            }
            else if (item.State != FolderState.Present)
            {
                state.AddToClassList("project-setup-row__state--problem");
            }

            row.Add(state);
            return row;
        }

        private static string DescribeState(FolderState state)
        {
            switch (state)
            {
                case FolderState.Present:
                    return "Present";
                case FolderState.Missing:
                    return "Missing";
                case FolderState.Conflict:
                    return "File in the way";
                default:
                    return "Blocked";
            }
        }

        private void CreateMissingFolders()
        {
            var result = ProjectStructureApplier.CreateMissing(_report);
            _applyErrors = new List<string>(result.Errors);
            StudioLog.Info($"Project Setup created {result.Created.Count} folder(s).");
            Scan();
        }

        private void CustomizeStructure()
        {
            if (_structure.Asset != null)
            {
                Selection.activeObject = _structure.Asset;
                EditorGUIUtility.PingObject(_structure.Asset);
                return;
            }

            var folder = ProjectStructureSource.DefaultAssetPath.Substring(
                "Assets/".Length,
                ProjectStructureSource.DefaultAssetPath.LastIndexOf('/') - "Assets/".Length);
            if (!UnityProjectFolders.Ensure(folder))
            {
                _applyErrors = new List<string> { $"The folder 'Assets/{folder}' could not be created." };
                Rebuild();
                return;
            }

            // Never overwrite an existing file.
            var assetPath = AssetDatabase.GenerateUniqueAssetPath(ProjectStructureSource.DefaultAssetPath);
            var asset = CreateInstance<StudioProjectStructureAsset>();
            asset.SetFolders(ProjectStructureStandard.LeafFolders);
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();

            Selection.activeObject = asset;
            _applyErrors.Clear();
            Scan();
        }
    }
}
