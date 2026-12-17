namespace Studio.Runtime.Interaction
{
    /// <summary>What an <see cref="Interactable"/> does when it is used.</summary>
    public enum InteractionKind
    {
        /// <summary>Only raises its events. Wire anything to them.</summary>
        Custom = 0,

        /// <summary>Opens and closes: moves a target between two poses.</summary>
        Door = 1,

        /// <summary>Is collected: gives the player a key and disappears.</summary>
        Pickup = 2,

        /// <summary>Switches between two states, like a door but with a different prompt.</summary>
        Lever = 3,

        /// <summary>Starts a conversation. Raises its events; the dialogue itself is yours.</summary>
        Talk = 4
    }
}
