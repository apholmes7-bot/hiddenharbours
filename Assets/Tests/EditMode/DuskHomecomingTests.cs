using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A lobster boat comes home at dusk</b> (owner 12-15). Monique Landry hauls half her day's pots in the
    /// morning, lands them, lies on her mooring, and goes out again in the afternoon for the rest: on every hauling
    /// day in season she comes up the passage and is fast at her berth between 19:15 and 20:00, lands, and goes back
    /// to her mooring before midnight. Every pot is still hauled once a day. Out of season nothing moves; setting
    /// day is one trip as before. All of it is a pure function of the seed and the clock. Plus the wake's Core
    /// contract for a boat that is not the player's.
    /// </summary>
    public class DuskHomecomingTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const float DuskFromHour = 19.25f, DuskByHour = 20f;
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321, 12345 };
        /// <summary>How far from her berth or mooring her helmed harbour moves reach (her first and last harbour marks).</summary>
        private const float HelmedReachMeters = 25f;

        private NpcPotDayDef _def;
        private int _daysPerSeason, _startDayOfYear;
        private double _day;

        [SetUp]
        public void SetUp()
        {
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(StPetersLayerRefresh.MoniqueDayPath);
            Assert.IsNotNull(_def);
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(config);
            _daysPerSeason = config.DaysPerSeason;
            _startDayOfYear = config.StartDayOfYear;
            _day = config.SecondsPerDay;
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(FishSpeciesDef)}", new[] { "Assets/_Project/Data/Fish" }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
        }

        [TearDown]
        public void TearDown()
        {
            WakeSources.Clear();
            FishSpeciesRegistry.Reset();
        }

        private NpcPotDay Build(int seed, int day) => NpcPotDay.Build(_def, seed, day, _day, _daysPerSeason, _startDayOfYear);
        private float HourOf(NpcPotDay d, double t) => (float)((t - d.DayStartSeconds) / _day * 24.0);
        private bool Open(int day) => NpcPotDay.FishesOn(_def, day, _daysPerSeason, _startDayOfYear);

        [Test]
        public void HerDay_IsSplit_AsData()
        {
            Assert.That(NpcPotDay.SplitsTheDay(_def), Is.True, "her Def asks for an afternoon trip");
            Assert.That(_def.SecondTripPots, Is.InRange(1, _def.PotCount - 1));
            Assert.That(_def.SecondTripDepartHour, Is.GreaterThan(_def.DepartHour));
        }

        [Test]
        public void OnEveryHaulingDayInSeason_SheComesHomeAtDusk_ThenToHerMooring()
        {
            int hauling = 0, mooredDays = 0;
            var alongsideDays = new System.Collections.Generic.List<string>();
            foreach (int seed in Seeds)
            {
                for (int d = 0; d < _daysPerSeason * 4; d++)
                {
                    if (!Open(d) || !Open(d - 1)) continue;
                    hauling++;
                    NpcPotDay today = Build(seed, d);
                    Assert.That(today.TripDepartSeconds.Length, Is.EqualTo(2), $"seed {seed} day {d}");
                    float home = HourOf(today, today.ReturnSeconds);
                    Assert.That(home, Is.InRange(DuskFromHour, DuskByHour), $"seed {seed} day {d}: fast at her berth at {home:0.00} h");

                    // Coming up the passage before, alongside her berth after, on her mooring at the end of the day.
                    NpcPotBoatPose coming = today.PoseAt(today.ReturnSeconds - 30.0);
                    Assert.That(coming.Stage, Is.EqualTo(NpcPotBoatStage.PassageHome).Or.EqualTo(NpcPotBoatStage.MakingFast));
                    NpcPotBoatPose fast = today.PoseAt(today.ReturnSeconds + 1.0);
                    Assert.That(fast.Stage, Is.EqualTo(NpcPotBoatStage.AtBerth));
                    Assert.That((fast.Position - _def.BerthPosition).magnitude, Is.LessThan(0.01f), "at her berth");
                    Assert.That(today.LeavesBerthSeconds, Is.GreaterThan(today.ReturnSeconds));
                    Assert.That(today.FitsTheDay(_day), Is.True, $"seed {seed} day {d}: on her mooring before midnight");
                    NpcPotBoatPose night = today.PoseAt(today.DayStartSeconds + _day - 1.0);
                    Assert.That(night.Stage, Is.EqualTo(NpcPotBoatStage.AtMooring));
                    Assert.That((night.Position - _def.MooringPosition).magnitude, Is.LessThan(0.01f));

                    // Between the trips she lands, then lies on her mooring, then comes alongside before she goes.
                    double first = today.TripReturnSeconds[0], second = today.TripDepartSeconds[1];
                    Assert.That(second - first, Is.GreaterThanOrEqualTo(NpcPotLanding.LongestSeconds(_def)), "the morning landing is done first");
                    // Between them she is never back out on a passage, and she lies a while on her mooring. (A single
                    // midpoint sample read this too finely: it could fall in her harbour run or her making fast.)
                    bool moored = false;
                    for (double t = first; t < second; t += 5.0)
                    {
                        NpcPotBoatStage s = today.PoseAt(t).Stage;
                        Assert.That(s, Is.EqualTo(NpcPotBoatStage.AtBerth).Or.EqualTo(NpcPotBoatStage.AtMooring)
                                         .Or.EqualTo(NpcPotBoatStage.Harbour).Or.EqualTo(NpcPotBoatStage.MakingFast),
                                    $"seed {seed} day {d}: still between her trips at {HourOf(today, t):0.00} h");
                        moored |= s == NpcPotBoatStage.AtMooring;
                    }
                    // On a day her morning comes home late there is no time to run out to the mooring and back before
                    // the afternoon cast-off, and she waits alongside (NpcPotDay.BetweenTrips); most days she moors.
                    if (moored) mooredDays++;
                    else alongsideDays.Add($"seed {seed} day {d}");
                    NpcPotBoatPose before = today.PoseAt(second - 1.0);
                    Assert.That(before.Stage, Is.EqualTo(NpcPotBoatStage.AtBerth), "alongside before the afternoon cast-off");
                }
            }
            Assert.That(hauling, Is.GreaterThan(20), "enough hauling days were looked at");
            TestContext.WriteLine($"moored between trips on {mooredDays} of {hauling} hauling days; alongside: {string.Join(", ", alongsideDays)}");
            Assert.That(mooredDays, Is.GreaterThanOrEqualTo(hauling * 3 / 4),
                        $"she lies on her mooring between her trips on most days; alongside on {string.Join(", ", alongsideDays)}");
        }

        [Test]
        public void EveryPot_IsStillHauledOnceADay_TheLastOnTheAfternoonTrip()
        {
            int d = FirstHaulingDay();
            foreach (int seed in Seeds)
            {
                NpcPotDay today = Build(seed, d);
                int afternoonFrom = _def.PotCount - _def.SecondTripPots;
                for (int i = 0; i < _def.PotCount; i++)
                {
                    Assert.That(today.HaulStart[i], Is.GreaterThan(today.GaffStart[i]));
                    Assert.That(today.SetEnd[i], Is.GreaterThan(today.SetStart[i]));
                    if (i > 0) Assert.That(today.GaffStart[i], Is.GreaterThan(today.SetEnd[i - 1]), $"pot {i} after pot {i - 1}");
                    bool afternoon = i >= afternoonFrom;
                    Assert.That(today.GaffStart[i] > today.TripDepartSeconds[1], Is.EqualTo(afternoon),
                                $"seed {seed}: pot {i} is hauled on the {(afternoon ? "afternoon" : "morning")} trip");
                }
            }
        }

        [Test]
        public void SheLandsEachTrip_AndTheDayLandsEveryKeeper()
        {
            int d = FirstHaulingDay();
            int split = 0, kept = 0;
            foreach (int seed in Seeds)
            for (int k = 0; k < 12; k++)
            {
                NpcPotDay today = Build(seed, d + k), yesterday = Build(seed, d + k - 1);
                if (!today.Fishing || today.SettingDay) continue;
                var caught = NpcPotDayCatch.Build(_def, seed, today, yesterday, SeasonOn(d + k), Tide, _day);
                NpcPotLanding landing = NpcPotLanding.Build(_def, today, caught);
                double end = today.DayStartSeconds + _day;
                int landed = 0;
                for (int g = 0; g < landing.GradeCount; g++) landed += landing.LandedAt(end, g);
                Assert.That(landed, Is.EqualTo(caught.KeptCount), $"seed {seed} day {d + k}: every keeper goes up the ladder");
                kept += caught.KeptCount;
                for (int v = 0; v < landing.VisitCount; v++)
                {
                    double start = landing.VisitStartSeconds(v);
                    Assert.That(start, Is.GreaterThanOrEqualTo(today.TripReturnSeconds[0]));
                    bool dusk = start >= today.ReturnSeconds;
                    if (!dusk) Assert.That(landing.VisitEndSeconds(v), Is.LessThanOrEqualTo(today.TripDepartSeconds[1]), "landed before she goes out again");
                    else Assert.That(landing.VisitEndSeconds(v), Is.LessThanOrEqualTo(today.LeavesBerthSeconds), "landed before she goes to her mooring");
                    Assert.That(landing.IsLandingAt(start + 0.5), Is.True);
                }
                if (landing.VisitCount == 2)
                {
                    split++;
                    Assert.That(landing.IsLandingAt((landing.VisitEndSeconds(0) + landing.VisitStartSeconds(1)) * 0.5), Is.False,
                                "she is not landing while she is at sea");
                }
            }
            Assert.That(split, Is.GreaterThan(0), "some day lands twice");
            Assert.That(kept, Is.GreaterThan(0), "she catches something");
        }

        [Test]
        public void OutOfSeason_NothingMoves_AndSettingDay_IsOneOuting()
        {
            int closed = -1, setting = -1;
            for (int d = 0; d < _daysPerSeason * 4 && (closed < 0 || setting < 0); d++)
            {
                if (!Open(d) && closed < 0) closed = d;
                if (Open(d) && !Open(d - 1) && setting < 0) setting = d;
            }
            Assert.That(closed, Is.GreaterThanOrEqualTo(0));
            Assert.That(setting, Is.GreaterThanOrEqualTo(0));
            foreach (int seed in Seeds)
            {
                NpcPotDay shut = Build(seed, closed);
                Assert.That(shut.Fishing, Is.False);
                Assert.That(shut.TripDepartSeconds.Length, Is.Zero);
                for (double t = shut.DayStartSeconds; t < shut.DayStartSeconds + _day; t += 60.0)
                {
                    Assert.That(shut.PoseAt(t).Stage, Is.EqualTo(NpcPotBoatStage.AtMooring));
                    Assert.That(shut.VelocityAt(t), Is.EqualTo(Vector2.zero));
                }
                NpcPotDay set = Build(seed, setting);
                Assert.That(set.SettingDay, Is.True);
                Assert.That(HourOf(set, set.ReturnSeconds), Is.LessThan(18f), "setting day is not split; she is home by the afternoon");
            }
        }

        [Test]
        public void HerDay_AndHerSpeed_AreTheSameForTheSameSeedAndDay()
        {
            int d = FirstHaulingDay() + 1;
            foreach (int seed in Seeds)
            {
                NpcPotDay a = Build(seed, d), b = Build(seed, d);
                CollectionAssert.AreEqual(a.TripDepartSeconds, b.TripDepartSeconds);
                CollectionAssert.AreEqual(a.TripReturnSeconds, b.TripReturnSeconds);
                for (double t = a.DayStartSeconds; t < a.DayStartSeconds + _day; t += 2.9)
                {
                    Assert.That(b.PoseAt(t).Position, Is.EqualTo(a.PoseAt(t).Position));
                    Assert.That(b.VelocityAt(t), Is.EqualTo(a.VelocityAt(t)));
                }
            }
            // A different seed moves her afternoon cast-off (the seeded spread), within its bound.
            NpcPotDay s0 = Build(0, d), s1 = Build(1, d);
            float spread = _def.DepartJitterMinutes / 60f;
            foreach (NpcPotDay x in new[] { s0, s1 })
                Assert.That(HourOf(x, x.TripDepartSeconds[1]), Is.InRange(_def.SecondTripDepartHour - spread - 1e-3f,
                                                                            _def.SecondTripDepartHour + spread + 1e-3f));
        }

        [Test]
        public void HerSpeed_IsHerLegsSpeed_UnderWay_AndZero_WhenStill()
        {
            int d = FirstHaulingDay();
            NpcPotDay today = Build(4242, d);
            int underWay = 0;
            for (double t = today.DayStartSeconds; t < today.DayStartSeconds + _day; t += 1.3)
            {
                NpcPotBoatPose pose = today.PoseAt(t);
                float speed = today.VelocityAt(t).magnitude;
                if (pose.Resting || pose.Stage == NpcPotBoatStage.Gaffing || pose.Stage == NpcPotBoatStage.Hauling
                    || pose.Stage == NpcPotBoatStage.DeckWork || pose.Stage == NpcPotBoatStage.Setting
                    || pose.Stage == NpcPotBoatStage.MakingFast)
                {
                    Assert.That(speed, Is.EqualTo(0f), $"still at {HourOf(today, t):0.00} h ({pose.Stage})");
                    continue;
                }
                if (pose.Stage != NpcPotBoatStage.PassageHome && pose.Stage != NpcPotBoatStage.PassageOut
                    && pose.Stage != NpcPotBoatStage.Harbour) continue;
                underWay++;
                bool known = Mathf.Abs(speed - _def.HarbourSpeed) < 1e-3f || Mathf.Abs(speed - _def.CruiseSpeed) < 1e-3f
                             || Mathf.Abs(speed - _def.WorkSpeed) < 1e-3f;
                // Helmed in harbour she gathers and sheds her way (StPetersBerthingTests): any speed up to harbour
                // speed, near her berth and mooring only.
                bool helmed = _def.HelmsAlongside && speed <= Mathf.Max(_def.HarbourSpeed, _def.AsternSpeed) + 1e-3f
                              && Mathf.Min((pose.Position - _def.BerthPosition).magnitude,
                                           (pose.Position - _def.MooringPosition).magnitude) < HelmedReachMeters;
                known |= helmed;
                Assert.That(known, Is.True, $"{speed} m/s at {HourOf(today, t):0.00} h is one of her Def's speeds");
            }
            Assert.That(underWay, Is.GreaterThan(0));
        }

        [Test]
        public void WakeSources_RegisterOnce_AndUnregister()
        {
            WakeSources.Clear();
            var go = new GameObject("wake-source-test");
            try
            {
                var source = go.AddComponent<HiddenHarbours.App.NpcPotWakeSource>();
                source.Configure(8.6f, 2500f);
                WakeSources.Register(source);
                WakeSources.Register(source);
                Assert.That(WakeSources.Count, Is.EqualTo(1), "registering twice is one source");
                Assert.That(WakeSources.At(0).WakeRoot, Is.SameAs(go.transform));
                Assert.That(WakeSources.At(0).WakeHullLengthMeters, Is.EqualTo(8.6f));
                WakeSources.Unregister(source);
                Assert.That(WakeSources.Contains(source), Is.False);
                Assert.That(WakeSources.Count, Is.Zero);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ASourceLyingStill_DrawsNoWake_EvenInATideway()
        {
            Vector2 current = new Vector2(0.4f, -0.2f);
            Assert.That(BoatWakeEmitter.SourceSpeedThroughWater(Vector2.zero, current), Is.EqualTo(0f));
            Assert.That(BoatWakeEmitter.SourceSpeedThroughWater(new Vector2(2.2f, 0f), Vector2.zero), Is.EqualTo(2.2f).Within(1e-5f));
            Assert.That(BoatWakeEmitter.SourceSpeedThroughWater(new Vector2(2.2f, 0f), current),
                        Is.EqualTo((new Vector2(2.2f, 0f) - current).magnitude).Within(1e-5f), "through the water, as for a player's boat");
        }

        /// <summary>The same tide the island boat tests read the catch against.</summary>
        private static float Tide(double t) => 2.2f * Mathf.Sin((float)(t / GameConfig.DefaultSecondsPerDay * 4.0 * Mathf.PI));

        private Season SeasonOn(int day) => GameCalendar.AtDay(day, _daysPerSeason, _startDayOfYear).Season;

        private int FirstHaulingDay()
        {
            for (int d = 0; d < _daysPerSeason * 4; d++)
                if (Open(d) && Open(d - 1)) return d;
            Assert.Fail("no hauling day");
            return -1;
        }
    }
}
