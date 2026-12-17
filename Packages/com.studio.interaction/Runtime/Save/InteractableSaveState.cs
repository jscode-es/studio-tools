using System;
using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>What is stored for an interactable: whether it is open or switched on, and whether it is used up.</summary>
    [Serializable]
    public sealed class InteractableSaveData
    {
        public bool Active;
        public bool UsedUp;
    }

    /// <summary>
    /// Saves the state of an <see cref="Interactable"/> with the Studio Save System, so doors stay open and pickups
    /// stay taken. It only exists when the Save System (com.studio.save) is installed. Keep "Destroy On Pickup" off
    /// on saved pickups: they are disabled instead, which is what lets the save bring them back.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Interactable), typeof(Saveable))]
    [AddComponentMenu("Studio/Interaction/Interactable Save State")]
    public sealed class InteractableSaveState : SaveableState<InteractableSaveData>
    {
        protected override InteractableSaveData Capture()
        {
            var interactable = GetComponent<Interactable>();
            return new InteractableSaveData { Active = interactable.IsActive, UsedUp = interactable.IsUsedUp };
        }

        protected override void Restore(InteractableSaveData state)
        {
            GetComponent<Interactable>().RestoreState(state.Active, state.UsedUp);
        }
    }
}
