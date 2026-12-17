using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.AssetValidator.Tests
{
    public sealed class ImportTemplateTests
    {
        private static ImportExpectation Expect(ImportSetting setting, int value)
        {
            return new ImportExpectation { Setting = setting, Value = value };
        }

        private static ImportTemplate Template(string name, string folder, AssetKind kind, params ImportExpectation[] expectations)
        {
            return new ImportTemplate { Name = name, Folder = folder, Kind = kind, Expectations = expectations.ToList() };
        }

        private static AssetValidatorRules RulesWith(params ImportTemplate[] templates)
        {
            return new AssetValidatorRules(
                new KeyValuePair<AssetKind, string>[0],
                false,
                4096,
                true,
                true,
                new[] { "_Project" },
                new string[0],
                templates);
        }

        private static ValidatorAsset Texture(string path, ImportSnapshot import, TextureData data = null)
        {
            return new ValidatorAsset(path, System.IO.Path.GetFileNameWithoutExtension(path), ".png", AssetKind.Texture)
            {
                Import = import,
                Texture = data,
            };
        }

        private static List<AssetIssue> Evaluate(ValidatorAsset asset, AssetValidatorRules rules)
        {
            var issues = new List<AssetIssue>();
            AssetRuleSet.Evaluate(asset, rules, issues);
            return issues;
        }

        // ---- Values ----

        [Test]
        public void IsValid_AcceptsOnlyThePossibleValues()
        {
            Assert.IsTrue(ImportSettingInfo.IsValid(ImportSetting.TextureMipmaps, 0));
            Assert.IsTrue(ImportSettingInfo.IsValid(ImportSetting.TextureMipmaps, 1));
            Assert.IsFalse(ImportSettingInfo.IsValid(ImportSetting.TextureMipmaps, 2));
            Assert.IsFalse(ImportSettingInfo.IsValid(ImportSetting.TextureType, -1));
            Assert.IsTrue(ImportSettingInfo.IsValid(ImportSetting.AudioCompressionFormat, 2));
            Assert.IsFalse(ImportSettingInfo.IsValid(ImportSetting.AudioCompressionFormat, 3));
            Assert.IsFalse(ImportSettingInfo.IsValid((ImportSetting)999, 0));
        }

        [TestCase(32, true)]
        [TestCase(1024, true)]
        [TestCase(16384, true)]
        [TestCase(16, false)]
        [TestCase(1000, false)]
        [TestCase(32768, false)]
        [TestCase(0, false)]
        public void TextureMaxSize_MustBeAPowerOfTwoInRange(int size, bool valid)
        {
            Assert.AreEqual(valid, ImportSettingInfo.IsValid(ImportSetting.TextureMaxSize, size));
        }

        [Test]
        public void FormatValue_UsesTheNames()
        {
            Assert.AreEqual("Sprite", ImportSettingInfo.FormatValue(ImportSetting.TextureType, 2));
            Assert.AreEqual("On", ImportSettingInfo.FormatValue(ImportSetting.AudioForceToMono, 1));
            Assert.AreEqual("2048", ImportSettingInfo.FormatValue(ImportSetting.TextureMaxSize, 2048));
            Assert.AreEqual("77", ImportSettingInfo.FormatValue(ImportSetting.TextureType, 77));
        }

        [Test]
        public void EverySetting_HasALabelAndAKind()
        {
            foreach (ImportSetting setting in System.Enum.GetValues(typeof(ImportSetting)))
            {
                Assert.IsNotEmpty(ImportSettingInfo.LabelOf(setting), setting.ToString());
                Assert.AreNotEqual(AssetKind.Other, ImportSettingInfo.KindOf(setting), setting.ToString());
                if (ImportSettingInfo.ValueKindOf(setting) != ImportValueKind.Size)
                {
                    Assert.IsNotEmpty(ImportSettingInfo.Choices(setting), setting.ToString());
                }
            }
        }

        [Test]
        public void EveryChoiceList_HasAsManyNamesAsUnityValues()
        {
            foreach (ImportSetting setting in System.Enum.GetValues(typeof(ImportSetting)))
            {
                var unityValues = UnityImportSettings.UnityValueCount(setting);
                if (unityValues >= 0)
                {
                    Assert.AreEqual(ImportSettingInfo.Choices(setting).Length, unityValues, setting.ToString());
                }
            }
        }

        // ---- Finding the template ----

        [Test]
        public void Find_PicksTheMostSpecificFolder()
        {
            var general = Template("general", "Assets/_Project/Art", AssetKind.Texture);
            var specific = Template("specific", "Assets/_Project/Art/Textures/UI", AssetKind.Texture);

            var found = ImportTemplateRules.Find(new[] { general, specific }, "Assets/_Project/Art/Textures/UI/a.png", AssetKind.Texture);

            Assert.AreSame(specific, found);
        }

        [Test]
        public void Find_RequiresTheSameKind_AndAFolderBoundary()
        {
            var textures = Template("textures", "Assets/_Project/Art", AssetKind.Texture);
            var templates = new[] { textures };

            Assert.IsNull(ImportTemplateRules.Find(templates, "Assets/_Project/Art/a.fbx", AssetKind.Model));
            Assert.IsNull(ImportTemplateRules.Find(templates, "Assets/_Project/ArtExtra/a.png", AssetKind.Texture));
            Assert.IsNull(ImportTemplateRules.Find(templates, "Assets/_Project/a.png", AssetKind.Texture));
        }

        [Test]
        public void Find_IgnoresCaseAndAcceptsAFolderWithoutAssets()
        {
            var template = Template("t", "_project\\Art\\", AssetKind.Texture);

            Assert.AreSame(template, ImportTemplateRules.Find(new[] { template }, "Assets/_Project/Art/a.png", AssetKind.Texture));
        }

        [Test]
        public void Find_WithNoTemplates_ReturnsNull()
        {
            Assert.IsNull(ImportTemplateRules.Find(null, "Assets/a.png", AssetKind.Texture));
            Assert.IsNull(ImportTemplateRules.Find(new ImportTemplate[] { null }, "Assets/a.png", AssetKind.Texture));
        }

        [Test]
        public void TryGetExpected_LastEntryWins_AndIgnoresInvalidOnes()
        {
            var template = Template(
                "t",
                "Assets/x",
                AssetKind.Texture,
                Expect(ImportSetting.TextureMipmaps, 1),
                Expect(ImportSetting.TextureMipmaps, 0),
                Expect(ImportSetting.TextureType, 99),
                Expect(ImportSetting.ModelReadable, 0));

            Assert.IsTrue(template.TryGetExpected(ImportSetting.TextureMipmaps, out var mipmaps));
            Assert.AreEqual(0, mipmaps);
            Assert.IsFalse(template.TryGetExpected(ImportSetting.TextureType, out _), "invalid value");
            Assert.IsFalse(template.TryGetExpected(ImportSetting.ModelReadable, out _), "belongs to another kind");
            Assert.IsFalse(template.TryGetExpected(ImportSetting.TextureSrgb, out _), "not required");
        }

        // ---- Evaluating ----

        [Test]
        public void Evaluate_ReportsEachDifference_WithAFix()
        {
            var rules = RulesWith(Template(
                "UI sprites",
                "Assets/_Project/UI",
                AssetKind.Texture,
                Expect(ImportSetting.TextureType, 2),
                Expect(ImportSetting.TextureMipmaps, 0)));
            var import = new ImportSnapshot().Set(ImportSetting.TextureType, 0).Set(ImportSetting.TextureMipmaps, true);

            var issues = Evaluate(Texture("Assets/_Project/UI/icon.png", import), rules).Where(i => i.RuleId == ImportTemplateRules.RuleImportTemplate).ToList();

            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues.All(i => i.IsFixable && i.Fix.Kind == AssetFixKind.SetImportSetting));
            var type = issues.Single(i => i.Fix.Setting == ImportSetting.TextureType);
            Assert.AreEqual(2, type.Fix.Value);
            StringAssert.Contains("Default", type.Message);
            StringAssert.Contains("Sprite", type.Message);
            StringAssert.Contains("UI sprites", type.Message);
        }

        [Test]
        public void Evaluate_WhenEverythingMatches_ReportsNothing()
        {
            var rules = RulesWith(Template("t", "Assets/_Project", AssetKind.Texture, Expect(ImportSetting.TextureMipmaps, 0)));
            var import = new ImportSnapshot().Set(ImportSetting.TextureMipmaps, false);

            Assert.IsEmpty(Evaluate(Texture("Assets/_Project/a.png", import), rules).Where(i => i.RuleId == ImportTemplateRules.RuleImportTemplate));
        }

        [Test]
        public void Evaluate_WithoutASnapshotOrASettingInIt_ReportsNothing()
        {
            var rules = RulesWith(Template("t", "Assets/_Project", AssetKind.Texture, Expect(ImportSetting.TextureMipmaps, 0)));

            Assert.IsEmpty(Evaluate(Texture("Assets/_Project/a.png", null), rules));
            Assert.IsEmpty(Evaluate(Texture("Assets/_Project/a.png", new ImportSnapshot()), rules));
        }

        [Test]
        public void Evaluate_OutsideTheFolder_ReportsNothing()
        {
            var rules = RulesWith(Template("t", "Assets/_Project/UI", AssetKind.Texture, Expect(ImportSetting.TextureMipmaps, 0)));
            var import = new ImportSnapshot().Set(ImportSetting.TextureMipmaps, true);

            Assert.IsEmpty(Evaluate(Texture("Assets/_Project/Art/a.png", import), rules));
        }

        [Test]
        public void TemplateRequirement_ReplacesTheGeneralRuleForTheSameSetting()
        {
            var data = new TextureData(8192, false, false, false);
            var import = new ImportSnapshot().Set(ImportSetting.TextureMaxSize, 8192);
            var withoutTemplate = Evaluate(Texture("Assets/_Project/a.png", import, data), RulesWith());
            var withTemplate = Evaluate(
                Texture("Assets/_Project/a.png", import, data),
                RulesWith(Template("hero", "Assets/_Project", AssetKind.Texture, Expect(ImportSetting.TextureMaxSize, 8192))));

            Assert.IsTrue(withoutTemplate.Any(i => i.RuleId == AssetRuleSet.RuleTextureMaxSize), "the general limit flags it");
            Assert.IsFalse(withTemplate.Any(i => i.RuleId == AssetRuleSet.RuleTextureMaxSize), "the template allows it");
            Assert.IsEmpty(withTemplate.Where(i => i.RuleId == ImportTemplateRules.RuleImportTemplate));
        }

        [Test]
        public void ModelReadWrite_IsReplacedByTheTemplateToo()
        {
            var model = new ValidatorAsset("Assets/_Project/rock.fbx", "rock", ".fbx", AssetKind.Model)
            {
                Model = new ModelData(true),
                Import = new ImportSnapshot().Set(ImportSetting.ModelReadable, true),
            };
            var rules = RulesWith(Template("models", "Assets/_Project", AssetKind.Model, Expect(ImportSetting.ModelReadable, 0)));

            var issues = Evaluate(model, rules);

            Assert.IsFalse(issues.Any(i => i.RuleId == AssetRuleSet.RuleModelReadWrite));
            Assert.AreEqual(1, issues.Count(i => i.RuleId == ImportTemplateRules.RuleImportTemplate));
        }

        [Test]
        public void Examples_AreValid_AndFollowTheStandardFolders()
        {
            var examples = ImportTemplateRules.Examples();

            Assert.AreEqual(3, examples.Count);
            foreach (var example in examples)
            {
                StringAssert.StartsWith("Assets/_Project/", example.Folder);
                Assert.IsNotEmpty(example.Expectations);
                foreach (var expectation in example.Expectations)
                {
                    Assert.IsTrue(ImportSettingInfo.IsValid(expectation.Setting, expectation.Value), example.Name + ": " + expectation.Setting);
                    Assert.AreEqual(example.Kind, ImportSettingInfo.KindOf(expectation.Setting), example.Name);
                }
            }
        }

        [Test]
        public void ImportSnapshot_StoresAndReplacesValues()
        {
            var snapshot = new ImportSnapshot().Set(ImportSetting.TextureMipmaps, true).Set(ImportSetting.TextureMipmaps, false);

            Assert.IsTrue(snapshot.TryGet(ImportSetting.TextureMipmaps, out var value));
            Assert.AreEqual(0, value);
            Assert.IsFalse(snapshot.TryGet(ImportSetting.TextureSrgb, out _));
            Assert.AreEqual(1, snapshot.Count);
        }

        // ---- Fixing ----

        private sealed class RecordingOperations : IAssetFixOperations
        {
            public readonly List<string> Log = new List<string>();
            public bool Succeeds = true;

            public string Rename(string assetPath, string newName) => string.Empty;

            public bool SetTextureMaxSize(string assetPath, int size) => true;

            public bool SetTextureCompressed(string assetPath) => true;

            public bool SetImportSettings(string assetPath, IReadOnlyList<KeyValuePair<ImportSetting, int>> settings)
            {
                Log.Add(assetPath + ":" + string.Join(",", settings.Select(s => s.Key + "=" + s.Value)));
                return Succeeds;
            }
        }

        private static AssetIssue ImportIssue(string path, ImportSetting setting, int value)
        {
            return new AssetIssue(path, ImportTemplateRules.RuleImportTemplate, IssueSeverity.Warning, "m", AssetFix.SetImportSetting(setting, value));
        }

        [Test]
        public void Fixer_ImportsEachAssetOnce_WithAllItsSettings()
        {
            var operations = new RecordingOperations();
            var result = AssetFixer.Apply(
                new[]
                {
                    ImportIssue("Assets/a.png", ImportSetting.TextureType, 2),
                    ImportIssue("Assets/b.png", ImportSetting.TextureMipmaps, 0),
                    ImportIssue("Assets/a.png", ImportSetting.TextureMipmaps, 0),
                    ImportIssue("Assets/a.png", ImportSetting.TextureType, 2),
                },
                operations);

            CollectionAssert.AreEqual(
                new[] { "Assets/a.png:TextureType=2,TextureMipmaps=0", "Assets/b.png:TextureMipmaps=0" },
                operations.Log);
            Assert.AreEqual(3, result.Applied);
            Assert.IsEmpty(result.Errors);
        }

        [Test]
        public void Fixer_WhenTheImportFails_ReportsOneError()
        {
            var operations = new RecordingOperations { Succeeds = false };

            var result = AssetFixer.Apply(new[] { ImportIssue("Assets/a.png", ImportSetting.TextureType, 2) }, operations);

            Assert.AreEqual(0, result.Applied);
            Assert.AreEqual(1, result.Errors.Count);
        }
    }
}
