using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Settings
{
    /// <summary>Interface preferences of the person using the editor, shared by every Studio window.</summary>
    public sealed class StudioInterfaceSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.interface";

        public string Title => "Interface";

        public int Order => 0;

        public VisualElement CreateContent()
        {
            var content = new VisualElement();

            var density = new EnumField("Density", StudioInterfacePreferences.Density)
            {
                tooltip = "Compact reduces the spacing of every Studio window. It applies to you only, not to the project.",
            };
            density.RegisterValueChangedCallback(evt =>
            {
                StudioInterfacePreferences.Density = evt.newValue is StudioDensity chosen
                    ? chosen
                    : StudioDensity.Comfortable;
            });
            content.Add(density);

            var note = new Label("Saved in your editor preferences, not in the project.");
            note.AddToClassList("studio-subtitle");
            content.Add(note);
            return content;
        }
    }
}
