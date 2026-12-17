using Studio.Editor.Core;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>Registers World Streaming in the module catalogue.</summary>
    public sealed class StreamingModule : IStudioModule
    {
        public string Id => "studio.streaming.tools";

        public string DisplayName => "World Streaming";

        public string Description => "Splits a big world into cells that load and unload around the player, with a cell map and a validator.";

        public StudioCategory Category => StudioCategory.WorldBuilding;

        public void Open() => StreamingWindow.Open();
    }
}
