using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// The numbers a level is designed around. They are plain data so every project (and every character) can have its own.
    /// All values are in metres, except slopes, which are in degrees.
    /// </summary>
    [Serializable]
    public sealed class BlockoutMetricsData
    {
        [Tooltip("Height of the player's capsule.")]
        public float PlayerHeight = 1.8f;

        [Tooltip("Radius of the player's capsule.")]
        public float PlayerRadius = 0.3f;

        [Tooltip("Highest ledge the player can jump onto.")]
        public float JumpHeight = 1.2f;

        [Tooltip("Highest step the player walks up without jumping.")]
        public float StepHeight = 0.35f;

        [Tooltip("Steepest slope the player can walk up, in degrees.")]
        public float MaxSlopeDegrees = 45f;

        [Tooltip("Smallest door height that still lets the player through comfortably.")]
        public float MinDoorHeight = 2.1f;

        [Tooltip("Narrowest passage the player can use.")]
        public float MinPassageWidth = 0.9f;

        public BlockoutMetricsData Clone()
        {
            return (BlockoutMetricsData)MemberwiseClone();
        }
    }

    public enum BlockoutFindingSeverity
    {
        Info,
        Warning
    }

    /// <summary>One thing the metrics check noticed about a piece.</summary>
    public readonly struct BlockoutFinding
    {
        public BlockoutFinding(BlockoutFindingSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }

        public BlockoutFindingSeverity Severity { get; }

        public string Message { get; }
    }

    /// <summary>
    /// Compares a piece with the player metrics and reports what would not work in play: a ramp that is too steep,
    /// steps that are too high, a door the player does not fit through. Pure logic, no Unity objects involved.
    /// </summary>
    public static class BlockoutMetricsCheck
    {
        /// <summary>Shallowest tread that is still comfortable to walk on.</summary>
        public const float MinStepDepth = 0.2f;

        public static IReadOnlyList<BlockoutFinding> Evaluate(
            BlockoutMeshParameters piece,
            BlockoutRole role,
            BlockoutMetricsData metrics)
        {
            if (metrics == null)
            {
                throw new ArgumentNullException(nameof(metrics));
            }

            var findings = new List<BlockoutFinding>();
            switch (piece.Shape)
            {
                case BlockoutShape.Ramp:
                    CheckRamp(piece, metrics, findings);
                    break;
                case BlockoutShape.Stairs:
                    CheckStairs(piece, metrics, findings);
                    break;
                case BlockoutShape.WallWithOpening:
                    CheckOpening(piece, metrics, findings);
                    break;
                case BlockoutShape.Box:
                    CheckLedge(piece, role, metrics, findings);
                    break;
            }

            return findings;
        }

        /// <summary>Slope of a ramp in degrees.</summary>
        public static float SlopeDegrees(float rise, float run)
        {
            return Mathf.Atan2(rise, Mathf.Max(run, 1e-5f)) * Mathf.Rad2Deg;
        }

        private static void CheckRamp(BlockoutMeshParameters piece, BlockoutMetricsData metrics, List<BlockoutFinding> findings)
        {
            var slope = SlopeDegrees(piece.Size.y, piece.Size.z);
            if (slope > metrics.MaxSlopeDegrees)
            {
                findings.Add(Warning($"The ramp climbs at {Format(slope)} degrees; the player can only walk up {Format(metrics.MaxSlopeDegrees)}."));
            }
        }

        private static void CheckStairs(BlockoutMeshParameters piece, BlockoutMetricsData metrics, List<BlockoutFinding> findings)
        {
            var rise = piece.Size.y / piece.Steps;
            var tread = piece.Size.z / piece.Steps;
            if (rise > metrics.StepHeight)
            {
                findings.Add(Warning($"Each step is {Format(rise)} m high; the player steps up {Format(metrics.StepHeight)} m. Add steps or lower the stairs."));
            }

            if (tread < MinStepDepth)
            {
                findings.Add(Warning($"Each step is only {Format(tread)} m deep. Make the stairs longer or use fewer steps."));
            }
        }

        private static void CheckOpening(BlockoutMeshParameters piece, BlockoutMetricsData metrics, List<BlockoutFinding> findings)
        {
            var isDoor = piece.OpeningSill <= 0f;
            if (!isDoor)
            {
                return;
            }

            if (piece.OpeningHeight < metrics.MinDoorHeight)
            {
                findings.Add(Warning($"The door is {Format(piece.OpeningHeight)} m high; at least {Format(metrics.MinDoorHeight)} m is needed."));
            }

            if (piece.OpeningWidth < metrics.MinPassageWidth)
            {
                findings.Add(Warning($"The door is {Format(piece.OpeningWidth)} m wide; at least {Format(metrics.MinPassageWidth)} m is needed."));
            }
        }

        private static void CheckLedge(BlockoutMeshParameters piece, BlockoutRole role, BlockoutMetricsData metrics, List<BlockoutFinding> findings)
        {
            if (role != BlockoutRole.Cover && role != BlockoutRole.Interactive)
            {
                return;
            }

            var height = piece.Size.y;
            if (height <= metrics.StepHeight)
            {
                findings.Add(Info($"The player walks over this ({Format(height)} m)."));
            }
            else if (height <= metrics.JumpHeight)
            {
                findings.Add(Info($"The player can jump onto this ({Format(height)} m)."));
            }
            else
            {
                findings.Add(Info($"The player cannot jump onto this: {Format(height)} m is above the jump height of {Format(metrics.JumpHeight)} m."));
            }
        }

        private static BlockoutFinding Warning(string message) => new BlockoutFinding(BlockoutFindingSeverity.Warning, message);

        private static BlockoutFinding Info(string message) => new BlockoutFinding(BlockoutFindingSeverity.Info, message);

        private static string Format(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
}
