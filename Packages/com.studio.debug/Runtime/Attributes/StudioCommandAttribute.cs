using System;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// Marks a <b>static</b> method as a Debug Console command. It lives in its own tiny assembly that is always
    /// compiled, so game code can use it in every build, while the console itself exists only in the Editor and in
    /// development builds. In a release build the attribute is just unused metadata.
    /// </summary>
    /// <remarks>
    /// Supported parameter types: string, bool, int, long, float, double and enums. Parameters with a default value are optional.
    /// When the project uses managed code stripping, add <c>[UnityEngine.Scripting.Preserve]</c> to the method so it is kept.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class StudioCommandAttribute : Attribute
    {
        public StudioCommandAttribute()
        {
        }

        /// <param name="name">Name typed in the console. Letters, digits, '_', '-' and '.'.</param>
        public StudioCommandAttribute(string name)
        {
            Name = name;
        }

        /// <summary>Name typed in the console. When null or empty, the method name is used.</summary>
        public string Name { get; }

        /// <summary>One short sentence shown by <c>help</c>.</summary>
        public string Description { get; set; }
    }
}
