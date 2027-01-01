using System;
using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Whatever lives in the world reads the wind, the tide and the weather many times a second. No read
    /// makes garbage: not while the hours go by, not after the clock has jumped on or back (a night slept through,
    /// another save loaded), with a region's own wind joined or without.</summary>
    public class EnvironmentReadAllocationTests
    {
        private sealed class SeekClock : IGameClock
        {
            public double TotalSeconds { get; set; }
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => (int)(TotalSeconds / 1800.0);
            public int DayOfSeason => DayIndex + 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => DayFraction * 24f;
            public float DayFraction => (float)(TotalSeconds / 1800.0 % 1.0);
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _go;
        private SeekClock _clock;
        private EnvironmentService _service;

        [SetUp]
        public void Wire()
        {
            GameServices.Reset();
            _clock = new SeekClock();
            GameServices.Clock = _clock;
            GameServices.Config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            _go = new GameObject("a service whose name is read");
            _go.SetActive(false);
            _service = _go.AddComponent<EnvironmentService>();
            Set("_config", GameServices.Config);
            GameServices.Environment = _service;
        }

        [TearDown]
        public void Unwire()
        {
            Object.DestroyImmediate(_go);
            GameServices.Reset();
        }

        private void Set(string field, object value) => typeof(EnvironmentService).GetField(field, Hidden).SetValue(_service, value);

        [Test]
        public void NoReadOfTheWeatherMakesGarbage_ThroughTheHoursAndAcrossJumps(
            [Values(true, false)] bool ownWind, [Values(true, false)] bool drawnSeed)
        {
            Assert.That(() => { GC.KeepAlive(new byte[1024]); }, Is.AllocatingGCMemory(), "control: the recorder records");
            if (ownWind)
            {
                Set(StPetersLayerRefresh.WindField, AssetDatabase.LoadAssetAtPath<WindProfileDef>(StPetersLayerRefresh.WindAssetPath));
                _service.StandIn("region.st_peters");
            }
            if (drawnSeed)
            {
                // a game of its own: the authored weather, the change to its own on the eighth day, and after it
                var save = new NeighbourTalkFakes.Save();
                save.Data.WorldSeed = _service.FairSeed(2026);
                GameServices.Save = save;
                Assert.AreNotEqual(WorldSeeds.Authored, _service.WorldSeed);
            }
            float sum = 0f;
            var parts = new (string Name, TestDelegate Read)[]
            {
                ("the sample", () => sum += _service.Sample().WindVector.x),
                ("the wind at a time", () => sum += _service.WaveWindAt(_clock.TotalSeconds).Wind.x),
                ("the sight at a time", () => sum += ((IVisibilitySource)_service).VisibilityAt(_clock.TotalSeconds)),
                ("the thick air at a time", () => sum += ((IVisibilitySource)_service).AirClarityAt(_clock.TotalSeconds)),
                ("the sea state at a time", () => sum += ((IEnvironmentService)_service).SeaState01At(_clock.TotalSeconds)),
                ("the seeds", () => sum += _service.WorldSeed + _service.WeatherSeeds.Own),
                ("the tide", () => sum += ((IEnvironmentService)_service).TideHeightAt(_clock.TotalSeconds)),
                ("the water level", () => sum += ((IEnvironmentService)_service).WaterLevelAt(_clock.TotalSeconds)),
                ("the snow", () => sum += GameServices.SnowToday.Cover),
                ("the rain", () => sum += LocalWeather.Rain(LocalWeather.Precipitation(0.5f))),
            };
            // On through a day and a half, then back to its start, on by a week, and back again.
            var times = new List<double>();
            foreach (double from in new[] { 600.0, 600.0, 600.0 + 7 * 1800.0, 600.0 })
                for (int i = 0; i < 36; i++) times.Add(from + i * 75.0);
            foreach (var part in parts) part.Read();   // compiled, and its first look at the services done

            var wrong = new List<string>();
            foreach (var part in parts)
            {
                int garbage = 0;
                string first = null;
                foreach (double t in times)
                {
                    _clock.TotalSeconds = t;
                    if (!new AllocatingGCMemoryConstraint().ApplyTo(part.Read).IsSuccess) continue;
                    garbage++;
                    first ??= $"{t:0} s";
                }
                if (garbage > 0) wrong.Add($"{part.Name}: {garbage} of {times.Count} reads, first at {first}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}