using UnityEngine.UIElements;

namespace Studio.Editor.Core
{
    /// <summary>
    /// A block of settings shown in <b>Project Settings &gt; Studio</b>. Implementations are discovered automatically,
    /// so every module can contribute its own section without depending on the settings page.
    /// </summary>
    /// <remarks>
    /// Same rules as <see cref="IStudioModule"/>: public, non-abstract class with a public parameterless constructor.
    /// </remarks>
    public interface IStudioSettingsSection
    {
        /// <summary>Stable, unique identifier, for example <c>studio.assets.validator</c>.</summary>
        string Id { get; }

        string Title { get; }

        /// <summary>Sections are listed by ascending order, then by title.</summary>
        int Order { get; }

        /// <summary>Builds the content of the section. Called every time the settings page is opened.</summary>
        VisualElement CreateContent();
    }
}
