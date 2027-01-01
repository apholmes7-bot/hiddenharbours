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
    /// <summary>The rider's pose on the quad, the trike and the dirt bike: every figure a player can wear has the clips, the
    /// right one is chosen, and from one drawn frame to the next nothing of the rider jumps.</summary>
    public class RiderPoseTests
    {
        private const float Dt = 1f / 60f;
        private static readonly string[] Rides = { "ride_bike", "ride_trike", "ride_quad" };
        private static readonly Vector2 Hardest = new Vector2(3f, 5f);

        private static CharacterSkinDef[] PlayerSkins() => CharacterBuilderDef.LoadShipped().Builds.Select(b => b.Visual.Skin).ToArray();

        private static RiderPose Sat(string ride)
        {
            var pose = new RiderPose();
            pose.Mount(ride, 0);
            return pose;
        }

        private static void Hold(RiderPose pose, RideNow now, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) pose.Step(now, Hardest, Dt);
        }

        [Test]
        public void EveryFigureAPlayerCanWear_RidesAllThree()
        {
            CharacterSkinDef[] skins = PlayerSkins();
            Assert.That(skins, Has.Length.GreaterThanOrEqualTo(10));
            foreach (CharacterSkinDef skin in skins)
                foreach (string ride in Rides)
                {
                    Assert.IsTrue(RiderPose.CarriedBy(skin, ride, out int on), $"{skin.Id} cannot ride: {ride}");
                    Assert.That(on, Is.InRange(24, 40));
                    Assert.That(skin.ReachPx, Is.EqualTo(CharacterSkinPose.MeasureReach(skin)), skin.Id);
                }
        }

        [Test]
        public void TheThreeMachines_NameTheirRiders_AndNoOtherDoes()
        {
            var named = new Dictionary<string, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { "Assets/_Project/Data/Vehicles" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (!string.IsNullOrEmpty(def.RideClips)) named[def.Id] = def.RideClips;
                Assert.That(def.LeanMostDegrees > 0f, Is.EqualTo(def.Id == "vehicle.enduro_250"), def.Id + ": only two wheels lean");
            }
            Assert.That(named, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["vehicle.enduro_250"] = "ride_bike", ["vehicle.trike_200"] = "ride_trike", ["vehicle.utility_quad"] = "ride_quad",
            }));
        }

        [Test]
        public void ASkinWithoutOneOfTheClips_KeepsTheOldPose()
        {
            CharacterSkinDef skin = Object.Instantiate(PlayerSkins()[0]);
            try
            {
                skin.Clips = skin.Clips.Where(c => c.StateKey != "ride_quad_air").ToArray();
                Assert.IsFalse(RiderPose.CarriedBy(skin, "ride_quad", out _));
                Assert.IsTrue(RiderPose.CarriedBy(skin, "ride_bike", out _));
                Assert.IsFalse(RiderPose.CarriedBy(skin, "", out _));
                Assert.IsFalse(RiderPose.CarriedBy(null, "ride_bike", out _));
            }
            finally { Object.DestroyImmediate(skin); }
        }

        [Test]
        public void EachThingSheDoes_HasItsPicture()
        {
            RiderPose pose = Sat("ride_bike");
            Hold(pose, new RideNow(0, 0, 5, 0, 0, false), 1f);
            Assert.That(pose.Key, Is.EqualTo("ride_bike_sit"));
            Hold(pose, new RideNow(1, 0, 5, 0, 0, false), 1f);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_bike_bend", 8)), "full right");
            Hold(pose, new RideNow(-1, 0, 5, 0, 0, false), 1f);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_bike_bend", 0)), "full left");
            Hold(pose, new RideNow(-1, -1, 5, 0, 0, false), 1f);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_bike_slide", 0)));
            Hold(pose, new RideNow(1, 1, 5, 0, 0, false), 1f);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_bike_slide", 9)));
            Hold(pose, new RideNow(0, 0, -1, 0, 0, false), 1f);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_bike_back", 2)), "looks behind");
            Hold(pose, new RideNow(0, 0, 0, 0, 0, false), 1f);
            Assert.That(pose.Key, Is.EqualTo("ride_bike_sit"));
        }

        [Test]
        public void HardOnTheThrottle_LeansForward_AndHardOnTheBrake_Back()
        {
            RiderPose pose = Sat("ride_quad");
            float speed = 0f;
            for (int i = 0; i < 40; i++) pose.Step(new RideNow(0, 0, speed += Hardest.x * Dt, 0, 0, false), Hardest, Dt);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_quad_pace", 3)));
            for (int i = 0; i < 18; i++) pose.Step(new RideNow(0, 0, speed -= Hardest.y * Dt, 0, 0, false), Hardest, Dt);
            Assert.That((pose.Key, pose.Frame), Is.EqualTo(("ride_quad_pace", 0)));
        }

        [Test]
        public void AJump_IsRisenInto_AndTakenInTheKnees()
        {
            RiderPose pose = Sat("ride_trike");
            var seen = new List<int>();
            foreach (RideNow now in Jump(6f)) { pose.Step(now, Hardest, Dt); if (pose.Now == RiderPose.Axis.Air) seen.Add(pose.Frame); }
            Assert.That(seen.Take(3).Max(), Is.LessThanOrEqualTo(1), "from the seat");
            Assert.That(seen, Has.Member(4).And.Member(9), "stood at the lip, down in the knees after");
            Assert.That(pose.Now, Is.EqualTo(RiderPose.Axis.Sit));
        }

        [Test]
        public void BarsHeldBetweenTwoFrames_DoNotTremble()
        {
            RiderPose pose = Sat("ride_quad");
            Hold(pose, new RideNow(0.36f, 0, 5, 0, 0, false), 1f);
            int changes = 0, was = pose.Frame;
            for (int i = 0; i < 300; i++)
            {
                pose.Step(new RideNow(0.375f + 0.03f * (i % 2 == 0 ? 1 : -1), 0, 5, 0, 0, false), Hardest, Dt);
                if (pose.Frame != was) { changes++; was = pose.Frame; }
            }
            Assert.That(changes, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void GettingOff_IsGettingOnBackwards_AndEnds()
        {
            var pose = new RiderPose();
            pose.Mount("ride_bike", 33);
            Assert.IsTrue(pose.GettingOn);
            Hold(pose, default, 33 * 0.04f + 0.1f);
            Assert.IsFalse(pose.GettingOn);
            int was = 99, steps = 0;
            while (pose.StepOff(33, Dt) && steps++ < 200) { Assert.That(pose.Frame, Is.LessThanOrEqualTo(was)); was = pose.Frame; }
            Assert.That(steps, Is.InRange(20, 100));
            Assert.That(pose.Frame, Is.Zero);
            pose.Mount("ride_bike", 0);
            Assert.That(pose.Now, Is.EqualTo(RiderPose.Axis.Sit), "straight back on");
        }

        // A ramp, the lip, the flight, the ground.
        private static IEnumerable<RideNow> Jump(float speed)
        {
            for (float t = 0f; t < 0.4f; t += Dt) yield return new RideNow(0, 0, speed, 1.75f * t, 1.75f * t, false);
            for (float t = 0f; t < 0.5f; t += Dt) yield return new RideNow(0, 0, speed, 0.7f + 1.75f * t - 4.9f * t * t, 0, true);
            for (float t = 0f; t < 1.2f; t += Dt) yield return new RideNow(0, 0, speed, 0, 0, false);
        }

        private static IEnumerable<RideNow> AWildRide()
        {
            var dice = new System.Random(7);
            float speed = 0f;
            for (int part = 0; part < 60; part++)
            {
                if (part % 6 == 5) { foreach (RideNow now in Jump(Mathf.Max(3f, speed))) yield return now; continue; }
                float bars = part % 2 == 0 ? 0f : (float)dice.NextDouble() * 2f - 1f;
                float slide = part % 4 == 3 ? Mathf.Sign(bars) * (float)dice.NextDouble() : 0f, wants = (float)dice.NextDouble() * 9f - 1.5f;
                for (float t = 0f; t < 0.7f; t += Dt)
                {
                    speed = Mathf.MoveTowards(speed, wants, 4f * Dt);
                    yield return new RideNow(bars * Mathf.Min(1f, t * 5f), slide * Mathf.Min(1f, t * 4f), speed, 0, 0, false);
                }
            }
        }

        [TestCaseSource(nameof(Rides))]
        public void InAWildRide_NoHandLeavesTheGrips_AndNothingJumps(string ride)
        {
            const float MostStep = 0.27f, HandsWithin = 0.012f;
            foreach (CharacterSkinDef skin in PlayerSkins())
            {
                int left = skin.IndexOfBone("hand_L"), right = skin.IndexOfBone("hand_R"), hips = skin.IndexOfBone("pelvis"), head = skin.IndexOfBone("head");
                Assert.That(new[] { left, right, hips, head }, Has.None.EqualTo(CharacterSkinDef.NoBone), skin.Id);
                int[] watched = { left, right, hips, head };
                RiderPose pose = Sat(ride);
                var was = new Vector3[skin.BoneCount];
                var now = new Matrix4x4[skin.BoneCount];
                bool first = true;
                (string, int) drawn = default;
                float most = 0f; string at = "";
                foreach (RideNow m in AWildRide())
                {
                    pose.Step(m, Hardest, Dt);
                    if (!first && drawn == (pose.Key, pose.Frame)) continue;
                    Assert.IsTrue(skin.TryGetClip(pose.Key, out CharacterSkinDef.SkinClip clip));
                    Assert.That(pose.Frame, Is.InRange(0, clip.FrameCount - 1), pose.Key);
                    CharacterSkinPose.ComposeWorld(clip, pose.Frame, skin.Bones, now);
                    foreach (int b in watched)
                    {
                        Vector3 p = now[b].GetColumn(3);
                        float step = first ? 0f : (p - was[b]).magnitude;
                        if (step > most) { most = step; at = $"{skin.Bones[b].Id} {drawn} -> {pose.Key} {pose.Frame}"; }
                        was[b] = p;
                    }
                    drawn = (pose.Key, pose.Frame);
                    first = false;
                }
                TestContext.WriteLine($"{ride} {skin.Id}: most {most:0.000} m, {at}");
                Assert.That(most, Is.LessThan(MostStep), $"{skin.Id}: {at}");
            }
        }

        // ---- the lean

        private readonly List<GameObject> _made = new List<GameObject>();
        [TearDown] public void TearDown() { foreach (GameObject go in _made) Object.DestroyImmediate(go); _made.Clear(); GameServices.Reset(); }

        private VehicleController Ridden(string path, float steer)
        {
            GameServices.Reset();
            var go = new GameObject("Machine") { hideFlags = HideFlags.DontSave };
            _made.Add(go);
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var machine = go.AddComponent<VehicleController>();
            machine.SetVehicle(AssetDatabase.LoadAssetAtPath<VehicleDef>(path));
            for (int i = 0; i < 240; i++) { machine.Throttle = 1f; machine.SteerDemand = i < 150 ? 0f : steer; machine.StepPhysics(1f / 50f); }
            return machine;
        }

        [Test]
        public void TheBikeLeansIntoTheBend_AndTheOthersStandUp()
        {
            VehicleController left = Ridden(StPetersMachines.EnduroDefPath, 1f), right = Ridden(StPetersMachines.EnduroDefPath, -1f);
            Assert.That(left.Riding.Bars, Is.LessThan(-0.1f), "left is negative to the rider");
            Assert.That(left.WantedLeanDegrees, Is.InRange(-left.Vehicle.LeanMostDegrees, -4f));
            Assert.That(right.WantedLeanDegrees, Is.EqualTo(-left.WantedLeanDegrees).Within(0.5f));
            Assert.That(Ridden(StPetersMachines.EnduroDefPath, 0f).WantedLeanDegrees, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(Ridden(StPetersMachines.QuadDefPath, 1f).WantedLeanDegrees, Is.Zero);
            Assert.That(Ridden(StPetersMachines.TrikeDefPath, 1f).WantedLeanDegrees, Is.Zero);
        }
    }
}
