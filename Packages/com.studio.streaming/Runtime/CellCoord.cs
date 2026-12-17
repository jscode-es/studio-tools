using System;

namespace Studio.Runtime.Streaming
{
    /// <summary>The position of a cell in the grid: column on the X axis and row on the Z axis.</summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public CellCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public int X { get; }

        public int Z { get; }

        public bool Equals(CellCoord other)
        {
            return X == other.X && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is CellCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Z;
            }
        }

        public override string ToString()
        {
            return X + "," + Z;
        }

        public static bool operator ==(CellCoord a, CellCoord b) => a.Equals(b);

        public static bool operator !=(CellCoord a, CellCoord b) => !a.Equals(b);
    }

    /// <summary>One layer of one cell: the unit that is loaded and unloaded.</summary>
    public readonly struct CellLayerKey : IEquatable<CellLayerKey>
    {
        public CellLayerKey(CellCoord cell, int layer)
        {
            Cell = cell;
            Layer = layer;
        }

        public CellCoord Cell { get; }

        public int Layer { get; }

        public bool Equals(CellLayerKey other)
        {
            return Cell.Equals(other.Cell) && Layer == other.Layer;
        }

        public override bool Equals(object obj)
        {
            return obj is CellLayerKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Cell.GetHashCode() * 31) ^ Layer;
            }
        }

        public override string ToString()
        {
            return Cell + "/" + Layer;
        }
    }
}
