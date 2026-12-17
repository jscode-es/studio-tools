using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>Static description of one <see cref="StudioCategory"/>.</summary>
    public readonly struct StudioCategoryInfo
    {
        public StudioCategoryInfo(StudioCategory category, string displayName, string menuPath, int priority)
        {
            Category = category;
            DisplayName = displayName;
            MenuPath = menuPath;
            Priority = priority;
        }

        public StudioCategory Category { get; }

        /// <summary>Human readable name, as used in the Dashboard.</summary>
        public string DisplayName { get; }

        /// <summary>Menu prefix ending with '/', ready to be concatenated with an item name.</summary>
        public string MenuPath { get; }

        /// <summary>Menu priority shared by the items of this category.</summary>
        public int Priority { get; }
    }

    /// <summary>Catalogue of the Studio categories, in menu order.</summary>
    public static class StudioCategories
    {
        private static readonly StudioCategoryInfo[] s_all =
        {
            new StudioCategoryInfo(StudioCategory.Project, "Project", StudioMenuPaths.Project, StudioMenuPriority.Project),
            new StudioCategoryInfo(StudioCategory.Assets, "Assets", StudioMenuPaths.Assets, StudioMenuPriority.Assets),
            new StudioCategoryInfo(StudioCategory.WorldBuilding, "World Building", StudioMenuPaths.WorldBuilding, StudioMenuPriority.WorldBuilding),
            new StudioCategoryInfo(StudioCategory.LevelDesign, "Level Design", StudioMenuPaths.LevelDesign, StudioMenuPriority.LevelDesign),
            new StudioCategoryInfo(StudioCategory.Characters, "Characters", StudioMenuPaths.Characters, StudioMenuPriority.Characters),
            new StudioCategoryInfo(StudioCategory.Animation, "Animation", StudioMenuPaths.Animation, StudioMenuPriority.Animation),
            new StudioCategoryInfo(StudioCategory.Gameplay, "Gameplay", StudioMenuPaths.Gameplay, StudioMenuPriority.Gameplay),
            new StudioCategoryInfo(StudioCategory.AI, "AI", StudioMenuPaths.AI, StudioMenuPriority.AI),
            new StudioCategoryInfo(StudioCategory.Physics, "Physics", StudioMenuPaths.Physics, StudioMenuPriority.Physics),
            new StudioCategoryInfo(StudioCategory.UIUX, "UI/UX", StudioMenuPaths.UIUX, StudioMenuPriority.UIUX),
            new StudioCategoryInfo(StudioCategory.Audio, "Audio", StudioMenuPaths.Audio, StudioMenuPriority.Audio),
            new StudioCategoryInfo(StudioCategory.LightingRendering, "Lighting & Rendering", StudioMenuPaths.LightingRendering, StudioMenuPriority.LightingRendering),
            new StudioCategoryInfo(StudioCategory.Localization, "Localization", StudioMenuPaths.Localization, StudioMenuPriority.Localization),
            new StudioCategoryInfo(StudioCategory.Optimization, "Optimization", StudioMenuPaths.Optimization, StudioMenuPriority.Optimization),
            new StudioCategoryInfo(StudioCategory.QADebug, "QA & Debug", StudioMenuPaths.QADebug, StudioMenuPriority.QADebug),
            new StudioCategoryInfo(StudioCategory.BuildDeploy, "Build & Deploy", StudioMenuPaths.BuildDeploy, StudioMenuPriority.BuildDeploy),
            new StudioCategoryInfo(StudioCategory.Settings, "Settings", StudioMenuPaths.Settings, StudioMenuPriority.Settings),
            new StudioCategoryInfo(StudioCategory.Help, "Help", StudioMenuPaths.Help, StudioMenuPriority.Help),
        };

        /// <summary>All categories in menu order.</summary>
        public static IReadOnlyList<StudioCategoryInfo> All => s_all;

        public static StudioCategoryInfo Get(StudioCategory category)
        {
            for (var i = 0; i < s_all.Length; i++)
            {
                if (s_all[i].Category == category)
                {
                    return s_all[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(category), category, "Category has no registered info.");
        }
    }
}
