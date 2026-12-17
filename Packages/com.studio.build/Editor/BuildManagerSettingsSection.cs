using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Adds the Build Manager settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class BuildManagerSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.build.manager";

        public string Title => "Build Manager";

        public int Order => 200;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(BuildManagerSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_outputRoot"), "Output folder"));
            container.Add(new PropertyField(serialized.FindProperty("_nextBuildNumber"), "Next build number"));
            container.Add(new HelpBox(
                "Profiles are edited in Studio > Build and Deploy > Build Manager. Add the output folder to .gitignore.",
                HelpBoxMessageType.Info));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => BuildManagerSettings.instance.SaveSettings());
            return container;
        }
    }
}
