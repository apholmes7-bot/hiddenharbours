using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.PlayMode
{
    public class LandAnimalPlayTests
    {
        LandAnimalHost _host;
        GameObject _first, _second;
        readonly WildlifeSighting[] _seen = new WildlifeSighting[8];
        static LandWeather Clear => new() { visibility = 1 };

        [SetUp]
        public void Build()
        {
            _host = new GameObject("Island wildlife test").AddComponent<LandAnimalHost>();
            _first = new GameObject("Watching");
            _second = new GameObject("Running");
        }

        [TearDown]
        public void Remove()
        {
            OnFootPresences.Unregister(_first.transform);
            OnFootPresences.Unregister(_second.transform);
            Object.DestroyImmediate(_first);
            Object.DestroyImmediate(_second);
            Object.DestroyImmediate(_host.gameObject);
        }

        void Tick(double t, int season = 1, bool gale = false)
        {
            var weather = Clear;
            if (gale) weather.wind = 20;
            _host.Step(6, t, t, 0, season, weather, default);
            Assert.AreEqual(_host.Count, _host.CopySightings(_seen));
        }

        [Test]
        public void RealPoolIsVisualOnlyAndHasTwoSouthFacingHoles()
        {
            Tick(600);
            Assert.AreEqual(8, _host.PoolSize);
            Assert.AreEqual(8, _host.Count);
            Assert.AreEqual("wildlife.red_fox", _seen[0].SubjectId);
            Assert.AreEqual(new Vector2(53, 50.5f), _seen[0].WorldPosition);
            Assert.AreNotEqual(_seen[0].Key, _seen[1].Key);
            Assert.AreEqual(0, _host.CopySightings(null));
            Assert.AreEqual(1, _host.CopySightings(new WildlifeSighting[1]));
            Assert.AreEqual(_host.PoolSize + 2, _host.transform.childCount);
            foreach (var component in _host.GetComponentsInChildren<Component>(true))
                Assert.True(component is Transform or SpriteRenderer or LandAnimalHost, component.GetType().Name);
            var den = _host.transform.Find("foxDen");
            Assert.AreEqual(new Vector3(34, 69.7f, 0), den.position);
            Assert.AreEqual("foxDen", den.GetComponent<SpriteRenderer>().sprite.name);
            Tick(600.1, 3);
            Assert.AreEqual("foxDen_snow", den.GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void SecondWalkerCanFlushPastAQuietFirstWalker()
        {
            Tick(600);
            Vector2 fox = _seen[0].WorldPosition;
            _first.transform.position = fox + Vector2.up * 6;
            _second.transform.position = fox + Vector2.right * 9;
            OnFootPresences.Register(_first.transform);
            OnFootPresences.Register(_second.transform);
            Tick(600.1);
            _second.transform.position -= Vector3.right * .55f;
            Tick(600.2);
            Assert.AreEqual(WildlifePose.Sliding, _seen[0].Pose);
            Tick(600.3);
            Assert.Greater(Vector2.Distance(fox, _seen[0].WorldPosition), .5f);
        }

        [Test]
        public void SixWoodHaresChangeSheetsAndTravelOnlyByCreepingAndHopping()
        {
            foreach (int season in new[] { 1, 3 })
            {
                Tick(600, season);
                Assert.AreEqual(8, _host.Count);
                for (int i = 2; i < 8; i++)
                {
                    Assert.AreEqual("wildlife.snowshoe_hare", _seen[i].SubjectId);
                    var cell = _host.transform.GetChild(i + 2).GetComponent<SpriteRenderer>().sprite;
                    Assert.AreEqual(season == 3, cell.name.Contains("_winter_"));
                }
            }
            foreach (var place in Resources.Load<LandAnimalLibrary>("LandAnimals").Places)
            {
                if (!place.Species.Habits.winterCoat) continue;
                Assert.AreEqual("creep", place.Species.Habits.travel.near);
                Assert.AreEqual("hop", place.Species.Habits.travel.far);
            }
        }

        [Test]
        public void OnlyTheListenAndPounceCarryTheMoment()
        {
            Tick(600);
            Assert.AreEqual("moment.fox_pounce", _seen[0].MomentId);
            Tick(603.5);
            Assert.AreEqual("moment.fox_pounce", _seen[0].MomentId);
            Tick(613);
            Assert.IsEmpty(_seen[0].MomentId);
            Assert.AreEqual(WildlifePose.Resting, _seen[0].Pose);
        }

        [Test]
        public void GaleWalksToCoverBeforeHiding()
        {
            Tick(600);
            var at = _seen[0].WorldPosition;
            Tick(600.1, gale:true);
            Tick(600.2, gale:true);
            Assert.Greater(_host.Count, 0);
            Assert.AreEqual(.19f, Vector2.Distance(at, _seen[0].WorldPosition), .001f);
            for (int i = 3; i <= 600 && _host.Count > 0; i++) Tick(600 + i * .1, gale:true);
            Assert.Zero(_host.Count);
        }

        // A gust can fall and rise again before he is home. He keeps to his way, waits his while in
        // cover, and walks back to wherever his timetable has got to.
        [Test]
        public void AGaleThatPassesMidwayNeitherTurnsHimRoundNorPutsHimBack()
        {
            Tick(600);
            var start = _host.Drawn(0).At;
            double walked = 0;
            LandPoint cover = default;
            bool home = false, back = false;
            for (int i = 1; i <= 1200 && !back; i++)
            {
                var a = _host.Drawn(0);
                bool gust = i < 4 || i > 12 && i < 20;
                Tick(600 + i * .1, gale:gust);
                var b = _host.Drawn(0);
                double step = a.At.Distance(b.At);
                Assert.Less(step, .31, "moved without walking at " + i);
                walked += step;
                if (a.Present && !b.Present)
                {
                    home = true;
                    cover = b.At;
                    Assert.Greater(cover.Distance(start), 5);
                }
                if (home && !a.Present && b.Present) Assert.Less(cover.Distance(b.At), .5);
                if (home && b.Present && _host.Reaction(0) == LandPhase.Calm)
                {
                    var plan = new LandSchedule(Fox.Species.Habits, new LandRoutes(Fox.Range), Fox.Species.Id, Fox.Id, "a")
                        .Schedule(6, 600 + i * .1, 600 + i * .1, 0, 1, Clear);
                    back = plan.Present && plan.At.Distance(b.At) < 1e-6 && plan.Motion.state == b.Motion.state;
                }
            }
            Assert.True(home, "never reached cover");
            Assert.True(back, "never came back to his timetable");
        }

        static LandDenDef Fox => Resources.Load<LandAnimalLibrary>("LandAnimals").Places[0];
    }
}
