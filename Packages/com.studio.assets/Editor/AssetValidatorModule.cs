using Studio.Editor.Core;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Registers the Asset Validator in the module catalogue.</summary>
    public sealed class AssetValidatorModule : IStudioModule
    {
        public string Id => "studio.assets.validator";

        public string DisplayName => "Asset Validator";

        public string Description => "Finds naming, import-setting and reference problems before they reach a build.";

        public StudioCategory Category => StudioCategory.Assets;

        public void Open() => AssetValidatorWindow.Open();
    }
}
