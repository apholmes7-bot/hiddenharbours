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
    /// Plates of Monique Landry's lobster boat in the real St Peters scene, through the game's own camera: on her
    /// swing mooring at dawn, alongside before she goes, hauling, under way on two headings with her crates aboard,
    /// landing and lying alongside in daylight with the dory and the arrival berth in frame, and back on her
    /// mooring. GPU only; CI skips it. The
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
        /// <summary>The hour the stage is lit at before the plates seek theirs (a plain daylight hour).</summary>
        private const float StageHour = 9f;
        /// <summary>Days looked through for one with a catch to land.</summary>
        private const int MaxDaysAhead = 8;
        /// <summary>Frames the presenter is given to build a day after a seek.</summary>
        private const int SettleFrames = 4;
        /// <summary>Clock seconds after her first haul before the first under-way plate.</summary>
        private const double PassageLeadSeconds = 20.0;
        private const double PassageScanSeconds = 2.0;
        /// <summary>How far apart the two under-way plates' headings are, at least.</summary>
        private const float MinHeadingSpreadDegrees = 90f;
        /// <summary>Clock seconds before she slips her mooring that the mooring plate is taken.</summary>
        private const double MooringLeadSeconds = 10.0;

        private WharfNightStage _stage;
        private bool _autoBindWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Let go of every day the real scene bound before the scene goes, so the shared presenter is left
            // as found for the test after this one (it would refuse to bind a day still bound here).
            NpcPotBoats.AutoBind = false;
            NpcPotBoats boats = NpcPotBoats.Instance;
            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (boats != null && library != null)
                foreach (NpcPotDayDef d in library.Days)
                    if (d != null) boats.Unbind(d.Id);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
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
            yield return _stage.SetNight(StageHour);   // a settled day light; the plates seek their own hours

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
            double dawn = (def.DepartHour - DawnLeadHours) / 24.0 * day;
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

            // The wharf head between the dory and the arrival berth: both, her berth and her mooring in one frame.
            Vector2 head = (Vector2)(HiddenHarbours.App.Editor.StPetersBuilder.DoryMooredPos
                                     + HiddenHarbours.App.Editor.StPetersBuilder.DockZonePos) * 0.5f;
            Vector2 harbour = Vector2.Lerp(head, NpcPotDay.RestPosition(def), 0.5f);
            yield return Shoot("r4-1-on-her-mooring-at-dawn.png", today.ActiveFromSeconds - MooringLeadSeconds, () => harbour);
            yield return Shoot("r4-2-alongside-before-she-goes.png", (today.AlongsideFromSeconds + today.DepartSeconds) * 0.5, () => head);
            yield return Shoot("r4-3-hauling-at-her-pots.png", (today.HaulStart[lastPot] + today.HaulEnd[lastPot]) * 0.5,
                               () => hull.transform.position);

            // Two moments under way on headings at least a quarter turn apart, after the first haul (crates aboard).
            double firstAt = -1, secondAt = -1;
            float firstHeading = 0f;
            for (double t = today.HaulEnd[0] + PassageLeadSeconds; t < today.ReturnSeconds && secondAt < 0; t += PassageScanSeconds)
            {
                NpcPotBoatPose p = today.PoseAt(t);
                if (!p.UnderWay) continue;
                if (firstAt < 0) { firstAt = t; firstHeading = p.HeadingDegrees; }
                else if (Mathf.Abs(Mathf.DeltaAngle(p.HeadingDegrees, firstHeading)) >= MinHeadingSpreadDegrees) secondAt = t;
            }
            Assert.That(secondAt, Is.GreaterThan(0), "she never turns a quarter turn under way");
            yield return Shoot($"r4-4-under-way-heading-{Mathf.RoundToInt(Mathf.Repeat(firstHeading, 360f))}.png", firstAt, () => hull.transform.position);
            float secondHeading = today.PoseAt(secondAt).HeadingDegrees;
            yield return Shoot($"r4-5-under-way-heading-{Mathf.RoundToInt(Mathf.Repeat(secondHeading, 360f))}.png", secondAt, () => hull.transform.position);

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
            yield return Shoot("r4-landing.png", onWharf, () => head);
            if (down > 0) yield return Shoot("r4-7-crates-down-on-the-wharf.png", down + 0.5, () => plan.CounterPosition);
            if (today.LeavesBerthSeconds > plan.EndSeconds)
                yield return Shoot("r4-alongside-in-daylight.png", (plan.EndSeconds + today.LeavesBerthSeconds) * 0.5, () => head);
            yield return Shoot("r4-8-back-on-her-mooring.png", today.ActiveUntilSeconds + 5.0, () => harbour);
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
