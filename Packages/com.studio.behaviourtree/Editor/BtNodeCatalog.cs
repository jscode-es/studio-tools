using System;
using System.Collections.Generic;
using Studio.Runtime.AI.BehaviourTree;
using UnityEditor;

namespace Studio.Editor.Modules.BehaviourTree
{
    public enum BtNodeKind
    {
        Root,
        Composite,
        Decorator,
        Leaf,
    }

    public sealed class BtNodeTypeInfo
    {
        public BtNodeTypeInfo(Type type, string name, string category, string description)
        {
            Type = type;
            Name = name;
            Category = category;
            Description = description;
        }

        public Type Type { get; }

        public string Name { get; }

        public string Category { get; }

        public string Description { get; }

        /// <summary>The path used in menus: "Category/Name".</summary>
        public string MenuPath => Category + "/" + Name;
    }

    /// <summary>Finds every node type of the project, so a game's own actions appear in the menu without registering them.</summary>
    public static class BtNodeCatalog
    {
        private static readonly string[] s_categoryOrder = { "Composite", "Decorator", "Condition", "Action" };

        private static List<BtNodeTypeInfo> s_cache;

        public static IReadOnlyList<BtNodeTypeInfo> All
        {
            get
            {
                if (s_cache == null)
                {
                    s_cache = Build();
                }

                return s_cache;
            }
        }

        public static BtNodeKind KindOf(BtNode node)
        {
            if (node is BtRoot)
            {
                return BtNodeKind.Root;
            }

            if (node.MaxChildren > 1)
            {
                return BtNodeKind.Composite;
            }

            return node.MaxChildren == 1 ? BtNodeKind.Decorator : BtNodeKind.Leaf;
        }

        private static List<BtNodeTypeInfo> Build()
        {
            var result = new List<BtNodeTypeInfo>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<BtNode>())
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition || type == typeof(BtRoot) || type.GetConstructor(Type.EmptyTypes) == null)
                {
                    continue;
                }

                result.Add(new BtNodeTypeInfo(type, BtNodeInfo.NameOf(type), BtNodeInfo.CategoryOf(type), BtNodeInfo.DescriptionOf(type)));
            }

            result.Sort(Compare);
            return result;
        }

        private static int Compare(BtNodeTypeInfo a, BtNodeTypeInfo b)
        {
            var byCategory = CategoryRank(a.Category).CompareTo(CategoryRank(b.Category));
            if (byCategory != 0)
            {
                return byCategory;
            }

            byCategory = string.CompareOrdinal(a.Category, b.Category);
            return byCategory != 0 ? byCategory : string.CompareOrdinal(a.Name, b.Name);
        }

        private static int CategoryRank(string category)
        {
            var index = Array.IndexOf(s_categoryOrder, category);
            return index >= 0 ? index : s_categoryOrder.Length;
        }
    }
}
