using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// Per-project settings of the Dialogue and Quests tools, stored in <c>ProjectSettings/StudioDialogue.asset</c> so they
    /// are versioned with the project.
    /// </summary>
    [FilePath("ProjectSettings/StudioDialogue.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class DialogueEditorSettings : ScriptableSingleton<DialogueEditorSettings>
    {
        [Tooltip("Check the dialogues and quests before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        public bool PreflightEnabled => _preflightEnabled;

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
