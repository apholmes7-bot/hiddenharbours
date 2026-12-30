using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>In a gale the street's passers-by are at home from a little before it until a little after, and the rest of the day is as it was.</summary>
    public sealed class PassersByDaysTests
    {
        const float Lead = 0.5f;
        static RoutineStop Stop(string id, float hour) => new() { DepartureHour = hour, Station = new RoutineStationEntry { Id = id } };
        static readonly RoutineStop[] Day = { Stop("stall", 8f), Stop("rail", 12f), Stop("home", 20f) };
        static RoutineStop[] Kept(System.Func<float, bool> gale) => PassersByDays.HomeInAGale(Day, Day[^1], gale, Lead, AnHour);
        static float AnHour(RoutineStop from, RoutineStop to) => 1f;
        static string At(RoutineStop[] day, float hour) => day[RoutineSchedule.BlockIndexAt(hour, day.Select(s => s.DepartureHour).ToArray())].Station.Id;

        [Test]
        public void ADayWithoutAGale_IsTheVerySameDay() => Assert.That(Kept(_ => false), Is.SameAs(Day));

        /// <summary>The wind's own law for a seed, as the running game reads it.</summary>
        sealed class SeededWind : IWaveWindSource
        {
            public static readonly WindProfile Profile = UnityEditor.AssetDatabase.LoadAssetAtPath<WindProfileDef>("Assets/_Project/Data/Wind/Wind_StPeters.asset").Profile;
            public int Seed;
            public WaveWindSample WaveWindAt(double t)
            {
                var wind = WeatherModel.SampleWind(t, Seed, PerHour, Profile);
                return new WaveWindSample(wind, WeatherModel.SeaState01(wind.magnitude));
            }
        }

        const float PerHour = 75f;

        /// <summary>A windy day that never blows a gale leaves everybody's day as it was; and a day is the same whenever and by whomever it is asked for, from the seed and the clock alone.</summary>
        [Test]
        public void AWindyDayIsLeftAlone_AndADayFollowsFromTheSeedAndTheClock()
        {
            int windy = 0, gales = 0;
            var first = new Dictionary<(int, int), string>();
            string Told(int seed, int day)
            {
                var wind = new SeededWind { Seed = seed };
                var kept = PassersByDays.HomeInAGale(Day, Day[^1], PassersByDays.GaleOn(wind, day, PerHour), Lead, AnHour);
                float most = Enumerable.Range(0, 24 * 4 + 2).Max(i => wind.WaveWindAt((day * 24.0 + i * 0.25) * PerHour).SeaState01);
                if (most < 6f / 7f) { Assert.That(kept, Is.SameAs(Day), "seed " + seed + ", day " + day); if (most >= 5f / 7f) windy++; }
                else gales++;
                return string.Join(" ", kept.Select(s => s.Station.Id + s.DepartureHour + s.ArriveBy));
            }
            for (int seed = 1; seed <= 20; seed++) for (int day = 0; day < 28; day++) first[(seed, day)] = Told(seed, day);
            UnityEngine.Debug.Log("[finnigans] of 560 days " + windy + " were windy and short of a gale, " + gales + " had one");
            Assert.That(windy, Is.GreaterThan(10), "windy days were tried");
            Assert.That(gales, Is.GreaterThan(0), "and days with a gale");
            foreach (var (seed, day) in first.Keys.Reverse()) Assert.That(Told(seed, day), Is.EqualTo(first[(seed, day)]), "seed " + seed + ", day " + day);
        }

        [Test]
        public void AGaleAtNoon_SendsThemHomeBeforeIt_AndOutAgainAfterIt()
        {
            var day = Kept(h => h >= 11f && h < 14f);
            for (float h = 0f; h < 24f; h += 0.1f)
                Assert.That(At(day, h), Is.EqualTo(h >= 10.5f && h < 14.5f ? "home" : At(Day, h)), "at " + h);
            Assert.That(day.Zip(day.Skip(1), (a, b) => a.DepartureHour < b.DepartureHour).All(x => x), Is.True, "in order");
        }

        [Test]
        public void AnOutingIsMade_WhenThereIsTimeForItAndTheWalkHome_AndNotWhenThereIsNone()
        {
            // the rail at noon, an hour's walk there and an hour home: indoors at the half hour before the gale
            Assert.That(Kept(h => h >= 15f).Select(s => s.Station.Id), Is.EqualTo(new[] { "home", "stall", "rail", "home" }).Or.EqualTo(new[] { "stall", "rail", "home" }));
            Assert.That(Kept(h => h >= 14f).Select(s => s.Station.Id), Has.No.Member("rail"), "she would have to turn round on the way");
        }

        [Test]
        public void WhoeverWouldStillBeOnTheWayHome_SetsOffSooner()
        {
            var last = Kept(h => h >= 21f)[^1];   // home at eight by the day, an hour's walk, and the gale at nine
            Assert.That((last.Station.Id, last.DepartureHour, last.ArriveBy), Is.EqualTo(("home", 20.5f, true)));
        }

        [Test]
        public void AGaleThatComesOnAtMidnight_FindsThemIndoors()
        {
            var late = new[] { Stop("home", 1f), Stop("rail", 22f) };
            Assert.That(At(PassersByDays.HomeInAGale(late, late[0], h => h >= 24f, Lead, AnHour), 23.75f), Is.EqualTo("home"));
        }

        [Test]
        public void AGaleAllDay_IsADayIndoors_AndStillADay()
        {
            var day = Kept(_ => true);
            Assert.That(day.Length, Is.EqualTo(2));
            Assert.That(day.Select(s => s.Station.Id), Is.All.EqualTo("home"));
            var lanes = new UnityEngine.GameObject("lanes") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<RoutineLanes>();
            try
            {
                lanes.Configure(new[] { UnityEngine.Vector2.zero }, new[] { -1 }, new[] { "corner" }, new[] { 0 }, new[] { 0 }, System.Array.Empty<UnityEngine.Vector2>());
                for (int i = 0; i < day.Length; i++) day[i].Station.LaneNodeName = "corner";
                Assert.That(RoutinePlanner.BuildFromStops("routine.test", day, lanes, 1f, 1.6f, out _, out string problem, 75f), Is.Not.Null, problem);
            }
            finally { UnityEngine.Object.DestroyImmediate(lanes.gameObject); }
        }
    }
}
