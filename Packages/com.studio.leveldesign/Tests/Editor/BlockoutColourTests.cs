using System.Linq;
using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutPresetPagerTests
    {
        [Test]
        public void EmptyQuery_KeepsEveryPreset()
        {
            Assert.AreEqual(BlockoutPresets.All.Count, BlockoutPresetPager.Filter(BlockoutPresets.All, string.Empty).Count);
            Assert.AreEqual(BlockoutPresets.All.Count, BlockoutPresetPager.Filter(BlockoutPresets.All, null).Count);
            Assert.AreEqual(BlockoutPresets.All.Count, BlockoutPresetPager.Filter(BlockoutPresets.All, "   ").Count);
        }

        [Test]
        public void Query_MatchesNameIgnoringCase()
        {
            var result = BlockoutPresetPager.Filter(BlockoutPresets.All, "STAIRS");

            Assert.IsNotEmpty(result);
            Assert.IsTrue(result.All(p => p.Name.ToLowerInvariant().Contains("stairs")));
        }

        [Test]
        public void Query_MatchesTheGroup()
        {
            var result = BlockoutPresetPager.Filter(BlockoutPresets.All, "props");

            Assert.IsNotEmpty(result);
            Assert.IsTrue(result.All(p => p.Category == BlockoutPresets.Props));
        }

        [Test]
        public void Query_MatchesTheShape()
        {
            var result = BlockoutPresetPager.Filter(BlockoutPresets.All, "cylinder");

            Assert.IsNotEmpty(result);
            Assert.IsTrue(result.All(p => p.Shape == BlockoutShape.Cylinder));
        }

        [Test]
        public void Query_RequiresEveryWord()
        {
            var result = BlockoutPresetPager.Filter(BlockoutPresets.All, "wall window");

            Assert.IsNotEmpty(result);
            Assert.IsTrue(result.All(p => p.Name.ToLowerInvariant().Contains("window")));
            Assert.Less(result.Count, BlockoutPresetPager.Filter(BlockoutPresets.All, "wall").Count);
        }

        [Test]
        public void Query_WithoutMatches_IsEmpty()
        {
            Assert.IsEmpty(BlockoutPresetPager.Filter(BlockoutPresets.All, "spaceship"));
        }

        [Test]
        public void PageCount_RoundsUpAndNeverDropsBelowOne()
        {
            Assert.AreEqual(1, BlockoutPresetPager.PageCount(0));
            Assert.AreEqual(1, BlockoutPresetPager.PageCount(12));
            Assert.AreEqual(2, BlockoutPresetPager.PageCount(13));
            Assert.AreEqual(5, BlockoutPresetPager.PageCount(52));
        }

        [Test]
        public void PageCount_RejectsAnEmptyPageSize()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => BlockoutPresetPager.PageCount(10, 0));
        }

        [Test]
        public void ClampPage_StaysInRange()
        {
            Assert.AreEqual(0, BlockoutPresetPager.ClampPage(-3, 30));
            Assert.AreEqual(2, BlockoutPresetPager.ClampPage(9, 30));
            Assert.AreEqual(0, BlockoutPresetPager.ClampPage(4, 0));
        }

        [Test]
        public void Page_ReturnsAFullPageThenTheRemainder()
        {
            var items = Enumerable.Range(0, 30).ToList();

            Assert.AreEqual(12, BlockoutPresetPager.Page(items, 0).Count);
            Assert.AreEqual(12, BlockoutPresetPager.Page(items, 1).Count);
            CollectionAssert.AreEqual(Enumerable.Range(24, 6), BlockoutPresetPager.Page(items, 2));
            CollectionAssert.AreEqual(Enumerable.Range(24, 6), BlockoutPresetPager.Page(items, 99));
        }

        [Test]
        public void TheCatalogue_NeedsMoreThanOnePage_AndHasNoEmptyGroup()
        {
            Assert.Greater(BlockoutPresets.All.Count, BlockoutPresetPager.DefaultPageSize);
            foreach (var category in new[]
                     {
                         BlockoutPresets.Structure, BlockoutPresets.Openings, BlockoutPresets.Circulation,
                         BlockoutPresets.Cover, BlockoutPresets.Props, BlockoutPresets.Volumes,
                     })
            {
                Assert.IsTrue(BlockoutPresets.All.Any(p => p.Category == category), category);
            }
        }
    }

    public sealed class BlockoutColourTests
    {
        private GameObject _gameObject;

        [SetUp]
        public void SetUp()
        {
            BlockoutColorState.Reset();
            _gameObject = new GameObject("Blockout colour test", typeof(BlockoutPiece));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            BlockoutColorState.Reset();
        }

        [Test]
        public void EveryRole_SharesTheBaseGrey()
        {
            var settings = BlockoutSettings.instance;
            foreach (BlockoutRole role in System.Enum.GetValues(typeof(BlockoutRole)))
            {
                var colour = settings.GetRoleColor(role);

                Assert.AreEqual(settings.BaseColor.r, colour.r, 0.0001f, role.ToString());
                Assert.AreEqual(settings.BaseColor.g, colour.g, 0.0001f, role.ToString());
                Assert.AreEqual(settings.BaseColor.b, colour.b, 0.0001f, role.ToString());
            }
        }

        [Test]
        public void OnlyVolumes_AreSeeThrough()
        {
            var settings = BlockoutSettings.instance;

            Assert.AreEqual(settings.VolumeOpacity, settings.GetRoleColor(BlockoutRole.Zone).a, 0.0001f);
            Assert.AreEqual(settings.VolumeOpacity, settings.GetRoleColor(BlockoutRole.Trigger).a, 0.0001f);
            Assert.AreEqual(1f, settings.GetRoleColor(BlockoutRole.Interactive).a, 0.0001f);
        }

        [Test]
        public void DefaultPalette_IsWideOpaqueAndUnique()
        {
            var palette = BlockoutSettings.DefaultPalette();

            Assert.GreaterOrEqual(palette.Count, 20);
            Assert.AreEqual(palette.Count, palette.Select(entry => entry.Name).Distinct().Count());
            Assert.IsTrue(palette.All(entry => entry.Color.a == 1f));
        }

        [Test]
        public void WorkingColour_StartsAsTheBaseGrey()
        {
            Assert.IsTrue(BlockoutColorState.IsBase(BlockoutColorState.Current));
        }

        [Test]
        public void SettingAColour_ChangesTheWorkingColourAndNotifies()
        {
            var notified = 0;
            void Handler() => notified++;
            BlockoutColorState.Changed += Handler;
            try
            {
                BlockoutColorState.Set(new Color(0.9f, 0.1f, 0.1f, 0.3f));

                Assert.AreEqual(1, notified);
                Assert.IsFalse(BlockoutColorState.IsBase(BlockoutColorState.Current));
                Assert.AreEqual(0.9f, BlockoutColorState.Current.r, 0.01f);
                Assert.AreEqual(1f, BlockoutColorState.Current.a, 0.0001f);
            }
            finally
            {
                BlockoutColorState.Changed -= Handler;
            }
        }

        [Test]
        public void SettingTheBaseGrey_ClearsTheWorkingColour()
        {
            BlockoutColorState.Set(Color.red);

            BlockoutColorState.Set(BlockoutSettings.instance.BaseColor);

            Assert.IsTrue(BlockoutColorState.IsBase(BlockoutColorState.Current));
        }

        [Test]
        public void ANewPiece_FollowsTheBaseGrey()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.Role = BlockoutRole.Wall;

            Assert.AreEqual(BlockoutSettings.instance.BaseColor.g, BlockoutStyler.ResolveColor(piece).g, 0.0001f);
            Assert.IsFalse(piece.UseCustomColor);
        }

        [Test]
        public void ACustomColour_WinsOverTheBase()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.SetCustomColor(new Color(0.2f, 0.4f, 0.8f, 1f));

            var colour = BlockoutStyler.ResolveColor(piece);

            Assert.AreEqual(0.4f, colour.g, 0.0001f);
            Assert.AreEqual(1f, colour.a, 0.0001f);
        }

        [Test]
        public void ACustomColourOnAZone_StaysSeeThrough()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.Role = BlockoutRole.Zone;
            piece.SetCustomColor(Color.red);

            Assert.AreEqual(BlockoutSettings.instance.VolumeOpacity, BlockoutStyler.ResolveColor(piece).a, 0.0001f);
        }
    }
}
