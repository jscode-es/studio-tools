namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Lets another component decide <i>when</i> an interaction takes effect. The Interactor asks the gate before it
    /// uses an interactable: a gate that plays an animation first says it will take care of it and calls
    /// <see cref="Interactor.Complete"/> at the right moment, for example when the hand reaches the handle.
    /// </summary>
    public interface IInteractionGate
    {
        /// <summary>True while the gate is playing something. The Interactor ignores presses meanwhile.</summary>
        bool IsBusy { get; }

        /// <summary>
        /// Called when the player uses <paramref name="interactable"/> and it can be used. Return true to take over (and call
        /// <see cref="Interactor.Complete"/> later), or false to let the interaction happen at once.
        /// </summary>
        bool TryDefer(Interactor interactor, Interactable interactable);
    }
}
