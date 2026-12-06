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
    /// ⭐ <b>A pallet of goods moved from the dock to the store by a SHIPPED fork machine</b>, under a
    /// running physics pump, on a test fixture (no region scene). Where <see cref="ForkPalletMovePlayTests"/>
    /// proves the fork rules on a stand-in body, this drives the real defs (the compact tractor; the
    /// forklift with her rear steer) parked the way a builder parks a machine, so her controller, forks and
    /// door are the ones <see cref="ParkedVehicle"/> grows at play, and her fork heel is the anchor her art
    /// publishes. The pallet kind and the goods are the shipped data.
    ///
    /// <para><b>The bar is distance and counts, not frames.</b> Every loop runs to its condition and fails
    /// loudly at a step cap.</para>
    /// </summary>
    public class ForkMachinePlayTests
    {
        public static readonly string[] Machines =
        {
            "Assets/_Project/Data/Vehicles/CompactTractor.asset",
            "Assets/_Project/Data/Vehicles/Forklift.asset",   // rear steer: the tail swings, the forks hold their line
        };

        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string GroceriesPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Groceries.asset";
        const string PropanePath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Propane.asset";

        static readonly Vector2 StoreAt = new Vector2(15f, 22f);
        const float DockAhead = 4f;             // how far ahead of her heel the pallet waits, metres
        const string DockSpotId = "spot.fixture_dock";
        const string StoreSpotId = "spot.fixture_store";
        const float GroceriesUnits = 120f, PropaneUnits = 40f;
        const float CarryMetres = 20f, CarriedLift = 0.2f, MinTurnDegrees = 20f, ArriveMetres = 1.2f;
        const float CreepThrottle = 0.15f, StoppedSpeed = 0.05f;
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

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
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

        [UnityTest]
        public IEnumerator TheShippedMachine_TakesThePallet_CarriesItTwentyMetresWithATurn_AndSetsItDown(
            [ValueSource(nameof(Machines))] string defPath)
        {
            var def = Load<VehicleDef>(defPath);
            Assert.That(def.Forks, Is.Not.Null, $"{def.Id} names no forks");
            var kind = Load<PalletDef>(PalletPath);
            var groceries = Load<IslandGoodDef>(GroceriesPath);
            var propane = Load<IslandGoodDef>(PropanePath);

            // ---- her, parked as a builder parks a machine ---------------------------------------------
            var machineGo = new GameObject(def.name + " parked", typeof(Rigidbody2D));
            _spawned.Add(machineGo);
            machineGo.GetComponent<Rigidbody2D>().gravityScale = 0f;
            var parked = machineGo.AddComponent<ParkedVehicle>();
            parked.Configure(def, drivable: true);
            yield return null;

            var controller = machineGo.GetComponent<VehicleController>();
            var forks = machineGo.GetComponent<ForkCarrier>();
            var door = machineGo.GetComponent<VehicleDoor>();
            Assert.IsNotNull(controller, $"the parked {def.Id} has no controller.");
            Assert.IsNotNull(forks, $"the parked {def.Id} grew no forks at play.");
            Assert.IsNotNull(door, $"the parked {def.Id} grew no door at play.");
            Assert.That(forks.HasForks, Is.True);

            Vector2 dockAt = def.ForkMountLocal + new Vector2(0f, DockAhead + kind.DepthMeters * 0.5f);
            PalletSpot dock = Spot(DockSpotId, dockAt, new Vector2(2f, 2f));
            PalletSpot store = Spot(StoreSpotId, StoreAt, new Vector2(5f, 5f));
            var palletGo = new GameObject("Pallet_dock_1");
            _spawned.Add(palletGo);
            palletGo.transform.position = dockAt;
            palletGo.SetActive(false);
            var pallet = palletGo.AddComponent<Pallet>();
            pallet.Configure(kind, "pallet.fixture_dock_1");
            palletGo.SetActive(true);
            Assert.That(pallet.TryLoad(groceries, GroceriesUnits), Is.True);
            Assert.That(pallet.TryLoad(propane, PropaneUnits), Is.True);

            // ---- the player in her seat ---------------------------------------------------------------
            var playerGo = new GameObject("Fisher", typeof(SpriteRenderer), typeof(Rigidbody2D));
            _spawned.Add(playerGo);
            playerGo.transform.position = door.DoorWorldPosition;
            var walk = playerGo.AddComponent<PlayerWalkController>();
            var switcherGo = new GameObject("Switcher");
            _spawned.Add(switcherGo);
            var switcher = switcherGo.AddComponent<ControlSwitcher>();
            switcher.Configure(walk, null, null, null, 0f, null);
            _held = new HeldDriveInput();
            switcher.ConfigureDriveInput(_held);
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            Assert.IsTrue(switcher.TryEnterDriving(door), $"the player could not take the {def.Id}'s seat.");
            yield return null;
            Assert.That(dock.UnitsOf(groceries.Id), Is.EqualTo(GroceriesUnits), "the goods start at the dock");

            // ---- in under it, forks low ---------------------------------------------------------------
            _held.Set(CreepThrottle, 0f, false);
            int steps = 0;
            while (!(forks.TryGetEngaged(out ILiftable under, out _) && ReferenceEquals(under, pallet)))
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the {def.Id} never got her forks into the pallet's pockets.");
                yield return new WaitForFixedUpdate();
            }
            _held.Set(0f, 0f, true);
            yield return UntilStopped(controller);

            // ---- lift ---------------------------------------------------------------------------------
            _held.SetLift(1f);
            steps = 0;
            while (forks.Load == null || forks.LiftMeters < CarriedLift)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the {def.Id}'s forks never took the pallet up.");
                yield return new WaitForFixedUpdate();
            }
            _held.SetLift(0f);
            Assert.That(pallet.Support, Is.EqualTo(LoadSupportKind.Forks));
            Assert.That(controller.ImplementNarrowed, Is.True, "a loaded machine drives like one");
            Assert.That(dock.UnitsOf(groceries.Id), Is.EqualTo(0f), "on the forks it is in transit, at neither end");

            // ---- carry to the store, turning on the way -----------------------------------------------
            float odoFrom = controller.OdometerMeters;
            float headingFrom = machineGo.transform.eulerAngles.z;
            var tuning = RouteDriver.TuningFor(controller.Vehicle);
            steps = 0;
            while (Vector2.Distance(pallet.Position, StoreAt) > ArriveMetres)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the {def.Id} never reached the store with the pallet.");
                Vector2 pos = machineGo.transform.position;
                DriveDemand d = RouteFollowMath.Toward(BoatKinematics.BearingDegrees(machineGo.transform.up),
                                                       pos, StoreAt, false, tuning);
                _held.Set(d.Throttle, d.Steer, false);
                yield return new WaitForFixedUpdate();
                Assert.That(forks.Load, Is.SameAs(pallet), "the pallet fell off the forks on the way.");
            }
            _held.Set(0f, 0f, true);
            yield return UntilStopped(controller);

            // ---- the real pallet picture is drawn in her picture while carried ------------------------
            yield return null;
            yield return null;   // two whole frames: her sort and the load's view have both settled
            var picture = pallet.GetComponent<PalletPicture>();
            Assert.That(picture, Is.Not.Null, "the pallet has no picture");
            Assert.That(CarriedLoads.TryFor(pallet, out ICarriedLoadView view), Is.True, "no carrier publishes the load");
            Assert.That(view.DrawsLoad, Is.True, $"the {def.Id} has no picture to draw the load in");
            Assert.That(picture.CarriedBy, Is.SameAs(view));
            AssertPictureAt(picture, view.LoadDrawnWorldPosition, "while carried, at her drawn place");
            Assert.That(picture.Renderer.sortingOrder, Is.EqualTo(view.LoadSortingOrder), "while carried, one rung over her");
            Assert.That(picture.Renderer.sharedMaterial.shader.name, Is.EqualTo(OccludedSpriteShader),
                "while carried, masked by her nearer parts");

            Debug.Log($"[fork-machine] {def.Id}: carried {controller.OdometerMeters - odoFrom:0.##} m, turned " +
                      $"{Mathf.DeltaAngle(headingFrom, machineGo.transform.eulerAngles.z):0.#} deg.");
            Assert.That(controller.OdometerMeters - odoFrom, Is.GreaterThanOrEqualTo(CarryMetres),
                "the carry was shorter than twenty metres.");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(headingFrom, machineGo.transform.eulerAngles.z)),
                Is.GreaterThan(MinTurnDegrees), "the carry had no turn in it.");

            // ---- set it down --------------------------------------------------------------------------
            _held.SetLift(-1f);
            steps = 0;
            while (forks.Load != null || forks.LiftMeters > forks.Implement.MinLiftMeters + 1e-4f)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the {def.Id}'s forks never set the pallet down.");
                yield return new WaitForFixedUpdate();
            }
            _held.SetLift(0f);

            Assert.That(_held.Reads, Is.GreaterThan(0), "the switcher never asked the input source.");
            Assert.That(_refused, Is.Empty, "a clean run should not be refused anything.");
            Assert.That(pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(dock.UnitsOf(groceries.Id), Is.EqualTo(0f));
            Assert.That(dock.UnitsOf(propane.Id), Is.EqualTo(0f));
            Assert.That(store.UnitsOf(groceries.Id), Is.EqualTo(GroceriesUnits), "goods conservation: groceries");
            Assert.That(store.UnitsOf(propane.Id), Is.EqualTo(PropaneUnits), "goods conservation: propane");
            Assert.That(_delivered.Count, Is.EqualTo(1));
            Assert.That(_delivered[0].SpotId, Is.EqualTo(StoreSpotId));
            Assert.That(_delivered[0].VehicleId, Is.EqualTo(def.Id));
            Assert.That(switcher.Mode, Is.EqualTo(ControlMode.Driving));

            // ---- set down, the picture is back on the ground: its own sort, the plain material --------
            yield return null;
            Assert.That(picture.CarriedBy, Is.Null, "set down, it is no longer drawn in her picture");
            Assert.That(picture.Renderer.sortingOrder, Is.EqualTo(PalletLook.OrderAt(pallet.Position.y)),
                "set down, it sorts by the ground under it");
            Assert.That(picture.Renderer.sharedMaterial == null
                        || picture.Renderer.sharedMaterial.shader.name != OccludedSpriteShader, Is.True,
                "set down, the plain material is back");
            AssertPictureAt(picture, pallet.Position, "set down, at its ground point");
        }

        const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        // The picture snaps to its own pixel grid: under a pixel from where it was asked to stand.
        const float SnapPixels = 0.75f;

        static void AssertPictureAt(PalletPicture picture, Vector2 at, string what)
        {
            Sprite s = picture.Renderer.sprite;
            float tolerance = s != null && s.pixelsPerUnit > 0f ? SnapPixels / s.pixelsPerUnit : 1e-4f;
            Assert.That(Vector2.Distance(picture.Renderer.transform.position, at), Is.LessThan(tolerance), what);
        }

        IEnumerator UntilStopped(VehicleController controller)
        {
            int steps = 0;
            while (Mathf.Abs(controller.SpeedMetersPerSecond) > StoppedSpeed)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), "she never stopped.");
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
#endif
