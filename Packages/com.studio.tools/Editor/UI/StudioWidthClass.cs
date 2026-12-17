namespace Studio.Editor.UI
{
    /// <summary>How much horizontal room a window has. Windows adapt their layout to it.</summary>
    public enum StudioWidthClass
    {
        /// <summary>Plenty of room: the full layout.</summary>
        Regular,

        /// <summary>A narrow window: secondary columns hide and side-by-side panels stack.</summary>
        Narrow,

        /// <summary>A very narrow window: tighter spacing on top of the narrow layout.</summary>
        Compact
    }
}
