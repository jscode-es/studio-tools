using System;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Tuning of the droplet erosion. The defaults give a natural look on a 1000 m terrain.</summary>
    public readonly struct HydraulicErosionSettings
    {
        public const int MaxDroplets = 2_000_000;

        public HydraulicErosionSettings(
            int droplets,
            int seed,
            float inertia = 0.05f,
            float capacity = 4f,
            float erodeSpeed = 0.3f,
            float depositSpeed = 0.3f,
            float evaporation = 0.02f,
            float gravity = 4f,
            int maxSteps = 40,
            int brushRadius = 2)
        {
            Droplets = Mathf.Clamp(droplets, 1, MaxDroplets);
            Seed = seed;
            Inertia = Mathf.Clamp01(inertia);
            Capacity = Mathf.Max(0.1f, capacity);
            ErodeSpeed = Mathf.Clamp01(erodeSpeed);
            DepositSpeed = Mathf.Clamp01(depositSpeed);
            Evaporation = Mathf.Clamp(evaporation, 0f, 0.5f);
            Gravity = Mathf.Max(0.1f, gravity);
            MaxSteps = Mathf.Clamp(maxSteps, 2, 200);
            BrushRadius = Mathf.Clamp(brushRadius, 1, 6);
        }

        /// <summary>How many droplets are rolled over the terrain.</summary>
        public int Droplets { get; }

        public int Seed { get; }

        /// <summary>How much a droplet keeps its direction instead of following the slope (0 to 1).</summary>
        public float Inertia { get; }

        /// <summary>How much sediment a fast, full droplet can carry.</summary>
        public float Capacity { get; }

        /// <summary>Share of the missing sediment that is picked up on each step (0 to 1).</summary>
        public float ErodeSpeed { get; }

        /// <summary>Share of the extra sediment that is dropped on each step (0 to 1).</summary>
        public float DepositSpeed { get; }

        /// <summary>Share of its water a droplet loses on each step (0 to 0.5).</summary>
        public float Evaporation { get; }

        public float Gravity { get; }

        /// <summary>Longest life of a droplet, in steps of one cell.</summary>
        public int MaxSteps { get; }

        /// <summary>Radius in cells of the area that a droplet digs.</summary>
        public int BrushRadius { get; }
    }

    /// <summary>
    /// Hydraulic erosion by droplets: each droplet rolls downhill, picks up sediment where it is fast and
    /// drops it where it slows down, which carves valleys and builds up fans. Pure maths on a heightmap, so it
    /// can be tested without a terrain. The result is the same for the same seed.
    /// </summary>
    public static class HydraulicErosion
    {
        private const float MinSlope = 0.01f;
        private const float StartWater = 1f;
        private const float StartSpeed = 1f;

        /// <summary>
        /// Erodes <paramref name="heights"/> in place, as <c>[row, column]</c> with values 0 to 1. <paramref name="size"/>
        /// is the terrain size in metres. Returns false if <paramref name="progress"/> asked to cancel; the heights are
        /// then partly eroded, so work on a copy when the result may be thrown away.
        /// </summary>
        public static bool Run(float[,] heights, Vector3 size, HydraulicErosionSettings settings, Func<float, bool> progress = null)
        {
            if (heights == null)
            {
                throw new ArgumentNullException(nameof(heights));
            }

            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            if (rows < 4 || columns < 4 || size.y <= 0f)
            {
                return true;
            }

            var cellX = size.x / (columns - 1);
            var cellZ = size.z / (rows - 1);
            var step = Mathf.Min(cellX, cellZ);
            var random = new System.Random(settings.Seed);
            var reportEvery = Mathf.Max(1, settings.Droplets / 100);

            for (var drop = 0; drop < settings.Droplets; drop++)
            {
                if (progress != null && drop % reportEvery == 0 && progress(drop / (float)settings.Droplets))
                {
                    return false;
                }

                RollDroplet(heights, rows, columns, size.y, cellX, cellZ, step, settings, random);
            }

            return true;
        }

        private static void RollDroplet(float[,] heights, int rows, int columns, float sizeY, float cellX, float cellZ, float step, HydraulicErosionSettings settings, System.Random random)
        {
            // Position in cells, direction in metres.
            var px = (float)(random.NextDouble() * (columns - 2));
            var pz = (float)(random.NextDouble() * (rows - 2));
            var dirX = 0f;
            var dirZ = 0f;
            var speed = StartSpeed;
            var water = StartWater;
            var sediment = 0f;

            for (var life = 0; life < settings.MaxSteps; life++)
            {
                var ix = (int)px;
                var iz = (int)pz;
                var fx = px - ix;
                var fz = pz - iz;

                Gradient(heights, ix, iz, fx, fz, sizeY, cellX, cellZ, out var gradX, out var gradZ);
                dirX = dirX * settings.Inertia - gradX * (1f - settings.Inertia);
                dirZ = dirZ * settings.Inertia - gradZ * (1f - settings.Inertia);

                var length = Mathf.Sqrt(dirX * dirX + dirZ * dirZ);
                if (length < 1e-6f)
                {
                    var angle = (float)(random.NextDouble() * Math.PI * 2.0);
                    dirX = Mathf.Cos(angle);
                    dirZ = Mathf.Sin(angle);
                }
                else
                {
                    dirX /= length;
                    dirZ /= length;
                }

                var oldHeight = Interpolate(heights, ix, iz, fx, fz) * sizeY;
                var nextX = px + dirX * step / cellX;
                var nextZ = pz + dirZ * step / cellZ;

                if (nextX < 0f || nextZ < 0f || nextX >= columns - 1 || nextZ >= rows - 1)
                {
                    // The droplet left the terrain and takes its sediment with it.
                    return;
                }

                var newHeight = Interpolate(heights, (int)nextX, (int)nextZ, nextX - (int)nextX, nextZ - (int)nextZ) * sizeY;
                var delta = newHeight - oldHeight;

                var capacity = Mathf.Max(-delta, MinSlope) * speed * water * settings.Capacity;
                if (sediment > capacity || delta > 0f)
                {
                    var deposit = delta > 0f ? Mathf.Min(delta, sediment) : (sediment - capacity) * settings.DepositSpeed;
                    sediment -= deposit;
                    Deposit(heights, ix, iz, fx, fz, deposit / sizeY);
                }
                else
                {
                    var amount = Mathf.Min((capacity - sediment) * settings.ErodeSpeed, -delta);
                    sediment += Dig(heights, rows, columns, ix, iz, amount / sizeY, settings.BrushRadius) * sizeY;
                }

                speed = Mathf.Sqrt(Mathf.Max(0f, speed * speed - delta * settings.Gravity));
                water *= 1f - settings.Evaporation;
                px = nextX;
                pz = nextZ;
            }

            // The droplet ran out of life: what it still carries stays where it stopped.
            if (sediment > 0f)
            {
                var ix = (int)px;
                var iz = (int)pz;
                Deposit(heights, ix, iz, px - ix, pz - iz, sediment / sizeY);
            }
        }

        private static float Interpolate(float[,] heights, int x, int z, float fx, float fz)
        {
            var h00 = heights[z, x];
            var h10 = heights[z, x + 1];
            var h01 = heights[z + 1, x];
            var h11 = heights[z + 1, x + 1];
            return h00 * (1f - fx) * (1f - fz) + h10 * fx * (1f - fz) + h01 * (1f - fx) * fz + h11 * fx * fz;
        }

        // Metres of height per metre of ground, along X and along Z.
        private static void Gradient(float[,] heights, int x, int z, float fx, float fz, float sizeY, float cellX, float cellZ, out float gradX, out float gradZ)
        {
            var h00 = heights[z, x];
            var h10 = heights[z, x + 1];
            var h01 = heights[z + 1, x];
            var h11 = heights[z + 1, x + 1];
            gradX = ((h10 - h00) * (1f - fz) + (h11 - h01) * fz) * sizeY / cellX;
            gradZ = ((h01 - h00) * (1f - fx) + (h11 - h10) * fx) * sizeY / cellZ;
        }

        private static void Deposit(float[,] heights, int x, int z, float fx, float fz, float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            heights[z, x] = Mathf.Clamp01(heights[z, x] + amount * (1f - fx) * (1f - fz));
            heights[z, x + 1] = Mathf.Clamp01(heights[z, x + 1] + amount * fx * (1f - fz));
            heights[z + 1, x] = Mathf.Clamp01(heights[z + 1, x] + amount * (1f - fx) * fz);
            heights[z + 1, x + 1] = Mathf.Clamp01(heights[z + 1, x + 1] + amount * fx * fz);
        }

        // Removes up to amount (normalised height) around the cell, never below 0, and returns what was removed.
        private static float Dig(float[,] heights, int rows, int columns, int x, int z, float amount, int radius)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            var total = 0f;
            for (var dz = -radius; dz <= radius; dz++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    total += BrushWeight(dx, dz, radius, x + dx, z + dz, rows, columns);
                }
            }

            if (total <= 0f)
            {
                return 0f;
            }

            var removed = 0f;
            for (var dz = -radius; dz <= radius; dz++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var weight = BrushWeight(dx, dz, radius, x + dx, z + dz, rows, columns);
                    if (weight <= 0f)
                    {
                        continue;
                    }

                    var take = Mathf.Min(amount * weight / total, heights[z + dz, x + dx]);
                    heights[z + dz, x + dx] -= take;
                    removed += take;
                }
            }

            return removed;
        }

        private static float BrushWeight(int dx, int dz, int radius, int cellX, int cellZ, int rows, int columns)
        {
            if (cellX < 0 || cellZ < 0 || cellX >= columns || cellZ >= rows)
            {
                return 0f;
            }

            var distance = Mathf.Sqrt(dx * dx + dz * dz);
            return Mathf.Max(0f, radius - distance);
        }
    }
}
