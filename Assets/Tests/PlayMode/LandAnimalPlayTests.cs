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
            Assert.AreEqual(new Vector2(54, 52), _seen[0].WorldPosition);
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
                _host.enabled = false;
                _host.enabled = true;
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

        [Test]
        public void AGameThatOpensBesideHimFindsHimGoneToGround()
        {
            OnFootPresences.Register(_first.transform);
            int beside = 0;
            for (double t = 570; t < 690; t += 1)
            for (int i = 0; i < _host.PoolSize; i++)
            {
                _first.transform.position = new Vector2(200, 190);
                Reopen();
                Tick(t);
                var a = _host.Drawn(i);
                if (!a.Present) continue;
                var person = new Vector2((float)a.At.x + 1, (float)a.At.y - 1);
                _first.transform.position = person;
                Reopen();
                Tick(t);
                for (int j = 0; j < _host.Count; j++)
                    if (Vector2.Distance(person, _seen[j].WorldPosition) < 5) { beside++; break; }
            }
            Debug.Log($"LAND CHECK opened beside an animal that was still there {beside} times");
            Assert.Zero(beside);
            _first.transform.position = new Vector2(54, 50);
            Reopen();
            Tick(600);
            Assert.False(_host.Drawn(0).Present);
            _first.transform.position = new Vector2(200, 190);
            bool back = false;
            for (int i = 1; i < 600 && !back; i++)
            {
                Tick(600 + i * .1);
                back = _host.Drawn(0).Present;
            }
            Assert.True(back, "never came out again");
        }

        void Reopen()
        {
            _host.enabled = false;
            _host.enabled = true;
        }

        [Test]
        public void AHareKeepsHisCoatUntilHeHasBeenOutOfSight()
        {
            int seen = 0, turned = 0, white = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                Reopen();
                var before = new LandSample[_host.PoolSize];
                for (double t = 28 * 1800 - 200; t < 29 * 1800 - 100; t += .1)
                {
                    int day = (int)(t / 1800);
                    _host.Step(seed, t, t, day, day < 28 ? 2 : 3, Clear, default);
                    for (int i = 2; i < before.Length; i++)
                    {
                        var a = before[i];
                        var b = before[i] = _host.Drawn(i);
                        if (!b.Present) continue;
                        if (a.Present && a.Coat != b.Coat) turned++;
                        if (day == 28 && t < 28 * 1800 + 1) seen++;
                        if (t > 28.5 * 1800 && b.Coat == "winter") white++;
                        if (t > 28.5 * 1800) Assert.AreEqual("winter", b.Coat);
                    }
                }
            }
            Debug.Log($"LAND CHECK a hare turned colour in view {turned} times");
            Assert.Positive(seen);
            Assert.Positive(white);
            Assert.Zero(turned);
        }

        [Test]
        public void TwoChasedToOneHoleComeOutApart()
        {
            OnFootPresences.Register(_first.transform);
            var far = new Vector2(200, 190);
            int tries = 0, together = 0;
            double worst = 0;
            void At(int seed, double t, Vector2 person)
            {
                _first.transform.position = person;
                _host.Step(seed, t, t, 0, 1, Clear, default);
            }
            bool Gone(int i) => _host.Reaction(i) is LandPhase.Flee or LandPhase.Hidden;
            for (int seed = 1; seed <= 60; seed++)
            for (int i = 0; i < _host.PoolSize; i += 2)
            {
                double t = 570 + seed * 3;
                Reopen();
                At(seed, t, far);
                if (!_host.Drawn(i).Present || !_host.Drawn(i + 1).Present) continue;
                for (int j = i; j < i + 2; j++)
                    for (int n = 0; n < 60 && !Gone(j); n++)
                    {
                        var a = _host.Drawn(j).At;
                        At(seed, t += .1, new Vector2((float)a.x + 3 - n * .05f, (float)a.y));
                    }
                tries++;
                double on = 0;
                for (int n = 0; n < 1200; n++)
                {
                    At(seed, t += .1, far);
                    var a = _host.Drawn(i);
                    var b = _host.Drawn(i + 1);
                    if (n > 50 && a.Present && b.Present && a.At.Distance(b.At) < .4) on += .1;
                }
                worst = System.Math.Max(worst, on);
                // Two that pass each other on one track are close for a second or so.
                if (on > 1.5) together++;
            }
            Debug.Log($"LAND CHECK {tries} pairs chased home, back on top of each other {together}, longest {worst:F1} s");
            Assert.Greater(tries, 50);
            Assert.Zero(together);
        }

        static LandDenDef Fox => Resources.Load<LandAnimalLibrary>("LandAnimals").Places[0];
    }
}
