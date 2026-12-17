using System;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>
    /// Reaches the optional integrations by name, so this module never depends on the Interaction System or the Save
    /// System. When a package is not installed the type is simply not found.
    /// </summary>
    internal static class OptionalTypes
    {
        public const string Pickup = "Studio.Runtime.Items.InventoryPickup, Studio.Runtime.Items.Interaction";
        public const string SaveState = "Studio.Runtime.Items.InventorySaveState, Studio.Runtime.Items.Save";
        public const string Saveable = "Studio.Runtime.Save.Saveable, Studio.Runtime.Save";

        public static Type Find(string assemblyQualifiedName)
        {
            return Type.GetType(assemblyQualifiedName, false);
        }
    }
}
