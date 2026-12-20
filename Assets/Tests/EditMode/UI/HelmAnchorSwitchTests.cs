using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.UI;

namespace HiddenHarbours.Tests.UI.EditMode
{
    /// <summary>
    /// <b>The helm's anchor switch</b> — the diegetic ground-tackle control (ADR 0039), in both helm
    /// families and without a canvas:
    ///
    /// <list type="bullet">
    ///   <item><b>Where it sits.</b> The skiffs' third switch bat is DERIVED from the rig's own panel
    ///   numbers rather than measured, so this pins the derivation: same bat, same row, same tell-tale
    ///   line as DECK/SPOT, centred on the panel's own centreline — and clear of both of them and of
    ///   the ignition key. The pilothouse's is the rigs' already-authored <c>ANCH</c> breaker, so this
    ///   pins that it really is the fourth rocker of the port column and nothing has slid.</item>
    ///   <item><b>A press on it flicks the tackle</b> — one <c>ToggleAnchor</c>, through the Core seam,
    ///   with no drag session left open — wherever the band's switches piece puts it (H2: the band
    ///   crops the switch panel from the same dash raster, so the switch is the same switch).</item>
    ///   <item><b>A hull with no hook has no switch</b>, and pressing where one would be does nothing:
    ///   the pilothouse draws its ANCH breaker either way (it is authored panel furniture), so the
    ///   press has to be gated on the DATA and not only on the box.</item>
    ///   <item><b>The repaint key</b> follows the tackle: the chrome rebakes when the hook goes over
    ///   the side, the band re-cuts its switches piece alone, and then it costs nothing again
    ///   (rule 7).</item>
    /// </list>
    /// </summary>
    public class HelmAnchorSwitchTests
    {
        private static HelmOverlaySettings Cfg => HelmOverlaySettings.Default;

        // ---- doubles -------------------------------------------------------------------------------

        /// <summary>A helm that records what the band asked of it. Everything but the ground tackle is
        /// parked: these tests are about the switch.</summary>
        private sealed class SwitchHelm : IHelmControl
        {
            public int Toggles;
            public int DriveWrites;
            public int SteerSessions;

            public bool HasHelm => true;
            public bool IsPlayerHelm => true;
            public HelmControlStyle Style => HelmControlStyle.Lever;
            public HelmLeverFinish LeverFinish => HelmLeverFinish.Graphite;
            public HelmWheelRim WheelRim => HelmWheelRim.Rubber;
            public HelmFit Fit { get; set; }
            public float Drive => 0f;
            public float Steer => 0f;

            public bool HasAnchor { get; set; } = true;
            public AnchorState AnchorState { get; set; } = AnchorState.Stowed;
            public void ToggleAnchor() => Toggles++;

            public void StepAhead() { }
            public void StepAstern() { }
            public void SetNeutral() { }
            public void DragDrive(float sig) => DriveWrites++;
            public void EndDrag() { }
            public bool SteerDragActive => false;
            public void DragSteer(float steer) => SteerSessions++;
            public void EndSteerDrag() { }
        }

        private static Vector2 CentreOfSwitch(ConsoleRigKind rig)
        {
            Assert.IsTrue(HelmDashGeometry.TryAnchorSwitchBox(rig, out int x, out int y, out int w, out int h),
                $"{rig} must offer an anchor switch box");
            return new Vector2(x + w / 2f, y + h / 2f);
        }

        // ---- 1. where it sits ----------------------------------------------------------------------

        [Test]
        public void TheSkiffBat_IsDerivedFromTheRigsOwnSwitchPanel_NotMeasured()
        {
            // Every number is a function of consoleRig.js:157-162 (== sportRig.js), which is what makes
            // this an extension of the rig rather than a second opinion about it.
            Assert.That(HelmDashGeometry.AnchCx,
                Is.EqualTo((HelmDashGeometry.DeckCx + HelmDashGeometry.SpotCx) / 2),
                "the third bat sits midway between the two it joins");
            Assert.That(HelmDashGeometry.AnchCx, Is.EqualTo(98));
            // The two independent derivations agree to a pixel — the panel's own centreline and the
            // ignition key both sit at 97. That agreement is the evidence the position is the real one
            // and not a number that happened to fit.
            Assert.That(Mathf.Abs(HelmDashGeometry.AnchCx - (HelmDashGeometry.SwX + HelmDashGeometry.SwW / 2)),
                Is.LessThanOrEqualTo(1), "…which is also the switch panel's centreline");
            Assert.That(Mathf.Abs(HelmDashGeometry.AnchCx - HelmDashGeometry.StartCx),
                Is.LessThanOrEqualTo(1), "…and the ignition key's");
            Assert.That(HelmDashGeometry.AnchW, Is.EqualTo(HelmDashGeometry.DeckW), "the same bat");
            Assert.That(HelmDashGeometry.AnchH, Is.EqualTo(HelmDashGeometry.DeckH));
            Assert.That(HelmDashGeometry.AnchY, Is.EqualTo(HelmDashGeometry.DeckY), "the same row");
            Assert.That(HelmDashGeometry.AnchLampY, Is.EqualTo(HelmDashGeometry.DeckLampY),
                "…and the same tell-tale line");
            Assert.That(HelmDashGeometry.AnchX,
                Is.EqualTo(HelmDashGeometry.AnchCx - HelmDashGeometry.AnchW / 2));
        }

        [Test]
        public void TheSkiffBat_FitsBetweenTheTwoLights_InsideThePanel_AndClearOfTheKey()
        {
            int l = HelmDashGeometry.DeckX + HelmDashGeometry.DeckW;   // DECK's right edge, 80
            int r = HelmDashGeometry.SpotX;                            // SPOT's left edge, 116
            Assert.Greater(HelmDashGeometry.AnchX, l, "the ANCH bat must not overlap the DECK bat");
            Assert.Less(HelmDashGeometry.AnchX + HelmDashGeometry.AnchW, r, "…nor the SPOT bat");

            // Evenly spaced: the three bats land at 69 / 98 / 127, so the gap either side of the new
            // one is the same 7 px — the reason the derivation lands where a hand-placed switch would.
            int gapLeft = HelmDashGeometry.AnchX - l;
            int gapRight = r - (HelmDashGeometry.AnchX + HelmDashGeometry.AnchW);
            Assert.That(gapLeft, Is.EqualTo(gapRight), "evenly spaced inside the row");
            Assert.Greater(gapLeft, 0, "…with real air either side, not a shared edge");

            // Inside the panel, and below the ignition key's circle (the key's bow reaches UP from cy).
            Assert.GreaterOrEqual(HelmDashGeometry.AnchX, HelmDashGeometry.SwX);
            Assert.LessOrEqual(HelmDashGeometry.AnchLampY + 10, HelmDashGeometry.SwY + HelmDashGeometry.SwH);
            Assert.Greater(HelmDashGeometry.AnchY,
                           HelmDashGeometry.StartCy + HelmDashGeometry.StartR,
                           "the bat starts below the ignition key, never under it");
        }

        [Test]
        public void ThePilothouseSwitch_IsTheRigsOwnAuthoredANCHBreaker()
        {
            // noviRig.js == capeRig.js: ColA = { DECK, BILGE, NAV, ANCH, PUMP, HORN }. The windlass
            // switch is that fourth rocker, wired — not a new control drawn over the bank.
            Assert.That(HelmDashGeometry.PilotAnchorRow, Is.EqualTo(3));
            Assert.That(HelmDashGeometry.PilotAnchorCol, Is.EqualTo(0), "the PORT column");
            Assert.Less(HelmDashGeometry.PilotAnchorRow, HelmDashGeometry.PilotRockRows);

            HelmDashGeometry.PilotRockerBox(HelmDashGeometry.PilotAnchorRow, HelmDashGeometry.PilotAnchorCol,
                                            out int x, out int y, out int w, out int h);
            Assert.That(x, Is.EqualTo(HelmDashGeometry.PilotRockColA));
            Assert.That(y, Is.EqualTo(HelmDashGeometry.PilotRockRow0
                                      + 3 * HelmDashGeometry.PilotRockDy + HelmDashGeometry.PilotTOPPAD));
            Assert.That(w, Is.EqualTo(HelmDashGeometry.PilotRockW));
            Assert.That(h, Is.EqualTo(HelmDashGeometry.PilotRockH));

            // …and it is genuinely inside the breaker bank it belongs to.
            Assert.GreaterOrEqual(x, HelmDashGeometry.PilotBankX);
            Assert.LessOrEqual(x + w, HelmDashGeometry.PilotBankX + HelmDashGeometry.PilotBankW);
            Assert.LessOrEqual(y + h,
                HelmDashGeometry.PilotBankY + HelmDashGeometry.PilotBankH + HelmDashGeometry.PilotTOPPAD);
        }

        [Test]
        public void EveryConsoledRig_OffersASwitchBox_AndAHullWithNoConsoleOffersNone()
        {
            foreach (ConsoleRigKind rig in new[] { ConsoleRigKind.Console, ConsoleRigKind.Sport,
                                                   ConsoleRigKind.Novi, ConsoleRigKind.Cape })
            {
                Assert.IsTrue(HelmDashGeometry.TryAnchorSwitchBox(rig, out int x, out int y, out int w, out int h),
                    $"{rig} draws a dash, so it has somewhere to put the switch");
                Assert.Greater(w, 0);
                Assert.Greater(h, 0);
                Assert.GreaterOrEqual(x, 0);
                Assert.GreaterOrEqual(y, 0);
                Assert.LessOrEqual(x + w, HelmDashGeometry.CanvasW(rig), $"{rig}: switch off the card");
                Assert.LessOrEqual(y + h, HelmDashGeometry.CanvasH(rig), $"{rig}: switch off the card");
            }

            // The rowed dory: no console, so no box at all rather than a defaulted one. Her tackle
            // answers to the anchor key instead — the whole reason that key still exists.
            Assert.IsFalse(HelmDashGeometry.TryAnchorSwitchBox(ConsoleRigKind.None, out _, out _, out _, out _));
            Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(ConsoleRigKind.None, new Vector2(97, 402)));
        }

        [Test]
        public void TheHitBox_TakesItsOwnSwitch_AndNothingElse()
        {
            foreach (ConsoleRigKind rig in new[] { ConsoleRigKind.Console, ConsoleRigKind.Sport,
                                                   ConsoleRigKind.Novi, ConsoleRigKind.Cape })
            {
                Assert.IsTrue(HelmDashGeometry.IsOnAnchorSwitch(rig, CentreOfSwitch(rig)), $"{rig}: centre");

                HelmDashGeometry.TryAnchorSwitchBox(rig, out int x, out int y, out int w, out int h);
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(x - 2, y + h / 2f)),
                    $"{rig}: two pixels to port is not the switch");
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(x + w + 2, y + h / 2f)));
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(x + w / 2f, y - 2)));
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(x + w / 2f, y + h + 2)));

                // The wheel is the control it could most plausibly be stolen from / by, and its grab
                // surface is a RADIUS with an owner-tunable pad — so this is the pair that has to be
                // measured rather than assumed, in both directions.
                HelmDashGeometry.WheelHub(rig, out int hx, out int hy);
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(hx, hy)),
                    $"{rig}: the wheel hub is not the anchor switch");
                Assert.IsFalse(HelmDashGeometry.IsOnWheel(rig, CentreOfSwitch(rig),
                                                          HelmWheelSettings.Default.RimGrabPadPx),
                    $"{rig}: the switch sits clear of the wheel's grab circle at the shipped pad");
            }

            // On the skiffs it must also not eat the two working lights (the whole reason it needed a
            // position of its own rather than borrowing one).
            foreach (ConsoleRigKind rig in new[] { ConsoleRigKind.Console, ConsoleRigKind.Sport })
            {
                float y = HelmDashGeometry.DeckY + HelmDashGeometry.DeckH / 2f + HelmDashGeometry.TOPPAD;
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(HelmDashGeometry.DeckCx, y)),
                    $"{rig}: the DECK bat is not the anchor switch");
                Assert.IsFalse(HelmDashGeometry.IsOnAnchorSwitch(rig, new Vector2(HelmDashGeometry.SpotCx, y)),
                    $"{rig}: nor the SPOT bat");
            }
        }

        // ---- 2. the press ---------------------------------------------------------------------------

        private const int ScreenW = 1920, ScreenH = 1080;

        /// <summary>A band laid out on a 1080p screen for this rig and painted once, exactly as the
        /// host drives it every frame (the paint is what tells the band the hull's tackle).</summary>
        private static HelmBandController BandOn(ConsoleRigKind rig, SwitchHelm helm)
        {
            var ctl = new HelmBandController();
            helm.Fit = new HelmFit(rig, SounderKind.None, CompassMount.None, false, false);
            ctl.Layout(rig, ScreenW, ScreenH);
            ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
            return ctl;
        }

        /// <summary>The centre of the band's anchor switch in screen px (y up): the switches piece's
        /// rect, and the hit box inside it (piece px, y down) at the band's scale.</summary>
        private static Vector2 CentreOfBandSwitch(HelmBandController ctl, ConsoleRigKind rig)
        {
            Assert.IsTrue(ctl.TryAnchorHitBox(out RectInt b), $"{rig} must offer an anchor hit box");
            Rect r = ctl.PieceRect(HelmBandGeometry.IndexOf(rig, HelmBandPieceKind.Switches));
            int k = ctl.K;
            return new Vector2(r.xMin + (b.x + b.width / 2f) * k, r.yMax - (b.y + b.height / 2f) * k);
        }

        [Test]
        public void APressOnTheSwitch_FlicksTheTackleOnce_AndOpensNoDragSession()
        {
            foreach (ConsoleRigKind rig in new[] { ConsoleRigKind.Console, ConsoleRigKind.Sport,
                                                   ConsoleRigKind.Novi, ConsoleRigKind.Cape })
            {
                var helm = new SwitchHelm();
                HelmOverlaySettings cfg = Cfg;
                HelmBandController ctl = BandOn(rig, helm);
                try
                {
                    Assert.IsTrue(ctl.PressControls(helm, CentreOfBandSwitch(ctl, rig), in cfg),
                        $"{rig}: the switch takes the press");
                    Assert.That(helm.Toggles, Is.EqualTo(1), $"{rig}: one flick, one toggle");
                    Assert.That(helm.DriveWrites, Is.EqualTo(0), $"{rig}: a switch is not the lever");
                    Assert.That(helm.SteerSessions, Is.EqualTo(0), $"{rig}: nor the wheel");
                    Assert.IsFalse(ctl.Interacting,
                        $"{rig}: a switch is a discrete flick — it must leave no drag session behind");
                }
                finally
                {
                    ctl.ReleaseTextures();
                }
            }
        }

        [Test]
        public void AHullWithNoHook_HasNoSwitchDrawn_AndThePressDoesNothing()
        {
            // The pilothouse is the case that matters: its ANCH breaker is authored panel furniture and
            // is drawn whether or not this boat has tackle, so the box alone would happily take a press
            // and reach for an anchor that is not there.
            var helm = new SwitchHelm { HasAnchor = false };
            HelmOverlaySettings cfg = Cfg;
            HelmBandController ctl = BandOn(ConsoleRigKind.Novi, helm);
            try
            {
                Assert.IsFalse(ctl.AnchorSwitchShown, "nothing to switch");
                Assert.IsFalse(ctl.PressControls(helm, CentreOfBandSwitch(ctl, ConsoleRigKind.Novi), in cfg),
                    "…and nothing else in the switches piece takes the press");
                Assert.That(helm.Toggles, Is.EqualTo(0), "no hook, no flick");
            }
            finally
            {
                ctl.ReleaseTextures();
            }
        }

        // ---- 2b. the switch art ------------------------------------------------------------------------

        private static Color32[] SwitchPixels(HelmBandController ctl)
        {
            int si = ctl.Band.IndexOf(HelmBandPieceKind.Switches);
            return (Color32[])ctl.SurfaceOf(si).Pixels.Clone();
        }

        private static int Changed(Color32[] a, Color32[] b, int width, RectInt inside, out int outside)
        {
            int n = 0;
            outside = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Equals(b[i])) continue;
                int x = i % width, y = i / width;
                if (inside.Contains(new Vector2Int(x, y))) n++;
                else outside++;
            }
            return n;
        }

        [Test]
        public void TheArtBank_ThrowsOnlyTheAnchorRocker_AndCapsItOnAHullWithNoHook()
        {
            foreach (ConsoleRigKind rig in new[] { ConsoleRigKind.Console, ConsoleRigKind.Novi })
            {
                var helm = new SwitchHelm();
                HelmBandController ctl = BandOn(rig, helm);
                try
                {
                    int si = ctl.Band.IndexOf(HelmBandPieceKind.Switches);
                    Assert.IsTrue(ctl.ArtShown(si), $"{rig}: the switch bank draws from its art");
                    Assert.IsTrue(ctl.TryAnchorHitBox(out RectInt hit), $"{rig}: the art's anchor socket");
                    int w = ctl.SurfaceOf(si).Width;
                    Color32[] stowed = SwitchPixels(ctl);

                    helm.AnchorState = AnchorState.Set;
                    ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None);
                    Assert.Greater(Changed(stowed, SwitchPixels(ctl), w, hit, out int stray), 0,
                        $"{rig}: the anchor rocker is drawn thrown");
                    Assert.AreEqual(0, stray, $"{rig}: …and nothing outside its socket moves");

                    var bare = new SwitchHelm { HasAnchor = false };
                    HelmBandController none = BandOn(rig, bare);
                    try
                    {
                        Assert.Greater(Changed(stowed, SwitchPixels(none), w, hit, out int strayCap), 0,
                            $"{rig}: no hook draws the blank cap in the anchor's socket");
                        Assert.AreEqual(0, strayCap, $"{rig}: …and leaves the other rockers as they were");
                        Assert.IsFalse(none.AnchorSwitchShown, $"{rig}: no switch is shown");
                    }
                    finally
                    {
                        none.ReleaseTextures();
                    }
                }
                finally
                {
                    ctl.ReleaseTextures();
                }
            }
        }

        // ---- 3. the repaint key ---------------------------------------------------------------------

        [Test]
        public void TheChrome_RebakesWhenTheHookGoesOverTheSide_AndThenCostsNothing()
        {
            var helm = new SwitchHelm();
            var ctl = new HelmBandController();
            try
            {
                helm.Fit = new HelmFit(ConsoleRigKind.Console, SounderKind.None, CompassMount.None, false, false);
                ctl.Layout(ConsoleRigKind.Console, ScreenW, ScreenH);

                Assert.IsTrue(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "the first paint always draws");
                Assert.IsTrue(ctl.AnchorSwitchShown, "she carries a hook, so a switch is drawn");
                Assert.IsFalse(ctl.AnchorShown, "…stowed");

                Assert.IsFalse(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "a steady band repaints nothing (rule 7)");

                helm.AnchorState = AnchorState.Set;
                int before = ctl.UploadCount;
                Assert.IsTrue(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "the hook going down lights the switch, which is a chrome rebake");
                Assert.That(ctl.UploadCount - before, Is.EqualTo(1),
                    "…and the band re-cuts its switches piece alone, not the tach or the fuel beside it");
                Assert.IsTrue(ctl.AnchorShown);
                Assert.IsFalse(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "…and then costs nothing again while she lies to it");

                // Dragging is still DOWN as far as the switch is concerned — the drag cue is the red
                // rode and the toast, not a second switch state — so it must NOT keep repainting.
                helm.AnchorState = AnchorState.Dragging;
                Assert.IsFalse(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "set → dragging is the same switch position; no rebake");

                helm.AnchorState = AnchorState.Stowed;
                Assert.IsTrue(ctl.UpdateAndPaint(helm, helm.Fit, 0f, 0.016f, HelmBandGlance.None),
                    "weighing her puts the switch back");
                Assert.IsFalse(ctl.AnchorShown);
            }
            finally
            {
                ctl.ReleaseTextures();
            }
        }
    }
}
