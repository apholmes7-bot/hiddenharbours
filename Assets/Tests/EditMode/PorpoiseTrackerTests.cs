using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using static HiddenHarbours.Tests.EditMode.PorpoiseScheduleTests;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>What reaches the screen, frame by frame: nobody jumps, starts again or is cut short,
    /// whatever the frame rate, the wind and the dory do.</summary>
    public class PorpoiseTrackerTests
    {
        const int Seed = 12345;
        const double Frame = 1d / 60;

        // The island's own wind, as its scene carries it.
        static readonly WindProfile Wind = new WindProfile
        {
            PrevailingDirectionDeg = 45, DirectionWanderDeg = 35, MeanStrength = 3, StrengthVariability = 1.3f,
            GustStrength = 1.2f, GustVeerDeg = 10, ChangeHours = 6, GustChangeHours = .4f, CalmMaxStrength = 5.7f
        };

        static SwimTracker Tracker(SwimPlaceDef place, Func<double, double> sea)
            => new SwimTracker(place, Config, Tide, sea, _ => -6, _ => false);

        static SwimHull Dory(SwimPoint at, SwimPoint bow)
            => new SwimHull { Centre = at, Bow = bow, HalfLength = 2.25, HalfBeam = .8 };

        [Test]
        public void AChangeOfWindNeverCutsARollShortNorStartsOneInTheMiddle()
        {
            var place = Crowded;
            var config = Config;
            double hour = config.SecondsPerDay / 24.0;
            Func<double, double> sea = t => WeatherModel.SeaState01(WeatherModel.SampleWind(t, Seed, hour, Wind).magnitude);
            Func<double, double> tide = Tide;
            var route = new SwimRoute(place, config);
            var poses = new SwimPose[3];
            int rolls = 0, calledOff = 0;
            foreach (var group in place.Groups)
            {
                var before = new SwimPose[3];
                for (double t = 3 * hour; t < 7 * config.SecondsPerDay; t += .1)
                {
                    int n = route.Sample(Seed, group, t, t, tide(t), sea, tide, poses);
                    for (int i = 0; i < n; i++)
                    {
                        SwimPose p = poses[i], b = before[i];
                        before[i] = p;
                        if (!p.Present || p.Mark < 0) continue;
                        if (b.Present && b.Mark == p.Mark)
                            Assert.AreEqual(b.Surface, p.Surface, $"{group.Id} animal {i} changed its mind at {t:F2}");
                        else if (p.Surface) rolls++;
                        else calledOff++;
                    }
                }
            }
            Assert.Greater(rolls, 300);
            Assert.Greater(calledOff, 50, "the week must hold wind enough to matter");
        }

        // How often they come is decided: one group, one lap in three. That is about three visits a day
        // to a boat lying off the Whelps, and every day of the first week has one.
        [Test]
        public void EveryDayOfTheFirstWeekBringsAFewVisits()
        {
            var place = Place;
            var config = Config;
            Assert.AreEqual(1, place.Groups.Length);
            Assert.AreEqual(1f / 3, place.LapShare, 1e-6f);
            double hour = config.SecondsPerDay / 24.0;
            Func<double, double> sea = t => WeatherModel.SeaState01(WeatherModel.SampleWind(t, Seed, hour, Wind).magnitude);
            Func<double, double> tide = Tide;
            var route = new SwimRoute(place, config);
            var poses = new SwimPose[3];
            var visits = new int[7];
            for (int day = 0; day < 7; day++)
            {
                double last = double.NegativeInfinity;
                for (double t = (24 * day + 5) * hour; t < (24 * day + 20) * hour; t += .125)
                {
                    int n = route.Sample(Seed, place.Groups[0], t, t, tide(t), sea, tide, poses);
                    for (int i = 0; i < n; i++)
                    {
                        SwimPose p = poses[i];
                        // The two marks inside the storm wall are shut all this week.
                        if (!p.Present || !p.Moment || !string.IsNullOrEmpty(place.Marks[p.Mark].StandsWhileFlag)) continue;
                        if (Math.Abs(p.Position.X - 245) > 12.5 || Math.Abs(p.Position.Y + 66) > 7.03) continue;
                        if (t - last > 12) visits[day]++;
                        last = t;
                    }
                }
            }
            string week = string.Join(" ", visits);
            TestContext.WriteLine($"Visits by day: {week}");
            int all = 0;
            foreach (int count in visits)
            {
                Assert.Positive(count, week);
                all += count;
            }
            Assert.That(all, Is.InRange(18, 30), week);
        }

        [TestCase(60, 0)]
        [TestCase(20, 0)]
        [TestCase(60, .7)]
        [TestCase(60, 3)]
        public void NobodyJumpsWhenADoryRowsThroughThem(int rate, double stall)
        {
            var place = Crowded;
            var animal = place.Species;
            // The outer animal of a group does 3.7 m/s round the tightest bend of its timetable.
            const double top = 3.8;
            int frights = 0, stalls = 0, returns = 0;
            for (int start = 300; start < 1500; start += 35)
            {
                var tracker = Tracker(place, Still);
                var row = SwimPoint.Forward(start);
                var boats = new[] { Dory(new SwimPoint(245, -66) - row * 40, row) };
                var last = new SwimPose[tracker.Count];
                var seen = new bool[tracker.Count];
                var mode = new SwimMode[tracker.Count];
                bool stalled = false;
                for (double t = start; t < start + 90;)
                {
                    double dt = 1d / rate;
                    for (int i = 0; i < tracker.Count && stall > 0 && !stalled; i++)
                        if (tracker.Mode(i) == SwimMode.Under) { dt = stall; stalled = true; stalls++; }
                    t += dt;
                    bool rowing = t < start + 40;
                    if (rowing) boats[0].Centre += row * (2 * dt);
                    boats[0].Velocity = rowing ? row * 2 : default;
                    if (t > start + dt) Assert.IsTrue(tracker.Continues(t, t));
                    tracker.Advance(Seed, t, t, boats, 1);
                    for (int i = 0; i < tracker.Count; i++)
                    {
                        bool here = tracker.TryGet(i, out SwimPose p);
                        if (mode[i] == SwimMode.Calm && tracker.Mode(i) != SwimMode.Calm) frights++;
                        if (mode[i] == SwimMode.Return && tracker.Mode(i) == SwimMode.Calm) returns++;
                        mode[i] = tracker.Mode(i);
                        if (here && seen[i])
                        {
                            Assert.LessOrEqual((p.Position - last[i].Position).Length, top * dt + .001,
                                $"animal {i} at {t:F2}, {mode[i]}");
                            if (!p.Surface && !last[i].Surface)
                                Assert.LessOrEqual(Math.Abs(p.Depth - last[i].Depth), 1.5 * animal.SinkSpeed * dt + .05,
                                    $"depth of animal {i} at {t:F2}, {mode[i]}");
                        }
                        seen[i] = here;
                        last[i] = p;
                    }
                }
            }
            Assert.Greater(frights, 10);
            Assert.Greater(returns, 10);
            if (stall > 0) Assert.Greater(stalls, 5);
        }

        [Test]
        public void ALongGapForgetsAndAShortOneDoesNot()
        {
            var tracker = Tracker(Crowded, Still);
            Assert.IsFalse(tracker.Continues(750, 750));
            tracker.Advance(Seed, 750, 750, null, 0);
            Assert.IsTrue(tracker.Continues(753, 753));
            Assert.IsTrue(tracker.Continues(753, 750), "a held hour");
            Assert.IsFalse(tracker.Continues(749, 749));
            Assert.IsFalse(tracker.Continues(750, 750 + Config.SecondsPerDay));
        }

        [Test]
        public void NoRiseBeginsBesideAParkedDory()
        {
            var place = Crowded;
            var animal = place.Species;
            var route = new SwimRoute(place, Config);
            var poses = new SwimPose[3];
            double t = 750;
            do route.Sample(Seed, place.Groups[0], t += Frame, t, Tide(t), Still, Tide, poses);
            while (!poses[0].Moment);
            var tracker = Tracker(place, Still);
            var boats = new[] { Dory(poses[0].Position, poses[0].Position.Unit) };
            int under = 0;
            for (t -= 5; t < 760 + place.Seconds; t += Frame)
            {
                tracker.Advance(Seed, t, t, boats, 1);
                for (int i = 0; i < tracker.Count; i++)
                {
                    if (!tracker.TryGet(i, out SwimPose p) || boats[0].Outline(p.Position) > animal.Clearance) continue;
                    Assert.IsFalse(p.Surface, $"animal {i} at {t:F2}");
                    under++;
                }
            }
            Assert.Positive(under, "they do swim by beneath her");
        }

        [Test]
        public void ASinglePassComesOutOfTheDeepAndGoesBackIntoIt()
        {
            var place = UnityEngine.Object.Instantiate(Crowded);
            try
            {
                place.LapShare = 1f / 3;
                var tracker = Tracker(place, Still);
                var last = new double[tracker.Count];
                int ends = 0;
                for (double t = 300; t < 1500; t += Frame)
                {
                    tracker.Advance(Seed, t, t, null, 0);
                    for (int i = 0; i < last.Length; i++)
                    {
                        double seen = tracker.TryGet(i, out SwimPose p) ? 1 - p.Faint : 0;
                        if (t > 300) Assert.AreEqual(last[i], seen, .01, $"animal {i} at {t:F2}");
                        if (seen > 0 != last[i] > 0) ends++;
                        last[i] = seen;
                    }
                }
                Assert.Greater(ends, 3);
            }
            finally { UnityEngine.Object.DestroyImmediate(place); }
        }

        // The two marks inside the storm wall are shut all the first week, and always in the demo.
        [Test]
        public void AShutMarkIsSwumPastUnderWaterAndNobodyBlinks()
        {
            var place = Crowded;
            var animal = place.Species;
            bool Shut(int mark) => mark >= 0 && !string.IsNullOrEmpty(place.Marks[mark].StandsWhileFlag);
            var tracker = new SwimTracker(place, Config, _ => 1, Still, _ => -6, Shut);
            var last = new SwimPose[tracker.Count];
            var seen = new bool[tracker.Count];
            int passes = 0;
            for (double t = 750; t < 750 + 2 * place.Seconds; t += Frame)
            {
                tracker.Advance(Seed, t, t, null, 0);
                for (int i = 0; i < tracker.Count; i++)
                {
                    bool here = tracker.TryGet(i, out SwimPose p);
                    if (seen[i] && last[i].Faint < .01)
                        Assert.IsTrue(here, $"animal {i} blinked out at {t:F2}, {last[i].Depth:F2} m down");
                    if (here && !seen[i] && t > 750)
                        Assert.Greater(p.Faint, .9, $"animal {i} popped up at {t:F2}");
                    if (here && Shut(p.Mark))
                    {
                        Assert.IsFalse(p.Surface || p.Moment, $"animal {i} rose at a shut mark at {t:F2}");
                        if (seen[i] && last[i].Mark != p.Mark) passes++;
                    }
                    if (here && seen[i] && !p.Surface && !last[i].Surface)
                        Assert.LessOrEqual(Math.Abs(p.Depth - last[i].Depth), 1.5 * animal.SinkSpeed * Frame + .05,
                            $"depth of animal {i} at {t:F2}");
                    seen[i] = here;
                    last[i] = p;
                }
            }
            Assert.GreaterOrEqual(passes, 8, "they must swim past the shut marks");
        }

        // Every roll of a morning and an afternoon with no boat about.
        static List<(int animal, double at, SwimPoint from, double heading)> Rolls(SwimPlaceDef place)
        {
            var watch = Tracker(place, Still);
            var starts = new List<(int animal, double at, SwimPoint from, double heading)>();
            var up = new bool[watch.Count];
            for (double t = 300; t < 1500; t += Frame)
            {
                watch.Advance(Seed, t, t, null, 0);
                for (int i = 0; i < up.Length; i++)
                {
                    bool rolls = watch.TryGet(i, out SwimPose p) && p.Surface;
                    if (rolls && !up[i] && t > 310) starts.Add((i, t, p.Position, p.Heading));
                    up[i] = rolls;
                }
            }
            Assert.Greater(starts.Count, 50);
            return starts;
        }

        // She lies still when the rise is judged, and sets off while the back is out.
        [Test]
        public void ADorySettingOffDuringARollDoesNotCutItShort()
        {
            var place = Crowded;
            var animal = place.Species;
            foreach (var roll in Rolls(place))
            {
                // Near enough for a second look to call the rise off, too far to frighten anybody at once.
                var bow = SwimPoint.Forward(roll.heading) * -1;
                var boats = new[] { Dory(roll.from - bow * 22.5, bow) };
                var tracker = Tracker(place, Still);
                var last = default(SwimPose);
                int frames = 0;
                for (double t = roll.at - 2; t < roll.at + 1.7; t += Frame)
                {
                    if (last.Surface) boats[0].Velocity = bow * 3;
                    boats[0].Centre += boats[0].Velocity * Frame;
                    tracker.Advance(Seed, t, t, boats, 1);
                    Assert.IsTrue(tracker.TryGet(roll.animal, out SwimPose p));
                    if (last.Surface && !p.Surface)
                        Assert.IsTrue(last.Frame == animal.Clip(last.Stroke).Depth.Length - 1 || last.Depth > animal.Sunk,
                            $"animal {roll.animal} cut off at {t:F2}, frame {last.Frame}, {last.Depth:F2} m down, {tracker.Mode(roll.animal)}");
                    if (p.Surface) frames++;
                    last = p;
                }
                Assert.Greater(frames, 60, $"animal {roll.animal} rolled at {roll.at:F2}");
            }
        }

        // She lies seven metres off a rise, then rows at it. The fright comes on the half second, and the
        // roll is several frames further on than it was the half second before.
        [Test]
        public void AFrightenedAnimalSinksOnFromThePictureInView()
        {
            var place = Crowded;
            int frights = 0, sinks = 0, turn = 0;
            foreach (var roll in Rolls(place))
                for (double wait = 0; wait < 1.5; wait += .3)
                {
                    var row = SwimPoint.Forward(2.4 * turn++);
                    var boats = new[] { Dory(roll.from - row * 9.25, row) };
                    var tracker = Tracker(place, Still);
                    var last = new SwimPose[tracker.Count];
                    var mode = new SwimMode[tracker.Count];
                    var seen = new bool[tracker.Count];
                    double speed = 0;
                    for (double t = roll.at - 1; t < roll.at + 5; t += Frame)
                    {
                        if (t > roll.at + wait) speed = Math.Min(1.5, speed + .8 * Frame);
                        boats[0].Velocity = row * speed;
                        boats[0].Centre += boats[0].Velocity * Frame;
                        tracker.Advance(Seed, t, t, boats, 1);
                        for (int i = 0; i < tracker.Count; i++)
                        {
                            bool here = tracker.TryGet(i, out SwimPose p);
                            if (here && seen[i])
                            {
                                string who = $"animal {i} at {t:F2}, {last[i].Stroke} {last[i].Frame} to {p.Stroke} {p.Frame}";
                                if (p.Surface && last[i].Surface) Assert.GreaterOrEqual(p.Frame, last[i].Frame, who);
                                else if (p.Surface) Assert.Zero(p.Frame, "no roll begins in the middle: " + who);
                                if (mode[i] == SwimMode.Calm && tracker.Mode(i) != SwimMode.Calm)
                                {
                                    frights++;
                                    if (p.Surface) sinks++;
                                }
                            }
                            mode[i] = tracker.Mode(i);
                            seen[i] = here;
                            last[i] = p;
                        }
                    }
                }
            Assert.Greater(frights, 100);
            Assert.Greater(sinks, 50, "caught in the roll");
        }

        [Test]
        public void EveryMomentRoundTheStartOfALapHasAnAnswer()
        {
            var place = Crowded;
            var route = new SwimRoute(place, Config);
            var poses = new SwimPose[3];
            foreach (var group in place.Groups)
                for (int lap = 3; lap < 1000; lap++)
                {
                    long at = BitConverter.DoubleToInt64Bits((lap - group.Phase) * place.Seconds);
                    // The clock can stand on any of the few numbers either side of it.
                    for (int step = -8; step <= 8; step++)
                    {
                        double t = BitConverter.Int64BitsToDouble(at + step);
                        Assert.DoesNotThrow(() => route.Sample(Seed, group, t, t, 1, Still, Tide, poses), $"lap {lap}, step {step}");
                        Assert.AreEqual(place.Species.Deep, poses[0].Depth, 1e-6, $"lap {lap}, step {step}");
                    }
                }
        }
        [Test]
        public void TenThousandFramesMakeNoGarbage()
        {
            var tracker = Tracker(Crowded, Still);
            var boats = new[] { Dory(new SwimPoint(245, -66), new SwimPoint(0, 1)) };
            void Run(double from)
            {
                for (int i = 0; i < 10000; i++) tracker.Advance(Seed, from + i * Frame, from + i * Frame, boats, 1);
            }
            Run(300);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Run(300 + 10000 * Frame);
            Assert.Zero(GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}