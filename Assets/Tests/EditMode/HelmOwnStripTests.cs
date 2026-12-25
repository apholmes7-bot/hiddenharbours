using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A hull's own strip, from a dash made in code: which version she draws, that her panel fills
    /// any screen, that each plate lies under its own place, and that a steady frame builds nothing.</summary>
    public class HelmOwnStripTests
    {
        private const string First = "boat.test_first", Sister = "boat.test_sister";
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void AVersion_IsPickedByHull_AndTheOneThatNamesNobodyServesTheRest()
        {
            HelmDashDef dash = Dash();
            var sister = new HelmDashStrip { HullIds = new[] { Sister }, Panel = dash.Strips[0].Panel };
            dash.Strips = new[] { dash.Strips[0], sister };
            Assert.AreSame(sister, dash.StripFor(Sister));
            Assert.AreSame(dash.Strips[0], dash.StripFor(First));
            sister.Panel = default;
            Assert.IsNull(dash.StripFor(Sister), "a version with no panel is not drawn: she keeps the shared strip");
        }

        [Test]
        public void HerPanel_FillsEveryScreen_AndHerPlatesLieUnderTheirPlaces(
            [Values(1280, 1920, 2560, 3440, 3840)] int w)
        {
            int h = w == 3840 ? 2160 : w == 1920 ? 1080 : w == 1280 ? 720 : 1440;
            HelmDashDef dash = Dash();
            HelmOwnStrip strip = Strip(dash);
            var ctl = new HelmBandController();
            HelmFit fit = Fit(SounderKind.Depth, CompassMount.None).WithBandLayout(strip.Layout);
            Assert.IsTrue(HelmBandGeometry.CanDraw(fit.Rig, strip.Layout), "her places are ones the strip can draw");
            ctl.Layout(fit.Rig, strip.Layout, w, h);
            strip.Draw(ctl, in fit, w, h, false);

            int k = HelmBandLayout.K(h), x0 = w / 2 - 640 * k;
            var covered = new List<Rect> { new Rect(x0, 0f, 1280 * k, 144 * k) };
            for (int i = 0; i < strip.Tiles.Count; i++) covered.Add(strip.Tiles.PlaceOf(i));
            covered.Sort((a, b) => a.xMin.CompareTo(b.xMin));
            Assert.LessOrEqual(covered[0].xMin, 0f, "from the port edge");
            Assert.GreaterOrEqual(covered[covered.Count - 1].xMax, w, "to the starboard edge");
            for (int i = 1; i < covered.Count; i++)
                Assert.AreEqual(covered[i - 1].xMax, covered[i].xMin, "neither gap nor overlap");

            // The empty compass shows her blank plate, the fitted sounder none, the tach its seat.
            Assert.AreEqual(2, strip.Plates.Count);
            Rect tach = ctl.PieceRect(ctl.Band.IndexOf(HelmBandPieceKind.Tach));
            Rect compass = ctl.PieceRect(ctl.Band.IndexOf(HelmBandPieceKind.Compass));
            Assert.AreEqual(tach, strip.Plates.PlaceOf(0), "the seat");
            Assert.AreEqual(compass, strip.Plates.PlaceOf(1), "the blank plate");
            strip.Unbind();
        }

        [Test]
        public void ASteadyStrip_BuildsOnce_AndAgainOnlyWhenAMountOrTheLightsChange()
        {
            HelmOwnStrip strip = Strip(Dash());
            var ctl = new HelmBandController();
            HelmFit bare = Fit(SounderKind.None, CompassMount.None), bought = Fit(SounderKind.Depth, CompassMount.None);
            ctl.Layout(bare.Rig, strip.Layout, 1920, 1080);
            for (int i = 0; i < 5; i++) strip.Draw(ctl, in bare, 1920, 1080, false);
            Assert.AreEqual(1, strip.Builds);
            strip.Draw(ctl, in bought, 1920, 1080, false);
            Assert.AreEqual(2, strip.Builds, "a sounder bought: its blank plate goes");
            strip.Draw(ctl, in bought, 1920, 1080, true);
            Assert.AreEqual(3, strip.Builds, "the panel lights");
            strip.Unbind();
        }

        [Test]
        public void AnEmptyMount_IsLeftClearOnHerOwnStrip_AndStaysTheBlankHousingOnTheSharedOne()
        {
            HelmBandLayoutDef own = HelmOwnStrip.LayoutOf(Dash(), Dash().Strips[0]);
            _made.Add(own);
            var helm = new StillHelm();
            foreach ((HelmBandLayoutDef layout, bool clear) in new[] { (own, true), (HelmBandLayoutDef.ShippedFor(ConsoleRigKind.Console), false) })
            {
                var ctl = new HelmBandController();
                HelmFit fit = Fit(SounderKind.None, CompassMount.None).WithBandLayout(layout);
                ctl.Layout(fit.Rig, layout, 1920, 1080);
                HelmBandGlance glance = HelmBandGlance.None;
                ctl.UpdateAndPaint(helm, in fit, 0f, 0.016f, in glance);
                foreach (HelmBandPieceKind kind in new[] { HelmBandPieceKind.SounderPlate, HelmBandPieceKind.Compass })
                {
                    bool empty = ctl.SurfaceOf(ctl.Band.IndexOf(kind)).Pixels.All(c => c.a == 0);
                    Assert.AreEqual(clear, empty, $"{layout.Id} {kind}");
                }
                ctl.ReleaseTextures();
            }
        }

        // ---- the dash made in code -----------------------------------------------------------------

        private static HelmFit Fit(SounderKind sounder, CompassMount compass)
            => new HelmFit(ConsoleRigKind.Console, sounder, compass, false, false);

        private HelmOwnStrip Strip(HelmDashDef dash)
        {
            var root = new GameObject("OwnStripTest", typeof(RectTransform), typeof(Canvas));
            _made.Add(root);
            var strip = new HelmOwnStrip(root.transform);
            strip.Bind(dash, First);
            return strip;
        }

        private HelmDashDef Dash()
        {
            var dash = ScriptableObject.CreateInstance<HelmDashDef>();
            _made.Add(dash);
            dash.Id = "helm_dash.test";
            dash.HullIds = new[] { First, Sister };
            dash.Tile = Picture(64, 144, 2);
            dash.Caps = Picture(16, 144, 2);
            dash.PlateSheet = Sheet(224, 288);
            dash.Plates = new[] { new HelmDashPlate { Width = 112, BlankX = 0, SeatX = 112 } };
            dash.Strips = new[]
            {
                new HelmDashStrip
                {
                    Panel = Picture(1280, 144, 1),
                    LeftOfWheel = new[]
                    {
                        new HelmDashSlot { Kind = HelmBandPieceKind.Cap, Width = 16 },
                        new HelmDashSlot { Kind = HelmBandPieceKind.Tach, Width = 112, Plate = 112, Seat = true },
                        new HelmDashSlot { Kind = HelmBandPieceKind.SounderPlate, Width = 112, Plate = 112 },
                    },
                    RightOfWheel = new[]
                    {
                        new HelmDashSlot { Kind = HelmBandPieceKind.Compass, Width = 112, Plate = 112 },
                        new HelmDashSlot { Kind = HelmBandPieceKind.Drive, Width = 120, Plate = 120 },
                        new HelmDashSlot { Kind = HelmBandPieceKind.Cap, Width = 16 },
                    },
                },
            };
            return dash;
        }

        private HelmDashPicture Picture(int w, int h, int across)
            => new HelmDashPicture { Sheet = Sheet(w * across, h * 2), Cell = new Vector2Int(w, h) };

        private Texture2D Sheet(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _made.Add(t);
            return t;
        }

        private sealed class StillHelm : IHelmControl
        {
            public bool HasHelm => true;
            public bool IsPlayerHelm => true;
            public HelmControlStyle Style => HelmControlStyle.Lever;
            public bool HasAnchor => true;
            public AnchorState AnchorState => AnchorState.Stowed;
            public void ToggleAnchor() { }
            public HelmLeverFinish LeverFinish => default;
            public HelmWheelRim WheelRim => default;
            public HelmFit Fit => HelmFit.None;
            public float Drive => 0f;
            public float Steer => 0f;
            public void StepAhead() { }
            public void StepAstern() { }
            public void SetNeutral() { }
            public void DragDrive(float sig) { }
            public void EndDrag() { }
            public bool SteerDragActive => false;
            public void DragSteer(float steer) { }
            public void EndSteerDrag() { }
        }
    }
}