using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>Finds every <see cref="IStudioPreflightCheck"/> available in the project.</summary>
    public static class StudioPreflightChecks
    {
        /// <summary>New instances of all checks, sorted by order and then by title.</summary>
        public static List<IStudioPreflightCheck> Discover()
        {
            var checks = StudioTypeDiscovery.CreateInstances<IStudioPreflightCheck>(StudioLog.Warning);
            Sort(checks);
            return checks;
        }

        /// <summary>Sorts checks by ascending order, then by title (case-insensitive), then by id.</summary>
        public static void Sort(List<IStudioPreflightCheck> checks)
        {
            checks.Sort((a, b) =>
            {
                var byOrder = a.Order.CompareTo(b.Order);
                if (byOrder != 0)
                {
                    return byOrder;
                }

                var byTitle = string.Compare(a.Title, b.Title, System.StringComparison.OrdinalIgnoreCase);
                return byTitle != 0 ? byTitle : string.CompareOrdinal(a.Id, b.Id);
            });
        }
    }
}
