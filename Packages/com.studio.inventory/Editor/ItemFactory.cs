using System.Collections.Generic;
using Studio.Runtime.Items;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Creates items as assets and keeps the database in step.</summary>
    public static class ItemFactory
    {
        /// <summary>Makes an id from a name that is not used by any of the given ids ("iron_sword", then "iron_sword_2"...).</summary>
        public static string UniqueId(string displayName, IEnumerable<string> usedIds)
        {
            var baseId = ItemIdRules.FromName(displayName);
            if (baseId.Length == 0)
            {
                baseId = "item";
            }

            var used = new HashSet<string>(usedIds ?? new string[0], System.StringComparer.OrdinalIgnoreCase);
            var id = baseId;
            var number = 2;
            while (used.Contains(id))
            {
                id = baseId + "_" + number;
                number++;
            }

            return id;
        }

        /// <summary>Creates the item asset, gives it an id from its name and adds it to the database.</summary>
        public static ItemDefinition Create(string displayName, ItemDatabase database)
        {
            if (database == null)
            {
                return null;
            }

            var usedIds = new List<string>();
            for (var i = 0; i < database.Items.Count; i++)
            {
                if (database.Items[i] != null)
                {
                    usedIds.Add(database.Items[i].Id);
                }
            }

            var id = UniqueId(displayName, usedIds);
            InventoryAssets.EnsureFolder(InventoryAssets.ItemsFolder);

            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, displayName, 1f, 1, string.Empty);
            var path = AssetDatabase.GenerateUniqueAssetPath(InventoryAssets.ItemsFolder + "/" + id + ".asset");
            AssetDatabase.CreateAsset(item, path);

            Undo.RecordObject(database, "Add Item");
            database.Add(item);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            return item;
        }

        /// <summary>Adds the items to the database. Returns how many were not there yet.</summary>
        public static int AddToDatabase(ItemDatabase database, IEnumerable<ItemDefinition> items)
        {
            if (database == null)
            {
                return 0;
            }

            Undo.RecordObject(database, "Add Items to Database");
            var added = 0;
            foreach (var item in items)
            {
                if (database.Add(item))
                {
                    added++;
                }
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            return added;
        }

        /// <summary>Removes the entries of the database whose asset no longer exists. Returns how many were removed.</summary>
        public static int RemoveMissing(ItemDatabase database)
        {
            if (database == null)
            {
                return 0;
            }

            var serialized = new SerializedObject(database);
            var list = serialized.FindProperty("_items");
            var removed = 0;
            for (var i = list.arraySize - 1; i >= 0; i--)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    list.DeleteArrayElementAtIndex(i);
                    removed++;
                }
            }

            if (removed > 0)
            {
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }

            return removed;
        }
    }
}
