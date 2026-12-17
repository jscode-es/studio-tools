using System;
using System.Globalization;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Semantic version (<c>MAJOR.MINOR.PATCH[-prerelease][+build]</c>). Build metadata is accepted and ignored,
    /// as the SemVer specification requires for precedence.
    /// </summary>
    public readonly struct StudioVersion : IComparable<StudioVersion>, IEquatable<StudioVersion>
    {
        private readonly string _preRelease;

        public StudioVersion(int major, int minor, int patch, string preRelease = null)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            _preRelease = string.IsNullOrEmpty(preRelease) ? string.Empty : preRelease;
        }

        public int Major { get; }

        public int Minor { get; }

        public int Patch { get; }

        public string PreRelease => _preRelease ?? string.Empty;

        public static bool TryParse(string text, out StudioVersion version)
        {
            version = default;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var core = text.Trim();

            var plus = core.IndexOf('+');
            if (plus >= 0)
            {
                core = core.Substring(0, plus);
            }

            var preRelease = string.Empty;
            var dash = core.IndexOf('-');
            if (dash >= 0)
            {
                preRelease = core.Substring(dash + 1);
                core = core.Substring(0, dash);
                if (!IsValidPreRelease(preRelease))
                {
                    return false;
                }
            }

            var parts = core.Split('.');
            if (parts.Length != 3
                || !TryParseNumber(parts[0], out var major)
                || !TryParseNumber(parts[1], out var minor)
                || !TryParseNumber(parts[2], out var patch))
            {
                return false;
            }

            version = new StudioVersion(major, minor, patch, preRelease);
            return true;
        }

        public int CompareTo(StudioVersion other)
        {
            var result = Major.CompareTo(other.Major);
            if (result != 0)
            {
                return result;
            }

            result = Minor.CompareTo(other.Minor);
            if (result != 0)
            {
                return result;
            }

            result = Patch.CompareTo(other.Patch);
            if (result != 0)
            {
                return result;
            }

            return ComparePreRelease(PreRelease, other.PreRelease);
        }

        public bool Equals(StudioVersion other) => CompareTo(other) == 0;

        public override bool Equals(object obj) => obj is StudioVersion other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, PreRelease);

        public override string ToString()
        {
            var core = string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}", Major, Minor, Patch);
            return PreRelease.Length == 0 ? core : core + "-" + PreRelease;
        }

        public static bool operator ==(StudioVersion left, StudioVersion right) => left.Equals(right);

        public static bool operator !=(StudioVersion left, StudioVersion right) => !left.Equals(right);

        public static bool operator <(StudioVersion left, StudioVersion right) => left.CompareTo(right) < 0;

        public static bool operator >(StudioVersion left, StudioVersion right) => left.CompareTo(right) > 0;

        public static bool operator <=(StudioVersion left, StudioVersion right) => left.CompareTo(right) <= 0;

        public static bool operator >=(StudioVersion left, StudioVersion right) => left.CompareTo(right) >= 0;

        private static bool TryParseNumber(string text, out int value)
        {
            value = 0;
            if (text.Length == 0 || (text.Length > 1 && text[0] == '0'))
            {
                return false;
            }

            foreach (var character in text)
            {
                if (character < '0' || character > '9')
                {
                    return false;
                }
            }

            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private static bool IsValidPreRelease(string preRelease)
        {
            if (preRelease.Length == 0)
            {
                return false;
            }

            foreach (var identifier in preRelease.Split('.'))
            {
                if (identifier.Length == 0)
                {
                    return false;
                }

                foreach (var character in identifier)
                {
                    var valid = (character >= '0' && character <= '9')
                                || (character >= 'a' && character <= 'z')
                                || (character >= 'A' && character <= 'Z')
                                || character == '-';
                    if (!valid)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static int ComparePreRelease(string left, string right)
        {
            // A version without pre-release has higher precedence than one with it.
            if (left.Length == 0 || right.Length == 0)
            {
                return left.Length == right.Length ? 0 : (left.Length == 0 ? 1 : -1);
            }

            var leftIds = left.Split('.');
            var rightIds = right.Split('.');
            var count = Math.Min(leftIds.Length, rightIds.Length);

            for (var i = 0; i < count; i++)
            {
                var leftNumeric = int.TryParse(leftIds[i], NumberStyles.None, CultureInfo.InvariantCulture, out var leftNumber);
                var rightNumeric = int.TryParse(rightIds[i], NumberStyles.None, CultureInfo.InvariantCulture, out var rightNumber);

                int result;
                if (leftNumeric && rightNumeric)
                {
                    result = leftNumber.CompareTo(rightNumber);
                }
                else if (leftNumeric)
                {
                    result = -1;
                }
                else if (rightNumeric)
                {
                    result = 1;
                }
                else
                {
                    result = string.CompareOrdinal(leftIds[i], rightIds[i]);
                }

                if (result != 0)
                {
                    return result;
                }
            }

            return leftIds.Length.CompareTo(rightIds.Length);
        }
    }
}
