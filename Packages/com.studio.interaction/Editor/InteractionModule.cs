using Studio.Editor.Core;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Registers the Interaction System in the module catalogue.</summary>
    public sealed class InteractionModule : IStudioModule
    {
        public string Id => "studio.gameplay.interaction";

        public string DisplayName => "Interaction System";

        public string Description => "One way to use doors, pickups, levers and conversations in every game, with keys, hold-to-use, highlight and an on-screen prompt.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => InteractionWindow.Open();
    }
}
