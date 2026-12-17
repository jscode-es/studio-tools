using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>Menu items that create hierarchy headers and mark assets as favorites.</summary>
    internal static class WorkspaceCommands
    {
        private const string SeparatorMenu = "GameObject/Studio/Hierarchy Separator";
        private const string FavoriteMenu = "Assets/Studio/Toggle Favorite";

        /// <summary>
        /// Creates an empty object named like a header. Its tag is EditorOnly, so Unity leaves it out of builds.
        /// </summary>
        [MenuItem(SeparatorMenu, false, 10)]
        internal static void CreateSeparator()
        {
            var separator = new GameObject(WorkspaceSeparator.DefaultName);
            Undo.RegisterCreatedObjectUndo(separator, "Create Hierarchy Separator");
            separator.tag = "EditorOnly";

            var parent = Selection.activeGameObject;
            if (parent != null)
            {
                Undo.SetTransformParent(separator.transform, parent.transform.parent, "Create Hierarchy Separator");
                separator.transform.SetSiblingIndex(parent.transform.GetSiblingIndex() + 1);
            }

            Selection.activeGameObject = separator;
        }

        [MenuItem(FavoriteMenu, false, 2000)]
        internal static void ToggleFavorite()
        {
            var data = WorkspaceUserData.instance;
            var added = 0;
            var removed = 0;
            foreach (var guid in Selection.assetGUIDs)
            {
                if (WorkspaceLists.Toggle(data.FavoriteGuids, guid))
                {
                    added++;
                }
                else
                {
                    removed++;
                }
            }

            data.SaveSettings();
            StudioLog.Info($"Favorites: {added} added, {removed} removed.");
        }

        [MenuItem(FavoriteMenu, true)]
        internal static bool ToggleFavoriteValidate()
        {
            return Selection.assetGUIDs.Length > 0;
        }
    }
}
