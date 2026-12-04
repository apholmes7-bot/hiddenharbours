using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of Monique Landry's lobster boat in the real St Peters scene, through the game's own camera: at her
    /// mooring at dawn, hauling at her string, and her crates going up onto the wharf. GPU only; CI skips it. The
    /// plates land under the temporary cache path and are never committed.
    /// </summary>
    public sealed class StPetersIslandBoatPlatePlayTests
    {
        private const string SceneName = "StPeters";
        private const string PlateDir = "stp-island-boat";
        private const string DefId = "potday.stp_landry_monique";
        private const float SettleRealSeconds = 0.5f;
        /// <summary>How long before her hour the dawn plate is taken, in game hours.</summary>
        private const float DawnLeadHours = 0.75f;
        /// <summary>Days looked through for one with a catch to land.</summary>
        private const int MaxDaysAhead = 8;
        /// <summary>Frames the presenter is given to build a day after a seek.</summary>
        private const int SettleFrames = 4;

        private WharfNightStage _stage;
        private bool _autoBindWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            NpcPotBoats.AutoBind = _autoBindWas;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HerDay_FromTheMooringToTheWharf()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            Assert.IsNotNull(library);
            NpcPotDayDef def = null;
            foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == DefId) def = d;
            Assert.IsNotNull(def, DefId);

            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage(SceneName, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(def.DepartHour - DawnLeadHours);

            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
            Assert.IsNotNull(hull, $"the scene has no moored boat for {def.OwnerId}");

            NpcPotBoats.AutoBind = true;
            float until = Time.realtimeSinceStartup + 3f;
            while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(DefId)) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(DefId), "she was not bound in the real scene");
            NpcPotBoats boats = NpcPotBoats.Instance;

            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            double day = config.SecondsPerDay;
            int dayIndex = NpcPotDay.DayIndexOf(clock.TotalSeconds, day);

            // A fresh world draws a fresh seed, so a given day may land nothing: take the first of the next few
            // days that has a catch to land, at the same dawn hour.
            double dawn = clock.TotalSeconds - dayIndex * day;
            for (int ahead = 0; ahead < MaxDaysAhead; ahead++)
            {
                clock.SeekTo((dayIndex + ahead) * day + dawn);
                for (int f = 0; f < SettleFrames; f++) yield return null;
                NpcPotLanding probe = boats.LandingOf(DefId);
                if (probe != null && probe.HasLanding) { dayIndex += ahead; break; }
            }
            clock.SeekTo(dayIndex * day + dawn);
            for (int f = 0; f < SettleFrames; f++) yield return null;
            NpcPotDay today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, dayIndex, day,
                                              config.DaysPerSeason, config.StartDayOfYear);
            Assert.That(today.Fishing, Is.True, $"day {dayIndex} is in her season");
            int lastPot = today.PotCount - 1;   // by the last haul the morning's keepers are in her crates

            yield return Shoot("r2-1-moored-at-dawn.png", clock.TotalSeconds, () => hull.transform.position);
            yield return Shoot("r2-2-hauling-at-her-pots.png", (today.HaulStart[lastPot] + today.HaulEnd[lastPot]) * 0.5,
                               () => hull.transform.position);

            NpcPotLanding plan = boats.LandingOf(DefId);
            Assert.IsNotNull(plan);
            Assert.IsTrue(plan.HasLanding, "she has a catch to land on the plate day");
            double onWharf = -1, down = -1;
            for (double t = plan.StartSeconds; t < plan.SoldAtSeconds && down < 0; t += 0.25)
            {
                NpcLandingMoment m = plan.MomentAt(t);
                if (onWharf < 0 && m.Ashore && m.Crate >= 0 && !m.OnLadder) onWharf = t + 1.0;
                if (plan.AtCounterAt(t) > 0) down = t;
            }
            Assert.That(onWharf, Is.GreaterThan(0), "she never carries a crate onto the wharf");
            yield return Shoot("r2-3-landing-on-the-wharf.png", onWharf, () => plan.MomentAt(onWharf).Position);
            if (down > 0) yield return Shoot("r2-4-crates-down-on-the-wharf.png", down + 0.5, () => plan.CounterPosition);
        }

        private IEnumerator Shoot(string name, double clockSeconds, System.Func<Vector2> focus)
        {
            GameServices.Clock.SeekTo(clockSeconds);
            Time.timeScale = 1f;
            float until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            yield return _stage.FrameOn(focus());
            _stage.SavePlate(name, _stage.Capture());
            Debug.Log($"[{PlateDir}] {name}: clock {GameServices.Clock.HourOfDay:0.00} h, focus {focus()}");
        }
    }
}
