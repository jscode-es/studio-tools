using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// <remarks>
    /// The asset is read one YAML document (one serialized object) at a time. Some objects are skipped on purpose,
    /// because Unity's own templates and packages leave stale data in them that is harmless:
    /// <list type="bullet">
    /// <item>Hidden objects (<c>m_ObjectHideFlags</c> other than 0), such as the test components that the URP
    /// template stores inside its Volume Profile, and stripped prefab-instance stubs.</item>
    /// <item>ScriptableObject-like objects whose script belongs to a Unity package (for example URP renderer data):
    /// the package refreshes the resources they reference by itself.</item>
    /// </list>
    /// Components on GameObjects and objects with scripts of the project are always checked.
    /// </remarks>
    public static class ReferenceScanner
    {
        private static readonly string[] s_scannableExtensions = { ".prefab", ".unity", ".mat", ".asset", ".controller", ".anim", ".overrideController" };

        private static readonly Regex s_documentHeader = new Regex(@"^--- !u!\d+ &-?\d+.*$", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex s_guid = new Regex("guid: ([0-9a-f]{32})", RegexOptions.Compiled);
        private static readonly Regex s_script = new Regex(@"m_Script: \{fileID: (\d+)(?:, guid: ([0-9a-f]{32}))?", RegexOptions.Compiled);
        private static readonly Regex s_hideFlags = new Regex(@"m_ObjectHideFlags: (\d+)", RegexOptions.Compiled);
        private static readonly Regex s_gameObject = new Regex(@"m_GameObject: \{fileID: (-?\d+)\}", RegexOptions.Compiled);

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
        /// <param name="isUnityPackageGuid">Tells whether a GUID is an asset of a Unity package (<c>Packages/com.unity.*</c>). Optional.</param>
        public static ReferenceScanResult Scan(string yaml, Func<string, bool> guidExists, Func<string, bool> isUnityPackageGuid = null)
        {
            var missing = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var missingScripts = 0;

            foreach (var document in SplitDocuments(yaml))
            {
                if (document.Header.EndsWith(" stripped", StringComparison.Ordinal))
                {
                    continue;
                }

                var hideFlags = ReadNumber(s_hideFlags, document.Body, 0);
                if (hideFlags != 0)
                {
                    continue;
                }

                var isComponent = ReadNumber(s_gameObject, document.Body, 0) != 0;

                string scriptGuid = null;
                foreach (Match match in s_script.Matches(document.Body))
                {
                    if (match.Groups[1].Value == "0")
                    {
                        missingScripts++;
                    }
                    else if (scriptGuid == null && match.Groups[2].Success)
                    {
                        scriptGuid = match.Groups[2].Value;
                    }
                }

                var managedByUnityPackage = !isComponent
                                            && scriptGuid != null
                                            && isUnityPackageGuid != null
                                            && isUnityPackageGuid(scriptGuid);
                if (managedByUnityPackage)
                {
                    continue;
                }

                CollectMissingGuids(document.Body, guidExists, seen, missing);
            }

            return new ReferenceScanResult(missing, missingScripts);
        }

        private static void CollectMissingGuids(string text, Func<string, bool> guidExists, HashSet<string> seen, List<string> missing)
        {
            foreach (Match match in s_guid.Matches(text))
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
        }

        private static long ReadNumber(Regex pattern, string text, long fallback)
        {
            var match = pattern.Match(text);
            return match.Success && long.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
        }

        private static List<YamlDocument> SplitDocuments(string yaml)
        {
            var documents = new List<YamlDocument>();
            var headers = s_documentHeader.Matches(yaml);

            if (headers.Count == 0)
            {
                documents.Add(new YamlDocument(string.Empty, yaml));
                return documents;
            }

            for (var i = 0; i < headers.Count; i++)
            {
                var start = headers[i].Index + headers[i].Length;
                var end = i + 1 < headers.Count ? headers[i + 1].Index : yaml.Length;
                documents.Add(new YamlDocument(headers[i].Value.TrimEnd(), yaml.Substring(start, end - start)));
            }

            return documents;
        }

        private readonly struct YamlDocument
        {
            public YamlDocument(string header, string body)
            {
                Header = header;
                Body = body;
            }

            public string Header { get; }

            public string Body { get; }
        }
    }
}
