using System;
using System.Globalization;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// The product version shown to players (<c>PlayerSettings.bundleVersion</c>), as <c>major.minor.patch</c>.
    /// Parsing is tolerant: "1" and "1.2" are read as 1.0.0 and 1.2.0.
    /// </summary>
    public readonly struct BuildVersion : IEquatable<BuildVersion>
    {
        private const int MaxDigits = 9;

        public BuildVersion(int major, int minor, int patch)
        {
            if (major < 0 || minor < 0 || patch < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(major), "Version numbers cannot be negative.");
            }

            Major = major;
            Minor = minor;
            Patch = patch;
        }

        public int Major { get; }

        public int Minor { get; }

        public int Patch { get; }

        public static bool TryParse(string text, out BuildVersion version)
        {
            version = default;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var parts = text.Trim().Split('.');
            if (parts.Length > 3)
            {
                return false;
            }

            var numbers = new int[3];
            for (var i = 0; i < parts.Length; i++)
            {
                if (!TryParseNumber(parts[i], out numbers[i]))
                {
                    return false;
                }
            }

            version = new BuildVersion(numbers[0], numbers[1], numbers[2]);
            return true;
        }

        public BuildVersion BumpMajor() => new BuildVersion(Major + 1, 0, 0);

        public BuildVersion BumpMinor() => new BuildVersion(Major, Minor + 1, 0);

        public BuildVersion BumpPatch() => new BuildVersion(Major, Minor, Patch + 1);

        public bool Equals(BuildVersion other) => Major == other.Major && Minor == other.Minor && Patch == other.Patch;

        public override bool Equals(object obj) => obj is BuildVersion other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch);

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}", Major, Minor, Patch);
        }

        private static bool TryParseNumber(string text, out int value)
        {
            value = 0;
            if (text.Length == 0 || text.Length > MaxDigits)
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
    }
}
