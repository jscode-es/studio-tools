using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// The structure rules of a tree, as pure functions over a list of nodes: who can be connected to whom, removing a
    /// node, ordering the children and laying the tree out. The asset and the editor both use them.
    /// </summary>
    public static class BtGraph
    {
        public static Dictionary<string, BtNode> Index(IReadOnlyList<BtNode> nodes)
        {
            var byId = new Dictionary<string, BtNode>();
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && !string.IsNullOrEmpty(nodes[i].Id))
                {
                    byId[nodes[i].Id] = nodes[i];
                }
            }

            return byId;
        }

        public static BtNode Find(IReadOnlyList<BtNode> nodes, string id)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && nodes[i].Id == id)
                {
                    return nodes[i];
                }
            }

            return null;
        }

        /// <summary>The node that lists this id among its children, or null.</summary>
        public static BtNode FindParent(IReadOnlyList<BtNode> nodes, string childId)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && ContainsId(nodes[i].ChildIds, childId))
                {
                    return nodes[i];
                }
            }

            return null;
        }

        /// <summary>True when connecting would close a loop: the parent is the child itself or lives below it.</summary>
        public static bool WouldCreateCycle(IReadOnlyList<BtNode> nodes, string parentId, string childId)
        {
            if (parentId == childId)
            {
                return true;
            }

            var byId = Index(nodes);
            var visited = new HashSet<string>();
            var pending = new Stack<string>();
            pending.Push(childId);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!visited.Add(current) || !byId.TryGetValue(current, out var node))
                {
                    continue;
                }

                for (var i = 0; i < node.ChildIds.Count; i++)
                {
                    if (node.ChildIds[i] == parentId)
                    {
                        return true;
                    }

                    pending.Push(node.ChildIds[i]);
                }
            }

            return false;
        }

        /// <summary>
        /// Makes the node a child of the parent. A node that already had a parent is moved. Refuses loops, nodes that
        /// take no parent and parents that are full, and says why.
        /// </summary>
        public static bool TryConnect(IReadOnlyList<BtNode> nodes, string parentId, string childId, out string error)
        {
            var parent = Find(nodes, parentId);
            var child = Find(nodes, childId);
            if (parent == null || child == null)
            {
                error = "One of the nodes no longer exists.";
                return false;
            }

            if (!child.AcceptsParent)
            {
                error = $"'{child.DisplayName}' cannot have a parent.";
                return false;
            }

            if (parent.MaxChildren <= 0)
            {
                error = $"'{parent.DisplayName}' cannot have children.";
                return false;
            }

            if (ContainsId(parent.ChildIds, childId))
            {
                error = "These nodes are already connected.";
                return false;
            }

            if (WouldCreateCycle(nodes, parentId, childId))
            {
                error = "That connection would create a loop.";
                return false;
            }

            var previousParent = FindParent(nodes, childId);
            var replacesOwnSlot = previousParent == parent;
            if (!replacesOwnSlot && parent.ChildIds.Count >= parent.MaxChildren)
            {
                error = $"'{parent.DisplayName}' accepts only {parent.MaxChildren} child{(parent.MaxChildren == 1 ? string.Empty : "ren")}.";
                return false;
            }

            if (previousParent != null)
            {
                previousParent.RemoveChildId(childId);
            }

            parent.AddChildId(childId);
            error = null;
            return true;
        }

        public static bool Disconnect(IReadOnlyList<BtNode> nodes, string childId)
        {
            var parent = FindParent(nodes, childId);
            return parent != null && parent.RemoveChildId(childId);
        }

        /// <summary>Removes a node and every connection to it. Its children stay in the tree, unconnected.</summary>
        public static bool RemoveNode(IList<BtNode> nodes, string id)
        {
            var removed = false;
            for (var i = nodes.Count - 1; i >= 0; i--)
            {
                if (nodes[i] != null && nodes[i].Id == id)
                {
                    nodes.RemoveAt(i);
                    removed = true;
                }
            }

            if (!removed)
            {
                return false;
            }

            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].RemoveChildId(id);
                }
            }

            return true;
        }

        /// <summary>Orders each node's children from left to right by their position on the canvas.</summary>
        public static void SortChildrenByPosition(IReadOnlyList<BtNode> nodes)
        {
            var byId = Index(nodes);
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null || node.ChildIds.Count < 2)
                {
                    continue;
                }

                var ordered = new List<string>(node.ChildIds);
                var original = new List<string>(ordered);
                ordered.Sort((a, b) =>
                {
                    var xa = byId.TryGetValue(a, out var na) ? na.Position.x : 0f;
                    var xb = byId.TryGetValue(b, out var nb) ? nb.Position.x : 0f;
                    var byX = xa.CompareTo(xb);
                    return byX != 0 ? byX : original.IndexOf(a).CompareTo(original.IndexOf(b));
                });
                node.SetChildOrder(ordered);
            }
        }

        /// <summary>
        /// Lays the tree out top to bottom with the parents centred over their children. Nodes that are not connected
        /// to the root go in a row to the right.
        /// </summary>
        public static void AutoLayout(IReadOnlyList<BtNode> nodes, string rootId, float horizontalSpacing = 220f, float verticalSpacing = 130f)
        {
            var byId = Index(nodes);
            var placed = new HashSet<string>();
            var nextSlot = 0f;

            if (!string.IsNullOrEmpty(rootId) && byId.ContainsKey(rootId))
            {
                LayoutSubtree(byId, rootId, 0, horizontalSpacing, verticalSpacing, placed, ref nextSlot);
            }

            var orphanSlot = nextSlot;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null || placed.Contains(node.Id))
                {
                    continue;
                }

                if (FindParent(nodes, node.Id) != null)
                {
                    continue;
                }

                LayoutSubtree(byId, node.Id, 0, horizontalSpacing, verticalSpacing, placed, ref orphanSlot);
            }
        }

        private static float LayoutSubtree(
            Dictionary<string, BtNode> byId,
            string id,
            int depth,
            float horizontalSpacing,
            float verticalSpacing,
            HashSet<string> placed,
            ref float nextSlot)
        {
            var node = byId[id];
            placed.Add(id);

            var childXs = new List<float>();
            for (var i = 0; i < node.ChildIds.Count; i++)
            {
                var childId = node.ChildIds[i];
                if (byId.ContainsKey(childId) && !placed.Contains(childId))
                {
                    childXs.Add(LayoutSubtree(byId, childId, depth + 1, horizontalSpacing, verticalSpacing, placed, ref nextSlot));
                }
            }

            float x;
            if (childXs.Count == 0)
            {
                x = nextSlot * horizontalSpacing;
                nextSlot += 1f;
            }
            else
            {
                x = (childXs[0] + childXs[childXs.Count - 1]) * 0.5f;
            }

            node.Position = new Vector2(x, depth * verticalSpacing);
            return x;
        }

        private static bool ContainsId(IReadOnlyList<string> ids, string id)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
