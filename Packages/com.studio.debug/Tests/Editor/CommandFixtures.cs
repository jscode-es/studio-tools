using System;
using System.Globalization;
using Studio.Runtime.Diagnostics;
using UnityEngine;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public enum FixtureDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    /// <summary>Valid commands used by the tests.</summary>
    internal static class FixtureCommands
    {
        [StudioCommand("echo", Description = "Echoes the text.")]
        public static string Echo(string text) => text;

        [StudioCommand("add")]
        public static int Add(int a, int b = 10) => a + b;

        [StudioCommand("scale")]
        public static string Scale(float value) => value.ToString(CultureInfo.InvariantCulture);

        [StudioCommand("level")]
        public static string Level(FixtureDifficulty difficulty = FixtureDifficulty.Normal) => difficulty.ToString();

        [StudioCommand("fail")]
        public static void Fail() => throw new InvalidOperationException("nope");

        [StudioCommand("noop")]
        public static void NoOp()
        {
        }

        [StudioCommand]
        public static void DefaultNamed()
        {
        }
    }

    /// <summary>Commands the discovery must reject.</summary>
    internal static class BadFixtureCommands
    {
        [StudioCommand("bad name")]
        public static void BadName()
        {
        }

        [StudioCommand("vector")]
        public static void Unsupported(Vector3 value)
        {
        }

        [StudioCommand("generic")]
        public static void Generic<T>()
        {
        }
    }

    internal static class DuplicateFixtureA
    {
        [StudioCommand("same")]
        public static void Same()
        {
        }
    }

    internal static class DuplicateFixtureB
    {
        [StudioCommand("SAME")]
        public static void Same()
        {
        }
    }

    internal sealed class InstanceFixture
    {
        [StudioCommand("instance")]
        public void NotStatic()
        {
        }
    }
}
