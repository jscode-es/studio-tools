using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>Finds the module that owns a pre-build check, so the Health panel can offer an "Open" button.</summary>
    public static class StudioHealthLinks
    {
        /// <summary>
        /// A module owns a check when its id is the check's id or starts with it plus a dot (<c>studio.scenes</c> and
        /// <c>studio.scenes.tools</c>), or when its display name is the check's title. Returns null when nothing fits.
        /// </summary>
        public static IStudioModule FindModule(IStudioPreflightCheck check, IReadOnlyList<IStudioModule> modules)
        {
            if (check == null)
            {
                return null;
            }

            for (var i = 0; i < modules.Count; i++)
            {
                var id = modules[i].Id;
                if (string.Equals(id, check.Id, StringComparison.Ordinal)
                    || id.StartsWith(check.Id + ".", StringComparison.Ordinal))
                {
                    return modules[i];
                }
            }

            for (var i = 0; i < modules.Count; i++)
            {
                if (string.Equals(modules[i].DisplayName, check.Title, StringComparison.OrdinalIgnoreCase))
                {
                    return modules[i];
                }
            }

            return null;
        }
    }
}
