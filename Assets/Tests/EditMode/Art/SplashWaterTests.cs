using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>The look of one sea on one thing, as it is set out: a thin ragged sheet, dark within and light along its edge,
    /// that runs back down and leaves foam at the foot.</summary>
    public class SplashWaterTests
    {
        private const int Wide = SplashWater.LargeWide, High = SplashWater.LargeHigh;
        private static readonly Color32[] Tones = { default, new Color32(1, 0, 0, 255), new Color32(2, 0, 0, 255), new Color32(3, 0, 0, 255), new Color32(4, 0, 0, 255) };
        private readonly Color32[] _ink = new Color32[Wide * High];
        private RectInt _inked;

        private byte At(int x, int y) => _ink[(y + SplashWater.Below) * Wide + x + Wide / 2].r;

        private void Draw(SplashWater water, int body) { water.Lay(body, Wide, High); water.Ink(_ink, Tones, ref _inked); }

        private int APost(SplashWater water, int its)
        {
            System.Array.Clear(_ink, 0, _ink.Length);
            _inked = default;
            int body = water.Begin(its, 5f, Vector2.right, Vector2.zero, true, 500f);
            water.At(body).Lean = 15f;
            return body;
        }

        private static void Push(SplashWater water, int body, float seconds, float from = 0f)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) { water.At(body).Push = 1f; water.At(body).Reach = 70f * Mathf.Min(1f, 0.15f + (from + t) / 0.35f); water.Step(body, 1f / 60f); }
        }

        /// <summary>From the first tenth of a second on: an uneven upper edge, and light only along it.</summary>
        [Test]
        public void ItClimbsRagged_DarkWithin_LightAlongTheEdge([Values(0.12f, 0.25f, 0.4f)] float after)
        {
            int within = 0, light = 0, uneven = 0, filled = 0, edge = 0, open = 0;
            for (int its = 1; its <= 40; its++)
            {
                var water = new SplashWater();
                int body = APost(water, its * 977);
                Push(water, body, after);
                Draw(water, body);
                int lowest = int.MaxValue, highest = 0;
                for (int x = -5; x < 5; x++)
                {
                    int top = 0;
                    for (int y = 1; y < 70 && At(x, y) != 0; y++) top = y;
                    lowest = Mathf.Min(lowest, top);
                    highest = Mathf.Max(highest, top);
                    for (int y = 1; y <= top - 5; y++) { within++; if (At(x, y) == 3) light++; if (At(x, y) == 1) filled++; }
                }
                for (int x = -20; x < 20; x++) for (int y = 1; y < 90; y++) if (At(x, y) == 3) { edge++; if (At(x, y + 1) == 0 || At(x, y + 2) == 0) open++; }
                if (highest - lowest >= 2) uneven++;
            }
            TestContext.WriteLine($"after {after} s: uneven {uneven} of 40; within it {within}, dark {filled}, light {light}; light in all {edge}, on an edge {open}");
            Assert.GreaterOrEqual(uneven, 30, "its upper edge is a straight one");
            Assert.Greater(edge, 40 * 6, "its edge has no light"); Assert.Greater(open, edge * 0.8f, "it is light where it is no edge");
            if (within > 40) { Assert.Less(light, within * 0.08f, "it is white within"); Assert.Greater(filled, within * 0.45f, "it is not dark within"); }
        }

        /// <summary>When the sea lets go it runs back down the post: lower and lower, and some of it still on it a while after.</summary>
        [Test]
        public void ItRunsBackDown()
        {
            int late = 0;
            for (int its = 1; its <= 20; its++)
            {
                var water = new SplashWater();
                int body = APost(water, its * 977);
                Push(water, body, 0.5f);
                float was = float.MaxValue;
                for (int part = 0; part < 4; part++)
                {
                    for (int i = 0; i < 30; i++) { water.At(body).Push = 0f; water.Step(body, 1f / 60f); }
                    if (!water.At(body).Alive) break;
                    Draw(water, body);
                    int highest = 0;
                    for (int x = -5; x < 5; x++) for (int y = 1; y < 150; y++) if (At(x, y) != 0 && At(x, y + 1) != 0 && At(x, y + 2) != 0) highest = Mathf.Max(highest, y);
                    if (part > 1) Assert.LessOrEqual(highest, was + 1, "it climbs long after the sea has let go");
                    was = highest;
                    if (part == 1 && highest > 0) late++;
                }
            }
            Assert.Greater(late, 8, "nothing runs down the post");
        }

        /// <summary>The foam at the foot goes outward, and is gone with the next hollow, not before.</summary>
        [Test]
        public void ItsRingSpreads_AndDiesWithTheNextHollow()
        {
            var water = new SplashWater();
            int body = APost(water, 5);
            water.At(body).Ring = true;
            Push(water, body, 0.4f);
            int Out() { Draw(water, body); int most = 0; for (int x = 0; x < Wide / 2 - 1; x++) for (int y = -14; y < 1; y++) if (At(x, y) != 0 || At(-x, y) != 0) most = Mathf.Max(most, x); return most; }
            int young = Out();
            for (int i = 0; i < 90; i++) { water.At(body).Push = 0f; water.Step(body, 1f / 60f); }
            Assert.IsTrue(water.At(body).Alive, "it is gone before the hollow comes");
            int older = Out();
            Assert.Greater(older, young, "it does not spread");
            water.At(body).Ebb = 1f;
            for (int i = 0; i < 300 && water.At(body).Alive; i++) water.Step(body, 1f / 60f);
            Assert.IsFalse(water.At(body).Alive);
            Assert.AreEqual(0, water.Alive);
            Assert.AreEqual(0, water.BodyCount);
        }

        /// <summary>A sheet starts where the thing is drawn to meet the water, and nowhere beside it; on white water it has a dark line round it.</summary>
        [Test]
        public void OnARock_ItFollowsTheOutline_WithADarkLineRoundIt()
        {
            var water = new SplashWater();
            int body = water.Begin(41, 12f, Vector2.right, new Vector2(0f, -1f), true, 500f);
            water.At(body).Shade = true;
            for (int c = 0; c < water.ColumnsOf(body); c++) water.SetFoot(body, c, c % 8 - 4f, water.ColumnAt(body, c) < 6f);
            Push(water, body, 0.3f);
            Draw(water, body);
            int shade = 0, met = 0, stood = 0;
            for (int c = 0; c < water.ColumnsOf(body); c++)
            {
                int x = Mathf.FloorToInt(water.ColumnAt(body, c));
                if (x < 5)
                {
                    // It runs along the rock: not all of it is wet at once, but where it is, from the foot.
                    int foot = c % 8 - 4;
                    bool above = At(x, foot + 3) != 0 && At(x, foot + 4) != 0 && At(x, foot + 5) != 0;
                    stood++;
                    if (above) met++;
                    if (above) Assert.IsTrue(At(x, foot + 1) != 0 || At(x, foot + 2) != 0, $"column {c} does not start at the rock's foot");
                }
                if (x > 9) for (int y = -8; y < 3; y++) Assert.AreEqual(0, At(x, y), "it climbs beside the rock");
            }
            for (int i = 0; i < _ink.Length; i++) if (_ink[i].r == 4) shade++;
            Assert.Greater(shade, 20);
            Assert.GreaterOrEqual(met, stood / 3, "it hardly climbs the rock");
        }

        /// <summary>A sea meets a broad thing near one of its ends and runs along it, now from this end and now from that,
        /// and no two of them wet the same length.</summary>
        [Test]
        public void OnABroadThing_ItRunsAlongFromOneEnd()
        {
            int spread = 0, fromLeft = 0, fromRight = 0;
            var lengths = new System.Collections.Generic.HashSet<int>();
            for (int its = 1; its <= 40; its++)
            {
                var water = new SplashWater();
                System.Array.Clear(_ink, 0, _ink.Length);
                _inked = default;
                int body = water.Begin(its * 977, 20f, Vector2.right, new Vector2(0f, -1f), true, 500f);
                Assert.GreaterOrEqual(water.ColumnsOf(body), 30, "premise: it is broad");
                Push(water, body, 0.08f);
                Draw(water, body);
                Reach(out int west, out int east);
                int early = east - west;
                if (east >= west) { if (west + east < 0) fromLeft++; else fromRight++; }
                Push(water, body, 0.3f, 0.08f);
                Draw(water, body);
                Reach(out west, out east);
                if (east - west > early + 6) spread++;
                lengths.Add(east - west);
            }
            TestContext.WriteLine($"spread {spread} of 40, from the left {fromLeft}, from the right {fromRight}, lengths {lengths.Count}");
            Assert.GreaterOrEqual(spread, 34, "it stands along the whole of it at once");
            Assert.GreaterOrEqual(fromLeft, 8); Assert.GreaterOrEqual(fromRight, 8);
            Assert.GreaterOrEqual(lengths.Count, 6, "one sea wets the same length as the next");
        }

        private void Reach(out int west, out int east)
        {
            west = int.MaxValue; east = int.MinValue;
            for (int x = -30; x < 30; x++) for (int y = 2; y < 90; y++) if (At(x, y) != 0) { west = Mathf.Min(west, x); east = Mathf.Max(east, x); }
        }

        /// <summary>Where a floor lies open above it nothing of it is seen over that, also when the sea has risen since.</summary>
        [Test]
        public void NothingOfIt_IsSeenAboveItsCeiling([Values(30f, 12f, 0f)] float ceiling)
        {
            for (int its = 1; its <= 20; its++)
            {
                var water = new SplashWater();
                int body = APost(water, its * 977);
                water.At(body).Ring = false;   // on a thing under way, as where a floor lies open: the ring lies on the sea, not above
                Push(water, body, 0.25f);
                water.At(body).Ceiling = ceiling;
                for (int n = 0; n < 30; n++)
                {
                    if (!water.Step(body, 1f / 60f)) break;
                    Draw(water, body);
                    for (int x = -40; x < 40; x++) for (int y = (int)ceiling + 4; y < 140; y++) Assert.AreEqual(0, At(x, y), $"sea {its}, step {n}: water at ({x}, {y}) over a ceiling of {ceiling}");
                }
            }
        }

        /// <summary>Off a hull a strong sea is thrown out over the water, a weak one only laps at her; and none of it is seen
        /// over a floor that lies open.</summary>
        [Test]
        public void OffAHull_AStrongSeaIsThrownClear_AWeakOneLaps()
        {
            int Farthest(int its, float reach)
            {
                var water = new SplashWater();
                System.Array.Clear(_ink, 0, _ink.Length);
                _inked = default;
                int body = water.Begin(its * 977, 10f, Vector2.right, new Vector2(0f, -1f), false, 500f), low = 0;
                water.At(body).Ring = false;
                water.At(body).Leaves = true;
                water.At(body).Ceiling = 40f;
                for (int n = 0; n < 120; n++)
                {
                    water.At(body).Push = n < 24 ? 1f : 0f;
                    water.At(body).Reach = reach;
                    if (!water.Step(body, 1f / 60f)) break;
                    Draw(water, body);
                    for (int x = -40; x < 40; x++)
                    {
                        for (int y = 44; y < 140; y++) Assert.AreEqual(0, At(x, y), $"sea {its}, step {n}: water at ({x}, {y}) over an open floor");
                        for (int y = 1 - SplashWater.Below; y < low; y++) if (At(x, y) != 0) low = y;
                    }
                }
                return -low;
            }
            float strong = 0f, weak = 0f;
            for (int its = 1; its <= 12; its++) { strong += Farthest(its, 45f) / 12f; weak += Farthest(its, 8f) / 12f; }
            TestContext.WriteLine($"thrown out to {strong:0.0} pixels, a weak one to {weak:0.0}");
            Assert.Greater(strong, 12f, "it only climbs her side");
            Assert.Less(weak, strong / 3f, "a lap is thrown as far as a sea");
        }

        /// <summary>White water runs out over the sea from a hull by how hard the wave is, however low the floor that lies open.</summary>
        [Test]
        public void OffAHull_TheWaterGoesAside_ByHowHardTheSeaIs()
        {
            float Lies(float shove)
            {
                float most = 0f;
                for (int its = 1; its <= 12; its++)
                {
                    var water = new SplashWater();
                    System.Array.Clear(_ink, 0, _ink.Length);
                    _inked = default;
                    int body = water.Begin(its * 977, 10f, Vector2.right, new Vector2(0f, -1f), false, 500f), here = 0;
                    water.At(body).Ring = false;
                    water.At(body).Leaves = true;
                    water.At(body).Ceiling = 14f;
                    for (int n = 0; n < 90; n++)
                    {
                        water.At(body).Push = n < 24 ? 1f : 0f;
                        water.At(body).Reach = 12f;
                        water.At(body).Shove = shove;
                        if (!water.Step(body, 1f / 60f)) break;
                        Draw(water, body);
                        int lit = 0;
                        for (int x = -46; x < 46; x++)
                        {
                            for (int y = 18; y < 140; y++) Assert.AreEqual(0, At(x, y), $"sea {its}, step {n}: water at ({x}, {y}) over an open floor");
                            for (int y = 1 - SplashWater.Below; y < -4; y++) if (At(x, y) != 0) lit++;
                        }
                        here = Mathf.Max(here, lit);
                    }
                    most += here / 12f;
                }
                return most;
            }
            float low = Lies(10f), middle = Lies(30f), high = Lies(65f);
            TestContext.WriteLine($"white water on the sea beside her: {low:0}, {middle:0}, {high:0} pixels");
            Assert.Greater(middle, 2f * low);
            Assert.Greater(high, 2f * middle);
        }

        /// <summary>However many break at once: never more than there is room for, and the one with only foam left makes way.</summary>
        [Test]
        public void TheStoreIsNeverExceeded()
        {
            var water = new SplashWater();
            for (int i = 0; i < 400; i++)
            {
                int body = water.Begin(i, 21f, Vector2.right, Vector2.zero, true, 500f);
                if (body >= 0) water.At(body).Ring = true;
                for (int b = 0; b < SplashWater.MaxBodies; b++) { water.At(b).Push = b % 3 == 0 ? 1f : 0f; water.At(b).Reach = 90f; water.Step(b, 1f / 30f); }
                Assert.LessOrEqual(water.BodyCount, SplashWater.MaxBodies);
                Assert.LessOrEqual(water.Alive, SplashWater.MaxPieces);
            }
        }
    }
}