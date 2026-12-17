using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>A key that nothing in the project seems to use.</summary>
    public readonly struct UnusedKey
    {
        public UnusedKey(TableSnapshot table, string key)
        {
            Table = table;
            Key = key;
        }

        public TableSnapshot Table { get; }

        public string Key { get; }
    }

    /// <summary>
    /// Reads the project's scenes, prefabs, assets and scripts a few files at a time, so the editor stays responsive,
    /// and reports the keys that nothing refers to. The string tables themselves are not read.
    /// </summary>
    public sealed class UnusedKeyScan
    {
        private const int FilesPerTick = 30;

        private readonly List<TableSnapshot> _tables;
        private readonly Action<float> _onProgress;
        private readonly Action<List<UnusedKey>> _onDone;
        private readonly List<string> _files = new List<string>();
        private readonly ReferenceIndex _index = new ReferenceIndex();
        private int _next;
        private bool _running;

        public UnusedKeyScan(List<TableSnapshot> tables, Action<float> onProgress, Action<List<UnusedKey>> onDone)
        {
            _tables = tables;
            _onProgress = onProgress;
            _onDone = onDone;
        }

        public bool IsRunning => _running;

        public void Start()
        {
            if (_running)
            {
                return;
            }

            var skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var t = 0; t < _tables.Count; t++)
            {
                var collection = _tables[t].Collection;
                skipped.Add(AssetDatabase.GetAssetPath(collection));
                skipped.Add(AssetDatabase.GetAssetPath(collection.SharedData));
                foreach (var table in collection.StringTables)
                {
                    if (table != null)
                    {
                        skipped.Add(AssetDatabase.GetAssetPath(table));
                    }
                }
            }

            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                if (path.StartsWith("Assets/", StringComparison.Ordinal) && IsReadable(path) && !skipped.Contains(path))
                {
                    _files.Add(path);
                }
            }

            _next = 0;
            _running = true;
            EditorApplication.update += Tick;
        }

        public void Cancel()
        {
            Stop();
        }

        private void Tick()
        {
            var end = Math.Min(_next + FilesPerTick, _files.Count);
            for (; _next < end; _next++)
            {
                Read(_files[_next]);
            }

            _onProgress?.Invoke(_files.Count == 0 ? 1f : (float)_next / _files.Count);
            if (_next < _files.Count)
            {
                return;
            }

            Stop();
            _onDone?.Invoke(Collect());
        }

        private void Read(string path)
        {
            try
            {
                var text = File.ReadAllText(path);
                if (path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    _index.AddCode(text);
                }
                else if (text.StartsWith("%YAML", StringComparison.Ordinal))
                {
                    _index.AddYaml(text);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private List<UnusedKey> Collect()
        {
            var unused = new List<UnusedKey>();
            for (var t = 0; t < _tables.Count; t++)
            {
                var table = _tables[t];
                for (var k = 0; k < table.Set.Keys.Count; k++)
                {
                    var key = table.Set.Keys[k];
                    if (!_index.IsReferenced(key, table.GetId(key)))
                    {
                        unused.Add(new UnusedKey(table, key));
                    }
                }
            }

            return unused;
        }

        private void Stop()
        {
            if (_running)
            {
                EditorApplication.update -= Tick;
                _running = false;
            }
        }

        private static bool IsReadable(string path)
        {
            return path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                   || path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                   || path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
                   || path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
        }
    }
}
