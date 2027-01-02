using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The little slide of the quad, the trike and the dirt bike; and that nothing else has one.</summary>
    public class VehicleSlideTests
    {
        private const float Dt = 0.02f;
        private const string Folder = "Assets/_Project/Data/Vehicles/Sliding/";

        public static readonly object[] Rides =
        {
            new object[] { StPetersMachines.QuadDefPath, "UtilityQuadSlide" }, new object[] { StPetersMachines.TrikeDefPath, "Trike200Slide" },
            new object[] { StPetersMachines.EnduroDefPath, "Enduro250Slide" },
        };

        private sealed class Ground : IGroundZoneSource
        {
            public string Zone = "grass";
            public bool TryGetZone(Vector2 worldPos, out string zone) { zone = Zone; return true; }
        }

        private sealed class Sky : IEnvironmentService, IVisibilitySource
        {
            public double RainFrom, RainTo;
            private bool Rains(double t) => t >= RainFrom && t < RainTo;
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => -10f;
            public float SeaState01At(double totalSeconds) => Rains(totalSeconds) ? 1f : 0f;
            public float VisibilityAt(double totalSeconds) => Rains(totalSeconds) ? 0f : 1f;
        }

        private readonly List<Object> _made = new List<Object>();
        private readonly Ground _ground = new Ground();

        [SetUp] public void SetUp() { GameServices.Reset(); GroundZoneSources.Clear(); GroundZoneSources.Register(_ground); }

        [TearDown]
        public void TearDown()
        {
            foreach (Object one in _made) if (one != null) Object.DestroyImmediate(one);
            _made.Clear();
            GroundZoneSources.Clear();
            GameServices.Reset();
        }

        private static VehicleSlideDef Slide(string name) => AssetDatabase.LoadAssetAtPath<VehicleSlideDef>(Folder + name + ".asset");

        private VehicleController Machine(string path, VehicleSlideDef slide, float wet)
        {
            var go = new GameObject("Machine") { hideFlags = HideFlags.DontSave };
            _made.Add(go);
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var machine = go.AddComponent<VehicleController>();
            machine.SetVehicle(AssetDatabase.LoadAssetAtPath<VehicleDef>(path));
            machine.Slide = slide;
            machine.GroundWetForced = wet;
            Physics2D.SyncTransforms();
            return machine;
        }

        private static void Tick(VehicleController machine, float throttle, float steer)
        {
            machine.Throttle = throttle; machine.SteerDemand = steer;
            machine.StepPhysics(Dt);
            var body = machine.GetComponent<Rigidbody2D>();
            Vector2 at = body.position + body.linearVelocity * Dt;
            float turn = body.rotation + body.angularVelocity * Dt;
            machine.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
            body.position = at; body.rotation = turn;
        }

        /// <summary>Up to speed, then a hard left; the furthest the tail stood out.</summary>
        private static float Bend(VehicleController machine, float throttle = 1f, float steer = 1f, float seconds = 2f)
        {
            float most = 0f;
            for (float t = 0f; t < 4f; t += Dt) Tick(machine, throttle, 0f);
            for (float t = 0f; t < seconds; t += Dt) { Tick(machine, throttle, steer); most = Mathf.Max(most, Mathf.Abs(machine.SlideDegrees)); }
            return most;
        }

        [Test]
        public void NothingShippedSlidesAndOnlyThreeMachinesEverMay()
        {
            var may = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleSlideDef"))
                may.Add(AssetDatabase.LoadAssetAtPath<VehicleSlideDef>(AssetDatabase.GUIDToAssetPath(guid)).Vehicle.Id);
            Assert.That(may, Is.EquivalentTo(new[] { "vehicle.utility_quad", "vehicle.trike_200", "vehicle.enduro_250" }));
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { "Assets/_Project/Data/Vehicles" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                VehicleController machine = Machine(path, null, 1f);
                Assert.That(machine.Slide, Is.Null, path);
                for (int i = 0; i < 150; i++)
                {
                    Vector2 nose = machine.transform.up;
                    Tick(machine, 1f, i > 100 ? 1f : 0f);
                    if (machine.Vehicle.Mesh != null && machine.Vehicle.Mesh.SteersAtTheRear) continue;
                    Assert.That(machine.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(nose * machine.SpeedMetersPerSecond), path);
                    Assert.That(machine.GetComponent<Rigidbody2D>().angularVelocity,
                        Is.EqualTo(machine.YawRateDegreesPerSecond).Within(1e-4f), path);   // the body keeps it in radians
                }
            }
        }

        [TestCaseSource(nameof(Rides))]
        public void HardlyAnyOnDryGrassAtAnEasyPaceAndPlainInAFastWetBend(string path, string slide)
        {
            Assert.That(Bend(Machine(path, Slide(slide), 0f), 0.6f), Is.LessThan(1f));
            float dry = Bend(Machine(path, Slide(slide), 0f)), wet = Bend(Machine(path, Slide(slide), 1f));
            Assert.That(wet, Is.GreaterThan(5f));
            Assert.That(wet, Is.GreaterThan(dry * 1.3f));
            Assert.That(wet, Is.LessThanOrEqualTo(Slide(slide).MaxDegrees * Slide(slide).Strength + 1e-3f), "never round");
        }

        /// <summary>The looser setting was chosen for the game. A machine takes it from her data when she is given her slide.</summary>
        [TestCaseSource(nameof(Rides))]
        public void TheGameSlidesAtTheStrengthInHerData(string path, string slide)
        {
            Assert.That(Slide(slide).Strength, Is.EqualTo(1.5f));
            _ground.Zone = "path";
            VehicleController asData = Machine(path, Slide(slide), 0f), plain = Machine(path, Slide(slide), 0f);
            Assert.That(asData.SlideStrength, Is.EqualTo(Slide(slide).Strength));
            plain.SlideStrength = 1f;
            Assert.That(Bend(asData, 0.85f) / Bend(plain, 0.85f), Is.InRange(1.35f, 1.65f));
            asData.Slide = null;
            Assert.That(asData.SlideStrength, Is.EqualTo(1f));
        }

        /// <summary>The bands asked for, at the pace the loop is ridden: they are the proposal until somebody has ridden it.</summary>
        [TestCaseSource(nameof(Rides))]
        public void ItReadsOnDirt(string path, string slide)
        {
            float Out(string zone, float wet, float strength)
            {
                _ground.Zone = zone;
                VehicleController machine = Machine(path, Slide(slide), wet);
                machine.SlideStrength = strength;
                return Bend(machine, 0.85f);
            }
            Vector2 band = slide.StartsWith("Enduro") ? new Vector2(10f, 14f) : slide.StartsWith("Utility") ? new Vector2(7f, 10f) : new Vector2(4f, 6f);
            float dry = Out("path", 0f, 1f), wet = Out("path", 1f, 1f), grass = Out("grass", 0f, 1f), more = Out("path", 0f, 1.5f);
            TestContext.WriteLine($"SLIDE {slide}: dirt dry {dry:0.0}, wet {wet:0.0}, grass dry {grass:0.0}, stronger {more:0.0}");
            Assert.That(dry, Is.InRange(band.x, band.y));
            Assert.That(wet / dry, Is.InRange(1.3f, 1.7f));
            Assert.That(grass, Is.LessThan(dry).And.GreaterThan(dry * 0.5f));
            Assert.That(more / dry, Is.InRange(1.35f, 1.65f));
        }

        [TestCaseSource(nameof(Rides))]
        public void TheWheelsAreDrawnTurnedIntoItAndOnlyDrawn(string path, string slide)
        {
            _ground.Zone = "path";
            VehicleController machine = Machine(path, Slide(slide), 0f), plain = Machine(path, null, 0f);
            Bend(machine); Bend(plain);
            Assert.That(plain.ShownSteer, Is.EqualTo(plain.EffectiveSteer));
            Assert.That(machine.EffectiveSteer, Is.GreaterThan(0f), "a left bend");
            Assert.That(machine.ShownSteer, Is.LessThan(-0.1f), "wheels right, into the slide");
        }

        [Test]
        public void TheBikeSlidesMostAndIsCaughtSoonest()
        {
            var most = new float[3]; var back = new float[3];
            for (int i = 0; i < 3; i++)
            {
                var ride = (object[])Rides[i];
                VehicleController machine = Machine((string)ride[0], Slide((string)ride[1]), 1f);
                most[i] = Bend(machine);
                float from = Mathf.Abs(machine.SlideDegrees), t = 0f;
                for (; t < 2f && machine.SlideDegrees != 0f; t += Dt) Tick(machine, 0f, -1f);
                back[i] = t / from;
            }
            Assert.That(most[2], Is.GreaterThan(most[0]).And.GreaterThan(most[1]));
            Assert.That(back[2], Is.LessThan(back[0]).And.LessThan(back[1]));
        }

        [TestCaseSource(nameof(Rides))]
        public void EasingOffOrSteeringIntoItBringsHerBack(string path, string slide)
        {
            foreach (float steer in new[] { 0f, -1f })
            {
                VehicleController machine = Machine(path, Slide(slide), 1f);
                Bend(machine);
                Assert.That(machine.SlideDegrees, Is.GreaterThan(3f), "nose to the left of her path in a left turn");
                float t = 0f;
                for (; t < 2f && machine.SlideDegrees > 0f; t += Dt) Tick(machine, 0f, steer);
                Assert.That(t, Is.LessThan(0.8f));
            }
        }

        [Test]
        public void TheSameHandsGiveTheSamePath()
        {
            Vector2[] ends = new Vector2[2];
            for (int i = 0; i < 2; i++)
            {
                VehicleController machine = Machine(StPetersMachines.EnduroDefPath, Slide("Enduro250Slide"), 0.7f);
                for (int k = 0; k < 500; k++) Tick(machine, 1f, Mathf.Sin(k * 0.05f));
                ends[i] = machine.GetComponent<Rigidbody2D>().position;
            }
            Assert.That(ends[0], Is.EqualTo(ends[1]));
        }

        [Test]
        public void RockHoldsMostThenGrassLooseDirtSandAndMudAndWetHoldsLess()
        {
            SlideGroundDef ground = Slide("UtilityQuadSlide").Ground;
            float last = float.PositiveInfinity;
            foreach (GroundSurface kind in new[] { GroundSurface.None, GroundSurface.Grass, GroundSurface.Dirt, GroundSurface.Sand, GroundSurface.Mud })
            {
                Assert.That(ground.TryGet(kind, out SlideGroundDef.Hold hold), Is.True, kind.ToString());
                Assert.That(hold.Dry, Is.LessThan(last), kind.ToString());
                Assert.That(hold.Wet, Is.LessThan(hold.Dry), kind.ToString());
                Assert.That(hold.WetReach, Is.GreaterThan(hold.DryReach), kind.ToString());
                last = hold.Dry;
            }
        }

        [TestCaseSource(nameof(Rides))]
        public void NoSlideCarriesHerThroughAWall(string path, string slide)
        {
            VehicleController machine = Machine(path, Slide(slide), 1f);
            machine.SlideStrength = 1.5f;
            var wall = new GameObject("Wall").AddComponent<BoxCollider2D>();
            _made.Add(wall.gameObject);
            wall.transform.position = new Vector2(4f, 40f);
            wall.size = new Vector2(1f, 120f);
            Physics2D.SyncTransforms();
            for (int i = 0; i < 150; i++) Tick(machine, 1f, 0f);
            for (int i = 0; i < 400; i++)
            {
                Tick(machine, 1f, i % 100 < 50 ? 1f : -1f);
                float clear = VehicleWallContact.ClearanceMeters(machine.Vehicle, machine.transform, machine.GetComponent<Rigidbody2D>().position, machine.transform.up, 3f, out _);
                Assert.That(clear, Is.GreaterThan(-0.03f), "tick " + i);
            }
        }

        [Test]
        public void TheGroundSoaksInTheRainAndDriesAfterItFromTheClockAlone()
        {
            const double hour = 75d;
            WetGroundSettings s = Slide("UtilityQuadSlide").Ground.Wetness;
            var sky = new Sky { RainFrom = 20d * hour, RainTo = 22d * hour };
            float At(double h) => WetGround.At(sky, h * hour, hour, s);
            Assert.That(At(19.9), Is.Zero);
            Assert.That(At(20.25), Is.InRange(0.05f, 0.95f), "eased in");
            Assert.That(At(21.5), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(At(24), Is.InRange(0.2f, 0.8f), "drying");
            Assert.That(At(23), Is.GreaterThan(At(24)));
            Assert.That(At(27), Is.Zero);
            Assert.That(At(24), Is.EqualTo(At(24)));
            for (double h = 19; h < 28; h += 0.02) Assert.That(Mathf.Abs(At(h + 0.02) - At(h)), Is.LessThan(0.06f), "no jump at " + h);
        }
    }
}
