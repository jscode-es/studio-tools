#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.Streaming.DebugCommands
{
    /// <summary>
    /// Debug Console commands to see and pause world streaming (only present when the Studio Debug Console package is
    /// installed, and only in the Editor and development builds).
    /// </summary>
    internal static class StreamingCommands
    {
        [Preserve]
        [StudioCommand("cells", Description = "Lists the streamed cells and their state: cells.")]
        private static string ShowCells()
        {
            var streamer = WorldStreamer.Active;
            if (streamer == null)
            {
                return "There is no active World Streamer in the loaded scenes.";
            }

            var cells = new List<WorldStreamer.CellInfo>();
            streamer.GetCells(cells);
            cells.Sort((a, b) =>
            {
                var byX = a.Key.Cell.X.CompareTo(b.Key.Cell.X);
                if (byX != 0)
                {
                    return byX;
                }

                var byZ = a.Key.Cell.Z.CompareTo(b.Key.Cell.Z);
                return byZ != 0 ? byZ : a.Key.Layer.CompareTo(b.Key.Layer);
            });

            var builder = new StringBuilder();
            builder.Append(streamer.Streaming ? "Streaming: on" : "Streaming: paused")
                .Append("  |  loaded ").Append(streamer.LoadedCount.ToString(CultureInfo.InvariantCulture))
                .Append(", loading ").Append(streamer.LoadingCount.ToString(CultureInfo.InvariantCulture))
                .Append("  |  origin offset ").Append(streamer.OriginOffset.ToString("F0", CultureInfo.InvariantCulture))
                .Append('\n');

            if (cells.Count == 0)
            {
                builder.Append("No cell is loaded or loading.");
                return builder.ToString();
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var info = cells[i];
                var layerName = streamer.World != null && info.Key.Layer >= 0 && info.Key.Layer < streamer.World.Layers.Count
                    ? streamer.World.Layers[info.Key.Layer].Name
                    : info.Key.Layer.ToString(CultureInfo.InvariantCulture);
                builder.Append("  ").Append(info.Key.Cell).Append(" / ").Append(layerName)
                    .Append("  ").Append(info.State).Append("  ").Append(info.ScenePath).Append('\n');
            }

            return builder.ToString().TrimEnd('\n');
        }

        [Preserve]
        [StudioCommand("stream", Description = "Pauses or resumes world streaming: stream [on|off]. Without an argument it shows the state.")]
        private static string Stream(string option = "")
        {
            var streamer = WorldStreamer.Active;
            if (streamer == null)
            {
                return "There is no active World Streamer in the loaded scenes.";
            }

            switch (option.Trim().ToLowerInvariant())
            {
                case "":
                    break;
                case "on":
                    streamer.Streaming = true;
                    break;
                case "off":
                    streamer.Streaming = false;
                    break;
                default:
                    return "Use 'stream on', 'stream off' or 'stream' alone.";
            }

            return streamer.Streaming ? "Streaming is on." : "Streaming is paused: loaded cells stay as they are.";
        }
    }
}
#endif
