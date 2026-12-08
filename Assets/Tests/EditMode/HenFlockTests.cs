using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The island hens: their day is a pure function of (world seed, hen id, flow seconds, hour), they never
    /// leave the run's walkable rectangle, they never jump, they roost at night and walk to the pop hole
    /// first, and the rectangle keeps every hen between the run's front wire and the henhouse in sort order.
    /// </summary>
    public class HenFlockTests
    {
        private const double SecondsPerHour = GameConfig.DefaultSecondsPerDay / 24.0;

        private static HenFlockDef Flock()
        {
            var flock = AssetDatabase.LoadAssetAtPath<HenFlockDef>(StPetersIslandYardBuilder.FlockPath);
            Assert.IsNotNull(flock, StPetersIslandYardBuilder.FlockPath);
            return flock;
        }

        private static float HourAt(double flow, float startHour) =>
            (float)((startHour + flow / SecondsPerHour) % 24.0);

        private static IEnumerable<uint> Seeds(HenFlockDef flock)
        {
            foreach (int world in new[] { 0, 1, 77, 123456, -9 })
                foreach (HenEntry hen in flock.Hens)
                    yield return HenSchedule.SeedFor(world, flock.Id, hen.Id);
        }

        [Test]
        public void TheFlockAsset_IsWellFormed()
        {
            HenFlockDef flock = Flock();
            Assert.IsNull(flock.Problem(), flock.Problem());
            Assert.AreEqual("henflock.st_peters_ginny", flock.Id);
            Assert.AreEqual(StPetersIslandYardBuilder.RegionId, flock.RegionId);
            Assert.AreEqual(4, flock.Hens.Length, "four hens");
            var plumages = new HashSet<string>();
            foreach (HenEntry hen in flock.Hens)
            {
                Assert.IsTrue(plumages.Add(hen.Plumage), "one of each plumage");
                // Row 2 (east) column 6 is the first walk frame, cut from the right cell of her sheet.
                Assert.AreEqual("hen_walk_0_d2", hen.Cells[2 * HenSchedule.SheetColumns + 6].name);
                Assert.AreEqual("hen_stand_1_d0", hen.Cells[1].name);
            }
        }

        [Test]
        public void ThePose_IsPure_AndHensDiffer()
        {
            HenFlockDef flock = Flock();
            HenTuning k = flock.ToTuning();
            uint a = HenSchedule.SeedFor(42, flock.Id, flock.Hens[0].Id);
            uint b = HenSchedule.SeedFor(42, flock.Id, flock.Hens[1].Id);
            Assert.AreEqual(a, HenSchedule.SeedFor(42, flock.Id, flock.Hens[0].Id), "the seed is stable");
            Assert.AreNotEqual(a, b);
            Assert.AreNotEqual(a, HenSchedule.SeedFor(43, flock.Id, flock.Hens[0].Id), "the world seed matters");
            int differ = 0;
            for (double t = 0; t < 600; t += 7.3)
            {
                float hour = HourAt(t, 10f);
                HenPose p1 = HenSchedule.PoseAt(k, a, t, hour, SecondsPerHour);
                HenPose p2 = HenSchedule.PoseAt(k, a, t, hour, SecondsPerHour);
                Assert.AreEqual(p1.Local, p2.Local);
                Assert.AreEqual(p1.Cell, p2.Cell);
                Assert.AreEqual(p1.Visible, p2.Visible);
                if (HenSchedule.PoseAt(k, b, t, hour, SecondsPerHour).Local != p1.Local) differ++;
            }
            Assert.Greater(differ, 50, "two hens do not walk in step");
        }

        [Test]
        public void Hens_StayInTheRun_AndNeverJump()
        {
            HenFlockDef flock = Flock();
            HenTuning k = flock.ToTuning();
            Rect r = flock.Walkable;
            const double dt = 0.1, eps = 1e-3;
            double maxStep = k.WalkUnitsPerSecond * dt + eps;
            var clips = new HashSet<HenClip>();
            foreach (uint seed in Seeds(flock))
            {
                bool wasVisible = false;
                Vector2 last = default;
                for (double t = 0; t < GameConfig.DefaultSecondsPerDay * 1.25; t += dt)
                {
                    HenPose p = HenSchedule.PoseAt(k, seed, t, HourAt(t, 4f), SecondsPerHour);
                    if (p.Visible)
                    {
                        Assert.IsTrue(p.Local.x >= r.xMin - eps && p.Local.x <= r.xMax + eps
                                      && p.Local.y >= r.yMin - eps && p.Local.y <= r.yMax + eps,
                            $"seed {seed} t {t}: {p.Local} outside {r}");
                        Assert.That(p.Cell, Is.InRange(0, HenSchedule.CellsPerSheet - 1));
                        if (wasVisible)
                            Assert.LessOrEqual((p.Local - last).magnitude, maxStep, $"seed {seed} jumped at t {t}");
                        clips.Add(p.Clip);
                        last = p.Local;
                    }
                    wasVisible = p.Visible;
                }
            }
            CollectionAssert.AreEquivalent(new[] { HenClip.Stand, HenClip.Peck, HenClip.Walk }, clips, "she stands, pecks and walks");
        }

        [Test]
        public void Hens_RoostAtNight_AfterWalkingToThePopHole()
        {
            HenFlockDef flock = Flock();
            HenTuning k = flock.ToTuning();
            foreach (uint seed in Seeds(flock))
            {
                float roost = HenSchedule.RoostHourOf(k, seed), wake = HenSchedule.WakeHourOf(k, seed);
                Assert.That(roost, Is.InRange(flock.RoostHour, flock.RoostHour + flock.StaggerHours));
                Assert.That(wake, Is.InRange(flock.WakeHour, flock.WakeHour + flock.StaggerHours));
                foreach (float hour in new[] { 23f, 0.5f, 3f, flock.WakeHour - 0.1f })
                    Assert.IsFalse(HenSchedule.PoseAt(k, seed, 1000 + hour, hour, SecondsPerHour).Visible, $"in at {hour}");
                Assert.IsTrue(HenSchedule.PoseAt(k, seed, 1000, 12f, SecondsPerHour).Visible, "out at noon");
                foreach (double flow in new[] { 50.0, 777.7, 4321.0 })
                {
                    HenPose p = HenSchedule.PoseAt(k, seed, flow, roost - 0.05f, SecondsPerHour);
                    Assert.IsTrue(p.Visible);
                    Assert.AreEqual(flock.PopHole.x, p.Local.x, 1e-4f, "at the ramp foot just before going in");
                    Assert.AreEqual(flock.PopHole.y, p.Local.y, 1e-4f);
                    Assert.AreNotEqual(HenClip.Walk, p.Clip);
                }
            }
        }

        [Test]
        public void TheWalkableBand_SortsBetweenTheFrontWireAndTheHenhouse()
        {
            HenFlockDef flock = Flock();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersIslandYardBuilder.HenYardPrefab);
            Assert.IsNotNull(prefab);
            Assert.AreSame(flock, prefab.GetComponent<HenRun>().Flock, "the hen yard draws this flock");
            float Line(string child)
            {
                Transform t = prefab.transform.Find(child);
                Assert.IsNotNull(t, child);
                Assert.IsNotNull(t.GetComponent<PolygonCollider2D>(), child + " has a footprint");
                return t.localPosition.y + t.GetComponent<YSortSprite>().SortPivotYOffset;
            }
            float front = Line("RunFront"), back = Line("RunBack"), coop = Line("Henhouse");
            // Checked at the placed site, where the sort orders really round.
            float y0 = StPetersIslandYardBuilder.HenhouseAt.y;
            int Order(float localY) => HenRun.OrderFor(y0 + localY);
            Assert.Less(Order(flock.Walkable.yMin), Order(front), "every hen draws behind the front wire");
            Assert.Greater(Order(flock.Walkable.yMax), Order(coop), "every hen draws in front of the henhouse");
            Assert.Greater(Order(flock.Walkable.yMax), Order(back), "and in front of the back wire");
            Assert.AreEqual(Order(0f),
                YSortSprite.OrderFor(y0, SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling),
                "the hens use the island's Y-sort mapping");
        }
    }
}
