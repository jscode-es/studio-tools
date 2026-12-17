using System;

namespace Studio.Editor.Core
{
    /// <summary>Outcome of an <see cref="IStudioPreflightCheck"/>.</summary>
    public sealed class StudioPreflightResult
    {
        public StudioPreflightResult(int errorCount, int warningCount, string summary)
        {
            if (errorCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(errorCount));
            }

            if (warningCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(warningCount));
            }

            ErrorCount = errorCount;
            WarningCount = warningCount;
            Summary = summary ?? string.Empty;
        }

        /// <summary>Problems that must stop the build.</summary>
        public int ErrorCount { get; }

        /// <summary>Problems worth knowing about that do not stop the build.</summary>
        public int WarningCount { get; }

        /// <summary>One short sentence for the build report.</summary>
        public string Summary { get; }

        public bool Passed => ErrorCount == 0;
    }
}
