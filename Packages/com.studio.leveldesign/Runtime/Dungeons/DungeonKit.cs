using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.LevelDesign.Dungeons
{
    /// <summary>
    /// The pieces a dungeon is built from. Every piece is one cell wide, with its pivot at the middle of its base.
    /// Walls and doors lie along their local X axis (the thickness is Z, centred on the pivot) and their local +Z
    /// faces into the room they belong to. Only the floor and the wall are required.
    /// </summary>
    [CreateAssetMenu(fileName = "DungeonKit", menuName = "Studio/Dungeon Kit", order = 530)]
    public sealed class DungeonKit : ScriptableObject
    {
        [Tooltip("Width of one cell in metres. The floor, wall and door prefabs must be this wide.")]
        public float CellSize = 4f;

        [Tooltip("Height of the walls in metres. The ceiling goes this high.")]
        public float WallHeight = 3f;

        [Header("Architecture")]
        public GameObject Floor;

        public GameObject Wall;

        [Tooltip("Optional. Without it a doorway is left open.")]
        public GameObject Door;

        [Tooltip("Optional. Without it the dungeon has no roof.")]
        public GameObject Ceiling;

        [Header("Markers")]
        [Tooltip("Optional. Placed in the middle of the start room.")]
        public GameObject StartMarker;

        [Tooltip("Optional. Placed in the middle of the exit room.")]
        public GameObject ExitMarker;

        [Tooltip("Optional. Placed where an enemy can appear.")]
        public GameObject SpawnMarker;

        [Header("Props")]
        [Tooltip("Optional. Placed along the walls of the rooms. The seed picks which one.")]
        public List<GameObject> Props = new List<GameObject>();

        /// <summary>True when the kit has what a dungeon needs at the least: a size, a floor and a wall.</summary>
        public bool IsUsable => CellSize > 0.1f && Floor != null && Wall != null;

        /// <summary>The prop for a marker's variant number, or null if the kit has none.</summary>
        public GameObject PickProp(int variant)
        {
            var count = 0;
            for (var i = 0; i < Props.Count; i++)
            {
                if (Props[i] != null)
                {
                    count++;
                }
            }

            if (count == 0)
            {
                return null;
            }

            var wanted = Mathf.Abs(variant) % count;
            for (var i = 0; i < Props.Count; i++)
            {
                if (Props[i] == null)
                {
                    continue;
                }

                if (wanted == 0)
                {
                    return Props[i];
                }

                wanted--;
            }

            return null;
        }
    }
}
