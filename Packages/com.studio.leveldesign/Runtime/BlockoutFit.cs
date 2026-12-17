using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>Works out how much an art prefab has to be scaled to take the place of a blockout piece.</summary>
    public static class BlockoutFit
    {
        private const float MinAxis = 1e-4f;

        /// <param name="mode">How the art is fitted.</param>
        /// <param name="pieceSize">Size of the blockout piece in metres.</param>
        /// <param name="artSize">Size of the art's bounds in metres, at scale one.</param>
        public static Vector3 Scale(BlockoutFitMode mode, Vector3 pieceSize, Vector3 artSize)
        {
            switch (mode)
            {
                case BlockoutFitMode.KeepSize:
                    return Vector3.one;

                case BlockoutFitMode.FitUniform:
                {
                    var factor = float.MaxValue;
                    factor = Limit(factor, pieceSize.x, artSize.x);
                    factor = Limit(factor, pieceSize.y, artSize.y);
                    factor = Limit(factor, pieceSize.z, artSize.z);
                    return factor == float.MaxValue ? Vector3.one : Vector3.one * factor;
                }

                case BlockoutFitMode.Stretch:
                    return new Vector3(Ratio(pieceSize.x, artSize.x), Ratio(pieceSize.y, artSize.y), Ratio(pieceSize.z, artSize.z));

                default:
                    return Vector3.one;
            }
        }

        private static float Limit(float current, float piece, float art)
        {
            return art < MinAxis ? current : Mathf.Min(current, piece / art);
        }

        private static float Ratio(float piece, float art)
        {
            return art < MinAxis ? 1f : piece / art;
        }
    }
}
