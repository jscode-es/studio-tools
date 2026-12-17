using System.Collections.Generic;

namespace Studio.Editor.Modules.Streaming
{
    public enum StreamingSeverity
    {
        Error,
        Warning,
        Info
    }

    /// <summary>The checks of the streaming validator.</summary>
    public enum StreamingRule
    {
        CellSizeInvalid,
        NoLayers,
        LayerNameDuplicate,
        LayerRadiusInvalid,
        LoadRadiusSmall,
        MaxConcurrentInvalid,
        NoCells,
        CellLayerInvalid,
        DuplicateCell,
        CellSceneMissing,
        CellNotInBuild,
        SceneUsedTwice,
        CellEnormous,
        CellEmpty,
        ObjectCrossesCells,
        ReferenceAcrossCells
    }

    /// <summary>One thing the validator found: what is wrong and where.</summary>
    public sealed class StreamingFinding
    {
        public StreamingFinding(StreamingRule rule, StreamingSeverity severity, string message, string location)
        {
            Rule = rule;
            Severity = severity;
            Message = message;
            Location = location ?? string.Empty;
        }

        public StreamingRule Rule { get; }

        public StreamingSeverity Severity { get; }

        public string Message { get; }

        /// <summary>A scene path or an asset path, so the window can select it.</summary>
        public string Location { get; }
    }

    public sealed class StreamingReport
    {
        public StreamingReport(List<StreamingFinding> findings, int cells, int layers)
        {
            Findings = findings;
            Cells = cells;
            Layers = layers;
        }

        public List<StreamingFinding> Findings { get; }

        public int Cells { get; }

        public int Layers { get; }

        public int Count(StreamingSeverity severity)
        {
            var count = 0;
            for (var i = 0; i < Findings.Count; i++)
            {
                if (Findings[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        public string Summary()
        {
            return Cells + " cell scene(s), " + Layers + " layer(s): " + Count(StreamingSeverity.Error) + " error(s), "
                   + Count(StreamingSeverity.Warning) + " warning(s).";
        }
    }
}
