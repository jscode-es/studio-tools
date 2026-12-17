using Studio.Editor.Core;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>Registers the Animation tools in the module catalogue.</summary>
    public sealed class AnimationModule : IStudioModule
    {
        public string Id => "studio.animation.tools";

        public string DisplayName => "Animation";

        public string Description => "Animator Controller validator, animation event editor and batch FBX import presets, all on the native Animator.";

        public StudioCategory Category => StudioCategory.Animation;

        public void Open() => AnimationWindow.Open();
    }
}
