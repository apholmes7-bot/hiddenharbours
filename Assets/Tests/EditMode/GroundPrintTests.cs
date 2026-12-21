using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Footprints and tyre marks (owner ask 2026-11-15: "the print lasts 24/h with a gradual fade"):
    /// the fade law, the ring's capacity law, which ground takes a print, the tide wiping wet sand,
    /// and the spacing the data asks for. All engine-light: no scene, no clock service.
    /// </summary>
    public class GroundPrintTests
    {
        private const double SecondsPerDay = 1800d;   // the shipped day: 30 real minutes

        [Test]
        public void ClearingTheDiggingGroundKeepsThePaintedSandUnderBothWalkers()
        {
            var go = new GameObject("print surface");
            try
            {
                var ground = go.AddComponent<HiddenHarbours.World.StPetersPlantGround>();
                ground.Data = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PlantFieldGroundData>(
                    "Assets/_Project/Data/Plants5/StPetersPlantGround.asset");
                foreach (float y in new[] { 1.25f, 2.75f })
                {
                    Assert.True(ground.TryGetZone(new Vector2(-68, y), out string zone));
                    Assert.AreEqual(GroundSurface.Sand, GroundPrintSettings.Default.SurfaceForZone(zone));
                }
                Assert.False(ground.TryGetZone(new Vector2(-370, -250), out _));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ClearedGroundUsesTheCachedPaintEvenAfterTheTextureIsReleased()
        {
            var go = new GameObject("cached surface");
            var data = ScriptableObject.CreateInstance<HiddenHarbours.World.PlantFieldGroundData>();
            var paint = new Texture2D(3, 1, TextureFormat.RGBA32, false, true);
            try
            {
                var ground = go.AddComponent<HiddenHarbours.World.StPetersPlantGround>();
                data.Width = 3;
                data.Height = 1;
                data.CellSize = 1;
                data.Payload = Convert.ToBase64String(new byte[] { 3, 0, 255 });
                paint.SetPixels(new[] { Color.blue, Color.green, Color.red });
                paint.Apply();
                data.ShoreCover = paint;
                ground.Data = data;
                Assert.True(ground.TryGetZone(Vector2.zero, out string sand));
                Assert.AreEqual("sand", sand);
                paint.Apply(false, true);
                Assert.True(ground.TryGetZone(Vector2.right, out string marram));
                Assert.AreEqual("marram", marram);
                Assert.False(ground.TryGetZone(Vector2.right * 2, out _));
                Assert.That(() =>
                {
                    for (int i = 0; i < 256; i++) ground.TryGetZone(new Vector2(i % 3, 0), out _);
                }, Is.Not.AllocatingGCMemory());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(data);
                UnityEngine.Object.DestroyImmediate(paint);
            }
        }

        private static readonly double Lifetime = GroundPrintMath.LifetimeSeconds(24d, SecondsPerDay);

        private readonly List<GroundPrintMade> _published = new List<GroundPrintMade>();
        private void Capture(GroundPrintMade m) => _published.Add(m);

        [SetUp]
        public void SetUp()
        {
            _published.Clear();
            EventBus.Subscribe<GroundPrintMade>(Capture);
        }

        [TearDown]
        public void TearDown() => EventBus.Unsubscribe<GroundPrintMade>(Capture);

        /// <summary>A flat test ground: one surface everywhere, elevation = y, water level by time.</summary>
        private sealed class FakeGround : IGroundPrintGround
        {
            public GroundSurface Surface = GroundSurface.Sand;
            public Func<double, float> WaterLevel = _ => -10f;
            public GroundSurface SurfaceAt(Vector2 p) => Surface;
            public bool IsWashed(Vector2 p, double now) => GroundPrintMath.IsWashed(WaterLevel(now), p.y);
        }

        private static GroundPrintMade Foot(Vector2 at, double time)
            => new GroundPrintMade(at, Vector2.up, GroundPrintKind.FootLeft, 0.28f, 0.11f, 0f, time);

        // ---- the fade -------------------------------------------------------------------------------

        [Test]
        public void ShippedLifetimeIs24GameHours()
        {
            Assert.That(GroundPrintSettings.Default.LifetimeGameHours, NUnit.Framework.Is.EqualTo(24f));
            Assert.That(Lifetime, NUnit.Framework.Is.EqualTo(SecondsPerDay));
        }

        [Test]
        public void FadeIsFullWhenFreshAndZeroAtExactly24GameHours([Values(0.5f, 1f, 2f)] float exponent)
        {
            Assert.That(GroundPrintMath.Strength(0d, 0d, Lifetime, exponent), NUnit.Framework.Is.EqualTo(1f));
            Assert.That(GroundPrintMath.Strength(0d, Lifetime - 0.01d, Lifetime, exponent), NUnit.Framework.Is.GreaterThan(0f));
            Assert.That(GroundPrintMath.Strength(0d, Lifetime, Lifetime, exponent), NUnit.Framework.Is.EqualTo(0f));
            Assert.That(GroundPrintMath.Strength(0d, Lifetime * 3d, Lifetime, exponent), NUnit.Framework.Is.EqualTo(0f));
            Assert.That(GroundPrintMath.IsGone(0d, Lifetime, Lifetime), NUnit.Framework.Is.True);
            Assert.That(GroundPrintMath.IsGone(0d, Lifetime - 0.01d, Lifetime), NUnit.Framework.Is.False);
        }

        [Test]
        public void FadeIsMonotonic([Values(0.5f, 1f, 2f)] float exponent)
        {
            float previous = float.MaxValue, previousBanded = float.MaxValue;
            for (int i = 0; i <= 1000; i++)
            {
                double now = Lifetime * i / 1000d;
                float s = GroundPrintMath.Strength(0d, now, Lifetime, exponent);
                float b = GroundPrintMath.Banded(s, 6);
                Assert.That(s, NUnit.Framework.Is.LessThanOrEqualTo(previous), $"raw fade rose at step {i}");
                Assert.That(b, NUnit.Framework.Is.LessThanOrEqualTo(previousBanded), $"banded fade rose at step {i}");
                if (i < 1000) Assert.That(b, NUnit.Framework.Is.GreaterThan(0f), "a banded print vanished before 24 h");
                previous = s; previousBanded = b;
            }
        }

        [Test]
        public void StrengthDependsOnlyOnMadeAtAndNow()
        {
            // The same age gives the same strength whenever it was made...
            Assert.That(GroundPrintMath.Strength(100d, 700d, Lifetime, 1f),
                NUnit.Framework.Is.EqualTo(GroundPrintMath.Strength(5000d, 5600d, Lifetime, 1f)));
            // ...and a clock that JUMPS (sleep, fast-forward) lands on exactly what a slow walk there reads.
            float jumped = GroundPrintMath.Strength(0d, 1234.5d, Lifetime, 1.5f);
            float walked = 0f;
            for (double t = 0d; t <= 1234.5d; t += 0.5d) walked = GroundPrintMath.Strength(0d, t, Lifetime, 1.5f);
            Assert.That(walked, NUnit.Framework.Is.EqualTo(jumped));
        }

        [Test]
        public void APrintFromARewoundClockIsGone()
        {
            Assert.That(GroundPrintMath.Strength(500d, 400d, Lifetime, 1f), NUnit.Framework.Is.EqualTo(0f));
            Assert.That(GroundPrintMath.IsGone(500d, 400d, Lifetime), NUnit.Framework.Is.True);
        }

        // ---- the ring -------------------------------------------------------------------------------

        [Test]
        public void RingDropsTheOldestWhenFull()
        {
            var ring = new GroundPrintRing(4);
            for (int i = 0; i < 6; i++) ring.Add(new GroundPrint { MadeAt = i });
            Assert.That(ring.Written, NUnit.Framework.Is.EqualTo(4));
            Assert.That(ring.CountAlive(), NUnit.Framework.Is.EqualTo(4));
            var kept = new List<double>();
            for (int i = 0; i < ring.Capacity; i++) kept.Add(ring[i].MadeAt);
            kept.Sort();
            Assert.That(kept, NUnit.Framework.Is.EqualTo(new List<double> { 2, 3, 4, 5 }));
        }

        [Test]
        public void RingNeverAllocatesAfterConstruction()
        {
            var ring = new GroundPrintRing(64);
            var print = new GroundPrint { Position = Vector2.one, Heading = Vector2.up, Surface = GroundSurface.Sand };
            ring.Add(print);   // warm-up
            Assert.That(() =>
            {
                for (int i = 0; i < 10000; i++) { print.MadeAt = i; ring.Add(print); }
                ring.Kill(3);
                ring.CountAlive();
            }, Is.Not.AllocatingGCMemory());
            Assert.That(ring.Capacity, NUnit.Framework.Is.EqualTo(64));
            Assert.That(ring.Written, NUnit.Framework.Is.EqualTo(64));
        }

        // ---- which ground takes a print -------------------------------------------------------------

        [Test]
        public void OnlyGroundThatTakesPrintsGetsThem()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            Assert.That(s.SurfaceForZone("grass"), NUnit.Framework.Is.EqualTo(GroundSurface.Grass));
            Assert.That(s.SurfaceForZone("sand"), NUnit.Framework.Is.EqualTo(GroundSurface.Sand));
            Assert.That(s.SurfaceForZone("mud"), NUnit.Framework.Is.EqualTo(GroundSurface.Mud));
            Assert.That(s.SurfaceForZone("dirt"), NUnit.Framework.Is.EqualTo(GroundSurface.Dirt));
            foreach (string hard in new[] { "shingle", "shelf", "talus", "ledge", "rockweed", "musselbed", "oysterreef", "eelgrass", "", null })
                Assert.That(s.SurfaceForZone(hard), NUnit.Framework.Is.EqualTo(GroundSurface.None), hard ?? "null");

            var layer = new GroundPrintLayer(16);
            var rock = new FakeGround { Surface = GroundSurface.None };
            Assert.That(layer.Accept(Foot(Vector2.zero, 0d), rock), NUnit.Framework.Is.EqualTo(0));
            Assert.That(layer.Ring.Written, NUnit.Framework.Is.EqualTo(0));

            var sand = new FakeGround();
            Assert.That(layer.Accept(Foot(Vector2.zero, 0d), sand), NUnit.Framework.Is.EqualTo(1));
            Assert.That(layer.Ring[0].Surface, NUnit.Framework.Is.EqualTo(GroundSurface.Sand));
        }

        [Test]
        public void EverySurfaceThatTakesPrintsHasAStyle()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            foreach (GroundZoneSurface z in s.Zones)
                Assert.That(s.TryGetStyle(z.Surface, out _), NUnit.Framework.Is.True, z.Zone);
            Assert.That(s.TryGetStyle(GroundSurface.None, out _), NUnit.Framework.Is.False);
        }

        [Test]
        public void ATyrePairLaysTwoMarksAGaugeApart()
        {
            var layer = new GroundPrintLayer(16);
            var m = new GroundPrintMade(new Vector2(5f, 5f), Vector2.up, GroundPrintKind.TirePair, 0.5f, 0.25f, 1.4f, 0d);
            Assert.That(layer.Accept(m, new FakeGround()), NUnit.Framework.Is.EqualTo(2));
            float gap = Vector2.Distance(layer.Ring[0].Position, layer.Ring[1].Position);
            Assert.That(gap, NUnit.Framework.Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(layer.Ring[0].Position.y, NUnit.Framework.Is.EqualTo(5f).Within(1e-5f), "pair sits across the heading");
        }

        // ---- the tide -------------------------------------------------------------------------------

        [Test]
        public void ThePrintTheTideCoversIsWipedAndTheOneAboveSurvives()
        {
            var ground = new FakeGround { WaterLevel = t => t < 100d ? 0f : 1f };   // the tide comes in at t=100
            var layer = new GroundPrintLayer(16);
            layer.Accept(Foot(new Vector2(0f, 0.5f), 10d), ground);   // wet sand, dry at low tide
            layer.Accept(Foot(new Vector2(0f, 2f), 10d), ground);     // above the high water
            Assert.That(layer.Ring.CountAlive(), NUnit.Framework.Is.EqualTo(2));

            layer.Sweep(50d, Lifetime, ground, 16);
            Assert.That(layer.Ring.CountAlive(), NUnit.Framework.Is.EqualTo(2), "still low tide");

            layer.Sweep(150d, Lifetime, ground, 16);
            Assert.That(layer.Ring[0].Alive, NUnit.Framework.Is.False, "the sea covered it");
            Assert.That(layer.Ring[1].Alive, NUnit.Framework.Is.True, "the sea never reached it");
        }

        [Test]
        public void NoPrintIsMadeUnderWater()
        {
            var ground = new FakeGround { WaterLevel = _ => 1f };
            var layer = new GroundPrintLayer(16);
            Assert.That(layer.Accept(Foot(new Vector2(0f, 0.5f), 0d), ground), NUnit.Framework.Is.EqualTo(0));
        }

        [Test]
        public void TheSweepRetiresPrintsAtExactly24GameHours()
        {
            var ground = new FakeGround();
            var layer = new GroundPrintLayer(16);
            layer.Accept(Foot(Vector2.zero, 0d), ground);
            layer.Sweep(Lifetime - 1d, Lifetime, ground, 16);
            Assert.That(layer.Ring[0].Alive, NUnit.Framework.Is.True);
            layer.Sweep(Lifetime, Lifetime, ground, 16);
            Assert.That(layer.Ring[0].Alive, NUnit.Framework.Is.False);
        }

        // ---- spacing from the data ------------------------------------------------------------------

        [Test]
        public void BootPrintsAreAStrideApartAndAlternate()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            s.StrideMetres = 0.75f;
            s.FootSideOffsetMetres = 0.09f;
            var trail = new FootPrintTrail();
            for (int i = 0; i <= 24; i++) trail.Track(new Vector2(i * 0.125f, 0f), i, s);   // 0 .. 3 m along x

            Assert.That(_published.Count, NUnit.Framework.Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                GroundPrintMade m = _published[i];
                Assert.That(m.Position.x, NUnit.Framework.Is.EqualTo(0.75f * (i + 1)).Within(1e-5f));
                Assert.That(Mathf.Abs(m.Position.y), NUnit.Framework.Is.EqualTo(0.09f).Within(1e-5f));
                Assert.That(m.LengthMetres, NUnit.Framework.Is.EqualTo(s.FootLengthMetres));
                if (i > 0) Assert.That(m.Kind, NUnit.Framework.Is.Not.EqualTo(_published[i - 1].Kind), "left and right alternate");
            }
        }

        [Test]
        public void TyreMarksAreLaidInSegmentsOfTheDataLength()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            s.TireSegmentMetres = 0.5f;
            var trail = new TirePrintTrail();
            for (int i = 0; i <= 32; i++) trail.Track(new Vector2(i * 0.0625f, 0f), 1.2f, 0.25f, i, s);   // 0 .. 2 m

            Assert.That(_published.Count, NUnit.Framework.Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(_published[i].Kind, NUnit.Framework.Is.EqualTo(GroundPrintKind.TirePair));
                Assert.That(_published[i].Position.x, NUnit.Framework.Is.EqualTo(0.25f + 0.5f * i).Within(1e-5f));
                Assert.That(_published[i].LengthMetres, NUnit.Framework.Is.EqualTo(0.5f));
                Assert.That(_published[i].GaugeMetres, NUnit.Framework.Is.EqualTo(1.2f));
                Assert.That(_published[i].WidthMetres, NUnit.Framework.Is.EqualTo(0.25f));
            }
        }

        [Test]
        public void AFastUpdateLaysEveryPrintItEarnedUpToTheCap()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            s.StrideMetres = 0.5f;
            s.TeleportMetres = 10f;
            s.MaxPrintsPerUpdate = 8;
            var trail = new FootPrintTrail();
            trail.Track(Vector2.zero, 0d, s);
            Assert.That(trail.Track(new Vector2(2f, 0f), 1d, s), NUnit.Framework.Is.EqualTo(4));
        }

        [Test]
        public void ATeleportRestartsTheTrailWithoutAPrint()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            var trail = new FootPrintTrail();
            trail.Track(Vector2.zero, 0d, s);
            Assert.That(trail.Track(new Vector2(s.TeleportMetres + 5f, 0f), 1d, s), NUnit.Framework.Is.EqualTo(0));
            Assert.That(_published.Count, NUnit.Framework.Is.EqualTo(0));
        }

        [Test]
        public void TheSameWalkAndClockGiveTheSamePrints()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            List<GroundPrintMade> Walk()
            {
                _published.Clear();
                var trail = new FootPrintTrail();
                for (int i = 0; i < 200; i++)
                    trail.Track(new Vector2(Mathf.Sin(i * 0.05f) * 4f, i * 0.07f), 60d + i, s);
                return new List<GroundPrintMade>(_published);
            }
            List<GroundPrintMade> a = Walk(), b = Walk();
            Assert.That(a.Count, NUnit.Framework.Is.GreaterThan(0));
            Assert.That(b.Count, NUnit.Framework.Is.EqualTo(a.Count));
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(b[i].Position, NUnit.Framework.Is.EqualTo(a[i].Position));
                Assert.That(b[i].GameTime, NUnit.Framework.Is.EqualTo(a[i].GameTime));
                Assert.That(b[i].Kind, NUnit.Framework.Is.EqualTo(a[i].Kind));
            }
        }

        // ---- the look: a print is a depression ------------------------------------------------------
        //
        // The renderer draws Sprites/Default (premultiplied alpha over) into the project's LINEAR
        // framebuffer: out = ground*(1 - a) + ink*a in linear light. These tests run that blend on the
        // ground colours the PR 1222 play look measured (sRGB, before the mood grade) and hold the
        // shipped data to "fresh reads, the last hour is barely there, never lighter".

        // Each ground with the band its FRESH boot print must land in (share darker). Two measures:
        //  - crisp stamps (mud and the rest): PER INKED PIXEL, 25-60%;
        //  - grass (pressed blades, broken print): the FOOTPRINT MEAN, as the editor look measures it
        //    (FootprintDrop below): 17-23%. 7c48fcb was -10.1% (hunted for at game scale) and 71fa0dc
        //    -50.7% (a solid black-olive hole); the target is ~19% on the measured grass (68, 81, 53).
        private static readonly (GroundSurface surface, Color32 ground, float min, float max, string source)[] ReferenceGrounds =
        {
            (GroundSurface.Grass, new Color32(68, 81, 53, 255),    0.17f, 0.23f, "the footprint baseline of the 7c48fcb editor look (fix3)"),
            (GroundSurface.Grass, new Color32(64, 83, 51, 255),    0.17f, 0.23f, "measured under the trail, playlook 1222 Grass-0-bare-close"),
            (GroundSurface.Grass, new Color32(71, 88, 59, 255),    0.17f, 0.23f, "the trail baseline of the 71fa0dc editor look (fix2)"),
            (GroundSurface.Mud,   new Color32(91, 83, 70, 255),    0.25f, 0.6f,  "median of playlook 1222 Mud-0-bare-close"),
            (GroundSurface.Dirt,  new Color32(140, 113, 84, 255),  0.25f, 0.6f,  "the path in playlook 1222 Grass-0-bare-close"),
            (GroundSurface.Sand,  new Color32(209, 189, 148, 255), 0.25f, 0.6f,  "pale beach sand (no capture: St Peters had no reachable sand)"),
            (GroundSurface.Snow,  new Color32(230, 235, 242, 255), 0.25f, 0.6f,  "snow (no capture)"),
        };

        /// <summary>The on-screen blend as an sRGB colour.</summary>
        private static Color Composite(Color32 groundSrgb, Color ink)
        {
            Color g = groundSrgb;
            float Out(float gs, float i) => Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(gs) * (1f - ink.a) + i * ink.a);
            return new Color(Out(g.r, ink.r), Out(g.g, ink.g), Out(g.b, ink.b), 1f);
        }

        /// <summary>The on-screen blend, returned as sRGB luma (Rec. 709 weights on encoded values).</summary>
        private static float CompositeLuma(Color32 groundSrgb, Color ink)
        {
            Color g = groundSrgb;
            float Out(float gs, float i) => Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(gs) * (1f - ink.a) + i * ink.a);
            return 0.2126f * Out(g.r, ink.r) + 0.7152f * Out(g.g, ink.g) + 0.0722f * Out(g.b, ink.b);
        }

        private static float Luma(Color32 c) { Color g = c; return 0.2126f * g.r + 0.7152f * g.g + 0.0722f * g.b; }

        /// <summary>The luma a print of <paramref name="ageHours"/> takes off its ground, as a share (0.3 = 30% darker).</summary>
        private static float Drop(GroundPrintSurfaceStyle style, Color32 ground, double ageHours,
                                  GroundPrintKind kind = GroundPrintKind.FootRight)
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            double now = ageHours * SecondsPerDay / 24d;
            float strength = GroundPrintMath.StyledStrength(0d, now, Lifetime, s.FadeExponent, s.FadeSteps, style.StartStrengthFor(kind));
            Color ink = GroundPrintMath.InkColour(style.TintFor(kind), strength, linearColourSpace: true);
            return 1f - CompositeLuma(ground, ink) / Luma(ground);
        }

        // The share of the editor's boot FOOTPRINT that a crisp boot inks: footprint-mean drop over
        // (kept-cell share x per-inked-pixel drop), measured 0.800 on 71fa0dc (crisp, -50.7%) and 0.776
        // on 7c48fcb (73% of boot cells kept, -10.1%). The rest of the footprint is grass between cells.
        private const float BootFootprintInkShare = 0.78f;

        /// <summary>Share of the crisp boot's cells this style's breakup keeps.</summary>
        private static float KeptBootShare(GroundPrintSurfaceStyle style)
        {
            int size = GroundPrintShapes.EvenSize(GroundPrintSettings.Default.ShapeTexturePixels), half = size / 2;
            bool[] crisp = GroundPrintShapes.Mask(size);
            bool[] broken = GroundPrintShapes.Mask(size, style.EdgeBreakup, style.InteriorBreakup,
                                                   style.TireEdgeBreakup, style.TireInteriorBreakup, 0);
            int all = 0, kept = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < half; x++)
                {
                    if (crisp[y * size + x]) all++;
                    if (broken[y * size + x]) kept++;
                }
            return (float)kept / all;
        }

        /// <summary>The boot print's drop averaged over its whole footprint (what the editor look measures).</summary>
        private static float FootprintDrop(GroundPrintSurfaceStyle style, Color32 ground, double ageHours)
            => BootFootprintInkShare * KeptBootShare(style) * Drop(style, ground, ageHours);

        [Test]
        public void InkIsTheSrgbTintLinearisedForALinearProject()
        {
            var tint = new Color(0.10f, 0.13f, 0.07f, 0.8f);
            Color lin = GroundPrintMath.InkColour(tint, 0.5f, linearColourSpace: true);
            Assert.That(lin.r, NUnit.Framework.Is.EqualTo(tint.linear.r).Within(1e-6f));
            Assert.That(lin.g, NUnit.Framework.Is.EqualTo(tint.linear.g).Within(1e-6f));
            Assert.That(lin.b, NUnit.Framework.Is.EqualTo(tint.linear.b).Within(1e-6f));
            Assert.That(lin.a, NUnit.Framework.Is.EqualTo(0.4f).Within(1e-6f), "alpha is coverage: never gamma-converted");

            Color gamma = GroundPrintMath.InkColour(tint, 0.5f, linearColourSpace: false);
            Assert.That(gamma.r, NUnit.Framework.Is.EqualTo(tint.r));
            Assert.That(gamma.a, NUnit.Framework.Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(GroundPrintMath.InkColour(tint, 0f, true).a, NUnit.Framework.Is.EqualTo(0f));
        }

        [Test]
        public void TheRawTintWasWhyGrassPrintsLightened()
        {
            // The pre-fix data and path: grass tint 0.16/0.24/0.12 a 0.55, strength 0.5, written RAW.
            Color32 grass = ReferenceGrounds[0].ground;
            var raw = new Color(0.16f, 0.24f, 0.12f, 0.55f * 0.5f);
            Assert.That(CompositeLuma(grass, raw), NUnit.Framework.Is.GreaterThan(Luma(grass)),
                "the blend model must reproduce the play look's lightening, or it proves nothing about the fix");
            Color fixedInk = GroundPrintMath.InkColour(new Color(0.16f, 0.24f, 0.12f, 0.55f), 0.5f, true);
            Assert.That(CompositeLuma(grass, fixedInk), NUnit.Framework.Is.LessThan(Luma(grass)));
        }

        [Test]
        public void TheFadeStrengthIsExactAtTheFourAges()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            foreach (GroundPrintSurfaceStyle style in s.Surfaces)
            foreach (GroundPrintKind kind in new[] { GroundPrintKind.FootRight, GroundPrintKind.TirePair })
            {
                float start = style.StartStrengthFor(kind);
                string at = $"{style.Surface} {kind}";
                float At(double hours) => GroundPrintMath.StyledStrength(0d, hours * SecondsPerDay / 24d, Lifetime,
                                                                         s.FadeExponent, s.FadeSteps, start);
                Assert.That(At(0d), NUnit.Framework.Is.EqualTo(start).Within(1e-6f), at + " fresh");
                Assert.That(At(12d), NUnit.Framework.Is.EqualTo(start * 0.5f).Within(1e-6f), at + " 12 h");
                Assert.That(At(23.9d), NUnit.Framework.Is.EqualTo(start / s.FadeSteps).Within(1e-6f), at + " 23.9 h");
                Assert.That(At(24d), NUnit.Framework.Is.EqualTo(0f), at + " 24 h");
                Assert.That(GroundPrintMath.InkColour(style.TintFor(kind), At(24d), true).a, NUnit.Framework.Is.EqualTo(0f));
            }
        }

        [Test]
        public void AFreshPrintReadsAsADepressionAndTheLastHourIsBarelyThere()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            foreach (var (surface, ground, min, max, source) in ReferenceGrounds)
            {
                Assert.That(s.TryGetStyle(surface, out GroundPrintSurfaceStyle style), NUnit.Framework.Is.True, surface.ToString());
                string at = $"{surface} on {source}";
                float fresh = Drop(style, ground, 0d), half = Drop(style, ground, 12d), last = Drop(style, ground, 23.9d);
                if (surface == GroundSurface.Grass)
                {
                    // Grass: the band is the FOOTPRINT MEAN; the inked pixel itself stays short of a hole.
                    float footprint = FootprintDrop(style, ground, 0d);
                    Assert.That(footprint, NUnit.Framework.Is.InRange(min, max),
                                $"{at}: a fresh boot's FOOTPRINT MEAN must land {min:P0}..{max:P0} darker");
                    Assert.That(fresh, NUnit.Framework.Is.LessThanOrEqualTo(0.32f),
                                $"{at}: an inked grass pixel never goes toward black (per pixel {fresh:P1})");
                }
                else
                    Assert.That(fresh, NUnit.Framework.Is.InRange(min, max), $"{at}: a fresh print must land {min:P0}..{max:P0} darker per inked pixel");
                Assert.That(half, NUnit.Framework.Is.LessThan(fresh).And.GreaterThan(last), at + ": 12 h sits between");
                Assert.That(last, NUnit.Framework.Is.GreaterThan(0f).And.LessThanOrEqualTo(0.08f), at + ": 23.9 h is barely there");
                Assert.That(Drop(style, ground, 24d), NUnit.Framework.Is.EqualTo(0f).Within(1e-5f), at + ": gone at 24 h");
                for (double h = 0d; h < 24d; h += 0.5d)
                    Assert.That(Drop(style, ground, h), NUnit.Framework.Is.GreaterThan(0f), $"{at}: lighter than the ground at {h} h");
            }
        }

        [Test]
        public void AGrassPrintStaysGreenNotMud()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            Assert.That(s.TryGetStyle(GroundSurface.Grass, out GroundPrintSurfaceStyle grass), NUnit.Framework.Is.True);
            Assert.That(s.TryGetStyle(GroundSurface.Mud, out GroundPrintSurfaceStyle mud), NUnit.Framework.Is.True);
            Color g = grass.Tint, m = mud.Tint;
            Assert.That(g.g, NUnit.Framework.Is.GreaterThanOrEqualTo(g.r).And.GreaterThan(g.b), "the grass ink is a green, pressed grass");
            Assert.That(m.r, NUnit.Framework.Is.GreaterThan(m.g).And.GreaterThan(m.b), "the mud ink is a brown");
        }

        [Test]
        public void APressedGrassPrintShiftsTowardYellowNotBlack()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            Assert.That(s.TryGetStyle(GroundSurface.Grass, out GroundPrintSurfaceStyle grass), NUnit.Framework.Is.True);
            foreach (var (surface, ground, _, _, source) in ReferenceGrounds)
            {
                if (surface != GroundSurface.Grass) continue;
                Color g = ground;
                Color c = Composite(ground, GroundPrintMath.InkColour(grass.Tint, grass.StartStrength, true));
                Assert.That(c.r / c.g, NUnit.Framework.Is.GreaterThan(g.r / g.g), source + ": red rises against green (yellower)");
                Assert.That(c.b / c.g, NUnit.Framework.Is.LessThan(g.b / g.g), source + ": blue falls against green (yellower)");
            }
        }

        [Test]
        public void GrassTyresKeepTheir7c48fcbLookApartFromTheBoot()
        {
            // The editor look of 7c48fcb read grass tyre marks well (~-18%): their own fields keep that
            // look while the boot is raised. Band is PER INKED PIXEL (the tread mask is unchanged).
            GroundPrintSettings s = GroundPrintSettings.Default;
            Assert.That(s.TryGetStyle(GroundSurface.Grass, out GroundPrintSurfaceStyle grass), NUnit.Framework.Is.True);
            Assert.That(grass.TireTint, NUnit.Framework.Is.EqualTo(new Color(0.22f, 0.23f, 0.08f, 1f)));
            Assert.That(grass.TireStartStrength, NUnit.Framework.Is.EqualTo(0.7f));
            Assert.That(grass.TireEdgeBreakup, NUnit.Framework.Is.EqualTo(0.3f));
            Assert.That(grass.TireInteriorBreakup, NUnit.Framework.Is.EqualTo(0.15f));
            Assert.That(grass.TintFor(GroundPrintKind.TirePair), NUnit.Framework.Is.EqualTo(grass.TireTint));
            Assert.That(grass.StartStrengthFor(GroundPrintKind.FootLeft), NUnit.Framework.Is.EqualTo(grass.StartStrength));
            foreach (var (surface, ground, _, _, source) in ReferenceGrounds)
            {
                if (surface != GroundSurface.Grass) continue;
                float tyre = Drop(grass, ground, 0d, GroundPrintKind.TirePair);
                Assert.That(tyre, NUnit.Framework.Is.InRange(0.15f, 0.25f), source + ": a fresh tyre mark per inked pixel");
                Assert.That(Drop(grass, ground, 24d, GroundPrintKind.TirePair), NUnit.Framework.Is.EqualTo(0f).Within(1e-5f), source + ": tyre gone at 24 h");
            }
        }

        [Test]
        public void TheBlendModelMatchesTheEditorLookOf71fa0dc()
        {
            // The 71fa0dc grass ink (0.07, 0.10, 0.04) at alpha 0.95 over the measured trail baseline
            // (71, 88, 59) drew a print whose editor mean was (24, 31, 17) (fix2 A-luminance-normalised).
            Color c = Composite(new Color32(71, 88, 59, 255), GroundPrintMath.InkColour(new Color(0.07f, 0.10f, 0.04f, 1f), 0.95f, true));
            Assert.That(c.r * 255f, NUnit.Framework.Is.EqualTo(24f).Within(4f));
            Assert.That(c.g * 255f, NUnit.Framework.Is.EqualTo(31f).Within(4f));
            Assert.That(c.b * 255f, NUnit.Framework.Is.EqualTo(17f).Within(4f));
        }

        [Test]
        public void GrassPrintsAreBrokenAndMudStaysACrispStamp()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            int size = GroundPrintShapes.EvenSize(s.ShapeTexturePixels);
            bool[] crisp = GroundPrintShapes.Mask(size);
            int crispInk = 0;
            foreach (bool b in crisp) if (b) crispInk++;

            bool[] atlas = GroundPrintShapes.Atlas(size, s.Surfaces, out int width);
            Assert.That(width, NUnit.Framework.Is.EqualTo(size * s.Surfaces.Length));
            for (int c = 0; c < s.Surfaces.Length; c++)
            {
                GroundPrintSurfaceStyle style = s.Surfaces[c];
                int ink = 0, lost = 0, bootCrisp = 0, bootKept = 0;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        bool a = atlas[y * width + c * size + x], m = crisp[y * size + x];
                        Assert.That(!a || m, NUnit.Framework.Is.True, $"{style.Surface}: breakup only removes ink");
                        if (a) ink++;
                        if (m && !a) lost++;
                        if (x >= size / 2 || !m) continue;
                        bootCrisp++;
                        if (a) bootKept++;
                        // The heel is never broken: a broken 4-cell heel was a detached speck (7c48fcb look).
                        if (GroundPrintShapes.IsHeel(size, y))
                            Assert.That(a, NUnit.Framework.Is.True, $"{style.Surface}: heel cell ({x},{y}) kept");
                    }
                bool crispStyle = style.EdgeBreakup <= 0f && style.InteriorBreakup <= 0f
                               && style.TireEdgeBreakup <= 0f && style.TireInteriorBreakup <= 0f;
                if (crispStyle)
                    Assert.That(lost, NUnit.Framework.Is.EqualTo(0), $"{style.Surface} keeps the crisp stamp");
                else
                {
                    Assert.That(lost, NUnit.Framework.Is.GreaterThan(0), $"{style.Surface} is broken up");
                    Assert.That(ink, NUnit.Framework.Is.GreaterThanOrEqualTo(crispInk / 2), $"{style.Surface} still reads as a print");
                }
                // The sole outline survives: the boot keeps at least 85% of its cells (grass 20 of 22).
                Assert.That(bootKept, NUnit.Framework.Is.GreaterThanOrEqualTo((int)System.Math.Ceiling(bootCrisp * 0.85)),
                            $"{style.Surface}: the boot keeps its shape ({bootKept}/{bootCrisp})");
            }
            Assert.That(s.TryGetStyle(GroundSurface.Mud, out GroundPrintSurfaceStyle mud), NUnit.Framework.Is.True);
            Assert.That(mud.EdgeBreakup, NUnit.Framework.Is.EqualTo(0f));
            Assert.That(mud.InteriorBreakup, NUnit.Framework.Is.EqualTo(0f));
            Assert.That(GroundPrintShapes.Atlas(size, s.Surfaces, out _), NUnit.Framework.Is.EqualTo(atlas), "deterministic");
        }

        // ---- the shipped config ---------------------------------------------------------------------

        private const string ConfigAssetPath = "Assets/_Project/Data/Config/GameConfig.asset";

        [Test]
        public void TheShippedAssetCarriesEveryGroundPrintKey()
        {
            string path = System.IO.Path.Combine(Application.dataPath, "..", ConfigAssetPath);
            Assert.That(System.IO.File.Exists(path), NUnit.Framework.Is.True, path);
            var block = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(path),
                @"^  GroundPrints:\r?\n((?:    .*\r?\n)+)", System.Text.RegularExpressions.RegexOptions.Multiline);
            Assert.That(block.Success, NUnit.Framework.Is.True, "GameConfig.asset has no GroundPrints block: every print number would read 0");
            foreach (var f in typeof(GroundPrintSettings).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                StringAssert.Contains(f.Name + ":", block.Groups[1].Value, f.Name + " is missing from the GroundPrints block");
        }

        [Test]
        public void TheShippedAssetMatchesTheCodeDefaults()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigAssetPath);
            Assert.That(config, NUnit.Framework.Is.Not.Null);
            GroundPrintSettings shipped = config.GroundPrints, code = GroundPrintSettings.Default;
            Assert.That(shipped.Enabled, NUnit.Framework.Is.True);
            Assert.That(shipped.LifetimeGameHours, NUnit.Framework.Is.EqualTo(code.LifetimeGameHours));
            Assert.That(shipped.Capacity, NUnit.Framework.Is.EqualTo(code.Capacity));
            Assert.That(shipped.StrideMetres, NUnit.Framework.Is.EqualTo(code.StrideMetres));
            Assert.That(shipped.FootLengthMetres, NUnit.Framework.Is.EqualTo(code.FootLengthMetres));
            Assert.That(shipped.TireSegmentMetres, NUnit.Framework.Is.EqualTo(code.TireSegmentMetres));
            Assert.That(shipped.Surfaces.Length, NUnit.Framework.Is.EqualTo(code.Surfaces.Length));
            for (int i = 0; i < code.Surfaces.Length; i++)
            {
                Assert.That(shipped.Surfaces[i].Surface, NUnit.Framework.Is.EqualTo(code.Surfaces[i].Surface));
                Assert.That(shipped.Surfaces[i].Tint, NUnit.Framework.Is.EqualTo(code.Surfaces[i].Tint), code.Surfaces[i].Surface + " tint");
                Assert.That(shipped.Surfaces[i].StartStrength, NUnit.Framework.Is.EqualTo(code.Surfaces[i].StartStrength), code.Surfaces[i].Surface + " strength");
                Assert.That(shipped.Surfaces[i].EdgeBreakup, NUnit.Framework.Is.EqualTo(code.Surfaces[i].EdgeBreakup), code.Surfaces[i].Surface + " edge breakup");
                Assert.That(shipped.Surfaces[i].InteriorBreakup, NUnit.Framework.Is.EqualTo(code.Surfaces[i].InteriorBreakup), code.Surfaces[i].Surface + " interior breakup");
                Assert.That(shipped.Surfaces[i].TireTint, NUnit.Framework.Is.EqualTo(code.Surfaces[i].TireTint), code.Surfaces[i].Surface + " tyre tint");
                Assert.That(shipped.Surfaces[i].TireStartStrength, NUnit.Framework.Is.EqualTo(code.Surfaces[i].TireStartStrength), code.Surfaces[i].Surface + " tyre strength");
                Assert.That(shipped.Surfaces[i].TireEdgeBreakup, NUnit.Framework.Is.EqualTo(code.Surfaces[i].TireEdgeBreakup), code.Surfaces[i].Surface + " tyre edge breakup");
                Assert.That(shipped.Surfaces[i].TireInteriorBreakup, NUnit.Framework.Is.EqualTo(code.Surfaces[i].TireInteriorBreakup), code.Surfaces[i].Surface + " tyre interior breakup");
            }
            Assert.That(shipped.Zones.Length, NUnit.Framework.Is.EqualTo(code.Zones.Length));
            for (int i = 0; i < code.Zones.Length; i++)
            {
                Assert.That(shipped.Zones[i].Zone, NUnit.Framework.Is.EqualTo(code.Zones[i].Zone));
                Assert.That(shipped.Zones[i].Surface, NUnit.Framework.Is.EqualTo(code.Zones[i].Surface));
            }
        }

        // ---- the placeholder art --------------------------------------------------------------------

        [Test]
        public void ThePlaceholderMaskHasABootWithAnArchAndATread()
        {
            int size = GroundPrintSettings.Default.ShapeTexturePixels;
            bool[] mask = GroundPrintShapes.Mask(size);
            size = GroundPrintShapes.EvenSize(size);
            int half = size / 2;
            int boot = 0, tread = 0;
            bool emptyBootRow = false;
            for (int y = 0; y < size; y++)
            {
                int rowInk = 0;
                for (int x = 0; x < half; x++) { if (mask[y * size + x]) { boot++; rowInk++; } if (mask[y * size + half + x]) tread++; }
                if (rowInk == 0) emptyBootRow = true;
            }
            Assert.That(boot, NUnit.Framework.Is.GreaterThan(0));
            Assert.That(tread, NUnit.Framework.Is.GreaterThan(0));
            Assert.That(emptyBootRow, NUnit.Framework.Is.True, "the arch gap between heel and sole");
        }
    }
}
