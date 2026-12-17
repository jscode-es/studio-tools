using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>Puts the objects a game needs into the open scene: the quest manager, the dialogue runner with its view, and the quest tracker.</summary>
    internal static class DialogueSetup
    {
        private const string UiRoot = "Assets/_Project/UI";
        private const string PanelSettingsPath = UiRoot + "/StudioPanelSettings.asset";
        private const string UiKitThemeSheetPath = "Packages/com.studio.uikit/Runtime/Styles/StudioKit.uss";
        private const string UiKitRuntimeThemePath = "Packages/com.studio.uikit/Runtime/Theme/StudioRuntimeTheme.tss";

        public static bool CanSaveQuests => OptionalTypes.Find(OptionalTypes.SaveState) != null && OptionalTypes.Find(OptionalTypes.Saveable) != null;

        public static string AddQuestManager(bool saveWithSaveSystem)
        {
            if (Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include) != null)
            {
                return "The scene already has a Quest Manager.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add Quest Manager");
            var group = Undo.GetCurrentGroup();

            var holder = new GameObject("Quest Manager");
            Undo.RegisterCreatedObjectUndo(holder, "Add Quest Manager");
            var manager = Undo.AddComponent<QuestManager>(holder);

            var notes = "Added a Quest Manager.";
            var database = DialogueProject.EnsureDatabase();
            if (database != null)
            {
                var serialized = new SerializedObject(manager);
                serialized.FindProperty("_database").objectReferenceValue = database;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (saveWithSaveSystem && CanSaveQuests)
            {
                Undo.AddComponent(holder, OptionalTypes.Find(OptionalTypes.Saveable));
                Undo.AddComponent(holder, OptionalTypes.Find(OptionalTypes.SaveState));
                notes += " Its state is saved with the Save System.";
            }

            Finish(holder, group);
            return notes;
        }

        public static string AddDialogueRunner()
        {
            if (Object.FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include) != null)
            {
                return "The scene already has a Dialogue Runner.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add Dialogue");
            var group = Undo.GetCurrentGroup();

            var holder = new GameObject("Dialogue");
            Undo.RegisterCreatedObjectUndo(holder, "Add Dialogue");
            var runner = Undo.AddComponent<DialogueRunner>(holder);
            var document = Undo.AddComponent<UIDocument>(holder);
            var view = Undo.AddComponent<DialogueView>(holder);

            document.panelSettings = EnsurePanelSettings();
            EditorUtility.SetDirty(document);

            var database = DialogueProject.EnsureDatabase();
            var runnerObject = new SerializedObject(runner);
            runnerObject.FindProperty("_database").objectReferenceValue = database;
            runnerObject.ApplyModifiedPropertiesWithoutUndo();

            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_runner").objectReferenceValue = runner;
            viewObject.FindProperty("_panelSettings").objectReferenceValue = document.panelSettings;
            viewObject.FindProperty("_themeSheet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiKitThemeSheetPath);
            viewObject.ApplyModifiedPropertiesWithoutUndo();

            Finish(holder, group);
            return "Added a Dialogue Runner with its view" + (viewObject.FindProperty("_themeSheet").objectReferenceValue != null ? " in the UI Kit look." : ".");
        }

        public static string AddQuestTracker()
        {
            if (Object.FindFirstObjectByType<QuestTrackerView>(FindObjectsInactive.Include) != null)
            {
                return "The scene already has a Quest Tracker.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add Quest Tracker");
            var group = Undo.GetCurrentGroup();

            var holder = new GameObject("Quest Tracker");
            Undo.RegisterCreatedObjectUndo(holder, "Add Quest Tracker");
            var document = Undo.AddComponent<UIDocument>(holder);
            var tracker = Undo.AddComponent<QuestTrackerView>(holder);

            document.panelSettings = EnsurePanelSettings();
            EditorUtility.SetDirty(document);

            var trackerObject = new SerializedObject(tracker);
            trackerObject.FindProperty("_panelSettings").objectReferenceValue = document.panelSettings;
            trackerObject.FindProperty("_themeSheet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiKitThemeSheetPath);
            trackerObject.ApplyModifiedPropertiesWithoutUndo();

            Finish(holder, group);
            return "Added a Quest Tracker.";
        }

        private static void Finish(GameObject holder, int undoGroup)
        {
            if (holder.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(holder.scene);
            }

            Selection.activeGameObject = holder;
            Undo.CollapseUndoOperations(undoGroup);
        }

        /// <summary>The Panel Settings shared with the UI Kit and the Interaction prompt (same path), created when missing.</summary>
        private static PanelSettings EnsurePanelSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (existing != null)
            {
                return existing;
            }

            DialogueProject.EnsureFolder(UiRoot);
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.themeStyleSheet = FindTheme();
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static ThemeStyleSheet FindTheme()
        {
            var uiKit = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiKitRuntimeThemePath);
            if (uiKit != null)
            {
                return uiKit;
            }

            var guids = AssetDatabase.FindAssets("UnityDefaultRuntimeTheme t:ThemeStyleSheet");
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }
    }
}
