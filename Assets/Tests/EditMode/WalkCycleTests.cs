using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;

namespace HiddenHarbours.Tests.EditMode
{
    public class WalkCycleTests
    {
        const float LimitPx = 0.1f;

        static CharacterSkinDef Load(string id) =>
            AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"Assets/_Project/Data/Characters/{id}Iso.asset").Skin;

        // Compare a fixed point on the unrolled print. A point on a boot
        // above the sole travels when the heel comes up, even with zero slip.
        static Vector3 Print(Matrix4x4 boot, float restHeight)
        {
            Vector3 forward = boot.GetColumn(1);
            float pitch = Mathf.Asin(forward.z);
            forward.z = 0f;
            Vector3 p = boot.GetColumn(3);
            p += forward.normalized * ((restHeight + p.z) * Mathf.Tan(pitch / 2f));
            p.z = restHeight;
            return p;
        }

        [TestCase("Fisher", 3f)]
        [TestCase("AuntGinny", 1f)]
        [TestCase("Basil", 0.95f)]
        [TestCase("RoseMacIsaac", 1.2f)]
        public void EachBootHoldsForAFullSupportInEightDirections(string id, float normalSpeed)
        {
            var skin = Load(id);
            var solver = new RowingPoseSolver(skin.Bones);
            var world = new Matrix4x4[skin.BoneCount];
            var cycle = new WalkCycle(skin, solver, world);
            Assert.Positive(cycle.StepMetres);
            Assert.IsTrue(skin.TryGetClip("idle", out var idle));
            CharacterSkinPose.ComposeWorld(idle, 0, skin.Bones, world);
            float rest = world[solver.FootLeft].m23;
            foreach (string mode in new[] { "walk", "slow", "walk_buckets", "twoHandWalk" })
            for (int degrees = 0; degrees < 360; degrees += 45)
            {
                cycle.Reset();
                string state = mode == "slow" ? "walk" : mode;
                float speed = mode == "slow" ? 0.6f : mode == "walk" ? normalSpeed : 0.8f;
                var yaw = Quaternion.AngleAxis(-degrees, Vector3.forward);
                Assert.IsTrue(skin.TryGetClip(state, out var clip));
                Vector3 contact = default;
                int last = -1, supports = 0;
                float worst = 0f;
                for (int tick = 0; tick < 600; ++tick)
                {
                    Vector2 root = (Vector2)(yaw * Vector3.up) * (tick * speed / 60f);
                    int frame = -1;
                    Assert.IsTrue(cycle.Advance(state, clip.FrameCount, root, yaw, tick / 60d, ref frame));
                    bool left = frame < clip.FrameCount / 2;
                    Vector2 screen = new Vector2(root.x, root.y * IsoGround.GroundDepthScale);
                    Vector2 drawn = IsoGround.ToGround(FigurePixelGrid.SnapDrawnRoot(screen, true, 1f / 128));
                    CharacterSkinPose.ComposeWorld(clip, frame, skin.Bones, world);
                    cycle.Solve(solver, world, drawn);
                    // A point forward of the ankle catches a boot pivoting on the spot.
                    var boot = world[left ? solver.FootLeft : solver.FootRight];
                    Vector3 point = (Vector3)drawn + yaw * (skin.SourceRigRevision == "13.0"
                        ? Print(boot, rest) : boot.MultiplyPoint3x4(Vector3.up * 0.1f));
                    if (last >= 0 && left != (last < clip.FrameCount / 2))
                    {
                        if (++supports == 3) break;
                        contact = point;
                    }
                    if (supports > 0)
                        worst = Mathf.Max(worst, Vector3.Distance(point, contact) * FigurePixelGrid.ArtPixelsPerMetre);
                    last = frame;
                }
                Assert.AreEqual(3, supports, $"{mode} {degrees} never completed a stride");
                Assert.Less(worst, LimitPx, $"{id} {mode} {degrees} degrees, art px");
            }
        }

        [TestCase("fisher")]
        [TestCase("nan")]
        [TestCase("boy")]
        public void ClipFeetRetainPitchAndHeightWithFixedPrints(string preset)
        {
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                $"Assets/_Project/Data/Characters/SkinNext/{preset}_rig13.asset");
            var solver = new RowingPoseSolver(skin.Bones);
            var world = new Matrix4x4[skin.BoneCount];
            var cycle = new WalkCycle(skin, solver, world);
            Assert.IsTrue(skin.TryGetClip("idle", out var idle));
            CharacterSkinPose.ComposeWorld(idle, 0, skin.Bones, world);
            float height = world[solver.FootLeft].m23;
            Assert.IsTrue(skin.TryGetClip("walk", out var clip));
            foreach (string state in new[] { "walk", "walkSlow", "walkNod", "hungryWalk", "wornWalk",
                "schoolWalk", "displayCarryWalk", "crewCarryWalk", "crewCarryBack", "skip", "chaseRun",
                "chaseFlee", "carryBucketWalk", "carryParcelWalk" })
            for (int angle = 0; angle < 360; angle += 45)
            {
                cycle.Reset();
                var yaw = Quaternion.AngleAxis(angle, Vector3.forward);
                Vector2 direction = yaw * (state == "crewCarryBack" ? Vector3.down : Vector3.up);
                Vector2 print = default;
                int last = -1;
                for (int tick = 0; tick < 80; tick++)
                {
                    Vector2 root = direction * (tick * cycle.StepMetres / 20f);
                    Vector2 drawn = IsoGround.ToGround(FigurePixelGrid.SnapDrawnRoot(
                        new Vector2(root.x, root.y * IsoGround.GroundDepthScale), true, 1f / 128));
                    // Unshipped names reuse the walk fixture to exercise the distance clock.
                    int f = 0;
                    Assert.IsTrue(cycle.Advance(state, clip.FrameCount, root, yaw, tick / 60d, ref f), state);
                    CharacterSkinPose.ComposeWorld(clip, f, skin.Bones, world);
                    Matrix4x4 l = world[solver.FootLeft], r = world[solver.FootRight];
                    cycle.Solve(solver, world, drawn);
                    void Check(Matrix4x4 before, Matrix4x4 after)
                    {
                        Assert.AreEqual(before.m23, after.m23, .0001f);
                        Assert.AreEqual(before.m21, after.m21, .0001f);
                    }
                    Check(l, world[solver.FootLeft]);
                    Check(r, world[solver.FootRight]);
                    int index = f < clip.FrameCount / 2 ? solver.FootLeft : solver.FootRight;
                    Matrix4x4 boot = world[index];
                    Vector3 forward = boot.GetColumn(1);
                    float pitch = Mathf.Asin(forward.z);
                    forward.z = 0f;
                    Vector3 flat = (Vector3)boot.GetColumn(3) +
                        forward.normalized * ((height + boot.m23) * Mathf.Tan(pitch / 2f));
                    Vector2 point = drawn + (Vector2)(yaw * flat);
                    if (index != last) print = point;
                    Assert.Less(Vector2.Distance(print, point) * FigurePixelGrid.ArtPixelsPerMetre, LimitPx, state);
                    last = index;
                }
            }
        }

        [Test]
        public void ChangingPaceAndClockHaveTheSameFrameAtTheSameDistance()
        {
            var skin = Load("Fisher");
            var solver = new RowingPoseSolver(skin.Bones);
            var world = new Matrix4x4[skin.BoneCount];
            var cycle = new WalkCycle(skin, solver, world);
            int Sample(float steps, double now)
            {
                int frame = -1;
                Assert.IsTrue(cycle.Advance("walk", 8, Vector2.up * (steps * cycle.StepMetres),
                    Quaternion.identity, now, ref frame));
                return frame;
            }
            int start = Sample(0, 0);
            Assert.AreEqual(start, Sample(0, 15));
            int middle = Sample(0.7f, 20);
            Assert.AreNotEqual(start, middle);
            int end = Sample(1.35f, 21);
            cycle.Reset();
            Assert.AreEqual(start, Sample(0, 2));
            Sample(0.15f, 2.1);
            Sample(0.2f, 2.2);
            Assert.AreEqual(middle, Sample(0.7f, 2.3));
            Assert.AreEqual(end, Sample(1.35f, 2.4));
        }

        [Test]
        public void StartTurnAndStopKeepSupportUntilTheSwingFootLands()
        {
            var skin = Load("AuntGinny");
            var solver = new RowingPoseSolver(skin.Bones);
            var world = new Matrix4x4[skin.BoneCount];
            var cycle = new WalkCycle(skin, solver, world);
            skin.TryGetClip("idle", out var idle);
            CharacterSkinPose.ComposeWorld(idle, 0, skin.Bones, world);
            float rest = world[solver.FootLeft].m23;
            Vector3 Foot(int index) => world[index].GetColumn(3);
            Vector3 Sample(string state, Vector2 root, Quaternion yaw, double now)
            {
                skin.TryGetClip(state, out var clip);
                int frame = 0;
                bool active = cycle.Advance(state, clip.FrameCount, root, yaw, now, ref frame);
                CharacterSkinPose.ComposeWorld(clip, frame, skin.Bones, world);
                if (active) cycle.Solve(solver, world, root);
                return (Vector3)root + yaw * (state != "idle" && skin.SourceRigRevision == "13.0"
                    ? Print(world[solver.FootLeft], rest) : Foot(solver.FootLeft));
            }
            var up = Quaternion.identity;
            var east = Quaternion.AngleAxis(-90, Vector3.forward);
            Vector3 start = Sample("idle", Vector2.zero, up, 0);
            float z = Foot(solver.FootRight).z;
            Vector2 p = Vector2.up * (cycle.StepMetres * 0.15f);
            Assert.Less(Vector3.Distance(start, Sample("walk", p, up, 0.05)), 0.001f);
            Assert.Greater(Foot(solver.FootRight).z, z);
            p += Vector2.right * (cycle.StepMetres * 0.1f);
            Assert.Less(Vector3.Distance(start, Sample("walk_buckets", p, east, 0.1)), 0.001f);
            Assert.Less(Vector3.Distance(start, Sample("idle", p, east, 0.2)), 0.001f);
            Assert.Less(Vector3.Distance(start, Sample("idle", p, east, 0.25)), 0.001f);
            Sample("idle", p, east, 0.36);
            Assert.IsTrue(cycle.Settling);
            Vector3 second = Foot(solver.FootRight);
            Assert.Greater(Foot(solver.FootLeft).z, start.z);
            Sample("idle", p, east, 0.5);
            Assert.IsFalse(cycle.Settling);
            Assert.Less(Vector3.Distance(second, Foot(solver.FootRight)), 0.001f);
        }

        [Test]
        public void SolvingRepeatedStepsAllocatesNothing()
        {
            var skin = Load("Basil");
            var solver = new RowingPoseSolver(skin.Bones);
            var world = new Matrix4x4[skin.BoneCount];
            var cycle = new WalkCycle(skin, solver, world);
            skin.TryGetClip("walk", out var clip);
            void Stride()
            {
                for (int tick = 0; tick < 60; ++tick)
                {
                    int frame = 0;
                    Vector2 root = Vector2.up * (tick / 60f);
                    cycle.Advance("walk", clip.FrameCount, root, Quaternion.identity, tick / 60d, ref frame);
                    CharacterSkinPose.ComposeWorld(clip, frame, skin.Bones, world);
                    cycle.Solve(solver, world, root);
                }
            }
            Stride();
            Assert.That(() => { Stride(); }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }
    }
}
