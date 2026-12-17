namespace Studio.Runtime.Interaction
{
    /// <summary>The default wording of the prompt shown on screen.</summary>
    public static class InteractionPrompts
    {
        public static string DefaultFor(InteractionKind kind, bool isActive)
        {
            switch (kind)
            {
                case InteractionKind.Door:
                    return isActive ? "Close" : "Open";
                case InteractionKind.Pickup:
                    return "Pick up";
                case InteractionKind.Lever:
                    return isActive ? "Release" : "Pull";
                case InteractionKind.Talk:
                    return "Talk";
                default:
                    return "Use";
            }
        }

        /// <summary>Joins the button label and the action, like "E · Open". Without a label only the action is shown.</summary>
        public static string Format(string keyLabel, string text)
        {
            var action = text ?? string.Empty;
            return string.IsNullOrEmpty(keyLabel) ? action : keyLabel + " \u00B7 " + action;
        }
    }
}
