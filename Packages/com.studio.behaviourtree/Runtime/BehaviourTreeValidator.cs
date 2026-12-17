using System;
using System.Collections.Generic;

namespace Studio.Runtime.AI.BehaviourTree
{
    public enum BtIssueSeverity
    {
        Warning,
        Error,
    }

    public readonly struct BtIssue
    {
        public BtIssue(BtIssueSeverity severity, string nodeId, string message)
        {
            Severity = severity;
            NodeId = nodeId;
            Message = message;
        }

        public BtIssueSeverity Severity { get; }

        /// <summary>The node the issue belongs to, or null when it concerns the whole tree.</summary>
        public string NodeId { get; }

        public string Message { get; }
    }

    /// <summary>Finds the mistakes that make a tree misbehave before it runs. Pure logic, nothing is changed.</summary>
    public static class BehaviourTreeValidator
    {
        public static List<BtIssue> Validate(IReadOnlyList<BtNode> nodes, IReadOnlyList<BlackboardEntry> blackboard)
        {
            var issues = new List<BtIssue>();
            var byId = new Dictionary<string, BtNode>();
            var roots = new List<BtNode>();

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null)
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Error, null, "The tree has a node whose type no longer exists. Delete it."));
                    continue;
                }

                if (!byId.ContainsKey(node.Id))
                {
                    byId[node.Id] = node;
                }
                else
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Error, node.Id, $"'{node.DisplayName}' shares its id with another node."));
                }

                if (node is BtRoot)
                {
                    roots.Add(node);
                }
            }

            ValidateRoot(roots, issues);
            ValidateStructure(nodes, byId, issues);
            ValidateReachability(roots, byId, nodes, issues);
            ValidateBlackboard(nodes, blackboard, issues);
            ValidateNodeSettings(nodes, issues);
            return issues;
        }

        public static bool HasErrors(IReadOnlyList<BtIssue> issues)
        {
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity == BtIssueSeverity.Error)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateRoot(List<BtNode> roots, List<BtIssue> issues)
        {
            if (roots.Count == 0)
            {
                issues.Add(new BtIssue(BtIssueSeverity.Error, null, "The tree has no Root node."));
            }
            else if (roots.Count > 1)
            {
                issues.Add(new BtIssue(BtIssueSeverity.Error, roots[1].Id, "The tree has more than one Root node."));
            }
            else if (roots[0].ChildIds.Count == 0)
            {
                issues.Add(new BtIssue(BtIssueSeverity.Error, roots[0].Id, "The Root has no child, so the tree does nothing."));
            }
        }

        private static void ValidateStructure(IReadOnlyList<BtNode> nodes, Dictionary<string, BtNode> byId, List<BtIssue> issues)
        {
            var parentCount = new Dictionary<string, int>();
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (node.ChildIds.Count > node.MaxChildren)
                {
                    var message = node.MaxChildren == 0
                        ? $"'{node.DisplayName}' cannot have children."
                        : $"'{node.DisplayName}' accepts only {node.MaxChildren} child.";
                    issues.Add(new BtIssue(BtIssueSeverity.Error, node.Id, message));
                }

                for (var c = 0; c < node.ChildIds.Count; c++)
                {
                    var childId = node.ChildIds[c];
                    if (!byId.TryGetValue(childId, out var child))
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Error, node.Id, $"'{node.DisplayName}' points to a node that no longer exists."));
                        continue;
                    }

                    parentCount.TryGetValue(childId, out var count);
                    parentCount[childId] = count + 1;

                    if (!child.AcceptsParent)
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Error, child.Id, $"'{child.DisplayName}' cannot have a parent."));
                    }
                }

                if (node.MaxChildren == 1 && !(node is BtRoot) && node.ChildIds.Count == 0)
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Warning, node.Id, $"'{node.DisplayName}' has no child to act on."));
                }
                else if (node.MaxChildren > 1 && node.ChildIds.Count == 0)
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Warning, node.Id, $"'{node.DisplayName}' has no children."));
                }
            }

            foreach (var pair in parentCount)
            {
                if (pair.Value > 1)
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Error, pair.Key, $"'{byId[pair.Key].DisplayName}' has more than one parent."));
                }
            }
        }

        private static void ValidateReachability(List<BtNode> roots, Dictionary<string, BtNode> byId, IReadOnlyList<BtNode> nodes, List<BtIssue> issues)
        {
            if (roots.Count == 0)
            {
                return;
            }

            var reached = new HashSet<string>();
            var onPath = new HashSet<string>();
            var loopFound = false;
            Visit(roots[0].Id, byId, reached, onPath, ref loopFound);
            if (loopFound)
            {
                issues.Add(new BtIssue(BtIssueSeverity.Error, null, "The tree has a loop: a node leads back to one of its ancestors."));
            }

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node != null && !reached.Contains(node.Id) && !(node is BtRoot))
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Warning, node.Id, $"'{node.DisplayName}' is not connected to the Root, so it never runs."));
                }
            }
        }

        private static void Visit(string id, Dictionary<string, BtNode> byId, HashSet<string> reached, HashSet<string> onPath, ref bool loopFound)
        {
            if (!byId.TryGetValue(id, out var node))
            {
                return;
            }

            if (onPath.Contains(id))
            {
                loopFound = true;
                return;
            }

            if (!reached.Add(id))
            {
                return;
            }

            onPath.Add(id);
            for (var i = 0; i < node.ChildIds.Count; i++)
            {
                Visit(node.ChildIds[i], byId, reached, onPath, ref loopFound);
            }

            onPath.Remove(id);
        }

        private static void ValidateBlackboard(IReadOnlyList<BtNode> nodes, IReadOnlyList<BlackboardEntry> blackboard, List<BtIssue> issues)
        {
            var declared = new HashSet<string>();
            if (blackboard != null)
            {
                for (var i = 0; i < blackboard.Count; i++)
                {
                    var entry = blackboard[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Name))
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Error, null, "A blackboard entry has no name."));
                    }
                    else if (!declared.Add(entry.Name))
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Error, null, $"The blackboard declares '{entry.Name}' twice."));
                    }
                }
            }

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                foreach (var key in node.BlackboardKeys)
                {
                    if (string.IsNullOrWhiteSpace(key))
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Error, node.Id, $"'{node.DisplayName}' needs a blackboard key."));
                    }
                    else if (!declared.Contains(key))
                    {
                        issues.Add(new BtIssue(BtIssueSeverity.Warning, node.Id, $"'{node.DisplayName}' uses '{key}', which is not declared in the blackboard. It must be set by another node or by code."));
                    }
                }
            }
        }

        private static void ValidateNodeSettings(IReadOnlyList<BtNode> nodes, List<BtIssue> issues)
        {
            var problems = new List<string>();
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                problems.Clear();
                node.Validate(problems);
                for (var p = 0; p < problems.Count; p++)
                {
                    issues.Add(new BtIssue(BtIssueSeverity.Warning, node.Id, $"'{node.DisplayName}': {problems[p]}"));
                }
            }
        }
    }
}
