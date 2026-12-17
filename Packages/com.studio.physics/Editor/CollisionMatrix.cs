using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>One pair of layers whose collision has to change.</summary>
    public readonly struct MatrixChange
    {
        public MatrixChange(int a, int b, bool collide)
        {
            A = a;
            B = b;
            Collide = collide;
        }

        public int A { get; }

        public int B { get; }

        /// <summary>The value the pair takes: true collides, false ignores.</summary>
        public bool Collide { get; }
    }

    /// <summary>
    /// The 32 x 32 layer collision matrix as plain data: for each pair of layers, whether they collide. Row <c>i</c> keeps
    /// one bit per layer; the matrix is always symmetric. It is what the preset stores and what the diff compares.
    /// </summary>
    public sealed class CollisionMatrix
    {
        public const int LayerCount = 32;

        private readonly uint[] _rows = new uint[LayerCount];

        /// <summary>A matrix where every layer collides with every layer, which is Unity's default.</summary>
        public static CollisionMatrix AllCollide()
        {
            var matrix = new CollisionMatrix();
            for (var i = 0; i < LayerCount; i++)
            {
                matrix._rows[i] = uint.MaxValue;
            }

            return matrix;
        }

        /// <summary>
        /// Builds a matrix from saved rows. A pair collides only when both rows say so, so a hand-edited asset can never
        /// make the matrix asymmetric. Missing rows count as colliding.
        /// </summary>
        public static CollisionMatrix FromRows(IReadOnlyList<uint> rows)
        {
            var matrix = AllCollide();
            if (rows == null)
            {
                return matrix;
            }

            for (var a = 0; a < LayerCount; a++)
            {
                for (var b = 0; b < LayerCount; b++)
                {
                    var aSays = a >= rows.Count || (rows[a] & (1u << b)) != 0;
                    var bSays = b >= rows.Count || (rows[b] & (1u << a)) != 0;
                    if (!(aSays && bSays))
                    {
                        matrix.Set(a, b, false);
                    }
                }
            }

            return matrix;
        }

        public bool Collides(int a, int b)
        {
            Check(a);
            Check(b);
            return (_rows[a] & (1u << b)) != 0;
        }

        public void Set(int a, int b, bool collide)
        {
            Check(a);
            Check(b);
            if (collide)
            {
                _rows[a] |= 1u << b;
                _rows[b] |= 1u << a;
            }
            else
            {
                _rows[a] &= ~(1u << b);
                _rows[b] &= ~(1u << a);
            }
        }

        public uint[] ToRows()
        {
            return (uint[])_rows.Clone();
        }

        public CollisionMatrix Clone()
        {
            var copy = new CollisionMatrix();
            Array.Copy(_rows, copy._rows, LayerCount);
            return copy;
        }

        /// <summary>The pairs (each listed once, with the first layer not above the second) that differ between two matrices.</summary>
        public static List<MatrixChange> Diff(CollisionMatrix from, CollisionMatrix to)
        {
            var changes = new List<MatrixChange>();
            for (var a = 0; a < LayerCount; a++)
            {
                for (var b = a; b < LayerCount; b++)
                {
                    var target = to.Collides(a, b);
                    if (from.Collides(a, b) != target)
                    {
                        changes.Add(new MatrixChange(a, b, target));
                    }
                }
            }

            return changes;
        }

        private static void Check(int layer)
        {
            if (layer < 0 || layer >= LayerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "A layer is a number from 0 to 31.");
            }
        }
    }
}
