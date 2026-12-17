using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Studio.Editor.Modules.AssetValidator
{
    public sealed class ReferenceScanResult
    {
        public ReferenceScanResult(IReadOnlyList<string> missingGuids, int missingScriptCount)
        {
            MissingGuids = missingGuids;
            MissingScriptCount = missingScriptCount;
        }

        /// <summary>GUIDs referenced by the asset that no longer match any asset.</summary>
        public IReadOnlyList<string> MissingGuids { get; }

        /// <summary>Components whose script was deleted.</summary>
        public int MissingScriptCount { get; }
    }

    /// <summary>
    /// Finds broken references by reading the text serialization of an asset (Unity YAML), without loading the asset.
    /// This is fast, never touches the editor state and only needs the asset to be serialized as text.
    /// </summary>
    public static class ReferenceScanner
    {
        private static readonly string[] s_scannableExtensions = { ".prefab", ".unity", ".mat", ".asset", ".controller", ".anim", ".overrideController" };

        private static readonly Regex s_guid = new Regex("guid: ([0-9a-f]{32})", RegexOptions.Compiled);
        private static readonly Regex s_missingScript = new Regex(@"m_Script: \{fileID: 0\}", RegexOptions.Compiled);

        public static bool IsScannableExtension(string extension)
        {
            foreach (var candidate in s_scannableExtensions)
            {
                if (string.Equals(candidate, extension, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <param name="yaml">Full text of the asset.</param>
        /// <param name="guidExists">Tells whether a GUID matches an asset of the project or of an installed package.</param>
        public static ReferenceScanResult Scan(string yaml, Func<string, bool> guidExists)
        {
            var missing = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match match in s_guid.Matches(yaml))
            {
                var guid = match.Groups[1].Value;

                // Unity's built-in resources use GUIDs that start with zeros and are never missing.
                if (guid.StartsWith("0000000000000000", StringComparison.Ordinal) || !seen.Add(guid))
                {
                    continue;
                }

                if (!guidExists(guid))
                {
                    missing.Add(guid);
                }
            }

            return new ReferenceScanResult(missing, s_missingScript.Matches(yaml).Count);
        }
    }
}
