using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>
    /// The studio's standard folder layout. It is game-agnostic: a project can replace it with a
    /// <see cref="StudioProjectStructureAsset"/>.
    /// </summary>
    public static class ProjectStructureStandard
    {
        // Only leaves are listed: parent folders are added automatically.
        private static readonly string[] s_leafFolders =
        {
            "_Project/Art/Animations",
            "_Project/Art/Materials",
            "_Project/Art/Models",
            "_Project/Art/Textures",
            "_Project/Audio/Ambience",
            "_Project/Audio/Music",
            "_Project/Audio/SFX",
            "_Project/Data",
            "_Project/Prefabs",
            "_Project/Scenes",
            "_Project/Scripts/Editor",
            "_Project/Scripts/Runtime",
            "_Project/Settings",
            "_Project/Tests/EditMode",
            "_Project/Tests/PlayMode",
            "_Project/UI/Fonts",
            "_Project/UI/Sprites",
            "_Project/UI/USS",
            "_Project/UI/UXML",
            "_Project/VFX",
            "ThirdParty",
        };

        /// <summary>The leaf folders of the standard, in tree order.</summary>
        public static IReadOnlyList<string> LeafFolders => s_leafFolders;

        public static ProjectStructureDefinition CreateDefinition()
        {
            return ProjectStructureDefinition.Create(s_leafFolders, out _);
        }
    }
}
