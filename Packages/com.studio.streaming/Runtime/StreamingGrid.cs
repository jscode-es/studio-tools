using System;

namespace Studio.Runtime.Streaming
{
    /// <summary>
    /// The maths of the cell grid on the horizontal plane (X and Z). Cell (0, 0) starts at the grid origin and extends towards
    /// +X and +Z; negative cells lie on the other side. Everything works on floats, so it can be tested without Unity objects.
    /// </summary>
    public static class StreamingGrid
    {
        public static CellCoord CellAt(float x, float z, float cellSize, float originX, float originZ)
        {
            return new CellCoord(
                (int)Math.Floor((x - originX) / cellSize),
                (int)Math.Floor((z - originZ) / cellSize));
        }

        public static void Bounds(CellCoord cell, float cellSize, float originX, float originZ, out float minX, out float minZ, out float maxX, out float maxZ)
        {
            minX = originX + cell.X * cellSize;
            minZ = originZ + cell.Z * cellSize;
            maxX = minX + cellSize;
            maxZ = minZ + cellSize;
        }

        public static void Center(CellCoord cell, float cellSize, float originX, float originZ, out float x, out float z)
        {
            x = originX + (cell.X + 0.5f) * cellSize;
            z = originZ + (cell.Z + 0.5f) * cellSize;
        }

        /// <summary>The distance from a point to the nearest point of the cell's square. 0 when the point is inside.</summary>
        public static float DistanceToCell(float x, float z, CellCoord cell, float cellSize, float originX, float originZ)
        {
            Bounds(cell, cellSize, originX, originZ, out var minX, out var minZ, out var maxX, out var maxZ);
            var dx = x < minX ? minX - x : x > maxX ? x - maxX : 0f;
            var dz = z < minZ ? minZ - z : z > maxZ ? z - maxZ : 0f;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
