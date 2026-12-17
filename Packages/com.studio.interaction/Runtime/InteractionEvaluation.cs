using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>The result of looking at an interactable from where the player stands: the best point to use and how it looks from there.</summary>
    public readonly struct InteractionEvaluation
    {
        public InteractionEvaluation(InteractionContext context, InteractionPoint point, float score, Vector3 anchor)
        {
            Context = context;
            Point = point;
            Score = score;
            Anchor = anchor;
        }

        public InteractionContext Context { get; }

        /// <summary>The interaction point that was chosen. Never null in a successful evaluation.</summary>
        public InteractionPoint Point { get; }

        public float Score { get; }

        /// <summary>The world position the prompt is anchored to, before the prompt offset.</summary>
        public Vector3 Anchor { get; }
    }
}
