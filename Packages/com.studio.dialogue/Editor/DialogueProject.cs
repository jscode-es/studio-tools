using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>Finds and creates the dialogue and quest assets of the project.</summary>
    internal static class DialogueProject
    {
        public const string Root = "Assets/_Project/Dialogue";
        public const string DialoguesFolder = Root + "/Dialogues";
        public const string QuestsFolder = Root + "/Quests";
        public const string ResourcesFolder = "Assets/_Project/Resources";
        public const string DatabasePath = ResourcesFolder + "/" + DialogueDatabase.ResourceName + ".asset";

        public static List<DialogueGraph> FindGraphs()
        {
            var result = new List<DialogueGraph>();
            var guids = AssetDatabase.FindAssets("t:DialogueGraph");
            for (var i = 0; i < guids.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<DialogueGraph>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null)
                {
                    result.Add(asset);
                }
            }

            return result;
        }

        public static List<QuestDefinition> FindQuests()
        {
            var result = new List<QuestDefinition>();
            var guids = AssetDatabase.FindAssets("t:QuestDefinition");
            for (var i = 0; i < guids.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<QuestDefinition>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null)
                {
                    result.Add(asset);
                }
            }

            return result;
        }

        /// <summary>The database in the Resources folder, or any other the project has. Null when there is none.</summary>
        public static DialogueDatabase FindDatabase()
        {
            var inResources = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(DatabasePath);
            if (inResources != null)
            {
                return inResources;
            }

            var guids = AssetDatabase.FindAssets("t:DialogueDatabase");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<DialogueDatabase>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        /// <summary>The database, created in a Resources folder with everything the project has when there is none.</summary>
        public static DialogueDatabase EnsureDatabase()
        {
            var database = FindDatabase();
            if (database != null)
            {
                return database;
            }

            EnsureFolder(ResourcesFolder);
            database = ScriptableObject.CreateInstance<DialogueDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
            AddAll(database);
            AssetDatabase.SaveAssets();
            return database;
        }

        /// <summary>Adds every dialogue and quest of the project that the database does not have yet. Returns how many were added.</summary>
        public static int AddAll(DialogueDatabase database)
        {
            if (database == null)
            {
                return 0;
            }

            Undo.RecordObject(database, "Update Dialogue Database");
            var added = 0;
            var graphs = FindGraphs();
            for (var i = 0; i < graphs.Count; i++)
            {
                if (database.Add(graphs[i]))
                {
                    added++;
                }
            }

            var quests = FindQuests();
            for (var i = 0; i < quests.Count; i++)
            {
                if (database.Add(quests[i]))
                {
                    added++;
                }
            }

            database.RemoveMissing();
            EditorUtility.SetDirty(database);
            return added;
        }

        public static DialogueGraph CreateGraph(string title)
        {
            EnsureFolder(DialoguesFolder);
            var used = new HashSet<string>();
            foreach (var existing in FindGraphs())
            {
                used.Add(existing.Id);
            }

            var graph = ScriptableObject.CreateInstance<DialogueGraph>();
            graph.SetIdentity(Unique(IdFromTitle(title, "dialogue"), used), title);
            var first = graph.AddNode(DialogueNodeType.Line);
            first.Configure(string.Empty, "Hello.", string.Empty);

            var path = AssetDatabase.GenerateUniqueAssetPath(DialoguesFolder + "/" + FileName(title, "Dialogue") + ".asset");
            AssetDatabase.CreateAsset(graph, path);
            Register(graph);
            return graph;
        }

        public static QuestDefinition CreateQuest(string title)
        {
            EnsureFolder(QuestsFolder);
            var used = new HashSet<string>();
            foreach (var existing in FindQuests())
            {
                used.Add(existing.Id);
            }

            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Configure(
                Unique(IdFromTitle(title, "quest"), used),
                title,
                string.Empty,
                true,
                new[] { new QuestObjective("objective-1", "Do the thing", QuestObjectiveKind.Manual, string.Empty, 1) });

            var path = AssetDatabase.GenerateUniqueAssetPath(QuestsFolder + "/" + FileName(title, "Quest") + ".asset");
            AssetDatabase.CreateAsset(quest, path);
            Register(quest);
            return quest;
        }

        /// <summary>The ids of the items in the project, or null when there is no Inventory module or no item database.</summary>
        public static ISet<string> KnownItemIds()
        {
            var databaseType = OptionalTypes.Find(OptionalTypes.ItemDatabase);
            if (databaseType == null)
            {
                return null;
            }

            var itemsProperty = databaseType.GetProperty("Items");
            if (itemsProperty == null)
            {
                return null;
            }

            var guids = AssetDatabase.FindAssets("t:ItemDatabase");
            if (guids.Length == 0)
            {
                return null;
            }

            var ids = new HashSet<string>();
            for (var i = 0; i < guids.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[i]), databaseType);
                if (asset == null || !(itemsProperty.GetValue(asset) is IEnumerable items))
                {
                    continue;
                }

                foreach (var item in items)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var idProperty = item.GetType().GetProperty("Id");
                    if (idProperty != null && idProperty.GetValue(item) is string id && id.Length > 0)
                    {
                        ids.Add(id);
                    }
                }
            }

            return ids;
        }

        public static DialogueReport Validate()
        {
            return DialogueValidator.Analyze(FindGraphs(), FindQuests(), KnownItemIds());
        }

        public static string IdFromTitle(string title, string fallback)
        {
            var normalised = DialogueIdRules.Normalise(title);
            var builder = new StringBuilder();
            for (var i = 0; i < normalised.Length; i++)
            {
                var c = normalised[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.')
                {
                    builder.Append(c);
                }
            }

            var id = builder.ToString().TrimStart('-', '_', '.');
            if (id.Length > DialogueIdRules.MaxLength)
            {
                id = id.Substring(0, DialogueIdRules.MaxLength);
            }

            return DialogueIdRules.IsValid(id) ? id : fallback;
        }

        public static string Unique(string id, ISet<string> used)
        {
            if (!used.Contains(id))
            {
                return id;
            }

            for (var i = 2; i < 10000; i++)
            {
                var candidate = id + "-" + i;
                if (!used.Contains(candidate))
                {
                    return candidate;
                }
            }

            return id + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
        }

        private static string FileName(string title, string fallback)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return fallback;
            }

            var builder = new StringBuilder();
            var invalid = System.IO.Path.GetInvalidFileNameChars();
            for (var i = 0; i < title.Length; i++)
            {
                if (Array.IndexOf(invalid, title[i]) < 0)
                {
                    builder.Append(title[i]);
                }
            }

            var name = builder.ToString().Trim();
            return name.Length == 0 ? fallback : name;
        }

        private static void Register(UnityEngine.Object asset)
        {
            var database = FindDatabase();
            if (database != null)
            {
                Undo.RecordObject(database, "Add to Dialogue Database");
                if (asset is DialogueGraph graph)
                {
                    database.Add(graph);
                }
                else if (asset is QuestDefinition quest)
                {
                    database.Add(quest);
                }

                EditorUtility.SetDirty(database);
            }

            AssetDatabase.SaveAssets();
        }

        public static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
