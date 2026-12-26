using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A driven vehicle stays wholly inside its region, through the production tick, on ground with no water and no walls.</summary>
    public class VehicleRegionEdgeTests
    {
        const float Dt = 0.02f, Hair = 0.002f;
        static readonly Rect Yard = Rect.MinMaxRect(3960f, -3030f, 4040f, -2970f);
        static readonly string[] Machines = { NineMileCreekTruckPark.Modern3500DefPath, StPetersMachines.QuadDefPath };
        readonly List<Object> _spawned = new();

        [SetUp] public void SetUp() => GameServices.Reset();
        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            GameServices.Reset();
        }

        VehicleController Machine(string path, Vector2 at, float turn, bool kept = true)
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
            Assert.That(def, Is.Not.Null, path);
            var go = new GameObject(def.name) { hideFlags = HideFlags.DontSave };
            _spawned.Add(go);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var machine = go.AddComponent<VehicleController>();
            machine.SetVehicle(def);
            if (kept) machine.KeepInside(Yard);
            Physics2D.SyncTransforms();
            return machine;
        }

        static void Tick(VehicleController m, float throttle, float steer = 0f)
        {
            m.Throttle = throttle; m.SteerDemand = steer; m.Brake = false;
            m.StepPhysics(Dt);
            var body = m.GetComponent<Rigidbody2D>();
            Vector2 arm = body.worldCenterOfMass - body.position;
            Quaternion turned = Quaternion.Euler(0f, 0f, body.angularVelocity * Dt);
            Vector2 at = body.position + body.linearVelocity * Dt + arm - (Vector2)(turned * arm);
            float turn = body.rotation + body.angularVelocity * Dt;
            m.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
            body.position = at; body.rotation = turn;
        }

        static float Out(VehicleController m, Rect inside)
        {
            var outline = new Vector2[VehicleFootprint.CornerCount];
            VehicleFootprint.Write(m.Vehicle.Mesh.ColliderMinMeters, m.Vehicle.Mesh.ColliderMaxMeters, 0f, m.transform.up, outline);
            float worst = float.NegativeInfinity;
            foreach (Vector2 p in outline)
            {
                Vector2 q = p + (Vector2)m.transform.position;
                worst = Mathf.Max(worst, inside.xMin - q.x, q.x - inside.xMax, inside.yMin - q.y, q.y - inside.yMax);
            }
            return worst;
        }

        [Test]
        public void NoseOn_SheBrakesToAStop_StaysInside_AndBacksAway(
            [ValueSource(nameof(Machines))] string path, [Values(0f, 90f, 180f, 270f)] float turn)
        {
            var m = Machine(path, Yard.center, turn);
            float hardest = 0f, before = 0f, fastest = 0f;
            for (int i = 0; i < 1500; i++)
            {
                Tick(m, 1f);
                hardest = Mathf.Max(hardest, before - m.SpeedMetersPerSecond);
                before = m.SpeedMetersPerSecond;
                fastest = Mathf.Max(fastest, before);
                Assert.That(Out(m, Yard), Is.LessThan(Hair), "over the edge on tick " + i);
            }
            Assert.That(fastest, Is.GreaterThan(3f), "premise: she got going");
            Assert.That(Out(m, Yard), Is.GreaterThan(-0.3f), "she comes right up to it");
            Assert.That(m.SpeedMetersPerSecond, Is.LessThan(0.3f));
            Assert.That(hardest, Is.LessThan(m.Envelope.BrakingMetersPerSecondSquared * Dt * 2f + 0.05f), "a soft stop");
            Assert.That(Mathf.DeltaAngle(m.GetComponent<Rigidbody2D>().rotation, turn), Is.EqualTo(0f).Within(0.01f), "no spin");
            Vector2 stood = m.transform.position;
            for (int i = 0; i < 150; i++) Tick(m, -1f);
            Assert.That(Vector2.Distance(stood, m.transform.position), Is.GreaterThan(1.5f), "she backs away");
        }

        [Test]
        public void AlongTheEdge_WithTheWheelOver_NoCornerSwingsOut_AndSheStillTurns(
            [ValueSource(nameof(Machines))] string path, [Values(-1f, 1f)] float steer)
        {
            var m = Machine(path, new Vector2(Yard.xMin + 4f, Yard.center.y - 10f), 0f);
            float turned = 0f, was = 0f;
            for (int i = 0; i < 900; i++)
            {
                Tick(m, i % 300 < 200 ? 0.6f : -0.6f, steer);
                float now = m.GetComponent<Rigidbody2D>().rotation;
                turned += Mathf.Abs(Mathf.DeltaAngle(was, now)); was = now;
                Assert.That(Out(m, Yard), Is.LessThan(Hair), "a corner over the edge on tick " + i);
            }
            Assert.That(turned, Is.GreaterThan(60f));
        }

        [Test]
        public void AtAShallowSlant_SheSlidesAlong([ValueSource(nameof(Machines))] string path)
        {
            var m = Machine(path, new Vector2(Yard.xMin + 5f, Yard.yMin + 8f), 8f);
            for (int i = 0; i < 300; i++) { Tick(m, 0.5f); Assert.That(Out(m, Yard), Is.LessThan(Hair)); }
            Assert.That(m.transform.position.y, Is.GreaterThan(Yard.yMin + 14f), "stuck on the edge");
        }

        [Test]
        public void PutOutside_SheIsBroughtBackInside_AtRest([Values(4f, 60f)] float beyond)
        {
            var m = Machine(Machines[0], new Vector2(Yard.xMin - beyond, Yard.center.y), 90f);
            Tick(m, 0f);
            Assert.That(Out(m, Yard), Is.LessThan(Hair));
            Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f));
            Assert.That(m.transform.position.y, Is.EqualTo(Yard.center.y).Within(0.01f));
            Vector2 stood = m.transform.position;
            for (int i = 0; i < 150; i++) Tick(m, -1f);
            Assert.That(m.transform.position.x, Is.GreaterThan(stood.x + 1.5f), "she drives off inward");
        }

        [Test]
        public void PutBackWhereABuildingStands_SheIsStoodBesideIt()
        {
            var wall = new GameObject("building") { hideFlags = HideFlags.DontSave };
            _spawned.Add(wall);
            wall.transform.position = new Vector2(Yard.xMin + 5f, Yard.center.y);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(12f, 9f);
            var m = Machine(Machines[0], new Vector2(Yard.xMin - 4f, Yard.center.y), 90f);
            Tick(m, 0f);
            Assert.That(Out(m, Yard), Is.LessThan(Hair));
            Physics2D.SyncTransforms();
            var mesh = m.Vehicle.Mesh;
            Vector2 middle = m.transform.TransformPoint((mesh.ColliderMinMeters + mesh.ColliderMaxMeters) * 0.5f);
            Assert.That(wall.GetComponent<Collider2D>().OverlapPoint(middle), Is.False, "she stands in the building");
            Assert.That(Mathf.Abs(m.transform.position.y - Yard.center.y), Is.InRange(5f, 9f), "the nearest clear place");
        }

        [Test]
        public void PutBackWhereAnotherVehicleStands_SheIsStoodBesideIt()
        {
            var other = Machine(Machines[0], new Vector2(Yard.xMin + 5f, Yard.center.y), 90f, kept: false);
            other.gameObject.hideFlags = HideFlags.None;   // as in a region: a search does not see what is not saved
            var m = Machine(Machines[0], new Vector2(Yard.xMin - 4f, Yard.center.y), 90f);
            Tick(m, 0f);
            Assert.That(Out(m, Yard), Is.LessThan(Hair));
            float wide = (m.Vehicle.Mesh.ColliderMaxMeters.x - m.Vehicle.Mesh.ColliderMinMeters.x) * IsoGround.GroundDepthScale;
            Assert.That(Mathf.Abs(m.transform.position.y - other.transform.position.y), Is.InRange(wide, wide + 2f), "the nearest clear place, not on the other");
        }

        [Test]
        public void BackingUp_ABallTrailerIsHeldAtTheEdgeToo()
        {
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var m = Machine(Machines[0], Yard.center, 0f);
            var go = new GameObject("ball trailer") { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            _spawned.Add(go);
            var trailer = go.AddComponent<BallTrailer>();
            var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>("Assets/_Project/Data/Vehicles/Meshes/trailer_utility_shortVehicleMesh.asset");
            typeof(BallTrailer).GetField("_body", Any).SetValue(trailer, mesh);
            var hitch = m.gameObject.AddComponent<BallHitch>();
            typeof(BallHitch).GetProperty("Trailer").SetValue(hitch, trailer);
            typeof(VehicleController).GetProperty("Ball", Any).SetValue(m, hitch);
            object envelope = typeof(VehicleController).GetProperty("Envelope", Any).GetValue(m);
            float Cap(float tailFromTheSide)
            {
                float back = -mesh.ColliderMinMeters.y * IsoGround.GroundDepthScale;
                go.transform.position = new Vector2(Yard.center.x, Yard.yMin + back + tailFromTheSide);
                return (float)typeof(VehicleController).GetMethod("TowedCap", Any).Invoke(m, new[] { envelope });
            }
            Assert.That(Cap(20f), Is.GreaterThan(1f), "far from it she backs freely");
            Assert.That(Cap(0.05f), Is.LessThan(1f).And.LessThan(Cap(2f)), "slower as the tail comes near");
            Assert.That(Cap(-0.5f), Is.EqualTo(0f), "and no further");
        }

        [Test]
        public void BackingUp_WhatSheTowsStopsAtTheEdge_AndSheMayAlwaysPullAhead()
        {
            var m = Machine(Machines[0], Yard.center, 0f);
            var trailer = new GameObject("trailer") { hideFlags = HideFlags.DontSave };
            _spawned.Add(trailer);
            var body = trailer.AddComponent<TowedBody>();
            body.Configure(AssetDatabase.LoadAssetAtPath<VehicleMeshDef>("Assets/_Project/Data/Vehicles/Meshes/TrailerReefer53VehicleMesh.asset"));
            float behind = 16f, worst = float.NegativeInfinity;
            void Follow()
            {
                trailer.transform.SetPositionAndRotation(m.transform.position - m.transform.up * behind, m.transform.rotation);
                m.SetTow(body.Kingpin, body);
            }
            Follow();
            var outline = new Vector2[VehicleFootprint.CornerCount];
            for (int i = 0; i < 1500; i++)
            {
                Tick(m, -1f);
                Follow();
                VehicleFootprint.Write(body.Mesh.ColliderMinMeters, body.Mesh.ColliderMaxMeters, 0f, trailer.transform.up, outline);
                foreach (Vector2 corner in outline) worst = Mathf.Max(worst, Yard.yMin - corner.y - trailer.transform.position.y);
            }
            Assert.That(worst, Is.InRange(-0.6f, 0.1f), "her tail comes to the side and stops there");
            float stood = m.transform.position.y;
            for (int i = 0; i < 200; i++) { Tick(m, 1f); Follow(); }
            Assert.That(m.transform.position.y, Is.GreaterThan(stood + 1.5f), "she pulls it away again");
        }

        [Test]
        public void LeftAtSpeed_SheIsHeldUntilSheRests_AndOneNobodyDrivesIsNeverHeld()
        {
            var m = Machine(Machines[0], new Vector2(Yard.xMin + 12f, Yard.center.y), 90f);
            for (int i = 0; i < 60; i++) Tick(m, 1f);
            Assert.That(m.SpeedMetersPerSecond, Is.GreaterThan(1f), "premise: rolling");
            m.LetGo();
            for (int i = 0; i < 1500; i++) { Tick(m, 0f); Assert.That(Out(m, Yard), Is.LessThan(Hair)); }
            Assert.That(m.SpeedMetersPerSecond, Is.EqualTo(0f));
            Assert.That(m.IsKeptInside, Is.False);

            var free = Machine(Machines[0], new Vector2(Yard.xMin - 30f, Yard.center.y), 90f, kept: false);
            Vector2 at = free.transform.position;
            for (int i = 0; i < 20; i++) Tick(free, 0f);
            Assert.That((Vector2)free.transform.position, Is.EqualTo(at), "a parked or carried one is left where she is");
        }

        [Test]
        public void EveryEdgeIsShutToAVehicle_ShortOfItByTheDriversRoom()
        {
            var frame = WorldMap.LoadShipped().BuildFrame();
            foreach (RegionFrame region in frame.Regions)
            {
                Assert.That(RegionDriveBounds.TryGet(frame, region.RegionId, out Rect open), Is.True);
                Rect r = region.LocalRect;
                float room = GameServices.VehicleRegionEdgeMetres;
                Assert.That(open.xMin - r.xMin, Is.EqualTo(room).Within(0.001f), region.RegionId);
                Assert.That(r.xMax - open.xMax, Is.EqualTo(room).Within(0.001f), region.RegionId);
                Assert.That(open.yMin - r.yMin, Is.EqualTo(room).Within(0.001f), region.RegionId);
                Assert.That(r.yMax - open.yMax, Is.EqualTo(room).Within(0.001f), region.RegionId);
            }
            Assert.That(RegionDriveBounds.TryGet(frame, "region.nowhere", out _), Is.False);
        }
    }
}
