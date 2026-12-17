using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Studio.Editor.Modules.Help
{
    /// <summary>
    /// Loads the documentation screenshots from disk. They live in a <c>Documentation~</c> folder, which Unity
    /// does not import, so they are read as plain files. A file that changed on disk is read again.
    /// </summary>
    public sealed class DocImageCache : IDisposable
    {
        private sealed class Entry
        {
            public Texture2D Texture;
            public DateTime WriteTime;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The image at <paramref name="path"/>, or null when the file does not exist or is not a readable image.</summary>
        public Texture2D Get(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            var writeTime = File.GetLastWriteTimeUtc(path);
            if (_entries.TryGetValue(path, out var entry) && entry.WriteTime == writeTime && entry.Texture != null)
            {
                return entry.Texture;
            }

            Release(path);

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                return null;
            }

            _entries[path] = new Entry { Texture = texture, WriteTime = writeTime };
            return texture;
        }

        public void Dispose()
        {
            foreach (var entry in _entries.Values)
            {
                if (entry.Texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(entry.Texture);
                }
            }

            _entries.Clear();
        }

        private void Release(string path)
        {
            if (_entries.TryGetValue(path, out var entry) && entry.Texture != null)
            {
                UnityEngine.Object.DestroyImmediate(entry.Texture);
            }

            _entries.Remove(path);
        }
    }
}
