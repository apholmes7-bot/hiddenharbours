using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The hulls' own dashes as data, and the tiller card's arithmetic: the index finds one dash a
    /// hull, every lean stands on the clamp, the handle swings against the turn, and the demo carries one.</summary>
    public class HelmOwnTillerTests
    {
        private const string DoryTiller = "helm_piece.dory_tiller", PuntTiller = "helm_piece.punt_tiller";
        private const string Folder = "Assets/_Project/Data/Resources/Boats/HelmDashes/";

        private static readonly (string hull, string tiller)[] Boats =
        {
            ("boat.dory_outboard", DoryTiller), ("boat.oyster_skiff", DoryTiller),
            ("boat.punt", PuntTiller), ("boat.punt_upgraded", PuntTiller), ("boat.lease_scow", PuntTiller),
        };

        private static readonly Vector2Int[] Screens =
        {
            new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440), new Vector2Int(3440, 1440), new Vector2Int(3840, 2160),
        };

        [SetUp]
        public void SetUp() => HelmDashLibrary.ResetIndex();

        /// <summary>Every dash the game ships that draws a tiller card.</summary>
        public static IEnumerable<HelmDashDef> OwnCards()
            => Resources.LoadAll<HelmDashDef>(HelmDashLibrary.ResourcesFolder).Where(d => d.HasTillerCard);

        /// <summary>What a hull's own card covers with nothing under it to step aside for.</summary>
        public static HelmFootprintArea Footprint(HelmDashDef dash, GameConfig cfg, Vector2Int s)
            => HelmOverlayHost.FootprintOf(HelmOverlayHost.HelmCardKind.Tiller,
                HelmOverlayLayout.OwnCardRect(dash.CardSize, HelmBandLayout.K(s.y), cfg.HelmOverlay, s.x), s.y);

        // ---- the data --------------------------------------------------------------------------------

        [Test]
        public void TheFiveOutboardBoats_EachFindTheirOwnDash_AndTheirOwnTiller()
        {
            foreach ((string hull, string tiller) in Boats)
            {
                HelmDashDef dash = HelmDashLibrary.Load(hull);
                Assert.IsNotNull(dash, hull);
                Assert.IsTrue(dash.HasTillerCard, hull);
                Assert.AreEqual(tiller, dash.Tiller.Id, hull);
                Assert.AreEqual("helm_piece.gear", dash.Gear.Id, hull + ": the arm has no lit gear sign");
            }
            Assert.IsNull(HelmDashLibrary.Load("boat.dory"), "the rowed dory has no dash");
            Assert.IsNull(HelmDashLibrary.Load(""), "no hull, no dash");
        }

        [Test]
        public void EveryDashInTheFolder_IsInTheIndex_ForExactlyTheHullsItNames()
        {
            var seen = new HashSet<string>();
            HelmDashDef[] all = Resources.LoadAll<HelmDashDef>(HelmDashLibrary.ResourcesFolder);
            Assert.AreEqual(Boats.Length, all.Sum(d => d.HullIds.Length));
            foreach (HelmDashDef dash in all)
                foreach (string hull in dash.HullIds)
                {
                    Assert.IsTrue(seen.Add(hull), hull + " wears two dashes");
                    Assert.AreEqual(dash.name, HelmDashLibrary.NameFor(hull), hull);
                }
        }

        [Test]
        public void TheIndex_SkipsNotes_AndRefusesAHullNamedTwice()
        {
            Dictionary<string, string> index = HelmDashLibrary.Parse("# note\r\n\r\nboat.a DashA\r\nboat.b DashB\n");
            CollectionAssert.AreEquivalent(new[] { "boat.a", "boat.b" }, index.Keys);
            Assert.AreEqual("DashA", index["boat.a"]);
            Assert.Throws<ArgumentException>(() => HelmDashLibrary.Parse("boat.a DashA\nboat.a DashB"));
            Assert.Throws<FormatException>(() => HelmDashLibrary.Parse("boat.a"));
        }

        [TestCase("index.txt", false)]
        [TestCase("HelmDashOutboardDory.asset", false)]
        [TestCase("HelmDashPunt.asset", true)]
        [TestCase("HelmDashMusselBoat.asset", true)]
        public void TheDemo_PacksTheIndexAndTheOutboardDorysDashAlone(string file, bool excluded)
        {
            Type policy = Type.GetType("HiddenHarbours.Tools.Editor.DemoPayload, HiddenHarbours.Tools.Editor", true);
            Assert.AreEqual(excluded, policy.GetMethod("Excluded", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { Folder + file }), file);
        }

        // ---- the card --------------------------------------------------------------------------------

        [Test]
        public void TheHandle_SwingsAgainstTheTurn_AsTheSharedCardsDoes()
        {
            Assert.AreEqual(0, HelmTillerCard.LeanFrame(1f, 9), "helm to starboard: the handle hard to port");
            Assert.AreEqual(4, HelmTillerCard.LeanFrame(0f, 9), "amidships: upright");
            Assert.AreEqual(8, HelmTillerCard.LeanFrame(-1f, 9), "helm to port: the handle hard to starboard");
            Assert.AreEqual(8, HelmTillerCard.LeanFrame(-3f, 9), "never past the last lean");
            // Unity's Z turns the handle's tip to port when it is positive.
            Assert.Greater(HelmOverlayLayout.TillerHandleAngleZDeg(1f), 0f);
            foreach (HelmDashDef dash in OwnCards())
            {
                HelmPiecePart arm = dash.Tiller.Parts[dash.Tiller.PartIndex(HelmDashDef.ArmPart)];
                Assert.Greater(arm.PivotEach[0].x, arm.Cell.x / 2, dash.Id + ": frame 0's arm lies to port of its clamp");
                Assert.Less(arm.PivotEach[8].x, arm.Cell.x / 2, dash.Id + ": frame 8's to starboard");
            }
        }

        [Test]
        public void EveryLean_StaysOnTheCard_ClearOfTheGearLamps()
        {
            foreach (HelmDashDef dash in OwnCards())
            {
                HelmPiecePart arm = dash.Tiller.Parts[dash.Tiller.PartIndex(HelmDashDef.ArmPart)];
                Assert.AreEqual(9, arm.Frames, dash.Id);
                var gear = new RectInt(dash.GearAt, dash.Gear.Size);
                Assert.IsTrue(gear.xMin >= 0 && gear.yMin >= 0 && gear.xMax <= dash.CardSize.x && gear.yMax <= dash.CardSize.y,
                              dash.Id + ": the gear lamps are on the card");
                for (int i = 0; i < arm.Frames; i++)
                {
                    Vector2Int at = dash.Clamp - arm.PivotEach[i];
                    Assert.IsTrue(at.x >= 0 && at.y >= 0 && at.x + arm.Cell.x <= dash.CardSize.x, $"{dash.Id} lean {i}");
                    Assert.IsTrue(at.x >= gear.xMax || at.x + arm.Cell.x <= gear.xMin, $"{dash.Id} lean {i}: over the gear lamps");
                }
            }
        }

        [Test]
        public void TheThrottleSteps_AndTheGearLamp_FollowTheDrive()
        {
            Assert.AreEqual(0, HelmTillerCard.LitSteps(0f, 8));
            Assert.AreEqual(4, HelmTillerCard.LitSteps(0.5f, 8));
            Assert.AreEqual(8, HelmTillerCard.LitSteps(-1f, 8), "astern lights them too");
            Assert.AreEqual(0, HelmTillerCard.GearFrame(0.1f), "ahead");
            Assert.AreEqual(1, HelmTillerCard.GearFrame(0f), "neutral");
            Assert.AreEqual(2, HelmTillerCard.GearFrame(-0.1f), "astern");
        }

        [Test]
        public void TheFuelTank_StandsOnTheCard_ClearOfTheGearLamps_AndItsNeedleReadsTheLitres()
        {
            Assert.AreEqual(0, HelmTillerCard.FuelFrameFor(0f, 9), "empty");
            Assert.AreEqual(4, HelmTillerCard.FuelFrameFor(0.5f, 9), "half");
            Assert.AreEqual(8, HelmTillerCard.FuelFrameFor(1f, 9), "full");
            foreach (HelmDashDef dash in OwnCards())
            {
                Assert.AreEqual("helm_piece.portable_tank", dash.FuelTank.Id, dash.Id);
                var tank = new RectInt(dash.FuelTankAt, dash.FuelTank.Size);
                Assert.IsTrue(tank.xMin >= 0 && tank.yMin >= 0 && tank.xMax <= dash.CardSize.x && tank.yMax <= dash.CardSize.y, dash.Id);
                Assert.IsFalse(tank.Overlaps(new RectInt(dash.GearAt, dash.Gear.Size)), dash.Id);
            }
        }

        [Test]
        public void TheOwnCard_IsCentredOnWholePixels_AndStepsAsideWhole()
        {
            GameConfig cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var size = new Vector2Int(384, 256);
            foreach (Vector2Int s in Screens)
            {
                int k = HelmBandLayout.K(s.y);
                Rect card = HelmOverlayLayout.OwnCardRect(size, k, cfg.HelmOverlay, s.x);
                Assert.AreEqual(new Rect((s.x - 384 * k) / 2, 0f, 384 * k, 256 * k), card, $"{s}");

                var far = new Rect(card.x, card.yMax, card.width, 50f);
                Assert.AreEqual(card, HelmOverlayLayout.ClearHullWhole(card, far, s.x), "a boat above it moves nothing");
                foreach (float lies in new[] { 0.35f, 0.5f, 0.65f })
                {
                    var hull = new Rect(s.x * lies - 60f * k, 100f, 120f * k, 300f);
                    Rect moved = HelmOverlayLayout.ClearHullWhole(card, hull, s.x);
                    Assert.IsFalse(moved.Overlaps(hull), $"{s}, boat at {lies}: clear of her");
                    Assert.AreEqual(card.size, moved.size, "its pixels stay whole");
                    Assert.IsTrue(moved.xMin >= 0f && moved.xMax <= s.x, "on the screen");
                }
            }
        }
    }
}