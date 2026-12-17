namespace Studio.Editor.Core
{
    /// <summary>
    /// Entry point of a Studio tool. Implementations are discovered automatically in every loaded
    /// editor assembly, so a module can live in this package or in any other package that references
    /// <c>Studio.Editor.Core</c>.
    /// </summary>
    /// <remarks>
    /// An implementation must be a public, non-abstract class with a public parameterless constructor
    /// and must not keep heavy state: it is only a descriptor plus an <see cref="Open"/> action.
    /// The matching <c>[MenuItem]</c> is declared by the module itself using <see cref="StudioMenuPaths"/>.
    /// </remarks>
    public interface IStudioModule
    {
        /// <summary>Stable, unique identifier, for example <c>studio.assets.validator</c>.</summary>
        string Id { get; }

        string DisplayName { get; }

        string Description { get; }

        StudioCategory Category { get; }

        /// <summary>Opens the main window or workflow of the module.</summary>
        void Open();
    }
}
