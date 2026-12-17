using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.Workspace
{
    public enum WorkspaceMatchKind
    {
        NamePrefix,
        NameContains,
        Tag,
        Layer,
        Component,
    }

    /// <summary>Colors and marks the objects of the hierarchy that match it.</summary>
    [Serializable]
    public sealed class WorkspaceRule
    {
        public bool enabled = true;
        public string label = "Rule";
        public WorkspaceMatchKind kind = WorkspaceMatchKind.NamePrefix;

        [Tooltip("The text to look for. For a component, its type name without namespace, such as Camera.")]
        public string pattern = string.Empty;

        public Color color = new Color(0.25f, 0.55f, 1f, 1f);

        [Tooltip("The name of a built-in Unity icon, such as 'Camera Icon'. Leave it empty for no icon.")]
        public string icon = string.Empty;

        public WorkspaceRule Clone()
        {
            return new WorkspaceRule { enabled = enabled, label = label, kind = kind, pattern = pattern, color = color, icon = icon };
        }
    }

    /// <summary>What a rule can look at on a GameObject. Read once per object so matching stays free of Unity calls.</summary>
    public sealed class WorkspaceObjectInfo
    {
        public WorkspaceObjectInfo(string name, string tag, string layer, IReadOnlyList<string> components)
        {
            Name = name ?? string.Empty;
            Tag = tag ?? string.Empty;
            Layer = layer ?? string.Empty;
            Components = components ?? Array.Empty<string>();
        }

        public string Name { get; }

        public string Tag { get; }

        public string Layer { get; }

        public IReadOnlyList<string> Components { get; }
    }

    public static class WorkspaceRuleMatcher
    {
        /// <summary>The first enabled rule that matches, or null.</summary>
        public static WorkspaceRule Find(IReadOnlyList<WorkspaceRule> rules, WorkspaceObjectInfo info)
        {
            if (rules == null || info == null)
            {
                return null;
            }

            for (var i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule != null && rule.enabled && Matches(rule, info))
                {
                    return rule;
                }
            }

            return null;
        }

        public static bool Matches(WorkspaceRule rule, WorkspaceObjectInfo info)
        {
            if (string.IsNullOrEmpty(rule.pattern))
            {
                return false;
            }

            switch (rule.kind)
            {
                case WorkspaceMatchKind.NamePrefix:
                    return info.Name.StartsWith(rule.pattern, StringComparison.OrdinalIgnoreCase);
                case WorkspaceMatchKind.NameContains:
                    return info.Name.IndexOf(rule.pattern, StringComparison.OrdinalIgnoreCase) >= 0;
                case WorkspaceMatchKind.Tag:
                    return string.Equals(info.Tag, rule.pattern, StringComparison.Ordinal);
                case WorkspaceMatchKind.Layer:
                    return string.Equals(info.Layer, rule.pattern, StringComparison.Ordinal);
                case WorkspaceMatchKind.Component:
                    for (var i = 0; i < info.Components.Count; i++)
                    {
                        if (string.Equals(info.Components[i], rule.pattern, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <summary>True when any enabled rule needs the component list, which is the costly part of reading an object.</summary>
        public static bool NeedsComponents(IReadOnlyList<WorkspaceRule> rules)
        {
            if (rules == null)
            {
                return false;
            }

            for (var i = 0; i < rules.Count; i++)
            {
                if (rules[i] != null && rules[i].enabled && rules[i].kind == WorkspaceMatchKind.Component)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static class WorkspaceDefaults
    {
        public static List<WorkspaceRule> Rules()
        {
            return new List<WorkspaceRule>
            {
                new WorkspaceRule { label = "Cameras", kind = WorkspaceMatchKind.Component, pattern = "Camera", color = new Color(0.25f, 0.55f, 1f, 1f), icon = "Camera Icon" },
                new WorkspaceRule { label = "Lights", kind = WorkspaceMatchKind.Component, pattern = "Light", color = new Color(1f, 0.82f, 0.2f, 1f), icon = "Light Icon" },
                new WorkspaceRule { label = "Audio", kind = WorkspaceMatchKind.Component, pattern = "AudioSource", color = new Color(0.65f, 0.4f, 1f, 1f), icon = "AudioSource Icon" },
                new WorkspaceRule { label = "UI", kind = WorkspaceMatchKind.Component, pattern = "Canvas", color = new Color(0.2f, 0.8f, 0.7f, 1f), icon = "Canvas Icon" },
            };
        }
    }
}
