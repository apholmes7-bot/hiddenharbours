using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The neighbours' fleet when the services go away under it, as they do between two sessions: it looks
    /// at them only twice a second, and must sit still until it has looked.</summary>
    public class AmbientFleetServicesGonePlayTests
    {
        private const string Region = "StPeters";
        private const string After = "AfterAmbientFleet";
        private const float SettleSeconds = 5f;
        private static readonly FieldInfo NextGateCheck =
            typeof(AmbientFleetPresenter).GetField("_nextGateCheck", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo Library =
            typeof(AmbientFleetPresenter).GetField("_library", BindingFlags.Instance | BindingFlags.NonPublic);

        private AmbientFleetPresenter _fleet;
        private bool _mine;

        private sealed class Noon : IGameClock
        {
            public double TotalSeconds => GameServices.SecondsPerDay * 0.5;
            public GameTime Now => default;
            public Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 12f;
            public float DayFraction => 0.5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class CalmSea : IEnvironmentService
        {
            public int WorldSeed => 7;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
        }

        private sealed class DeepWater : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => -10f;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameServices.Reset();
            Scene left = SceneManager.GetSceneByName(Region);
            if (left.IsValid() && left.isLoaded) yield return PutAway(left);
            SceneManager.SetActiveScene(SceneManager.CreateScene(Region));
            _fleet = AmbientFleetPresenter.Instance;
            _mine = _fleet == null;
            if (!_mine) yield break;
            _fleet = new GameObject("Fleet").AddComponent<AmbientFleetPresenter>();
            Library.SetValue(_fleet, Resources.Load<AmbientFleetLibrary>(AmbientFleetLibrary.ResourcesPath));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameServices.Reset();
            if (_fleet != null)
            {
                NextGateCheck.SetValue(_fleet, 0f);
                yield return null;                       // the fleet sees that it is over and stands down
                if (_mine) Object.DestroyImmediate(_fleet.gameObject);
            }
            yield return PutAway(SceneManager.GetSceneByName(Region));
        }

        private static IEnumerator PutAway(Scene scene)
        {
            Scene after = SceneManager.GetSceneByName(After);
            if (!after.IsValid() || !after.isLoaded) after = SceneManager.CreateScene(After);
            SceneManager.SetActiveScene(after);
            yield return SceneSettle.Unload(scene);
        }

        [UnityTest]
        public IEnumerator WithTheSeaGoneAndAClockStillThere_TheFleetWaits()
        {
            GameServices.Clock = new Noon();
            GameServices.Environment = new CalmSea();
            GameServices.TidalTerrain = new DeepWater();
            var seen = new List<RadarContact>();
            float until = Time.realtimeSinceStartup + SettleSeconds;
            while (_fleet.RadarContactsInto(Vector2.zero, 10000f, seen) == 0 && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsNotEmpty(seen, "premise: the neighbours are out");

            NextGateCheck.SetValue(_fleet, float.MaxValue);          // it has just looked
            GameServices.Reset();
            GameServices.Clock = new Noon();                         // the next session's clock comes first
            for (int i = 0; i < 3; i++) yield return null;           // an exception in its frame fails this test
        }
    }
}
