using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.AssetValidator.Tests
{
    public sealed class ReferenceScannerTests
    {
        private const string Existing = "0123456789abcdef0123456789abcdef";
        private const string Gone = "fedcba9876543210fedcba9876543210";

        private static ReferenceScanResult Scan(string yaml)
        {
            return ReferenceScanner.Scan(yaml, guid => guid == Existing);
        }

        [Test]
        public void Scan_ExistingReferences_AreFine()
        {
            var result = Scan("m_Texture: {fileID: 2800000, guid: " + Existing + ", type: 3}");

            Assert.IsEmpty(result.MissingGuids);
            Assert.AreEqual(0, result.MissingScriptCount);
        }

        [Test]
        public void Scan_UnknownGuid_IsReportedOnce()
        {
            var yaml = "a: {guid: " + Gone + ", type: 3}\nb: {guid: " + Gone + ", type: 3}";

            CollectionAssert.AreEqual(new[] { Gone }, Scan(yaml).MissingGuids);
        }

        [Test]
        public void Scan_BuiltInResourceGuids_AreIgnored()
        {
            var yaml = "a: {fileID: 10303, guid: 0000000000000000f000000000000000, type: 0}\n" +
                       "b: {fileID: 7, guid: 0000000000000000e000000000000000, type: 0}";

            Assert.IsEmpty(Scan(yaml).MissingGuids);
        }

        [Test]
        public void Scan_MissingScript_IsCounted()
        {
            var yaml = "m_Script: {fileID: 0}\nm_Script: {fileID: 11500000, guid: " + Existing + ", type: 3}\nm_Script: {fileID: 0}";

            Assert.AreEqual(2, Scan(yaml).MissingScriptCount);
        }

        [TestCase(".prefab", true)]
        [TestCase(".UNITY", true)]
        [TestCase(".mat", true)]
        [TestCase(".asset", true)]
        [TestCase(".png", false)]
        [TestCase(".cs", false)]
        [TestCase("", false)]
        public void IsScannableExtension_CoversTextSerializedAssets(string extension, bool expected)
        {
            Assert.AreEqual(expected, ReferenceScanner.IsScannableExtension(extension));
        }

        [Test]
        public void AssetKinds_AreDecidedFromTheExtension()
        {
            Assert.AreEqual(AssetKind.Texture, AssetKinds.FromExtension(".PNG"));
            Assert.AreEqual(AssetKind.Material, AssetKinds.FromExtension(".mat"));
            Assert.AreEqual(AssetKind.Model, AssetKinds.FromExtension(".fbx"));
            Assert.AreEqual(AssetKind.Other, AssetKinds.FromExtension(".cs"));
            Assert.AreEqual(AssetKind.Other, AssetKinds.FromExtension(null));
        }
    }
}
