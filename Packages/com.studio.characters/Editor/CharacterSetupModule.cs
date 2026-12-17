using Studio.Editor.Core;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Registers Character Setup in the module catalogue.</summary>
    public sealed class CharacterSetupModule : IStudioModule
    {
        public string Id => "studio.characters.setup";

        public string DisplayName => "Character Setup";

        public string Description => "Imports a character with the studio's rules, builds its Animator Controller from a template, creates its prefab for a player or an NPC and validates it.";

        public StudioCategory Category => StudioCategory.Characters;

        public void Open() => CharacterSetupWindow.Open();
    }
}
