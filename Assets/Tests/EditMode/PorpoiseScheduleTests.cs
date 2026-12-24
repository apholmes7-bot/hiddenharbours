using System;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class PorpoiseScheduleTests
    {
        const string Fixtures = "Assets/Tests/EditMode/Fixtures/";
        // The game's own place, and the same one with two groups on every lap.
        public static SwimPlaceDef Crowded => CrowdedSwim.Place;
        public static SwimPlaceDef Place => Resources.Load<SwimPlaceDef>("SeaMammals/StPetersSwim");
        public static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
        public static readonly Func<double, double> Still = _ => 0;
        public static double Tide(double t) => 2.2 * Math.Cos(2 * Math.PI * (t / 1800 * 24 - 1) / 12.42);
        public static Vectors Recorded => JsonUtility.FromJson<Vectors>(File.ReadAllText(Fixtures + "harbour_porpoise.json"));
        [Serializable] public class Vectors { public Sample[] schedule; public Run[] reactions; }
        [Serializable] public class Sample { public string group; public Stamp time; public Water weather; public Row[] rows; }
        [Serializable] public class Stamp { public double totalSeconds; }
        [Serializable] public class Water { public double sea01; }
        [Serializable] public class Row
        {
            public double x, y, depth, heading, t;
            public double[] hull;
            public string state, mode;
            public int frame, animal;
            public bool present, moment, hold;
        }
        [Serializable] public class Run { public Boat hull; public Row[] steps; public double dt; }
        [Serializable] public class Boat { public double[] bow, velocity; public double halfBeam, halfLength; }
        [Serializable] public class HashList { public Answer[] hash; }
        [Serializable] public class Answer
        {
            public string spot, place;
            public int seed;
            public long bucket;
            public uint salt, placeHash, spotHash;
            public double unit;
        }

        [Test]
        public void HashMatchesIncludingNegativeAndHighWords()
        {
            var answers = JsonUtility.FromJson<HashList>(File.ReadAllText(Fixtures + "hash.json")).hash;
            Assert.AreEqual(4, answers.Length);
            foreach (var a in answers)
            {
                Assert.AreEqual(a.placeHash, SealHash.Id(a.place));
                Assert.AreEqual(a.spotHash, SealHash.Id(a.spot));
                Assert.AreEqual(a.unit, SealHash.Unit(a.seed, a.placeHash, a.spotHash, a.bucket, a.salt), 1e-12);
            }
        }

        public static void Check(Row r, SwimPose p, double t)
        {
            Assert.AreEqual(r.x, p.Position.X, .0001, $"x at {t}");
            Assert.AreEqual(r.y, p.Position.Y, .0001, $"y at {t}");
            Assert.AreEqual(r.depth, p.Depth, .0001, $"depth at {t}");
            Assert.AreEqual(r.heading, p.Heading, .0001, $"heading at {t}");
            Assert.AreEqual(r.state.Replace("_", ""), p.Stroke.ToString().ToLowerInvariant(), $"stroke at {t}");
            Assert.AreEqual(r.frame, p.Frame, $"frame at {t}");
        }

        [Test]
        public void AllRecordedRowsIncludingTestOnlySouthernRoute()
        {
            SwimPlaceDef south = ScriptableObject.CreateInstance<SwimPlaceDef>();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(Fixtures + "PorpoiseSouth.json"), south);
                south.Species = Place.Species;
                var island = new SwimRoute(Crowded, Config);
                var offshore = new SwimRoute(south, Config);
                var poses = new SwimPose[3];
                int total = 0;
                foreach (var sample in Recorded.schedule)
                {
                    double t = sample.time.totalSeconds;
                    bool other = sample.group.Contains("the_south");
                    var place = other ? south : Crowded;
                    var group = Array.Find(place.Groups, g => g.Id == sample.group);
                    int n = (other ? offshore : island).Sample(1887, group, t, t, Tide(t), _ => sample.weather.sea01, Tide, poses);
                    Assert.AreEqual(sample.rows.Length, n);
                    foreach (var row in sample.rows)
                    {
                        var p = poses[row.animal];
                        Check(row, p, t);
                        Assert.AreEqual(row.present, p.Present);
                        Assert.AreEqual(row.moment, p.Moment);
                        total++;
                    }
                }
                Assert.AreEqual(240, total);
            }
            finally { UnityEngine.Object.DestroyImmediate(south); }
        }

        [Test]
        public void JumpAndTenThousandSamplesHaveNoHistoryOrGarbage()
        {
            var place = Crowded;
            var route = new SwimRoute(place, Config);
            var poses = new SwimPose[3];
            Func<double, double> tide = Tide;
            SwimPose At(double t)
            {
                route.Sample(12345, place.Groups[0], t, t, tide(t), Still, tide, poses);
                return poses[0];
            }
            var first = At(650);
            for (int i = 0; i < 10000; i++) At(i);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) At(i);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
            Assert.AreEqual(first, At(650));
        }

        [Test]
        public void LapShareSkipsEntirePassesWithoutMovingThem()
        {
            var place = UnityEngine.Object.Instantiate(Place);
            try
            {
                var group = place.Groups[0];
                var route = new SwimRoute(place, Config);
                var full = new SwimPose[3];
                var sparse = new SwimPose[3];
                int here = 0, absent = 0;
                for (int lap = 3; lap <= 10; lap++)
                {
                    bool? present = null;
                    for (int offset = 5; offset < place.Seconds; offset += 5)
                    {
                        double t = lap * place.Seconds + offset;
                        place.LapShare = 1;
                        int count = route.Sample(12345, group, t, t, Tide(t), Still, Tide, full);
                        place.LapShare = .5f;
                        route.Sample(12345, group, t, t, Tide(t), Still, Tide, sparse);
                        present ??= sparse[0].Present;
                        for (int i = 0; i < count; i++)
                        {
                            Assert.IsTrue(full[i].Present);
                            Assert.AreEqual(present.Value, sparse[i].Present);
                            Assert.AreEqual(full[i].Position, sparse[i].Position);
                        }
                    }
                    if (present == true) here++;
                    else absent++;
                }
                Assert.Positive(here);
                Assert.Positive(absent);
            }
            finally { UnityEngine.Object.DestroyImmediate(place); }
        }

        [Test]
        public void WholeWeekOverPaintedBedWithSpringAndNeapTides()
        {
            var bed = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>("Assets/_Project/Data/Terrain/StPetersSeabed.asset").Field;
            var place = Crowded;
            var config = Config;
            var route = new SwimRoute(place, config);
            var profile = new TideProfile { Amplitude = 2.2f, PhaseHours = 1 };
            double Level(double t) => TideModel.Height(t, profile, config);
            var poses = new SwimPose[3];
            double minimum = double.MaxValue;
            foreach (var g in place.Groups)
                for (double t = 0; t < 7 * config.SecondsPerDay; t += .25)
                {
                    double level = Level(t);
                    int n = route.Sample(12345, g, t, t, level, Still, Level, poses);
                    for (int i = 0; i < n; i++)
                        if (poses[i].Present)
                            minimum = Math.Min(minimum, level - bed.ElevationAt(poses[i].Position.World));
                }
            Assert.That(minimum, Is.InRange(place.Species.MinWater, 15d));
            TestContext.WriteLine($"Least water {minimum:F3} m");
        }
    }
}
