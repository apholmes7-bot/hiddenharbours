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
    /// <see cref="MeshHullDriver.DrawnRideMeters"/>. Only on a POSITIVE reading that she is afloat, held for the
    /// policy's settle frames: no reading, aground, dried out or a region's first frames draw her whole. An unladen
    /// hull, ledger or not, draws exactly as before: no ride, no heave. Headless: a recording renderer, a stub load,
    /// a stub afloat reading, the real Drive body.
    /// </summary>
    public class BoatLoadDrawTests
    {
        const float Elevation = 40f;
        const int PxPerMetre = 32;
        const float LobsterDeck = 0.5f;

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

        sealed class Afloat : IHullAfloat
        {
            public bool HasReading = true;
            public bool IsAfloat = true;
            public bool TryReadAfloat(out bool afloat)
            {
                afloat = IsAfloat;
                return HasReading;
            }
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

        static float SettleSeconds => GameServices.BoatLoad.FlatSeaSettleSeconds;
        // A step of a tenth of the settle time: nine of them stay short of it whatever the float sum does.
        static float Step => SettleSeconds / 10f;

        // One drive that passes the whole settle time: the drive that first draws her load on the flat face.
        static void DriveSettled(MeshHullDriver driver) => driver.Drive(SettleSeconds);

        (MeshHullDriver driver, RecordingRenderer renderer, BoatLoadAboard ledger, Afloat afloat) Rig(
            float kg, float deckHeight = LobsterDeck, bool bindAfloat = true)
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
            var afloat = new Afloat();
            if (bindAfloat) driver.BindAfloat(afloat);
            return (driver, renderer, ledger, afloat);
        }

        static void AssertDrawnWhole(MeshHullDriver driver, RecordingRenderer renderer, string why)
        {
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(0f), why);
            Assert.That(renderer.RidePixels, Is.EqualTo(0f), why);
            Assert.That(driver.DrawnRideMeters, Is.EqualTo(0f), why);
        }

        [Test]
        public void UnladenOnTheFlatFace_DrawsExactlyAsBefore()
        {
            Assert.IsFalse(DisplacedSea.IsActive, "these tests run on the flat face");
            var (driver, renderer, _, _) = Rig(0f);
            DriveSettled(driver);
            Assert.That(driver.LoadSinkMeters, Is.EqualTo(0f));
            Assert.That(renderer.HeavePixels, Is.EqualTo(0f));
            AssertDrawnWhole(driver, renderer, "nothing aboard");
        }

        [Test]
        public void LadenOnTheFlatFace_SitsLowerByTheSinkLaw_AndHerPassengersComeDownWithHer()
        {
            var (driver, renderer, ledger, _) = Rig(4000f);   // 125 pots of 32 kg
            DriveSettled(driver);
            float sink = driver.LoadSinkMeters;
            Assert.That(sink, Is.GreaterThan(0f));
            Assert.That(sink, Is.EqualTo(ledger.Effect.SinkMeters));
            Assert.That(sink, Is.LessThan(LobsterDeck - GameServices.BoatLoad.FlatSeaDeckClearanceMeters),
                        "this load stays under her deck line, so the full sink is drawn");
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
            var (driver, renderer, _, _) = Rig(4000f);
            DriveSettled(driver);
            Assert.That(driver.LoadTrimDegrees, Is.GreaterThan(0f));
            Assert.That(renderer.PitchDegrees, Is.EqualTo(driver.LoadTrimDegrees).Within(1e-5f));
        }

        [Test]
        public void LadenOnTheFlatFace_NeverCutsUpToHerDeck()
        {
            // A deck line under her sink: the cut (and the lowering with it) stops a clearance below it,
            // so her cockpit sole is never opened to the sea.
            const float deck = 0.2f;
            var (driver, renderer, _, _) = Rig(4000f, deck);
            DriveSettled(driver);
            float clearance = GameServices.BoatLoad.FlatSeaDeckClearanceMeters;
            Assert.That(clearance, Is.GreaterThan(0f));
            Assert.That(driver.LoadSinkMeters, Is.GreaterThan(deck), "the load would sink her past her deck");
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(deck - clearance).Within(1e-6f));
            Assert.That(driver.DrawnRideMeters,
                        Is.EqualTo(-(deck - clearance) * Mathf.Cos(Elevation * Mathf.Deg2Rad)).Within(1e-6f));
        }

        [Test]
        public void LadenWithNoDeckLine_IsNeverCut()
        {
            // No deck line means nowhere the cut is known to be safe: the flat face draws her whole.
            var (driver, renderer, _, _) = Rig(4000f, deckHeight: 0f);
            DriveSettled(driver);
            Assert.That(driver.LoadSinkMeters, Is.GreaterThan(0f), "she is laden");
            AssertDrawnWhole(driver, renderer, "a hull with no deck line has no safe cut");
        }

        [Test]
        public void LadenWithNoAfloatReading_IsDrawnWhole()
        {
            var (driver, renderer, _, _) = Rig(4000f, bindAfloat: false);
            DriveSettled(driver);
            AssertDrawnWhole(driver, renderer, "no source can say she floats");

            var (driver2, renderer2, _, afloat2) = Rig(4000f);
            afloat2.HasReading = false;   // a controller that has not measured the water yet
            DriveSettled(driver2);
            AssertDrawnWhole(driver2, renderer2, "a source with no reading is no positive signal");
        }

        [Test]
        public void LadenAndAground_OrDriedOut_IsDrawnWhole_AndRefloated_SettlesFirst()
        {
            var (driver, renderer, _, afloat) = Rig(4000f);
            var aground = new Afloat { IsAfloat = false };
            driver.BindAfloat(aground);   // her controller afloat, her tide ride dried out: aground wins
            DriveSettled(driver);
            AssertDrawnWhole(driver, renderer, "any source saying aground overrides");

            driver.BindAfloat(afloat);
            aground.HasReading = false;   // the tide comes back
            for (int i = 0; i < 9; i++)
            {
                driver.Drive(Step);
                AssertDrawnWhole(driver, renderer, $"refloated step {i}: still settling");
            }
            driver.Drive(SettleSeconds);
            Assert.That(renderer.FlatSeaCutMeters, Is.GreaterThan(0f), "afloat and settled: her load is drawn");
        }

        [Test]
        public void ARegionsFirstFrames_DrawHerWhole_UntilSettled()
        {
            Assert.That(SettleSeconds, Is.GreaterThan(0f), "the shipped policy waits before it cuts");
            var (driver, renderer, _, _) = Rig(4000f);
            for (int i = 0; i < 9; i++)
            {
                driver.Drive(Step);
                AssertDrawnWhole(driver, renderer, $"step {i}: the displaced sea may not be up yet");
            }
            driver.Drive(SettleSeconds);
            Assert.That(renderer.FlatSeaCutMeters, Is.GreaterThan(0f));
        }

        [Test]
        public void TheSettle_IsTime_NotFrames()
        {
            // A fast frame rate does not cut her sooner: a thousand drives that add up to under the settle
            // time still draw her whole, and the time passing is what settles her.
            var (driver, renderer, _, _) = Rig(4000f);
            float tiny = SettleSeconds / 2000f;
            for (int i = 0; i < 1000; i++) driver.Drive(tiny);
            AssertDrawnWhole(driver, renderer, "a thousand frames in half the settle time");
            Assert.That(driver.FlatAfloatSeconds, Is.LessThan(SettleSeconds));
            driver.Drive(SettleSeconds);
            Assert.That(renderer.FlatSeaCutMeters, Is.GreaterThan(0f), "the time has passed");
        }

        [Test]
        public void Disabled_SheTakesHerCutWithHer()
        {
            var (driver, renderer, _, _) = Rig(4000f);
            DriveSettled(driver);
            Assert.That(renderer.FlatSeaCutMeters, Is.GreaterThan(0f), "laden and settled: cut");
            typeof(MeshHullDriver).GetMethod("OnDisable",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(driver, null);   // EditMode does not run the lifecycle: call it as the engine would
            Assert.That(renderer.FlatSeaCutMeters, Is.EqualTo(0f), "no stale cut (nor its variant) on a disabled hull");
            Assert.That(driver.FlatSeaCutDrawnMeters, Is.EqualTo(0f));
            Assert.That(driver.FlatAfloatSeconds, Is.EqualTo(0f), "re-enabled, she settles again");
        }

        [Test]
        public void FlatSeaSink_IsTheLoadSink_BelowTheDeckClearance()
        {
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0f, 0.5f, 0.05f), Is.EqualTo(0f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.3f, 0.5f, 0.05f), Is.EqualTo(0.3f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0.5f, 0.05f), Is.EqualTo(0.45f).Within(1e-6f));
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0f, 0.05f), Is.EqualTo(0f), "no deck line, no cut");
            Assert.That(MeshHullDriver.FlatSeaSinkMeters(0.6f, 0.03f, 0.05f), Is.EqualTo(0f));
        }
    }
}
