using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A GULL ON THE WATER GETS OUT OF A BOAT'S WAY BEFORE SHE ARRIVES</b> (director, 2026-12-20, on the
    /// trailer's harbour shot: <i>"it should fly away before a boat reaches it (normal bird behaviour)"</i>).
    ///
    /// <para>A gull is brought down onto the water by the flock's own descent, then a bare hull outline (Core's
    /// <see cref="IHullPresence"/>, no boat behind it) is run straight at her, slow and fast, small and large.
    /// When the hull's outline first reaches the spot she sat on, she must be up (off the water, above it) and
    /// her pivot outside the outline; at no tick may any bird of the flock sit on the water inside the outline,
    /// nor may the flushed bird be low enough to be drawn among the harbour (below the wheel's floor) over it.</para>
    ///
    /// <para>Headless-safe: nothing renders. The fixture is the clock: the flock is disabled and stepped by
    /// <see cref="GullFlock.Tick(double)"/>, the hull moved by the same milliseconds.</para>
    /// </summary>
    public class GullFlushPlayTests
    {
        readonly List<GameObject> _spawned = new();
        GullFlock _installed;
        bool _installedWasEnabled;
        IGameClock _clockBefore;
        IEnvironmentService _environmentBefore;
        IFishSchools _fishBefore;
        ITidalTerrain _terrainBefore;
        Color _tintBefore;
        Vector4 _windBefore;

        const double TickMilliseconds = 1000.0 / 60.0;
        const int WarmUpTicks = 90;
        const int PatienceTicks = 3600;
        static readonly Vector2 PlaceHalfSize = new Vector2(14f, 9f);
        static readonly Vector2 Spot = new Vector2(1.5f, -0.5f);
        const int BirdsOnShow = 5;
        const double WindHeading = 0.75;

        sealed class MovingHull : IHullPresence
        {
            public Vector2 Centre;
            public Vector2 Bow = Vector2.right;
            public float Length, HalfBeam;
            public HullFootprint Footprint => HullFootprint.FromBowDirection(Centre, Bow, Length, HalfBeam);
        }

        [SetUp]
        public void SetUp()
        {
            var camGo = Spawn("TestCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 12f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            _tintBefore = Shader.GetGlobalColor("_DayNightTint");
            _windBefore = Shader.GetGlobalVector("_WindWorld");
            Shader.SetGlobalColor("_DayNightTint", Color.white);
            Shader.SetGlobalVector("_WindWorld", Vector4.zero);

            _clockBefore = GameServices.Clock;
            _environmentBefore = GameServices.Environment;
            _fishBefore = GameServices.FishSchools;
            _terrainBefore = GameServices.TidalTerrain;
            GameServices.Clock = null;
            GameServices.Environment = null;
            GameServices.FishSchools = null;
            GameServices.TidalTerrain = null;     // no raster: everywhere is open water

            foreach (GullFlock f in Resources.FindObjectsOfTypeAll<GullFlock>())
                if (f != null && f.gameObject.name == "GullFlock" &&
                    (f.gameObject.hideFlags & HideFlags.HideAndDontSave) == HideFlags.HideAndDontSave)
                    _installed = f;
            if (_installed != null)
            {
                _installedWasEnabled = _installed.enabled;
                _installed.enabled = false;
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_installed != null) _installed.enabled = _installedWasEnabled;
            Shader.SetGlobalColor("_DayNightTint", _tintBefore);
            Shader.SetGlobalVector("_WindWorld", _windBefore);
            GameServices.Clock = _clockBefore;
            GameServices.Environment = _environmentBefore;
            GameServices.FishSchools = _fishBefore;
            GameServices.TidalTerrain = _terrainBefore;
            foreach (GameObject go in _spawned) if (go != null) Object.Destroy(go);
            _spawned.Clear();
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        static int BirdAloft(GullFlock flock, double minAltitude)
        {
            for (int i = 0; i < flock.BirdCount; i++)
            {
                SeagullSimBird b = flock.BirdState(i);
                if (b.FlockBound && b.IntentState < 0 &&
                    flock.Behaviour.SurfaceOf(b.State) == SeagullSurface.None &&
                    b.AltitudeMetres >= minAltitude) return i;
            }
            return -1;
        }

        GullFlock SettleBird(out int bird)
        {
            GullFlock flock = Spawn("FlushFlock").AddComponent<GullFlock>();
            flock.enabled = false;
            flock.PinFixtureHaunt(Vector2.zero, PlaceHalfSize, BirdsOnShow);
            Assert.Greater(flock.BirdCount, 0, "the flock built no birds");
            SeagullBehaviour table = flock.Behaviour;
            for (int i = 0; i < WarmUpTicks; i++) flock.Tick(TickMilliseconds);

            bird = BirdAloft(flock, 1.0);
            Assert.GreaterOrEqual(bird, 0, "no bird was airborne to send to the water");
            int splash = table.IndexOf(SeagullStates.Splash);
            Assert.IsTrue(flock.CommandLanding(bird, Spot, splash, WindHeading));
            bool down = false;
            for (int t = 0; t < PatienceTicks && !down; t++)
            {
                flock.Tick(TickMilliseconds);
                down = table.IdOf(flock.BirdState(bird).State) == SeagullStates.Float;
            }
            Assert.IsTrue(down, "the gull never settled on the water");
            return flock;
        }

        [Test]
        public void ASecondWalkerFlushesTheBirdOnlyWhileOnFoot()
        {
            var far = Spawn("DistantWalker").AddComponent<PlayerWalkController>();
            far.transform.position = PlaceHalfSize;
            var near = Spawn("NearbyWalker").AddComponent<PlayerWalkController>();
            near.transform.position = Spot;
            near.enabled = false; // the control switcher disables the walk controller on boarding
            try
            {
                // Transform enumerates its children, so collection assertions can equate two childless roots.
                Assert.IsTrue(OnFootPresences.Active.Contains(far.transform));
                Assert.IsFalse(OnFootPresences.Active.Contains(near.transform));
                GullFlock flock = SettleBird(out int bird);
                near.enabled = true;
                flock.Tick(TickMilliseconds);
                Assert.AreEqual(SeagullStates.Takeoff, flock.Behaviour.IdOf(flock.BirdState(bird).State));
                near.enabled = false;
                Assert.IsFalse(OnFootPresences.Active.Contains(near.transform));
                Assert.IsTrue(OnFootPresences.Active.Contains(far.transform));
            }
            finally
            {
                near.enabled = false;
                far.enabled = false;
            }
        }

        // Lengths and half-beams: the island dory (4.5 m) and the lobster boat (12.9 m, 2.4 m half-beam).
        [TestCase(4.5f, 0.85f, 0.5f, TestName = "ADoryAtACrawl")]
        [TestCase(12.9f, 2.4f, 0.75f, TestName = "TheLobsterBoatComingAlongsideSlowly")]
        [TestCase(12.9f, 2.4f, 2f, TestName = "TheLobsterBoatAtHarbourSpeed")]
        [TestCase(12.9f, 2.4f, 7f, TestName = "TheLobsterBoatAtSpeed")]
        public void AGullOnTheWaterIsUpAndClearBeforeTheHullArrives(float length, float halfBeam, float speed)
        {
            GullFlock flock = SettleBird(out int bird);
            SeagullBehaviour table = flock.Behaviour;

            // The hull comes in from the west, her centreline straight through the gull, from well beyond the
            // distance she should be seen at.
            double lead = GullFlush.LeadMetres(GullFlushTuning.Default, speed, length);
            var hull = new MovingHull
            {
                Centre = new Vector2(Spot.x - (float)(length * 0.5 + lead * 2.0 + 10.0), Spot.y),
                Length = length,
                HalfBeam = halfBeam,
            };
            HullPresences.Register(hull);
            try
            {
                double sky = table.Flock.AltitudeMinMetres;
                bool arrived = false;
                int ticks = Mathf.CeilToInt((float)((lead * 2.0 + 10.0 + length * 2.0) / speed * 60.0)) + 60;
                for (int t = 0; t < ticks; t++)
                {
                    hull.Centre += Vector2.right * (float)(speed * TickMilliseconds / 1000.0);
                    flock.Tick(TickMilliseconds);
                    HullFootprint f = hull.Footprint;

                    for (int i = 0; i < flock.BirdCount; i++)
                    {
                        if (flock.BoundKeyOf(i) < 0) continue;
                        SeagullSimBird b = flock.BirdState(i);
                        var at = new Vector2((float)b.X, (float)b.Y);
                        if (!f.Contains(at)) continue;
                        Assert.AreEqual(SeagullSurface.None, table.SurfaceOf(b.State),
                            $"tick {t}: bird {i} is {table.IdOf(b.State)} inside the hull's outline");
                        if (i != bird) continue;   // the wheel's own passes are the rig's, not this fix's
                        // The bird she put up keeps off her whole pass: no circling back over the hull, at
                        // any height, until she has gone by.
                        Assert.Fail($"tick {t}: the flushed bird {i} is over the hull ({b.AltitudeMetres:F2} m up, wheel " +
                                    $"floor {sky:F2} m) while the hull is still passing: she came back too soon");
                    }

                    if (!arrived && f.DistanceTo(Spot) <= 0f)
                    {
                        arrived = true;
                        SeagullSimBird b = flock.BirdState(bird);
                        Assert.AreEqual(SeagullSurface.None, table.SurfaceOf(b.State),
                            $"the hull reached the gull's spot and she was still {table.IdOf(b.State)}");
                        Assert.Greater(b.AltitudeMetres, 0.0, "the hull reached her spot and she was not up");
                        Assert.IsFalse(f.Contains(new Vector2((float)b.X, (float)b.Y)),
                            "the hull reached her spot and she was over her outline");
                    }
                }
                Assert.IsTrue(arrived, "the hull never reached the gull's spot: the fixture is wrong");
            }
            finally
            {
                HullPresences.Unregister(hull);
            }
        }

        /// <summary>A hull lying still: no gull is put down under her or inside her ring, over a long watch
        /// in which the flock's own decisions bring birds down all around her.</summary>
        [Test]
        public void NoGullSettlesUnderAMooredHull()
        {
            GullFlock flock = Spawn("MooredFlock").AddComponent<GullFlock>();
            flock.enabled = false;
            var hull = new MovingHull { Centre = Vector2.zero, Length = 12.9f, HalfBeam = 2.4f };
            HullPresences.Register(hull);
            try
            {
                flock.PinFixtureHaunt(Vector2.zero, PlaceHalfSize, BirdsOnShow);
                SeagullBehaviour table = flock.Behaviour;
                HullFootprint f = hull.Footprint;
                int sat = 0;
                for (int t = 0; t < PatienceTicks * 2; t++)
                {
                    flock.Tick(TickMilliseconds);
                    for (int i = 0; i < flock.BirdCount; i++)
                    {
                        if (flock.BoundKeyOf(i) < 0) continue;
                        SeagullSimBird b = flock.BirdState(i);
                        if (table.SurfaceOf(b.State) == SeagullSurface.None) continue;
                        sat++;
                        Assert.Greater(f.DistanceTo(new Vector2((float)b.X, (float)b.Y)), 0f,
                            $"tick {t}: bird {i} sits {table.IdOf(b.State)} on the moored hull's outline");
                    }
                }
                Assert.Greater(sat, 0, "no bird sat at all: the place was all hull and nothing was measured");
            }
            finally
            {
                HullPresences.Unregister(hull);
            }
        }
    }
}
