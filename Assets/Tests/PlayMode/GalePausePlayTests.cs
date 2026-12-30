using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // A pause in a gale: the smoke hangs, the plants' own time stands, and both go on from the same moment. And what
    // the smoke is drawn as.
    public class GalePausePlayTests
    {
        private sealed class Clock : IGameClock
        {
            public double TotalSeconds => 1000.0;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 15f;
            public float DayFraction => 0.6f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Blow : IEnvironmentService
        {
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(new Vector2(14f, 3f), Vector2.zero, 0f, SeaState.Gale, 1f);
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        private Clock _clock;
        private GameObject _chimney;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            GameServices.Clock = _clock = new Clock();
            GameServices.Environment = new Blow();
            _chimney = new GameObject("chimney");
            _chimney.AddComponent<ChimneySmoke>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_chimney);
            GameServices.Reset();
            Shader.SetGlobalVector("_WindWorld", Vector4.zero);
        }

        private List<SpriteRenderer> Puffs() => _chimney.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("puff")).ToList();

        private static IEnumerator Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        [UnityTest]
        public IEnumerator InAPause_TheSmokeHangs_AndThePlantsTimeStands_AndBothGoOnWithoutAJump()
        {
            yield return Run(3f);
            var was = Puffs().ToDictionary(r => r, r => r.transform.position);
            float sway = Shader.GetGlobalFloat("_SwaySeconds");
            Assert.Greater(was.Count, 6, "control: it smokes");
            Assert.Greater(sway, 1f, "control: the plants' time runs");
            _clock.IsPaused = true;
            yield return Run(2f);
            var now = Puffs();
            Assert.AreEqual(was.Count, now.Count, "it smokes on in a pause");
            foreach (SpriteRenderer r in now) Assert.AreEqual(was[r], r.transform.position, "a puff drifts on in a pause");
            Assert.AreEqual(sway, Shader.GetGlobalFloat("_SwaySeconds"), 1e-4f, "the plants thrash on in a pause");
            _clock.IsPaused = false;
            yield return null;
            Assert.Less(Shader.GetGlobalFloat("_SwaySeconds") - sway, 0.5f, "they jump when the game goes on");
        }

        [UnityTest]
        public IEnumerator TheTornPlume_IsWholePixels_OfFewTones_AndJoined()
        {
            yield return Run(4f);
            for (int look = 0; look < 5; look++)
            {
                yield return Run(0.4f);
                List<SpriteRenderer> puffs = Puffs();
                Assert.Greater(puffs.Count, 12);
                foreach (SpriteRenderer r in puffs)
                {
                    Assert.AreEqual(Vector3.one, r.transform.localScale, "stretched off the pixel grid");
                    Vector3 low = r.bounds.min * 32f;
                    Assert.AreEqual(Mathf.Round(low.x), low.x, 0.01f, "off the grid");
                    Assert.AreEqual(Mathf.Round(low.y), low.y, 0.01f, "off the grid");
                }
                Assert.AreEqual(2, puffs.Select(r => (Color32)r.color).Distinct().Count(), "its own tone and the paler step, and no others");
                Assert.IsTrue(puffs.All(r => r.color.a == 1f), "it fades instead of thinning by its puffs");
                // Along the wind from the flue each puff touches one before it, till they get few and part at the end.
                float Wide(float lo, float hi)
                {
                    float x0 = puffs.Min(r => r.bounds.center.x), x1 = puffs.Max(r => r.bounds.center.x);
                    return puffs.Where(r => (r.bounds.center.x - x0) / (x1 - x0) >= lo && (r.bounds.center.x - x0) / (x1 - x0) <= hi).Max(r => r.bounds.size.x);
                }
                Assert.Less(Wide(0.9f, 1f), Wide(0.2f, 0.6f), "it does not get smaller toward its end");
                puffs.Sort((a, b) => a.bounds.center.x.CompareTo(b.bounds.center.x));
                float reached = puffs[0].bounds.max.x, end = puffs[puffs.Count - 1].bounds.max.x, gap = 0f;
                float body = Mathf.Lerp(puffs[0].bounds.min.x, end, 0.45f), tail = 0f;   // from here on they shrink and end
                foreach (SpriteRenderer r in puffs)
                {
                    if (r.bounds.min.x < body) gap = Mathf.Max(gap, r.bounds.min.x - reached); else tail = Mathf.Max(tail, r.bounds.min.x - reached);
                    reached = Mathf.Max(reached, r.bounds.max.x);
                }
                Assert.LessOrEqual(gap, 0.1f, $"the plume comes apart ({gap:0.00} m)");
                Assert.LessOrEqual(tail, 0.8f, $"a puff flies by itself at the end ({tail:0.00} m off)");
                Assert.Greater(end - _chimney.transform.position.x, 3f, "it is not torn down the wind");
            }
        }
    }
}