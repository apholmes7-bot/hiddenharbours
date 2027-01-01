using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // The spray by a lamp, on a real hull, at the right moment, and what it costs to come upon a region.
    public partial class SplashOnEverythingTests
    {
        private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;

        /// <summary>One pool on screen, as the lamps lay it. Given back by the answer.</summary>
        private static System.Action ALamp(Vector2 at, float high, float reach, float gain, Color colour)
        {
            FieldInfo drawn = typeof(LampPoolSystem).GetField("s_Drawn", Hidden);
            void Set(string field, Vector4 v) => ((Vector4[])typeof(LampPoolSystem).GetField(field, Hidden).GetValue(null))[0] = v;
            Set("s_FaceColor", new Vector4(colour.r, colour.g, colour.b, gain));
            Set("s_FaceLamp", new Vector4(at.x, at.y, high, reach));
            Set("s_FaceCone", new Vector4(0.6f, -1f, 0f, 1f));
            Set("s_FaceSea", Vector4.zero);
            Set("s_FaceWall", Vector4.zero);
            object was = drawn.GetValue(null);
            drawn.SetValue(null, 1);
            return () => drawn.SetValue(null, was);
        }

        /// <summary>The loose bits as they are, and the seas pixel by pixel: each square of one has a light of its own.</summary>
        private static IEnumerable<SeaForSplashes.Bit> Lit(GaleSpray spray)
        {
            foreach (SeaForSplashes.Bit bit in Flying(spray))
            {
                if (!bit.Sea) { yield return bit; continue; }
                Sprite shape = bit.Picture.sprite;
                Color32[] ink = shape.texture.GetPixels32();
                Vector2 corner = (Vector2)bit.Picture.transform.position - shape.pivot / 32f;
                int wide = shape.texture.width;
                for (int i = 0; i < ink.Length; i++)
                    if (ink[i].a > 0)
                        yield return new SeaForSplashes.Bit { bounds = new Bounds(corner + new Vector2(i % wide + 0.5f, i / wide + 0.5f) / 32f, Vector3.one * 0.01f), color = bit.color * ink[i], Picture = bit.Picture, Sea = true };
            }
        }

        /// <summary>What flies close by a lamp takes its light, warm as it is; what is beyond it stays as dark as the night.</summary>
        [Test]
        public void ByALampAtNight_WhatIsNearItIsLit_AndTheRestIsNot()
        {
            Pier(piles: true);
            GaleSpray spray = Spray();
            var night = new Color(0.12f, 0.14f, 0.2f, 1f);
            Color wasTint = Shader.GetGlobalColor("_DayNightTint");
            var lamp = new Vector2(0f, -3f);
            System.Action back = ALamp(lamp, 1.5f, 5f, 12f, new Color(1f, 0.86f, 0.6f));
            Shader.SetGlobalColor("_DayNightTint", night);
            try
            {
                float near = 0f, far = 0f, warm = 0f;
                Walk(spray, 30f, () =>
                {
                    foreach (SeaForSplashes.Bit bit in Lit(spray))
                    {
                        if (!bit.Sea) continue;
                        Color lift = LampPoolSystem.LiftOver(bit.bounds.min, bit.bounds.max);
                        float red = bit.color.r * night.r * Mathf.Pow(lift.r, 1f / 2.2f), blue = bit.color.b * night.b * Mathf.Pow(lift.b, 1f / 2.2f);
                        if (lift.maxColorComponent > 4f) { if (red > near) { near = red; warm = red / blue; } }
                        else if (lift.maxColorComponent <= 1.0001f) far = Mathf.Max(far, red);
                    }
                });
                TestContext.WriteLine($"red by the lamp {near:0.00}, {warm:0.00} of its blue; out of its light {far:0.00}");
                Assert.Greater(far, 0f, "control: some flies out of its light");
                Assert.Greater(near, far * 1.5f, "a lamp does nothing for what flies by it");
            }
            finally { back(); Shader.SetGlobalColor("_DayNightTint", wasTint); }
        }
        /// <summary>What is SEEN by a lamp at night: the colour, the night laid over it, and the pool over that. It never comes
        /// near white, and never above its own share of the day.</summary>
        [Test]
        public void ByALampAtNight_ItIsNeverBright([Values(0.08f, 0.16f, 0.4f)] float dark)
        {
            Pier(piles: true);
            GaleSpray spray = Spray();
            var night = new Color(dark, dark * 1.15f, dark * 1.6f, 1f);
            Color wasTint = Shader.GetGlobalColor("_DayNightTint");
            System.Action back = ALamp(new Vector2(0f, -3f), 4.5f, 12f, 8f, new Color(1f, 0.86f, 0.6f));
            Shader.SetGlobalColor("_DayNightTint", night);
            try
            {
                float most = 0f, unlit = 0f, lifted = 1f;
                Color byDay = GameServices.GaleLook.WetByDay;
                Walk(spray, 40f, () =>
                {
                    foreach (var r in Lit(spray))
                    {
                        Color lift = LampPoolSystem.LiftOver(r.bounds.min, r.bounds.max);
                        for (int c = 0; c < 3; c++)
                        {
                            float seen = r.color[c] * night[c] * Mathf.Pow(lift[c], 1f / 2.2f), least = GameServices.GaleLook.WetByDay[c] * night[c] + GameServices.GaleLook.WetInTheDark[c];
                            Assert.LessOrEqual(seen, Mathf.Max(least, GameServices.Splash.BrightestByALamp * byDay[c]) + 0.01f, $"by the lamp it glows: {seen:0.00} in channel {c}");
                            most = Mathf.Max(most, seen);
                            unlit = Mathf.Max(unlit, r.color[c] * night[c]);
                            lifted = Mathf.Max(lifted, lift[c]);
                        }
                    }
                });
                TestContext.WriteLine($"night {dark:0.00}: the pool lifts {lifted:0.0} times; seen {most:0.00} at most, {unlit:0.00} before the pool");
                Assert.Greater(lifted, 2f, "control: it flies in the lamp's light");
                if (dark < 0.3f) Assert.Less(most, 0.5f, "in the dark it shines");
            }
            finally { back(); Shader.SetGlobalColor("_DayNightTint", wasTint); }
        }

        /// <summary>Where several lamps stand together the frame holds their light down, and the spray must be told the same:
        /// told more than there is, it would darken itself beside the wharf's row of lanterns.</summary>
        [Test]
        public void WhereLampsStandTogether_ItIsToldTheHeldLight()
        {
            FieldInfo drawn = typeof(LampPoolSystem).GetField("s_Drawn", Hidden), hold = typeof(LampPoolSystem).GetField("s_Hold", Hidden);
            object wasHold = hold.GetValue(null);
            System.Action back = ALamp(new Vector2(0f, 0f), 3f, 9f, 30f, new Color(1f, 0.86f, 0.6f));
            try
            {
                foreach (string name in new[] { "s_FaceColor", "s_FaceLamp", "s_FaceCone", "s_FaceSea", "s_FaceWall" })
                {
                    var all = (Vector4[])typeof(LampPoolSystem).GetField(name, Hidden).GetValue(null);
                    all[1] = all[0];
                }
                hold.SetValue(null, Vector4.zero);
                Color one = LampPoolSystem.LiftOver(Vector2.zero, Vector2.zero);
                drawn.SetValue(null, 2);
                Color free = LampPoolSystem.LiftOver(Vector2.zero, Vector2.zero);
                Assert.Greater(free.r, one.r * 2f, "control: two lamps stack");
                hold.SetValue(null, new Vector4(12f, 12f, 12f, 0f));
                Color held = LampPoolSystem.LiftOver(Vector2.zero, Vector2.zero);
                TestContext.WriteLine($"one {one}, two {free}, held {held}");
                for (int c = 0; c < 3; c++) { Assert.LessOrEqual(held[c], 12.01f); Assert.GreaterOrEqual(held[c], 1f); }
                Assert.Greater(held.r, 6f, "held, not put out");
            }
            finally { hold.SetValue(null, wasHold); back(); }
        }
        // ---- on a real hull ----------------------------------------------------------------------------

        private const string Hulls = "Assets/_Project/Data/Boats/HullMeshes/";

        /// <summary>Her waterline cut out of her mesh afresh, triangle by triangle, as it is drawn: pairs of points.</summary>
        private static List<Vector2> LineOf(HullMeshDef def, IsoFacetHullRenderer hers)
        {
            Transform posed = hers.PosedMesh;
            Matrix4x4 level = IsoFacetMath.RigToWorld(hers.HeadingDirUnits, def.ElevationDeg, 0.0, 0.0);
            Vector2 stands = hers.transform.position;
            float ride = hers.HeavePixels / def.PxPerMetre;
            // How far a point of her stands out of the sea, by the game's own law of what the sea draws on her planking.
            float Out(Vector3 p)
            {
                Vector2 ground = stands + (Vector2)level.MultiplyVector(new Vector3(p.x, p.y, 0f));
                float tilt = posed.TransformPoint(p).y - (stands.y + ride + level.MultiplyVector(p).y);
                return p.z - HiddenHarbours.Boats.HullSettleMath.IsoWaterlineGain(def.ElevationDeg) * (SeaForSplashes.Lift(ground) - ride - tilt);
            }
            var line = new List<Vector2>();
            Vector3[] v = def.Mesh.vertices;
            int[] t = def.Mesh.triangles;
            var dry = new float[v.Length];
            for (int i = 0; i < v.Length; i++) dry[i] = Out(v[i]);
            for (int i = 0; i < t.Length; i += 3)
            {
                var cut = new List<Vector3>();
                for (int e = 0; e < 3; e++)
                {
                    int p = t[i + e], q = t[i + (e + 1) % 3];
                    if ((dry[p] < 0f) != (dry[q] < 0f)) cut.Add(Vector3.Lerp(v[p], v[q], dry[p] / (dry[p] - dry[q])));
                }
                if (cut.Count == 2) { line.Add(posed.TransformPoint(cut[0])); line.Add(posed.TransformPoint(cut[1])); }
            }
            return line;
        }

        /// <summary>Within her line, and a hand from it: some of it lies above on the screen and some below.</summary>
        private static bool WellInside(Vector2 p, List<Vector2> line)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < line.Count; i += 2)
            {
                Vector2 a = line[i], b = line[i + 1];
                if ((a.x < p.x) == (b.x < p.x)) continue;
                float y = Mathf.Lerp(a.y, b.y, (p.x - a.x) / (b.x - a.x));
                low = Mathf.Min(low, y); high = Mathf.Max(high, y);
            }
            return low < p.y && p.y < high && From(p, line) > 0.2f;
        }
        private static float From(Vector2 p, List<Vector2> line)
        {
            float least = float.MaxValue;
            for (int i = 0; i < line.Count; i += 2)
            {
                Vector2 a = line[i], b = line[i + 1] - a;
                least = Mathf.Min(least, (a + b * Mathf.Clamp01(b.sqrMagnitude > 0f ? Vector2.Dot(p - a, b) / b.sqrMagnitude : 0f) - p).magnitude);
            }
            return least;
        }

        /// <summary>She floats as the game floats her: on the sea amidships, set down in it to her waterline.</summary>
        private static void Float(IsoFacetHullRenderer hers, HullMeshDef def)
        {
            float sea = SeaForSplashes.Lift(hers.transform.position);
            hers.HeavePixels = hers.RidePixels = HiddenHarbours.Boats.HullSettleMath.SettleRideMeters(sea, def.RestingDraftMeters, def.ElevationDeg) * def.PxPerMetre;
            hers.ApplyPose();
        }

        /// <summary>A hull as the game draws her, under way or lying: wherever a sea stands up on her, no more than a hand of open
        /// water lies between the foot of it and the line the water draws round her.</summary>
        [Test]
        public void OnARealHull_ItStandsAtTheWaterlineSheIsDrawnWith(
            [Values("CapeIslanderIsoHullMesh", "DoryIsoHullMesh", "LobsterBoatIsoHullMesh")] string which, [Values(0f, 6f, 14f)] float roll)
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HullMeshDef>(Hulls + which + ".asset");
            Assert.IsNotNull(def);
            var hers = Make("hull").AddComponent<IsoFacetHullRenderer>();
            hers.Configure(IsoFacetHullPresentationService.ToSetup(def));
            GaleSpray spray = Spray();
            _sea.Wind = new Vector2(4f, 9f);
            float worst = 0f;
            string at = null;
            int thrown = 0;
            for (int heading = 0; heading < 8; heading++)
            {
                hers.HeadingDirUnits = heading + 0.4f;
                hers.RollDegrees = roll;
                Float(hers, def);
                Vector2 middle = hers.PosedMesh.TransformPoint(new Vector3(0f, 0f, def.RestingDraftMeters));
                var flew = new HashSet<int>();
                int turned = spray.StrikeCount;   // what is still falling broke on her as she lay before
                Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
                for (int i = 0; i < 30 * 12; i++)
                {
                    // As her foam lays her: near enough, and an egg.
                    RunOn(1f / 30f);
                    Float(hers, def);
                    PublishNow((Vector2)hers.transform.position + new Vector2(0.2f, -0.2f), new Vector2(def.WakeSternOffsetMeters, 0f), new Vector2(0f, def.WatertightHalfBeamMeters));
                    spray.Tick(1f / 30f);
                    foreach (var r in SeaForSplashes.Seas(spray))
                    {
                        if (r.Strike < turned || !flew.Add(r.Strike)) continue;
                        thrown++;
                        float off = From(r.Foot, LineOf(def, hers));
                        if (off <= worst) continue;
                        worst = off;
                        at = $"heading {heading}, {r.Foot - (Vector2)hers.transform.position} off her, riding {hers.HeavePixels / def.PxPerMetre:0.00}, the sea amidships {SeaForSplashes.Lift(hers.transform.position):0.00}";
                    }
                }
            }
            TestContext.WriteLine($"{which}, rolled {roll:0}: {thrown} thrown up, {worst:0.00} m of open water at most: {at}");
            Assert.Greater(thrown, 25);
            Assert.Less(worst, 0.2f, "it stands off her side in open water");
        }

        /// <summary>With her bow toward us her far bow lies low on the screen too: what breaks there is drawn behind her all the
        /// same, not on her foredeck, and what breaks on her near side before her.</summary>
        [Test]
        public void WhatBreaksOnHerFarSide_IsDrawnBehindHer()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HullMeshDef>(Hulls + "CapeIslanderIsoHullMesh.asset");
            GameObject root = Make("boat");
            var group = root.AddComponent<UnityEngine.Rendering.SortingGroup>();
            var hers = Make("hull").AddComponent<IsoFacetHullRenderer>();
            hers.transform.SetParent(root.transform, false);
            hers.Configure(IsoFacetHullPresentationService.ToSetup(def));
            GaleSpray spray = Spray();
            int before = 0, behind = 0;
            for (int heading = 0; heading < 8; heading++)
            {
                hers.HeadingDirUnits = heading + 0.4f;
                Float(hers, def);
                Vector2 middle = hers.PosedMesh.TransformPoint(new Vector3(0f, 0f, def.RestingDraftMeters));
                group.sortingOrder = EffectSorting.OrderAt(SortedEffect.WindSpray, middle.y) - 1;
                Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
                var flew = new HashSet<int>();
                int turned = spray.StrikeCount;   // what is still falling broke on her as she lay before
                foreach (float from in new[] { 1f, -1f })   // the sea on one side of her, then on the other
                {
                    _sea.Wind = new Vector2(0.3f, from) * 11f;
                    for (int i = 0; i < 30 * 10; i++)
                    {
                        RunOn(1f / 30f);
                        Float(hers, def);
                        PublishNow(hers.transform.position, new Vector2(def.WakeSternOffsetMeters, 0f), new Vector2(0f, def.WatertightHalfBeamMeters));
                        spray.Tick(1f / 30f);
                        for (int s = 0; s < GaleSpray.MostSeas; s++)
                        {
                            if (!spray.SeaAt(s, out Vector2 foot, out _, out int strike, out SpriteRenderer r) || strike < turned || !flew.Add(strike)) continue;
                            // Half a metre down the screen from there lies she herself: it is her far side. Up the screen: her near one.
                            Vector2 at = foot;
                            List<Vector2> line = LineOf(def, hers);
                            bool far = WellInside(at + new Vector2(0f, -0.5f), line);
                            if (far == WellInside(at + new Vector2(0f, 0.5f), line)) continue;   // where her side runs up the screen it is neither
                            if (far) { behind++; Assert.Less(r.sortingOrder, group.sortingOrder, $"heading {heading}: her far side breaks on her deck"); }
                            else { before++; Assert.Greater(r.sortingOrder, group.sortingOrder, $"heading {heading}: her near side breaks behind her"); }
                        }
                    }
                }
            }
            TestContext.WriteLine($"{before} before her, {behind} behind her");
            Assert.Greater(before, 20); Assert.Greater(behind, 20);
        }
        /// <summary>She is sorted anew as she rises and falls: what broke on her near side stays before her till it is spent.</summary>
        [Test]
        public void WhatBreaksOnHerNearSide_StaysBeforeHer_WhenSheIsSortedAnew()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HullMeshDef>(Hulls + "CapeIslanderIsoHullMesh.asset");
            GameObject root = Make("boat");
            var group = root.AddComponent<UnityEngine.Rendering.SortingGroup>();
            var hers = Make("hull").AddComponent<IsoFacetHullRenderer>();
            hers.transform.SetParent(root.transform, false);
            hers.Configure(IsoFacetHullPresentationService.ToSetup(def));
            GaleSpray spray = Spray();
            _sea.Wind = new Vector2(0.3f, 1f) * 11f;
            hers.HeadingDirUnits = 2.4f;
            Float(hers, def);
            Vector2 middle = hers.PosedMesh.TransformPoint(new Vector3(0f, 0f, def.RestingDraftMeters));
            int her = EffectSorting.OrderAt(SortedEffect.WindSpray, middle.y), before = 0;
            Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
            for (int i = 0; i < 30 * 12; i++)
            {
                group.sortingOrder = her + i / 7 % 5 * 3;
                RunOn(1f / 30f);
                Float(hers, def);
                PublishNow(hers.transform.position, new Vector2(def.WakeSternOffsetMeters, 0f), new Vector2(0f, def.WatertightHalfBeamMeters));
                spray.Tick(1f / 30f);
                for (int s = 0; s < GaleSpray.MostSeas; s++)
                {
                    if (!spray.SeaAt(s, out Vector2 foot, out _, out _, out SpriteRenderer r)) continue;
                    List<Vector2> line = LineOf(def, hers);
                    if (WellInside(foot + new Vector2(0f, -0.5f), line) || !WellInside(foot + new Vector2(0f, 0.5f), line)) continue;
                    before++;
                    Assert.Greater(r.sortingOrder, group.sortingOrder, "it goes behind her while it still flies");
                }
            }
            Assert.Greater(before, 30);
        }

        /// <summary>A boat rolling and pitching in it: her own plunging breaks nothing by itself, so a low sea laps at her and a
        /// high one breaks on her.</summary>
        [Test]
        public void AHigherSea_BreaksHarderOnAHull()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HullMeshDef>(Hulls + "CapeIslanderIsoHullMesh.asset");
            var most = new List<float>(); var usual = new List<float>();
            foreach (float wind in new[] { 5f, 9f, 14f })
            {
                var hers = Make("hull").AddComponent<IsoFacetHullRenderer>();
                hers.Configure(IsoFacetHullPresentationService.ToSetup(def));
                GaleSpray spray = Spray();
                _sea.Wind = new Vector2(-1f, 1f).normalized * wind;
                hers.HeadingDirUnits = 3.4f;
                var strikes = new List<GaleSpray.Strike>();
                int from = spray.StrikeCount;
                Vector2 middle = Vector2.zero;
                for (int i = 0; i < 30 * 90; i++)
                {
                    hers.RollDegrees = 6f * Mathf.Sin(i * 0.07f);   // the same plunging in every sea
                    Float(hers, def);
                    middle = hers.PosedMesh.TransformPoint(new Vector3(0f, 0f, def.RestingDraftMeters));
                    Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
                    RunOn(1f / 30f);
                    Float(hers, def);
                    PublishNow(hers.transform.position, new Vector2(def.WakeSternOffsetMeters, 0f), new Vector2(0f, def.WatertightHalfBeamMeters));
                    spray.Tick(1f / 30f);
                    // Written down when all of it has been thrown up.
                    for (; from < spray.StrikeCount && _clock.TotalSeconds - spray.StrikeNumber(from).When > 1.5; from++) if (i > 300) strikes.Add(spray.StrikeNumber(from));
                }
                Assert.Greater(strikes.Count, 8, $"at {wind} m/s hardly anything breaks on her");
                List<float> high = strikes.Select(s => s.Throw).OrderBy(x => x).ToList();
                most.Add(high[high.Count - 1]); usual.Add(high[high.Count * 3 / 4]);
                TestContext.WriteLine($"{wind} m/s: {strikes.Count} strikes, a quarter over {usual[usual.Count - 1]:0.00} m, {most[most.Count - 1]:0.00} m at most; crests to {strikes.Max(s => s.Crest):0.00} m");
                Object.DestroyImmediate(hers.gameObject);
                spray.enabled = false;
            }
            Assert.Greater(most[1], most[0]); Assert.Greater(most[2], most[1]);
            Assert.Greater(usual[2], 1.3f * usual[0], "a high sea breaks on her much as a low one does");
        }
        // ---- at the same time, the same ----------------------------------------------------------------

        /// <summary>He comes upon the place later, or the frames fall otherwise: from then on it is struck at the same moments and
        /// the same places, as hard: it is the same sea.</summary>
        [Test]
        public void TheSameClock_GivesTheSameStrikes_WhenCameUponLater()
        {
            Pier(piles: true);
            StandableSurfaces.Register(new Deck { Floor = new Rect(-20f, 7f, 14f, 3f), High = 1.5f });
            for (int i = 0; i < 4; i++) StruckFloats.Register(new Buoy { At = new Vector2(-9f + 5f * i, -7f) });
            _sea.Wind = new Vector2(4f, 13f);
            _sea.Level = -0.5f;
            List<GaleSpray.Strike> Strikes(double from, float dt)
            {
                _clock.TotalSeconds = from;
                GaleSpray spray = Spray();
                while (_clock.TotalSeconds < 5030.0) Step(spray, dt);
                var all = new List<GaleSpray.Strike>();
                int kept = spray.StrikeCount;
                while (_clock.TotalSeconds < 5072.0)
                {
                    Step(spray, dt);
                    while (kept < spray.StrikeCount && _clock.TotalSeconds - spray.StrikeNumber(kept).When > 1.5) all.Add(spray.StrikeNumber(kept++));
                }
                Object.DestroyImmediate(spray.gameObject);
                Object.DestroyImmediate(Camera.main.gameObject);
                return all;
            }
            int Shared(List<GaleSpray.Strike> a, List<GaleSpray.Strike> b) =>
                a.Count(s => b.Any(o => System.Math.Abs(o.When - s.When) < 0.15 && (o.At - s.At).sqrMagnitude < 0.15f && Mathf.Abs(o.Throw - s.Throw) < 0.1f + 0.15f * s.Throw));
            var first = Strikes(5000.0, 1f / 60f);
            var later = Strikes(5015.3, 1f / 60f);
            var slower = Strikes(5010.0, 1f / 35f);
            TestContext.WriteLine($"{first.Count} strikes; {Shared(first, later)} of them when come upon later, {Shared(first, slower)} at another frame rate");
            Assert.Greater(first.Count, 60);
            Assert.GreaterOrEqual(Shared(first, later), 0.9f * first.Count);
            Assert.GreaterOrEqual(Shared(first, slower), 0.85f * first.Count);
        }

        /// <summary>The tide goes over a shore, or the clock is moved on: what is no edge any more is not struck again.</summary>
        [Test]
        public void AShoreTheTideHasCovered_IsStruckNoMore([Values(false, true)] bool slept)
        {
            _bed.At = p => p.y * 0.5f - 1f;   // a beach: the edge lies at y = 2 + 2 x level
            _sea.Level = -1f;
            GaleSpray spray = Spray();
            Walk(spray, 20f);
            Assert.Greater(spray.PlaceCount, 3, "control: the beach is struck");
            Assert.AreEqual(0f, spray.StruckAt.y, 0.3f);
            _sea.Level = 1f;
            if (slept) _clock.TotalSeconds += 6 * 3600.0;
            var seen = new List<float>();
            Vector2 was = spray.StruckAt;
            Walk(spray, 40f, () => { if (spray.StruckAt != was) { was = spray.StruckAt; seen.Add(was.y); } });
            Assert.Greater(seen.Count, 5, "control: it breaks on where the edge is now");
            Assert.Less(seen.Max(y => Mathf.Abs(y - 4f)), 0.3f, "it goes on breaking where the edge was");
        }

        /// <summary>At the end of a pier the splash stands off the planks, not half over them.</summary>
        [Test]
        public void AtTheEndsOfADeck_ItStandsClearOfThePlanks()
        {
            var deck = new Deck { Floor = new Rect(-3f, -6f, 6f, 12f), High = 5.35f };
            StandableSurfaces.Register(deck);
            _sea.Wind = new Vector2(14f, 1f);
            GaleSpray spray = Spray();
            float over = 0f;
            int seen = 0;
            Walk(spray, 60f, () =>
            {
                foreach (var r in SeaForSplashes.Seas(spray))
                {
                    if (r.Foot.y < deck.Floor.yMin + 0.5f || r.bounds.max.y > deck.Floor.yMax) continue;
                    seen++;
                    over = Mathf.Max(over, r.bounds.max.x - deck.Floor.xMin);
                }
            });
            TestContext.WriteLine($"{seen} seen, at most {over:0.00} m of it over the planks");
            Assert.Greater(seen, 100);
            Assert.Less(over, 0.13f);
        }

        // ---- what it costs ------------------------------------------------------------------------------

        /// <summary>A region comes in with its rocks, its boats and a drawn sea, in a wind: all of it is learnt a little at a time,
        /// nothing is copied out of a picture, and no step is long.</summary>
        [Test]
        public void ARegionComingIn_CostsNoFrame()
        {
            {
                Pier(piles: true);
                const int Rocks = 30, Wide = 512;
                Transform land = Make("land").transform;
                for (int i = 0; i < 3000; i++) { var go = new GameObject("tree"); go.transform.SetParent(land, false); if (i % 3 == 0) go.AddComponent<SpriteRenderer>(); }
                var heights = new Texture2D[3];
                for (int k = 0; k < heights.Length; k++)
                {
                    heights[k] = new Texture2D(Wide, Wide, TextureFormat.R8, false);
                    _made.Add(heights[k]);
                    var told = new byte[Wide * Wide];
                    for (int i = 0; i < told.Length; i++) told[i] = (byte)(1 + 254 * (i / Wide) / Wide);
                    heights[k].SetPixelData(told, 0);
                    heights[k].Apply(false, false);
                }
                for (int i = 0; i < Rocks; i++)
                {
                    var picture = Make("stack " + i).AddComponent<SpriteRenderer>();
                    picture.transform.position = new Vector3(-15f + i, -8f);
                    picture.sprite = Sprite.Create(heights[i % 3], new Rect(i % 4 * 128, 0, 128, 128), new Vector2(0.5f, 0f), 32f);
                    _made.Add(picture.sprite);
                    var set = new UnityEditor.SerializedObject(picture.gameObject.AddComponent<TidalFaceWaterline>());
                    set.FindProperty("_heightTexture").objectReferenceValue = heights[i % 3];
                    set.FindProperty("_heightDecode").vector3Value = new Vector3(-1f, 2f, 0f);
                    set.ApplyModifiedPropertiesWithoutUndo();
                }
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HullMeshDef>(Hulls + "HarbourTugIsoHullMesh.asset");
                var hers = Make("hull").AddComponent<IsoFacetHullRenderer>();
                hers.transform.position = new Vector3(5f, -4f);
                hers.Configure(IsoFacetHullPresentationService.ToSetup(def));
                hers.ApplyPose();
                Vector2 middle = hers.PosedMesh.TransformPoint(new Vector3(0f, 0f, def.RestingDraftMeters));
                GaleSpray spray = Spray();
                var watch = new System.Diagnostics.Stopwatch();
                var took = new List<double>();
                long most = 0;
                int work = 0, steps = 0;
                for (; steps < 60 * 60 && !(spray.KnowsTheThings && steps > 600); steps++)
                {
                    PublishNow(middle, new Vector2(0f, def.WakeSternOffsetMeters), new Vector2(def.WatertightHalfBeamMeters, 0f));
                    RunOn(1f / 60f);
                    long before = System.GC.GetAllocatedBytesForCurrentThread();
                    watch.Restart();
                    spray.Tick(1f / 60f);
                    double ms = watch.Elapsed.TotalMilliseconds;
                    long made = System.GC.GetAllocatedBytesForCurrentThread() - before;
                    if (steps < 20) continue;   // the pool itself, at the start of the game
                    took.Add(ms);
                    most = System.Math.Max(most, made);
                    work = Mathf.Max(work, spray.WorkInAStep);
                }
                took.Sort();
                TestContext.WriteLine($"{steps} steps, {spray.RockCount} rocks; longest step {took[took.Count - 1]:0.00} ms, middle {took[took.Count / 2]:0.00}; {most} bytes in one step at most; {work} things looked at in one");
                Assert.AreEqual(Rocks, spray.RockCount);
                Assert.IsTrue(spray.KnowsTheThings);
                Assert.Less(work, 6000, "it reads too much in one step");
                Assert.Less(most, 32 * 1024, "a picture is copied");
                Assert.Less(took[took.Count * 9 / 10], 6.0,   // the clock on the wall: another program may take a step's time
                        "a step a player would feel");
            }
        }

        /// <summary>Under a roof, and where no sea is in or near the picture, there is nothing to look for.</summary>
        [Test]
        public void Indoors_AndFarFromTheSea_ItRests()
        {
            Pier();
            GaleSpray spray = Spray();
            Walk(spray, 10f);
            Assert.Greater(spray.PlaceCount, 0, "control");
            try
            {
                PlayerStorey.Report(this, true, 0);
                Walk(spray, 10f, () => { Assert.AreEqual(0, spray.Alive); Assert.AreEqual(0, spray.PlaceCount); });
            }
            finally { PlayerStorey.Clear(); }
            Walk(spray, 10f);
            Assert.Greater(spray.PlaceCount, 0, "it does not come back when he steps out");
            int asked = 0;
            _bed.At = _ => { asked++; return 20f; };
            Walk(spray, 1f);
            asked = 0;
            Walk(spray, 10f, () => Assert.AreEqual(0, spray.Alive));
            TestContext.WriteLine($"inland the ground is asked {asked / 300f:0.0} times a step");
            Assert.Less(asked, 300 * 12, "it goes on looking for the sea all over the land");
        }

        /// <summary>The decks named in the settings, each by the id it goes by in a region: a deck renamed or gone leaves its piles
        /// unknown and its splashes between them.</summary>
        [Test]
        public void EveryDeckNamedInTheSettings_StandsInSomeRegion()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            Assert.IsNotNull(config);
            var ids = config.Splash.Piles.Select(p => p.SurfaceId).Union(SplashSettings.Default.Piles.Select(p => p.SurfaceId)).ToHashSet();
            Assert.Greater(ids.Count, 3);
            var found = new HashSet<string>();
            foreach (string scene in Directory.GetFiles("Assets/_Project/Scenes", "*.unity", SearchOption.AllDirectories))
                foreach (string line in File.ReadLines(scene))
                {
                    int at = line.IndexOf("_id: ", System.StringComparison.Ordinal);
                    if (at >= 0 && ids.Contains(line.Substring(at + 5).Trim())) found.Add(line.Substring(at + 5).Trim());
                }
            CollectionAssert.AreEquivalent(ids, found, "a deck named in the splash settings is in no region any more");
        }
    }
}
