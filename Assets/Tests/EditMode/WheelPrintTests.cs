using System.Collections.Generic;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Every wheel marks the ground, right up to its tyre, in the frame it is drawn.</summary>
    public class WheelPrintTests
    {
        private const float Dt = 0.02f, Under = 0.05f;
        private const string Meshes = "Assets/_Project/Data/Vehicles/Meshes/";

        private sealed class Ground : IGroundPrintGround
        {
            public float BoardsFrom = float.MaxValue, BoardsTo = float.MaxValue, GrassFrom = float.MaxValue;
            public GroundSurface SurfaceAt(Vector2 p) => p.y >= BoardsFrom && p.y < BoardsTo ? GroundSurface.None : p.y >= GrassFrom ? GroundSurface.Grass : GroundSurface.Dirt;
            public bool IsWashed(Vector2 p, double now) => false;
        }

        private sealed class Clock : IGameClock
        {
            public double TotalSeconds { get; set; }
            public GameTime Now => default; public Season Season => default; public int Year => 1; public int DayIndex => 0;
            public int DayOfSeason => 1; public Weekday Weekday => default; public bool IsMarketDay => false;
            public float DayFraction => 0f; public float HourOfDay => 12f;
            public float TimeScale { get; set; } = 1f; public bool IsPaused { get; set; }
        }

        private readonly List<Object> _made = new List<Object>();
        private GroundPrintLayer _layer;
        private Ground _ground;
        private Clock _clock;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            GameServices.Clock = _clock = new Clock();
            _layer = new GroundPrintLayer(8192);
            _ground = new Ground();
            EventBus.Subscribe<GroundPrintMade>(Lay);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<GroundPrintMade>(Lay);
            MoundGround.Set(null);
            foreach (Object one in _made) if (one != null) Object.DestroyImmediate(one);
            _made.Clear();
            GameServices.Reset();
        }

        private void Lay(GroundPrintMade m) => _layer.Accept(m, _ground);

        private VehicleMeshDriver Machine(VehicleMeshDef mesh, VehicleController controller = null)
        {
            GameObject go = controller != null ? controller.gameObject : new GameObject("Machine") { hideFlags = HideFlags.DontSave };
            if (controller == null) _made.Add(go);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var driver = go.AddComponent<VehicleMeshDriver>();
            driver.Configure(visual.transform, new VehicleSortingTests.RecordingRenderer(), mesh, controller, mesh.Wheels, null);
            return driver;
        }

        /// <summary>Worked out here from the art alone: each wheel's hub, straight down to the ground, as the rig's camera draws it.</summary>
        private static List<Vector2> Tyres(VehicleMeshDef mesh, Transform machine)
        {
            var at = new List<Vector2>();
            foreach (VehicleFitment f in mesh.Wheels)
                if (f.Prop != null && (f.Motion == VehicleFitmentMotion.SteerAndRoll || f.Motion == VehicleFitmentMotion.RollOnly || f.Motion == VehicleFitmentMotion.AxisSteerAndRoll))
                    at.Add((Vector2)machine.position + ForkMath.ProjectRigOffset(machine.rotation * new Vector2(f.Prop.PivotLocalMeters.x, f.Prop.PivotLocalMeters.y), 0f, mesh.ElevationDeg));
            return at;
        }

        /// <summary>From a point to the nearest mark on the ground, end to end of its middle line.</summary>
        private float Gap(Vector2 at)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < _layer.Ring.Written; i++)
            {
                GroundPrint p = _layer.Ring[i];
                if (!p.Alive) continue;
                float along = Mathf.Clamp(Vector2.Dot(at - p.Position, p.Heading), -p.LengthMetres * 0.5f, p.LengthMetres * 0.5f);
                best = Mathf.Min(best, (at - p.Position - p.Heading * along).magnitude);
            }
            return best;
        }

        public static readonly object[] Every =
        {
            new object[] { "UtilityQuad", 4 }, new object[] { "Trike200", 3 }, new object[] { "Enduro250", 2 }, new object[] { "Dually3500", 4 },
            new object[] { "banks_pickup", 4 },
        };

        [TestCaseSource(nameof(Every))]
        public void EveryTyreHasItsPrintUnderItInEveryFrame(string name, int wheels)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(Meshes + name + "VehicleMesh.asset");
            VehicleMeshDriver driver = Machine(mesh);
            Transform machine = driver.transform;
            Assert.That(Tyres(mesh, machine).Count, Is.GreaterThanOrEqualTo(wheels));
            float worst = 0f, rolled = 0f;
            for (int frame = 0; frame < 600; frame++)
            {
                // Straight, a tight left bend, a right one, sideways a little, and back.
                float speed = frame < 500 ? 7f : -3f, turn = frame < 100 ? 0f : frame < 220 ? 70f : frame < 380 ? -55f : 0f, aside = frame > 380 && frame < 480 ? 1.5f : 0f;
                machine.Rotate(0f, 0f, turn * Dt);
                machine.position += (machine.up * speed + machine.right * aside) * Dt;
                rolled += Mathf.Abs(speed) * Dt;
                driver.Drive();
                if (rolled < 1f) continue;
                foreach (Vector2 tyre in Tyres(mesh, machine)) worst = Mathf.Max(worst, Gap(tyre));
            }
            TestContext.WriteLine($"GAP {name}: {worst * 100f:0.0} cm at the worst, {_layer.Ring.Written} marks in {rolled:0} m");
            Assert.That(worst, Is.LessThan(Under), name);
        }

        [Test]
        public void ABikesTwoWheelsRunInOneLineAndPartInATurn()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(Meshes + "Enduro250VehicleMesh.asset");
            VehicleMeshDriver driver = Machine(mesh);
            Transform machine = driver.transform;
            float Apart(float turn)
            {
                _layer.Clear();
                for (int i = 0; i < 100; i++) { machine.Rotate(0f, 0f, turn * Dt); machine.position += machine.up * (6f * Dt); driver.Drive(); }
                float widest = 0f;
                int front = _layer.Ring[_layer.Ring.Written - 1].TrailId, other = 0;
                for (int i = 0; i < _layer.Ring.Written; i++) if (_layer.Ring[i].TrailId != front) other = _layer.Ring[i].TrailId;
                Assert.That(other, Is.Not.Zero, "two wheels, two trails");
                for (int i = _layer.Ring.Written / 2; i < _layer.Ring.Written - 12; i++)
                {
                    if (_layer.Ring[i].TrailId != front) continue;
                    float near = float.PositiveInfinity;
                    for (int k = 0; k < _layer.Ring.Written; k++)
                    {
                        GroundPrint p = _layer.Ring[k];
                        if (p.TrailId == front) continue;
                        float along = Mathf.Clamp(Vector2.Dot(_layer.Ring[i].Position - p.Position, p.Heading), -p.LengthMetres * 0.5f, p.LengthMetres * 0.5f);
                        near = Mathf.Min(near, (_layer.Ring[i].Position - p.Position - p.Heading * along).magnitude);
                    }
                    widest = Mathf.Max(widest, near);
                }
                return widest;
            }
            Assert.That(Apart(0f), Is.LessThan(0.02f));
            Assert.That(Apart(60f), Is.GreaterThan(0.05f));
        }

        [Test]
        public void TheLineIsUnbrokenAndBeginsAfreshWhereSheComesDown()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            var trail = new WheelPrintTrail();
            Vector2 at = Vector2.zero;
            for (int i = 0; i < 300; i++) { at += new Vector2(Mathf.Sin(i * 0.05f), 1f) * 0.1f; trail.Track(at, 0f, 0.1f, 0f, i > 150 && i < 200, i, s); }
            GroundPrintRing ring = _layer.Ring;
            bool torn = false;
            for (int i = 1; i < ring.Written; i++)
            {
                Assert.That((ring[i].From - ring[i - 1].To).magnitude, Is.LessThan(1e-4f), "piece " + i);
                Assert.That(ring[i].Along, Is.EqualTo(ring[i - 1].Along + ring[i - 1].LengthMetres).Within(1e-3f), "the tread runs on");
                torn |= ring[i].Torn;
            }
            Assert.That(torn && !ring[ring.Written - 1].Torn);
            int before = ring.Written;
            trail.Reset();
            at += Vector2.up * 2f;
            trail.Track(at, 0f, 0.1f, 0f, false, 400, s);
            Assert.That(ring.Written, Is.EqualTo(before), "nothing where she touches yet, nothing in the air");
            trail.Track(at + Vector2.up * 0.2f, 0f, 0.1f, 0f, false, 401, s);
            Assert.That(ring.Written, Is.EqualTo(before + 1));
            Assert.That(ring[before].From, Is.EqualTo(at));
        }

        [Test]
        public void NoneOnBoardsAndANewOneWhereDirtTurnsToGrass()
        {
            _ground.BoardsFrom = 3f; _ground.BoardsTo = 5f; _ground.GrassFrom = 8f;
            GroundPrintSettings s = GroundPrintSettings.Default;
            var trail = new WheelPrintTrail();
            for (int i = 0; i <= 200; i++) trail.Track(new Vector2(0f, i * 0.05f), 0f, 0.2f, 0f, false, i, s);
            for (int i = 0; i < _layer.Ring.Written; i++)
            {
                GroundPrint p = _layer.Ring[i];
                Assert.That(p.To.y < 3f || p.From.y >= 5f, $"{p.From.y} to {p.To.y} lies on the boards");
                Assert.That(p.Surface, Is.EqualTo(p.To.y >= 8f ? GroundSurface.Grass : GroundSurface.Dirt));
            }
            Assert.That(Gap(new Vector2(0f, 10f)), Is.LessThan(Under));
        }

        [Test]
        public void ANarrowTyreHasASolidMiddleInEveryRow()
        {
            int size = GroundPrintShapes.EvenSize(GroundPrintSettings.Default.ShapeTexturePixels), half = size / 2;
            bool[] mask = GroundPrintShapes.WheelMask(size, 0);
            int knobs = 0, torn = 0;
            for (int y = 0; y < size; y++)
            {
                bool run = false;
                for (int x = 0; x < half - 1; x++) run |= mask[y * size + x] && mask[y * size + x + 1];
                Assert.That(run, "row " + y);
                if (mask[y * size]) knobs++;
                for (int x = half; x < size; x++) if (mask[y * size + x]) torn++;
            }
            Assert.That(knobs, Is.InRange(1, size - 1), "knobs, not a plain stripe");
            Assert.That(torn, Is.InRange(size * half / 3, size * half * 9 / 10));
            Assert.That(AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(Meshes + "Enduro250VehicleMesh.asset").TireWidthMeters,
                Is.GreaterThan(0f).And.LessThanOrEqualTo(GroundPrintSettings.Default.KnobbyTireMetres));
        }

        [Test]
        public void ManyMachinesFillTheLayerWithoutGarbageAndQuickly()
        {
            GroundPrintSettings s = GroundPrintSettings.Default;
            GroundZoneSources.Clear();
            var renderer = new GameObject("Prints") { hideFlags = HideFlags.DontSave }.AddComponent<GroundPrintRenderer>();
            _made.Add(renderer.gameObject);
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.That((bool)typeof(GroundPrintRenderer).GetMethod("Build", Any).Invoke(renderer, new object[] { s }));
            EventBus.Unsubscribe<GroundPrintMade>(Lay);
            _layer = renderer.Layer;
            System.Action<GroundPrintMade> lay = m => _layer.Accept(m, _ground);
            EventBus.Subscribe(lay);
            try
            {
                var wheels = new WheelPrintTrail[16];
                for (int i = 0; i < wheels.Length; i++) wheels[i] = new WheelPrintTrail();
                var draw = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), renderer, typeof(GroundPrintRenderer).GetMethod("LateUpdate", Any));
                float y = 0f;
                void Frame()
                {
                    y += 0.15f;
                    for (int i = 0; i < wheels.Length; i++) wheels[i].Track(new Vector2(i, y), 0f, 0.2f, 1f, false, 1d, s);
                    draw();
                }
                _clock.TotalSeconds = 1d;
                while (_layer.Ring.Written < _layer.Ring.Capacity) Frame();
                Frame();
                Assert.That(() => { for (int i = 0; i < 50; i++) Frame(); }, Is.Not.AllocatingGCMemory());
                var watch = System.Diagnostics.Stopwatch.StartNew();
                double worst = 0d;
                for (int i = 0; i < 300; i++) { double from = watch.Elapsed.TotalMilliseconds; Frame(); worst = System.Math.Max(worst, watch.Elapsed.TotalMilliseconds - from); }
                TestContext.WriteLine($"FRAME full layer ({_layer.Ring.Capacity} marks), 16 wheels at 9 m/s: {watch.Elapsed.TotalMilliseconds / 300:0.000} ms, worst {worst:0.000} ms");
            }
            finally { EventBus.Unsubscribe(lay); }
        }
    }
}
