using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The oars' foam is the one foam</b> (the owner, 2026-11-19: "wake foam should be the same as any
    /// foam, not a drawn special piece speical to just the wake. there needs to be consistency amongst the
    /// in game foam"). With the sheet's oar dial on, a blade going in, pulling and coming out lays foam into
    /// the sea's foam buffer (through the Core <see cref="FoamSplashes"/> seam) and the oars draw no foam
    /// pictures or rings of their own. Driven by the real stroke, as <see cref="DoryOarSplashTests"/> is.
    /// </summary>
    public class OarFoamSheetTests
    {
        // The dory's own facts, as DoryOarSplashTests reads them: oarlock z 0.58808 m
        // (DoryOarPortPropMesh.PivotLocalMeters) over a 0.11 m resting draught.
        private const float LockHeight = 0.58808f - 0.11f;
        private const float Dt = 1f / 60f;
        private const string EmitterPath = "Assets/_Project/Code/Boats/DoryOarSplashEmitter.cs";

        private static DoryOarSplashSystem NewSystem(in OarSplashConfig cfg)
            => new DoryOarSplashSystem(cfg.FoamPoolSize, cfg.DropletPoolSize, cfg.RipplePoolSize, cfg.DripPoolSize);

        private static DoryOarSplashSystem.OarFrame Frame(float phase, in OarSplashConfig cfg, int side, Vector2 boat)
        {
            DoryOarMeshPose.Pose pose = DoryOarMeshPose.Row(phase / DoryOarMath.StrokeColumns);
            var outboard = new Vector2(side, 0f);
            return new DoryOarSplashSystem.OarFrame
            {
                Stroking = true,
                BladeHeightMeters = DoryOarSplashMath.BladeHeightMeters(LockHeight, cfg.BladeReachMeters, pose.DipDegrees),
                BladeWorld = boat + outboard * 1.2f + new Vector2(0f, -0.3f * Mathf.Sin(phase)),
                TipOnWaterWorld = boat + outboard * 1.45f,
                Outboard = outboard,
                Aft = Vector2.down,
                Effort01 = 1f,
                StrokeDirection = 1f,
                GroundSquash = 0.87f,
                HeightToScreen = 0.5f,
            };
        }

        private delegate void StepWatch(DoryOarSplashSystem sys, bool portIn);

        private static void Row(DoryOarSplashSystem sys, in OarSplashConfig cfg, in FoamSheetSettings sheet,
                                int strokes, StepWatch each = null)
        {
            float fps = DoryOarMath.DefaultStrokeFramesPerSecond;
            float phase = DoryOarMath.StrokeColumns * 0.5f;
            int steps = Mathf.RoundToInt(strokes * DoryOarMath.StrokeColumns / (fps * Dt));
            Vector2 boat = Vector2.zero;
            for (int i = 0; i < steps; i++)
            {
                phase = DoryOarMath.AdvanceStrokePhase(phase, 1f, fps, Dt, DoryOarMath.StrokeColumns);
                boat += Vector2.up * (2f * Dt);
                var port = Frame(phase, cfg, -1, boat);
                var star = Frame(phase, cfg, +1, boat);
                sys.Step(in port, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
                each?.Invoke(sys, DoryOarSplashMath.IsImmersed(port.BladeHeightMeters));
            }
        }

        [Test]
        public void TheOarSplash_DepositsIntoTheSharedSheet_AtTheCatchThePullAndTheRelease()
        {
            OarSplashConfig cfg = OarSplashConfig.Default;
            FoamSheetSettings sheet = FoamSheetSettings.Default;
            Assert.IsTrue(sheet.OarJoinsSheet, "the shipped dials join the oars to the sheet");
            sheet.OarCatchGrowSeconds = 0f;   // the catch all at once, so its frame carries the burst's size
            var sys = NewSystem(in cfg);
            int pull = 0, release = 0, catches = 0, lastCatch = 0, lastRelease = 0;
            float biggest = 0f;
            Row(sys, cfg, sheet, 3, (s, portIn) =>
            {
                bool laid = s.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var d);
                int c = s.CatchCount(DoryOarSplashSystem.Port), r = s.ReleaseCount(DoryOarSplashSystem.Port);
                if (laid)
                {
                    Assert.Greater(d.Vigour, 0f, "a working blade marks its foam fresh");
                    // The catch and the release lay the burst's size; the pull lays the narrower smear.
                    if (c > lastCatch)
                    {
                        catches++;
                        biggest = Mathf.Max(biggest, d.Amount);
                        Assert.AreEqual(sheet.OarCatchRadius, d.Radius, 1e-6f, "the catch's burst is the dial's size");
                    }
                    else if (r > lastRelease)
                    {
                        release++;
                        Assert.AreEqual(sheet.OarCatchRadius, d.Radius, 1e-6f, "the release's burst is the dial's size");
                    }
                    else if (portIn)
                    {
                        pull++;
                        Assert.AreEqual(sheet.OarRadius, d.Radius, 1e-6f, "the pull's smear is the dial's size");
                    }
                }
                else
                {
                    Assert.IsFalse(portIn && c == lastCatch && c > 0, "a blade in the water always lays foam");
                    Assert.IsFalse(r > lastRelease, "a release always leaves foam");
                }
                lastCatch = c; lastRelease = r;
            });
            Assert.Greater(catches, 0, "no catch laid foam");
            Assert.Greater(pull, 0, "no pull laid foam");
            Assert.Greater(release, 0, "no release laid foam");
            Assert.GreaterOrEqual(biggest, sheet.OarCatch * cfg.MinStrength, "the catch lays its own white");
        }

        [Test]
        public void NoFoamPuffsPuddlesOrRings_AreLaidByTheOars_WhenTheyJoinTheSheet()
        {
            OarSplashConfig cfg = OarSplashConfig.Default;
            var sys = NewSystem(in cfg);
            int droplets = 0;
            Row(sys, cfg, FoamSheetSettings.Default, 3, (s, _) =>
            {
                Assert.AreEqual(0, s.Foam.AliveCount, "no foam puff (a FoamRaft blob) is laid by the oars");
                Assert.AreEqual(0, s.Ripples.AliveCount, "no drawn ring is laid by the oars");
                droplets = Mathf.Max(droplets, s.Droplets.AliveCount);
            });
            Assert.Greater(droplets, 0, "the catch still throws a little water");
        }

        [Test]
        public void WithTheOarDialOff_TheOlderPuffsComeBack_AndNothingGoesToTheSheet()
        {
            OarSplashConfig cfg = OarSplashConfig.Default;
            FoamSheetSettings sheet = FoamSheetSettings.Default;
            sheet.Oar = 0f;
            var sys = NewSystem(in cfg);
            int foam = 0;
            Row(sys, cfg, sheet, 2, (s, portIn) =>
            {
                Assert.IsFalse(s.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var p));
                Assert.IsFalse(s.TryGetSheetDeposit(DoryOarSplashSystem.Starboard, out var q));
                foam = Mathf.Max(foam, s.Foam.AliveCount);
            });
            Assert.Greater(foam, 0, "the A/B path still draws its puffs");
            Assert.IsTrue(DoryOarSplashEmitter.DrawsFoamPictures(in sheet));
            Assert.IsFalse(DoryOarSplashEmitter.DrawsFoamPictures(FoamSheetSettings.Default));
        }

        [Test]
        public void NoFoamRaftSprite_IsSpawnedByTheOars_WhenTheyJoinTheSheet()
        {
            string src = File.ReadAllText(EmitterPath, Encoding.UTF8).Replace("\r\n", "\n");
            // The droplets and drips draw the emitter's own dot, never the wake's foam rafts.
            StringAssert.Contains("_dropletRenderers[i].sprite = _dotSprite", src);
            StringAssert.Contains("_dripRenderers[i].sprite = _dotSprite", src);
            StringAssert.DoesNotContain("BindSprites(_dropletRenderers", src);
            StringAssert.DoesNotContain("BindSprites(_dripRenderers", src);
            // The foam rafts are bound only on the A/B path, after the joined early return.
            int joinedReturn = src.IndexOf("if (!foamPictures)", System.StringComparison.Ordinal);
            int rafts = src.IndexOf("BoatWakeEmitter.SharedFoamRafts;", System.StringComparison.Ordinal);
            Assert.Greater(joinedReturn, 0);
            Assert.Greater(rafts, joinedReturn, "the foam rafts are only reached with the oar dial off");
            // And the largest dot is a hard fleck: on at the centre, clear at the corners. (It was a soft round
            // dot, 8 texels with a radial alpha, until the 12-17 water pass: drawn at screen resolution that
            // soft edge was a mixel beside the sea's hard art pixels.)
            float[] dot = DoryOarSplashEmitter.DotCoverage(DoryOarSplashEmitter.DotTextureSize);
            int n = DoryOarSplashEmitter.DotTextureSize;
            Assert.Greater(dot[(n / 2) * n + n / 2], 0.9f);
            Assert.AreEqual(0f, dot[0], 1e-6f);
        }

        [Test]
        public void TheDroplets_AreWholeArtPixels_OnTheWorldsArtGrid()
        {
            // Every texel of every droplet picture is fully on or fully off: no soft edge.
            for (int k = 1; k <= DoryOarSplashEmitter.MaxDropletPixels; k++)
                foreach (float a in DoryOarSplashEmitter.DotCoverage(k))
                    Assert.IsTrue(a == 0f || a == 1f, $"a {k}-pixel droplet has a part-covered texel ({a})");
            CollectionAssert.AreEqual(new[] { 1f }, DoryOarSplashEmitter.DotCoverage(1), "one pixel is one pixel");
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, 1f }, DoryOarSplashEmitter.DotCoverage(2), "two pixels is a 2x2 block");
            // (Was the plus sign {0,1,0,1,1,1,0,1,0} until the 12-17 review read the largest droplets as plus
            // signs; two opposite corners clear reads as a blob of water.)
            CollectionAssert.AreEqual(new[] { 0f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, DoryOarSplashEmitter.DotCoverage(3),
                "three pixels is a blob with two opposite corners clear: not a square, not a plus");

            // Its width is its size on the 32 px/m grid, one to three pixels: the dory's 0.09 m droplet is
            // the 3-pixel cross, her 0.05 m drip two pixels, and nothing is drawn under one or over three.
            Assert.AreEqual(3, DoryOarSplashEmitter.DropletPixels(0.09f));
            Assert.AreEqual(2, DoryOarSplashEmitter.DropletPixels(0.05f));
            Assert.AreEqual(1, DoryOarSplashEmitter.DropletPixels(0.004f));
            Assert.AreEqual(3, DoryOarSplashEmitter.DropletPixels(0.5f));

            // It is drawn from its lower-left corner, and that corner is a whole multiple of 1/32 m in the
            // world: the lattice the sea shades on, and the one the pixel-perfect camera snaps a sprite's
            // origin to, so the snap cannot push it half a pixel off the foam's cells. (It was placed by its
            // centre until the 12-17 review: an odd-width dot then sat half a cell off the foam.)
            const float px = 1f / 32f;
            foreach (Vector2 p in new[] { new Vector2(10.013f, -3.29f), new Vector2(-0.001f, 0.0156f), new Vector2(120.4f, -150.77f) })
                for (int k = 1; k <= DoryOarSplashEmitter.MaxDropletPixels; k++)
                {
                    Vector2 c = DoryOarSplashEmitter.ArtGridCorner(p, k);
                    float left = c.x / px, bottom = c.y / px;
                    Assert.AreEqual(Mathf.Round(left), left, 1e-3f, $"a {k}-pixel droplet at {p} has its left edge off the grid");
                    Assert.AreEqual(Mathf.Round(bottom), bottom, 1e-3f, $"a {k}-pixel droplet at {p} has its bottom edge off the grid");
                    Vector2 centre = c + new Vector2(k, k) * (0.5f * px);
                    Assert.LessOrEqual(Mathf.Abs(centre.x - p.x), 0.5f * px + 1e-5f, "snapped no further than half a pixel");
                    Assert.LessOrEqual(Mathf.Abs(centre.y - p.y), 0.5f * px + 1e-5f, "snapped no further than half a pixel");
                }
            // The dot sprites pivot at that corner, never at the centre the camera's snap would move.
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "_Project/Code/Boats/DoryOarSplashEmitter.cs"));
            StringAssert.Contains("new Rect(0, 0, n, n), Vector2.zero, n)", src);
            // And a motored bow throws the same flecks, drawn the same way (the 12-17 review).
            string wake = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "_Project/Code/Boats/BoatWakeEmitter.cs"));
            StringAssert.Contains("_dropletDots = DoryOarSplashEmitter.BuildDotSprites();", wake);
            StringAssert.Contains("DoryOarSplashEmitter.PlacePixelDot(sr, _dropletDots,", wake);
        }

        [Test]
        public void TheOarFoamDials_ComeFromGameConfig()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                config.FoamSheet.OarRadius = 0.41f;
                config.FoamSheet.OarCatchRadius = 0.53f;
                config.FoamSheet.OarCatch = 0.9f;
                config.FoamSheet.OarCatchGrowSeconds = 0f;   // no grow-in: every size is one of the two dials
                OarSplashConfig cfg = OarSplashConfig.Default;
                var sys = NewSystem(in cfg);
                bool smear = false, burst = false;
                Row(sys, cfg, config.FoamSheet, 2, (s, _) =>
                {
                    if (!s.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var d)) return;
                    bool isSmear = Mathf.Abs(d.Radius - 0.41f) < 1e-6f, isBurst = Mathf.Abs(d.Radius - 0.53f) < 1e-6f;
                    Assert.IsTrue(isSmear || isBurst, "every deposit's size is one of the config's two dials");
                    smear |= isSmear;
                    burst |= isBurst;
                });
                Assert.IsTrue(smear, "the pull's smear is the config's OarRadius");
                Assert.IsTrue(burst, "the catch's burst is the config's OarCatchRadius");
            }
            finally { Object.DestroyImmediate(config); }

            string src = File.ReadAllText(EmitterPath, Encoding.UTF8);
            StringAssert.Contains("GameServices.FoamSheet", src, "the emitter reads the live config's dials");
        }

        // The sunset rowing clip: each catch's white popped on as a flat disc on the one frame the blade went
        // in. With OarCatchGrowSeconds it comes up over a few frames, widening from the pull's smear to the
        // burst's size and drawn out from where the blade went in, and lays the same foam in all.
        private static DoryOarSplashSystem.OarFrame Held(float height, Vector2 blade) => new DoryOarSplashSystem.OarFrame
        {
            Stroking = true, BladeHeightMeters = height, BladeWorld = blade, TipOnWaterWorld = blade,
            Outboard = Vector2.right, Aft = Vector2.down, Effort01 = 1f, StrokeDirection = 1f,
            GroundSquash = 0.87f, HeightToScreen = 0.5f,
        };

        [Test]
        public void TheCatch_ComesUpOverTheGrowTime_WideningAndDrawnOut_WithTheSameFoamInAll()
        {
            OarSplashConfig cfg = OarSplashConfig.Default;
            FoamSheetSettings sheet = FoamSheetSettings.Default;
            Assert.Greater(sheet.OarCatchGrowSeconds, 0f, "the shipped catch grows in");
            Assert.Less(sheet.OarCatchGrowSeconds, 0.25f, "a short grow: still a splash, not a slow bloom");
            float strength = DoryOarSplashMath.Strength01(1f, 2f, in cfg);
            float smear = sheet.OarPerSecond * strength * Dt;
            int growFrames = Mathf.CeilToInt(sheet.OarCatchGrowSeconds / Dt - 1e-4f);

            var sys = NewSystem(in cfg);
            Vector2 entry = new Vector2(1.2f, 0f), aft = Vector2.down * 0.03f;
            var star = Held(1f, Vector2.zero);
            var p0 = Held(0.2f, entry);
            sys.Step(in p0, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);   // primed, blade in the air
            float laid = 0f, lastRadius = 0f;
            for (int k = 0; k < growFrames + 3; k++)
            {
                var p = Held(-0.05f, entry + aft * k);
                sys.Step(in p, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
                Assert.IsTrue(sys.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var d), "frame " + k + " lays foam");
                if (k < growFrames)
                {
                    Assert.Greater(d.Radius, lastRadius - 1e-6f, "the catch widens as it comes up");
                    Assert.AreEqual(entry.x, d.From.x, 1e-5f, "drawn out from where the blade went in");
                    Assert.AreEqual(entry.y, d.From.y, 1e-5f, "drawn out from where the blade went in");
                    if (k == 0)
                    {
                        Assert.Less(d.Amount, sheet.OarCatch * strength * 0.5f, "no flat disc popping on at the catch");
                        Assert.Less(d.Radius, sheet.OarCatchRadius, "the first frame is smaller than the burst");
                    }
                    laid += d.Amount - smear;
                    lastRadius = d.Radius;
                }
                else
                {
                    Assert.AreEqual(sheet.OarRadius, d.Radius, 1e-6f, "after the grow the pull's smear goes on");
                    Assert.AreEqual(smear, d.Amount, 1e-6f);
                }
            }
            Assert.AreEqual(sheet.OarCatchRadius, lastRadius, 1e-5f, "the catch ends at the burst's size");
            Assert.AreEqual(sheet.OarCatch * strength, laid, 1e-4f, "the same catch foam in all");

            // A blade out before the catch has come up lays what is left at once, with its release.
            var sys2 = NewSystem(in cfg);
            sheet.OarCatchGrowSeconds = 0.5f;
            sys2.Step(in p0, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
            var pin = Held(-0.05f, entry);
            sys2.Step(in pin, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
            Assert.IsTrue(sys2.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var first));
            var pout = Held(0.2f, entry);
            sys2.Step(in pout, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
            Assert.IsTrue(sys2.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var rel));
            Assert.AreEqual(Mathf.Clamp01(sheet.OarRelease * strength + sheet.OarCatch * strength - (first.Amount - smear)),
                rel.Amount, 1e-4f, "the release carries the rest of the catch");

            // 0 is the older catch, all at once at the burst's size.
            var sys3 = NewSystem(in cfg);
            sheet.OarCatchGrowSeconds = 0f;
            sys3.Step(in p0, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
            sys3.Step(in pin, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
            Assert.IsTrue(sys3.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var once));
            Assert.AreEqual(sheet.OarCatchRadius, once.Radius, 1e-6f);
            Assert.AreEqual(Mathf.Clamp01(smear + sheet.OarCatch * strength), once.Amount, 1e-6f);
        }

        /// <summary>The 12-17 review: the far shaft ended on open water where its blade was under. With a
        /// throat given, the catch's white is drawn from where the loom goes in out to the blade; the pull's
        /// smear after it is the blade's alone, as before, and no throat keeps the older catch.</summary>
        [Test]
        public void TheCatch_StartsWhereTheLoomGoesIn()
        {
            OarSplashConfig cfg = OarSplashConfig.Default;
            Assert.Greater(cfg.CatchEntryReachMeters, 0f, "the shipped dory starts its catch at the throat");
            Assert.Less(cfg.CatchEntryReachMeters, cfg.SplashReachMeters, "the throat is inboard of the blade centre");
            FoamSheetSettings sheet = FoamSheetSettings.Default;
            Vector2 blade = new Vector2(1.2f, 0f), throat = new Vector2(0.95f, 0f);
            foreach (float grow in new[] { sheet.OarCatchGrowSeconds, 0f })
            {
                sheet.OarCatchGrowSeconds = grow;
                var sys = NewSystem(in cfg);
                var star = Held(1f, Vector2.zero);
                var up = Held(0.2f, blade);
                sys.Step(in up, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
                var dip = Held(-0.05f, blade);
                dip.EntryWorld = throat;
                dip.HasEntry = true;
                sys.Step(in dip, in star, 2f, Vector2.zero, Dt, in cfg, in sheet);
                Assert.IsTrue(sys.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var d));
                Assert.AreEqual(throat.x, d.From.x, 1e-5f, "grow " + grow + ": from the throat");
                Assert.AreEqual(blade.x, d.To.x, 1e-5f, "grow " + grow + ": out to the blade");
            }

            var plain = NewSystem(in cfg);
            var s2 = Held(1f, Vector2.zero);
            var a = Held(0.2f, blade);
            plain.Step(in a, in s2, 2f, Vector2.zero, Dt, in cfg, in sheet);
            var b = Held(-0.05f, blade);
            plain.Step(in b, in s2, 2f, Vector2.zero, Dt, in cfg, in sheet);
            Assert.IsTrue(plain.TryGetSheetDeposit(DoryOarSplashSystem.Port, out var p));
            Assert.AreEqual(blade.x, p.From.x, 1e-5f, "no throat given: the catch at the blade alone");
        }

        [Test]
        public void TheSplashSeam_KeepsOneFramesDeposits_UpToItsCap()
        {
            FoamSplashes.Clear();
            try
            {
                const int frame = 1000;
                for (int i = 0; i < FoamSplashes.Capacity; i++)
                    Assert.IsTrue(FoamSplashes.AddOn(frame, Vector2.zero, Vector2.one, 0.2f, 0.1f, 1f));
                Assert.IsFalse(FoamSplashes.AddOn(frame, Vector2.zero, Vector2.one, 0.2f, 0.1f, 1f), "over the cap");
                Assert.AreEqual(FoamSplashes.Capacity, FoamSplashes.CountFor(frame));
                Assert.AreEqual(0, FoamSplashes.CountFor(frame + 1), "a deposit belongs to its own frame only");
                Assert.IsFalse(FoamSplashes.AddOn(frame + 1, Vector2.zero, Vector2.one, 0.2f, 0f, 1f), "nothing to lay");
                Assert.AreEqual(0, FoamSplashes.CountFor(frame), "a new frame starts empty");
            }
            finally { FoamSplashes.Clear(); }
        }

        [Test]
        public void TheWakeBubbles_RetireWithTheDrawnFoam()
        {
            WakeBubbleConfig bubbles = WakeBubbleConfig.Default;
            HullWaveSettings waves = HullWaveSettings.Default;
            Assert.IsTrue(bubbles.Enabled);
            Assert.IsFalse(BoatWakeEmitter.BubblesDrawn(in bubbles, in waves),
                "while the water draws the wake's foam, the bubble blobs are not drawn beside it");
            waves.RetireDrawnFoam = false;
            Assert.IsTrue(BoatWakeEmitter.BubblesDrawn(in bubbles, in waves), "the A/B switch brings them back");
        }
    }
}
