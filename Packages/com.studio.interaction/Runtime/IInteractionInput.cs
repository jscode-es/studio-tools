namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Where the "use" button comes from. <c>StudioInteractionInput</c> reads the Input System; implement this
    /// interface to feed it from anything else (another input layer, AI, tests).
    /// </summary>
    public interface IInteractionInput
    {
        /// <summary>True while the button is down.</summary>
        bool InteractPressed { get; }

        /// <summary>What to show on the prompt for the button, like "E".</summary>
        string PromptLabel { get; }
    }
}
