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