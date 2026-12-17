using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>Read-only view of the project's assets. Implemented over the file system and by fakes in tests.</summary>
    public interface IAssetCatalog
    {
        bool Exists(string assetPath);

        /// <summary>Asset paths of the direct children of a folder, without <c>.meta</c> files.</summary>
        IReadOnlyList<string> GetChildren(string folderPath);
    }

    /// <summary>
    /// Plans the cleanup of the Unity URP project template: removes the tutorial and moves the template's
    /// scenes, settings and input actions into <c>Assets/_Project</c>.
    /// </summary>
    public static class TemplateCleanupPlanner
    {
        public const string ProjectRoot = "Assets/_Project";

        public const string TutorialFolder = "Assets/TutorialInfo";
        public const string TutorialScript = "Assets/TutorialInfo/Readme.cs";
        public const string TutorialAsset = "Assets/Readme.asset";

        private static readonly string[][] s_folderMoves =
        {
            new[] { "Assets/Scenes", ProjectRoot + "/Scenes" },
            new[] { "Assets/Settings", ProjectRoot + "/Settings" },
        };

        // Single assets the template leaves in the Assets root.
        private static readonly string[][] s_fileMoves =
        {
            new[] { "Assets/InputSystem_Actions.inputactions", ProjectRoot + "/Settings" },
        };

        public static TemplateCleanupPlan Plan(IAssetCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var actions = new List<CleanupAction>();
            var skipped = new List<string>();

            foreach (var move in s_folderMoves)
            {
                PlanFolderMove(catalog, move[0], move[1], actions, skipped);
            }

            foreach (var move in s_fileMoves)
            {
                PlanFileMove(catalog, move[0], move[1], actions, skipped);
            }

            PlanTutorial(catalog, actions, skipped);
            return new TemplateCleanupPlan(actions, skipped);
        }

        private static void PlanFolderMove(
            IAssetCatalog catalog,
            string sourceFolder,
            string targetFolder,
            List<CleanupAction> actions,
            List<string> skipped)
        {
            if (!catalog.Exists(sourceFolder))
            {
                return;
            }

            var allMoved = true;
            foreach (var child in catalog.GetChildren(sourceFolder))
            {
                var target = targetFolder + "/" + GetName(child);
                if (catalog.Exists(target))
                {
                    skipped.Add($"{child} (already exists in {targetFolder})");
                    allMoved = false;
                    continue;
                }

                actions.Add(CleanupAction.Move(child, target));
            }

            if (allMoved)
            {
                actions.Add(CleanupAction.Trash(sourceFolder, true));
            }
        }

        private static void PlanFileMove(
            IAssetCatalog catalog,
            string source,
            string targetFolder,
            List<CleanupAction> actions,
            List<string> skipped)
        {
            if (!catalog.Exists(source))
            {
                return;
            }

            var target = targetFolder + "/" + GetName(source);
            if (catalog.Exists(target))
            {
                skipped.Add($"{source} (already exists in {targetFolder})");
                return;
            }

            actions.Add(CleanupAction.Move(source, target));
        }

        private static void PlanTutorial(IAssetCatalog catalog, List<CleanupAction> actions, List<string> skipped)
        {
            // The tutorial folder and Readme.asset belong together: the asset is an instance of the script in the folder.
            var isTemplateTutorial = catalog.Exists(TutorialScript);

            if (catalog.Exists(TutorialFolder))
            {
                if (isTemplateTutorial)
                {
                    actions.Add(CleanupAction.Trash(TutorialFolder));
                }
                else
                {
                    skipped.Add($"{TutorialFolder} (does not look like the template tutorial)");
                }
            }

            if (catalog.Exists(TutorialAsset))
            {
                if (isTemplateTutorial)
                {
                    actions.Add(CleanupAction.Trash(TutorialAsset));
                }
                else
                {
                    skipped.Add($"{TutorialAsset} (does not belong to the template tutorial)");
                }
            }
        }

        private static string GetName(string assetPath)
        {
            var slash = assetPath.LastIndexOf('/');
            return slash < 0 ? assetPath : assetPath.Substring(slash + 1);
        }
    }
}
