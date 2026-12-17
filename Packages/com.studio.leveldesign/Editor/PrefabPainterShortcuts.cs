using System.Collections.Generic;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Lists the Scene view controls of the Prefab Painter in the Studio shortcuts window.</summary>
    public sealed class PrefabPainterShortcuts : IStudioShortcutSource
    {
        private const string Tool = "Prefab Painter";

        public IEnumerable<StudioShortcut> GetShortcuts()
        {
            yield return new StudioShortcut(Tool, "Left drag", "Paint prefabs with the brush.");
            yield return new StudioShortcut(Tool, "Shift + left drag", "Erase the prefabs painted under the brush.");
            yield return new StudioShortcut(Tool, "Ctrl/Cmd + mouse wheel", "Change the brush radius.");
            yield return new StudioShortcut(Tool, "Left click", "Place one prefab (Place mode).");
            yield return new StudioShortcut(Tool, "R", "Turn the prefab 90 degrees before placing it (Place mode).");
            yield return new StudioShortcut(Tool, "Alt + mouse", "Orbit the Scene view without painting.");
            yield return new StudioShortcut(Tool, "Esc", "Leave the painter.");
        }
    }
}
