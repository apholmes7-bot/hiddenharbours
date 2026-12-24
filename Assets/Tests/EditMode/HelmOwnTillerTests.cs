using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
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
        private const string DoryTiller = "helm_piece.dory_tiller_card", PuntTiller = "helm_piece.punt_tiller_card";
        private const string Folder = "Assets/_Project/Data/Resources/Boats/HelmDashes/";

        private static readonly (string hull, string tiller)[] Boats =
        {
            ("boat.dory_outboard", DoryTiller), ("boat.oyster_skiff", DoryTiller),
            ("boat.punt", PuntTiller), ("boat.punt_upgraded", PuntTiller), ("boat.lease_scow", PuntTiller),
        };

        private static readonly Vector2Int[] Screens =
        {
            new Vector2Int(844, 390), new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1920, 1080),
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
        public void EachOutboardBoat_HasHerOwnSternBehindTheTiller_WithHerTrimOverIt()
        {
            var sterns = new HashSet<Texture2D>();
            foreach ((string hull, _) in Boats)
            {
                HelmDashDef dash = HelmDashLibrary.Load(hull);
                foreach (HelmDashPicture p in new[] { dash.Stern, dash.SternTrim })
                {
                    Assert.IsTrue(p.IsSet, hull);
                    Assert.IsTrue(sterns.Add(p.Sheet), hull + ": a picture no other boat wears");
                    Assert.IsTrue(p.At.x >= 0 && p.At.x + p.Cell.x <= dash.CardSize.x && p.At.y + p.Cell.y <= dash.CardSize.y, hull + ": on the card");
                    Assert.AreEqual(p.Cell.x, p.Sheet.width, hull);
                    Assert.GreaterOrEqual(p.Sheet.height, 2 * p.Cell.y, hull + ": a day row and a night row");
                    Assert.IsFalse(p.Sheet.isReadable, hull + ": held once, not twice");
                }
                var stern = new RectInt(dash.Stern.At, dash.Stern.Cell);
                Assert.IsTrue(stern.Contains(dash.SternTrim.At), hull + ": the trim lies on the stern");
                Assert.AreEqual(dash.CardSize.y, stern.yMax, hull + ": the stern stands on the card's foot");
            }
        }

        [Test]
        public void EveryDashInTheFolder_IsInTheIndex_ForExactlyTheHullsItNames()
        {
            var seen = new HashSet<string>();
            HelmDashDef[] all = Resources.LoadAll<HelmDashDef>(HelmDashLibrary.ResourcesFolder);
            Assert.AreEqual(Boats.Length + HelmOwnDashTests.OwnStrips, all.Sum(d => d.HullIds.Length));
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
        public void TheCardsTiller_IsTheArtsOwn_LessWhatTheCardNeverDraws()
        {
            foreach (string name in new[] { "DoryTiller", "PuntTiller" })
            {
                HelmPieceDef art = Piece("HelmPieces/HelmPiece" + name), card = Piece("HelmDashPieces/HelmPiece" + name + "Card");
                Assert.AreEqual(art.Id + "_card", card.Id);
                Assert.AreEqual(art.Size, card.Size, name);
                Assert.IsTrue(card.Body == null && card.Overlay == null, name + ": no body, no overlay");
                CollectionAssert.AreEqual(new[] { HelmDashDef.ArmPart, HelmDashDef.ThrottlePart, HelmDashDef.RunLampsPart },
                                          card.Parts.Select(p => p.Name).ToArray(), name + ": and no broken arm");
                foreach (HelmPiecePart part in card.Parts)
                {
                    HelmPiecePart from = art.Parts[art.PartIndex(part.Name)];
                    Assert.AreSame(from.Sheet, part.Sheet, name + "/" + part.Name);
                    Assert.AreEqual(JsonUtility.ToJson(from), JsonUtility.ToJson(part), name + "/" + part.Name + ": the art's own frame table");
                }
            }
            foreach (HelmDashDef dash in OwnCards())
            {
                var sheets = new HashSet<UnityEngine.Object>();
                HelmDashLibrary.OwnArt(dash, sheets);
                foreach (HelmPieceDef piece in new[] { dash.Tiller, dash.FuelTank })
                    foreach (HelmPiecePart part in piece.Parts)
                        Assert.IsFalse(part.Sheet.isReadable, dash.Id + "/" + part.Sheet.name + ": held once, not twice");
                long bytes = sheets.OfType<Texture2D>().Sum(t => (long)t.width * t.height * 4 * (t.isReadable ? 2 : 1));
                Debug.Log("[own card] " + dash.Id + ": " + (bytes / 1048576f).ToString("0.00") + " MB in " + sheets.OfType<Texture2D>().Count() + " sheets");
            }
        }

        private static HelmPieceDef Piece(string file)
        {
            var piece = UnityEditor.AssetDatabase.LoadAssetAtPath<HelmPieceDef>("Assets/_Project/Data/Boats/" + file + ".asset");
            Assert.IsNotNull(piece, file);
            return piece;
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
            GameConfig cfg = Config();
            foreach (HelmDashDef dash in OwnCards())
            {
                TillerCardShape shape = TillerCardShape.Of(dash);
                foreach (Vector2Int s in Screens)
                {
                    int most = HelmBandLayout.K(s.y);
                    var centre = new Rect((s.x - 384 * most) / 2, 0f, 384 * most, 256 * most);
                    var far = new Rect(centre.x, centre.yMax, centre.width, 50f);
                    Assert.AreEqual(centre, HelmOverlayLayout.PlaceOwnCard(in shape, most, cfg.HelmOverlay, s.x, far, default, out int k),
                                    $"{s}: a boat above it moves nothing");
                    Assert.AreEqual(most, k);
                    if (s == Phone) continue;       // no boat this tall leaves it room: the boats' own case below
                    foreach (float lies in new[] { 0.35f, 0.5f, 0.65f })
                    {
                        var hull = new Rect(s.x * lies - 60f * most, 100f, 120f * most, 300f);
                        Rect placed = HelmOverlayLayout.PlaceOwnCard(in shape, most, cfg.HelmOverlay, s.x, hull, default, out k);
                        Assert.AreEqual(0f, shape.Covers(placed, k, hull), $"{s}, boat at {lies}: clear of her");
                        Assert.AreEqual(most, k, $"{s}, boat at {lies}: there is room at full size");
                        Assert.AreEqual((Vector2)(shape.Size * k), placed.size, "its pixels stay whole");
                        Assert.IsTrue(placed.xMin >= 0f && placed.xMax <= s.x, "on the screen");
                    }
                }
            }
        }

        // Her outline at a heading as the camera shows it, she on the middle of the screen.
        private sealed class Lying : IHullPresence
        {
            public HullFootprint Footprint { get; set; }
            public float PictureForeshortenY { get; set; }
        }

        private static Rect OnScreen(BoatHullDef hull, float heading, Vector2Int s, float worldHeight)
        {
            float rad = heading * Mathf.Deg2Rad;
            var her = new Lying
            {
                Footprint = HullFootprint.FromBowDirection(Vector2.zero, new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)),
                                                          hull.LengthMeters, hull.LengthMeters * HullPresence.BeamFraction * 0.5f),
                PictureForeshortenY = WakeRootMath.ForeshortenY(40f),
            };
            Rect o = HelmHullView.Outline(her);
            float px = s.y / worldHeight;
            return new Rect(s.x * 0.5f + o.x * px, s.y * 0.5f + o.y * px, o.width * px, o.height * px);
        }

        // Every tiller boat, every screen, the wheel untouched and one and two stops closer: how many of 24
        // headings leave her under what the card draws. Only what is listed here may lie under it: there is
        // no whole place left beside so big a boat, and the card then covers as little of her as it can.
        [Test]
        public void TheOwnCard_StandsClearOfHer_AtEveryHeading_WhereverThereIsRoom()
        {
            const int headings = 24, ppu = 32;
            var known = new Dictionary<string, int>
            {
                ["boat.dory_outboard 1280x720 +2"] = 4,
                ["boat.dory_outboard 844x390 +1"] = 24,
                ["boat.dory_outboard 844x390 +2"] = 24,
                ["boat.lease_scow 1280x720 +2"] = 16,
                ["boat.lease_scow 1280x800 +1"] = 12,
                ["boat.lease_scow 1280x800 +2"] = 20,
                ["boat.lease_scow 844x390 +0"] = 22,
                ["boat.lease_scow 844x390 +1"] = 24,
                ["boat.lease_scow 844x390 +2"] = 24,
                ["boat.oyster_skiff 1280x720 +2"] = 16,
                ["boat.oyster_skiff 1280x800 +2"] = 8,
                ["boat.oyster_skiff 844x390 +1"] = 24,
                ["boat.oyster_skiff 844x390 +2"] = 24,
                ["boat.punt 1280x800 +2"] = 8,
                ["boat.punt 844x390 +1"] = 24,
                ["boat.punt 844x390 +2"] = 24,
                ["boat.punt_upgraded 1280x800 +2"] = 8,
                ["boat.punt_upgraded 844x390 +1"] = 24,
                ["boat.punt_upgraded 844x390 +2"] = 24,
            };
            GameConfig cfg = Config();
            var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach ((string id, string _) in Boats)
            {
                BoatHullDef hull = Hulls().First(h => h.Id == id);
                HelmDashDef dash = HelmDashLibrary.Load(id);
                TillerCardShape shape = TillerCardShape.Of(dash);
                foreach (Vector2Int s in Screens)
                    for (int closer = 0; closer <= cfg.PlayerZoom.AboardStopsCloser; closer++)
                    {
                        float view = CameraZoomPolicy.BandWorldHeightMeters(hull.CameraWorldHeightMeters, closer,
                            cfg.PlayerZoom.AboardStopsCloser, cfg.PlayerZoom.AboardStopsWider, ppu, s.y);
                        int under = 0;
                        for (int h = 0; h < headings; h++)
                        {
                            Rect her = OnScreen(hull, h * 360f / headings, s, view);
                            Rect placed = HelmOverlayLayout.PlaceOwnCard(in shape, HelmBandLayout.K(s.y), cfg.HelmOverlay, s.x, her, default, out int k);
                            Assert.IsTrue(k >= 1 && placed.size == (Vector2)(shape.Size * k), "a whole-number scale");
                            Assert.IsTrue(placed.xMin >= 0f && placed.xMax <= s.x && placed.yMin == 0f, "on the screen, on its bottom edge");
                            if (shape.Covers(placed, k, her) > 0f) under++;
                        }
                        if (under > 0) found.Add($"{id} {s.x}x{s.y} +{closer}", under);
                    }
            }
            string list = string.Join("\n", found.Select(f => f.Key + ": " + f.Value));
            Debug.Log("[own card] she lies under it on this many of 24 headings:\n" + list);
            CollectionAssert.AreEquivalent(known.Select(f => f.Key + ": " + f.Value), found.Select(f => f.Key + ": " + f.Value), list);
        }

        [Test]
        public void TheOwnCard_GoesToStarboardFirst_ShrinksByWholeSteps_AndDoesNotHopWhereNothingIsClear()
        {
            GameConfig cfg = Config();
            TillerCardShape shape = TillerCardShape.Of(HelmDashLibrary.Load("boat.dory_outboard"));
            Rect Place(int most, float w, Rect hull, Rect last, out int k)
                => HelmOverlayLayout.PlaceOwnCard(in shape, most, cfg.HelmOverlay, w, hull, last, out k);

            Assert.AreEqual(844f, Place(1, 844f, new Rect(346f, 146f, 152f, 98f), default, out _).xMax,
                            "room both ways: starboard, the compass goes to port");
            Rect small = Place(2, 1600f, new Rect(500f, 100f, 600f, 900f), default, out int step);
            Assert.AreEqual(1, step, "no room at scale 2: one whole step smaller");
            Assert.AreEqual(1600f, small.xMax);

            // Too big for any place; as she rocks a few pixels, the card stays where it is.
            var big = new Rect(200f, 20f, 444f, 350f);
            Rect stood = Place(1, 844f, big, default, out _);
            foreach (float rock in new[] { -4f, 4f, -4f, 4f })
            {
                Rect again = Place(1, 844f, new Rect(big.x + rock, big.y, big.width, big.height), stood, out _);
                Assert.AreEqual(stood, again);
            }
        }

        private static readonly Vector2Int Phone = new Vector2Int(844, 390);

        private static GameConfig Config()
            => UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");

        private static IEnumerable<BoatHullDef> Hulls()
            => UnityEditor.AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" })
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)));
    }
}
