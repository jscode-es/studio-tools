#if UNITY_EDITOR || DEBUG
using System.Globalization;
using System.Text;
using Studio.Runtime.Diagnostics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;

namespace Studio.Runtime.LightingRendering.DebugCommands
{
    /// <summary>
    /// Lighting commands for the Debug Console (only present when the Studio Debug Console package is installed, and
    /// only in the Editor and development builds): list or switch presets, and read a few render numbers.
    /// </summary>
    internal static class LightingCommands
    {
        private static ProfilerRecorder s_drawCalls;
        private static ProfilerRecorder s_setPassCalls;
        private static ProfilerRecorder s_triangles;
        private static bool s_recording;

        [Preserve]
        [StudioCommand("lighting", Description = "Lists the lighting presets of the scene and the current one: lighting.")]
        private static string Lighting()
        {
            var controller = Object.FindAnyObjectByType<LightingPresetController>();
            if (controller == null)
            {
                return "There is no Lighting Preset Controller in the scene.";
            }

            var builder = new StringBuilder();
            builder.Append("Current: ").Append(controller.Current == null ? "(none)" : controller.Current.name);
            if (controller.IsBlending)
            {
                builder.Append(" (blending)");
            }

            builder.Append('\n');
            for (var i = 0; i < controller.Presets.Count; i++)
            {
                if (controller.Presets[i] != null)
                {
                    builder.Append("  ").Append(controller.Presets[i].name).Append('\n');
                }
            }

            return builder.ToString().TrimEnd();
        }

        [Preserve]
        [StudioCommand("lighting-set", Description = "Blends to a preset: lighting-set <preset> [seconds]. Without seconds it uses the controller's default; 0 is instant.")]
        private static string LightingSet(string preset, float seconds = -1f)
        {
            var controller = Object.FindAnyObjectByType<LightingPresetController>();
            if (controller == null)
            {
                return "There is no Lighting Preset Controller in the scene.";
            }

            return controller.BlendTo(preset, seconds)
                ? "Switching to '" + preset + "'."
                : "There is no preset '" + preset + "'. Use 'lighting' to list them.";
        }

        [Preserve]
        [StudioCommand("render-stats", Description = "Shows lights, renderers and, from the second call, draw calls and triangles: render-stats.")]
        private static string RenderStats()
        {
            var builder = new StringBuilder();
            var pipeline = GraphicsSettings.currentRenderPipeline;
            builder.Append("Pipeline: ").Append(pipeline == null ? "Built-in" : pipeline.name).Append('\n');
            builder.Append("Quality: ").Append(QualitySettings.names[QualitySettings.GetQualityLevel()])
                .Append(", shadow distance ").Append(QualitySettings.shadowDistance.ToString("0", CultureInfo.InvariantCulture)).Append('\n');

            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            var shadowed = 0;
            for (var i = 0; i < lights.Length; i++)
            {
                if (lights[i].enabled && lights[i].shadows != LightShadows.None)
                {
                    shadowed++;
                }
            }

            builder.Append("Lights: ").Append(lights.Length).Append(" active, ").Append(shadowed).Append(" with shadows\n");
            builder.Append("Renderers: ").Append(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Length).Append(" active\n");
            builder.Append("Last frame: ").Append((Time.unscaledDeltaTime * 1000f).ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms\n");

            if (!s_recording)
            {
                StartRecording();
                builder.Append("Draw calls and triangles: sampling started, run the command again.");
            }
            else
            {
                builder.Append("Draw calls: ").Append(Read(s_drawCalls))
                    .Append(", SetPass calls: ").Append(Read(s_setPassCalls))
                    .Append(", triangles: ").Append(Read(s_triangles));
            }

            return builder.ToString();
        }

        private static void StartRecording()
        {
            s_drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            s_setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            s_triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            s_recording = true;
            Application.quitting += StopRecording;
        }

        private static void StopRecording()
        {
            Application.quitting -= StopRecording;
            s_drawCalls.Dispose();
            s_setPassCalls.Dispose();
            s_triangles.Dispose();
            s_recording = false;
        }

        private static string Read(ProfilerRecorder recorder)
        {
            return recorder.Valid ? recorder.LastValue.ToString(CultureInfo.InvariantCulture) : "n/a";
        }
    }
}
#endif
