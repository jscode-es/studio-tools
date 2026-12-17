using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>
    /// Prepares a project in one step: creates the standard folder structure and cleans up the Unity template.
    /// The details are available in collapsible sections.
    /// </summary>
    public sealed class ProjectSetupWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.project/Editor/ProjectSetupWindow.uxml";

        private VisualElement _messages;
        private VisualElement _structureList;
        private VisualElement _cleanupList;
        private Label _sourceLabel;
        private Label _structureStatus;
        private Label _cleanupStatus;
        private Label _setupHint;
        private Button _setupButton;
        private Button _customizeButton;
        private Foldout _structureFoldout;
        private Foldout _cleanupFoldout;

        private ResolvedProjectStructure _structure;
        private ProjectStructureReport _report;
        private TemplateCleanupPlan _cleanupPlan;
        private List<string> _errors = new List<string>();
        private string _resultMessage;

        [MenuItem(StudioMenuPaths.Project + "Project Setup", false, StudioMenuPriority.Project)]
        public static void Open()
        {
            var window = GetWindow<ProjectSetupWindow>();
            window.titleContent = new GUIContent("Project Setup");
            window.minSize = new Vector2(380f, 360f);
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

            _messages = root.Q<VisualElement>("messages");
            _structureList = root.Q<VisualElement>("structure-list");
            _cleanupList = root.Q<VisualElement>("cleanup-list");
            _sourceLabel = root.Q<Label>("source-label");
            _structureStatus = root.Q<Label>("structure-status");
            _cleanupStatus = root.Q<Label>("cleanup-status");
            _setupHint = root.Q<Label>("setup-hint");
            _setupButton = root.Q<Button>("setup-button");
            _customizeButton = root.Q<Button>("customize-button");
            _structureFoldout = root.Q<Foldout>("structure-foldout");
            _cleanupFoldout = root.Q<Foldout>("cleanup-foldout");
            var rescanButton = root.Q<Button>("rescan-button");

            if (_messages == null || _structureList == null || _cleanupList == null || _sourceLabel == null
                || _structureStatus == null || _cleanupStatus == null || _setupHint == null || _setupButton == null
                || _customizeButton == null || _structureFoldout == null || _cleanupFoldout == null || rescanButton == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _messages = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            rescanButton.clicked += () =>
            {
                _errors.Clear();
                _resultMessage = null;
                Scan();
            };
            _setupButton.clicked += SetUpProject;
            _customizeButton.clicked += CustomizeStructure;

            Scan();
        }

        private void OnFocus()
        {
            // The user may have created or removed folders elsewhere.
            if (_messages != null)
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
            _sourceLabel.text = _structure.Description;
            _customizeButton.text = _structure.Asset != null ? "Select structure asset" : "Create editable copy";

            RebuildMessages();
            RebuildSummary();
            RebuildStructureList();
            RebuildCleanupList();
        }

        private void RebuildMessages()
        {
            _messages.Clear();

            if (_errors.Count > 0)
            {
                _messages.Add(CreateMessage(string.Join("\n", _errors), HelpBoxMessageType.Error));
            }

            if (!string.IsNullOrEmpty(_resultMessage))
            {
                _messages.Add(CreateMessage(_resultMessage, HelpBoxMessageType.Info));
            }

            if (_structure.Warnings.Count > 0)
            {
                _messages.Add(CreateMessage(string.Join("\n", _structure.Warnings), HelpBoxMessageType.Warning));
            }

            if (_cleanupPlan.Skipped.Count > 0)
            {
                _messages.Add(CreateMessage(
                    "Left as they are:\n" + string.Join("\n", _cleanupPlan.Skipped),
                    HelpBoxMessageType.Info));
            }
        }

        private static VisualElement CreateMessage(string text, HelpBoxMessageType type)
        {
            var box = new HelpBox(text, type);
            box.style.marginBottom = 8f;
            return box;
        }

        private void RebuildSummary()
        {
            var foldersToCreate = _report.MissingCount;
            var changes = _cleanupPlan.Actions.Count;

            if (_report.Items.Count == 0)
            {
                SetStatus(_structureStatus, "No folders defined", true);
            }
            else if (_report.IsComplete)
            {
                SetStatus(_structureStatus, $"All {_report.Items.Count} folders ready", false);
            }
            else
            {
                var text = $"{foldersToCreate} to create";
                if (_report.ProblemCount > 0)
                {
                    text += $", {_report.ProblemCount} blocked by a file";
                }

                SetStatus(_structureStatus, text, true);
            }

            if (_cleanupPlan.HasChanges)
            {
                SetStatus(_cleanupStatus, $"{changes} change{(changes == 1 ? string.Empty : "s")} pending", true);
            }
            else
            {
                SetStatus(_cleanupStatus, "Clean", false);
            }

            var hasWork = foldersToCreate > 0 || _cleanupPlan.HasChanges;
            _setupButton.text = hasWork ? "Set up project" : "Project is up to date";
            _setupButton.SetEnabled(hasWork);
            _setupHint.text = BuildHint(foldersToCreate, changes);

            _structureFoldout.text = foldersToCreate > 0
                ? $"Folder structure ({foldersToCreate} to create)"
                : "Folder structure";
            _cleanupFoldout.text = _cleanupPlan.HasChanges
                ? $"Template cleanup ({changes} change{(changes == 1 ? string.Empty : "s")})"
                : "Template cleanup";
        }

        private static void SetStatus(Label label, string text, bool pending)
        {
            label.text = text;
            label.EnableInClassList("project-setup-summary__value--pending", pending);
            label.EnableInClassList("project-setup-summary__value--ok", !pending);
        }

        private string BuildHint(int foldersToCreate, int changes)
        {
            if (foldersToCreate == 0 && changes == 0)
            {
                return "Nothing left to do.";
            }

            var parts = new List<string>();
            if (foldersToCreate > 0)
            {
                parts.Add($"create {foldersToCreate} folder{(foldersToCreate == 1 ? string.Empty : "s")}");
            }

            if (changes > 0)
            {
                parts.Add($"apply {changes} template cleanup change{(changes == 1 ? string.Empty : "s")}");
            }

            var hint = "Will " + string.Join(" and ", parts) + ".";
            return changes > 0
                ? hint + " You will review the full list before anything is modified."
                : hint + " Existing content is never touched.";
        }

        private void RebuildStructureList()
        {
            _structureList.Clear();

            if (_report.Items.Count == 0)
            {
                _structureList.Add(new StudioEmptyState(
                    "No folders defined",
                    "The structure asset has no valid folders. Edit it, or delete it to use the standard structure."));
                return;
            }

            foreach (var item in _report.Items)
            {
                _structureList.Add(CreateFolderRow(item));
            }
        }

        private void RebuildCleanupList()
        {
            _cleanupList.Clear();

            if (!_cleanupPlan.HasChanges)
            {
                var none = new Label("No Unity template leftovers were found.");
                none.AddToClassList("studio-card__description");
                _cleanupList.Add(none);
                return;
            }

            foreach (var action in _cleanupPlan.Actions)
            {
                _cleanupList.Add(CreateCleanupRow(action));
            }
        }

        private static VisualElement CreateFolderRow(FolderStatus item)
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

        private static VisualElement CreateCleanupRow(CleanupAction action)
        {
            var row = new VisualElement();
            row.AddToClassList("project-setup-row");

            var name = new Label(action.Describe().Replace("Assets/", string.Empty));
            name.AddToClassList("project-setup-row__name");
            name.tooltip = action.Describe();
            row.Add(name);

            var kind = new Label(action.Kind == CleanupActionKind.Move ? "Move" : "To Trash");
            kind.AddToClassList("project-setup-row__state");
            if (action.Kind == CleanupActionKind.MoveToTrash)
            {
                kind.AddToClassList("project-setup-row__state--missing");
            }

            row.Add(kind);
            return row;
        }

        private static string DescribeState(FolderState state)
        {
            switch (state)
            {
                case FolderState.Present:
                    return "Ready";
                case FolderState.Missing:
                    return "To create";
                case FolderState.Conflict:
                    return "File in the way";
                default:
                    return "Blocked";
            }
        }

        private void SetUpProject()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Set up project", "Exit Play Mode before setting up the project.", "OK");
                return;
            }

            var foldersToCreate = _report.MissingCount;
            var hasCleanup = _cleanupPlan.HasChanges;
            if (foldersToCreate == 0 && !hasCleanup)
            {
                return;
            }

            // Creating folders is harmless; moving and trashing assets is confirmed first.
            if (hasCleanup)
            {
                var message = "These changes will be applied:\n\n";
                if (foldersToCreate > 0)
                {
                    message += $"Create {foldersToCreate} folder{(foldersToCreate == 1 ? string.Empty : "s")} " +
                               "(existing content is never touched)\n\n";
                }

                message += "Unity template cleanup:\n" + _cleanupPlan.Describe() + "\n\n" +
                           "Trashed items go to the system Trash and can be recovered. Moves keep every reference " +
                           "intact, but they cannot be undone with Undo.";

                if (!EditorUtility.DisplayDialog("Set up project", message, "Set up project", "Cancel"))
                {
                    return;
                }

                // A scene that is about to move must not carry unsaved changes.
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
            }

            var errors = new List<string>();
            var created = 0;
            var moved = 0;
            var trashed = 0;

            // Folders first, so the cleanup moves land in the structure that was just created.
            if (foldersToCreate > 0)
            {
                var folderResult = ProjectStructureApplier.CreateMissing(_report);
                created = folderResult.Created.Count;
                errors.AddRange(folderResult.Errors);
            }

            if (hasCleanup)
            {
                var cleanupResult = TemplateCleanupApplier.Apply(_cleanupPlan, new UnityAssetOperations());
                moved = cleanupResult.Moved;
                trashed = cleanupResult.Trashed;
                errors.AddRange(cleanupResult.Errors);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _errors = errors;
            _resultMessage = $"Done: {created} folder(s) created, {moved} asset(s) moved, {trashed} item(s) sent to the Trash.";
            StudioLog.Info("Project Setup. " + _resultMessage);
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
                _errors = new List<string> { $"The folder 'Assets/{folder}' could not be created." };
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
            _errors.Clear();
            _resultMessage = null;
            Scan();
        }
    }
}
