using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class LandHabitTests
    {
#pragma warning disable CS0649
        [Serializable] class Vectors { public string species; public Hash[] hash; public Sample[] schedule; public Run[] react; }
        [Serializable] class Hash
        {
            public int seed;
            public string place, spot;
            public long bucket;
            public uint salt, placeHash, spotHash, hash;
        }
        [Serializable] class Sample { public Input @in; public Output @out; }
        [Serializable] class Input
        {
            public int seed, dayIndex, season;
            public double totalSeconds, flowSeconds, wind, sea01;
            public string place, slot;
        }
        [Serializable] class Output
        {
            public double x, y;
            public bool present;
            public int heading, frame;
            public string state, moment, coat;
        }
        [Serializable] class Run { public string name; public bool onPath, vehicle; public double dt, windScale; public Step[] steps; }
        [Serializable] class Step { public string phase; public double distance, speed, seconds, calm, settle; }
#pragma warning restore CS0649

        const string Root = "Assets/Tests/EditMode/Fixtures/LandAnimals/";
        static T Read<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText(Root + file + ".json"));

        [TestCase("red_fox")]
        [TestCase("snowshoe_hare")]
        public void MatchesKit(string animal)
        {
            // JsonUtility needs named fields for the six columns of each mixed-type steps array.
            string source = File.ReadAllText(Root + animal + ".json");
            var vectors = JsonUtility.FromJson<Vectors>(Regex.Replace(source,
                @"\[([-\d.]+),([-\d.]+),(""[a-z]+""),([\d.]+),([\d.]+),([\d.]+)\]",
                @"{""distance"":$1,""speed"":$2,""phase"":$3,""seconds"":$4,""calm"":$5,""settle"":$6}"));
            var habits = Read<LandHabits>(animal + "_habits");
            Assert.AreEqual(5, vectors.hash.Length);
            foreach (var h in vectors.hash)
            {
                Assert.AreEqual(h.placeHash, SealHash.Id(h.place));
                Assert.AreEqual(h.spotHash, SealHash.Id(h.spot));
                Assert.AreEqual(h.hash, (uint)(SealHash.Unit(h.seed, h.placeHash, h.spotHash, h.bucket, h.salt) * 4294967296d));
            }
            var routes = new Dictionary<string, LandRoutes>();
            Assert.AreEqual(280, vectors.schedule.Length);
            foreach (var row in vectors.schedule)
            {
                var i = row.@in;
                var o = row.@out;
                if (!routes.TryGetValue(i.place, out var map))
                    routes[i.place] = map = new LandRoutes(Read<LandRange>(i.place.Substring(4)));
                var schedule = new LandSchedule(habits, map, vectors.species, i.place, i.slot);
                var s = schedule.Schedule(i.seed, i.totalSeconds, i.flowSeconds, i.dayIndex, i.season,
                    new LandWeather { wind = i.wind, sea01 = i.sea01, visibility = 1 });
                string at = i.place + " " + i.totalSeconds;
                Assert.AreEqual(o.present, s.Present, at);
                Assert.AreEqual(o.x, s.At.x, 0.001, at);
                Assert.AreEqual(o.y, s.At.y, 0.001, at);
                Assert.AreEqual(o.heading, s.Heading, at);
                Assert.AreEqual(o.state, s.Motion.state, at);
                Assert.AreEqual(o.frame, s.Frame, at);
                Assert.AreEqual(o.moment ?? "", s.Motion.moment ?? "", at);
                Assert.AreEqual(o.coat, s.Coat, at);
            }
            Assert.AreEqual(8, vectors.react.Length);
            int steps = 0;
            foreach (var run in vectors.react)
            {
                LandMind mind = default;
                foreach (var step in run.steps)
                {
                    steps++;
                    var who = new LandVisitor { Distance = step.distance, ClosingSpeed = step.speed,
                        OnPath = run.onPath, Vehicle = run.vehicle };
                    mind = habits.react.React(mind, who, run.windScale, run.dt);
                    Assert.AreEqual(step.phase, mind.Phase.ToString().ToLowerInvariant(), run.name);
                    Assert.AreEqual(step.seconds, mind.Seconds, run.name);
                    Assert.AreEqual(step.calm, mind.Calm, run.name);
                    Assert.AreEqual(step.settle, mind.Settle, run.name);
                }
            }
            Assert.AreEqual(624, steps);
        }

        // On the island's own data. Without the metres between them the kit puts both on one spot.
        [Test]
        public void TwoAtTheSamePlaceNeverStandOnOneSpot()
        {
            foreach (var place in Resources.Load<LandAnimalLibrary>("LandAnimals").Places)
            {
                var routes = new LandRoutes(place.Range);
                var pair = place.Range.slots.Select(s =>
                    new LandSchedule(place.Species.Habits, routes, place.Species.Id, place.Id, s)).ToArray();
                int both = 0, together = 0;
                for (int seed = 1; seed <= 6; seed++)
                for (int second = 0; second < 56 * 1800; second++)
                {
                    int day = second / 1800;
                    LandSample Ask(int i) => pair[i].Schedule(seed, second, second, day, 1 + day / 28, new LandWeather { visibility = 1 });
                    var a = Ask(0);
                    if (!a.Present) continue;
                    var b = Ask(1);
                    if (!b.Present) continue;
                    both++;
                    if (a.Motion.v == 0 && b.Motion.v == 0 && a.At.Distance(b.At) < .4) together++;
                }
                Debug.Log($"LAND CHECK {place.Id} both out {both} s, standing on one spot {together} s");
                Assert.Greater(both, 100000);
                Assert.Zero(together, place.Id);
            }
        }

        [TestCase(true, LandPhase.Walk)]
        [TestCase(false, LandPhase.Alert)]
        public void OwnerCanChooseHowLongToToleratePathTraffic(bool leave, LandPhase expected)
        {
            var k = Read<LandHabits>("red_fox_habits").react;
            var visitor = new LandVisitor { Distance = 8, ClosingSpeed = 3, OnPath = true };
            var s = k.React(default, visitor, 1, .1, leave);
            Assert.AreEqual(LandPhase.Alert, s.Phase);
            s = k.React(s, visitor, 1, k.alertSeconds, leave);
            Assert.AreEqual(expected, s.Phase);
            visitor.ClosingSpeed = 5.5;
            Assert.AreEqual(LandPhase.Flee, k.React(s, visitor, 1, .1, leave).Phase);
            visitor.Distance = 4;
            visitor.ClosingSpeed = 0;
            Assert.AreEqual(LandPhase.Walk, k.React(s, visitor, 1, .1, leave).Phase);
        }

        [Test]
        public void WindAndArrivalChangeTheEscape()
        {
            var k = Read<LandHabits>("red_fox_habits").react;
            Assert.AreEqual(k.upwind, k.WindScale(new LandPoint(2, 0), new LandPoint(4, 0)));
            Assert.AreEqual(k.downwind, k.WindScale(new LandPoint(2, 0), new LandPoint(-4, 0)));
            var who = new LandVisitor { Distance = 3, Home = true };
            Assert.AreEqual(LandPhase.Hidden, k.React(default, who, 1, .1).Phase);
            var s = new LandMind { Phase = LandPhase.Flee, Arrived = true };
            Assert.AreEqual(LandPhase.Hidden, k.React(s, who, 1, .1).Phase);
            var map = new LandRoutes(Read<LandRange>("stp_barren_fox"));
            var escape = map.CoverFor(new LandPoint(34, 67), new LandPoint(34, 64), k.leave);
            Assert.AreEqual("den", escape.Points[^1].key);
            Assert.AreEqual(2.2, escape.Metres, 1e-6);
        }

        [Test]
        public void TheWayBackKeepsToTheProvenLegs()
        {
            var range = Read<LandRange>("stp_barren_fox");
            var map = new LandRoutes(range);
            foreach (var goal in range.nodes)
            foreach (var leg in range.legs)
            {
                var a = range.nodes[range.Index(leg.a)];
                var at = a.Towards(range.nodes[range.Index(leg.b)], .3);
                double metres = map.Toward(at, goal, out var next), walked = 0;
                for (int i = 0; i < 2000 && at.Distance(goal) > 1e-6; i++)
                {
                    double step = System.Math.Min(.2, at.Distance(next));
                    at = at.Towards(next, step / at.Distance(next));
                    walked += step;
                    Assert.LessOrEqual(range.legs.Min(l => at.FromSegment(range.nodes[range.Index(l.a)],
                        range.nodes[range.Index(l.b)])), 1e-6, goal.key);
                    map.Toward(at, goal, out next);
                }
                Assert.AreEqual(metres, walked, 1e-6, leg.a + "-" + leg.b + " to " + goal.key);
            }
        }
    }
}
