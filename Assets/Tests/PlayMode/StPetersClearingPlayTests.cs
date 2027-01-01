#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The weather clearing over St Peters, fog or storm: one played change from one signal, which holds in a
    /// pause and is simply done after a sleep or a load. Stepped by hand on a clock the test keeps.</summary>
    public class StPetersClearingPlayTests
    {
        const string GateFlag = "st_peters.weather_turned";
        const string Region = StPetersLayerRefresh.StPetersRegionId;

        sealed class FlagSave : ISaveService
        {
            readonly HashSet<string> _flags = new HashSet<string> { "st_peters.first_week" };
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => _flags.Contains(key);
            public void SetFlag(string key, bool value) { if (value) _flags.Add(key); else _flags.Remove(key); }
            public void Save() { }
        }

        sealed class HandClock : IGameClock
        {
            public double T = 1000;
            public double TotalSeconds => T;
            public double FlowSeconds => T;
            public GameTime Now => new GameTime(T);
            public bool IsPaused { get; set; }
            public bool IsHeld { get; set; }
            public float TimeScale { get; set; } = 1f;
            public int DayIndex => 0;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => 0.5f;
            public float HourOfDay => 12f;
        }

        CampaignBarrierDirector _director;
        FogBankDef _fog;
        FlagSave _save;
        HandClock _clock;
        GameObject _feet;
        int _cleared;

        static T[] All<T>() where T : Object => Resources.LoadAll<T>(CampaignBarrierDirector.ResourcesFolder);
        void OnCleared(WeatherCleared e) => _cleared++;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _director = CampaignBarrierDirector.Instance;
            _director.enabled = false;   // stepped by hand
            _director.enabled = true;
            _director.LoadWalls(All<CampaignBarrierDef>());
            _director.LoadClearings(All<WeatherClearingDef>());
            _fog = Object.Instantiate(All<FogBankDef>().Single());
            _fog.StandsInsteadOfStorm = true;
            _director.LoadFog(_fog);
            GameServices.Save = _save = new FlagSave();
            GameServices.Clock = _clock = new HandClock();
            GameServices.CurrentRegionId = Region;
            _feet = new GameObject("ClearingFeet");
            GameServices.PlayerTransform = _feet.transform;
            _cleared = 0;
            EventBus.Subscribe<WeatherCleared>(OnCleared);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<WeatherCleared>(OnCleared);
            _director.LoadFog(All<FogBankDef>());
            _director.LoadClearings(All<WeatherClearingDef>());
            Object.DestroyImmediate(_fog);
            Object.DestroyImmediate(_feet);
            GameServices.Reset();
            LocalWeather.Clear();
        }

        void Run(double seconds) { for (double t = 0; t < seconds; t += 0.1) { _clock.T += 0.1; _director.Step(); } }

        [Test]
        public void TheGateOpensAsHeSleeps_AndTheFogLifts_OnceAndForGood()
        {
            _director.Step();
            _save.SetFlag(GateFlag, true);
            _director.Step();
            Assert.IsTrue(_director.Clearing);
            Assert.AreEqual(1f, LocalWeather.Fog.Strength01, 1e-3f, "it lies on the island first");
            Assert.Greater(LocalWeather.Fog.BankMetres, 380f);

            float bank = float.MaxValue, sees = 0f, left = 2f, widest = 0f;
            for (int i = 0; i < 400 && _director.Clearing; i++)
            {
                Run(0.1);
                if (!_director.Clearing) break;
                LocalFog fog = LocalWeather.Fog;
                Assert.LessOrEqual(fog.BankMetres, bank + 1e-3f); Assert.GreaterOrEqual(fog.SeeMetres, sees - 1e-3f);
                Assert.LessOrEqual(fog.Strength01, left + 1e-3f);
                if (left <= 1f) widest = Mathf.Max(widest, left - fog.Strength01);
                bank = fog.BankMetres; sees = fog.SeeMetres; left = fog.Strength01;
            }
            Assert.Less(left, 0.02f, "gone before it is taken away");
            Assert.Less(widest, 0.03f, "and never by a jump");
            Assert.AreEqual(1, _cleared);
            Run(60);
            Assert.IsFalse(_director.Clearing);
            Assert.IsFalse(LocalWeather.Fog.Showing);
            Assert.AreEqual(1, _cleared);
        }

        [Test]
        public void TheStormDrawsOff_TheRainBeforeTheWindAndTheSea()
        {
            _fog.StandsInsteadOfStorm = false;
            _director.Step();
            EventBus.Publish(new WeatherClearingRequested(Region, fromFull: true));
            _director.Step();
            Assert.Greater(LocalWeather.Squall.Rain01, 0.7f);
            float full = LocalWeather.Current.Strength01;
            Run(0.5 * 35);
            Assert.AreEqual(0f, LocalWeather.Squall.Rain01, 1e-3f, "the rain has stopped");
            Assert.That(LocalWeather.Current.Strength01, Is.InRange(0.3f * full, 0.7f * full), "the sea is still going down");
            Run(0.5 * 35 + 1);
            Assert.IsFalse(LocalWeather.Active || LocalWeather.SquallActive);
            Assert.AreEqual(1, _cleared);
        }

        [Test]
        public void APauseHoldsIt_ASleepFindsItDone_AndALoadNeverPlaysIt()
        {
            EventBus.Publish(new WeatherClearingRequested(Region, fromFull: true));
            Run(10);
            float at = _director.Clearing01, bank = LocalWeather.Fog.BankMetres;
            Assert.That(at, Is.InRange(0.2f, 0.35f));
            for (int i = 0; i < 500; i++) _director.Step();   // the clock stands still
            Assert.AreEqual(at, _director.Clearing01);
            Assert.AreEqual(bank, LocalWeather.Fog.BankMetres);

            _clock.T += 600; _director.Step();
            Assert.IsFalse(_director.Clearing);
            Assert.IsFalse(LocalWeather.Fog.BankMetres > 200f);

            var later = new FlagSave();
            later.SetFlag(GateFlag, true);
            GameServices.Save = later;   // another game, its gate long open
            _director.Step(); _director.Step();
            Assert.IsFalse(_director.Clearing);
            Assert.IsFalse(LocalWeather.Fog.Showing);
        }

        [Test]
        public void AnotherGameLoadedInTheMiddleOfIt_EndsIt()
        {
            EventBus.Publish(new WeatherClearingRequested(Region, fromFull: true));
            Run(5);
            Assert.IsTrue(_director.Clearing);
            GameServices.Save = new FlagSave();
            _director.Step();
            Assert.IsFalse(_director.Clearing);
            Assert.AreEqual(0, _cleared, "it was left, not finished");
        }

        [Test]
        public void WithNothingAuthoredToClear_NothingStarts()
        {
            GameServices.CurrentRegionId = "region.nowhere";
            Assert.IsFalse(_director.BeginClearing(true, false));
        }
    }
}
#endif
