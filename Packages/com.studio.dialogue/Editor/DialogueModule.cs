using Studio.Editor.Core;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>Registers Dialogue and Quests in the module catalogue.</summary>
    public sealed class DialogueModule : IStudioModule
    {
        public string Id => "studio.gameplay.dialogue";

        public string DisplayName => "Dialogue and Quests";

        public string Description => "Conversations with branches and a quest log for every game, with conditions and actions that connect them to items, quests and flags.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => DialogueWindow.Open();
    }
}
