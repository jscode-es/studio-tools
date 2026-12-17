using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// The rules of the streaming validator, as pure functions over a <see cref="StreamingSnapshot"/>: structure of the
    /// world first, then the files in the project, then (for the cells that are open) what the scenes contain.
    /// </summary>
    public static class StreamingValidator
    {
        public static StreamingReport Analyze(StreamingSnapshot snapshot, StreamingRules rules)
        {
            var findings = new List<StreamingFinding>();
            CheckWorld(snapshot, findings);
            CheckCells(snapshot, rules, findings);
            CheckContents(snapshot, rules, findings);

            findings.Sort((a, b) =>
            {
                var bySeverity = a.Severity.CompareTo(b.Severity);
                if (bySeverity != 0)
                {
                    return bySeverity;
                }

                var byRule = a.Rule.CompareTo(b.Rule);
                return byRule != 0 ? byRule : string.CompareOrdinal(a.Message, b.Message);
            });
            return new StreamingReport(findings, snapshot.Cells.Count, snapshot.Layers.Count);
        }

        private static void CheckWorld(StreamingSnapshot snapshot, List<StreamingFinding> findings)
        {
            if (snapshot.CellSize <= 0f)
            {
                findings.Add(Error(StreamingRule.CellSizeInvalid, "The cell size must be above zero.", string.Empty));
            }

            if (snapshot.MaxConcurrentLoads < 1)
            {
                findings.Add(Error(StreamingRule.MaxConcurrentInvalid, "Max concurrent loads must be at least 1, or nothing would ever load.", string.Empty));
            }

            if (snapshot.Layers.Count == 0)
            {
                findings.Add(Error(StreamingRule.NoLayers, "The world has no layers. Add at least one, for example 'Base'.", string.Empty));
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < snapshot.Layers.Count; i++)
            {
                var layer = snapshot.Layers[i];
                if (!names.Add(layer.Name))
                {
                    findings.Add(Warning(StreamingRule.LayerNameDuplicate, "Two layers are called '" + layer.Name + "'. Layer tags use the name, so only the first one is found.", string.Empty));
                }

                if (layer.LoadRadius <= 0f || layer.UnloadRadius < layer.LoadRadius)
                {
                    findings.Add(Error(
                        StreamingRule.LayerRadiusInvalid,
                        "Layer '" + layer.Name + "': the unload radius (" + Format(layer.UnloadRadius) + ") must be at least the load radius ("
                        + Format(layer.LoadRadius) + "), and both above zero.",
                        string.Empty));
                }
                else if (snapshot.CellSize > 0f && layer.LoadRadius < snapshot.CellSize * 0.5f)
                {
                    findings.Add(Warning(
                        StreamingRule.LoadRadiusSmall,
                        "Layer '" + layer.Name + "': the load radius (" + Format(layer.LoadRadius) + ") is under half a cell, so the cell you stand in may not be loaded.",
                        string.Empty));
                }
            }

            if (snapshot.Cells.Count == 0)
            {
                findings.Add(Warning(StreamingRule.NoCells, "The world has no cell scenes yet. Split a scene or add cells by hand.", string.Empty));
            }
        }

        private static void CheckCells(StreamingSnapshot snapshot, StreamingRules rules, List<StreamingFinding> findings)
        {
            var seenCells = new HashSet<string>();
            var scenesUsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < snapshot.Cells.Count; i++)
            {
                var cell = snapshot.Cells[i];
                if (cell.Layer < 0 || cell.Layer >= snapshot.Layers.Count)
                {
                    findings.Add(Error(StreamingRule.CellLayerInvalid, "Cell " + cell.Label + " uses a layer that does not exist.", cell.ScenePath));
                    continue;
                }

                var key = cell.X + "/" + cell.Z + "/" + cell.Layer;
                if (!seenCells.Add(key))
                {
                    findings.Add(Error(StreamingRule.DuplicateCell, "Cell " + cell.Label + " is listed twice.", cell.ScenePath));
                }

                if (string.IsNullOrEmpty(cell.ScenePath))
                {
                    findings.Add(Error(StreamingRule.CellSceneMissing, "Cell " + cell.Label + " has no scene assigned.", string.Empty));
                    continue;
                }

                if (scenesUsed.TryGetValue(cell.ScenePath, out var other))
                {
                    findings.Add(Error(StreamingRule.SceneUsedTwice, "'" + cell.ScenePath + "' is used by cell " + other + " and cell " + cell.Label + ". A scene can only be loaded once.", cell.ScenePath));
                }
                else
                {
                    scenesUsed[cell.ScenePath] = cell.Label;
                }

                if (!snapshot.Files.TryGetValue(cell.ScenePath, out var file) || !file.Exists)
                {
                    findings.Add(Error(StreamingRule.CellSceneMissing, "Cell " + cell.Label + ": the scene '" + cell.ScenePath + "' does not exist.", cell.ScenePath));
                    continue;
                }

                if (!file.InBuild)
                {
                    findings.Add(Error(StreamingRule.CellNotInBuild, "Cell " + cell.Label + ": '" + cell.ScenePath + "' is not enabled in the Build Settings, so it would fail to load in a build.", cell.ScenePath));
                }

                var megabytes = file.Bytes / (1024f * 1024f);
                if (rules.EnormousMegabytes > 0f && megabytes > rules.EnormousMegabytes)
                {
                    findings.Add(Warning(
                        StreamingRule.CellEnormous,
                        "Cell " + cell.Label + " is " + megabytes.ToString("F1", CultureInfo.InvariantCulture) + " MB on disk. Smaller cells stream with fewer hitches.",
                        cell.ScenePath));
                }
            }
        }

        private static void CheckContents(StreamingSnapshot snapshot, StreamingRules rules, List<StreamingFinding> findings)
        {
            for (var i = 0; i < snapshot.Contents.Count; i++)
            {
                var content = snapshot.Contents[i];
                var label = "(" + content.X + "," + content.Z + ") layer " + content.Layer;
                if (content.RootCount == 0)
                {
                    findings.Add(Warning(StreamingRule.CellEmpty, "Cell " + label + " is empty. Remove it from the world, or it loads for nothing.", content.ScenePath));
                }

                for (var c = 0; c < content.Crossing.Count; c++)
                {
                    var item = content.Crossing[c];
                    if (item.Overshoot <= rules.CrossingTolerance)
                    {
                        continue;
                    }

                    findings.Add(Warning(
                        StreamingRule.ObjectCrossesCells,
                        "'" + item.Name + "' in cell " + label + " sticks out by " + item.Overshoot.ToString("F1", CultureInfo.InvariantCulture)
                        + " m. It disappears with this cell even if its far end is still in view.",
                        content.ScenePath));
                }
            }
        }

        private static StreamingFinding Error(StreamingRule rule, string message, string location)
        {
            return new StreamingFinding(rule, StreamingSeverity.Error, message, location);
        }

        private static StreamingFinding Warning(StreamingRule rule, string message, string location)
        {
            return new StreamingFinding(rule, StreamingSeverity.Warning, message, location);
        }

        private static string Format(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
