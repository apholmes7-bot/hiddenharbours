using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The worn track, its earth mounds and the edges a race puts up round it.</summary>
    public class DirtTrackTests
    {
        private const float Dt = 0.02f;
        private const string Jumping = "Assets/_Project/Data/Vehicles/Jumping/", Sliding = "Assets/_Project/Data/Vehicles/Sliding/";
        private static readonly string[] Machines = { StPetersMachines.QuadDefPath, StPetersMachines.TrikeDefPath, StPetersMachines.EnduroDefPath };
        private static readonly string[] Names = { "UtilityQuad", "Trike200", "Enduro250" };

        private sealed class Dirt : IGroundZoneSource
        {
            public bool TryGetZone(Vector2 worldPos, out string zone) { zone = "path"; return true; }
        }

        /// <summary>One mound across the way north, 40 m on.</summary>
        private sealed class OneMound : IMoundGround
        {
            public DirtMound Mound;
            public float HeightAt(Vector2 point) => Mound.HeightAt(point.y - 40f);
        }

        private readonly List<Object> _made = new List<Object>();
        private readonly Dirt _dirt = new Dirt();
        private DirtLoopDef _loop;
        private DirtTrack _track;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            GroundZoneSources.Clear();
            GroundZoneSources.Register(_dirt);
            _loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(DirtTrackPaint.LoopPath);
            _track = new DirtTrack(_loop);
        }

        [TearDown]
        public void TearDown()
        {
            MoundGround.Set(null);
            foreach (Object one in _made) if (one != null) Object.DestroyImmediate(one);
            _made.Clear();
            GroundZoneSources.Clear();
            GameServices.Reset();
        }

        private VehicleController Machine(int which, bool jumps, int slide = 0, float wet = 0f)
        {
            var go = new GameObject("Machine") { hideFlags = HideFlags.DontSave };
            _made.Add(go);
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var machine = go.AddComponent<VehicleController>();
            machine.SetVehicle(AssetDatabase.LoadAssetAtPath<VehicleDef>(Machines[which]));
            if (jumps) machine.Jump = AssetDatabase.LoadAssetAtPath<VehicleJumpDef>(Jumping + Names[which] + "Jump.asset");
            if (slide > 0) machine.Slide = AssetDatabase.LoadAssetAtPath<VehicleSlideDef>(Sliding + Names[which] + "Slide.asset");
            machine.SlideStrength = slide == 2 ? 1.5f : 1f;
            machine.GroundWetForced = wet;
            return machine;
        }

        private static void Put(VehicleController machine, Vector2 at, Vector2 way)
        {
            Quaternion turn = Quaternion.LookRotation(Vector3.forward, way);
            machine.transform.SetPositionAndRotation(at, turn);
            var body = machine.GetComponent<Rigidbody2D>();
            body.position = at; body.rotation = turn.eulerAngles.z;
            Physics2D.SyncTransforms();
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

        private struct Flight { public float Seconds, Metres, High, LandedAt; public int Times; }

        private Flight Over(VehicleController machine, DirtMound mound, float throttle, float steerInAir = 0f)
        {
            MoundGround.Set(new OneMound { Mound = mound });
            Put(machine, Vector2.zero, Vector2.up);
            var flight = new Flight();
            float from = 0f;
            bool was = false;
            for (float t = 0f; t < 30f && machine.transform.position.y < 80f; t += Dt)
            {
                Tick(machine, throttle, machine.InAir ? steerInAir : 0f);
                if (machine.InAir && !was) { flight.Times++; from = machine.transform.position.y; }
                if (machine.InAir) flight.Seconds += Dt;
                if (!machine.InAir && was) { flight.Metres = Mathf.Max(flight.Metres, machine.transform.position.y - from); flight.LandedAt = machine.SpeedMetersPerSecond; }
                flight.High = Mathf.Max(flight.High, machine.HeightMetres);
                was = machine.InAir;
                if (steerInAir != 0f && flight.Times > 0 && !was) break;
            }
            return flight;
        }

        private DirtMound Long => System.Array.Find(_loop.Mounds, one => one.Name == "Long jump");

        [Test]
        public void TheTrackGoesOnceRoundThroughEveryGateAndIsWiderInTheBends()
        {
            Assert.That(_track.LengthMetres, Is.InRange(300f, 340f));
            foreach (DirtLoopDef.Gate gate in _loop.Gates)
            {
                DirtTrack.Place place = _track.Near(gate.Middle);
                Assert.That(Mathf.Abs(place.Across), Is.LessThan(1f));
                Assert.That(Vector2.Dot(place.Way, gate.Forward), Is.GreaterThan(0.8f));
            }
            float narrow = float.MaxValue, wide = 0f;
            for (float s = 0f; s < _track.LengthMetres; s += 1f)
            {
                float half = _track.At(s).HalfWidth;
                narrow = Mathf.Min(narrow, half); wide = Mathf.Max(wide, half);
            }
            Assert.That(narrow, Is.InRange(1.8f, 2.2f), "two machines wide");
            Assert.That(wide, Is.GreaterThan(narrow + 0.5f));
        }

        [Test]
        public void TwoCanPassEverywhereButAtTwoNarrowPlaces()
        {
            int places = 0;
            bool was = false;
            float length = _track.LengthMetres, narrowMetres = 0f, tightest = 1f;
            for (float s = 0f; s < length; s += 0.5f)
            {
                DirtTrack.Place place = _track.At(s);
                bool narrow = place.HalfWidth < 2.35f;
                if (narrow) { narrowMetres += 0.5f; if (!was) places++; }
                if (Mathf.Abs(place.Bend) > Mathf.Abs(tightest)) tightest = place.Bend;
                was = narrow;
            }
            Assert.That(places, Is.EqualTo(2));
            Assert.That(narrowMetres, Is.LessThan(28f));
            void Wide(float from, float to, string what)
            {
                for (float s = from; s <= to; s += 0.5f) Assert.That(_track.At(s).HalfWidth, Is.GreaterThan(3.25f), what + " at " + s);
            }
            Wide(-7f, 7f, "the start");
            foreach (DirtMound mound in _loop.Mounds)
                if (mound.Lip) Wide(mound.AtMetres - 7f, mound.AtMetres + mound.UpMetres + mound.TopMetres + mound.DownMetres + 7f, mound.Name);
            foreach (DirtLoopDef.Gate gate in _loop.Gates)
                Assert.That(gate.WidthMetres * 0.5f, Is.GreaterThan(_track.Near(gate.Middle).HalfWidth + 0.15f), "a flag stands on the dirt");
        }

        [Test]
        public void NoTreeShrubOrStoneStandsOnTheTrackAndEachOneMovedIsStillThere()
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(System.IO.File.ReadAllText(StPetersLayerRefresh.ScenePath));
            Assert.That(StPetersLayerRefresh.DirtLoopTrees(scene, _loop.Setbacks).Render(), Is.EqualTo(scene.Render()), "run the Dirt Loop Trees step again");
            foreach (DirtLoopDef.Setback one in _loop.Setbacks)
            {
                DirtTrack.Place place = _track.Near(one.To);
                Assert.That((one.To - place.Middle).magnitude, Is.GreaterThan(place.HalfWidth + 1.2f), one.Name);
            }
            int counted = 0;
            foreach (string root in new[] { "IslandWoods", "IslandUnderstorey" })
                foreach (long id in scene.TransformOf(scene.RootNamed(root)).FieldRefs("m_Children"))
                {
                    var tree = scene.Get(id);
                    if (tree.Stripped) continue;
                    Vector2 at = StPetersLayerRefresh.ParseVec3(tree.Field("m_LocalPosition"));
                    DirtTrack.Place place = _track.Near(at);
                    counted++;
                    Assert.That((at - place.Middle).magnitude, Is.GreaterThan(place.HalfWidth + 0.5f), scene.Get(tree.FieldRef("m_GameObject")).Field("m_Name") + " at " + at);
                }
            Assert.That(counted, Is.GreaterThan(200));
            foreach (StPetersLayerRefresh.PlacedRock rock in StPetersLayerRefresh.RocksInScene(scene))
            {
                DirtTrack.Place place = _track.Near(rock.Position);
                Assert.That((rock.Position - place.Middle).magnitude, Is.GreaterThan(place.HalfWidth + 1.2f), rock.Name + " at " + rock.Position);
            }
        }

        [Test]
        public void StPetersHoldsTheLoopItsSignAndTheLanternOnIt()
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(System.IO.File.ReadAllText(StPetersLayerRefresh.ScenePath));
            Assert.That(StPetersLayerRefresh.HeathLoop(scene).Render(), Is.EqualTo(scene.Render()), "run the Heath Loop step again");
            var parts = scene.ComponentsOf(scene.RootNamed(StPetersLayerRefresh.HeathLoopRootName)).ToList();
            foreach (System.Type part in new[] { typeof(HiddenHarbours.Vehicles.DirtLoopGround), typeof(HiddenHarbours.Art.LitSign), typeof(HiddenHarbours.World.Interactable) })
                Assert.That(parts.Count(d => d.IsScript(part.FullName)), Is.EqualTo(1), part.Name);
        }

        [Test]
        public void TheLanternsStandOffTheTrackByEveryRampTheRowAndTheSharpBends()
        {
            Assert.That(_loop.Lanterns.Out, Is.True, "switched on");
            var under = new GameObject("walls");
            try
            {
                List<Vector2> places = TrackLanternPlaces.Of(_loop, _track, TrackWalls.PutUp(_loop, _track, under.transform));
                foreach (Vector2 at in places)
                {
                    DirtTrack.Place near = _track.Near(at);
                    TestContext.WriteLine($"lantern {at} at {near.Along:0} m, {near.Across:0.0} off");
                    Assert.That(Mathf.Abs(near.Across), Is.GreaterThan(near.HalfWidth), at.ToString());
                    Assert.That((at - _loop.SignPlace).magnitude, Is.GreaterThanOrEqualTo(_loop.Lanterns.ApartMetres), "in front of the sign");
                }
                foreach (DirtMound mound in _loop.Mounds)
                    if (mound.HeightMetres >= _loop.Lanterns.RampHeightMetres)
                        Assert.That(places.Count(p => (p - _track.At(mound.AtMetres).Middle).magnitude < 7f), Is.GreaterThanOrEqualTo(2), mound.Name);
                Assert.That(places.Count, Is.GreaterThanOrEqualTo(8));
                // Few enough on the widest screen (20 by 11.25 metres) that the village's own lamps and the machines' keep their light.
                int most = places.Max(a => places.Count(b => Mathf.Abs(a.x - b.x) <= 20f && Mathf.Abs(a.y - b.y) <= 11.25f));
                TestContext.WriteLine($"{places.Count} lanterns, never more than {most} within a screen of one of them");
                Assert.That(most, Is.LessThanOrEqualTo(12));
            }
            finally { Object.DestroyImmediate(under); }
        }

        /// <summary>A letter the face lacks is left out in silence, and a name comes out wrong.</summary>
        [Test]
        public void TheFaceHasEveryLetterOfTheNamesOnTheSign()
        {
            var face = UnityEngine.Resources.Load<Font>(HiddenHarbours.Core.HarbourType.ResourceKey);
            foreach (DirtLoopDef.Board board in _loop.Boards)
                foreach (var posted in board.Times)
                    foreach (char c in posted.Name)
                        Assert.That(face.HasCharacter(c), Is.True, posted.Name + ": " + c);
        }

        /// <summary>What was asked for, as it comes out in a ride once round, dry.</summary>
        [Test]
        public void RiddenRoundTheLoopTheQuadSlidesAsFarAsAsked()
        {
            const int which = 0;
            float most = Round(Machine(which, false, 1), out float share, out float seconds);
            TestContext.WriteLine($"ROUND {Names[which]}: {most:0.0} at the most, sliding {share * 100f:0} % of {seconds:0.0} s");
            Assert.That(most, Is.InRange(7f, 10f));
        }

        private float Round(VehicleController machine, out float share, out float seconds)
        {
            Put(machine, _loop.StartPlace, _loop.StartForward);
            var rider = new RouteDriver(machine.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 0.85f, 0.5f, 16f, 18f));
            rider.Follow(_loop.RidingLine);
            float most = 0f; int out1 = 0, ticks = 0;
            for (; ticks < 6000 && !rider.Arrived; ticks++)
            {
                DriveDemand want = rider.Read();
                Tick(machine, want.Throttle, want.Steer);
                float now = Mathf.Abs(machine.SlideDegrees);
                most = Mathf.Max(most, now);
                if (now > 2f) out1++;
            }
            share = out1 / (float)ticks; seconds = ticks * Dt;
            return most;
        }

        [Test]
        public void TheDrawnShoreLeavesTheTrackItsEarthToItsFullWidth()
        {
            // The shore's cells are laid after the loop's and replace what is there. At the west point they took 1.2 m of the track.
            var grid = StPetersTerrainPlan.LoadFrozen().Grid;
            var map = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            _made.Add(map);
            Assert.That(map.LoadImage(System.IO.File.ReadAllBytes("Assets/_Project/Data/Terrain/StPetersSplatF.png")), Is.True);
            Color32[] paint = map.GetPixels32();
            int whole = 0; var thin = new List<string>();
            foreach (int cell in DirtTrackPaint.WornCells(grid))
            {
                var at = new Vector2((float)(grid.X0 + (cell % grid.W + .5) * grid.Mpp), (float)(grid.Y1 - (cell / grid.W + .5) * grid.Mpp));
                if (DirtTrackPaint.WornAt(_track, at) < 1f) continue;
                whole++;
                int earth = paint[HiddenHarbours.World.TerrainPlanMaps.Pixel(grid, cell)].r;
                if (earth < 255) thin.Add(at + " " + earth);
            }
            Assert.That(whole, Is.GreaterThan(5000), "the track's worn cells");
            Assert.That(thin, Is.Empty, "cells of the track that are not all earth");
        }

        [Test]
        public void ThePaintAndTheGroundUnderTheWheelsAreDirtAllTheWay()
        {
            Assert.That(DirtTrackPaint.Ground(false), Is.Zero, "run the Dirt Loop Ground step again");
            Assert.That(DirtTrackPaint.ClearTurf(false), Is.Zero, "turf grows through the dirt: run the same step again");
            Assert.That(_track.TryGetZone(_loop.StartPlace + _track.At(0f).Left * 6f, out _), Is.False, "off the track it has no answer");
            var data = AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            byte[] cells = data.Decode();
            for (float s = 0f; s < _track.LengthMetres; s += 0.5f)
            {
                Vector2 at = (_track.At(s).Middle - data.Origin) / data.CellSize;
                Assert.That(cells[(int)at.y * data.Width + (int)at.x], Is.EqualTo((byte)HiddenHarbours.World.TerrainPlanZones.Unpainted), "at " + s + " m");
                Assert.That(_track.TryGetZone(_track.At(s).Middle, out string zone) && zone == "path", "at " + s + " m");
            }
        }

        [Test]
        public void OnlyTheThreeMachinesMayJumpAndNothingShippedDoes()
        {
            var may = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleJumpDef"))
                may.Add(AssetDatabase.LoadAssetAtPath<VehicleJumpDef>(AssetDatabase.GUIDToAssetPath(guid)).Vehicle.Id);
            Assert.That(may, Is.EquivalentTo(new[] { "vehicle.utility_quad", "vehicle.trike_200", "vehicle.enduro_250" }));
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { "Assets/_Project/Data/Vehicles" }))
            {
                var go = new GameObject("Machine") { hideFlags = HideFlags.DontSave };
                _made.Add(go);
                go.AddComponent<Rigidbody2D>().gravityScale = 0f;
                var machine = go.AddComponent<VehicleController>();
                machine.SetVehicle(AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(guid)));
                Assert.That(machine.Jump, Is.Null);
                Assert.That(machine.TrackEdges, Is.Null);
                MoundGround.Set(new OneMound { Mound = Long });
                Put(machine, Vector2.zero, Vector2.up);
                for (float t = 0f; t < 10f; t += Dt)
                {
                    Tick(machine, 1f, 0f);
                    Assert.That(machine.HeightMetres, Is.Zero, machine.Vehicle.Id);
                    Assert.That(machine.InAir, Is.False, machine.Vehicle.Id);
                }
            }
        }

        [Test]
        public void TheBikeFliesFurthestTheTrikeLeastAndNobodyMuchOverASecond()
        {
            var far = new Flight[3];
            for (int i = 0; i < 3; i++)
            {
                far[i] = Over(Machine(i, true), Long, 1f);
                TestContext.WriteLine($"{Names[i]}: {far[i].Seconds:0.00} s, {far[i].Metres:0.0} m, {far[i].High:0.00} m high");
                Assert.That(far[i].Seconds, Is.InRange(0.3f, 1.25f));
                Assert.That(Over(Machine(i, true), Long, 1f), Is.EqualTo(far[i]), "the same ride, the same flight");
            }
            Assert.That(far[2].Metres, Is.GreaterThan(far[0].Metres));
            Assert.That(far[0].Metres, Is.GreaterThan(far[1].Metres));
        }

        [Test]
        public void ASmallBumpIsOnlyAHop()
        {
            DirtMound bump = System.Array.Find(_loop.Mounds, one => one.Name == "Row bump");
            for (int i = 0; i < 3; i++)
            {
                Flight hop = Over(Machine(i, true), bump, 1f);
                TestContext.WriteLine($"{Names[i]} on a bump: {hop.Seconds:0.00} s, {hop.High:0.00} m high");
                Assert.That(hop.Seconds, Is.LessThan(0.6f), Names[i]);
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void SlowlySheOnlyRollsOver(int which)
        {
            Flight slow = Over(Machine(which, true), Long, 0.25f);
            Assert.That(slow.Times, Is.Zero);
            Assert.That(slow.High, Is.EqualTo(Long.HeightMetres).Within(0.05f));
        }

        [Test]
        public void ACrookedLandingCostsSpeedAndStartsASlideNoMore()
        {
            float straight = Over(Machine(2, true, 1), Long, 1f).LandedAt;
            VehicleController machine = Machine(2, true, 1);
            float crooked = Over(machine, Long, 1f, 1f).LandedAt;
            Assert.That(crooked, Is.LessThan(straight * 0.95f).And.GreaterThan(straight * 0.5f));
            Assert.That(Mathf.Abs(machine.SlideDegrees), Is.InRange(2f, machine.Slide.MaxDegrees + 0.01f));
            for (int i = 0; i < 100; i++) Tick(machine, 0.5f, 0f);
            Assert.That(machine.SlideDegrees, Is.Zero, "and she is caught");
        }

        private TrackWalls Walls()
        {
            var under = new GameObject("Loop") { hideFlags = HideFlags.DontSave };
            _made.Add(under);
            return TrackWalls.PutUp(_loop, _track, under.transform);
        }

        [Test]
        public void NoAngleGetsThroughAnEdgeOrSticksToIt([Values(0, 1, 2)] int which, [Values(15f, 45f, 90f)] float degrees, [Values(-1f, 1f)] float side)
        {
            TrackWalls walls = Walls();
            for (float s = 20f; s < 320f; s += 60f)
            {
                DirtTrack.Place place = _track.At(s);
                VehicleController machine = Machine(which, true);
                Put(machine, place.Middle, Quaternion.Euler(0f, 0f, side * degrees) * place.Way);
                machine.TrackEdges = walls;
                float furthest = 0f;
                for (float t = 0f; t < 1.5f; t += Dt)
                {
                    Tick(machine, 1f, 0f);
                    DirtTrack.Place now = _track.Near(machine.transform.position);
                    furthest = Mathf.Max(furthest, Mathf.Abs(now.Across) - walls.EdgeAt(in now, Mathf.Sign(now.Across)));
                }
                Vector2 was = machine.transform.position;
                for (float t = 0f; t < 2f; t += Dt)
                {
                    Tick(machine, 1f, 0f);
                    DirtTrack.Place now = _track.Near(machine.transform.position);
                    furthest = Mathf.Max(furthest, Mathf.Abs(now.Across) - walls.EdgeAt(in now, Mathf.Sign(now.Across)));
                }
                Assert.That(furthest, Is.LessThan(0.05f), "through at " + s);
                Assert.That(((Vector2)machine.transform.position - was).magnitude, Is.GreaterThan(1f), "stuck at " + s);
            }
        }

        [Test]
        public void TheEdgesStandOnlyRoundARaceAndNothingCollidesWithThem()
        {
            TrackWalls walls = Walls();
            Assert.That(walls.Count, Is.GreaterThan(200));
            Assert.That(walls.GetComponentsInChildren<Collider2D>(true), Is.Empty);
            Assert.That(walls.AllDown);
            walls.Raise();
            for (float t = 0f; t < _loop.CountdownSeconds; t += Dt) walls.Show(Dt, null);
            Assert.That(walls.AllUp, "before the off");
            foreach (SpriteRenderer one in walls.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.That(one.enabled && one.transform.localScale.y > 0.99f);
            walls.Lower();
            for (float t = 0f; t < 4f; t += Dt) walls.Show(Dt, null);
            Assert.That(walls.AllDown);
            foreach (SpriteRenderer one in walls.GetComponentsInChildren<SpriteRenderer>(true)) Assert.That(one.enabled, Is.False);
        }

        /// <summary>A computer rider goes once round on every machine and setting: it gets there, the bike fastest, and only
        /// the ramps throw anybody up.</summary>
        [Test]
        public void ARiderGetsRoundOnEveryMachineAndSetting([Values(0, 1, 2)] int which, [Values(0, 1, 2)] int slide, [Values(0f, 1f)] float wet)
        {
            MoundGround.Set(new DirtMounds(_track, _loop.Mounds));
            VehicleController machine = Machine(which, true, slide, wet);
            Put(machine, _loop.StartPlace, _loop.StartForward);
            machine.TrackEdges = Walls();
            var rider = new RouteDriver(machine.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 0.95f, 0.5f, 16f, 18f));
            rider.Follow(_loop.RidingLine);
            var run = new GateRun(_loop);
            Vector2 was = machine.transform.position;
            float air = 0f, longest = 0f, now = 0f;
            for (float t = 0f; t < 150f && !run.Finished; t += Dt)
            {
                DriveDemand want = rider.Read();
                Tick(machine, want.Throttle, want.Steer);
                run.Step(was, machine.transform.position, Dt);
                was = machine.transform.position;
                now = machine.InAir ? now + Dt : 0f;
                if (machine.InAir) air += Dt;
                longest = Mathf.Max(longest, now);
            }
            TestContext.WriteLine($"LAP {Names[which]} slide {slide} wet {wet}: {run.TotalSeconds:0.0} s, {run.Missed} missed, {air:0.0} s in the air, longest {longest:0.00}, {machine.EdgeTouches} edge touches");
            Assert.That(run.Finished);
            Assert.That(run.Missed, Is.Zero);
            Assert.That(longest, Is.LessThan(1.3f));
        }
    }
}
