using System.Collections.Generic;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// Game-wide data that is not tied to a scene object: the player's inventory, quest progress, settings.
    /// Register it with <see cref="StudioSave.RegisterSection"/>.
    /// </summary>
    public interface ISaveSection
    {
        /// <summary>Unique name of the section in the save file.</summary>
        string SectionKey { get; }

        /// <summary>The data as JSON. Return null to leave the section out of the save.</summary>
        string Capture();

        void Restore(string json);
    }

    /// <summary>
    /// State of a scene object. Put a component that implements it next to a <see cref="Saveable"/>; most games derive
    /// from <see cref="SaveableState{T}"/> instead of implementing this by hand.
    /// </summary>
    public interface ISaveableState
    {
        /// <summary>Unique name among the state components of the same object.</summary>
        string StateKey { get; }

        /// <summary>The state as JSON. Return null to save nothing.</summary>
        string CaptureState();

        void RestoreState(string json);
    }

    /// <summary>What happened when the saved objects were put back in the scene.</summary>
    public sealed class EntityRestoreReport
    {
        public int Restored { get; set; }

        /// <summary>Ids that were saved but have no object in the scene now.</summary>
        public List<string> MissingIds { get; } = new List<string>();

        /// <summary>Messages about states that could not be restored.</summary>
        public List<string> Problems { get; } = new List<string>();
    }

    /// <summary>Collects and restores the state of the objects of the scene. The game uses the real scene; tests use a fake.</summary>
    public interface ISaveEntityProvider
    {
        List<SaveEntity> Capture(List<string> problems);

        EntityRestoreReport Restore(IReadOnlyList<SaveEntity> entities);
    }
}
