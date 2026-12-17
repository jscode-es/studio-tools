using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Core
{
    /// <summary>A window that should be captured for the documentation.</summary>
    [Serializable]
    public sealed class DocScreenshotEntry
    {
        /// <summary>Image path relative to the package root, for example <c>Documentation~/images/inventory.png</c>.</summary>
        public string image;

        /// <summary>Menu item that opens the window, for example <c>Studio/Gameplay/Inventory</c>.</summary>
        public string menu;

        /// <summary>Wanted size of the window in points. Docked windows keep their size.</summary>
        public int width = 900;

        public int height = 680;
    }

    [Serializable]
    internal sealed class DocScreenshotFile
    {
        public List<DocScreenshotEntry> shots = new List<DocScreenshotEntry>();
    }

    /// <summary>Reads the <c>screenshots.json</c> a package keeps beside its documentation.</summary>
    public static class DocScreenshots
    {
        public const string FileName = "screenshots.json";

        /// <summary>Entries of the file. Entries without an image or a menu are skipped. An invalid file gives an empty list.</summary>
        public static IReadOnlyList<DocScreenshotEntry> Parse(string json)
        {
            var result = new List<DocScreenshotEntry>();
            if (string.IsNullOrWhiteSpace(json))
            {
                return result;
            }

            DocScreenshotFile file;
            try
            {
                file = JsonUtility.FromJson<DocScreenshotFile>(json);
            }
            catch (ArgumentException)
            {
                return result;
            }

            if (file == null || file.shots == null)
            {
                return result;
            }

            foreach (var entry in file.shots)
            {
                if (entry != null && !string.IsNullOrWhiteSpace(entry.image) && !string.IsNullOrWhiteSpace(entry.menu))
                {
                    entry.width = Mathf.Clamp(entry.width, 320, 2400);
                    entry.height = Mathf.Clamp(entry.height, 240, 1600);
                    result.Add(entry);
                }
            }

            return result;
        }
    }
}
