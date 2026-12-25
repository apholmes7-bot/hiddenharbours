using System.Linq;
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
        static RoutineStop[] Kept(System.Func<float, bool> gale) => PassersByDays.HomeInAGale(Day, Day[^1], gale, Lead);
        static string At(RoutineStop[] day, float hour) => day[RoutineSchedule.BlockIndexAt(hour, day.Select(s => s.DepartureHour).ToArray())].Station.Id;

        [Test]
        public void ADayWithoutAGale_IsTheVerySameDay() => Assert.That(Kept(_ => false), Is.SameAs(Day));

        [Test]
        public void AGaleAtNoon_SendsThemHomeBeforeIt_AndOutAgainAfterIt()
        {
            var day = Kept(h => h >= 11f && h < 14f);
            for (float h = 0f; h < 24f; h += 0.1f)
                Assert.That(At(day, h), Is.EqualTo(h >= 10.5f && h < 14.5f ? "home" : At(Day, h)), "at " + h);
            Assert.That(day.Zip(day.Skip(1), (a, b) => a.DepartureHour < b.DepartureHour).All(x => x), Is.True, "in order");
        }

        [Test]
        public void AGaleThatComesOnAtMidnight_FindsThemIndoors()
        {
            var late = new[] { Stop("home", 1f), Stop("rail", 22f) };
            Assert.That(At(PassersByDays.HomeInAGale(late, late[0], h => h >= 24f, Lead), 23.75f), Is.EqualTo("home"));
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
