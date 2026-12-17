using System;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>
    /// Reaches the optional integrations by name, so this module never depends on the Audio Manager or the Save
    /// System. When a package is not installed the type is simply not found.
    /// </summary>
    internal static class OptionalTypes
    {
        public const string SoundComponent = "Studio.Runtime.Interaction.InteractableSound, Studio.Runtime.Interaction.Sound";
        public const string SaveStateComponent = "Studio.Runtime.Interaction.InteractableSaveState, Studio.Runtime.Interaction.Save";
        public const string Saveable = "Studio.Runtime.Save.Saveable, Studio.Runtime.Save";

        public static Type Find(string assemblyQualifiedName)
        {
            return Type.GetType(assemblyQualifiedName, false);
        }
    }
}
