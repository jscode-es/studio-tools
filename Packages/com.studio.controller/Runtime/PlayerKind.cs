namespace Studio.Runtime.Controller
{
    /// <summary>The kinds of player the controller supports. Each one decides how the input is read and what the camera does.</summary>
    public enum PlayerKind
    {
        /// <summary>The camera is the player's eyes and the body turns with it.</summary>
        FirstPerson,

        /// <summary>The camera orbits behind the player and the body turns towards where it moves.</summary>
        ThirdPerson,

        /// <summary>A camera high above, almost looking straight down, at a fixed angle.</summary>
        TopDown,

        /// <summary>A fixed diagonal camera, usually orthographic.</summary>
        Isometric,

        /// <summary>Movement along one axis with the camera to the side (2.5D).</summary>
        SideScroller,
    }
}
