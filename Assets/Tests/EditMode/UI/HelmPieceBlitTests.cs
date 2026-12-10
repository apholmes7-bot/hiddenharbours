using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.UI;

namespace HiddenHarbours.Tests.UI.EditMode
{
    /// <summary>
    /// The band's imported-art path (<see cref="HelmPieceBlit"/>, <see cref="HelmPieceDef"/>), proven on
    /// small sheets made in memory so it holds without the shipped PNGs: the frame table's cell math, the
    /// top-down copy and its clear pixels, the gate that refuses art it cannot draw, the art's own frame
    /// drives, and the controller drawing a slot's art in place of its rig piece.
    /// </summary>
    public class HelmPieceBlitTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void DestroyMade()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            HelmPieceBlit.ResetCache();
        }

        private sealed class ArtHelm : IHelmControl
        {
            public bool HasHelm => true;
            public bool IsPlayerHelm => true;
            public HelmControlStyle Style => HelmControlStyle.Lever;
            public HelmLeverFinish LeverFinish => HelmLeverFinish.Graphite;
            public HelmWheelRim WheelRim => HelmWheelRim.Rubber;
            public HelmFit Fit { get; set; }
            public float Drive { get; set; }
            public float Steer { get; set; }
            public bool HasAnchor { get; set; }
            public AnchorState AnchorState { get; set; } = AnchorState.Stowed;
            public void ToggleAnchor() { }
            public void StepAhead() { }
            public void StepAstern() { }
            public void SetNeutral() { }
            public void DragDrive(float sig) { }
            public void EndDrag() { }
            public bool SteerDragActive => false;
            public void DragSteer(float steer) { }
            public void EndSteerDrag() { }
        }

        // ---- sheets made in memory (top-down px, as the art's frame table counts them) -----------------

        private static Color32 Mark(int a, int b) => new Color32((byte)(10 + a), (byte)(100 + b), 7, 255);

        private Texture2D Sheet(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(new Color32[w * h]);          // all clear
            t.Apply();
            _made.Add(t);
            return t;
        }

        private static void Put(Texture2D t, int x, int y, Color32 c)
        {
            t.SetPixel(x, t.height - 1 - y, c);           // top-down in, Unity's bottom-up rows
        }

        // A piece w px wide: each state cell marked at (1, 2); one part, 2×2 cells, 5 frames on 3
        // columns, 2 lines a state, a day and a night row, each frame marked at its cell's top-left.
        private HelmPieceDef Piece(int w, Vector2Int[] atEach = null, int frames = 5)
        {
            Texture2D body = Sheet(w * HelmPieceDef.StateCells, HelmBandGeometry.H);
            Texture2D overlay = Sheet(w * HelmPieceDef.StateCells, HelmBandGeometry.H);
            for (int s = 0; s < HelmPieceDef.StateCells; s++) Put(body, s * w + 1, 2, Mark(s, 0));
            body.Apply();
            Texture2D strip = Sheet(3 * 2, 2 * 2 * 2);
            var part = new HelmPiecePart
            {
                Name = HelmBandController.NeedlePart, Sheet = strip, At = new Vector2Int(3, 5),
                Cell = new Vector2Int(2, 2), Frames = frames, Columns = 3, LinesPerState = 2, StateRows = 2,
                AtEach = atEach ?? new Vector2Int[0],
            };
            for (int row = 0; row < 2; row++)
                for (int f = 0; f < frames && f < 6; f++)
                {
                    part.CellOrigin(f, row, out int x, out int y);
                    Put(strip, x, y, Mark(f, row));
                }
            strip.Apply();
            var def = ScriptableObject.CreateInstance<HelmPieceDef>();
            def.Id = "helm_piece.test";
            def.Size = new Vector2Int(w, HelmBandGeometry.H);
            def.Body = body;
            def.Overlay = overlay;
            def.Parts = new[] { part };
            _made.Add(def);
            return def;
        }

        private static Color32 At(DrawSurface s, int x, int y) => s.Pixels[y * s.Width + x];

        // ---- the frame table --------------------------------------------------------------------------

        [Test]
        public void AFramesCell_IsCountedAcrossThenDown_StateRowsBelowTheDayFrames()
        {
            var p = new HelmPiecePart { Cell = new Vector2Int(2, 2), Frames = 5, Columns = 3, LinesPerState = 2, StateRows = 2 };
            p.CellOrigin(0, 0, out int x, out int y);
            Assert.AreEqual((0, 0), (x, y));
            p.CellOrigin(4, 0, out x, out y);
            Assert.AreEqual((2, 2), (x, y), "frame 4 wraps to the day row's second line");
            p.CellOrigin(4, 1, out x, out y);
            Assert.AreEqual((2, 6), (x, y), "the night row starts below both day lines");
            p.CellOrigin(1, 5, out x, out y);
            Assert.AreEqual((2, 4), (x, y), "a state row past the sheet's is its last");
            Assert.AreEqual(new Vector2Int(6, 8), p.SheetSizeNeeded);
        }

        [Test]
        public void APart_IsCopiedTopDown_AtItsOffset_AndItsClearPixelsLeaveTheSurface()
        {
            HelmPieceDef def = Piece(8);
            Assert.IsTrue(HelmPieceBlit.TryPrepare(def, 8));
            var s = new DrawSurface(8, HelmBandGeometry.H);
            var under = new Color32(1, 2, 3, 255);
            for (int i = 0; i < s.Pixels.Length; i++) s.Pixels[i] = under;

            HelmPieceBlit.Part(s, 0, def, 0, 4, 1);
            Assert.AreEqual(Mark(4, 1), At(s, 3, 5), "frame 4's night cell, its top-left on the part's offset");
            Assert.AreEqual(under, At(s, 4, 5), "a clear pixel in the cell leaves what was under it");

            HelmPieceBlit.Body(s, 0, def, HelmPieceState.Night);
            Assert.AreEqual(Mark(1, 0), At(s, 1, 2), "the night body cell");
            HelmPieceBlit.Body(s, 0, def, HelmPieceState.Day);
            Assert.AreEqual(Mark(0, 0), At(s, 1, 2), "the day body cell");
        }

        [Test]
        public void AStamp_MovesWithItsFrame_WhenThePartPlacesEachOne()
        {
            HelmPieceDef def = Piece(8, new[] { new Vector2Int(0, 10), new Vector2Int(4, 20), new Vector2Int(6, 30) }, 3);
            Assert.IsTrue(HelmPieceBlit.TryPrepare(def, 8));
            var s = new DrawSurface(8, HelmBandGeometry.H);
            HelmPieceBlit.Part(s, 0, def, 0, 1, 0);
            Assert.AreEqual(Mark(1, 0), At(s, 4, 20), "frame 1 at its own place");
            HelmPieceBlit.Part(s, 2, def, 0, 0, 0);
            Assert.AreEqual(Mark(0, 0), At(s, 2, 10), "…shifted with the piece's left edge");
        }

        [Test]
        public void TheGate_RefusesArtItCannotDraw()
        {
            Assert.IsFalse(HelmPieceBlit.TryPrepare(null, 112), "no art");
            HelmPieceDef good = Piece(8);
            Assert.IsFalse(HelmPieceBlit.TryPrepare(good, 7), "wider than its room");
            Assert.IsTrue(HelmPieceBlit.TryPrepare(good, 8));

            HelmPieceDef shortSheet = Piece(8);
            HelmPiecePart p = shortSheet.Parts[0];
            p.Columns = 4;                                   // the strip holds 3
            shortSheet.Parts[0] = p;
            Assert.IsFalse(HelmPieceBlit.TryPrepare(shortSheet, 8), "a frame table bigger than its sheet");

            HelmPieceDef tooManyFrames = Piece(8);
            p = tooManyFrames.Parts[0];
            p.Frames = 7;                                    // 3 columns × 2 lines = 6 cells
            tooManyFrames.Parts[0] = p;
            Assert.IsFalse(HelmPieceBlit.TryPrepare(tooManyFrames, 8), "more frames than cells");

            HelmPieceDef noBody = Piece(8);
            noBody.Body = null;
            Assert.IsFalse(HelmPieceBlit.TryPrepare(noBody, 8), "no housing");

            HelmPieceDef shortPiece = Piece(8);
            shortPiece.Size = new Vector2Int(8, 100);
            Assert.IsFalse(HelmPieceBlit.TryPrepare(shortPiece, 8), "a band piece is the band's height");
        }

        // ---- the art's drives -------------------------------------------------------------------------

        [Test]
        public void TheNeedle_And_TheWheel_FollowTheArtsOwnDrives()
        {
            Assert.AreEqual(0, HelmPieceBlit.NeedleFrame(0f, 49));
            Assert.AreEqual(48, HelmPieceBlit.NeedleFrame(1f, 49));
            Assert.AreEqual(24, HelmPieceBlit.NeedleFrame(0.5f, 49));
            Assert.AreEqual(0, HelmPieceBlit.NeedleFrame(-3f, 25), "clamped");
            Assert.AreEqual(24, HelmPieceBlit.NeedleFrame(9f, 25), "clamped");

            Assert.AreEqual(0, HelmPieceBlit.WheelStamp(0.0, 192));
            Assert.AreEqual(1, HelmPieceBlit.WheelStamp(1.875, 192), "1.875 degrees a stamp");
            Assert.AreEqual(191, HelmPieceBlit.WheelStamp(-1.875, 192), "the other way wraps");
            Assert.AreEqual(0, HelmPieceBlit.WheelStamp(360.0, 192));
            Assert.AreEqual(0, HelmPieceBlit.WheelStamp(0.9, 192));
            Assert.AreEqual(1, HelmPieceBlit.WheelStamp(0.94, 192), "half a stamp rounds up");
            Assert.AreEqual(8, HelmPieceBlit.WheelStamp(15.0, 192) % 24, "15 degrees = spokes frame 8");
        }

        // ---- the controller ---------------------------------------------------------------------------

        [Test]
        public void ASlotThatNamesArt_IsDrawnFromIt_AndRepaintsOnlyOnItsFrame()
        {
            HelmPieceDef tach = Piece(8, null, 5);
            HelmPieceDef gear = Piece(HelmBandGeometry.GearW, new[] { new Vector2Int(5, 31), new Vector2Int(5, 62), new Vector2Int(5, 93) }, 3);
            HelmPiecePart lit = gear.Parts[0];
            lit.Name = HelmBandController.LitPart;
            gear.Parts[0] = lit;

            var layout = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            _made.Add(layout);
            layout.Id = "helm_band.test_art";
            layout.LeftOfWheel = new[] { new HelmBandSlot(HelmBandPieceKind.Cap, 16), new HelmBandSlot(HelmBandPieceKind.Tach, 8, tach) };
            layout.RightOfWheel = new[] { new HelmBandSlot(HelmBandPieceKind.Drive, 120, gear), new HelmBandSlot(HelmBandPieceKind.Cap, 16) };
            var helm = new ArtHelm
            {
                Fit = new HelmFit(ConsoleRigKind.Console, SounderKind.None, CompassMount.None, false, false,
                                  WindInstrumentGrade.None, false, layout),
            };
            var ctl = new HelmBandController();
            try
            {
                ctl.Layout(ConsoleRigKind.Console, layout, 1920, 1080);
                int ti = ctl.Band.IndexOf(HelmBandPieceKind.Tach), di = ctl.Band.IndexOf(HelmBandPieceKind.Drive);
                Assert.IsTrue(ctl.ArtShown(ti), "the tach draws its art");
                Assert.IsTrue(ctl.ArtShown(di), "the drive's gear column draws its art");
                Assert.IsFalse(ctl.ArtShown(ctl.Band.WheelIndex), "a wheel with no art keeps the rig's");

                helm.Drive = 0.6f;
                ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                DrawSurface t = ctl.SurfaceOf(ti);
                Assert.AreEqual(Mark(0, 0), At(t, 1, 2), "the day housing");
                // rpm = 0.11 + 0.89 · 0.6 = 0.644 of 4 steps: frame 3.
                Assert.AreEqual(Mark(3, 0), At(t, 3, 5), "the needle's frame for the rpm");
                DrawSurface d = ctl.SurfaceOf(di);
                Assert.AreEqual(Mark(0, 0), At(d, HelmBandGeometry.GearX + 5, 31), "ahead: the top lamp lit");
                Assert.AreEqual(HelmBandController.GearForward, ctl.GearShown, "the gear seam still reads the sign");

                int uploads = ctl.UploadCount;
                helm.Drive = 0.61f;                          // the same needle frame; the lever's step moves
                ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                Assert.AreEqual(Mark(3, 0), At(t, 3, 5));
                Assert.LessOrEqual(ctl.UploadCount - uploads, 1, "the tach's frame held: at most the drive repaints");

                helm.Drive = -0.5f;
                ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                Assert.AreEqual(Mark(2, 0), At(d, HelmBandGeometry.GearX + 5, 93), "astern: the bottom lamp lit");
            }
            finally
            {
                ctl.ReleaseTextures();
            }
        }
    }
}
