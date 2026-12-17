using System.Collections.Generic;

namespace Studio.Runtime.LightingRendering
{
    /// <summary>
    /// A component next to a <see cref="LightingPresetController"/> that wants to follow the preset, for example to
    /// swap a post-processing volume. Optional parts of the package use it so the core never depends on them.
    /// </summary>
    public interface ILightingPresetListener
    {
        /// <summary>
        /// Called while a preset is applied or blended. <paramref name="progress"/> goes from 0 to 1; <paramref name="final"/>
        /// is true once, when the preset is fully applied.
        /// </summary>
        void OnLightingPreset(LightingPreset preset, float progress, bool final);

        /// <summary>Adds the objects the editor should record for Undo before a preset is applied.</summary>
        void CollectUndoTargets(List<UnityEngine.Object> targets);
    }
}
