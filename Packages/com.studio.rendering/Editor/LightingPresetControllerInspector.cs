using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.LightingRendering;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>The checks of the Lighting Preset Controller Inspector, as plain values so they can be tested.</summary>
    public static class LightingPresetControllerChecks
    {
        public static void Evaluate(StudioInspectorReport report, int presetCount, bool hasStartPreset, bool startPresetListed, bool applyOnStart)
        {
            report
                .When(presetCount == 0, StudioMessageSeverity.Warning, "The Presets list is empty, so there is nothing to switch between. Add the presets of this scene.")
                .When(hasStartPreset && !startPresetListed, StudioMessageSeverity.Warning, "The Start Preset is not in the Presets list. Add it, so the other modules and the Debug Console can find it.")
                .When(applyOnStart && !hasStartPreset, StudioMessageSeverity.Info, "Apply On Start is on but there is no Start Preset, so the scene keeps its own lighting until a preset is applied from code.");
        }
    }

    [CustomEditor(typeof(LightingPresetController))]
    internal sealed class LightingPresetControllerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var presets = serializedObject.FindProperty("_presets");
                var start = serializedObject.FindProperty("_startPreset");
                var applyOnStart = serializedObject.FindProperty("_applyOnStart");

                var count = 0;
                var listed = false;
                var startObject = start != null ? start.objectReferenceValue : null;
                if (presets != null)
                {
                    for (var i = 0; i < presets.arraySize; i++)
                    {
                        var item = presets.GetArrayElementAtIndex(i).objectReferenceValue;
                        if (item == null)
                        {
                            continue;
                        }

                        count++;
                        listed |= startObject != null && item == startObject;
                    }
                }

                LightingPresetControllerChecks.Evaluate(report, count, startObject != null, listed, applyOnStart != null && applyOnStart.boolValue);
            });
        }
    }
}
