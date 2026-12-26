using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The fox and the hares in the island scene itself, with its own paths, clock and weather.
    /// Needs no graphics device.</summary>
    public sealed class LandAnimalIslandTests
    {
        const int Foxes = 2;
        static readonly LandWeather Calm = new() { visibility = 1 };
        static readonly Vector2 Far = new(200, 190);

        WharfNightStage _stage;
        ISaveService _previous;
        GameClock _clock;
        LandAnimalHost _host;
        LandAnimalLibrary _library;
        Transform _walker;

        internal sealed class ArrivedSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        internal static Vector2[] PathOf(string name) => AssetDatabase.LoadAssetAtPath<PathDef>(
            "Assets/_Project/Data/Terrain/StPetersPlan/Path_" + name + ".asset").Points;

        internal static float Length(Vector2[] path)
        {
            float sum = 0;
            for (int i = 1; i < path.Length; i++) sum += Vector2.Distance(path[i - 1], path[i]);
            return sum;
        }

        internal static Vector2 Along(Vector2[] path, float metres)
        {
            for (int i = 1; i < path.Length; i++)
            {
                float length = Vector2.Distance(path[i - 1], path[i]);
                if (metres <= length) return Vector2.Lerp(path[i - 1], path[i], metres / length);
                metres -= length;
            }
            return path[^1];
        }

        static Vector2 World(LandPoint p) => new((float)p.x, (float)p.y);
        static float FromPath(Vector2[] path, Vector2 at)
        {
            double best = double.PositiveInfinity;
            var p = new LandPoint(at.x, at.y);
            for (int i = 1; i < path.Length; i++)
                best = Math.Min(best, p.FromSegment(new LandPoint(path[i - 1].x, path[i - 1].y), new LandPoint(path[i].x, path[i].y)));
            return (float)best;
        }

        void Step(int seed, double t, Vector2 person)
        {
            _walker.position = person;
            _host.Step(seed, t, t, 0, (int)Season.HighSummer, Calm, default);
        }

        void Restart()
        {
            _host.enabled = false;
            _host.enabled = true;
        }

        // A morning on which the first fox keeps to one hunting ground beside the path for a whole walk.
        (int seed, double t) HuntBeside(Vector2[] path, double seconds)
        {
            for (int seed = 1; seed < 200; seed++)
            for (double t = 420; t < 560; t += 25)
            {
                Restart();
                bool good = true;
                for (double s = 0; good && s <= seconds; s++)
                {
                    Step(seed, t + s, Far);
                    var fox = _host.Drawn(0);
                    float d = FromPath(path, World(fox.At));
                    good = fox.Present && d > 5.4f && d < 8;
                }
                if (good) return (seed, t);
            }
            Assert.Fail("The fox never hunts beside the path");
            return default;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheyLiveBesideTheWalkedPathsAndNeverJump()
        {
            _previous = GameServices.Save;
            GameServices.Save = new ArrivedSave();
            _stage = new WharfNightStage("StPeters", "LandAnimalIsland", 360);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _clock = Object.FindAnyObjectByType<GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _clock.IsPaused = true;
            _clock.IsHeld = false;
            _host = Object.FindAnyObjectByType<LandAnimalHost>();
            Assert.IsNotNull(_host, "nothing brought the animals to St Peters");
            _library = Resources.Load<LandAnimalLibrary>("LandAnimals");
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            Object.FindAnyObjectByType<PlayerWalkController>().enabled = true;
            _walker = OnFootPresences.Active.Single();
            _walker.GetComponent<Rigidbody2D>().simulated = false;

            var barren = PathOf("BarrenPath");
            Assert.True(WalkedPaths.IsLive(_library.Places[0].RegionId), "the island's paths were never entered");
            foreach (var path in new[] { barren, PathOf("ShorePath") })
                for (float m = 0; m < Length(path); m += .5f)
                    Assert.True(WalkedPaths.IsOnPath(Along(path, m)), "off the path at " + Along(path, m));

            yield return Appear();
            Walkers(barren);
            Breezes(barren);
            Stalls(barren);
            Warnings();
            Month();
            Allocations();
            _host.enabled = false;
            Assert.Zero(_host.Count);
        }

        // The host's own Update, the island's own seed, clock and weather.
        IEnumerator Appear()
        {
            _walker.position = Far;
            int foxes = 0, hares = 0;
            for (int day = 0; day < 28; day++)
            {
                _clock.SeekTo((day + 8 / 24.0) * GameServices.SecondsPerDay);
                yield return null;
                yield return null;
                var seen = new WildlifeSighting[_host.PoolSize];
                int n = _host.CopySightings(seen);
                Assert.AreEqual(n, WildlifeCount(seen.Take(n)));
                if (seen.Take(n).Any(s => s.SubjectId == "wildlife.red_fox")) foxes++;
                if (seen.Take(n).Any(s => s.SubjectId == "wildlife.snowshoe_hare")) hares++;
                for (int i = 0; i < _host.PoolSize; i++)
                {
                    var a = _host.Drawn(i);
                    if (!a.Present) continue;
                    var sr = Child(i);
                    Assert.True(sr.enabled && sr.sprite, sr.name);
                    Assert.AreEqual(World(a.At), (Vector2)sr.transform.position);
                }
            }
            Debug.Log($"LAND CHECK of 28 mornings a fox is out on {foxes}, a hare on {hares}");
            Assert.Greater(foxes, 20);
            Assert.Greater(hares, 20);
        }

        SpriteRenderer Child(int index)
        {
            // The two holes are made after the foxes.
            var child = _host.transform.GetChild(index < Foxes ? index : index + _library.Places[0].Mouths.Length);
            return child.GetComponent<SpriteRenderer>();
        }

        // The same animals through the register the camera reads.
        static int WildlifeCount(IEnumerable<WildlifeSighting> ours)
        {
            var all = new WildlifeSighting[256];   // the whole island, its birds too
            int n = WildlifePresences.CopyInFrame(new Rect(-1000, -1000, 2000, 2000), new WildlifeSighting[64], all);
            return ours.Count(s => all.Take(n).Any(o => o.Key == s.Key && o.WorldPosition == s.WorldPosition));
        }

        void Walkers(Vector2[] path)
        {
            var k = _library.Places[0].Species.Habits.react;
            var player = new SerializedObject(_walker.GetComponent<PlayerWalkController>());
            float walk = player.FindProperty("_moveSpeed").floatValue;
            float sprint = player.FindProperty("_sprintSpeed").floatValue;
            var traits = Resources.LoadAll<TraitDef>("Traits");
            float fast = walk * TraitMath.Combine(TraitStat.WalkSpeed, traits);
            Assert.Greater(fast, walk, "no trait quickens the walk any more");
            Assert.Greater(k.sprintSpeed, fast);
            Assert.Less(k.sprintSpeed, sprint);
            var hunt = HuntBeside(path, Length(path) / walk + 2);
            double step = Time.fixedDeltaTime;
            int wrong = 0;
            foreach (float speed in new[] { walk, fast, sprint, sprint * fast / walk })
            {
                int fled = 0, left = 0;
                foreach (int fps in new[] { 25, 30, 45, 60, 144 })
                foreach (double jitter in new[] { 0, .1 })
                {
                    Restart();
                    var random = new System.Random(fps);
                    bool ran = false, went = false;
                    for (double elapsed = 0; ; elapsed += (1 + jitter * (random.NextDouble() * 2 - 1)) / fps)
                    {
                        var at = Along(path, (float)(Math.Floor(elapsed / step + 1e-9) * step * speed));
                        Step(hunt.seed, hunt.t + elapsed, at);
                        var mood = _host.Reaction(0);
                        ran |= mood == LandPhase.Flee;
                        went |= mood == LandPhase.Walk;
                        if (at == path[^1]) break;
                    }
                    if (ran) fled++;
                    if (went) left++;
                    if (ran != speed >= sprint || went) wrong++;
                }
                Debug.Log($"LAND CHECK {speed:F2} m/s: ran off {fled}/10, walked off {left}/10, seed {hunt.seed} at {hunt.t}");
            }
            Assert.Zero(wrong, "a walk on the path must never count as a hurry, a sprint always");
        }

        // An ordinary walk along the path, on four weeks of mornings and evenings, in every wind he comes out in.
        void Breezes(Vector2[] path)
        {
            const float walk = 3;
            double step = 1 / 30.0;
            float length = Length(path);
            int worst = 0;
            foreach (double speed in new[] { 0.0, 4, 8, 13 })
            foreach (var to in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                if (speed == 0 && to != Vector2.up) continue;
                var wind = new LandPoint(to.x * speed, to.y * speed);
                var weather = Calm;
                weather.wind = speed;
                void At(double t, Vector2 person)
                {
                    _walker.position = person;
                    _host.Step(6, t, t, (int)(t / GameServices.SecondsPerDay), (int)Season.HighSummer, weather, wind);
                }
                int passes = 0, left = 0;
                for (int day = 0; day < 28; day++)
                foreach (double hour in new[] { 7, 7.5, 8, 18, 19 })
                for (int i = 0; i < Foxes; i++)
                {
                    double t = (day + hour / 24) * GameServices.SecondsPerDay;
                    Restart();
                    At(t, Far);
                    var a = _host.Drawn(i);
                    float off = FromPath(path, World(a.At));
                    if (!a.Present || a.Motion.v != 0 || off < 5.4f || off > 8) continue;
                    passes++;
                    bool went = false;
                    for (double s = 0; s * walk < length && !went; s += step)
                    {
                        At(t + s, Along(path, (float)s * walk));
                        went = _host.Reaction(i) is LandPhase.Walk or LandPhase.Flee;
                    }
                    if (went) left++;
                }
                Debug.Log($"LAND CHECK wind {speed} m/s towards {to}: {passes} walks past, sent off {left}");
                Assert.Greater(passes, 80);
                worst = Math.Max(worst, left);
            }
            // His own way to the next spot can still bring him to the walker.
            Assert.LessOrEqual(worst, 2, "the wind sends him off from a walk on the path");
        }

        void Stalls(Vector2[] path)
        {
            var hunt = HuntBeside(path, 6);
            foreach (double gap in new[] { .27, .3, .4, .5, 1, 1.9 })
            {
                Restart();
                Step(hunt.seed, hunt.t, Far);
                var near = World(_host.Drawn(0).At) + Vector2.down * 3;
                double t = hunt.t;
                while (_host.Reaction(0) != LandPhase.Flee && t < hunt.t + 3)
                {
                    t += .02;
                    Step(hunt.seed, t, near + Vector2.down * (float)Math.Max(0, 1.5 - (t - hunt.t) * 3));
                }
                Assert.AreEqual(LandPhase.Flee, _host.Reaction(0));
                Step(hunt.seed, t += .3, near);
                var before = _host.Drawn(0);
                Step(hunt.seed, t += gap, near);
                var after = _host.Drawn(0);
                Assert.That(_host.Reaction(0), Is.EqualTo(LandPhase.Flee).Or.EqualTo(LandPhase.Hidden), "stall " + gap);
                double run = _library.Places[0].Species.Habits.Clip("run").v;
                Assert.LessOrEqual(before.At.Distance(after.At), run * gap + 1e-6);
                Assert.Greater(before.At.Distance(after.At), run * Math.Min(gap, .27) * .5, "put back by a stall of " + gap);
            }
        }

        // Someone comes near, stands until they settle, and goes on standing.
        void Warnings()
        {
            int calmed = 0;
            double worst = 0;
            for (int seed = 1; seed <= 24; seed++)
            for (int i = 0; i < _host.PoolSize; i++)
            {
                double t = 570 + seed * 3;
                Restart();
                Step(seed, t, Far);
                var a = _host.Drawn(i);
                if (!a.Present) continue;
                var target = World(a.At);
                Restart();
                Step(seed, t, target + Vector2.up * 9.5f);
                for (int n = 1; n < 20; n++) Step(seed, t += .1, target + Vector2.up * (9.5f - n * .1f));
                bool warned = false;
                for (int n = 0; n < 400; n++)
                {
                    a = _host.Drawn(i);
                    var old = _host.Reaction(i);
                    warned |= old == LandPhase.Alert;
                    Step(seed, t += .1, target + Vector2.up * 7.6f);
                    if (old == LandPhase.Alert && _host.Reaction(i) == LandPhase.Calm) calmed++;
                    var b = _host.Drawn(i);
                    if (!a.Present || !b.Present) continue;
                    if (_host.Reaction(i) is LandPhase.Walk or LandPhase.Flee) continue;
                    worst = Math.Max(worst, a.At.Distance(b.At));
                }
            }
            Debug.Log($"LAND CHECK {calmed} calmed down, largest move in a tenth of a second {worst:F3} m");
            Assert.Greater(calmed, 30);
            Assert.Less(worst, .31, "an animal jumped when it calmed down"); // the pounce itself covers .25
        }

        bool AtCover(int index, LandPoint at)
        {
            var place = _library.Places[index / 2].Range;
            foreach (string key in place.cover)
                if (at.Distance(place.nodes[place.Index(key)]) <= _library.MouthRadius + 1e-6) return true;
            return false;
        }

        // Four weeks of the island's own weather, tide and seed, then days with somebody always about.
        void Month()
        {
            const double dt = .25;
            foreach (bool company in new[] { false, true })
            {
                Restart();
                var random = new System.Random(4);
                var person = Far;
                var before = new LandSample[_host.PoolSize];
                int jumps = 0, vanished = 0, risen = 0, runs = 0, walks = 0, out_ = 0, both = 0, close = 0, onTop = 0;
                double worst = 0;
                double end = (company ? 6 : 28) * GameServices.SecondsPerDay;
                Vector2 heading = default;
                for (double t = 0; t < end; t += dt)
                {
                    if (company)
                    {
                        if (random.NextDouble() < .01 || person == Far)
                        {
                            var place = _library.Places[random.Next(_library.Places.Length)].Range;
                            person = World(place.nodes[random.Next(place.nodes.Length)]) + new Vector2(random.Next(-12, 13), random.Next(-12, 13));
                        }
                        if (random.NextDouble() < .1)
                        {
                            float angle = (float)(random.NextDouble() * Math.PI * 2);
                            heading = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * random.Next(4) * 1.5f;
                        }
                        person += heading * (float)dt;
                    }
                    _walker.position = person;
                    _clock.SeekTo(t);
                    _host.Update();
                    for (int i = 0; i < before.Length; i += 2)
                    {
                        var a = _host.Drawn(i);
                        var b = _host.Drawn(i + 1);
                        if (!a.Present || !b.Present) continue;
                        both++;
                        if (a.At.Distance(b.At) >= .4) continue;
                        close++;
                        if (a.Motion.v == 0 && b.Motion.v == 0) onTop++;
                    }
                    for (int i = 0; i < before.Length; i++)
                    {
                        var a = before[i];
                        var b = before[i] = _host.Drawn(i);
                        if (b.Present) out_++;
                        if (t == 0) continue;
                        double d = a.At.Distance(b.At);
                        var mood = _host.Reaction(i);
                        if (mood == LandPhase.Flee) runs++;
                        if (mood == LandPhase.Walk) walks++;
                        double limit = mood is LandPhase.Flee or LandPhase.Hidden
                            ? _library.Places[i / 2].Species.Habits.Clip("run").v * dt + .01 : .71;
                        worst = Math.Max(worst, d / limit);
                        if (d > limit && jumps++ < 5)
                            Debug.Log($"LAND CHECK jump {i} t={t} {mood} {a.Present}->{b.Present} {World(a.At)} {World(b.At)} {a.Motion.state}->{b.Motion.state}");
                        if (a.Present && !b.Present && !AtCover(i, b.At) && vanished++ < 5)
                            Debug.Log($"LAND CHECK vanished {i} t={t} {mood} {World(b.At)} {a.Motion.state}");
                        if (!a.Present && b.Present && !AtCover(i, a.At) && risen++ < 5)
                            Debug.Log($"LAND CHECK appeared {i} t={t} {mood} {World(a.At)} {World(b.At)} {b.Motion.state}");
                    }
                }
                Debug.Log($"LAND CHECK company={company} jumps={jumps} vanished={vanished} appeared={risen} worst={worst:F2} run steps={runs} walk-home steps={walks} drawn steps={out_}");
                Debug.Log($"LAND CHECK company={company} pairs out {both} steps, within .4 m {close} ({100.0 * close / both:F2} %), both standing {onTop}");
                Assert.Less(close, both * .005, "two animals keep walking inside each other");
                if (!company) Assert.Zero(onTop, "two animals stand on one spot");
                Assert.Zero(jumps, "an animal left its spot without walking");
                Assert.Zero(vanished, "an animal faded away on open ground");
                Assert.Zero(risen, "an animal appeared on open ground");
                Assert.Positive(out_);
                if (company) Assert.Positive(runs);
            }
        }

        // The byte counter of the current thread always reads nought in this editor, so record the allocations.
        void Allocations()
        {
            Assert.That(() => { GC.KeepAlive(new byte[1024]); }, UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory());
            TestDelegate update = _host.Update;
            double start = GameServices.SecondsPerDay / 3;
            foreach (bool warm in new[] { true, false })
            {
                Restart();
                _walker.position = Far;
                int calm = 0, fled = 0, back = 0;
                for (int i = 0; i < 900; i++)
                {
                    double t = start + i * .1;
                    _clock.SeekTo(t);
                    // Half a minute alone, a run at the fox, then a minute alone again until he has walked back.
                    if (i > 300 && i < 330) _walker.position = World(_host.Drawn(0).At) + Vector2.down * (4 - (i - 300) * .1f);
                    if (i == 330) _walker.position = Far;
                    if (warm || i == 0) _host.Update();
                    else Assert.That(update, Is.Not.AllocatingGCMemory(), "frame " + i);
                    var mood = _host.Reaction(0);
                    if (mood == LandPhase.Calm) calm++;
                    if (mood == LandPhase.Flee) fled++;
                    if (mood == LandPhase.Return && _host.Drawn(0).Present) back++;
                }
                Debug.Log($"LAND CHECK {(warm ? "warming" : "recorded, no allocation")}: 900 frames, calm {calm}, running {fled}, walking back {back}");
                Assert.Positive(calm);
                Assert.Positive(fled);
                Assert.Positive(back);
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 1; i <= 3600; i++)
            {
                _clock.SeekTo(start + 40 + i / 60.0);
                _host.Update();
            }
            Debug.Log($"LAND CHECK {watch.Elapsed.TotalMilliseconds / 3600:F4} ms a frame at 60 frames a second");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage == null) yield break;
            yield return _stage.TearDown();
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previous;
        }
    }
}