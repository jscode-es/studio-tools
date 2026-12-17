using System;
using System.Collections.Generic;

namespace Studio.Runtime.UIKit
{
    /// <summary>A screen size in pixels.</summary>
    public readonly struct ScreenSize : IEquatable<ScreenSize>
    {
        public ScreenSize(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        public bool IsValid => Width > 0 && Height > 0;

        public string Label => Width + " x " + Height;

        public bool Equals(ScreenSize other)
        {
            return Width == other.Width && Height == other.Height;
        }

        public override bool Equals(object obj)
        {
            return obj is ScreenSize other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Width * 397 ^ Height;
        }
    }

    /// <summary>Builds the list of sizes the options menu offers. Pure, so it can be tested without a screen.</summary>
    public static class ResolutionList
    {
        /// <summary>The distinct valid sizes, smallest first, with the current size included even when the screen did not report it.</summary>
        public static List<ScreenSize> Build(IEnumerable<ScreenSize> available, ScreenSize current)
        {
            var result = new List<ScreenSize>();
            if (available != null)
            {
                foreach (var size in available)
                {
                    AddUnique(result, size);
                }
            }

            AddUnique(result, current);
            result.Sort(Compare);
            return result;
        }

        /// <summary>The position of a size in the list, or -1 when it is not there.</summary>
        public static int IndexOf(IReadOnlyList<ScreenSize> sizes, ScreenSize size)
        {
            if (sizes == null)
            {
                return -1;
            }

            for (var i = 0; i < sizes.Count; i++)
            {
                if (sizes[i].Equals(size))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void AddUnique(List<ScreenSize> list, ScreenSize size)
        {
            if (!size.IsValid || IndexOf(list, size) >= 0)
            {
                return;
            }

            list.Add(size);
        }

        private static int Compare(ScreenSize a, ScreenSize b)
        {
            var area = ((long)a.Width * a.Height).CompareTo((long)b.Width * b.Height);
            return area != 0 ? area : a.Width.CompareTo(b.Width);
        }
    }
}
