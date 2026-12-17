using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Compares the import settings of an asset with the template that covers it. Plain C#, so it can be tested without the editor.</summary>
    public static class ImportTemplateRules
    {
        public const string RuleImportTemplate = "import.template";

        /// <summary>The template that applies to an asset: the one with the most specific folder. Null when none does.</summary>
        public static ImportTemplate Find(IReadOnlyList<ImportTemplate> templates, string assetPath, AssetKind kind)
        {
            ImportTemplate best = null;
            var bestLength = -1;
            if (templates == null)
            {
                return null;
            }

            foreach (var template in templates)
            {
                if (template == null || !template.Covers(assetPath, kind))
                {
                    continue;
                }

                var length = ImportTemplate.NormalizeFolder(template.Folder).Length;
                if (length > bestLength)
                {
                    best = template;
                    bestLength = length;
                }
            }

            return best;
        }

        public static void Evaluate(ValidatorAsset asset, AssetValidatorRules rules, List<AssetIssue> issues)
        {
            if (asset.Import == null)
            {
                return;
            }

            var template = rules.FindTemplate(asset.Path, asset.Kind);
            if (template == null)
            {
                return;
            }

            foreach (ImportSetting setting in Enum.GetValues(typeof(ImportSetting)))
            {
                if (!template.TryGetExpected(setting, out var expected) || !asset.Import.TryGet(setting, out var actual) || actual == expected)
                {
                    continue;
                }

                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleImportTemplate,
                    IssueSeverity.Warning,
                    string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "{0} is {1}, but the template '{2}' requires {3}.",
                        ImportSettingInfo.LabelOf(setting),
                        ImportSettingInfo.FormatValue(setting, actual),
                        template.Name,
                        ImportSettingInfo.FormatValue(setting, expected)),
                    AssetFix.SetImportSetting(setting, expected)));
            }
        }

        /// <summary>True when the template that covers the asset requires this setting, so the general rule for it must not also fire.</summary>
        public static bool IsRequiredByTemplate(AssetValidatorRules rules, string assetPath, AssetKind kind, ImportSetting setting)
        {
            var template = rules.FindTemplate(assetPath, kind);
            return template != null && template.TryGetExpected(setting, out _);
        }

        /// <summary>Starting points a team can adapt. The folders follow the standard created by Project Setup.</summary>
        public static List<ImportTemplate> Examples()
        {
            return new List<ImportTemplate>
            {
                new ImportTemplate
                {
                    Name = "UI sprites",
                    Folder = "Assets/_Project/UI/Sprites",
                    Kind = AssetKind.Texture,
                    Expectations = new List<ImportExpectation>
                    {
                        Choice(ImportSetting.TextureType, "Sprite"),
                        Off(ImportSetting.TextureMipmaps),
                        Off(ImportSetting.TextureReadable),
                    },
                },
                new ImportTemplate
                {
                    Name = "Models",
                    Folder = "Assets/_Project/Art/Models",
                    Kind = AssetKind.Model,
                    Expectations = new List<ImportExpectation>
                    {
                        Off(ImportSetting.ModelReadable),
                        Off(ImportSetting.ModelAddCollider),
                        Off(ImportSetting.ModelImportCameras),
                        Off(ImportSetting.ModelImportLights),
                    },
                },
                new ImportTemplate
                {
                    Name = "Sound effects",
                    Folder = "Assets/_Project/Audio/SFX",
                    Kind = AssetKind.Audio,
                    Expectations = new List<ImportExpectation>
                    {
                        On(ImportSetting.AudioForceToMono),
                        Choice(ImportSetting.AudioLoadType, "Decompress on load"),
                    },
                },
            };
        }

        private static ImportExpectation Off(ImportSetting setting) => new ImportExpectation { Setting = setting, Value = 0 };

        private static ImportExpectation On(ImportSetting setting) => new ImportExpectation { Setting = setting, Value = 1 };

        private static ImportExpectation Choice(ImportSetting setting, string name)
        {
            return new ImportExpectation { Setting = setting, Value = Math.Max(0, Array.IndexOf(ImportSettingInfo.Choices(setting), name)) };
        }
    }
}
