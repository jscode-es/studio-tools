using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>One asset (or one kind of data of an asset) as it ended up inside a build.</summary>
    [Serializable]
    public sealed class BuildSizeAsset
    {
        public string path;
        public string type;
        public long bytes;
    }

    /// <summary>One file written by the build, such as the player executable or a data file.</summary>
    [Serializable]
    public sealed class BuildSizeFile
    {
        public string path;
        public string role;
        public long bytes;
    }

    /// <summary>
    /// How big a build is and where the size comes from. Saved next to every successful build so that two builds can be
    /// compared later. The asset list keeps the largest entries only; what was left out is summed in
    /// <see cref="omittedBytes"/>.
    /// </summary>
    [Serializable]
    public sealed class BuildSizeReport
    {
        public string id;
        public string profileName;
        public string platform;
        public string version;
        public int buildNumber;
        public string finishedUtc;
        public long totalBytes;
        public long assetBytes;
        public int omittedCount;
        public long omittedBytes;
        public List<BuildSizeAsset> assets = new List<BuildSizeAsset>();
        public List<BuildSizeFile> files = new List<BuildSizeFile>();

        /// <summary>The part of the build that is not a packed asset: engine, compiled code and runtime data.</summary>
        public long OtherBytes => Math.Max(0L, totalBytes - assetBytes);

        public bool IsTruncated => omittedCount > 0;

        public string ToJson() => JsonUtility.ToJson(this, false);

        public static BuildSizeReport FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                var report = JsonUtility.FromJson<BuildSizeReport>(json);
                if (report == null)
                {
                    return null;
                }

                report.assets = report.assets ?? new List<BuildSizeAsset>();
                report.files = report.files ?? new List<BuildSizeFile>();
                return report;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
