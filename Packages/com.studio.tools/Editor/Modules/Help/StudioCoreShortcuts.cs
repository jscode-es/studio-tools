using System.Collections.Generic;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Shortcuts that belong to the Studio core itself.</summary>
    public sealed class StudioCoreShortcuts : IStudioShortcutSource
    {
        public IEnumerable<StudioShortcut> GetShortcuts()
        {
            yield return new StudioShortcut("Studio", "Ctrl/Cmd + K (default)", "Open Unity's search window, then type studio: to find Studio tools and commands.");
        }
    }
}
