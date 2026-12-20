using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.UI;

namespace HiddenHarbours.Tests.UI.EditMode
{
    /// <summary>
    /// <b>The band's live wind and speed</b>: a wind dial, a wind-speed dial and a speed log read the
    /// Core seams (<see cref="IHelmInstruments.TryReadWind"/>, the speed over the ground) and pick a
    /// baked frame. The frame counts and full scales are the layout's data
    /// (<see cref="HelmBandDialSpec"/>). The pure mapping runs anywhere; the controller test uploads,
    /// so it needs the editor. No shipped band carries these pieces yet: their art lands with the
    /// instrument kit.
    /// </summary>
    public class HelmBandDialsTests
    {
        private static readonly ConsoleRigKind[] Rigs =
        {
            ConsoleRigKind.Console, ConsoleRigKind.Sport, ConsoleRigKind.Novi, ConsoleRigKind.Cape,
        };

        private sealed class DialHelm : IHelmControl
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

        // ---- the pure mapping -------------------------------------------------------------------------

        [Test]
        public void TheStockDials_Are72FrameAngles_And41FrameSpeeds()
        {
            HelmBandDialSpec d = HelmBandDialSpec.Default;
            Assert.AreEqual(72, d.WindDialFrames, "5 degrees a frame");
            Assert.AreEqual(72, d.CompassFrames, "5 degrees a frame");
            Assert.AreEqual(41, d.WindSpeedFrames);
            Assert.AreEqual(41, d.SpeedLogFrames);
            Assert.Greater(d.WindSpeedFullScaleKn, 0f);
            Assert.Greater(d.SpeedLogFullScaleKn, 0f);
            foreach (HelmBandLayoutDef def in HelmBandLayoutDef.Shipped)
            {
                Assert.AreEqual(72, def.Dials.WindDialFrames, def.Id);
                Assert.AreEqual(41, def.Dials.SpeedLogFrames, def.Id);
            }
        }

        [Test]
        public void AnAngle_PicksTheNearestFrame_ClockwiseFromTheTop()
        {
            Assert.AreEqual(0, HelmBandDials.AngleFrame(0f, 72), "dead ahead / north");
            Assert.AreEqual(1, HelmBandDials.AngleFrame(5f, 72));
            Assert.AreEqual(0, HelmBandDials.AngleFrame(2.4f, 72), "rounds to the nearer frame");
            Assert.AreEqual(1, HelmBandDials.AngleFrame(2.6f, 72));
            Assert.AreEqual(18, HelmBandDials.AngleFrame(90f, 72), "starboard beam");
            Assert.AreEqual(36, HelmBandDials.AngleFrame(180f, 72), "astern");
            Assert.AreEqual(36, HelmBandDials.AngleFrame(-180f, 72), "astern, signed");
            Assert.AreEqual(54, HelmBandDials.AngleFrame(-90f, 72), "port beam: signed angles wrap");
            Assert.AreEqual(71, HelmBandDials.AngleFrame(-5f, 72), "just left of the top");
            Assert.AreEqual(0, HelmBandDials.AngleFrame(358f, 72), "the last half step rounds back to the top");
            Assert.AreEqual(1, HelmBandDials.AngleFrame(365f, 72), "any range");
            Assert.AreEqual(HelmBandDials.Unread, HelmBandDials.AngleFrame(float.NaN, 72));
            Assert.AreEqual(HelmBandDials.Unread, HelmBandDials.AngleFrame(10f, 0));

            // The frame count is data: a 36-frame sheet steps 10 degrees.
            Assert.AreEqual(1, HelmBandDials.AngleFrame(10f, 36));
            Assert.AreEqual(27, HelmBandDials.AngleFrame(-90f, 36));
        }

        [Test]
        public void ASpeed_PicksTheNearestFrame_FromZeroToFullScale_AndHoldsAtTheEnds()
        {
            Assert.AreEqual(0, HelmBandDials.ScaleFrame(0f, 20f, 41), "stopped");
            Assert.AreEqual(20, HelmBandDials.ScaleFrame(10f, 20f, 41), "half scale");
            Assert.AreEqual(40, HelmBandDials.ScaleFrame(20f, 20f, 41), "full scale");
            Assert.AreEqual(40, HelmBandDials.ScaleFrame(35f, 20f, 41), "above full scale holds the last frame");
            Assert.AreEqual(0, HelmBandDials.ScaleFrame(-3f, 20f, 41), "never below zero");
            Assert.AreEqual(1, HelmBandDials.ScaleFrame(0.3f, 20f, 41), "0.3 of a 0.5-knot step rounds up");
            Assert.AreEqual(HelmBandDials.Unread, HelmBandDials.ScaleFrame(float.NaN, 20f, 41));
            Assert.AreEqual(HelmBandDials.Unread, HelmBandDials.ScaleFrame(5f, 0f, 41));
            Assert.AreEqual(HelmBandDials.Unread, HelmBandDials.ScaleFrame(5f, 20f, 1));

            // The frames and the scale are data: an 11-frame 0..40 dial steps 4 knots.
            Assert.AreEqual(5, HelmBandDials.ScaleFrame(20f, 40f, 11));
        }

        [Test]
        public void TheReadings_MapThroughTheSpec()
        {
            HelmBandDialSpec spec = HelmBandDialSpec.Default;
            var wind = new HelmWindReading(-45f, spec.WindSpeedFullScaleKn / 2f, false, 0f, 0f);
            Assert.AreEqual(63, HelmBandDials.WindDialFrame(in wind, in spec), "the APPARENT angle, 45 off the port bow");
            Assert.AreEqual(20, HelmBandDials.WindSpeedFrame(in wind, in spec), "the apparent speed, half scale");
            float halfScaleMps = SailDrive.ToMetresPerSecond(spec.SpeedLogFullScaleKn / 2f);
            Assert.AreEqual(20, HelmBandDials.SpeedLogFrame(halfScaleMps, in spec), "metres a second in, knots on the dial");
            Assert.AreEqual(54, HelmBandDials.CompassFrame(270f, in spec), "west");
        }

        // ---- the band's read path -----------------------------------------------------------------------

        [Test]
        public void NoShippedBand_CarriesAWindOrSpeedPiece_YetSoNoneReadsThem()
        {
            foreach (ConsoleRigKind rig in Rigs)
            {
                var ctl = new HelmBandController();
                ctl.Layout(rig, 1920, 1080);
                Assert.IsFalse(ctl.ReadsWind, rig + ": no wind piece until the art lands");
                Assert.IsFalse(ctl.ReadsSpeed, rig + ": no speed log until the art lands");
            }
        }

        [Test]
        public void ABandWithDialPieces_ShowsTheReadingsFrames_AndRepaintsOnlyOnAFrameChange()
        {
            var def = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            try
            {
                def.Id = "helm_band.test_dials";
                def.Dials = HelmBandDialSpec.Default;
                def.LeftOfWheel = new[]
                {
                    new HelmBandSlot(HelmBandPieceKind.Cap, 16), new HelmBandSlot(HelmBandPieceKind.WindDial, 112),
                    new HelmBandSlot(HelmBandPieceKind.WindSpeed, 104),
                };
                def.RightOfWheel = new[]
                {
                    new HelmBandSlot(HelmBandPieceKind.SpeedLog, 104), new HelmBandSlot(HelmBandPieceKind.Cap, 16),
                };
                var helm = new DialHelm
                {
                    Fit = new HelmFit(ConsoleRigKind.Console, SounderKind.None, CompassMount.None, false, false,
                                      WindInstrumentGrade.Dial, false, def),
                };
                var ctl = new HelmBandController();
                try
                {
                    ctl.Layout(ConsoleRigKind.Console, def, 1920, 1080);
                    Assert.IsTrue(ctl.ReadsWind, "the band carries a wind piece");
                    Assert.IsTrue(ctl.ReadsSpeed, "the band carries a speed log");

                    HelmBandGlance glance = HelmBandGlance.None
                        .WithWind(true, new HelmWindReading(-90f, 20f, false, 0f, 0f))
                        .WithSpeed(true, SailDrive.ToMetresPerSecond(10f));
                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in glance);
                    Assert.AreEqual(54, ctl.WindDialFrameShown, "wind on the port beam");
                    Assert.AreEqual(20, ctl.WindSpeedFrameShown, "20 of 40 knots");
                    Assert.AreEqual(20, ctl.SpeedLogFrameShown, "10 of 20 knots");

                    int uploads = ctl.UploadCount;
                    HelmBandGlance nudged = HelmBandGlance.None
                        .WithWind(true, new HelmWindReading(-89f, 20.2f, false, 0f, 0f))
                        .WithSpeed(true, SailDrive.ToMetresPerSecond(10.1f));
                    Assert.IsFalse(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in nudged),
                        "a reading inside the same frames repaints nothing");
                    Assert.AreEqual(uploads, ctl.UploadCount);

                    HelmBandGlance veered = nudged.WithWind(true, new HelmWindReading(-80f, 20.2f, false, 0f, 0f));
                    Assert.IsTrue(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in veered), "a new frame repaints");
                    Assert.AreEqual(56, ctl.WindDialFrameShown);
                    Assert.AreEqual(uploads + 1, ctl.UploadCount, "only the wind dial uploads");

                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                    Assert.AreEqual(HelmBandDials.Unread, ctl.WindDialFrameShown, "no reading, no frame");
                    Assert.AreEqual(HelmBandDials.Unread, ctl.SpeedLogFrameShown, "no reading, no frame");
                }
                finally
                {
                    ctl.ReleaseTextures();
                }
            }
            finally
            {
                Object.DestroyImmediate(def);
            }
        }

        private static HelmPieceDef Piece(string file)
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HelmPieceDef>(
                "Assets/_Project/Data/Boats/HelmPieces/" + file + ".asset");
            Assert.IsNotNull(def, file);
            return def;
        }

        [Test]
        public void ABandWithDialPieces_DrawsTheirArt_FromTheArtsOwnFrames()
        {
            var def = ScriptableObject.CreateInstance<HelmBandLayoutDef>();
            try
            {
                def.Id = "helm_band.test_dial_art";
                def.Dials = HelmBandDialSpec.Default;
                def.LeftOfWheel = new[]
                {
                    new HelmBandSlot(HelmBandPieceKind.Cap, 16),
                    new HelmBandSlot(HelmBandPieceKind.WindDial, 112, Piece("HelmPieceWind")),
                    new HelmBandSlot(HelmBandPieceKind.WindSpeed, 88, Piece("HelmPieceWindSpeed")),
                };
                def.RightOfWheel = new[]
                {
                    new HelmBandSlot(HelmBandPieceKind.SpeedLog, 88, Piece("HelmPieceSpeed")),
                    new HelmBandSlot(HelmBandPieceKind.Cap, 16),
                };
                var helm = new DialHelm
                {
                    Fit = new HelmFit(ConsoleRigKind.Console, SounderKind.None, CompassMount.None, false, false,
                                      WindInstrumentGrade.Dial, false, def),
                };
                var ctl = new HelmBandController();
                try
                {
                    ctl.Layout(ConsoleRigKind.Console, def, 1920, 1080);
                    foreach (HelmBandPieceKind kind in new[] { HelmBandPieceKind.WindDial, HelmBandPieceKind.WindSpeed,
                                                               HelmBandPieceKind.SpeedLog })
                        Assert.IsTrue(ctl.ArtShown(ctl.Band.IndexOf(kind)), kind + ": drawn from its art");

                    HelmBandGlance glance = HelmBandGlance.None
                        .WithWind(true, new HelmWindReading(0f, 20f, false, 0f, 0f))
                        .WithSpeed(true, SailDrive.ToMetresPerSecond(10f));
                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in glance);
                    Assert.AreEqual(36, ctl.WindDialFrameShown, "the wind dead ahead: the art's frame round((0 + 180) / 5)");
                    Assert.AreEqual(20, ctl.WindSpeedFrameShown, "20 of 40 knots on the art's 41 frames");
                    Assert.AreEqual(20, ctl.SpeedLogFrameShown, "10 of 20 knots on the art's 41 frames");

                    HelmBandGlance beam = glance.WithWind(true, new HelmWindReading(-90f, 20f, false, 0f, 0f));
                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in beam);
                    Assert.AreEqual(18, ctl.WindDialFrameShown, "on the port beam: round((−90 + 180) / 5)");

                    int uploads = ctl.UploadCount;
                    Assert.IsFalse(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, in beam), "a steady reading repaints nothing");
                    Assert.AreEqual(uploads, ctl.UploadCount);

                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                    Assert.AreEqual(HelmBandDials.Unread, ctl.WindDialFrameShown, "no reading, no frame");
                }
                finally
                {
                    ctl.ReleaseTextures();
                }
            }
            finally
            {
                Object.DestroyImmediate(def);
            }
        }

        [Test]
        public void TheGlance_KeepsEveryReading_WhenAnotherIsLaidOver()
        {
            HelmBandGlance g = new HelmBandGlance(true, 12f, false, true)
                .WithFuel(true, 0.5f)
                .WithWind(true, new HelmWindReading(30f, 12f, true, 25f, 10f))
                .WithSpeed(true, 3f)
                .WithFuel(true, 0.25f);
            Assert.IsTrue(g.HasDepth);
            Assert.AreEqual(12f, g.DepthMetres);
            Assert.IsTrue(g.AlarmLit);
            Assert.AreEqual(0.25f, g.Fuel01);
            Assert.IsTrue(g.HasWind);
            Assert.AreEqual(30f, g.WindAngleDeg, "the apparent angle");
            Assert.AreEqual(12f, g.WindKn, "the apparent speed");
            Assert.IsTrue(g.HasSpeed);
            Assert.AreEqual(3f, g.SpeedOverGroundMps);

            var notReady = new MotionInstrumentReading { Status = InstrumentStatus.Off, SpeedOverGroundMps = 4f };
            Assert.IsFalse(g.WithSpeed(in notReady).HasSpeed, "a motion instrument that is not ready reads nothing");
            var ready = new MotionInstrumentReading { Status = InstrumentStatus.Ready, SpeedOverGroundMps = 4f };
            Assert.AreEqual(4f, g.WithSpeed(in ready).SpeedOverGroundMps);
        }
    }
}
