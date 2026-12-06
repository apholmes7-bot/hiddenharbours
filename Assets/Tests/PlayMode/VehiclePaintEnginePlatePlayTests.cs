#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Engine proof for vehicle paint and flat tones</b>: five parked Duallys and three vans, each wearing the
    /// default scheme picked from (world seed, placement), photographed through the game's renderer at one screen
    /// pixel per art pixel, by day and at night under one lamp. Native and 4x plates go to the folder named by
    /// <c>HH_VEHICLE_ENGINE_DIR</c>.
    ///
    /// <para>GPU only, and skipped (not verified) without that folder or without a graphics device, so CI pays
    /// nothing. The stage is a fixture scene built here at runtime (a flat ground, a camera, a lamp), never a
    /// region scene: the real day/night controller and lamp system are self-installed and drive it off a fixed
    /// clock.</para>
    /// </summary>
    public class VehiclePaintEnginePlatePlayTests
    {
        const string EnvDir = "HH_VEHICLE_ENGINE_DIR";
        const string FixtureScene = "VehiclePaintPlateFixture";
        const int Ppu = 32, PlateW = 960, PlateH = 540, Zoom = 4;
        const int WorldSeed = 12345;
        // Three-quarter facings, so body sides, glass and wheels all show; the morning hour throws a sun
        // shadow long enough to see.
        const float DuallyHeading = 45f, VanHeading = -135f, DayHour = 9f, NightHour = 23f;
        static readonly Vector2 LampAt = new Vector2(2.2f, -0.6f);
        static readonly Color GroundColor = new Color(0.40f, 0.42f, 0.36f, 1f);

        readonly List<Object> _spawned = new List<Object>();
        Scene _fixture, _previous;
        IGameClock _savedClock;
        IEnvironmentService _savedEnv;
        RenderTexture _rt;

        sealed class FixedClock : IGameClock
        {
            public float Hour;
            public double TotalSeconds => Hour * 3600.0;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => Hour;
            public float DayFraction => Mathf.Repeat(Hour, 24f) / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        sealed class SeedEnvironment : IEnvironmentService
        {
            public int WorldSeed => VehiclePaintEnginePlatePlayTests.WorldSeed;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Vector2.zero, Vector2.zero, 0f, SeaState.Glass, 1f);
            public float TideHeightAt(double totalSeconds) => -5f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            GameServices.Clock = _savedClock;
            GameServices.Environment = _savedEnv;
            if (_fixture.IsValid() && _fixture.isLoaded)
            {
                if (_previous.IsValid() && _previous.isLoaded) SceneManager.SetActiveScene(_previous);
                yield return SceneManager.UnloadSceneAsync(_fixture);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DuallysAndVans_WearSeededSchemes_ByDayAndUnderALampAtNight()
        {
            string dir = System.Environment.GetEnvironmentVariable(EnvDir);
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore($"SKIPPED, NOT VERIFIED: set {EnvDir} to an output folder to take the vehicle engine plates.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);

            _savedClock = GameServices.Clock;
            _savedEnv = GameServices.Environment;
            var clock = new FixedClock { Hour = 12f };
            GameServices.Clock = clock;
            GameServices.Environment = new SeedEnvironment();

            _previous = SceneManager.GetActiveScene();
            _fixture = SceneManager.CreateScene(FixtureScene);
            SceneManager.SetActiveScene(_fixture);

            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Dually3500.asset");
            var van = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/HightopVan.asset");
            Assert.That(dually, Is.Not.Null);
            Assert.That(van, Is.Not.Null);

            // ---- the stage: ground, camera at the game's pixel scale, one lamp between the rows --------------
            Ground();
            Camera cam = PlateCamera(new Vector3(0f, 0f, -10f));
            // A street lamp exactly as the region builders light one (preset, head height, lens lift).
            var lamp = Spawn(new GameObject("PlateLamp"));
            lamp.transform.position = new Vector3(LampAt.x, LampAt.y, 0f);
            HiddenHarbours.App.Editor.LampPosts.Light(lamp, HiddenHarbours.App.Editor.LampPosts.UtilityFamily,
                                                      HiddenHarbours.App.Editor.LampPosts.StreetLamp);

            var parked = new List<ParkedVehicle>();
            for (int i = 0; i < 5; i++) parked.Add(Park(dually, new Vector2(-9f + i * 4.5f, 3.2f), DuallyHeading));
            for (int i = 0; i < 3; i++) parked.Add(Park(van, new Vector2(-6f + i * 6f, -4.4f), VanHeading));
            for (int i = 0; i < 4; i++) yield return null;

            // The row rule (owner 2026-12-05): each row wears what the pure rule gives for its placements, and no
            // two neighbours of one model share a scheme.
            var expectedPaint = new Dictionary<ParkedVehicle, VehiclePaintSchemeDef>();
            foreach (var model in parked.GroupBy(p => p.Vehicle))
            {
                var members = model.ToList();
                int[] row = VehiclePaintPick.IndicesInRow(WorldSeed, members.Select(p =>
                    new VehiclePaintPick.RowPlacement(VehiclePaintPick.PlacementKey(p.Vehicle.Id, p.transform.position),
                                                      p.transform.position)).ToList(),
                    model.Key.PaintSchemes.Length, ParkedVehicle.NeighbourRadiusMeters);
                for (int i = 0; i < members.Count; i++) expectedPaint[members[i]] = model.Key.PaintSchemes[row[i]];
                for (int i = 1; i < members.Count; i++)
                    Assert.That(members[i].Paint, Is.Not.SameAs(members[i - 1].Paint),
                        $"{members[i - 1].name} and {members[i].name}: two neighbours in one colour");
            }
            foreach (var p in parked)
            {
                Assert.That(p.IsSkinned, Is.True, p.name + ": not skinned");
                Assert.That(p.AwaitingWorldSeed, Is.False, p.name + ": the world seed was up before she was placed");
                Assert.That(p.Paint, Is.Not.Null.And.SameAs(expectedPaint[p]), p.name + ": wears her pick in the row");
                var body = p.GetComponentInChildren<IsoFacetHullRenderer>(true);
                Assert.That(body, Is.Not.Null);
                Assert.That(body.IsConfigured, Is.True);
                Assert.That(body.HullId, Is.GreaterThan(0), p.name + ": no compositing slot");
            }
            int duallyColours = parked.Take(5).Select(p => p.Paint).Distinct().Count();
            int vanColours = parked.Skip(5).Select(p => p.Paint).Distinct().Count();
            Assert.That(duallyColours, Is.GreaterThan(1), "five Duallys, one colour: the pick does not spread");
            Assert.That(vanColours, Is.GreaterThan(1), "three vans, one colour: the pick does not spread");
            Assert.That(GameServices.HullKeylineFlood, Is.False, "the outline is retired: the keyline gate must be off");

            File.WriteAllText(Path.Combine(dir, "schemes.txt"), string.Join("\n", parked.Select(p =>
                $"{p.name} at ({p.transform.position.x:0.0},{p.transform.position.y:0.0}): {p.Paint.Id}")) + "\n");

            // ---- day, then night under the lamp ---------------------------------------------------------------
            yield return Hour(clock, DayHour);
            Save(dir, "day", Capture(cam));
            yield return Hour(clock, NightHour);
            Save(dir, "night_lamp", Capture(cam));
        }

        /// <summary>
        /// The first car by day: the sedan in each of her four schemes (named, so every colour shows), and a
        /// second row of a Dually, a Harbour Blue sedan and a van at one heading for scale. Plates are
        /// <c>sedan_day_native.png</c> / <c>sedan_day_4x.png</c> in the same folder.
        /// </summary>
        [UnityTest]
        public IEnumerator SedansInTheirFourSchemes_BesideADuallyAndAVan_ByDay()
        {
            string dir = System.Environment.GetEnvironmentVariable(EnvDir);
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore($"SKIPPED, NOT VERIFIED: set {EnvDir} to an output folder to take the vehicle engine plates.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);

            _savedClock = GameServices.Clock;
            _savedEnv = GameServices.Environment;
            var clock = new FixedClock { Hour = 12f };
            GameServices.Clock = clock;
            GameServices.Environment = new SeedEnvironment();

            _previous = SceneManager.GetActiveScene();
            _fixture = SceneManager.CreateScene(FixtureScene);
            SceneManager.SetActiveScene(_fixture);

            var sedan = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Sedan4Door.asset");
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Dually3500.asset");
            var van = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/HightopVan.asset");
            Assert.That(sedan, Is.Not.Null);
            Assert.That(dually, Is.Not.Null);
            Assert.That(van, Is.Not.Null);
            Assert.That(sedan.PaintSchemes, Has.Length.EqualTo(4), "the sedan ships four schemes");

            Ground();
            Camera cam = PlateCamera(new Vector3(0f, 0f, -10f));

            var parked = new List<ParkedVehicle>();
            for (int i = 0; i < 4; i++)
                parked.Add(Park(sedan, new Vector2(-6f + i * 4f, 2.6f), DuallyHeading, sedan.PaintSchemes[i]));
            parked.Add(Park(dually, new Vector2(-6.5f, -3.4f), 90f));
            parked.Add(Park(sedan, new Vector2(0f, -3.4f), 90f, sedan.PaintSchemes[0]));
            parked.Add(Park(van, new Vector2(6f, -3.4f), 90f));
            for (int i = 0; i < 4; i++) yield return null;

            foreach (var p in parked)
            {
                Assert.That(p.IsSkinned, Is.True, p.name + ": not skinned");
                var body = p.GetComponentInChildren<IsoFacetHullRenderer>(true);
                Assert.That(body, Is.Not.Null);
                Assert.That(body.IsConfigured, Is.True);
            }
            for (int i = 0; i < 4; i++)
                Assert.That(parked[i].Paint, Is.SameAs(sedan.PaintSchemes[i]), parked[i].name + ": wears her named scheme");
            Assert.That(GameServices.HullKeylineFlood, Is.False, "the outline is retired: the keyline gate must be off");

            File.WriteAllText(Path.Combine(dir, "sedan_schemes.txt"), string.Join("\n", parked.Select(p =>
                $"{p.name} at ({p.transform.position.x:0.0},{p.transform.position.y:0.0}): {(p.Paint != null ? p.Paint.Id : "own ramps")}")) + "\n");

            yield return Hour(clock, DayHour);
            Save(dir, "day", Capture(cam), "sedan");
        }

        /// <summary>
        /// The family van by day: her four schemes in a row (named, so every colour shows), and a second row of
        /// a Dually, a Harbour Blue sedan and the van in her first scheme at one heading, for scale. Plates are
        /// <c>familyvan_day_native.png</c> / <c>familyvan_day_4x.png</c> and <c>familyvan_schemes.txt</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator FamilyVansInTheirFourSchemes_BesideASedanAndADually_ByDay()
        {
            yield return FourSchemesBesideTheSedanAndADually("Assets/_Project/Data/Vehicles/FamilyVan.asset", "familyvan");
        }

        /// <summary>
        /// The SUV by day, laid out as the family van's plate: her four schemes in a row, then a Dually, a
        /// sedan and the SUV in her first scheme for scale. Plates are <c>suv_day_native.png</c> /
        /// <c>suv_day_4x.png</c> and <c>suv_schemes.txt</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator SuvsInTheirFourSchemes_BesideASedanAndADually_ByDay()
        {
            yield return FourSchemesBesideTheSedanAndADually("Assets/_Project/Data/Vehicles/Suv4Door.asset", "suv");
        }

        /// <summary>
        /// The compact tractor by day, laid out as the SUV's plate: her four schemes in a row, then a Dually,
        /// a sedan and the tractor in her first scheme for scale. Plates are <c>tractor_day_native.png</c> /
        /// <c>tractor_day_4x.png</c> and <c>tractor_schemes.txt</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator CompactTractorsInTheirFourSchemes_BesideASedanAndADually_ByDay()
        {
            yield return FourSchemesBesideTheSedanAndADually("Assets/_Project/Data/Vehicles/CompactTractor.asset", "tractor");
        }

        /// <summary>
        /// The forklift by day, laid out as the tractor's plate but with the compact tractor in the Dually's place: her
        /// four schemes in a row, then the tractor, a sedan and the forklift in her first scheme for scale. Plates are
        /// <c>forklift_day_native.png</c> / <c>forklift_day_4x.png</c> and <c>forklift_schemes.txt</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator ForkliftsInTheirFourSchemes_BesideASedanAndTheTractor_ByDay()
        {
            yield return FourSchemesBesideTheSedanAndADually("Assets/_Project/Data/Vehicles/Forklift.asset", "forklift",
                                                             "Assets/_Project/Data/Vehicles/CompactTractor.asset");
        }

        IEnumerator FourSchemesBesideTheSedanAndADually(string defPath, string prefix,
                                                        string neighbourPath = "Assets/_Project/Data/Vehicles/Dually3500.asset")
        {
            string dir = System.Environment.GetEnvironmentVariable(EnvDir);
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore($"SKIPPED, NOT VERIFIED: set {EnvDir} to an output folder to take the vehicle engine plates.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);

            _savedClock = GameServices.Clock;
            _savedEnv = GameServices.Environment;
            var clock = new FixedClock { Hour = 12f };
            GameServices.Clock = clock;
            GameServices.Environment = new SeedEnvironment();

            _previous = SceneManager.GetActiveScene();
            _fixture = SceneManager.CreateScene(FixtureScene);
            SceneManager.SetActiveScene(_fixture);

            var body = AssetDatabase.LoadAssetAtPath<VehicleDef>(defPath);
            var sedan = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Sedan4Door.asset");
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>(neighbourPath);
            Assert.That(body, Is.Not.Null, defPath);
            Assert.That(sedan, Is.Not.Null);
            Assert.That(dually, Is.Not.Null);
            Assert.That(body.PaintSchemes, Has.Length.EqualTo(4), $"{body.name} ships four schemes");

            Ground();
            Camera cam = PlateCamera(new Vector3(0f, 0f, -10f));

            var parked = new List<ParkedVehicle>();
            for (int i = 0; i < 4; i++)
                parked.Add(Park(body, new Vector2(-6.6f + i * 4.4f, 2.6f), DuallyHeading, body.PaintSchemes[i]));
            parked.Add(Park(dually, new Vector2(-6.5f, -3.4f), 90f));
            parked.Add(Park(sedan, new Vector2(-0.5f, -3.4f), 90f, sedan.PaintSchemes[0]));
            parked.Add(Park(body, new Vector2(5f, -3.4f), 90f, body.PaintSchemes[0]));
            for (int i = 0; i < 4; i++) yield return null;

            foreach (var p in parked)
            {
                Assert.That(p.IsSkinned, Is.True, p.name + ": not skinned");
                var hull = p.GetComponentInChildren<IsoFacetHullRenderer>(true);
                Assert.That(hull, Is.Not.Null);
                Assert.That(hull.IsConfigured, Is.True);
            }
            for (int i = 0; i < 4; i++)
                Assert.That(parked[i].Paint, Is.SameAs(body.PaintSchemes[i]), parked[i].name + ": wears her named scheme");
            Assert.That(GameServices.HullKeylineFlood, Is.False, "the outline is retired: the keyline gate must be off");

            File.WriteAllText(Path.Combine(dir, prefix + "_schemes.txt"), string.Join("\n", parked.Select(p =>
                $"{p.name} at ({p.transform.position.x:0.0},{p.transform.position.y:0.0}): {(p.Paint != null ? p.Paint.Id : "own ramps")}")) + "\n");

            yield return Hour(clock, DayHour);
            Save(dir, "day", Capture(cam), prefix);
        }

        // ---- fork machines at work: the shipped pallet on her forks, the player in her seat, at midday ----

        const float NoonHour = 12f, ForkPlateHeading = -45f, ForkPlateLift = 0.3f;
        const string FisherVisualPath = "Assets/_Project/Data/Characters/FisherIso.asset";
        const string OffDeckMountsPath = "Assets/_Project/Data/Characters/CharacterOffDeckMounts.asset";
        const string PalletPlatePath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        static readonly Color PalletStandInColor = new Color(0.62f, 0.50f, 0.34f, 1f);

        /// <summary>
        /// The compact tractor carrying the shipped pallet, the player drawn in her seat, at midday. The pallet
        /// kind ships no art, so its footprint is drawn here as a plain plan rectangle (a TEST stand-in, raised
        /// by the carried height on screen). Plates <c>forks_tractor_noon_native.png</c> / <c>_4x.png</c>.
        /// </summary>
        [UnityTest]
        public IEnumerator CompactTractorCarryingThePallet_WithThePlayerSeated_AtMidday()
        {
            yield return ForkMachineCarryingThePallet("Assets/_Project/Data/Vehicles/CompactTractor.asset", "forks_tractor", ForkPlateLift);
        }

        /// <summary>The tractor as above with her forks at the TOP of their travel: the tines and the load
        /// must have risen together. Plates <c>forks_tractor_max_noon_*.png</c>.</summary>
        [UnityTest]
        public IEnumerator CompactTractorCarryingThePallet_AtMaxLift_WithThePlayerSeated_AtMidday()
        {
            yield return ForkMachineCarryingThePallet("Assets/_Project/Data/Vehicles/CompactTractor.asset", "forks_tractor_max", MaxLift);
        }

        /// <summary>The forklift, laid out as the tractor's: the shipped pallet on her forks, the player in her
        /// seat, at midday. Plates <c>forks_forklift_noon_native.png</c> / <c>_4x.png</c>.</summary>
        [UnityTest]
        public IEnumerator ForkliftCarryingThePallet_WithThePlayerSeated_AtMidday()
        {
            yield return ForkMachineCarryingThePallet("Assets/_Project/Data/Vehicles/Forklift.asset", "forks_forklift", ForkPlateLift);
        }

        /// <summary>The forklift with her forks at the top of their travel (inner mast at half, the rig's
        /// telescoping ratio). Plates <c>forks_forklift_max_noon_*.png</c>.</summary>
        [UnityTest]
        public IEnumerator ForkliftCarryingThePallet_AtMaxLift_WithThePlayerSeated_AtMidday()
        {
            yield return ForkMachineCarryingThePallet("Assets/_Project/Data/Vehicles/Forklift.asset", "forks_forklift_max", MaxLift);
        }

        // A lift request past any mast: the forks clamp it to the top of their own travel.
        const float MaxLift = float.MaxValue;

        IEnumerator ForkMachineCarryingThePallet(string defPath, string prefix, float liftWanted)
        {
            string dir = System.Environment.GetEnvironmentVariable(EnvDir);
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore($"SKIPPED, NOT VERIFIED: set {EnvDir} to an output folder to take the vehicle engine plates.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);

            _savedClock = GameServices.Clock;
            _savedEnv = GameServices.Environment;
            var clock = new FixedClock { Hour = NoonHour };
            GameServices.Clock = clock;
            GameServices.Environment = new SeedEnvironment();

            _previous = SceneManager.GetActiveScene();
            _fixture = SceneManager.CreateScene(FixtureScene);
            SceneManager.SetActiveScene(_fixture);

            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(defPath);
            var kind = AssetDatabase.LoadAssetAtPath<PalletDef>(PalletPlatePath);
            var fisher = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(FisherVisualPath);
            var mounts = AssetDatabase.LoadAssetAtPath<CharacterOffDeckMountsDef>(OffDeckMountsPath);
            Assert.That(def, Is.Not.Null, defPath);
            Assert.That(def.Forks, Is.Not.Null, $"{def.Id} names no forks");
            Assert.That(kind, Is.Not.Null, PalletPlatePath);
            Assert.That(fisher, Is.Not.Null, FisherVisualPath);
            Assert.That(mounts, Is.Not.Null, OffDeckMountsPath);

            Ground();
            Camera cam = PlateCamera(new Vector3(0f, 0f, -10f));

            // Her, drivable (so her forks and door grow), standing still.
            var go = Spawn(new GameObject($"{def.name}@forks", typeof(Rigidbody2D)));
            go.SetActive(false);
            go.transform.rotation = Quaternion.Euler(0f, 0f, ForkPlateHeading);
            go.GetComponent<Rigidbody2D>().gravityScale = 0f;
            var parked = go.AddComponent<ParkedVehicle>();
            parked.Configure(def, drivable: true);
            go.SetActive(true);
            yield return null;
            var forks = go.GetComponent<ForkCarrier>();
            var door = go.GetComponent<VehicleDoor>();
            Assert.That(forks, Is.Not.Null);
            Assert.That(door, Is.Not.Null);

            // The pallet in her pockets, then raised to the carry height through the forks' own rules.
            Vector2 under = ForkMath.ToWorld(go.transform.position, ForkPlateHeading,
                                             def.ForkMountLocal + new Vector2(0f, kind.DepthMeters * 0.5f));
            var palletGo = Spawn(new GameObject("Pallet_plate"));
            palletGo.SetActive(false);
            palletGo.transform.SetPositionAndRotation(under, Quaternion.Euler(0f, 0f, ForkPlateHeading));
            var pallet = palletGo.AddComponent<Pallet>();
            pallet.Configure(kind, "pallet.plate");
            palletGo.SetActive(true);
            float liftTo = Mathf.Min(liftWanted, def.Forks.MaxLiftMeters);
            forks.LiftDemand = 1f;
            for (int i = 0; i < 2000 && (forks.Load == null || forks.LiftMeters < liftTo - 1e-4f); i++) forks.Step(0.02f);
            forks.LiftDemand = 0f;
            Assert.That(forks.Load, Is.SameAs(pallet), "the pallet is on her forks");

            // The stand-in deck (a TEST rectangle; the pallet ships no art): drawn where her carrier says the
            // load sits in HER picture, through Core (CarriedLoads), at the order and occluder ids it gives,
            // with the occludable sprite shader a deck rider uses, and foreshortened by her rig camera.
            Assert.That(CarriedLoads.TryFor(pallet, out ICarriedLoadView view), Is.True, "no carrier publishes the load");
            float elevation = def.Mesh.ElevationDeg * Mathf.Deg2Rad;
            var tex = Spawn(new Texture2D(1, 1));
            tex.SetPixel(0, 0, PalletStandInColor);
            tex.Apply();
            // Projector: the camera's foreshortening applied AFTER the footprint is turned, so the turned
            // rectangle draws as the parallelogram her picture would draw it as.
            var projector = Spawn(new GameObject("PalletStandInProjector"));
            projector.transform.localScale = new Vector3(1f, Mathf.Sin(elevation), 1f);
            var standIn = Spawn(new GameObject("PalletStandIn"));
            standIn.transform.SetParent(projector.transform, false);
            standIn.transform.localRotation = Quaternion.Euler(0f, 0f, ForkPlateHeading);
            standIn.transform.localScale = new Vector3(kind.WidthMeters, kind.DepthMeters, 1f);
            var standInSr = standIn.AddComponent<SpriteRenderer>();
            standInSr.sprite = Spawn(Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f));
            var occludable = Shader.Find("HiddenHarbours/DeckOccludedSprite");
            Assert.That(occludable, Is.Not.Null, "the occludable sprite shader is not in the build");
            standInSr.sharedMaterial = Spawn(new Material(occludable));
            var mpb = new MaterialPropertyBlock();

            // The player in her seat, drawn by his shipped drive clip.
            var playerGo = Spawn(new GameObject("Fisher", typeof(SpriteRenderer), typeof(Rigidbody2D)));
            playerGo.GetComponent<Rigidbody2D>().gravityScale = 0f;
            playerGo.transform.position = door.DoorWorldPosition;
            var walk = playerGo.AddComponent<HiddenHarbours.Player.PlayerWalkController>();
            playerGo.AddComponent<IsoCharacterSprite>().Configure(fisher);
            playerGo.AddComponent<CharacterClipPlayer>();
            // The walker's own Y-sort, as he ships: the driver's order is what the game gives him, not 0.
            playerGo.AddComponent<YSortSprite>().Dynamic = true;
            var drive = playerGo.AddComponent<HiddenHarbours.Player.PlayerDrivePresenter>();
            drive.ConfigureMounts(mounts);
            var switcherGo = Spawn(new GameObject("Switcher"));
            var switcher = switcherGo.AddComponent<HiddenHarbours.Player.ControlSwitcher>();
            switcher.Configure(walk, null, null, null, 0f, null);
            switcher.ConfigureDriveInput(new HeldDriveInput());
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            Assert.That(switcher.TryEnterDriving(door), Is.True, "the player could not take her seat");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(drive.IsShowing, Is.True, $"nobody is drawn in the {def.Id}'s open seat");

            // Place, sort and mask the stand-in deck from the carrier's view of this frame.
            Vector2 drawn = view.LoadDrawnWorldPosition;
            projector.transform.position = new Vector3(drawn.x, drawn.y + kind.DeckHeightMeters * Mathf.Cos(elevation), 0f);
            standIn.transform.localPosition = Vector3.zero;
            standInSr.sortingOrder = view.LoadSortingOrder;
            standInSr.GetPropertyBlock(mpb);
            mpb.SetFloat("_HHDeckOccluderId", view.LoadOccluderId);
            mpb.SetFloat("_HHDeckOccluderIdTop", view.LoadOccluderIdTop);
            standInSr.SetPropertyBlock(mpb);
            var body = go.GetComponentInChildren<IVehicleBodyPose>();
            int driverOrder = playerGo.GetComponent<SpriteRenderer>().sortingOrder;

            File.WriteAllText(Path.Combine(dir, prefix + "_state.txt"),
                $"{def.Id}: lift {forks.LiftMeters:0.###} m, load {pallet.LiftableId} at ({pallet.Position.x:0.##},{pallet.Position.y:0.##}) " +
                $"lifted {pallet.LiftMeters:0.###} m; heel {def.ForkMountLocal}; driver showing {drive.IsShowing}; " +
                $"orders: machine {body?.SortingOrder}, load {view.LoadSortingOrder}, driver {driverOrder}; " +
                $"load occluder ids {view.LoadOccluderId:0.###}..{view.LoadOccluderIdTop:0.###}; drawn ({drawn.x:0.##},{drawn.y:0.##})\n");

            yield return Hour(clock, NoonHour);
            Save(dir, "noon", Capture(cam), prefix);
        }

        ParkedVehicle Park(VehicleDef def, Vector2 at, float headingDegrees, VehiclePaintSchemeDef paint)
        {
            var go = Spawn(new GameObject($"{def.name}@{at.x:0},{at.y:0}", typeof(Rigidbody2D)));
            go.SetActive(false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 0f, headingDegrees);
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var p = go.AddComponent<ParkedVehicle>();
            p.Configure(def, drivable: false);
            p.ConfigurePaint(paint);
            go.SetActive(true);
            return p;
        }

        ParkedVehicle Park(VehicleDef def, Vector2 at, float headingDegrees)
        {
            var go = Spawn(new GameObject($"{def.name}@{at.x:0},{at.y:0}", typeof(Rigidbody2D)));
            go.SetActive(false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 0f, headingDegrees);
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var p = go.AddComponent<ParkedVehicle>();
            p.Configure(def, drivable: false);
            go.SetActive(true);
            return p;
        }

        void Ground()
        {
            var tex = Spawn(new Texture2D(1, 1));
            tex.SetPixel(0, 0, GroundColor);
            tex.Apply();
            var sprite = Spawn(Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f));
            var go = Spawn(new GameObject("PlateGround"));
            go.transform.localScale = new Vector3(80f, 60f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -32000;
        }

        /// <summary>A camera rendering through the project's own pipeline and renderer (the hull feature, the
        /// day/night overlay, the lamps) at the game's scale: one screen pixel per art pixel, on the pixel grid.</summary>
        Camera PlateCamera(Vector3 at)
        {
            var go = Spawn(new GameObject("Main Camera"));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, at.z);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PlateH / 2f / Ppu;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GroundColor;
            _rt = new RenderTexture(PlateW, PlateH, 24, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point };
            _rt.Create();
            cam.targetTexture = _rt;   // before anything settles: the overlay fits to the camera's aspect
            return cam;
        }

        IEnumerator Hour(FixedClock clock, float hour)
        {
            Time.timeScale = 1f;
            clock.Hour = hour;
            float until = Time.realtimeSinceStartup + 1.2f;   // the controller ticks at 10 Hz, the lamp pairing too
            while (Time.realtimeSinceStartup < until) yield return null;
            bool night = hour < DaylightHours.Shared.SunriseHour || hour > DaylightHours.Shared.SunsetHour;
            Assert.That(Shader.GetGlobalFloat("_SunElevation") > 0f, Is.EqualTo(!night),
                $"the published sun does not wear {hour:0.0} h");
            Time.timeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;
        }

        Color32[] Capture(Camera cam)
        {
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateW, PlateH, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateW, PlateH), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            Object.Destroy(tex);
            var outPx = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f).gamma;
                outPx[i] = c;
            }
            return outPx;
        }

        /// <summary>The native plate, and a 4x nearest-neighbour crop of its middle (every art pixel a 4x4 block).</summary>
        static void Save(string dir, string name, Color32[] native, string prefix = "vehicles")
        {
            Write(Path.Combine(dir, $"{prefix}_{name}_native.png"), native, PlateW, PlateH);
            int cw = PlateW / 2, ch = PlateH / 2, x0 = (PlateW - cw) / 2, y0 = (PlateH - ch) / 2;
            var big = new Color32[cw * Zoom * ch * Zoom];
            for (int y = 0; y < ch * Zoom; y++)
            for (int x = 0; x < cw * Zoom; x++)
                big[y * cw * Zoom + x] = native[(y0 + y / Zoom) * PlateW + x0 + x / Zoom];
            Write(Path.Combine(dir, $"{prefix}_{name}_4x.png"), big, cw * Zoom, ch * Zoom);
        }

        static void Write(string path, Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log($"[VehiclePaintEnginePlate] plate written: {path}");
        }

        T Spawn<T>(T o) where T : Object { _spawned.Add(o); return o; }
    }
}
#endif
