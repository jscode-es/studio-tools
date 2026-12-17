using System;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// Reaches the optional integrations by name, so this module never depends on the Save System, the Interaction
    /// System or the Inventory. When a package is not installed the type is simply not found.
    /// </summary>
    internal static class OptionalTypes
    {
        public const string SaveState = "Studio.Runtime.Dialogue.QuestSaveState, Studio.Runtime.Dialogue.Save";
        public const string Saveable = "Studio.Runtime.Save.Saveable, Studio.Runtime.Save";
        public const string DialogueInteractable = "Studio.Runtime.Dialogue.DialogueInteractable, Studio.Runtime.Dialogue.Interaction";
        public const string ItemDatabase = "Studio.Runtime.Items.ItemDatabase, Studio.Runtime.Items";

        public static Type Find(string assemblyQualifiedName)
        {
            return Type.GetType(assemblyQualifiedName, false);
        }
    }
}
