using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The three rides stop at walls</b>, on their shipped defs, through the production tick
    /// (<see cref="VehicleController.StepPhysics"/>).
    ///
    /// <para>Everything stands a long way off the map, so whatever scene the editor has open takes no part, and
    /// she is moved by the velocity she was given: the engine's own step is <c>RidesStopAtWallsPlayTests</c>'s.
    /// (Stepping physics by hand in the editor writes the project's physics settings back to disk.)</para>
    /// </summary>
    public class VehicleWallContactTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 Far = new Vector2(4000f, -3000f);   // floats are coarser out here than at the origin

        public static readonly string[] Rides =
        {
            StPetersMachines.QuadDefPath, StPetersMachines.TrikeDefPath, StPetersMachines.EnduroDefPath,
        };

        readonly List<Object> _spawned = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            GameServices.Reset();
        }

        // ---- the stage --------------------------------------------------------------------------------

        static VehicleDef Def(string path)
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
            Assert.IsNotNull(def, path);
            return def;
        }

        GameObject Put(string name, Vector2 at, float turnDegrees = 0f)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turnDegrees));
            _spawned.Add(go);
            return go;
        }

        BoxCollider2D Wall(Vector2 at, Vector2 size, float turnDegrees = 0f)
        {
            var box = Put("Wall", at, turnDegrees).AddComponent<BoxCollider2D>();
            box.size = size;
            return box;
        }

        VehicleController Machine(VehicleDef def, Vector2 at, float compass)
        {
            GameObject go = Put(def.name, at, -compass);
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            var controller = go.AddComponent<VehicleController>();
            controller.SetVehicle(def);
            Physics2D.SyncTransforms();
            return controller;
        }

        /// <summary>One production tick, and she goes where it sent her.</summary>
        void Tick(VehicleController machine, float throttle, float steer = 0f, bool brake = false, float dt = Dt)
        {
            machine.Throttle = throttle;
            machine.SteerDemand = steer;
            machine.Brake = brake;
            machine.StepPhysics(dt);
            Move(machine, dt);
        }

        static void Move(VehicleController machine, float dt)
        {
            var body = machine.GetComponent<Rigidbody2D>();
            Vector2 at = body.position + body.linearVelocity * dt;
            float turn = body.rotation + body.angularVelocity * dt;
            machine.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
            body.position = at;
            body.rotation = turn;
        }

        static Vector2 At(VehicleController m) => m.GetComponent<Rigidbody2D>().position;
        static float Turn(VehicleController m) => m.GetComponent<Rigidbody2D>().rotation;

        static float Clearance(VehicleController m, float reach = 3f) => VehicleWallContact.ClearanceMeters(
            m.Vehicle, m.transform, At(m), m.transform.up, reach, out _);

        /// <summary>How far her outline reaches ahead of her root. On a slant course that is a front corner and
        /// not the middle of her nose: foreshortening leans the whole outline over.</summary>
        static float NoseReach(VehicleDef def, Vector2 way)
        {
            var outline = new Vector2[VehicleFootprint.CornerCount];
            VehicleFootprint.Write(def.Mesh.ColliderMinMeters, def.Mesh.ColliderMaxMeters, def.SolidCornerMeters, way, outline);
            float reach = 0f;
            foreach (Vector2 p in outline) reach = Mathf.Max(reach, Vector2.Dot(p, way));
            return reach;
        }

        // =============================================================================================
        //  HER SIZE ON THE GROUND
        // =============================================================================================

        [TestCaseSource(nameof(Rides))]
        public void TheOutlineIsThePublishedBoxLaidFlatOnTheGround(string path)
        {
            VehicleDef def = Def(path);
            Vector3 min = def.Mesh.ColliderMinMeters, max = def.Mesh.ColliderMaxMeters;
            float k = IsoGround.GroundDepthScale;
            var outline = new Vector2[VehicleFootprint.CornerCount];

            VehicleFootprint.Write(min, max, def.SolidCornerMeters, Vector2.up, outline);
            Bounds(outline, out Vector2 low, out Vector2 high);
            Assert.That(high.x - low.x, Is.EqualTo(max.x - min.x).Within(1e-4f), "pointing north, her width is across the map");
            Assert.That(high.y - low.y, Is.EqualTo((max.y - min.y) * k).Within(1e-4f), "and her length is foreshortened");

            VehicleFootprint.Write(min, max, def.SolidCornerMeters, Vector2.right, outline);
            Bounds(outline, out low, out high);
            Assert.That(high.x - low.x, Is.EqualTo(max.y - min.y).Within(1e-4f), "pointing east, her length is across the map");
            Assert.That(high.y - low.y, Is.EqualTo((max.x - min.x) * k).Within(1e-4f), "and her width is foreshortened");
        }

        static void Bounds(Vector2[] points, out Vector2 low, out Vector2 high)
        {
            low = high = points[0];
            foreach (Vector2 p in points) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
        }

        /// <summary>The distance is checked against the engine's own answer for the same two shapes, near,
        /// touching and overlapped, for every kind of solid the world is built from.</summary>
        [Test]
        public void TheDistanceToASolidAgreesWithTheEngine()
        {
            VehicleDef def = Def(StPetersMachines.QuadDefPath);
            var outline = new Vector2[VehicleFootprint.CornerCount];
            VehicleFootprint.Write(def.Mesh.ColliderMinMeters, def.Mesh.ColliderMaxMeters, def.SolidCornerMeters,
                                   new Vector2(0.6f, 0.8f), outline);
            var mine = Put("Outline", Far).AddComponent<PolygonCollider2D>();
            mine.SetPath(0, outline);

            var solids = new List<Collider2D>();
            solids.Add(Wall(Far, new Vector2(3f, 0.2f), 25f));
            var disc = Put("Post", Far).AddComponent<CircleCollider2D>();
            disc.radius = 0.2f;
            solids.Add(disc);
            var hull = Put("Hull", Far, 70f).AddComponent<CapsuleCollider2D>();
            hull.size = new Vector2(1.7f, 4f);
            solids.Add(hull);
            var quad = Put("Fence", Far).AddComponent<PolygonCollider2D>();
            quad.SetPath(0, new[] { new Vector2(-1f, 0f), new Vector2(-1f, .3f), new Vector2(1.5f, .1f), new Vector2(1.5f, -.2f) });
            solids.Add(quad);

            var probe = Machine(def, Far, 0f);
            foreach (Collider2D solid in solids)
                for (int i = 0; i < 60; i++)
                {
                    float a = i * 2.399f, r = 0.2f + i * 0.05f;
                    Vector2 at = Far + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    mine.transform.position = at;
                    Physics2D.SyncTransforms();
                    ColliderDistance2D engine = mine.Distance(solid);
                    foreach (Collider2D other in solids) other.enabled = other == solid;
                    mine.enabled = false;
                    float ours = VehicleWallContact.ClearanceMeters(def, probe.transform, at, new Vector2(0.6f, 0.8f), 50f, out Collider2D hit);
                    foreach (Collider2D other in solids) other.enabled = true;
                    mine.enabled = true;
                    Assert.That(hit, Is.EqualTo(solid));
                    if (engine.distance > 0f)
                        Assert.That(ours, Is.EqualTo(engine.distance).Within(0.025f), $"{solid.name} at {at - Far}");
                    else
                        Assert.That(ours, Is.LessThan(0.025f), $"{solid.name} at {at - Far}: the engine says inside");
                }
        }

        // =============================================================================================
        //  NOSE ON
        // =============================================================================================

        /// <summary>⭐ The fault itself: held at full throttle into a wall, each machine passed straight through.</summary>
        [TestCaseSource(nameof(Rides))]
        public void NoseOn_SheStops_AndHerNeedleFallsToNothing(string path)
        {
            VehicleDef def = Def(path);
            foreach (float compass in new[] { 0f, 90f, 180f, 270f, 45f, 200f })
            {
                TearDown(); SetUp();
                Vector2 way = Quaternion.Euler(0f, 0f, -compass) * Vector2.up;
                // Far enough to reach her top speed first: v squared over twice her acceleration, and some.
                float run = def.MaxSpeedMetersPerSecond * def.MaxSpeedMetersPerSecond
                            / (2f * def.AccelerationMetersPerSecondSquared) + 6f;
                Wall(Far + way * (run + 0.15f), new Vector2(12f, 0.3f), -compass);
                VehicleController m = Machine(def, Far, compass);

                float fastest = 0f, last = 0f;
                for (int i = 0; i < 600; i++)
                {
                    Tick(m, 1f);
                    fastest = Mathf.Max(fastest, m.SpeedMetersPerSecond);
                    last = m.SpeedMetersPerSecond;
                    Assert.That(Clearance(m), Is.GreaterThan(0f), $"compass {compass}: in the wall on tick {i}");
                }

                Assert.That(fastest, Is.EqualTo(def.MaxSpeedMetersPerSecond).Within(0.01f), "she never reached top speed, so this proves nothing about it");
                Assert.That(last, Is.EqualTo(0f), $"compass {compass}: the needle still reads {last}");
                float gap = Vector2.Dot(Far + way * run - At(m), way) - NoseReach(def, way);
                Assert.That(gap, Is.InRange(0f, 0.03f), $"compass {compass}: her nose rests {gap:0.000} m off the wall");
                Assert.That(Mathf.DeltaAngle(Turn(m), -compass), Is.EqualTo(0f).Within(0.01f), "she turned");
            }
        }

        /// <summary>Held against the wall she is STILL: not a tremble in her place, her heading or her needle.</summary>
        [TestCaseSource(nameof(Rides))]
        public void HeldAgainstTheWall_SheDoesNotShake(string path)
        {
            VehicleDef def = Def(path);
            foreach (float compass in new[] { 0f, 20f, 335f })
            {
                TearDown(); SetUp();
                Wall(Far + Vector2.up * 5f, new Vector2(20f, 0.3f));
                VehicleController m = Machine(def, Far, compass);
                for (int i = 0; i < 250; i++) Tick(m, 1f);
                Vector2 at = At(m);
                float turn = Turn(m);
                for (int i = 0; i < 250; i++)
                {
                    Tick(m, 1f, i % 50 < 25 ? 1f : -1f);
                    Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f), $"compass {compass}, tick {i}");
                    Assert.That(Vector2.Distance(At(m), at), Is.LessThan(0.002f), $"compass {compass}, tick {i}: she creeps");
                    Assert.That(Mathf.DeltaAngle(Turn(m), turn), Is.EqualTo(0f).Within(0.01f), $"compass {compass}, tick {i}: she turns");
                }
            }
        }

        /// <summary>The world at 25 to 144 frames a second is the same world: physics runs on its own clock. A
        /// tick twice or half as long must still hold her out of the wall.</summary>
        [TestCaseSource(nameof(Rides))]
        public void TheStopHoldsAtAnyTickLength(string path)
        {
            VehicleDef def = Def(path);
            foreach (float dt in new[] { 1f / 25f, 1f / 50f, 1f / 60f, 1f / 144f })
            {
                TearDown(); SetUp();
                Wall(Far + Vector2.right * 25f, new Vector2(0.1f, 12f));
                VehicleController m = Machine(def, Far, 90f);
                for (float t = 0f; t < 7f; t += dt)
                {
                    Tick(m, 1f, 0f, false, dt);
                    Assert.That(Clearance(m), Is.GreaterThan(0f), $"tick {dt}: in the fence");
                    Assert.That(At(m).x, Is.LessThan(Far.x + 25f), $"tick {dt}: through the fence");
                }
                Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f));
            }
        }

        // =============================================================================================
        //  AT A SLANT
        // =============================================================================================

        [TestCaseSource(nameof(Rides))]
        public void AtASlant_SheSlidesAlong_NeverInsideAndNeverTurned(string path)
        {
            VehicleDef def = Def(path);
            foreach (float slant in new[] { 10f, 20f, 30f, 45f })
            {
                TearDown(); SetUp();
                Wall(Far + new Vector2(60f, 3f), new Vector2(200f, 0.3f));
                float compass = 90f - slant;
                VehicleController m = Machine(def, Far, compass);
                float steady = 0f;
                for (int i = 0; i < 400; i++)
                {
                    float before = At(m).x;
                    Tick(m, 1f);
                    Assert.That(Clearance(m), Is.GreaterThan(0f), $"{slant} degrees: in the wall on tick {i}");
                    Assert.That(Mathf.DeltaAngle(Turn(m), -compass), Is.EqualTo(0f).Within(0.01f), "the wall turned her");
                    if (i < 350) continue;
                    steady = (At(m).x - before) / Dt;
                    Assert.That(steady, Is.EqualTo(m.SpeedMetersPerSecond).Within(0.01f), "the needle does not show the ground she covers");
                }
                float share = VehicleWallContact.SlideShare(Mathf.Sin(slant * Mathf.Deg2Rad), def.WallStopDegrees);
                Assert.That(steady, Is.EqualTo(share * def.MaxSpeedMetersPerSecond).Within(0.02f), $"{slant} degrees");
                Assert.That(steady, Is.GreaterThan(0.35f * def.MaxSpeedMetersPerSecond), $"{slant} degrees: she sticks");
            }
        }

        [Test]
        public void TheSteeperTheSlant_TheSlowerTheSlide_AndPastTheStopAngleNone()
        {
            float last = 2f;
            for (int d = 0; d <= 90; d += 5)
            {
                float share = VehicleWallContact.SlideShare(Mathf.Sin(d * Mathf.Deg2Rad), 60f);
                Assert.That(share, Is.LessThanOrEqualTo(last));
                last = share;
                if (d == 0) Assert.That(share, Is.EqualTo(1f).Within(1e-4f));
                if (d >= 60) Assert.That(share, Is.EqualTo(0f).Within(1e-4f));
            }
        }

        /// <summary>Steered off a wall she is rubbing along, she leaves it; steered into one, her tail pushes
        /// her off rather than through.</summary>
        [TestCaseSource(nameof(Rides))]
        public void SheCanSteerAwayFromAWallSheRubs(string path)
        {
            VehicleDef def = Def(path);
            Wall(Far + new Vector2(60f, 3f), new Vector2(200f, 0.3f));
            VehicleController m = Machine(def, Far, 75f);
            for (int i = 0; i < 250; i++) Tick(m, 1f);
            Assert.That(Clearance(m), Is.LessThan(0.05f), "she is not at the wall yet");
            for (int i = 0; i < 100; i++)
            {
                Tick(m, 0.5f, -1f);
                Assert.That(Clearance(m), Is.GreaterThan(0f), $"tick {i}: her tail is in the wall");
            }
            Assert.That(Clearance(m), Is.GreaterThan(0.5f), "she could not steer off it");
        }

        // =============================================================================================
        //  BACKING OUT, CORNERS, POSTS
        // =============================================================================================

        /// <summary>From nose on, at a slant and in the corner of a yard: reverse always takes her out, and
        /// she stops astern as she does ahead.</summary>
        [TestCaseSource(nameof(Rides))]
        public void SheCanAlwaysBackOut(string path)
        {
            VehicleDef def = Def(path);
            foreach (float compass in new[] { 0f, 30f, 45f, 70f, 90f })
            {
                TearDown(); SetUp();
                Wall(Far + new Vector2(0f, 6f), new Vector2(30f, 0.3f));
                Wall(Far + new Vector2(6f, 0f), new Vector2(0.3f, 30f));
                Wall(Far + new Vector2(-8f, 0f), new Vector2(0.3f, 40f));
                VehicleController m = Machine(def, Far, compass);
                for (int i = 0; i < 400; i++) Tick(m, 1f);
                Vector2 held = At(m);
                Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f).Within(0.02f), $"compass {compass}: the corner did not stop her");

                for (int i = 0; i < 100; i++)
                {
                    Tick(m, -1f);
                    Assert.That(Clearance(m), Is.GreaterThan(0f), $"compass {compass}, tick {i}");
                }
                Vector2 back = At(m) - held;
                Assert.That(Vector2.Dot(back, -(Vector2)m.transform.up), Is.GreaterThan(1f), $"compass {compass}: stuck");
                Assert.That(m.SpeedMetersPerSecond, Is.LessThan(-0.5f), $"compass {compass}");
            }
        }

        [Test]
        public void SheStopsAsternToo()
        {
            VehicleDef def = Def(StPetersMachines.QuadDefPath);
            Wall(Far + Vector2.down * 5f, new Vector2(12f, 0.3f));
            VehicleController m = Machine(def, Far, 0f);
            for (int i = 0; i < 300; i++) Tick(m, -1f);
            Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f));
            Assert.That(Clearance(m), Is.InRange(0f, 0.03f));
        }

        /// <summary>A gate post met with a corner turns her aside; met with the flat of her nose it stops her.
        /// Every quarter of a metre across her width, and nowhere is she caught inside it.</summary>
        [TestCaseSource(nameof(Rides))]
        public void AGatePostIsNeverInsideHer(string path)
        {
            VehicleDef def = Def(path);
            for (float across = -0.9f; across <= 0.9f; across += 0.1f)
            {
                TearDown(); SetUp();
                Wall(Far + new Vector2(across, 6f), new Vector2(0.2f, 0.13f));
                VehicleController m = Machine(def, Far, 0f);
                for (int i = 0; i < 250; i++)
                {
                    Tick(m, 1f);
                    Assert.That(Clearance(m), Is.GreaterThan(0f), $"post {across:0.0} m off her line, tick {i}");
                }
                if (Mathf.Abs(across) < 0.05f) Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f), "a post dead ahead");
            }
        }

        /// <summary>A gap a hand wider than she is lets her by without a touch, one a hand narrower does not,
        /// and she can leave the mouth of it again.</summary>
        [TestCaseSource(nameof(Rides))]
        public void AGateLetsHerThroughWhenSheFits(string path)
        {
            VehicleDef def = Def(path);
            float width = def.Mesh.ColliderMaxMeters.x - def.Mesh.ColliderMinMeters.x;
            foreach (float spare in new[] { 0.1f, -0.1f })
            {
                TearDown(); SetUp();
                float gate = width + spare;
                Wall(Far + new Vector2(-(gate + 6f) * 0.5f, 6f), new Vector2(6f, 0.3f));
                Wall(Far + new Vector2((gate + 6f) * 0.5f, 6f), new Vector2(6f, 0.3f));
                VehicleController m = Machine(def, Far, 0f);
                for (int i = 0; i < 300; i++)
                {
                    Tick(m, 0.6f);
                    Assert.That(Clearance(m), Is.GreaterThan(0f));
                }
                if (spare > 0f) Assert.That(At(m).y, Is.GreaterThan(Far.y + 10f), "she fits and was stopped");
                else
                {
                    Assert.That(At(m).y, Is.LessThan(Far.y + 6f), "she does not fit and went through");
                    for (int i = 0; i < 150; i++) Tick(m, -1f);
                    Assert.That(At(m).y, Is.LessThan(Far.y + 4.5f), "stuck in the mouth of the gate");
                }
            }
        }

        // =============================================================================================
        //  WHAT SHE DOES NOT DO
        // =============================================================================================

        /// <summary>A hull is a wall like any other.</summary>
        [TestCaseSource(nameof(Rides))]
        public void SheStopsAtABoat(string path)
        {
            VehicleDef def = Def(path);
            Put("Hull", Far + Vector2.up * 8f, 80f).AddComponent<CapsuleCollider2D>().size = new Vector2(1.7f, 4f);
            VehicleController m = Machine(def, Far, 0f);
            for (int i = 0; i < 400; i++) Tick(m, 1f);
            Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f));
            Assert.That(Clearance(m), Is.InRange(0f, 0.03f));
        }

        /// <summary>Parked, she is not there: no collider at all, so a walker goes where he always did.</summary>
        [TestCaseSource(nameof(Rides))]
        public void ParkedOrRidden_SheCarriesNoCollider(string path)
        {
            Wall(Far + Vector2.up * 4f, new Vector2(12f, 0.3f));
            VehicleController m = Machine(Def(path), Far, 0f);
            for (int i = 0; i < 200; i++) Tick(m, 1f);
            Assert.IsEmpty(m.GetComponentsInChildren<Collider2D>(true));
        }

        /// <summary>Triggers are places, not walls.</summary>
        [Test]
        public void ATriggerDoesNotStopHer()
        {
            Wall(Far + Vector2.up * 5f, new Vector2(12f, 0.3f)).isTrigger = true;
            VehicleController m = Machine(Def(StPetersMachines.QuadDefPath), Far, 0f);
            for (int i = 0; i < 200; i++) Tick(m, 1f);
            Assert.That(At(m).y, Is.GreaterThan(Far.y + 10f));
        }

        /// <summary>Something put down on top of her does not hold her: she drives out of it, and once clear it
        /// is a wall like any other.</summary>
        [Test]
        public void AlreadyInsideASolid_SheDrivesOut()
        {
            Wall(Far, new Vector2(2f, 2f));
            VehicleController m = Machine(Def(StPetersMachines.QuadDefPath), Far, 0f);
            for (int i = 0; i < 150; i++) Tick(m, 1f);
            Assert.That(At(m).y, Is.GreaterThan(Far.y + 4f), "she is held inside it");
            for (int i = 0; i < 400; i++) Tick(m, -1f);
            Assert.That(At(m).y, Is.GreaterThan(Far.y + 1f), "clear of it once, she backed into it again");
        }

        /// <summary>With nothing near, the tick is the one she always had, bit for bit.</summary>
        [TestCaseSource(nameof(Rides))]
        public void InTheOpen_NothingChanges(string path)
        {
            VehicleDef def = Def(path);
            VehicleDef plain = Object.Instantiate(def);
            _spawned.Add(plain);
            plain.StopsAtWalls = false;
            VehicleController a = Machine(def, Far, 30f), b = Machine(plain, Far, 30f);
            for (int i = 0; i < 300; i++)
            {
                float steer = i % 100 < 40 ? 1f : i % 100 < 60 ? 0f : -1f;
                foreach (VehicleController m in new[] { a, b })
                {
                    m.Throttle = i < 200 ? 1f : -1f;
                    m.SteerDemand = steer;
                    m.StepPhysics(Dt);
                    Move(m, Dt);
                }
                Assert.AreEqual(At(b), At(a));
                Assert.AreEqual(Turn(b), Turn(a));
                Assert.AreEqual(b.SpeedMetersPerSecond, a.SpeedMetersPerSecond);
            }
        }

        /// <summary>Rubbing along a wall costs no garbage: this runs fifty times a second.</summary>
        [Test]
        public void AlongAWall_NothingIsAllocated()
        {
            Wall(Far + new Vector2(60f, 3f), new Vector2(200f, 0.3f));
            Put("Hull", Far + new Vector2(30f, 0f), 70f).AddComponent<CapsuleCollider2D>().size = new Vector2(1.7f, 4f);
            VehicleController m = Machine(Def(StPetersMachines.QuadDefPath), Far, 70f);
            for (int i = 0; i < 200; i++) Tick(m, 1f);
            Assert.That(Clearance(m), Is.LessThan(0.05f), "she is not at the wall");
            Assert.That(() => { for (int i = 0; i < 20; i++) m.StepPhysics(Dt); }, Is.Not.AllocatingGCMemory());
        }
        /// <summary>With the switch off she drives through, as she did before: this is the fault the three rides had.</summary>
        [Test]
        public void SwitchedOff_SheStillDrivesThrough()
        {
            VehicleDef plain = Object.Instantiate(Def(StPetersMachines.QuadDefPath));
            _spawned.Add(plain);
            plain.StopsAtWalls = false;
            Wall(Far + Vector2.up * 5f, new Vector2(12f, 0.3f));
            VehicleController m = Machine(plain, Far, 0f);
            for (int i = 0; i < 200; i++) Tick(m, 1f);
            Assert.That(At(m).y, Is.GreaterThan(Far.y + 10f));
        }

        // =============================================================================================
        //  THE DATA
        // =============================================================================================

        /// <summary>Every machine you sit astride stops at walls and publishes the box to do it with.</summary>
        [Test]
        public void EveryRideStopsAtWalls_AndTheWorkFleetIsUnchanged()
        {
            int rides = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { "Assets/_Project/Data" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def.Mesh == null) continue;
                Assert.AreEqual(def.Mesh.IsSaddle, def.StopsAtWalls, def.Id);
                if (!def.StopsAtWalls) continue;
                rides++;
                Assert.IsTrue(def.Mesh.HasCollider, $"{def.Id} publishes no solid box");
                Assert.That(def.WallStopDegrees, Is.InRange(5f, 90f), def.Id);
                float narrow = def.Mesh.ColliderMaxMeters.x - def.Mesh.ColliderMinMeters.x;
                Assert.That(def.SolidCornerMeters, Is.InRange(0f, narrow * 0.49f), $"{def.Id}: her corners eat her whole nose");
            }
            Assert.AreEqual(Rides.Length, rides);
        }
    }
}
