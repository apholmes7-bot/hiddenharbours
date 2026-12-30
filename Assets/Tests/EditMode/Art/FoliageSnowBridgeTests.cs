using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The snow bridge (<see cref="FoliageSnowBridge"/>) — what reaches the <c>_FoliageSnow</c> global the
    /// pass-4 tree shader thresholds its snow map against. The same calendar day must publish the same
    /// number every time (the snow is recomputed, never saved), the day event must publish the day it
    /// carries, publishing must not allocate, and the plate hook must pin the cover without the clock and
    /// hand it back afterwards.
    ///
    /// <para>No scene: EditMode never runs <c>OnEnable</c>, so the event path is driven through the
    /// bridge's own <c>Listen</c>/<c>StopListening</c>. The global, the clock and the config are restored
    /// after every test.</para>
    /// </summary>
    public class FoliageSnowBridgeTests
    {
        private float _savedGlobal;
        private IGameClock _savedClock;
        private GameConfig _savedConfig;

        [SetUp]
        public void SetUp()
        {
            _savedGlobal = FoliageSnowBridge.Published;
            _savedClock = GameServices.Clock;
            _savedConfig = GameServices.Config;
            GameServices.Clock = null;
            GameServices.Config = null;
            FoliageSnowBridge.ClearOverride();
        }

        [TearDown]
        public void TearDown()
        {
            FoliageSnowBridge.StopListening();
            FoliageSnowBridge.ClearOverride();
            GameServices.Clock = _savedClock;
            GameServices.Config = _savedConfig;
            Shader.SetGlobalFloat(FoliageSnowBridge.CoverageProperty, _savedGlobal);
        }

        [Test]
        public void DuskKeepsTheSnowCoolAndDaylightRestoresTheAuthoredRamp()
        {
            FoliageSnowBridge.OverrideCoverage(1f);
            var warm = new Color(.86f, .53f, .43f);
            FoliageSnowBridge.GradeSnow(warm);
            Vector4 gain = Shader.GetGlobalVector("_SnowEdgeGrade") + Vector4.one;
            Color light = Shader.GetGlobalVector("_SnowLight");
            Color drawn = light * warm.linear;
            Assert.Greater(drawn.b, drawn.r, "Snow in the open should stay cool under the dusk multiply");
            Assert.Greater(gain.z, gain.x);
            Assert.AreEqual(GameServices.FoliageSnow.SnowLight.linear.b * gain.z, light.b, .0001f);
            FoliageSnowBridge.GradeSnow(Color.white);
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_SnowEdgeGrade"));
            Assert.AreEqual((Vector4)GameServices.FoliageSnow.SnowLight.linear, Shader.GetGlobalVector("_SnowLight"));
        }

        [Test]
        public void ClearGroundDropsTheTreeGradeAndIgnoresFurtherTintChanges()
        {
            var warm = new Color(.86f, .53f, .43f);
            FoliageSnowBridge.OverrideCoverage(1f);
            FoliageSnowBridge.GradeSnow(warm);
            FoliageSnowBridge.OverrideCoverage(0f);
            FoliageSnowBridge.GradeSnow(warm);
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_SnowEdgeGrade"));
        }

        private static float Curve(Season season, int day)
            => FoliageSnowMath.ForDay(GameServices.Environment?.WorldSeed ?? 0, 1, season, day, GameConfig.DefaultDaysPerSeason, FoliageSnowSettings.Default).Cover;

        [Test]
        public void BakedMasksMatchTheSpriteGridAndImportAsLinearBytes()
        {
            var masks = Resources.LoadAll<Texture2D>("HouseSnow");
            int cumberland = 0, original = 0, hallSquare = 0, town = 0, townBytes = 0, ricePoint = 0;
            foreach (string name in new[] { "Village_stPetersTavern", "Village_ginnyWoodshed",
                         "Yard_barrelPlanter", "TavernStreet_flowerBedWall", "TavernStreet_hedge100RunEwA" })
                Assert.IsTrue(System.Array.Exists(masks, m => m.name == name), name);
            foreach (var mask in masks)
            {
                var paths = UnityEditor.AssetDatabase.FindAssets(mask.name + " t:Texture2D",
                    new[] { "Assets/_Project/Art/Sprites" });
                string path = System.Array.Find(System.Array.ConvertAll(paths, id => UnityEditor.AssetDatabase.GUIDToAssetPath(id)),
                    p => p.EndsWith("/" + mask.name + ".png", System.StringComparison.Ordinal));
                Assert.IsNotNull(path, mask.name);
                if (mask.name.StartsWith("Rpt"))
                {
                    ricePoint++;
                    Assert.That(path, Does.Contain("/RicePoint/"));
                    var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Assert.AreEqual(sprite.width, mask.width, mask.name);
                    Assert.AreEqual(sprite.height, mask.height, mask.name);
                }
                else if (mask.name.StartsWith("Cmb") || mask.name.StartsWith("Village_") || mask.name.StartsWith("Yard_") ||
                    mask.name.StartsWith("TavernStreet_") || mask.name.StartsWith("NmcCreek_creekHouse_"))
                {
                    if (mask.name.StartsWith("Cmb"))
                    {
                        Assert.That(path, Does.Contain("/Cumberland/"));
                        cumberland++;
                    }
                    else if (path.Contains("/StPeters/HallSquare/")) hallSquare++;
                    else original++;
                    var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Assert.AreEqual(sprite.width, mask.width, mask.name);
                    Assert.AreEqual(sprite.height, mask.height, mask.name);
                }
                else
                {
                    town++;
                    Assert.That(path, Does.Contain("/NineMileCreek").Or.Contain("/Sprites/NmcTown/"));
                    // The town recipe divides the complete source grid, including padding.
                    var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
                    importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                    int step = TownMaskStep(path, mask.name, w * h);
                    Assert.AreEqual((w + step - 1) / step, mask.width, mask.name);
                    Assert.AreEqual((h + step - 1) / step, mask.height, mask.name);
                    townBytes += mask.width * mask.height;
                }
                Assert.AreEqual(TextureFormat.R8, mask.format, mask.name);
                Assert.AreEqual(FilterMode.Point, mask.filterMode, mask.name);
                Assert.AreEqual(1, mask.mipmapCount, mask.name);
            }
            Assert.AreEqual(34, cumberland);
            Assert.AreEqual(15, ricePoint, "Fourteen building masks and the sand bank");
            Assert.AreEqual(58, original);
            Assert.AreEqual(82, hallSquare, "22 village sheets and 60 yard sheets in the Hall Square catalog");
            Assert.AreEqual(279, town);
            Assert.Less(townBytes + 1024 * 1024 * 2, 12000000, "R8 masks plus the RG16 bank map");
        }

        private static int TownMaskStep(string path, string name, int pixels)
        {
            if (name.StartsWith("msBlock_")) return 6;
            if (name.StartsWith("NmcWharf_") && name != "NmcWharf_cold_store") return 9;
            if (path.Contains("/NineMileCreek/Town/") || path.Contains("/Sprites/NmcTown/")) return pixels > 280000 ? 2 : 1;
            if (path.Contains("/NineMileCreek/SetPieces/") || name.StartsWith("NmcMissing_") ||
                name.StartsWith("NmcWharf_") || name.StartsWith("NmcCamp_CamperIso_") ||
                name.StartsWith("NmcCamp_comfortStation_") || name.StartsWith("NmcCamp_tennisCourt_") ||
                name == "NmcCommunityHall_exterior" || name == "NmcFishPlant_exterior") return 3;
            return pixels > 500000 ? 5 : pixels > 45000 ? 2 : 1;
        }

        [Test]
        public void Publish_WritesTheCalendarsCover_ForEveryDayOfTheYear()
        {
            for (int s = 0; s < 4; s++)
            for (int d = 1; d <= GameConfig.DefaultDaysPerSeason; d++)
            {
                FoliageSnowBridge.Publish((Season)s, d);
                Assert.AreEqual(Curve((Season)s, d), FoliageSnowBridge.Published, 0f, $"{(Season)s} day {d}");
            }
        }

        [Test]
        public void Publish_TheSameDayTwice_PublishesTheSameNumber()
        {
            FoliageSnowBridge.Publish(Season.TheTurn, 24);
            float first = FoliageSnowBridge.Published;
            FoliageSnowBridge.Publish(Season.HardWinter, 3);
            FoliageSnowBridge.Publish(Season.TheTurn, 24);
            Assert.AreEqual(first, FoliageSnowBridge.Published, 0f);
        }

        [Test]
        public void Publish_DoesNotAllocate()
        {
            FoliageSnowBridge.Publish(Season.TheTurn, 24);   // warm the statics and the property id
            Assert.That(() => { System.GC.KeepAlive(new byte[1024]); }, Is.AllocatingGCMemory(),
                "A known allocation must be detected before accepting zero allocation.");
            Assert.That(() => FoliageSnowBridge.Publish(Season.TheTurn, 25), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ADayStartedEvent_PublishesTheDayItCarries()
        {
            FoliageSnowBridge.Listen();
            EventBus.Publish(new DayStarted(25, Season.TheTurn, 1));
            Assert.AreEqual(Curve(Season.TheTurn, 25), FoliageSnowBridge.Published, 0f);

            EventBus.Publish(new DayStarted(10, Season.HighSummer, 2));
            Assert.AreEqual(0f, FoliageSnowBridge.Published, 0f, "a summer day is bare");
        }

        [Test]
        public void StopListening_LeavesTheGlobalAlone()
        {
            FoliageSnowBridge.Listen();
            EventBus.Publish(new DayStarted(5, Season.HardWinter, 1));
            FoliageSnowBridge.StopListening();
            EventBus.Publish(new DayStarted(5, Season.HighSummer, 1));
            Assert.AreEqual(1f, FoliageSnowBridge.Published, 1e-6f, "an unsubscribed bridge must not keep publishing");
        }

        [Test]
        public void WithNoClock_PublishFromClock_LeavesTheGlobalAlone()
        {
            // A sentinel, so "publishes nothing" cannot pass by writing 0. In the game the global's default
            // IS 0, so a scene with no clock draws its trees bare, as they drew before the bridge.
            Shader.SetGlobalFloat(FoliageSnowBridge.CoverageProperty, 0.37f);
            FoliageSnowBridge.PublishFromClock();
            Assert.AreEqual(0.37f, FoliageSnowBridge.Published, 0f, "with no clock the bridge must publish nothing");
        }

        [Test]
        public void TheOverride_PinsTheCover_ThroughTheDayEvents_AndClearHandsItBack()
        {
            FoliageSnowBridge.Listen();
            FoliageSnowBridge.OverrideCoverage(0.5f);
            Assert.IsTrue(FoliageSnowBridge.IsOverridden);
            Assert.AreEqual(0.5f, FoliageSnowBridge.Published, 0f);

            EventBus.Publish(new DayStarted(10, Season.HighSummer, 1));
            Assert.AreEqual(0.5f, FoliageSnowBridge.Published, 0f, "a plate's pinned cover survives the day events");

            FoliageSnowBridge.OverrideCoverage(7f);
            Assert.AreEqual(1f, FoliageSnowBridge.Published, 0f, "the pin is clamped to full cover");

            FoliageSnowBridge.ClearOverride();
            Assert.IsFalse(FoliageSnowBridge.IsOverridden);
            Assert.AreEqual(0f, FoliageSnowBridge.Published, 0f, "with no clock the global goes back to bare");
        }
    }
}
