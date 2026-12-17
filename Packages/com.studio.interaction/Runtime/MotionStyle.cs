namespace Studio.Runtime.Interaction
{
    /// <summary>How the target of a door or lever moves from closed to open.</summary>
    public enum MotionStyle
    {
        /// <summary>Turns by the configured Euler angles.</summary>
        Rotate = 0,

        /// <summary>Moves by the configured local offset.</summary>
        Slide = 1
    }
}
