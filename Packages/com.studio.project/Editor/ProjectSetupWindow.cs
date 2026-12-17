using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>Shows how the project compares with the standard folder structure and creates the missing folders.</summary>
    public sealed class ProjectSetupWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.project/Editor/ProjectSetupWindow.uxml";

        private VisualElement _list;
        private VisualElement _cleanupList;
        private Button _cleanupButton;
        private Label _sourceLabel;
        private Label _summaryLabel;
        private Button _createButton;
        private Button _customizeButton;

        private ResolvedProjectStructure _structure;
        private ProjectStructureReport _report;
        private List<string> _applyErrors = new List<string>();
        private TemplateCleanupPlan _cleanupPlan;
        private List<string> _cleanupErrors = new List<string>();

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

            _list = root.Q<VisualElement>("structure-list");
            _cleanupList = root.Q<VisualElement>("cleanup-list");
            _cleanupButton = root.Q<Button>("cleanup-button");
            _sourceLabel = root.Q<Label>("source-label");
            _summaryLabel = root.Q<Label>("summary-label");
            _createButton = root.Q<Button>("create-button");
            _customizeButton = root.Q<Button>("customize-button");
            var rescanButton = root.Q<Button>("rescan-button");

            if (_list == null || _cleanupList == null || _cleanupButton == null || _sourceLabel == null
                || _summaryLabel == null || _createButton == null || _customizeButton == null || rescanButton == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _list = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            rescanButton.clicked += () =>
            {
                _applyErrors.Clear();
                _cleanupErrors.Clear();
                Scan();
            };
            _cleanupButton.clicked += CleanUpTemplate;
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
            _cleanupPlan = TemplateCleanupPlanner.Plan(new UnityAssetCatalog());
            Rebuild();
        }

        private void Rebuild()
        {
            RebuildCleanup();
            RebuildStructure();
        }

        private void RebuildCleanup()
        {
            _cleanupList.Clear();

            if (_cleanupErrors.Count > 0)
            {
                _cleanupList.Add(new HelpBox(string.Join("\n", _cleanupErrors), HelpBoxMessageType.Error));
            }

            if (_cleanupPlan.Skipped.Count > 0)
            {
                _cleanupList.Add(new HelpBox("Left as they are:\n" + string.Join("\n", _cleanupPlan.Skipped), HelpBoxMessageType.Info));
            }

            if (!_cleanupPlan.HasChanges)
            {
                var none = new Label("Nothing to clean up: no template leftovers were found.");
                none.AddToClassList("studio-card__description");
                _cleanupList.Add(none);
            }

            foreach (var action in _cleanupPlan.Actions)
            {
                _cleanupList.Add(CreateCleanupRow(action));
            }

            _cleanupButton.SetEnabled(_cleanupPlan.HasChanges);
        }

        private static VisualElement CreateCleanupRow(CleanupAction action)
        {
            var row = new VisualElement();
            row.AddToClassList("project-setup-row");

            var name = new Label(action.Describe());
            name.AddToClassList("project-setup-row__name");
            name.style.whiteSpace = WhiteSpace.Normal;
            row.Add(name);

            var kind = new Label(action.KindLabel);
            kind.AddToClassList("project-setup-row__state");
            if (action.Kind == CleanupActionKind.MoveToTrash)
            {
                kind.AddToClassList("project-setup-row__state--missing");
            }

            row.Add(kind);
            return row;
        }

        private void RebuildStructure()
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

        private void CleanUpTemplate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Clean up template", "Exit Play Mode before cleaning up the template.", "OK");
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Clean up template",
                "These changes will be applied:\n\n" + _cleanupPlan.Describe() + "\n\n" +
                "Trashed items go to the system Trash and can be recovered. Moves keep every reference intact, " +
                "but they cannot be undone with Undo.",
                "Apply",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            // A scene that is about to move must not carry unsaved changes.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var result = TemplateCleanupApplier.Apply(_cleanupPlan, new UnityAssetOperations());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _cleanupErrors = new List<string>(result.Errors);
            StudioLog.Info($"Template cleanup: {result.Moved} asset(s) moved, {result.Trashed} item(s) sent to the Trash.");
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
