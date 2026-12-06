#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// ⭐ <b>A pallet of goods moved from the dock to the store on forks</b>, under a running physics pump,
    /// on a test fixture (no region scene). The machine is a STAND-IN: the utility quad's committed
    /// geometry wearing the shipped tractor forks (<c>implement.tractor_forks</c>) at a hand-placed fork
    /// mount, because no tractor or forklift body exists yet. The pallet kind and the goods are the shipped
    /// data (<c>pallet.gma</c>, the island goods table).
    ///
    /// <para>Two drivers, one machine and one set of fork rules: the PLAYER through the real control mode
    /// (the lever reaches the forks through <see cref="IImplementSeat"/>, held on a
    /// <see cref="HeldDriveInput"/> because a headless run presses no keys), and an NPC through a
    /// <see cref="ForkJobRunner"/> of authored steps.</para>
    ///
    /// <para><b>The bar is distance and counts, not frames.</b> Every loop runs to its condition and fails
    /// loudly at a step cap.</para>
    /// </summary>
    public class ForkPalletMovePlayTests
    {
        const string ForksPath = "Assets/_Project/Data/Vehicles/Implements/TractorForks.asset";
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string GroceriesPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Groceries.asset";
        const string PropanePath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Propane.asset";

        // ---- the stand-in's committed art (atvIsoRig.atvPack.gameplay.json → bodies.quad) ------------
        static readonly Vector3 QuadSeat = new Vector3(0f, -0.30f, 0.90f);
        static readonly Vector2 StreetSide = new Vector2(-1.19f, -0.30f);
        static readonly Vector2 CurbSide = new Vector2(1.19f, -0.30f);
        // ---- the hand-placed fork mount a real body would publish ------------------------------------
        static readonly Vector2 ForkHeel = new Vector2(0f, 1.0f);

        static readonly Vector2 DockAt = new Vector2(0f, 6f);
        static readonly Vector2 StoreAt = new Vector2(15f, 22f);
        const string DockSpotId = "spot.fixture_dock";
        const string StoreSpotId = "spot.fixture_store";
        const float GroceriesUnits = 120f, PropaneUnits = 40f;
        const float PropaneOnlyUnits = 150f;   // a cage of cylinders, over the propane look's full line
        const float CarryMetres = 20f;
        const int MaxSteps = 6000;   // 120 s of physics: fails loudly, never hangs

        readonly List<Object> _spawned = new List<Object>();
        readonly List<LoadDelivered> _delivered = new List<LoadDelivered>();
        readonly List<ForkRefused> _refused = new List<ForkRefused>();
        HeldDriveInput _held;

        sealed class DryGround : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => 6f;
        }

        sealed class StillWater : IEnvironmentService
        {
            public int WorldSeed => 12345;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            InteractVerb.Reset();
            DriveSeats.Reset();
            EventBus.Clear<ControlModeChanged>();
            GameServices.Environment = new StillWater();
            GameServices.TidalTerrain = new DryGround();
            EventBus.Subscribe<LoadDelivered>(OnDelivered);
            EventBus.Subscribe<ForkRefused>(OnRefused);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<LoadDelivered>(OnDelivered);
            EventBus.Unsubscribe<ForkRefused>(OnRefused);
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveVehicleChanged>();
            EventBus.Clear<DriveSeatRequested>();
            Interactables.Clear();
            InteractVerb.Reset();
            InteractionGate.Reset();
            DriveSeats.Reset();
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            _delivered.Clear();
            _refused.Clear();
        }

        void OnDelivered(LoadDelivered e) => _delivered.Add(e);
        void OnRefused(ForkRefused e) => _refused.Add(e);

        // ---- the fixture -------------------------------------------------------------------------------

        sealed class Yard
        {
            public VehicleController Controller;
            public ForkCarrier Forks;
            public VehicleDoor Door;
            public GameObject MachineGo;
            public Pallet Pallet;
            public PalletSpot Dock, Store;
            public IslandGoodDef Groceries, Propane;
        }

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
        }

        Yard BuildYard(bool propaneOnly = false)
        {
            var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up } };
            mesh.triangles = new[] { 0, 1, 2 };
            _spawned.Add(mesh);

            var meshDef = ScriptableObject.CreateInstance<VehicleMeshDef>();
            _spawned.Add(meshDef);
            meshDef.Id = "vehiclemesh.utility_quad";
            meshDef.Mesh = mesh;
            meshDef.Ramps = new[] { new HullMeshDef.Ramp { Colors = new Color32[] { new Color32(255, 255, 255, 255) } } };
            meshDef.Bayer16 = new float[16];
            meshDef.PxPerMetre = 32;
            meshDef.CellW = 256;
            meshDef.CellH = 192;
            meshDef.WheelbaseMeters = 1.28f;
            meshDef.FrontTrackMeters = 0.96f;
            meshDef.WheelRadiusMeters = 0.315f;
            meshDef.FrontAxleY = 0.64f;
            meshDef.RearAxleY = -0.64f;
            meshDef.MaxInnerSteerDegrees = 30f;
            meshDef.MaxOuterSteerDegrees = 21.94f;
            meshDef.DriveDoorLocal = StreetSide;
            meshDef.AltDriveDoorLocal = CurbSide;
            meshDef.DriverSeatLocal = QuadSeat;
            meshDef.WayInInteractId = "ride";

            var def = ScriptableObject.CreateInstance<VehicleDef>();
            _spawned.Add(def);
            def.Id = "vehicle.utility_quad";
            def.KindToken = "road_vehicle";
            def.Mesh = meshDef;
            def.MassKg = 300f;
            def.MaxSpeedMetersPerSecond = 9f;
            def.AccelerationMetersPerSecondSquared = 4f;
            def.BrakingMetersPerSecondSquared = 6.5f;
            def.CoastDecelerationMetersPerSecondSquared = 3f;
            def.CameraWorldHeightMeters = 12f;
            def.Forks = Load<ForkImplementDef>(ForksPath);   // the stand-in wears the shipped forks
            def.ForkMountLocal = ForkHeel;

            var machineGo = new GameObject("StandInForkMachine", typeof(Rigidbody2D));
            _spawned.Add(machineGo);
            machineGo.GetComponent<Rigidbody2D>().gravityScale = 0f;
            VehicleController controller = machineGo.AddComponent<VehicleController>();
            controller.SetVehicle(def);
            ForkCarrier forks = machineGo.AddComponent<ForkCarrier>();
            VehicleDoor door = machineGo.AddComponent<VehicleDoor>();

            var yard = new Yard
            {
                Controller = controller, Forks = forks, Door = door, MachineGo = machineGo,
                Groceries = Load<IslandGoodDef>(GroceriesPath), Propane = Load<IslandGoodDef>(PropanePath),
            };

            yard.Dock = Spot(DockSpotId, DockAt, new Vector2(2f, 2f));
            yard.Store = Spot(StoreSpotId, StoreAt, new Vector2(5f, 5f));

            var palletGo = new GameObject("Pallet_dock_1");
            _spawned.Add(palletGo);
            palletGo.transform.position = DockAt;
            palletGo.SetActive(false);
            yard.Pallet = palletGo.AddComponent<Pallet>();
            yard.Pallet.Configure(Load<PalletDef>(PalletPath), "pallet.fixture_dock_1");
            palletGo.SetActive(true);
            if (propaneOnly)
            {
                Assert.That(yard.Pallet.TryLoad(yard.Propane, PropaneOnlyUnits), Is.True);
                return yard;
            }
            Assert.That(yard.Pallet.TryLoad(yard.Groceries, GroceriesUnits), Is.True);
            Assert.That(yard.Pallet.TryLoad(yard.Propane, PropaneUnits), Is.True);
            return yard;
        }

        PalletSpot Spot(string id, Vector2 at, Vector2 half)
        {
            var go = new GameObject(id);
            _spawned.Add(go);
            go.transform.position = at;
            go.SetActive(false);
            PalletSpot spot = go.AddComponent<PalletSpot>();
            spot.Configure(id, half);
            go.SetActive(true);
            return spot;
        }

        ControlSwitcher SeatThePlayer(Yard yard)
        {
            var playerGo = new GameObject("Fisher", typeof(SpriteRenderer), typeof(Rigidbody2D));
            _spawned.Add(playerGo);
            playerGo.transform.position = yard.MachineGo.transform.TransformPoint(StreetSide);
            PlayerWalkController walk = playerGo.AddComponent<PlayerWalkController>();

            var switcherGo = new GameObject("Switcher");
            _spawned.Add(switcherGo);
            ControlSwitcher switcher = switcherGo.AddComponent<ControlSwitcher>();
            switcher.Configure(walk, null, null, null, 0f, null);
            _held = new HeldDriveInput();
            switcher.ConfigureDriveInput(_held);
            Assert.IsTrue(switcher.TryEnterDriving(yard.Door), "the player could not take the seat.");
            return switcher;
        }

        void AssertCountsAtEachEnd(Yard yard, string when)
        {
            Assert.That(yard.Dock.UnitsOf(yard.Groceries.Id), Is.EqualTo(0f), when + ": groceries left at the dock");
            Assert.That(yard.Dock.UnitsOf(yard.Propane.Id), Is.EqualTo(0f), when + ": propane left at the dock");
            Assert.That(yard.Store.UnitsOf(yard.Groceries.Id), Is.EqualTo(GroceriesUnits), when + ": groceries at the store");
            Assert.That(yard.Store.UnitsOf(yard.Propane.Id), Is.EqualTo(PropaneUnits), when + ": propane at the store");
            Assert.That(_delivered.Count, Is.EqualTo(1), when + ": one delivery");
            Assert.That(_delivered[0].SpotId, Is.EqualTo(StoreSpotId));
            Assert.That(_delivered[0].LiftableId, Is.EqualTo("pallet.fixture_dock_1"));
            Assert.That(_delivered[0].VehicleId, Is.EqualTo("vehicle.utility_quad"));
        }

        // =================================================================================================
        //  THE PLAYER
        // =================================================================================================

        [UnityTest]
        public IEnumerator ThePlayer_DrivesUnderThePallet_LiftsIt_CarriesItTwentyMetresWithATurn_AndSetsItDown()
        {
            Yard yard = BuildYard();
            yield return null;
            ControlSwitcher switcher = SeatThePlayer(yard);
            yield return null;

            Assert.That(yard.Dock.UnitsOf(yard.Groceries.Id), Is.EqualTo(GroceriesUnits), "the goods start at the dock");
            Assert.That(yard.Store.UnitsOf(yard.Groceries.Id), Is.EqualTo(0f));

            // ---- in under it, forks low ---------------------------------------------------------------
            _held.Set(0.15f, 0f, false);
            int steps = 0;
            while (!(yard.Forks.TryGetEngaged(out ILiftable under, out ForkEngagement e) && ReferenceEquals(under, yard.Pallet)))
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "she never got her forks into the pallet's pockets.");
                yield return new WaitForFixedUpdate();
            }
            _held.Set(0f, 0f, true);
            yield return UntilStopped(yard);

            // ---- lift ---------------------------------------------------------------------------------
            _held.SetLift(1f);
            steps = 0;
            while (yard.Forks.Load == null || yard.Forks.LiftMeters < 0.2f)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "the forks never took the pallet up.");
                yield return new WaitForFixedUpdate();
            }
            _held.SetLift(0f);
            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Forks));
            Assert.That(yard.Controller.ImplementNarrowed, Is.True, "a loaded machine drives like one");
            Assert.That(yard.Dock.UnitsOf(yard.Groceries.Id), Is.EqualTo(0f), "on the forks it is in transit, at neither end");

            // ---- carry to the store, turning on the way -----------------------------------------------
            float odoFrom = yard.Controller.OdometerMeters;
            float headingFrom = yard.MachineGo.transform.eulerAngles.z;
            var tuning = RouteDriver.TuningFor(yard.Controller.Vehicle);
            steps = 0;
            while (Vector2.Distance(yard.Pallet.Position, StoreAt) > 1.2f)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "she never reached the store with the pallet.");
                Vector2 pos = yard.MachineGo.transform.position;
                DriveDemand d = RouteFollowMath.Toward(BoatKinematics.BearingDegrees(yard.MachineGo.transform.up),
                                                       pos, StoreAt, false, tuning);
                _held.Set(d.Throttle, d.Steer, false);
                yield return new WaitForFixedUpdate();
                Assert.That(yard.Forks.Load, Is.SameAs(yard.Pallet), "the pallet fell off the forks on the way.");
            }
            _held.Set(0f, 0f, true);
            yield return UntilStopped(yard);

            Assert.That(yard.Controller.OdometerMeters - odoFrom, Is.GreaterThanOrEqualTo(CarryMetres),
                "the carry was shorter than twenty metres.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(headingFrom, yard.MachineGo.transform.eulerAngles.z)),
                Is.GreaterThan(20f), "the carry had no turn in it.");

            // ---- set it down --------------------------------------------------------------------------
            _held.SetLift(-1f);
            steps = 0;
            while (yard.Forks.Load != null || yard.Forks.LiftMeters > yard.Forks.Implement.MinLiftMeters + 1e-4f)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "the forks never set the pallet down.");
                yield return new WaitForFixedUpdate();
            }
            _held.SetLift(0f);

            Assert.That(_held.Reads, Is.GreaterThan(0), "the switcher never asked the input source.");
            Assert.That(_refused, Is.Empty, "a clean run should not be refused anything.");
            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            AssertCountsAtEachEnd(yard, "player");
            Assert.That(switcher.Mode, Is.EqualTo(ControlMode.Driving));
        }

        [UnityTest]
        public IEnumerator ThePlayer_IsToldWhenTheForksAreNotUnder_AndNothingMoves()
        {
            Yard yard = BuildYard();
            yard.MachineGo.transform.position = new Vector3(0.8f, 3.2f, 0f);   // forks beside the pallet
            yield return null;
            SeatThePlayer(yard);
            yield return null;

            _held.Set(0f, 0f, true);
            _held.SetLift(1f);
            for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
            _held.SetLift(0f);

            Assert.That(yard.Forks.Load, Is.Null);
            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(_refused.Count, Is.EqualTo(1));
            Assert.That(_refused[0].Reason, Is.EqualTo(ForkRefusal.NotUnder));
            Assert.That(yard.Dock.UnitsOf(yard.Groceries.Id), Is.EqualTo(GroceriesUnits));
        }

        // =================================================================================================
        //  AN NPC
        // =================================================================================================

        [UnityTest]
        public IEnumerator AnNpcJob_DoesTheSameLiftCarryAndSetDown()
        {
            Yard yard = BuildYard();
            yard.MachineGo.SetActive(false);
            ForkJobRunner job = yard.MachineGo.AddComponent<ForkJobRunner>();
            job.Configure(new[]
            {
                new ForkJobStep(ForkJobStepKind.Lower, null, 0f),
                new ForkJobStep(ForkJobStepKind.Insert, new[] { Vector2.zero, new Vector2(0f, 12f) }, 0.75f),
                new ForkJobStep(ForkJobStepKind.Raise, null, 0.2f),
                new ForkJobStep(ForkJobStepKind.Reverse, null, 1.5f),
                new ForkJobStep(ForkJobStepKind.Drive, new[] { new Vector2(0f, 4f), new Vector2(3f, 12f), StoreAt }, 0f),
                new ForkJobStep(ForkJobStepKind.Lower, null, 0f),
                new ForkJobStep(ForkJobStepKind.Reverse, null, 1.5f),
            });
            yard.MachineGo.SetActive(true);
            yield return null;

            Assert.IsTrue(job.Begin(), "the job could not take the seat.");
            Assert.IsTrue(DriveSeats.IsOccupied(yard.Door), "the job drives from the seat, like anyone else.");

            int steps = 0;
            while (job.Running)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps),
                    $"the job is still on step {job.StepIndex} after {MaxSteps} physics steps.");
                yield return new WaitForFixedUpdate();
            }

            Assert.That(job.Failed, Is.False, $"the job stopped on a refusal: {job.FailedReason} at step {job.StepIndex}.");
            Assert.That(job.Done, Is.True);
            Assert.That(DriveSeats.IsOccupied(yard.Door), Is.False, "the job handed the seat back.");
            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            AssertCountsAtEachEnd(yard, "npc");
        }

        // =================================================================================================
        //  THE PICTURE
        // =================================================================================================

        [UnityTest]
        public IEnumerator ThePalletsPicture_FollowsItsGoods_ThroughALiftCarryAndSetDown()
        {
            Yard yard = BuildYard(propaneOnly: true);
            PalletPicture picture = yard.Pallet.GetComponent<PalletPicture>();
            Assert.That(picture, Is.Not.Null, "a pallet carries its picture");
            PalletDef kind = yard.Pallet.Def;
            PalletLoadLookDef look = PalletLook.LookFor(kind, yard.Pallet);
            Assert.That(look, Is.Not.Null);
            Assert.That(look.Id, Is.EqualTo("palletload.propane"), "a pallet of propane wears the propane cage");

            yard.MachineGo.SetActive(false);
            ForkJobRunner job = yard.MachineGo.AddComponent<ForkJobRunner>();
            job.Configure(new[]
            {
                new ForkJobStep(ForkJobStepKind.Lower, null, 0f),
                new ForkJobStep(ForkJobStepKind.Insert, new[] { Vector2.zero, new Vector2(0f, 12f) }, 0.75f),
                new ForkJobStep(ForkJobStepKind.Raise, null, 0.2f),
                new ForkJobStep(ForkJobStepKind.Reverse, null, 1.5f),
                new ForkJobStep(ForkJobStepKind.Drive, new[] { new Vector2(0f, 4f), new Vector2(3f, 12f), StoreAt }, 0f),
                new ForkJobStep(ForkJobStepKind.Lower, null, 0f),
                new ForkJobStep(ForkJobStepKind.Reverse, null, 1.5f),
            });
            yard.MachineGo.SetActive(true);
            yield return null;

            Sprite[] full = look.FullFrames;
            Assert.That(System.Array.IndexOf(full, picture.Shown), Is.GreaterThanOrEqualTo(0),
                "on the ground it shows the full propane cage");
            AssertPictureMatchesPallet(yard.Pallet, picture, "on the ground");

            Assert.IsTrue(job.Begin(), "the job could not take the seat.");
            int steps = 0, raisedFrames = 0;
            var facingsSeen = new HashSet<Sprite>();
            while (job.Running)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the job is still on step {job.StepIndex}.");
                yield return new WaitForFixedUpdate();
                if (yard.Pallet.Support != LoadSupportKind.Forks || yard.Pallet.LiftMeters <= 0.01f) continue;
                raisedFrames++;
                facingsSeen.Add(picture.Shown);
                Assert.That(System.Array.IndexOf(full, picture.Shown), Is.GreaterThanOrEqualTo(0),
                    "on the forks it still shows the propane cage");
                AssertPictureMatchesPallet(yard.Pallet, picture, "on the forks");
            }
            Assert.That(job.Failed, Is.False, $"the job stopped on a refusal: {job.FailedReason}.");
            Assert.That(raisedFrames, Is.GreaterThan(0), "the pallet was never seen raised on the forks.");
            Assert.That(facingsSeen.Count, Is.GreaterThan(1), "the turn on the way never turned the picture.");

            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(yard.Pallet.LiftMeters, Is.EqualTo(0f));
            Assert.That(System.Array.IndexOf(full, picture.Shown), Is.GreaterThanOrEqualTo(0),
                "set down, it still shows the propane cage");
            AssertPictureMatchesPallet(yard.Pallet, picture, "set down");
        }

        static void AssertPictureMatchesPallet(Pallet pallet, PalletPicture picture, string when)
        {
            Assert.That(picture.Shown, Is.SameAs(PalletLook.PictureFor(pallet.Def, pallet, pallet.HeadingDegrees)),
                when + ": the picture is the one its goods and facing call for");
            Transform child = picture.Renderer.transform;
            float tolerance = 1f / picture.Shown.pixelsPerUnit;
            Assert.That(child.position.x, Is.EqualTo(pallet.Position.x).Within(tolerance), when + ": x");
            Assert.That(child.position.y,
                Is.EqualTo(pallet.Position.y + pallet.LiftMeters * IsoGround.HeightScale).Within(tolerance),
                when + ": raised by its lift");
            Assert.That(Quaternion.Angle(child.rotation, Quaternion.identity), Is.LessThan(0.01f), when + ": upright");
            Assert.That(picture.Renderer.sortingOrder, Is.EqualTo(PalletLook.OrderAt(pallet.Position.y)),
                when + ": sorted by the ground under it");
        }

        IEnumerator UntilStopped(Yard yard)
        {
            int steps = 0;
            while (Mathf.Abs(yard.Controller.SpeedMetersPerSecond) > 0.05f)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "she never stopped.");
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
#endif
