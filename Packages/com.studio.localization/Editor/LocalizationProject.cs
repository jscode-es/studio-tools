using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>A string table of the project: the Unity asset and its texts as plain data.</summary>
    public sealed class TableSnapshot
    {
        internal TableSnapshot(StringTableCollection collection, TranslationSet set, Dictionary<string, long> ids)
        {
            Collection = collection;
            Set = set;
            Ids = ids;
        }

        public StringTableCollection Collection { get; }

        public TranslationSet Set { get; }

        /// <summary>The id of each key, which is what scenes and prefabs store.</summary>
        public IReadOnlyDictionary<string, long> Ids { get; }

        public string Name => Set.TableName;

        public long GetId(string key) => Ids.TryGetValue(key, out var id) ? id : 0L;
    }

    /// <summary>Reads and writes the project's string tables with the Unity Localization editor API.</summary>
    public static class LocalizationProject
    {
        /// <summary>True when the project has at least one string table.</summary>
        public static bool HasTables()
        {
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                if (collection != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Reads every string table of the project.</summary>
        public static List<TableSnapshot> Load()
        {
            var result = new List<TableSnapshot>();
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                if (collection == null)
                {
                    continue;
                }

                var set = new TranslationSet(collection.TableCollectionName);
                var ids = new Dictionary<string, long>(StringComparer.Ordinal);
                var entries = collection.SharedData.Entries;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (!string.IsNullOrEmpty(entries[i].Key))
                    {
                        set.AddKey(entries[i].Key);
                        ids[entries[i].Key] = entries[i].Id;
                    }
                }

                foreach (var table in collection.StringTables)
                {
                    if (table == null)
                    {
                        continue;
                    }

                    var code = table.LocaleIdentifier.Code;
                    set.AddLanguage(code);
                    foreach (var pair in ids)
                    {
                        var entry = table.GetEntry(pair.Value);
                        if (entry != null)
                        {
                            set.Set(code, pair.Key, entry.Value ?? string.Empty);
                        }
                    }
                }

                result.Add(new TableSnapshot(collection, set, ids));
            }

            return result;
        }

        /// <summary>
        /// Writes the changes of an import into the table, as one undoable step, and saves the assets. Returns how
        /// many texts were written.
        /// </summary>
        public static int Apply(TableSnapshot table, CsvImportPlan plan)
        {
            var collection = table.Collection;
            var objects = new List<UnityEngine.Object> { collection.SharedData };
            foreach (var stringTable in collection.StringTables)
            {
                if (stringTable != null)
                {
                    objects.Add(stringTable);
                }
            }

            Undo.RecordObjects(objects.ToArray(), "Import translations");

            var written = 0;
            for (var i = 0; i < plan.Changes.Count; i++)
            {
                var change = plan.Changes[i];
                var stringTable = FindTable(collection, change.Language);
                if (stringTable == null)
                {
                    continue;
                }

                var id = collection.SharedData.GetId(change.Key, true);
                var entry = stringTable.GetEntry(id);
                if (entry != null)
                {
                    entry.Value = change.NewText;
                }
                else
                {
                    stringTable.AddEntry(id, change.NewText);
                }

                written++;
            }

            for (var i = 0; i < objects.Count; i++)
            {
                EditorUtility.SetDirty(objects[i]);
            }

            AssetDatabase.SaveAssets();
            return written;
        }

        private static StringTable FindTable(StringTableCollection collection, string code)
        {
            foreach (var stringTable in collection.StringTables)
            {
                if (stringTable != null && string.Equals(stringTable.LocaleIdentifier.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return stringTable;
                }
            }

            return null;
        }
    }
}
