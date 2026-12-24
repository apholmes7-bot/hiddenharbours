using System;
using HiddenHarbours.Art;
using HiddenHarbours.Environment;
using NUnit.Framework;
using static HiddenHarbours.Tests.EditMode.PorpoiseScheduleTests;

namespace HiddenHarbours.Tests.EditMode
{
    public class PorpoiseAvoidanceTests
    {
        static SwimPoint Point(double[] p) => new SwimPoint(p[0], p[1]);
        static double Flat(SwimPoint _) => -6;

        [Test]
        public void AllThreeRecordedApproaches()
        {
            var p = Crowded;
            var route = new SwimRoute(p, Config);
            var rows = new SwimPose[3];
            int total = 0;
            foreach (var run in Recorded.reactions)
            {
                var memory = new SwimAvoidance();
                var h = run.hull;
                var boats = new[] { new SwimHull { Bow = Point(h.bow), Velocity = Point(h.velocity),
                    HalfBeam = h.halfBeam, HalfLength = h.halfLength } };
                foreach (var step in run.steps)
                {
                    double t = step.t;
                    route.Sample(1887, p.Groups[0], t, t, Tide(t), _ => .1, Tide, rows);
                    boats[0].Centre = Point(step.hull);
                    memory.Step(p, 0, rows[0], boats, 1, run.dt, Tide(t), Flat);
                    Check(step, memory.Pose, t);
                    Assert.AreEqual(step.mode, memory.Mode.ToString().ToLowerInvariant());
                    Assert.AreEqual(step.hold, memory.Hold);
                    total++;
                }
            }
            Assert.AreEqual(480, total);
        }

        [Test]
        public void ZeroLengthMatchesMovingGullEnvelope()
        {
            var tuning = GullFlushTuning.Default;
            var gull = new GullHullThreat { BowX = .6, BowY = .8, HalfLength = 2.25, HalfBeam = .8 };
            var boat = new SwimHull { Bow = new SwimPoint(.6, .8), HalfLength = 2.25, HalfBeam = .8 };
            foreach (double speed in new[] { .2, 2, 5, 10 })
            {
                boat.Velocity = new SwimPoint(0, speed);
                gull.VelocityY = speed;
                for (double x = -5.1; x < 6; x += .4)
                    for (double y = -4.1; y < 40; y += .5)
                    {
                        var point = new SwimPoint(x, y);
                        Assert.AreEqual(GullFlush.DistanceToOutline(gull, x, y), boat.Outline(point), 1e-9);
                        bool expected = GullFlush.Threatens(gull, x, y, tuning, 0, 1, 1, out double angle);
                        Assert.AreEqual(expected, boat.Threatens(point, 0, 1, 1, 0, out double got, out _));
                        if (expected) Assert.AreEqual(angle, got, 1e-6);
                    }
            }
            Assert.Zero(SwimHull.Movement(new SwimPoint(100, 0), .5, Place.Species.JumpSpeed).Length);
        }

        [TestCase(1.5, 1)]
        [TestCase(2, 1)]
        [TestCase(4, 1)]
        [TestCase(2, 2)]
        public void TwoMinutePursuit(double speed, int count)
        {
            var p = Crowded;
            var route = new SwimRoute(p, Config);
            var poses = new SwimPose[3];
            var memory = new SwimAvoidance();
            var boats = new SwimHull[count];
            double least = double.PositiveInfinity;
            bool fled = false;
            // Start far enough back to see at least one exposed frame before the dive.
            const double start = 780;
            for (double t = start; t < start + 120; t += .5)
            {
                route.Sample(1887, p.Groups[0], t, t, Tide(t), Still, Tide, poses);
                for (int i = 0; i < count; i++)
                {
                    ref SwimHull h = ref boats[i];
                    if (t == start)
                    {
                        h.Centre = poses[0].Position + new SwimPoint(i == 0 ? 45 : -45, 0);
                        h.HalfLength = 2.25;
                        h.HalfBeam = .8;
                    }
                    h.Bow = ((t == start ? poses[0] : memory.Pose).Position - h.Centre).Unit;
                    h.Velocity = h.Bow * speed;
                    h.Centre += h.Velocity * .5;
                }
                memory.Step(p, 0, poses[0], boats, count, .5, Tide(t), Flat);
                fled |= memory.Shy > 0;
                if (memory.Pose.Moment)
                    foreach (var h in boats) least = Math.Min(least, h.Outline(memory.Pose.Position));
            }
            Assert.IsTrue(fled);
            Assert.IsFalse(double.IsInfinity(least), "Pursuit must include a visible back");
            Assert.Greater(least, 4.5);
            TestContext.WriteLine($"Minimum visible clearance {least:F2} m");
        }

        [Test]
        public void ParkedHullHoldsWholeRollDown()
        {
            var pose = new SwimPose { Stroke = SwimStroke.Roll, Present = true, Moment = true, Left = 1, Run = 1 };
            var boat = new SwimHull { Bow = new SwimPoint(0, 1), HalfLength = 2.25, HalfBeam = .8 };
            var memory = new SwimAvoidance();
            memory.Step(Place, 0, pose, new[] { boat }, 1, .5, 0, Flat);
            memory.Step(Place, 0, pose, null, 0, .5, 0, Flat);
            Assert.IsTrue(memory.Hold);
            Assert.IsFalse(memory.Pose.Surface);
        }
    }
}
