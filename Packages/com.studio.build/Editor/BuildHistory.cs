using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>The most recent builds of this machine, newest first. Not shared through Git.</summary>
    [Serializable]
    public sealed class BuildHistory
    {
        public const int DefaultCapacity = 20;

        public List<BuildReportData> entries = new List<BuildReportData>();

        /// <summary>Adds the report at the top and drops the oldest ones beyond <paramref name="capacity"/>.</summary>
        public void Add(BuildReportData report, int capacity = DefaultCapacity)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            entries.Insert(0, report);
            if (capacity > 0 && entries.Count > capacity)
            {
                entries.RemoveRange(capacity, entries.Count - capacity);
            }
        }

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>Reads a history. Corrupt or empty text gives an empty history instead of an exception.</summary>
        public static BuildHistory FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new BuildHistory();
            }

            try
            {
                var history = JsonUtility.FromJson<BuildHistory>(json);
                if (history == null)
                {
                    return new BuildHistory();
                }

                history.entries = history.entries ?? new List<BuildReportData>();
                return history;
            }
            catch (ArgumentException)
            {
                return new BuildHistory();
            }
        }
    }
}
