#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// ⭐ <b>A pallet moved on forks is where it was set down after a real save and a real reload</b> (save v31),
    /// through the live lifecycle: a machine's forks lift a loaded pallet off the dock, carry it to the store
    /// and set it down under a running physics pump; a real <see cref="SaveService"/> writes the file on the
    /// snapshot edge; the whole yard is thrown away; a second service reads the file from disk; the yard is
    /// built again with the pallet bare at its authored dock spot; and the load signal puts it back at the
    /// store with its bearing and its goods. A test fixture (the stand-in fork machine of
    /// <c>ForkPalletMovePlayTests</c>, the shipped pallet kind and goods), not a region scene.
    ///
    /// <para>The save file lives in this run's own folder under the runner's redirect
    /// (<see cref="TestRunSave"/>); the test fails closed before any write if that redirect is missing.</para>
    /// </summary>
    public class PalletsSavedPlayTests
    {
        const string ForksPath = "Assets/_Project/Data/Vehicles/Implements/TractorForks.asset";
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string GroceriesPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Groceries.asset";
        const string PropanePath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Propane.asset";
        const string PalletKey = "pallet.fixture_saved_1";

        // ---- the stand-in's committed art (atvIsoRig.atvPack.gameplay.json -> bodies.quad), as the move test --
        static readonly Vector3 QuadSeat = new Vector3(0f, -0.30f, 0.90f);
        static readonly Vector2 StreetSide = new Vector2(-1.19f, -0.30f);
        static readonly Vector2 CurbSide = new Vector2(1.19f, -0.30f);
        static readonly Vector2 ForkHeel = new Vector2(0f, 1.0f);

        static readonly Vector2 DockAt = new Vector2(0f, 6f);
        static readonly Vector2 StoreAt = new Vector2(15f, 22f);
        const float GroceriesUnits = 120f, PropaneUnits = 40f;
        const float SpotTolerance = 1e-4f;   // a float through the JSON file and back
        const int MaxSteps = 6000;           // 120 s of physics: fails loudly, never hangs

        private readonly List<Object> _assets = new();
        private readonly List<Object> _world = new();
        private ISaveService _previousSave;
        private string _path;

        sealed class StillWater : IEnvironmentService
        {
            public int WorldSeed => 12345;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        sealed class DryGround : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => 6f;
        }

        sealed class Yard
        {
            public GameObject MachineGo;
            public VehicleDoor Door;
            public Pallet Pallet;
            public IslandGoodDef Groceries, Propane;
        }

        [SetUp]
        public void SetUp()
        {
            _previousSave = GameServices.Save;
            GameServices.Reset();
            Interactables.Clear();
            InteractionGate.Reset();
            DriveSeats.Reset();
            IslandGoodsCatalog.Reset();
            GameServices.Environment = new StillWater();
            GameServices.TidalTerrain = new DryGround();

            // Fail closed: the run's redirect must be in place, and this case's file goes beside it.
            string runPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(runPath, Is.Not.Null.And.Not.Empty, "the runner's save redirect is armed");
            string runDir = Path.GetDirectoryName(Path.GetFullPath(runPath));
            Assert.That(Path.GetDirectoryName(runDir), Is.EqualTo(TestRunSave.RunsRoot));
            _path = Path.Combine(runDir, "pallets-saved-" + Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            ThrowTheWorldAway();
            for (int i = _assets.Count - 1; i >= 0; i--) if (_assets[i] != null) Object.DestroyImmediate(_assets[i]);
            _assets.Clear();
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveVehicleChanged>();
            EventBus.Clear<DriveSeatRequested>();
            DriveSeats.Reset();
            InteractionGate.Reset();
            IslandGoodsCatalog.Reset();
            GameServices.Reset();
            GameServices.Save = _previousSave;
            if (!string.IsNullOrEmpty(_path))
                foreach (string f in new[] { _path, _path + ".tmp", _path + ".bak" })
                    if (File.Exists(f)) File.Delete(f);
        }

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
        }

        /// <summary>A real save service on this case's file; its host is never enabled, so it never claims
        /// the bootstrap's place, and it reads the file now (the load on launch).</summary>
        private SaveService OpenService()
        {
            var host = new GameObject("SaveService(" + nameof(PalletsSavedPlayTests) + ")");
            host.SetActive(false);
            _world.Add(host);
            var service = host.AddComponent<SaveService>();
            service.Open(_path);
            Assert.That(service.SavePath, Is.EqualTo(_path), "writes go to this case's file only");
            GameServices.Save = service;
            return service;
        }

        /// <summary>The yard as its scene puts it: the machine, and the pallet at its authored dock spot.
        /// <paramref name="loaded"/> loads the goods onto it (the first session); a reload builds it bare.</summary>
        private Yard Build(bool loaded)
        {
            var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up } };
            mesh.triangles = new[] { 0, 1, 2 };
            _assets.Add(mesh);

            var meshDef = ScriptableObject.CreateInstance<VehicleMeshDef>();
            _assets.Add(meshDef);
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
            _assets.Add(def);
            def.Id = "vehicle.utility_quad";
            def.KindToken = "road_vehicle";
            def.Mesh = meshDef;
            def.MassKg = 300f;
            def.MaxSpeedMetersPerSecond = 9f;
            def.AccelerationMetersPerSecondSquared = 4f;
            def.BrakingMetersPerSecondSquared = 6.5f;
            def.CoastDecelerationMetersPerSecondSquared = 3f;
            def.CameraWorldHeightMeters = 12f;
            def.Forks = Load<ForkImplementDef>(ForksPath);
            def.ForkMountLocal = ForkHeel;

            var machineGo = new GameObject("StandInForkMachine", typeof(Rigidbody2D));
            _world.Add(machineGo);
            machineGo.GetComponent<Rigidbody2D>().gravityScale = 0f;
            machineGo.AddComponent<VehicleController>().SetVehicle(def);
            machineGo.AddComponent<ForkCarrier>();
            var yard = new Yard
            {
                MachineGo = machineGo,
                Door = machineGo.AddComponent<VehicleDoor>(),
                Groceries = Load<IslandGoodDef>(GroceriesPath),
                Propane = Load<IslandGoodDef>(PropanePath),
            };

            var palletGo = new GameObject("Pallet_dock_1");
            _world.Add(palletGo);
            palletGo.transform.position = DockAt;
            palletGo.SetActive(false);
            yard.Pallet = palletGo.AddComponent<Pallet>();
            yard.Pallet.Configure(Load<PalletDef>(PalletPath), PalletKey);
            palletGo.SetActive(true);
            if (loaded)
            {
                Assert.That(yard.Pallet.TryLoad(yard.Groceries, GroceriesUnits), Is.True);
                Assert.That(yard.Pallet.TryLoad(yard.Propane, PropaneUnits), Is.True);
            }
            return yard;
        }

        private void ThrowTheWorldAway()
        {
            // Immediate, so every OnDisable (the bus subscriptions, the load registry) has run before the rebuild.
            for (int i = _world.Count - 1; i >= 0; i--) if (_world[i] != null) Object.DestroyImmediate(_world[i]);
            _world.Clear();
            Interactables.Clear();
            DriveSeats.Reset();
        }

        [UnityTest]
        public IEnumerator A_pallet_moved_on_forks_is_where_it_was_set_down_after_a_save_and_a_reload()
        {
            SaveService first = OpenService();
            Yard yard = Build(loaded: true);

            // The same authored job the move test drives: under, up, back, along with a turn, down, back.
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
            int steps = 0;
            while (job.Running)
            {
                Assert.That(steps++, Is.LessThan(MaxSteps), $"the job is still on step {job.StepIndex}.");
                yield return new WaitForFixedUpdate();
            }
            Assert.That(job.Failed, Is.False, $"the job stopped on a refusal: {job.FailedReason} at step {job.StepIndex}.");
            Assert.That(yard.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(Vector2.Distance(yard.Pallet.Position, DockAt), Is.GreaterThan(10f), "the pallet left the dock");

            Vector2 setDownAt = yard.Pallet.Position;
            float setDownBearing = yard.Pallet.HeadingDegrees;
            float grossKg = yard.Pallet.GrossMassKg;

            first.Save();   // the real write: the snapshot edge asks the pallet for its row

            Assert.IsTrue(File.Exists(_path), "the save was written to this case's file");
            SaveData onDisk = SaveStore.Read(_path);
            Assert.IsNotNull(onDisk);
            Assert.AreEqual(SaveMigration.CurrentVersion, onDisk.SchemaVersion);
            Assert.AreEqual(1, onDisk.Pallets.Count, "one row for the one pallet moved");
            Assert.AreEqual(PalletKey, onDisk.Pallets[0].PalletId);
            Assert.AreEqual(2, onDisk.Pallets[0].Goods.Count);

            // ---- the reload: everything gone, a new service reads the file, the yard is built again --------
            ThrowTheWorldAway();
            yield return null;

            SaveService second = OpenService();
            Assert.IsTrue(second.LoadedExistingSave, "the second service read the file from disk");
            Yard back = Build(loaded: false);
            EventBus.Publish(new GameLoaded());
            yield return null;
            yield return null;

            // Found: the scene's own pallet, at the store where it was set down, on the ground, with its goods.
            Assert.That(back.Pallet.Position.x, Is.EqualTo(setDownAt.x).Within(SpotTolerance), "x");
            Assert.That(back.Pallet.Position.y, Is.EqualTo(setDownAt.y).Within(SpotTolerance), "y");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(back.Pallet.HeadingDegrees, setDownBearing)), Is.LessThan(1e-3f), "bearing");
            Assert.That(back.Pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(back.Pallet.LiftMeters, Is.EqualTo(0f));
            Assert.That(GoodsLoadMath.UnitsOf(back.Pallet, back.Groceries.Id), Is.EqualTo(GroceriesUnits));
            Assert.That(GoodsLoadMath.UnitsOf(back.Pallet, back.Propane.Id), Is.EqualTo(PropaneUnits));
            Assert.That(back.Pallet.GrossMassKg, Is.EqualTo(grossKg).Within(1e-3f));
            Assert.That(Liftables.All, Has.Member(back.Pallet), "the forks can find it again");

            // And a second save of the restored yard writes the same row (nothing lost, nothing doubled).
            second.Save();
            SaveData again = SaveStore.Read(_path);
            Assert.AreEqual(1, again.Pallets.Count);
            Assert.AreEqual(onDisk.Pallets[0].X, again.Pallets[0].X);
            Assert.AreEqual(onDisk.Pallets[0].Y, again.Pallets[0].Y);
            Assert.AreEqual(onDisk.Pallets[0].Bearing, again.Pallets[0].Bearing);
        }
    }
}
#endif
