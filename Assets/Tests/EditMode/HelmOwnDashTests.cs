using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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

        /// <summary>The most one boat's dash may hold, bytes: pictures and the copies the painter reads.</summary>
        private const long MostOneDashHolds = 40L * 1024 * 1024;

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

        /// <summary>A phone has no room for the radar's and the plotter's housings: what is bought of them has a small
        /// button beside the wheel, which raises its card and is in nobody's way.</summary>
        [Test]
        public void OnAPhone_ABoughtRadarOrPlotter_IsOpenedByItsButton()
        {
            var phone = new Vector2Int(844, 390);
            int buttons = 0;
            foreach (BoatHullDef hull in Hulls())
            {
                HelmBandController ctl = Band(hull, out HelmFit fit, Everything, phone);
                HelmBandController bare = Band(hull, out HelmFit none, new string[0], phone);
                Rect wheel = ctl.PieceRect(ctl.Band.WheelIndex);
                foreach (HelmBandPieceKind kind in new[] { HelmBandPieceKind.RadarPlate, HelmBandPieceKind.GpsPlate })
                {
                    HelmInstrumentSlot slot = HelmBandController.SlotOf(kind, in fit);
                    int i = ctl.Band.IndexOf(kind);
                    if (slot == HelmInstrumentSlot.None || i < 0) continue;
                    Rect button = ctl.CardButton(kind, in fit);
                    Assert.AreEqual(ctl.Shows(i), button.width <= 0f, $"{hull.Id} {kind}: a housing or a button, never both nor neither");
                    if (button.width <= 0f) continue;
                    buttons++;
                    Assert.AreEqual(slot, ctl.PlateAt(in fit, button.center), $"{hull.Id} {kind}: a press opens it");
                    Assert.IsTrue(wheel.Contains(button.min) && wheel.Contains(button.max), $"{hull.Id} {kind}: over no other piece");
                    float inboard = kind == HelmBandPieceKind.RadarPlate ? button.xMax + 1f : button.xMin - 1f;
                    foreach (Vector2 rim in new[] { new Vector2(inboard, button.center.y), new Vector2(button.center.x, button.yMax + 1f),
                                                    new Vector2(wheel.center.x, wheel.center.y) })
                        Assert.AreEqual(HelmInstrumentSlot.None, ctl.PlateAt(in fit, rim), $"{hull.Id} {kind}: past its edge the wheel is hers");
                    if (HelmBandController.SlotOf(kind, in none) == HelmInstrumentSlot.None)
                        Assert.AreEqual(0f, bare.CardButton(kind, in none).width, $"{hull.Id} {kind}: not bought, no button");
                }
            }
            Assert.Greater(buttons, 0, "premise: a phone leaves some housings out");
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
            Assert.AreEqual(8, seen.Count, "one lever plain, white, red, brass and served in cord, one at the side, two chrome levers, two binnacle levers");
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
            Assert.IsNull(ctl.PlateDigitsShown(s), "and no depth where none is read");
        }

        /// <summary>Deeper than any range it has, the bottom stays on the glass and the depth can be read.</summary>
        [Test]
        public void ABoughtSounder_ShowsTheBottomAndTheDepth_InEveryWaterOfTheGame(
            [Values(BoatEquipment.DepthSounderId, BoatEquipment.FishFinderId)] string ware)
        {
            HelmBandController ctl = Band("boat.console_skiff", out HelmFit fit, ware);
            var seat = new Seat { Fit = fit, HullId = "boat.console_skiff" };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            int s = ctl.Band.IndexOf(HelmBandPieceKind.SounderPlate), w = ctl.Piece(s).W;
            RectInt glass = ctl.Piece(s).Art.Screen;
            HelmBandGlance none = HelmBandGlance.None;
            Color32[] blank = Shot(ctl, new Helm(), seat, in fit, float.NaN, 0f, in cfg, in none, s);
            Color32 ink = HelmBandPlateRender.Ink(false);
            var shots = new List<Color32[]>();
            foreach (float depth in new[] { 5f, 25f, 40f, 70f })
            {
                var glance = new HelmBandGlance(true, depth, false, false);
                Color32[] now = Shot(ctl, new Helm(), seat, in fit, depth, depth, in cfg, in glance, s);
                shots.Add(now);
                int trace = 0, digits = 0;
                for (int y = glass.yMin; y < glass.yMax; y++)
                    for (int x = glass.xMin; x < glass.xMax; x++)
                        if (now[y * w + x].Equals(ink)) digits++;
                        else if (!now[y * w + x].Equals(blank[y * w + x])) trace++;
                var plain = new DrawSurface(w, HelmBandGeometry.H);
                RigDrawUtil.TextC(plain, DepthRigGeometry.FmtDepth(depth, false), glass.center.x, glass.y, HelmBandPlateRender.DigitScale, ink);
                Assert.AreEqual(plain.Pixels.Count(p => p.Equals(ink)), digits, $"{depth} m: every stroke of the depth can be seen");
                Assert.Greater(trace, 2 * glass.width, $"{depth} m: the bottom is on the glass");
                Debug.Log($"[sounder] {ware} {depth} m: range {ctl.Screens.SounderRangeMetres}, bottom {trace} px, digits {digits} px");
                if (ware == BoatEquipment.DepthSounderId && depth <= FishRigGeometry.RangeSteps[FishRigGeometry.RangeSteps.Length - 1])
                    Assert.Less(depth, ctl.Screens.SounderRangeMetres, $"{depth} m: on a range that holds it");
            }
            for (int i = 1; i < shots.Count; i++) Assert.IsFalse(shots[i].SequenceEqual(shots[i - 1]), "each depth looks different");
        }

        [Test]
        public void APlainSounder_PicksItsRange_AndDoesNotHunt()
        {
            Assert.AreEqual(10f, HelmDashScreens.OwnRange(5f, 1f));
            Assert.AreEqual(20f, HelmDashScreens.OwnRange(9.8f, 10f), "out before the bottom leaves the glass");
            Assert.AreEqual(20f, HelmDashScreens.OwnRange(9.2f, 20f), "and not straight back");
            Assert.AreEqual(10f, HelmDashScreens.OwnRange(7.5f, 20f));
            Assert.AreEqual(60f, HelmDashScreens.OwnRange(300f, 10f), "its last step over any depth");
        }

        // ---- the right frame, by its pixels ---------------------------------------------------------

        // The frame of a part that stands on the piece: of all of them, the one most of whose pixels are there.
        private static int FrameOn(DrawSurface s, int x0, HelmPieceDef def, int part, int row, int column = -1)
        {
            HelmPiecePart p = def.Parts[part];
            int best = -1;
            float most = -1f;
            for (int f = 0; f < p.Frames; f++)
            {
                var one = new DrawSurface(s.Width, s.Height);
                if (column < 0) HelmPieceBlit.Part(one, x0, def, part, f, row);
                else HelmPieceBlit.PartAt(one, x0 + p.Sockets[column].x, p.AtFor(f).y, def, part, f, row);
                int drawn = 0, there = 0;
                for (int i = 0; i < one.Pixels.Length; i++)
                {
                    if (one.Pixels[i].a == 0) continue;
                    drawn++;
                    if (one.Pixels[i].Equals(s.Pixels[i])) there++;
                }
                float share = drawn > 0 ? (float)there / drawn : 0f;
                if (share <= most) continue;
                most = share;
                best = f;
            }
            return best;
        }

        [Test]
        public void LampsNeedlesAndArms_StandWhereTheHelmSays_ByDayAndByNight()
        {
            var levers = new HashSet<string>();
            int twins = 0;
            foreach (BoatHullDef hull in Hulls())
            {
                HelmBandController ctl = Band(hull, out HelmFit fit, new string[0], new Vector2Int(1920, 1080));
                HelmPieceDef lever = ctl.LeverShown;
                int ti = ctl.Band.IndexOf(HelmBandPieceKind.Tach);          // a small boat has none
                if (!levers.Add(lever.Id + (ti >= 0 ? ctl.Piece(ti).Art.Id : ""))) continue;
                int di = ctl.Band.IndexOf(HelmBandPieceKind.Drive), fi = ctl.Band.IndexOf(HelmBandPieceKind.Fuel);
                HelmPieceDef tach = ti >= 0 ? ctl.Piece(ti).Art : null, fuel = ctl.Piece(fi).Art, column = ctl.ArtShown(di) ? ctl.Piece(di).Art : null;
                int lx = (ctl.Piece(di).W - lever.Size.x - (column != null ? HelmBandGeometry.GearW : 0)) / 2;
                int lampPart = lever.PartIndex(HelmBandController.GearPart) >= 0 ? lever.PartIndex(HelmBandController.GearPart)
                                                                                  : lever.PartIndex(HelmBandController.GearLampPart);
                foreach ((float drive, float tank) in new[] { (1f, 1f), (0.4f, 0.5f), (0f, 0.25f), (-0.5f, 0.75f), (-1f, 0.05f), (1f, 0f) })
                {
                    string at = $"{hull.Id} at {drive}, tank {tank}";
                    var helm = new Helm { Drive = drive };
                    HelmBandGlance glance = HelmBandGlance.None.WithFuel(true, tank);
                    ctl.UpdateAndPaint(helm, in fit, 0f, 0.016f, in glance);
                    int lamp = drive > 0f ? 0 : drive < 0f ? 2 : 1;
                    int columns = lampPart >= 0 && lever.Parts[lampPart].Sockets != null ? lever.Parts[lampPart].Sockets.Length : 0;
                    for (int c = 0; c < columns; c++)
                        Assert.AreEqual(lamp, FrameOn(ctl.SurfaceOf(di), lx, lever, lampPart, 0, c), $"{at}: the gear lamp of engine {c + 1}");
                    if (columns == 0)
                        Assert.AreEqual(lamp, lampPart >= 0 ? FrameOn(ctl.SurfaceOf(di), lx, lever, lampPart, 0)
                                                        : FrameOn(ctl.SurfaceOf(di), lx + lever.Size.x + (HelmBandGeometry.GearW - column.Size.x) / 2, column,
                                                                  column.PartIndex(HelmBandController.LitPart), 0), at + ": the gear lamp");
                    int arms = 0;
                    for (int p = 0; p < lever.Parts.Length; p++)
                    {
                        if (!HelmBandController.IsLever(lever.Parts[p].Name)) continue;
                        arms++;
                        Assert.AreEqual(HelmBandController.LeverStep(drive, lever.Parts[p].Frames), FrameOn(ctl.SurfaceOf(di), lx, lever, p, 0), $"{at}: {lever.Parts[p].Name}");
                    }
                    int needles = 0;
                    float order = tank > 0f ? drive : drive * GameServices.HelmOverlay.DryTankRevShare;
                    for (int p = 0; tach != null && p < tach.Parts.Length; p++)
                    {
                        if (!tach.Parts[p].Name.StartsWith(HelmBandController.NeedlePart, System.StringComparison.Ordinal)) continue;
                        needles++;
                        Assert.AreEqual(HelmPieceBlit.NeedleFrame(0.11f + 0.89f * Mathf.Abs(order), tach.Parts[p].Frames),
                                        FrameOn(ctl.SurfaceOf(ti), (ctl.Piece(ti).W - tach.Size.x) / 2, tach, p, 0), $"{at}: the rev counter's {tach.Parts[p].Name}");
                    }
                    int needle = fuel.PartIndex(HelmBandController.NeedlePart);
                    Assert.AreEqual(HelmPieceBlit.NeedleFrame(tank, fuel.Parts[needle].Frames),
                                    FrameOn(ctl.SurfaceOf(fi), (ctl.Piece(fi).W - fuel.Size.x) / 2, fuel, needle, 0), at + ": the fuel needle");
                    if (tach != null) Assert.AreEqual(arms, needles, hull.Id + ": as many levers as rev needles");
                    if (arms == 2) twins++;
                }
            }
            Assert.AreEqual(12, twins, "both twin-engined boats, at six orders each");
        }

        [Test]
        public void AnInstrumentBought_FillsItsPlace_AndAnEmptyPlaceIsLeftClear()
        {
            Sea();
            foreach (BoatHullDef hull in Hulls())
            {
                HelmBandController full = Band(hull, out HelmFit fit, Everything, new Vector2Int(1920, 1080));
                HelmBandController bare = Band(hull, out HelmFit none, new string[0], new Vector2Int(1920, 1080));
                HelmBandGlance glance = HelmBandGlance.None;
                full.UpdateAndPaint(new Helm(), in fit, 0f, 0.016f, in glance);
                bare.UpdateAndPaint(new Helm(), in none, 0f, 0.016f, in glance);
                for (int i = 0; i < full.PieceCount; i++)
                {
                    HelmBandPieceKind kind = full.Piece(i).Kind;
                    if (!full.Piece(i).IsPlate && kind != HelmBandPieceKind.Compass) continue;
                    HelmPieceDef art = full.Piece(i).Art;
                    int solid = full.SurfaceOf(i).Pixels.Count(p => p.a != 0), left = bare.SurfaceOf(i).Pixels.Count(p => p.a != 0);
                    if (HelmBandController.IsEmptyMount(kind, in fit)) Assert.AreEqual(0, solid, $"{hull.Id}: {kind} cannot be bought for her");
                    else Assert.Greater(solid, art.Size.x * art.Size.y / 3, $"{hull.Id}: {kind} stands there once bought");
                    if (HelmBandController.IsEmptyMount(kind, in none)) Assert.AreEqual(0, left, $"{hull.Id}: {kind} not bought, her plate shows");
                }
                ReleaseAll();
            }
            Assert.AreEqual(0, HelmPieceBlit.Copies, "every sheet is read where it lies, none is held twice");
        }

        [Test]
        public void WheelLeverAndAnchor_TakeAPress_OnEveryScreen()
        {
            foreach (Vector2Int screen in new[] { new Vector2Int(1280, 720), new Vector2Int(3440, 1440), new Vector2Int(844, 390) })
                foreach (BoatHullDef hull in Hulls())
                {
                    string at = $"{hull.Id} at {screen.x} x {screen.y}";
                    HelmBandController ctl = Band(hull, out HelmFit fit, Everything, screen);
                    var helm = new Helm { Drive = 0.4f };
                    HelmBandGlance glance = HelmBandGlance.None;
                    HelmOverlaySettings cfg = HelmOverlaySettings.Default;
                    ctl.UpdateAndPaint(helm, in fit, 0f, 0.016f, in glance);
                    var whole = new Rect(0f, 0f, screen.x, screen.y);
                    Rect wheel = ctl.PieceRect(ctl.Band.WheelIndex), drive = ctl.PieceRect(ctl.Band.IndexOf(HelmBandPieceKind.Drive));
                    Assert.IsTrue(whole.Contains(wheel.min) && whole.Contains(wheel.max - Vector2.one), at + ": the wheel is on the screen");
                    Assert.IsTrue(whole.Contains(drive.min) && whole.Contains(drive.max - Vector2.one), at + ": the lever is on the screen");

                    var rim = new Vector2(wheel.center.x, wheel.yMin + 80f * ctl.K);
                    Assert.IsTrue(ctl.PressControls(helm, rim, in cfg), at + ": the wheel takes the press");
                    Assert.IsTrue(ctl.SteerSession, at + ": and steers");
                    ctl.Track(helm, rim, false, 0.016f);
                    ctl.Deactivate(helm);

                    HelmPieceDef lever = ctl.LeverShown;
                    int di = ctl.Band.IndexOf(HelmBandPieceKind.Drive);
                    HelmPiecePart arm = lever.Parts.First(p => HelmBandController.IsLever(p.Name));
                    int f = HelmBandController.LeverStep(helm.Drive, arm.Frames);
                    Vector2Int grip = arm.AtFor(f) + arm.PivotEach[f];
                    int x0 = (ctl.Piece(di).W - lever.Size.x - (ctl.ArtShown(di) ? HelmBandGeometry.GearW : 0)) / 2;
                    var hold = new Vector2(drive.x + (x0 + grip.x) * ctl.K, drive.yMax - grip.y * ctl.K);
                    helm.Asked = float.NaN;
                    Assert.IsTrue(ctl.PressControls(helm, hold, in cfg), at + ": the lever takes the press");
                    ctl.Track(helm, hold + new Vector2(0f, 1000f), true, 0.016f);
                    Assert.AreEqual(1f, helm.Asked, at + ": and gives full ahead");
                    ctl.Track(helm, hold, false, 0.016f);

                    Assert.IsTrue(ctl.TryAnchorHitBox(out RectInt box), at);
                    Rect bank = ctl.PieceRect(ctl.Band.IndexOf(HelmBandPieceKind.Switches));
                    var key = new Vector2(bank.x + box.center.x * ctl.K, bank.yMax - box.center.y * ctl.K);
                    Assert.IsTrue(whole.Contains(key), at + ": the anchor switch is on the screen");
                    foreach (HelmBandPieceKind kind in new[] { HelmBandPieceKind.Compass, HelmBandPieceKind.SounderPlate })
                    {
                        Rect r = ctl.PieceRect(ctl.Band.IndexOf(kind));
                        Assert.IsTrue(r.width > 0f && whole.Contains(r.min) && whole.Contains(r.max - Vector2.one), $"{at}: {kind} is on the screen whole");
                    }
                    for (int i = 0; i < ctl.PieceCount; i++)
                    {
                        if (ctl.Piece(i).Kind == HelmBandPieceKind.Cap || !ctl.Shows(i)) continue;
                        Rect r = ctl.PieceRect(i);
                        Assert.IsTrue(r.xMin >= 0f && r.xMax <= screen.x, $"{at}: {ctl.Piece(i).Kind} is drawn whole or not at all");
                        for (int j = 0; j < i; j++)
                            Assert.IsFalse(ctl.Shows(j) && ctl.PieceRect(j).Overlaps(r), $"{at}: {ctl.Piece(i).Kind} over {ctl.Piece(j).Kind}");
                    }
                    ctl.PressControls(helm, key, in cfg);
                    Assert.AreEqual(1, helm.AnchorPresses, at + ": the anchor switch takes the press");
                }
        }

        private void ReleaseAll()
        {
            foreach (HelmBandController c in _controllers) c.ReleaseTextures();
            _controllers.Clear();
        }

        [Test]
        public void TheSoundersEcho_StandsLowerOverDeeperWater()
        {
            HelmBandController ctl = Band("boat.lobster_boat", out HelmFit fit, BoatEquipment.FishFinderId);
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
            Frame(ctl, new Helm(), seat, in fit, 1f, in cfg, in glance);        // the radar shows its coast on the next step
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

        // What a dash adds is counted beside the shared strips, as in play, where every hull that names one keeps it
        // loaded. HelmDashLibrary.OwnArt can only leave out what a strip in memory holds, and in a long run they may
        // have been dropped before this: her count then took in the parts all boats share as well.
        // Returns every sheet they draw from.
        private static HashSet<Texture2D> HoldTheSharedStrips()
        {
            HelmBandLayoutDef.ResetShipped();
            Assert.IsNotEmpty(HelmBandLayoutDef.Shipped, "premise: there are shared strips");
            var sheets = new HashSet<Texture2D>();
            foreach (HelmBandLayoutDef strip in HelmBandLayoutDef.Shipped)
            {
                // By reference: a dead entry of the same strip would pass for her.
                Assert.IsTrue(HelmBandLayoutDef.Loaded.Any(l => ReferenceEquals(l, strip)), "held: " + strip.Id + ", among " + ListOfLoaded());
                foreach (HelmPieceDef piece in strip.LeftOfWheel.Concat(strip.RightOfWheel).Select(s => s.Art).Append(strip.WheelArt).Where(p => p != null))
                    sheets.UnionWith(piece.Parts.Select(p => p.Sheet).Append(piece.Body).Append(piece.Overlay).Where(s => s != null));
            }
            Assert.IsNotEmpty(sheets, "premise: the shared strips draw from sheets");
            return sheets;
        }

        private static string ListOfLoaded()
            => string.Join(", ", HelmBandLayoutDef.Loaded.Select(l => l != null ? l.Id + " (live)" : l.Id + " (dead)"));

        private static string Named(IEnumerable<Texture2D> sheets)
            => string.Join("\n", sheets.OrderBy(s => s.name, System.StringComparer.Ordinal)
                .Select(s => $"  {s.name} {s.width}x{s.height}{(s.isReadable ? ", and a copy" : "")}"));

        /// <summary>The engine can drop a layout without calling its OnDisable; the entry it leaves is dead, but equal
        /// to the same asset loaded again. Letting a dash go must still spare what the live one draws from.</summary>
        [Test]
        public void AStripLoadedAgain_TakesThePlaceOfItsDeadEntry_AndKeepsItsPieces()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var wheel = ScriptableObject.CreateInstance<HelmPieceDef>();
            var strip = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            var dash = ScriptableObject.CreateInstance<HelmDashDef>();
            _made.AddRange(new Object[] { wheel, strip, dash });
            strip.Id = "helm_band.test_again";
            strip.WheelArt = wheel;
            dash.Wheel = wheel;

            var dead = (HelmBandLayoutDef)typeof(object).GetMethod("MemberwiseClone", Hidden).Invoke(strip, null);
            typeof(Object).GetField("m_CachedPtr", Hidden).SetValue(dead, System.IntPtr.Zero);
            Assert.IsTrue(dead == null && dead.Equals(strip), "premise: dead, and still equal to the live one");
            var loaded = (List<HelmBandLayoutDef>)typeof(HelmBandLayoutDef).GetField("s_loaded", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            loaded.RemoveAll(l => ReferenceEquals(l, strip));
            loaded.Add(dead);

            typeof(HelmBandLayoutDef).GetMethod("OnEnable", Hidden).Invoke(strip, null);       // the asset is loaded again
            try
            {
                Assert.IsTrue(loaded.Any(l => ReferenceEquals(l, strip)), "the live strip is listed");
                Assert.IsFalse(loaded.Any(l => ReferenceEquals(l, dead)), "its dead entry is gone");
                var own = new HashSet<Object>();
                HelmDashLibrary.OwnArt(dash, own);
                Assert.IsFalse(own.Contains(wheel), "the wheel both use is the strip's: letting the dash go must not free it");
            }
            finally { loaded.RemoveAll(l => ReferenceEquals(l, dead)); }
        }

        [Test]
        public void EachDash_HoldsOnlyWhatItDraws()
        {
            HashSet<Texture2D> shared = HoldTheSharedStrips();
            var fleet = new HashSet<Object>();
            long most = 0;
            string heaviest = "";
            foreach (HelmDashDef dash in Hulls().Select(h => HelmDashLibrary.Load(h.Id)).Distinct())
            {
                var own = new HashSet<Object>();
                HelmDashLibrary.OwnArt(dash, own);
                long gpu = 0, cpu = 0;
                foreach (Texture2D t in own.OfType<Texture2D>())
                {
                    long bytes = (long)t.width * t.height * 4;
                    gpu += bytes;
                    if (t.isReadable) cpu += bytes;          // Unity's own copy, which the painter reads in place
                    Assert.IsTrue(!t.isReadable || t.format == TextureFormat.RGBA32, t.name + ": can be read in place");
                }
                foreach (HelmDashStrip strip in dash.Strips)
                    foreach (Texture2D t in strip.Ledges.Select(l => l.Things.Sheet).Concat(new[] { strip.Panel.Sheet, strip.Sill.Sheet, strip.Trim.Sheet, strip.HullLine.Sheet, dash.Tile.Sheet, dash.Caps.Sheet, dash.PlateSheet }))
                        Assert.IsTrue(t == null || !t.isReadable, dash.Id + ": her own pictures are held once");
                Assert.IsEmpty(Named(own.OfType<Texture2D>().Where(shared.Contains)), dash.Id + ": counts sheets of the shared strips as her own. Loaded: " + ListOfLoaded());
                fleet.UnionWith(own);
                if (gpu + cpu > most) heaviest = dash.Id + " holds:\n" + Named(own.OfType<Texture2D>());
                most = System.Math.Max(most, gpu + cpu);
                Debug.Log($"[own dash] {dash.Id}: {gpu / 1048576f:0.00} MB of pictures and {cpu / 1048576f:0.00} MB of copies, {own.OfType<Texture2D>().Count()} sheets");
            }
            Assert.LessOrEqual(most, MostOneDashHolds, "what one boat holds while she is steered: " + heaviest);
            // One dash is held at a time (HelmOwnTillerPlayTests), so the fleet's sum is a figure for the log alone.
            Debug.Log($"[own dash] all of them: {fleet.OfType<Texture2D>().Sum(t => (long)t.width * t.height * 4) / 1048576f:0.0} MB of pictures if ever "
                      + $"held together, {fleet.OfType<Texture2D>().Count()} sheets; the heaviest one alone {most / 1048576f:0.0} MB with its copies");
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
                Assert.Less(a.mean, 1f, id);
                // The best of three, so that another program's stop is not hers; her own stops come every time.
                float worst = a.worst;
                for (int again = 0; again < 2; again++) worst = Mathf.Min(worst, Cost(own, in fit, id).Item2);
                Debug.Log($"[strip cost] {id}: worst frame, best of three runs, {worst:0.00} ms");
                Assert.Less(worst, 8f, id + ": no frame under way costs half a frame's time");
            }
        }

        [Test]
        public void NoFrame_AsksTheSeabedForMoreThanItsShare()
        {
            Sea();
            var sea = new Counted();
            GameServices.TidalTerrain = sea;
            GameServices.Save = new Saved(SaveMigration.NewGame());
            InstrumentLocker.SetRadarPrefs(GameServices.Save.Current, "boat.lobster_boat", new RadarPrefs(false, RadarMode.NorthUp, 0));
            HelmBandController ctl = Band("boat.lobster_boat", out HelmFit fit, Everything);
            var seat = new Seat { Fit = fit, HullId = "boat.lobster_boat", Position = new Vector2(200f, 200f), Depth = 8f };
            HelmOverlaySettings cfg = HelmOverlaySettings.Default;
            HelmBandGlance glance = HelmBandGlance.None;
            int most = 0, all = 0;
            for (int i = 0; i < 300; i++)
            {
                seat.Position += new Vector2(0.2f, 0f);        // some 23 knots
                sea.Asked = 0;
                Frame(ctl, new Helm(), seat, in fit, i / 60f, in cfg, in glance);
                most = Mathf.Max(most, sea.Asked);
                all += sea.Asked;
            }
            Assert.LessOrEqual(most, cfg.DashChartSamplesPerFrame, "chart and radar share it");
            Assert.Greater(all, 4608 + 7680, "premise: both were drawn up");
            Assert.IsTrue(ctl.Screens.HasChart);
            Assert.IsTrue(ctl.Screens.Echoes.Any(e => e.Land), "the radar has the shore");
        }

        private sealed class Counted : ITidalTerrain
        {
            public int Asked;
            public float ElevationAt(Vector2 at) { Asked++; return at.y > 260f ? 2f : -8f; }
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
            public int AnchorPresses;
            public void ToggleAnchor() => AnchorPresses++;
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
            public bool SteerDragActive { get; private set; }
            public void DragSteer(float steer) => SteerDragActive = true;
            public void EndSteerDrag() => SteerDragActive = false;
        }
    }
}
