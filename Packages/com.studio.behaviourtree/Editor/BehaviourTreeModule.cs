using Studio.Editor.Core;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>Registers the Behaviour Tree editor in the module catalogue.</summary>
    public sealed class BehaviourTreeModule : IStudioModule
    {
        public string Id => "studio.behaviourtree";

        public string DisplayName => "Behaviour Tree";

        public string Description => "Visual behaviour trees for NPCs with a blackboard, ready-made NavMesh and sight actions, and live debugging in Play Mode.";

        public StudioCategory Category => StudioCategory.AI;

        public void Open() => BehaviourTreeWindow.Open();
    }
}
