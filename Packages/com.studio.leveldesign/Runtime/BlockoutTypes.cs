namespace Studio.Runtime.LevelDesign
{
    /// <summary>Shapes a blockout piece can take. All of them are generated from a real size in metres.</summary>
    public enum BlockoutShape
    {
        Box,
        Ramp,
        Stairs,
        Cylinder,
        WallWithOpening
    }

    /// <summary>What a piece is for. The role decides whether a piece blocks (solid) or is a see-through volume; every role shares the base colour.</summary>
    public enum BlockoutRole
    {
        /// <summary>Floors and ceilings.</summary>
        Floor,

        /// <summary>Walls and columns.</summary>
        Wall,

        /// <summary>Cover, steps and platforms the player interacts with by size.</summary>
        Cover,

        /// <summary>Things the player can use, move or climb.</summary>
        Interactive,

        /// <summary>A volume that marks an area. See-through; it does not block.</summary>
        Zone,

        /// <summary>A volume that triggers something. See-through; it does not block.</summary>
        Trigger,

        /// <summary>No particular purpose. Neutral grey.</summary>
        Generic
    }

    /// <summary>How an art prefab takes the place of a blockout piece.</summary>
    public enum BlockoutFitMode
    {
        /// <summary>Keeps the prefab's own size.</summary>
        KeepSize,

        /// <summary>Scales the prefab evenly so it fits inside the piece. The art is never deformed.</summary>
        FitUniform,

        /// <summary>Scales each axis to match the piece exactly. Deforms the art.</summary>
        Stretch
    }
}
