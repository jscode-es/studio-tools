using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>The values of one physics material of the studio's library.</summary>
    public sealed class PhysicsMaterialPreset
    {
        public PhysicsMaterialPreset(
            string name,
            string description,
            float dynamicFriction,
            float staticFriction,
            float bounciness,
            PhysicsMaterialCombine frictionCombine,
            PhysicsMaterialCombine bounceCombine)
        {
            Name = name;
            Description = description;
            DynamicFriction = dynamicFriction;
            StaticFriction = staticFriction;
            Bounciness = bounciness;
            FrictionCombine = frictionCombine;
            BounceCombine = bounceCombine;
        }

        public string Name { get; }

        public string Description { get; }

        public float DynamicFriction { get; }

        public float StaticFriction { get; }

        public float Bounciness { get; }

        public PhysicsMaterialCombine FrictionCombine { get; }

        public PhysicsMaterialCombine BounceCombine { get; }
    }

    /// <summary>
    /// A small library of common surfaces so every game starts from the same feel. The numbers are starting points to
    /// tune, not measurements.
    /// </summary>
    public static class PhysicsMaterialPresets
    {
        private static readonly PhysicsMaterialPreset[] s_all =
        {
            new PhysicsMaterialPreset("Ice", "Very slippery. The lowest friction of the two surfaces wins.", 0.03f, 0.03f, 0f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Average),
            new PhysicsMaterialPreset("Rubber", "Grippy and bouncy. The highest friction and bounce win.", 0.9f, 1f, 0.8f, PhysicsMaterialCombine.Maximum, PhysicsMaterialCombine.Maximum),
            new PhysicsMaterialPreset("Metal", "Smooth and hard, barely bounces.", 0.4f, 0.6f, 0.05f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average),
            new PhysicsMaterialPreset("Wood", "Medium friction, a little bounce.", 0.5f, 0.6f, 0.1f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average),
            new PhysicsMaterialPreset("Concrete", "Rough and dead: it does not bounce.", 0.7f, 0.8f, 0.02f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average),
            new PhysicsMaterialPreset("Mud", "Very rough, takes the energy out of a fall.", 0.9f, 1f, 0f, PhysicsMaterialCombine.Maximum, PhysicsMaterialCombine.Minimum),
            new PhysicsMaterialPreset("Frictionless", "No friction at all. Good for a character capsule so it does not stick to walls.", 0f, 0f, 0f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Minimum),
        };

        public static IReadOnlyList<PhysicsMaterialPreset> All => s_all;

        public static PhysicsMaterialPreset Find(string name)
        {
            for (var i = 0; i < s_all.Length; i++)
            {
                if (string.Equals(s_all[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return s_all[i];
                }
            }

            return null;
        }
    }
}
