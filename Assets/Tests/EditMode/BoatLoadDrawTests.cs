using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A laden hull is drawn lower on the flat face too.</b> The flat face draws no waterline on any
    /// hull, so <see cref="MeshHullDriver"/> lowers a laden hull by the sink as the camera sees a vertical metre, has the
    /// drawer hide her below the same height up from the keel (the flat sea's cut), and tells her passengers through
    /// <see cref="MeshHullDriver.DrawnRideMeters"/>. An unladen hull, ledger or not, draws exactly as
    /// before: no ride, no heave. Headless: a recording renderer, a stub load, the real Drive body.
    /// </summary>
    public class BoatLoadDrawTests
    {
        const float Elevation = 40f;
        const int PxPerMetre = 32;

        readonly List<Object> _spawned = new();

        sealed class Clock : IGameClock
        {
            public double TotalSeconds { get; set; }
            public GameTime Now => new GameTime(TotalSeconds);
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
            public int DayIndex => 0;
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => 0f;
            public float HourOfDay => 12f;
        }

        sealed class RecordingRenderer : IHullMeshRenderer
        {
            public float HeadingDirUnits { get; set; }
            public float RollDegrees { get; set; }
            public float PitchDegrees { get; set; }
            public float HeavePixels { get; set; }
            public float RidePixels { get; set; }
            public float FlatSeaCutMeters { get; set; }
            public bool IsConfigured => true;
            public void SetSorting(int sortingLayerId, int sortingOrder) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => NoDeckOccupantSlots.Instance;
        }

        sealed class Weight : ILoadAboardSource
        {
            public float Kg;
            public float LoadAboardKg => Kg;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            GameServices.Clock = new Clock { TotalSeconds = 100 };
            var config = ScriptableObject.CreateInstance<GameConfig>();
            _spawned.Add(config);
            GameServices.Config = config;
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        (MeshHullDriver driver, RecordingRenderer renderer, BoatLoadAboard ledger) Rig(float kg, float deckHeight = 0f)
        {
            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            _spawned.Add(hull);
            hull.MassKg = 6800f;
            hull.LengthMeters = 12f;
            hull.DraughtMeters = 1.3f;
            hull.Propulsion = PropulsionType.Engine;

            var def = ScriptableObject.CreateInstance<HullMeshDef>();
            _spawned.Add(def);
            def.ElevationDeg = Elevation;
            def.PxPerMetre = PxPerMetre;
            def.RestingDraftMeters = 0.5f;
            def.WatertightDeckHeightMeters = deckHeight;

            var root = new GameObject("LadenHull");
            _spawned.Add(root);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var ledger = root.AddComponent<BoatLoadAboard>();
            ledger.SetHull(hull);
            if (kg > 0f) ledger.AddSource(new Weight { Kg = kg });
            ledger.Resolve();
            var renderer = new RecordingRenderer();
            var driver = root.AddComponent<MeshHullDriver>();
            driver.Configure(visual, renderer, def, zeroHeadingDegrees: 0f);
            driver.BindLoad(ledger);
            return (driver, renderer, ledger);
        }

        [Test]
        public void UnladenOnTheFlatFace_DrawsExactlyAsBefore()
        {
            Assert.IsFalse(DisplacedSea.IsActive, "these tests run on the flat face");
            var (driver, renderer, _) = Rig(0f);
            driver.Drive();
            Assert.That(driver.LoadSinkMeters, Is.EqualTo(0f));
            Assert.That(renderer.RidePixels, Is.EqualTo(0f));
            Assert.That(renderer.HeavePixels, Is.EqualTo(0f));
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(0f));
            Assert.That(driver.DrawnRideMeters, Is.EqualTo(0f));
        }

        [Test]
        public void LadenOnTheFlatFace_SitsLowerByTheSinkLaw_AndHerPassengersComeDownWithHer()
        {
            var (driver, renderer, ledger) = Rig(4068f);   // 125 pots of 32 kg and a full tank's worth
            driver.Drive();                                 // the first drive snaps to her load
            float sink = driver.LoadSinkMeters;
            Assert.That(sink, Is.GreaterThan(0f));
            Assert.That(sink, Is.EqualTo(ledger.Effect.SinkMeters));
            // Lowered by the sink as the camera sees a vertical metre, and cut at the same height up from
            // the keel, so the line where she meets the flat sea stays put.
            float expectedMeters = -sink * Mathf.Cos(Elevation * Mathf.Deg2Rad);
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(sink));
            Assert.That(driver.DrawnRideMeters, Is.EqualTo(expectedMeters).Within(1e-6f));
            Assert.That(renderer.RidePixels, Is.EqualTo(expectedMeters * PxPerMetre).Within(1e-4f));
            Assert.That(renderer.HeavePixels, Is.EqualTo(renderer.RidePixels).Within(1e-4f));
        }

        [Test]
        public void LadenOnTheFlatFace_IsTrimmedByTheStern()
        {
            var (driver, renderer, _) = Rig(4068f);
            driver.Drive();
            Assert.That(driver.LoadTrimDegrees, Is.GreaterThan(0f));
            Assert.That(renderer.PitchDegrees, Is.EqualTo(driver.LoadTrimDegrees).Within(1e-5f));
        }

        [Test]
        public void LadenOnTheFlatFace_NeverCutsUpToHerDeck()
        {
            // A deck line under her sink: the cut (and the lowering with it) stops a clearance below it,
            // so her cockpit sole is never opened to the sea.
            const float deck = 0.2f;
            var (driver, renderer, _) = Rig(4068f, deck);
            driver.Drive();
            float clearance = GameServices.BoatLoad.FlatSeaDeckClearanceMeters;
            Assert.That(clearance, Is.GreaterThan(0f));
            Assert.That(driver.LoadSinkMeters, Is.GreaterThan(deck), "the load would sink her past her deck");
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(deck - clearance).Within(1e-6f));
            Assert.That(driver.DrawnRideMeters,
                        Is.EqualTo(-(deck - clearance) * Mathf.Cos(Elevation * Mathf.Deg2Rad)).Within(1e-6f));
        }

        [Test]
        public void FlatSeaSink_IsTheLoadSink_BelowTheDeckClearance()
        {
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0f, 0.5f, 0.05f), Is.EqualTo(0f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.3f, 0.5f, 0.05f), Is.EqualTo(0.3f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0.5f, 0.05f), Is.EqualTo(0.45f).Within(1e-6f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0f, 0.05f), Is.EqualTo(0.6f), "no deck line, no limit");
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0.03f, 0.05f), Is.EqualTo(0f));
        }
    }
}
