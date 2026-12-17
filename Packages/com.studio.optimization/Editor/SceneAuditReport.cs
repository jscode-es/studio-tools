using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>One measured value compared with its limit.</summary>
    public sealed class SceneMetric
    {
        public SceneMetric(SceneMetricId id, string label, SceneMetricUnit unit, long value, long limit, BudgetStatus status)
        {
            Id = id;
            Label = label;
            Unit = unit;
            Value = value;
            Limit = limit;
            Status = status;
        }

        public SceneMetricId Id { get; }

        public string Label { get; }

        public SceneMetricUnit Unit { get; }

        public long Value { get; }

        /// <summary>0 when the platform has no limit for this metric.</summary>
        public long Limit { get; }

        public BudgetStatus Status { get; }

        /// <summary>Value divided by limit, or 0 when there is no limit. Can exceed 1.</summary>
        public double Ratio => Limit > 0 ? (double)Value / Limit : 0d;
    }

    /// <summary>One entry of the "most expensive objects" list.</summary>
    public sealed class SceneObjectRow
    {
        public SceneObjectRow(string name, string path, Object target, int triangles, int drawCalls, long memoryBytes)
        {
            Name = name;
            Path = path;
            Target = target;
            Triangles = triangles;
            DrawCalls = drawCalls;
            MemoryBytes = memoryBytes;
        }

        public string Name { get; }

        public string Path { get; }

        public Object Target { get; }

        public int Triangles { get; }

        /// <summary>Material slots of the renderer.</summary>
        public int DrawCalls { get; }

        /// <summary>Its mesh plus its distinct textures, even when they are shared with other objects.</summary>
        public long MemoryBytes { get; }
    }

    /// <summary>A suggestion: something that is probably costing more than it should.</summary>
    public sealed class SceneFinding
    {
        public SceneFinding(string id, SceneFindingSeverity severity, string message, List<Object> targets, int count)
        {
            Id = id;
            Severity = severity;
            Message = message;
            Targets = targets;
            Count = count;
        }

        public string Id { get; }

        public SceneFindingSeverity Severity { get; }

        public string Message { get; }

        /// <summary>Objects to select when the finding is clicked. May hold nulls in tests.</summary>
        public List<Object> Targets { get; }

        public int Count { get; }
    }

    /// <summary>Result of one audit.</summary>
    public sealed class SceneAuditReport
    {
        public SceneAuditReport(
            string sceneName,
            string platformName,
            int objectCount,
            List<SceneMetric> metrics,
            List<SceneObjectRow> topObjects,
            List<SceneFinding> findings)
        {
            SceneName = sceneName;
            PlatformName = platformName;
            ObjectCount = objectCount;
            Metrics = metrics;
            TopObjects = topObjects;
            Findings = findings;

            foreach (var metric in metrics)
            {
                if (metric.Status == BudgetStatus.Over)
                {
                    OverCount++;
                }
                else if (metric.Status == BudgetStatus.Warning)
                {
                    WarningCount++;
                }
            }
        }

        public string SceneName { get; }

        public string PlatformName { get; }

        /// <summary>Renderers counted (secondary LOD levels excluded).</summary>
        public int ObjectCount { get; }

        public List<SceneMetric> Metrics { get; }

        public List<SceneObjectRow> TopObjects { get; }

        public List<SceneFinding> Findings { get; }

        /// <summary>Metrics above their limit.</summary>
        public int OverCount { get; }

        /// <summary>Metrics close to their limit but not above it.</summary>
        public int WarningCount { get; }

        public BudgetStatus OverallStatus
        {
            get
            {
                if (OverCount > 0)
                {
                    return BudgetStatus.Over;
                }

                if (WarningCount > 0)
                {
                    return BudgetStatus.Warning;
                }

                foreach (var metric in Metrics)
                {
                    if (metric.Status == BudgetStatus.Ok)
                    {
                        return BudgetStatus.Ok;
                    }
                }

                return BudgetStatus.NotSet;
            }
        }
    }
}
