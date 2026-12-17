using System;

namespace Studio.Editor.Core
{
    /// <summary>
    /// A check that runs before a build and can stop it. Modules contribute checks without knowing the Build Manager:
    /// implementations are discovered automatically, exactly like <see cref="IStudioModule"/>.
    /// </summary>
    /// <remarks>
    /// Same rules as <see cref="IStudioModule"/>: public, non-abstract class with a public parameterless constructor.
    /// A check runs on the main thread while the build is being prepared, so it should report progress and stay quick.
    /// </remarks>
    public interface IStudioPreflightCheck
    {
        /// <summary>Stable, unique identifier, for example <c>studio.assets.validator</c>.</summary>
        string Id { get; }

        string Title { get; }

        /// <summary>Checks run by ascending order, then by title.</summary>
        int Order { get; }

        /// <param name="reportProgress">Optional callback receiving a value between 0 and 1.</param>
        StudioPreflightResult Run(Action<float> reportProgress);
    }
}
