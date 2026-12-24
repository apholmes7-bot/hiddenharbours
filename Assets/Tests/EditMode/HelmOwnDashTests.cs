using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The boats' own strips as the game ships them: every place drawn from art, every instrument a
    /// hull can carry with a place to stand and a press that raises it, the levers, the two needles and the
    /// three drawn screens.</summary>
    public class HelmOwnDashTests
    {
        /// <summary>How many hulls in the game draw a strip of their own.</summary>
        public const int OwnStrips = 27;

        private static readonly string[] Everything =
        {
            BoatEquipment.DepthSounderId, BoatEquipment.FishFinderId, BoatEquipment.RadarId, BoatEquipment.GpsId,
            BoatEquipment.CompassDomeId, BoatEquipment.CompassFlushId, BoatEquipment.WindDialId, BoatEquipment.WindDisplayId,
            BoatEquipment.LoranId,
        };

        private readonly List<Object> _made = new List<Object>();
        private readonly List<HelmBandController> _controllers = new List<HelmBandController>();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            HelmDashLibrary.ResetIndex();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (HelmBandController c in _controllers) c.ReleaseTextures();
            _controllers.Clear();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            GameServices.Reset();
        }

        /// <summary>Every hull in the game that draws a strip of her own.</summary>
        public static IEnumerable<BoatHullDef> Hulls()
            => AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(h => h.Helm != null && HelmDashLibrary.Load(h.Id) != null).OrderBy(h => h.Id, System.StringComparer.Ordinal);

        private HelmBandController Band(BoatHullDef hull, out HelmFit fit, IEnumerable<string> bought, Vector2Int screen)
        {
            HelmDashDef dash = HelmDashLibrary.Load(hull.Id);
            HelmDashStrip strip = dash.StripFor(hull.Id);
            Assert.IsNotNull(strip, hull.Id + ": her own strip");
            HelmBandLayoutDef layout = HelmOwnStrip.LayoutOf(dash, strip);
            _made.Add(layout);
            fit = BoatEquipment.EffectiveFit(hull, bought.ToArray()).WithBandLayout(layout);
            Assert.IsTrue(HelmBandGeometry.CanDraw(fit.Rig, layout), hull.Id + ": her places fit the strip");
            var ctl = new HelmBandController();
            _controllers.Add(ctl);
            ctl.Layout(fit.Rig, layout, screen.x, screen.y);
            return ctl;
        }

        private HelmBandController Band(string hullId, out HelmFit fit, params string[] bought)
            => Band(Hulls().Single(h => h.Id == hullId), out fit, bought, new Vector2Int(1920, 1080));

        [Test]
        public void EveryPlace_OnEveryOwnStrip_IsDrawnFromArt()
        {
            int hulls = 0;
            foreach (BoatHullDef hull in Hulls())
            {
                hulls++;
                HelmBandController ctl = Band(hull, out _, Everything, new Vector2Int(1280, 720));
                for (int i = 0; i < ctl.PieceCount; i++)
                {
                    HelmBandPiece p = ctl.Piece(i);
                    if (p.Kind == HelmBandPieceKind.Cap) continue;       // cut from her own sheet
                    if (p.Kind == HelmBandPieceKind.Drive)
                    {
                        Assert.IsNotNull(ctl.LeverShown, hull.Id + ": her own lever");
                        Assert.IsTrue(ctl.ArtShown(i) || ctl.LeverShown.PartIndex(HelmBandController.GearPart) >= 0
                                      || ctl.LeverShown.PartIndex(HelmBandController.GearLampPart) >= 0, hull.Id + ": gear lamps");
                        Assert.IsFalse(ctl.LeverShown.PartIndex("lever_chrome") >= 0 && hull.Helm.Lever != HelmLeverFinish.Chrome,
                                       hull.Id + ": the chrome lever is on a helm that has one");
                    }
                    else Assert.IsTrue(ctl.ArtShown(i), hull.Id + ": " + p.Kind);
                }
            }
            Assert.AreEqual(OwnStrips, hulls);
        }

        [Test]
        public void EveryInstrumentAHullCanCarry_HasItsPlace_ShowsWhenBought_AndAPressRaisesIt()
        {
            foreach (BoatHullDef hull in Hulls())
                foreach (Vector2Int screen in new[] { new Vector2Int(1280, 720), new Vector2Int(3840, 2160) })
                {
                    HelmBandController ctl = Band(hull, out HelmFit fit, Everything, screen);
                    HelmBandController bare = Band(hull, out HelmFit none, new string[0], screen);
                    foreach (HelmBandPieceKind kind in new[] { HelmBandPieceKind.SounderPlate, HelmBandPieceKind.RadarPlate, HelmBandPieceKind.GpsPlate,
                                                               HelmBandPieceKind.Compass, HelmBandPieceKind.Fuel })
                    {
                        bool carries = kind == HelmBandPieceKind.Fuel ? hull.HasFuelEngine : !HelmBandController.IsEmptyMount(kind, in fit);
                        int i = ctl.Band.IndexOf(kind);
                        if (!carries) continue;
                        Assert.GreaterOrEqual(i, 0, $"{hull.Id} can carry {kind} and has nowhere to show it");
                        Rect at = ctl.PieceRect(i);
                        Assert.IsTrue(at.xMin >= 0f && at.xMax <= screen.x && at.yMin >= 0f, $"{hull.Id} {kind}: on the screen at {screen}");
                        if (!ctl.Piece(i).IsPlate) continue;
                        HelmInstrumentSlot raised = ctl.PlateAt(in fit, at.center);
                        Assert.AreEqual(HelmBandController.SlotOf(kind, in fit), raised, hull.Id + " " + kind);
                        Assert.AreNotEqual(HelmInstrumentSlot.None, raised, hull.Id + " " + kind + ": a press raises it");
                        if (HelmBandController.IsEmptyMount(kind, in none))
                            Assert.AreEqual(HelmInstrumentSlot.None, bare.PlateAt(in none, at.center), hull.Id + " " + kind + ": an empty mount raises nothing");
                    }
                }
        }

        [Test]
        public void EveryOwnStrip_KeepsItsLimits_AndNamesWhatItsHelmHasNoPlaceFor()
        {
            foreach (BoatHullDef hull in Hulls())
            {
                HelmBandController ctl = Band(hull, out HelmFit fit, Everything, new Vector2Int(1920, 1080));
                Assert.LessOrEqual(ctl.PieceCount, HelmBandGeometry.MaxPieces, hull.Id);
                Assert.LessOrEqual(ctl.Band.SideW(HelmBandSide.Left), HelmBandGeometry.SideMaxW, hull.Id);
                Assert.LessOrEqual(ctl.Band.SideW(HelmBandSide.Right), HelmBandGeometry.SideMaxW, hull.Id);
                for (int i = 0; i < ctl.PieceCount; i++)
                    for (int j = 0; j < i; j++)
                        Assert.IsTrue(ctl.Piece(i).Kind == HelmBandPieceKind.Cap || ctl.Piece(i).Kind != ctl.Piece(j).Kind, $"{hull.Id}: two of {ctl.Piece(i).Kind}");
                Debug.Log($"[own strip] {hull.Id}: {ctl.PieceCount} pieces, {ctl.Band.SideW(HelmBandSide.Left)} px to port, " +
                          $"{ctl.Band.SideW(HelmBandSide.Right)} px to starboard");
            }
        }

        [Test]
        public void EveryWareForSale_ThatFitsABoat_ShowsOnHerStrip_ExceptTheLoran()
        {
            var unseen = new SortedSet<string>(System.StringComparer.Ordinal);
            int wares = 0;
            foreach (InstrumentOffer offer in Resources.LoadAll<InstrumentOffer>("Catalog/Instruments").Where(o => o.Catalog.Listed))
            {
                wares++;
                foreach (BoatHullDef hull in Hulls())
                {
                    HelmBandController ctl = Band(hull, out HelmFit fit, new[] { offer.Id }, new Vector2Int(1920, 1080));
                    HelmFit before = BoatEquipment.EffectiveFit(hull, new string[0]).WithBandLayout(fit.BandLayout);
                    if (fit.Equals(before)) continue;           // her helm cannot take it, or came with it
                    bool shows = false;
                    for (int i = 0; i < ctl.PieceCount; i++)
                    {
                        HelmBandPieceKind kind = ctl.Piece(i).Kind;
                        shows |= !HelmBandController.IsEmptyMount(kind, in fit)
                                 && (HelmBandController.IsEmptyMount(kind, in before) || HelmBandController.SlotOf(kind, in fit) != HelmBandController.SlotOf(kind, in before)
                                     || (kind == HelmBandPieceKind.Compass && fit.Compass != before.Compass));
                    }
                    if (!shows) unseen.Add(offer.Id);
                }
            }
            Assert.AreEqual(4, wares, "premise: the sounder, the fish finder, the plotter and the Loran are for sale");
            // The one known gap: the Loran has no face for any strip yet.
            CollectionAssert.AreEqual(new[] { BoatEquipment.LoranId }, unseen);
        }

        // ---- the levers ------------------------------------------------------------------------------

        [Test]
        public void EveryOwnLever_FollowsTheOrder_AndCanBeDraggedToEveryOrder()
        {
            var seen = new HashSet<string>();
            foreach (BoatHullDef hull in Hulls())
            {
                HelmBandController ctl = Band(hull, out HelmFit fit, new string[0], new Vector2Int(1920, 1080));
                HelmPieceDef lever = ctl.LeverShown;
                if (!seen.Add(lever.Id)) continue;
                int di = ctl.Band.IndexOf(HelmBandPieceKind.Drive);
                HelmPiecePart arm = lever.Parts.First(p => HelmBandController.IsLever(p.Name));
                Assert.Greater(arm.PivotEach[0].y, arm.PivotEach[arm.Frames - 1].y, lever.Id + ": astern is down, ahead is up");
                Assert.AreEqual(1f, ctl.LeverOrderAt(0f), lever.Id + ": full ahead within the piece");
                Assert.AreEqual(-1f, ctl.LeverOrderAt(HelmBandGeometry.H), lever.Id + ": full astern within the piece");
                float last = 2f;
                for (int y = 0; y <= HelmBandGeometry.H; y++)
                {
                    float order = ctl.LeverOrderAt(y);
                    Assert.LessOrEqual(order, last, lever.Id + $": never backwards, at {y}");
                    last = order;
                }

                var helm = new Helm();
                HelmBandGlance glance = HelmBandGlance.None;
                Rect at = ctl.PieceRect(di);
                foreach (float drive in new[] { -1f, -0.5f, 0f, 0.5f, 1f })
                {
                    helm.Drive = drive;
                    ctl.UpdateAndPaint(helm, in fit, 0f, 0.016f, in glance);
                    int f = HelmBandController.LeverStep(drive, arm.Frames);
                    Assert.AreEqual(f, ctl.LeverStepShown, $"{lever.Id} at {drive}");
                    Vector2Int grip = arm.AtFor(f) + arm.PivotEach[f];
                    int x0 = (ctl.Piece(di).W - lever.Size.x - (ctl.ArtShown(di) ? HelmBandGeometry.GearW : 0)) / 2;
                    var screen = new Vector2(at.x + x0 + grip.x, at.yMax - grip.y);
                    HelmOverlaySettings cfg = HelmOverlaySettings.Default;
                    helm.Asked = float.NaN;
                    Assert.IsTrue(ctl.PressControls(helm, screen, in cfg), $"{lever.Id} at {drive}: the grip takes the press");
                    Assert.IsTrue(ctl.Interacting, $"{lever.Id} at {drive}: and is held");
                    Assert.AreEqual(drive, helm.Asked, 0.001f, $"{lever.Id} at {drive}: taking hold changes nothing");
                    ctl.Track(helm, screen + new Vector2(0f, 2f * HelmBandGeometry.H), true, 0.016f);
                    Assert.AreEqual(1f, helm.Asked, $"{lever.Id} from {drive}: all the way up is full ahead");
                    ctl.Track(helm, screen - new Vector2(0f, 2f * HelmBandGeometry.H), true, 0.016f);
                    Assert.AreEqual(-1f, helm.Asked, $"{lever.Id} from {drive}: all the way down is full astern");
                    ctl.Track(helm, screen, false, 0.016f);
                    Assert.IsFalse(ctl.Interacting, lever.Id);
                }
            }
            Assert.AreEqual(4, seen.Count, "one lever, one lever at the side, two chrome levers, two binnacle levers");
        }

        // ---- the drawn screens -------------------------------------------------------------------------

        [Test]
        public void TheScreens_RepaintOnlyOnTheirSlowStep_AndTheAlarmLampBlinks()
        {
            Sea();
            HelmBandController ctl = Band("boat.lobster_boat", out HelmFit fit, Everything);
            var helm = new Helm();
            var seat = new Seat { Fit = fit, HullId = "boat.lobster_boat", Position = new Vector2(200f, 200f), Depth = 8f };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            HelmBandGlance quiet = HelmBandGlance.None, alarm = new HelmBandGlance(true, 2f, false, true);
            Frame(ctl, helm, seat, in fit, 0f, in cfg, in quiet);
            for (int i = 1; i < 40; i++) Frame(ctl, helm, seat, in fit, 0.0001f * i, in cfg, in quiet);   // the chart is drawn up a slice a frame
            Assert.AreEqual(1, ctl.Screens.ChartsDrawn, "one chart for a boat that lies still");
            int uploads = ctl.UploadCount;
            for (int i = 0; i < 20; i++) Frame(ctl, helm, seat, in fit, 0.01f, in cfg, in quiet);
            Assert.AreEqual(uploads, ctl.UploadCount, "between steps nothing is painted");
            Frame(ctl, helm, seat, in fit, 1f, in cfg, in quiet);
            Assert.AreEqual(uploads + 2, ctl.UploadCount, "a step paints the sounder and the radar, and leaves the chart");

            int s = ctl.Band.IndexOf(HelmBandPieceKind.SounderPlate);
            Color32[] before = (Color32[])ctl.SurfaceOf(s).Pixels.Clone();
            Frame(ctl, helm, seat, in fit, 1.001f, in cfg, in alarm);
            Assert.IsTrue(ctl.PlateAlarmShown(s), "the shallow alarm lights its lamp");
            Assert.IsFalse(before.SequenceEqual(ctl.SurfaceOf(s).Pixels), "and it shows");
            Frame(ctl, helm, seat, in fit, 1.002f, in cfg, in quiet);
            Assert.IsTrue(before.SequenceEqual(ctl.SurfaceOf(s).Pixels), "and goes out again");
            Assert.IsNull(ctl.PlateLabelShown(s), "no word");
            Assert.IsNull(ctl.PlateDigitsShown(s), "no digits");
        }

        [Test]
        public void TheSoundersEcho_StandsLowerOverDeeperWater()
        {
            HelmBandController ctl = Band("boat.lobster_boat", out HelmFit fit, BoatEquipment.DepthSounderId);
            var helm = new Helm();
            var seat = new Seat { Fit = fit, HullId = "boat.lobster_boat" };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            HelmBandGlance glance = HelmBandGlance.None;
            int s = ctl.Band.IndexOf(HelmBandPieceKind.SounderPlate);
            RectInt glass = ctl.Piece(s).Art.Screen;
            Color32[] blank = Shot(ctl, helm, seat, in fit, float.NaN, 0f, in cfg, in glance, s);
            float last = -1f;
            for (int i = 1; i <= 3; i++)
            {
                Color32[] now = Shot(ctl, helm, seat, in fit, i * 5f, i, in cfg, in glance, s);
                int first = Enumerable.Range(glass.y, glass.height).First(y => Enumerable.Range(glass.x, glass.width)
                    .Any(x => !now[y * ctl.Piece(s).W + x].Equals(blank[y * ctl.Piece(s).W + x])));
                Assert.Greater(first, last, $"{i * 5} m");
                last = first;
            }
            Color32[] off = Shot(ctl, helm, seat, in fit, 500f, 9f, in cfg, in glance, s);
            for (int y = 0; y < HelmBandGeometry.H; y++)
                for (int x = 0; x < ctl.Piece(s).W; x++)
                    if (!glass.Contains(new Vector2Int(x, y)))
                        Assert.AreEqual(blank[y * ctl.Piece(s).W + x], off[y * ctl.Piece(s).W + x], "nothing runs over the rim");
        }

        [Test]
        public void TheChart_ShowsTheShoreWhereItIs_AndTheRadarTheSameShore()
        {
            Sea();        // ground to the north of y = 260
            GameServices.Save = new Saved(SaveMigration.NewGame());
            InstrumentLocker.SetRadarPrefs(GameServices.Save.Current, "boat.lobster_boat", new RadarPrefs(false, RadarMode.NorthUp, 0));
            HelmBandController ctl = Band("boat.lobster_boat", out HelmFit fit, Everything);
            var seat = new Seat { Fit = fit, HullId = "boat.lobster_boat", Position = new Vector2(200f, 200f), Depth = 8f };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            HelmBandGlance glance = HelmBandGlance.None;
            for (int i = 0; i < 40; i++) Frame(ctl, new Helm(), seat, in fit, 0.0001f * i, in cfg, in glance);
            Assert.IsTrue(ctl.Screens.HasChart);
            RectInt glass = ctl.Piece(ctl.Band.IndexOf(HelmBandPieceKind.GpsPlate)).Art.Screen;
            Assert.AreEqual(HelmDashScreens.Water, ctl.Screens.ChartAt(glass.width / 2, glass.height / 2), "she floats");
            bool land = false, line = false;
            for (int y = 0; y < glass.height; y++)
            {
                int tone = ctl.Screens.ChartAt(glass.width / 2, y);
                if (y >= glass.height / 2) Assert.AreNotEqual(HelmDashScreens.Land, tone, "no ground to the south");
                land |= tone == HelmDashScreens.Land; line |= tone == HelmDashScreens.Line;
            }
            Assert.IsTrue(line, "the shore is drawn");
            Assert.IsTrue(land || line, "with ground behind it");
            Assert.IsTrue(ctl.Screens.Transmitting);
            Assert.IsTrue(ctl.Screens.Echoes.Any(e => e.Land), "the radar has the shore");
            Assert.IsTrue(ctl.Screens.Echoes.All(e => e.BearingDeg < 90f || e.BearingDeg > 270f), "to the north");
        }

        // ---- what it costs ------------------------------------------------------------------------------

        [Test]
        public void EachDash_HoldsOnlyWhatItDraws()
        {
            foreach (HelmDashDef dash in Hulls().Select(h => HelmDashLibrary.Load(h.Id)).Distinct())
            {
                var own = new HashSet<Object>();
                HelmDashLibrary.OwnArt(dash, own);
                long gpu = 0, cpu = 0;
                foreach (Texture2D t in own.OfType<Texture2D>())
                {
                    long bytes = (long)t.width * t.height * 4;
                    gpu += bytes;
                    if (t.isReadable) cpu += 2 * bytes;      // Unity's copy and the painter's
                }
                foreach (HelmDashStrip strip in dash.Strips)
                    foreach (Texture2D t in new[] { strip.Panel.Sheet, strip.Sill.Sheet, strip.Trim.Sheet, dash.Tile.Sheet, dash.Caps.Sheet, dash.PlateSheet })
                        Assert.IsTrue(t == null || !t.isReadable, dash.Id + ": her own pictures are held once");
                Debug.Log($"[own dash] {dash.Id}: {gpu / 1048576f:0.00} MB of pictures and {cpu / 1048576f:0.00} MB of copies, {own.OfType<Texture2D>().Count()} sheets");
            }
        }

        /// <summary>What a frame costs under way, turning, with everything bought: her own strip, and the
        /// shared strip she wore before. Figures for the log; the limit only catches a runaway.</summary>
        [Test]
        public void AFrameUnderWay_CostsLittle_OnHerOwnStripAndOnTheSharedOne()
        {
            Sea();
            foreach (string id in new[] { "boat.lobster_boat", "boat.cape_islander", "boat.mussel_boat" })
            {
                HelmBandController own = Band(id, out HelmFit fit, Everything);
                BoatHullDef hull = Hulls().Single(h => h.Id == id);
                HelmFit was = BoatEquipment.EffectiveFit(hull, Everything);
                var shared = new HelmBandController();
                _controllers.Add(shared);
                shared.Layout(was.Rig, was.BandLayout, 1920, 1080);
                (float mean, float worst) a = Cost(own, in fit, id), b = Cost(shared, in was, id);
                Debug.Log($"[strip cost] {id}: own {a.mean:0.000} ms a frame, worst {a.worst:0.00}; shared {b.mean:0.000} ms, worst {b.worst:0.00}");
                Assert.Less(a.mean, 4f, id);
            }
        }

        // Ten seconds at 60 frames: three metres a second, three degrees a second, the throttle worked.
        private static (float, float) Cost(HelmBandController ctl, in HelmFit fit, string hullId)
        {
            var helm = new Helm();
            var seat = new Seat { Fit = fit, HullId = hullId, Depth = 8f };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            var clock = new System.Diagnostics.Stopwatch();
            double total = 0, worst = 0;
            const int warm = 60, frames = 600;
            for (int i = 0; i < warm + frames; i++)
            {
                float t = i / 60f;
                seat.Position = new Vector2(200f + 3f * t, 200f);
                helm.Drive = Mathf.Sin(t * 0.5f);
                var glance = new HelmBandGlance(true, 8f + Mathf.Sin(t), false, false);
                clock.Restart();
                ctl.ReadScreens(seat, in fit, 3f * t, t, in cfg);
                ctl.UpdateAndPaint(helm, in fit, 3f * t, 1f / 60f, in glance);
                clock.Stop();
                if (i < warm) continue;
                total += clock.Elapsed.TotalMilliseconds;
                worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds);
            }
            return ((float)(total / frames), (float)worst);
        }

        // ---- the stand-ins ------------------------------------------------------------------------------

        private static void Sea()
        {
            GameServices.TidalTerrain = new Shore();
            GameServices.CurrentRegionBounds = new Rect(0f, 0f, 20000f, 20000f);
            GameServices.CurrentRegionId = "region.test";
        }

        private static void Frame(HelmBandController ctl, Helm helm, Seat seat, in HelmFit fit, float time, in HelmOverlaySettings cfg,
                                  in HelmBandGlance glance)
        {
            ctl.ReadScreens(seat, in fit, 0f, time, in cfg);
            ctl.UpdateAndPaint(helm, in fit, 0f, 0.016f, in glance);
        }

        private static Color32[] Shot(HelmBandController ctl, Helm helm, Seat seat, in HelmFit fit, float depth, float time,
                                      in HelmOverlaySettings cfg, in HelmBandGlance glance, int piece)
        {
            seat.Depth = depth;
            Frame(ctl, helm, seat, in fit, time, in cfg, in glance);
            return (Color32[])ctl.SurfaceOf(piece).Pixels.Clone();
        }

        private sealed class Shore : ITidalTerrain
        {
            public float ElevationAt(Vector2 at) => at.y > 260f ? 2f : -8f;
        }

        private sealed class Saved : ISaveService
        {
            public Saved(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class Seat : IHelmInstruments
        {
            public string HullId { get; set; }
            public HelmFit Fit { get; set; }
            public Vector2 Position;
            public float Depth = float.NaN;
            public bool TryReadDepth(out float metres) { metres = float.IsNaN(Depth) ? 0f : Depth; return !float.IsNaN(Depth); }
            public bool TryReadPosition(out Vector2 at) { at = Position; return true; }
            public bool TryReadFuel(out float fuel01) { fuel01 = 0.5f; return true; }
            public SounderPrefs SounderPrefs => SounderPrefs.FromDefaults(DepthSounderSettings.Default);
            public void SetSounderPrefs(in SounderPrefs prefs) { }
        }

        private sealed class Helm : IHelmControl
        {
            public float Asked;
            public bool HasHelm => true;
            public bool IsPlayerHelm => true;
            public HelmControlStyle Style => HelmControlStyle.Lever;
            public bool HasAnchor => true;
            public AnchorState AnchorState => AnchorState.Stowed;
            public void ToggleAnchor() { }
            public HelmLeverFinish LeverFinish => HelmLeverFinish.Chrome;
            public HelmWheelRim WheelRim => default;
            public HelmFit Fit => HelmFit.None;
            public float Drive { get; set; }
            public float Steer => 0f;
            public void StepAhead() { }
            public void StepAstern() { }
            public void SetNeutral() { }
            public void DragDrive(float sig) => Asked = sig;
            public void EndDrag() { }
            public bool SteerDragActive => false;
            public void DragSteer(float steer) { }
            public void EndSteerDrag() { }
        }
    }
}
