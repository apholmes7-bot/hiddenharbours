using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>In a hard wind the sea's height and the wind's throw add up, each once: his boat, a neighbour's, and
    /// the end of his line.</summary>
    public partial class DoryAtSeaLevelPlayTests
    {
        private sealed class HardWind : IEnvironmentService
        {
            private readonly IEnvironmentService _inner;
            private readonly float _level;
            private readonly Vector2 _wind;
            public HardWind(IEnvironmentService inner, float level, Vector2 wind) { _inner = inner; _level = level; _wind = wind; }
            public int WorldSeed => _inner.WorldSeed;
            public WeatherSeeds WeatherSeeds => _inner.WeatherSeeds;
            public TideProfile ActiveTideProfile { get => _inner.ActiveTideProfile; set => _inner.ActiveTideProfile = value; }
            public EnvironmentSample Sample() => new EnvironmentSample(_wind, Vector2.zero, _level, default, 1f, 0f);
            public float TideHeightAt(double seconds) => _level;
            public float WaterLevelAt(double seconds) => _level;
        }

        /// <summary>He walks about his own deck, away from the oars: she lies still under him in the hardest wind, is
        /// thrown when he has gone ashore, and comes to rest without a jolt when he is back.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator InAGale_OnHisOwnDeck_SheLiesStillUnderHisFeet_AndAshoreSheIsThrown()
        {
            yield return Begin();
            yield return BoardAtThePier();
            GameServices.Clock.TimeScale = 1f;
            GameServices.Clock.IsPaused = false;
            GameServices.Environment = new HardWind(_sea, 0f, new Vector2(22f, 10f));
            var tug = _dory.GetComponent<MooredTug>();
            var walk = _player.GetComponent<HiddenHarbours.Player.DeckWalkController>();
            Vector2 fore = _dory.transform.up;
            float most = 0f;
            for (float along = -1f; along <= 1f; along += 0.5f)
            {
                walk.SnapTo(fore * along);
                for (int i = 0; i < 60; i++) { yield return null; most = Mathf.Max(most, tug.Offset.magnitude); }
                Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "premise: on her deck, not at the oars");
            }
            Assert.AreEqual(0f, most, 1e-5f, "she is thrown under his feet");

            Assert.IsTrue(LooksAshore(), "premise: a way ashore");
            yield return Press(ControlMode.OnFoot);
            _switcher.ConfigureDeckFacing(null);
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, "premise: ashore");
            var line = _dory.GetComponent<BoatMooring>();
            if (line.IsHeld) line.Root(_player.position);   // stepping ashore leaves it in his hand
            for (float until = Time.time + 8f; Time.time < until;) { yield return null; most = Mathf.Max(most, tug.Offset.magnitude); }
            Assert.Greater(most, 0.03f, $"nobody is aboard, and the gale does not stir her (line out {line.HasLineOut}, held {line.IsHeld}, aground {_dory.GetComponent<HullTideRide>().IsAgroundNow()})");

            Assert.IsTrue(_switcher.BeginInteract(), $"premise: back aboard ({WhyNotAboard()})");
            for (float until = Time.realtimeSinceStartup + 60f; _switcher.Mode != ControlMode.OnDeck && Time.realtimeSinceStartup < until;) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "back aboard");
            float jolt = 0f, fastest = 0f;
            Vector2 last = tug.Offset;
            for (float until = Time.time + 2f; Time.time < until;)
            {
                yield return null;
                float step = Vector2.Distance(last, tug.Offset);
                jolt = Mathf.Max(jolt, step);
                fastest = Mathf.Max(fastest, step / Mathf.Max(Time.deltaTime, 1e-4f));
                last = tug.Offset;
            }
            Say($"gale, own deck: ashore thrown up to {most:0.00} m; back aboard the greatest step {jolt:0.000} m, {fastest:0.00} m/s");
            // The same allowance as a step of the plain test: 4 cm in a sixtieth of a second.
            Assert.Less(fastest, 0.04f * 60f, "her picture jumps under him");
            Assert.AreEqual(0f, tug.Offset.magnitude, 1e-5f, "she comes to rest under him");
        }
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator InAGale_TheThrowAndTheTideAddUp_AtEveryWater()
        {
            yield return Begin();
            var failures = new List<string>();
            PutHer(StPetersBuilder.DoryMooredPos);
            yield return Hold(0f);
            yield return StandAtThePierHead();
            var line = _dory.GetComponent<BoatMooring>();
            if (!line.IsMoored && !line.IsMadeFast)
            {
                line.Hold(_player);
                yield return Frames(5);
                line.Root(_player.position);
            }
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(line.IsMoored || line.IsMadeFast, "on her line");
            GameServices.Clock.TimeScale = 1f;
            GameServices.Clock.IsPaused = false;
            GameObject landry = MooredIn(StPeters)[0].gameObject;
            var hers = _dory.GetComponent<MooredTug>();
            var sea = _dory.GetComponent<HullTideRide>();
            foreach (float water in Waters)
            {
                GameServices.Environment = new HardWind(_sea, water, new Vector2(22f, 10f));
                yield return new WaitForSeconds(4f);
                foreach (GameObject boat in new[] { _dory, landry })
                {
                    var tug = boat.GetComponent<MooredTug>();
                    var ride = boat.GetComponent<HullTideRide>();
                    float most = 0f, worst = 0f;
                    for (int i = 0; i < 240; i++)
                    {
                        yield return null;
                        worst = Mathf.Max(worst, Mathf.Abs(PictureHeight(boat) - ride.ScreenRiseNow() - tug.Offset.y));
                        most = Mathf.Max(most, tug.Offset.magnitude);
                    }
                    Say($"gale {boat.name}, water {water:0.0}: thrown up to {most:0.00} m, sea {ride.ScreenRiseNow():0.00} m, left over {worst:0.00} m");
                    if (worst > 0.2f) failures.Add($"{boat.name}, water {water:0.0}: {worst:0.00} m of her height is nobody's");
                    if (most < 0.03f && !ride.IsAgroundNow()) failures.Add($"{boat.name}, water {water:0.0}: the gale does not stir her");
                }
                bool drawn = false;
                foreach (LineRenderer rope in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
                {
                    if (rope.name != "MooringRope" || rope.transform.parent != _dory.transform || !rope.enabled || rope.positionCount == 0) continue;
                    drawn = true;
                    Vector2 owed = (Vector2)_dory.transform.position + hers.Offset + Vector2.up * sea.ScreenRiseNow();
                    float off = Vector2.Distance(rope.GetPosition(rope.positionCount - 1), owed);
                    if (off > 0.1f) failures.Add($"water {water:0.0}: her line ends {off:0.00} m off her as she is drawn");
                }
                if (!drawn) failures.Add($"water {water:0.0}: her line is not drawn");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}