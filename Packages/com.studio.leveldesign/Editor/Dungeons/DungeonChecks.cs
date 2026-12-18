using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>What the checks need to know about a Dungeon Builder, gathered once so the rules can be tested without scene objects.</summary>
    public readonly struct DungeonFacts
    {
        public DungeonFacts(bool hasKit, bool kitUsable, bool hasDoor, int requestedRooms, int placedRooms, int objectEstimate)
        {
            HasKit = hasKit;
            KitUsable = kitUsable;
            HasDoor = hasDoor;
            RequestedRooms = requestedRooms;
            PlacedRooms = placedRooms;
            ObjectEstimate = objectEstimate;
        }

        public bool HasKit { get; }

        public bool KitUsable { get; }

        public bool HasDoor { get; }

        public int RequestedRooms { get; }

        public int PlacedRooms { get; }

        /// <summary>How many objects the dungeon would create with the current settings.</summary>
        public int ObjectEstimate { get; }
    }

    /// <summary>The warnings of the Dungeon Builder Inspector.</summary>
    public static class DungeonChecks
    {
        /// <summary>Above this many objects the Hierarchy and the Scene view get slow.</summary>
        public const int HeavyObjectCount = 20000;

        public static void Evaluate(StudioInspectorReport report, DungeonFacts facts)
        {
            report
                .When(!facts.HasKit, StudioMessageSeverity.Warning, "No Dungeon Kit is assigned. Pick one, or press Create blockout kit to get a grey one.")
                .When(facts.HasKit && !facts.KitUsable, StudioMessageSeverity.Error, "The kit needs a Floor prefab, a Wall prefab and a cell size above zero.")
                .When(facts.KitUsable && !facts.HasDoor, StudioMessageSeverity.Info, "The kit has no Door prefab, so doorways are left open.")
                .When(facts.PlacedRooms < 2, StudioMessageSeverity.Error, "Fewer than two rooms fit, so there is nothing to connect. Make the map bigger, or the rooms or their spacing smaller.")
                .When(facts.PlacedRooms >= 2 && facts.PlacedRooms < facts.RequestedRooms, StudioMessageSeverity.Info, "Only " + facts.PlacedRooms + " of " + facts.RequestedRooms + " rooms fit with these settings.")
                .When(facts.ObjectEstimate > HeavyObjectCount, StudioMessageSeverity.Warning, "This dungeon makes about " + facts.ObjectEstimate + " objects. That is heavy for the editor: use a smaller map or fewer cells.");
        }
    }
}
