using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // Saturday's gale as the island lives it: when the warning sounds, what Basil says of the night, which boats
    // stay in, and how much of it shows.
    public partial class StPetersIslandWindTests
    {
        private const string LandryPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";

        private static NpcPotDayDef Landry() => AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(LandryPath);
        private static WeatherReadDef Basil() => AssetDatabase.LoadAssetAtPath<WeatherReadDef>(BasilPath);

        // ---- the warning -------------------------------------------------------------------------------

        [Test]
        public void TheWarning_ComesInGoodTimeOnSaturday_AndDoesNotNagInTheWeek()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            float onset = WarningWind("TellOnsetMs"), full = WarningWind("TellFullMs"), release = WarningWind("TellReleaseMs");
            double heard = FirstReach(service, Saturday, 12, onset), eight = FirstReach(service, Saturday, 12, 8f);
            TestContext.WriteLine($"  Saturday: heard from {(heard / Config().SecondsPerHour) % 24:0.00} h, {(eight - heard):0} s of play before 8 m/s");
            Assert.GreaterOrEqual(eight - heard, 45.0, "he hears it a good while before it is any danger");

            for (int day = 0; day < 7; day++)
            {
                bool on = false; int minutes = 0, awake = 0; float loudest = 0f; string spans = "";
                for (int m = 0; m < 1440; m++)
                {
                    float w = service.WaveWindAt(At(day, m / 60.0)).Wind.magnitude;
                    bool was = on;
                    on = on ? w > release : w >= onset;
                    float voice = on ? Mathf.Clamp01((w - onset) / (full - onset)) : 0f;
                    if (on != was) spans += on ? $" {m / 60:00}:{m % 60:00}" : $"-{m / 60:00}:{m % 60:00}";
                    if (voice > 0.01f) { minutes++; if (m >= 450) { awake++; loudest = Mathf.Max(loudest, voice); } }
                }
                TestContext.WriteLine($"  day {day + 1}: {minutes} game minutes over 1%, {awake} of them after 07:30, loudest then {loudest:0.00};{spans}");
                if (day < Saturday) Assert.Less(loudest, 0.05f, $"day {day + 1}: the warning nags on a fair day");
            }
        }

        // ---- Basil -------------------------------------------------------------------------------------

        [Test]
        public void Basil_TellsHimOnSaturdayToKeepTheDoryIn_AndIsRightEveryNight()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            WeatherReadDef basil = Basil();
            float spd = Config().SecondsPerDay;
            string Says(int day, double hour) => WeatherRead.LineAt(basil, service, service.WorldSeed, At(day, hour), spd);

            for (int day = 0; day < 7; day++) TestContext.WriteLine($"  day {day + 1} 18:00: {Says(day, 18)}");
            foreach (double hour in new[] { 12.0, 15.0, 17.5, 21.0, 23.9 })
                StringAssert.Contains("Keep the dory in".ToLowerInvariant(),
                    Says(Saturday, hour).ToLowerInvariant().Replace("your dory", "the dory"), $"Saturday {hour}");
            Assert.IsTrue(basil.BlowingGaleLines.Any(l => Fits(l, Says(Saturday, 23))), "at eleven it is here, not coming");
            Assert.AreEqual(WeatherRead.LineFor(basil, service, service.WorldSeed, Saturday, spd), Says(Saturday, 9), "the morning is the day's read");

            var told = new HashSet<WindBand>();
            for (int day = 0; day < 70; day++)
            {
                // The night's hardest puff, taken here minute by minute, apart from his own reading.
                float worst = Mathf.Max(Puff(service, day, basil.NightLookFromHour, 24), Puff(service, day + 1, 0, basil.NightEndHour));
                string line = Says(day, 19);
                WindBand[] says = Enum.GetValues(typeof(WindBand)).Cast<WindBand>()
                    .Where(b => basil.NightLines(b).Any(l => Fits(l, line))).ToArray();
                if (says.Length == 0) continue;   // it blows already, or has blown: the hour test below judges that
                WindBand band = says[0];
                worst = Mathf.Max(Puff(service, day, 19, 24), Puff(service, day + 1, 0, basil.NightEndHour));
                told.Add(band);
                float lower = band == WindBand.Light ? 0f : band == WindBand.Fresh ? basil.FreshFrom : band == WindBand.TooMuch ? basil.TooMuchFrom : basil.GaleFrom;
                float upper = band == WindBand.Light ? basil.FreshFrom : band == WindBand.Fresh ? basil.TooMuchFrom : band == WindBand.TooMuch ? basil.GaleFrom : 99f;
                Assert.That(worst, Is.InRange(lower, upper + 0.25f), $"day {day + 1}: '{line}' for a night of {worst:0.0} m/s");
            }
            TestContext.WriteLine("  ten weeks of evenings: " + string.Join(", ", told.OrderBy(b => (int)b)));
        }

        /// <summary>The first five weeks, from the written one on, and the whole of the hard winter.</summary>
        private static readonly int[] DaysAsked = Enumerable.Range(0, 35).Concat(Enumerable.Range(56, 28)).ToArray();

        /// <summary>He is asked at every hour of five weeks and a winter in seven worlds, and what he says is held against the wind
        /// before, at and after that hour, read here minute by minute.</summary>
        [TestCase(12345)]
        [TestCase(1)]
        [TestCase(777)]
        [TestCase(987654)]
        [TestCase(20251224)]
        [TestCase(4711)]
        [TestCase(9999999)]
        public void Basil_SpeaksOfTheHourHeIsAskedAt(int seed)
        {
            EnvironmentService service = SceneService();
            Set(service, "_worldSeed", seed);
            service.StandIn(Island);
            WeatherReadDef basil = Basil();
            float spd = Config().SecondsPerDay;
            const float slack = 0.3f;
            var wrong = new List<string>();
            int inFog = 0;
            foreach (int day in DaysAsked)
                for (double hour = 0.25; hour < 24; hour += 1.0)
                {
                    string line = WeatherRead.LineAt(basil, service, seed, At(day, hour), spd);
                    bool night = hour < basil.MorningFromHour;
                    // The same hour in thick air: the warning whole, and that he can't see far.
                    string thick = WeatherRead.LineAt(basil, service, seed, At(day, hour), spd, WeatherAir.Thick);
                    if (line != WeatherRead.LineFor(basil, service, seed, day, spd))
                    {
                        inFog++;
                        if (WeatherReadTests.LeavesOutTonight(basil, thick, line) is string left) wrong.Add($"in fog leaves out {left}: day {day + 1}, {hour:00.0} h: {thick}");
                    }
                    else if (WeatherReadTests.LeavesOut(thick, WeatherRead.Read(basil, service, day, spd).Outlook, WeatherAir.Thick) is string gap)
                        wrong.Add($"in fog leaves out {gap}: day {day + 1}, {hour:00.0} h: {thick}");
                    float now = Around(service, day, hour, 0.25);
                    float ahead = night || hour < 12 ? Puff(service, day, hour, night ? basil.NightEndHour : 17)
                        : Mathf.Max(Puff(service, day, hour, 24), Puff(service, day + 1, 0, basil.NightEndHour));
                    string asked = $"seed {seed}, day {day + 1}, {hour:00.0} h, now {now:0.0}, ahead {ahead:0.0}: {line}";
                    float dusk = hour < 17 ? Puff(service, day, hour, 17) : 0f;
                    float gone = Mathf.Max(Puff(service, day, hour < 17 ? 0 : 12, hour), night && day > 0 ? Puff(service, day - 1, 12, 24) : 0f);
                    bool Among(string[] pool) => pool.Any(l => Fits(l, line));
                    bool hard = Hard(basil).Any(l => Fits(l, line)), dayBlows = !hard && OpensWith(basil, line, WindBand.TooMuch, WindBand.Gale);
                    float much = basil.TooMuchFrom, gale = basil.GaleFrom;
                    if (now > much + slack && !hard && !dayBlows) wrong.Add("silent about what is here: " + asked);
                    // The warning that does not come is the worst of them: a hard wind due before dark, from the morning
                    // on, and one due before tomorrow, from noon.
                    bool early = basil.HomeEarlyLines.Any(l => line.EndsWith(l, StringComparison.Ordinal));
                    if (hour >= basil.MorningFromHour && Mathf.Max(dusk, hour >= 12 ? ahead : 0f) > much + slack && !hard && !dayBlows && !early)
                        wrong.Add("leaves out what is coming: " + asked);
                    if (early && hour < 12 && Puff(service, day, hour, 12) > much + slack) wrong.Add("sends him out to row into it: " + asked);
                    if (dayBlows && now < much - slack) wrong.Add("says it blows when it does not: " + asked);
                    if (Among(basil.BlowingHardLines) && (now < much - slack || now > gale + slack)) wrong.Add("says it blows hard now: " + asked);
                    if (Among(basil.BlowingGaleLines) && now < gale - slack) wrong.Add("says the gale is here: " + asked);
                    if (Among(basil.BlowingFreshLines) && (now < basil.FreshFrom - slack || now > much + slack)) wrong.Add("says it is fresh now: " + asked);
                    if (Among(basil.BlownByLines) && (now > much + slack || ahead > much + slack || gone < much - slack)) wrong.Add("says it is past: " + asked);
                    if (Among(basil.LaterTodayLines) && (dusk < much - slack || now > much + slack)) wrong.Add("says it comes before dark: " + asked);
                    foreach (WindBand band in new[] { WindBand.TooMuch, WindBand.Gale })
                        if (basil.NightLines(band).Any(l => Fits(l, line)))
                        {
                            float edge = band == WindBand.Gale ? basil.GaleFrom : basil.TooMuchFrom;
                            if (ahead < edge - slack) wrong.Add("foretells what is over: " + asked);
                            else if (now > edge + slack) wrong.Add("foretells what is here: " + asked);
                        }
                }
            Assert.Greater(inFog, 300, "control: evenings and nights among them");
            foreach (string w in wrong.Take(12)) TestContext.WriteLine("  " + w);
            Assert.IsEmpty(wrong, $"{wrong.Count} of {DaysAsked.Length * 24} hours");
        }

        /// <summary>Every line that tells him to leave her where she lies for a wind that is here or due.</summary>
        private static IEnumerable<string> Hard(WeatherReadDef basil) =>
            basil.NightLines(WindBand.TooMuch).Concat(basil.NightLines(WindBand.Gale))
                 .Concat(basil.BlowingHardLines).Concat(basil.BlowingGaleLines).Concat(basil.LaterTodayLines);

        /// <summary>Is it the day's own line, opening with one of these winds?</summary>
        private static bool OpensWith(WeatherReadDef basil, string line, params WindBand[] bands) =>
            bands.SelectMany(b => basil.NowLines(b)).Any(l =>
            {
                string[] ends = l.Split(new[] { "{from}" }, StringSplitOptions.None);
                return line.StartsWith(ends[0], StringComparison.Ordinal) && line.Contains(ends[1]);
            });

        private static float Around(EnvironmentService service, int day, double hour, double half)
        {
            float most = 0f;
            for (double h = hour - half; h <= hour + half; h += 1.0 / 60.0)
                most = Mathf.Max(most, service.WaveWindAt(Math.Max(0.0, At(day, h))).Wind.magnitude);
            return most;
        }

        private static bool Fits(string template, string line)
        {
            string[] ends = template.Split(new[] { "{from}" }, StringSplitOptions.None);
            return line.StartsWith(ends[0], StringComparison.Ordinal) && line.EndsWith(ends[1], StringComparison.Ordinal);
        }

        [Test]
        public void Basil_HasNightWordsForEveryWind_AndOnlyTheHardOnesKeepHerIn()
        {
            WeatherReadDef basil = Basil();
            foreach (WindBand band in Enum.GetValues(typeof(WindBand)))
            {
                string[] pool = basil.NightLines(band);
                Assert.GreaterOrEqual(pool.Length, 2, band.ToString());
                foreach (string line in pool)
                {
                    Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(line, @"\{from\}").Count, line);
                    bool stays = line.Contains("eep the dory in") || line.Contains("eep your dory") || line.Contains("eave the dory on her line");
                    Assert.AreEqual(band >= WindBand.TooMuch, stays, $"{band}: {line}");
                    Assert.AreEqual(band == WindBand.Gale, line.Contains("gale") || line.Contains("Gale"), $"{band}: {line}");
                }
            }
        }

        [Test]
        public void Basil_HasWordsForWhatIsHereGoneAndDueBeforeDark()
        {
            WeatherReadDef basil = Basil();
            foreach (string[] pool in new[] { basil.BlowingFreshLines, basil.BlowingHardLines, basil.BlowingGaleLines, basil.BlownByLines, basil.LaterTodayLines })
            {
                Assert.GreaterOrEqual(pool.Length, 2);
                foreach (string line in pool)
                    Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(line, @"\{from\}").Count, line);
            }
            foreach (string line in Hard(basil))
                Assert.IsTrue(line.Contains("eep the dory in") || line.Contains("eep your dory") || line.Contains("eave the dory on her line"), line);
            foreach (string line in basil.BlowingFreshLines.Concat(basil.BlownByLines))
                Assert.IsFalse(line.Contains("eep the dory in"), line);
        }

        [Test]
        public void ALongBlow_LeavesHerPotsOnTheBottom_HoweverManyDaysItLasts()
        {
            NpcPotDayDef def = Landry();
            const int seed = 12345, day = 30;
            float spd = Config().SecondsPerDay;
            Func<double, float> wind = t => t / spd >= day && t / spd < day + 14 ? 10f : 2f;
            NpcPotDay last = NpcPotDay.Build(def, seed, day - 1, spd, wind), thirteenth = NpcPotDay.Build(def, seed, day + 13, spd, wind);
            Assert.IsTrue(thirteenth.StaysIn);
            Assert.IsTrue(thirteenth.Fishing, "two weeks in port, and her pots are said to be on the wharf");
            for (int p = 0; p < def.PotCount; p++)
            {
                Assert.AreEqual(last.SetPositions[p], thirteenth.SetPositions[p], "a pot nobody lifted moved");
                Assert.AreEqual(last.SetEnd[p], thirteenth.SetEnd[p]);
            }
        }

        [Test]
        public void ComingHome_HeLeavesTheRailWhenTheLastPotOfTheTripIsOver_NotBefore()
        {
            NpcPotDayDef def = Landry();
            const int seed = 12345, day = 20;
            float spd = Config().SecondsPerDay;
            NpcPotDay full = NpcPotDay.Build(def, seed, day, spd, _ => 2f);
            NpcPotDay cut = NpcPotDay.Build(def, seed, day, spd, t => t >= full.TripDepartSeconds[1] && t < (day + 1) * (double)spd ? 10f : 2f);
            Assert.IsTrue(cut.LeavesTheAfternoon, "control: the afternoon is off");
            Assert.IsFalse(cut.WorkedToday(cut.PotCount - 1), "control: her last pot was not lifted");
            Assert.Less(cut.SetEnd[cut.PotCount - 1], day * (double)spd, "control: that pot went over on another day");
            double home = Enumerable.Range(0, cut.PotCount).Where(cut.WorkedToday).Max(p => cut.SetEnd[p]);
            Assert.AreEqual(home, cut.LastPotSetBy(home + 1.0));
            Assert.AreEqual(double.NegativeInfinity, cut.LastPotSetBy(day * (double)spd));
            double noon = full.TripReturnSeconds[0];
            Assert.LessOrEqual(full.LastPotSetBy(noon), noon, "a full day's first trip home is judged by its own pots");
            Assert.Greater(full.LastPotSetBy(noon), day * (double)spd);
        }

        /// <summary>The sea's fish, listed for the length of one test: her pots catch nothing without them.</summary>
        private static void StockTheSea()
        {
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data" }))
                FishSpeciesRegistry.Register(AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid)));
        }

        [TearDown]
        public void EmptyTheSea() => FishSpeciesRegistry.Reset();

        // ---- the neighbour's boat ----------------------------------------------------------------------

        [Test]
        public void Landry_WaitsOutSundaysBlow_AndSailsAsSheAlwaysHasTheRestOfTheWeek()
        {
            EnvironmentService service = SceneService();
            NpcPotDayDef def = Landry();
            float spd = Config().SecondsPerDay;
            Func<double, float> wind = NpcPotDay.WindOver(def, service);
            Assert.IsNotNull(wind, "the island's wind can be asked for by region");
            for (int day = 0; day < 6; day++)
            {
                NpcPotDay usual = NpcPotDay.Build(def, service.WeatherSeeds, day, spd), plan = NpcPotDay.Build(def, service.WeatherSeeds, day, spd, wind);
                Assert.AreEqual(usual.TripDepartSeconds, plan.TripDepartSeconds, $"day {day + 1}");
                Assert.AreEqual(usual.HaulStart, plan.HaulStart, $"day {day + 1}");
                Assert.AreEqual(usual.SetPositions, plan.SetPositions, $"day {day + 1}");
                Assert.IsFalse(plan.HeldByWind(plan.DayStartSeconds), $"day {day + 1}");
            }
            NpcPotDay before = NpcPotDay.Build(def, service.WeatherSeeds, Sunday, spd), sunday = NpcPotDay.Build(def, service.WeatherSeeds, Sunday, spd, wind);
            double hour = Config().SecondsPerHour;
            float met = Puff(service, Sunday, before.TripDepartSeconds[0] / hour - Sunday * 24, before.TripReturnSeconds[0] / hour - Sunday * 24);
            Assert.GreaterOrEqual(met, def.StaysInFromWind, "control: at her usual hour she would sail into it");
            TestContext.WriteLine($"  Sunday: {before.DepartSeconds / hour - 144:00.00} would meet {met:0.0} m/s; sails {sunday.DepartSeconds / hour - 144:00.00}, " +
                $"home {sunday.TripReturnSeconds[0] / hour - 144:00.00}, again {sunday.TripDepartSeconds.Last() / hour - 144:00.00}");
            Assert.IsFalse(sunday.StaysIn);
            Assert.Greater(sunday.WaitedSeconds, 0.0);
            Assert.IsTrue(sunday.HeldByWind(At(Sunday, 5)), "her skipper is ashore while it blows");
            Assert.IsFalse(sunday.HeldByWind(sunday.DepartSeconds), "and aboard when she sails");
            Assert.AreEqual(NpcPotBoatStage.AtMooring, sunday.PoseAt(At(Sunday, 5.5)).Stage);
            Assert.IsTrue(sunday.FitsTheDay(spd));
            Assert.AreEqual(def.PotCount, Enumerable.Range(0, def.PotCount).Count(sunday.WorkedToday), "every pot is still lifted");

            // The same day read from another region.
            service.StandIn("region.nine_mile_creek");
            NpcPotDay fromAway = NpcPotDay.Build(def, service.WeatherSeeds, Sunday, spd, NpcPotDay.WindOver(def, service));
            Assert.AreEqual(sunday.DepartSeconds, fromAway.DepartSeconds);
        }

        /// <summary>The neighbour's days are the game's own from the eighth on, and she still stays in for its gales; the
        /// first week is everybody's.</summary>
        [Test]
        public void HerDays_AreTheGamesOwn_AndStillMindTheWind()
        {
            NpcPotDayDef def = Landry();
            float spd = Config().SecondsPerDay;
            NpcPotDay[] Weeks(int seed, out int held)
            {
                EnvironmentService service = SceneService();
                Set(service, "_worldSeed", seed);
                service.StandIn(Island);
                Func<double, float> wind = NpcPotDay.WindOver(def, service);
                NpcPotDay[] days = Enumerable.Range(0, 84).Select(day => NpcPotDay.Build(def, service.WeatherSeeds, day, spd, wind)).ToArray();
                held = days.Skip(7).Count(p => p.StaysIn || p.WaitedSeconds > 0.0 || p.LeavesTheAfternoon);
                return days;
            }
            NpcPotDay[] first = Weeks(12345, out _);
            int heldInAll = 0;
            foreach (int seed in new[] { 1, 777, 987654, 20251224, 4711 })
            {
                NpcPotDay[] own = Weeks(seed, out int held);
                heldInAll += held;
                for (int day = 0; day < 7; day++) Assert.AreEqual(first[day].SetPositions, own[day].SetPositions, $"seed {seed}, day {day + 1} is not the first week's");
                Assert.IsTrue(Enumerable.Range(8, 30).Any(day => !first[day].StaysIn && !own[day].StaysIn && first[day].SetPositions[0] != own[day].SetPositions[0]),
                    $"seed {seed}: she sets her pots as in every other game");
            }
            Assert.Greater(heldInAll, 5, "she no longer minds the wind");
        }

        /// <summary>From the second week every world has weather of its own: whatever blows, she is never out in more
        /// than her limit and Basil is never wrong about a night.</summary>
        [TestCase(1)]
        [TestCase(777)]
        [TestCase(987654)]
        [TestCase(20251224)]
        [TestCase(4711)]
        [TestCase(9999999)]
        public void InAnyWorldsWeather_SheIsNeverOutInABlow_AndBasilIsRight(int seed)
        {
            EnvironmentService service = SceneService();
            Set(service, "_worldSeed", seed);
            service.StandIn(Island);
            Assert.AreEqual(seed, service.WorldSeed);
            NpcPotDayDef def = Landry();
            WeatherReadDef basil = Basil();
            float spd = Config().SecondsPerDay;
            double hour = Config().SecondsPerHour;
            Func<double, float> wind = NpcPotDay.WindOver(def, service);
            int sailed = 0, stayed = 0, waited = 0, hard = 0;
            foreach (int day in DaysAsked)
            {
                NpcPotDay plan = NpcPotDay.Build(def, service.WeatherSeeds, day, spd, wind);
                if (plan.StaysIn) stayed++;
                else
                {
                    sailed++;
                    if (plan.WaitedSeconds > 0.0) waited++;
                    for (int trip = 0; trip < plan.TripDepartSeconds.Length; trip++)
                        Assert.LessOrEqual(Puff(service, day, plan.TripDepartSeconds[trip] / hour - day * 24, plan.TripReturnSeconds[trip] / hour - day * 24),
                            def.StaysInFromWind + 0.25f, $"seed {seed}, day {day + 1}, trip {trip + 1}");
                }
                float night = Mathf.Max(Puff(service, day, basil.NightLookFromHour, 24), Puff(service, day + 1, 0, basil.NightEndHour));
                string line = WeatherRead.LineAt(basil, service, seed, At(day, 19), spd);
                bool keepsIn = Hard(basil).Any(l => Fits(l, line));
                night = Mathf.Max(Puff(service, day, 19, 24), Puff(service, day + 1, 0, basil.NightEndHour));
                if (night >= basil.TooMuchFrom + 0.25f) { hard++; Assert.IsTrue(keepsIn, $"seed {seed}, day {day + 1}, {night:0.0} m/s: {line}"); }
                night = Mathf.Max(night, Around(service, day, 19, 0.25));   // what blew ten minutes ago is still here to him
                if (night < basil.TooMuchFrom - 0.25f) Assert.IsFalse(keepsIn, $"seed {seed}, day {day + 1}, {night:0.0} m/s: {line}");
            }
            TestContext.WriteLine($"  seed {seed}, five weeks and a winter: she sails {sailed} days ({waited} after waiting), stays in {stayed}; hard nights {hard}");
        }

        /// <summary>A winter's gale in a game of its own is the same gale: the same strength in everything that is seen, and
        /// Basil warns of it before it comes.</summary>
        [TestCase(1)]
        [TestCase(777)]
        [TestCase(20251224)]
        public void AWinterGale_IsSeenAndForetoldAsSaturdaysIs(int drawn)
        {
            const int Saturday = 5;
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            int seed = service.FairSeed(drawn);
            Set(service, "_worldSeed", seed);
            WeatherReadDef basil = Basil();
            GaleLookSettings look = Config().GaleLook;
            float spd = Config().SecondsPerDay;
            Assert.AreEqual(Season.HardWinter, GameCalendar.AtDay(56, Config().DaysPerSeason, Config().StartDayOfYear).Season);
            Assert.AreEqual(1f, look.Strength01(Puff(service, Saturday, 22, 24)), 1e-3f, "control: Saturday's is a full one");
            int gale = Enumerable.Range(56, 28).OrderByDescending(day => Puff(service, day, 0, 24)).First();
            float most = Puff(service, gale, 0, 24);
            TestContext.WriteLine($"  seed {seed}: winter's hardest is day {gale + 1}, {most:0.0} m/s, seen at {look.Strength01(most):0.00}");
            Assert.GreaterOrEqual(most, Config().WorldSeed.GaleAt, "a winter without a gale");
            Assert.Greater(look.Strength01(most), 0.4f);
            double comes = FirstReach(service, gale, 0, basil.TooMuchFrom) / spd * 24.0 - gale * 24.0;
            double asked = comes > basil.MorningFromHour + 1.0 ? comes - 1.0 : -4.0;   // the hour before, or the evening before
            string line = WeatherRead.LineAt(basil, service, seed, At(gale, asked), spd);
            Assert.IsTrue(Hard(basil).Any(l => Fits(l, line)) || OpensWith(basil, line, WindBand.TooMuch, WindBand.Gale), $"it comes at {comes:0.0} h, asked at {asked:0.0} h: {line}");
        }

        [Test]
        public void ABlow_KeepsHerIn_TakesAnAfternoon_OrPutsOffASettingDay_AndHerPotsSoakOn()
        {
            NpcPotDayDef def = Landry();
            const int seed = 12345, day = 20;
            StockTheSea();
            float spd = Config().SecondsPerDay;
            Func<double, float> Blow(double fromDay, double toDay) => t => t / spd >= fromDay && t / spd < toDay ? 10f : 2f;
            float Tide(double _) => 0f;
            NpcPotDay Plan(int d, Func<double, float> w) => NpcPotDay.Build(def, seed, d, spd, w);
            NpcPotDayCatch Caught(int d, Func<double, float> w) => NpcPotDayCatch.Build(def, seed, Plan(d, w), Plan(d - 1, w), Season.HighSummer, Tide, spd);

            // Two whole days of it.
            Func<double, float> long2 = Blow(day, day + 2);
            for (int d = day; d < day + 2; d++)
            {
                NpcPotDay inPort = Plan(d, long2);
                Assert.IsTrue(inPort.StaysIn);
                Assert.IsTrue(inPort.Fishing, "her pots are in the water, not on the wharf");
                NpcPotDayCatch none = Caught(d, long2);
                Assert.AreEqual(0, none.KeptCount);
                NpcPotLanding landing = NpcPotLanding.Build(def, inPort, none);
                Assert.IsFalse(landing.HasLanding);
                Assert.AreEqual(0, landing.SoldCount);
                for (double h = 0; h < 24; h += 0.25)
                {
                    Assert.AreEqual(NpcPotBoatStage.AtMooring, inPort.PoseAt((d + h / 24) * spd).Stage);
                    for (int p = 0; p < def.PotCount; p++)
                    {
                        NpcPotState s = NpcPotDay.PotAt(inPort, Plan(d - 1, long2), p, (d + h / 24) * spd);
                        Assert.AreEqual(NpcPotPhase.Soaking, s.Phase);
                        Assert.AreEqual(Plan(day - 1, long2).SetPositions[p], s.Seabed, "a pot nobody lifted does not move");
                        Assert.AreEqual(Plan(day - 1, long2).SetEnd[p], s.SetAtSeconds);
                    }
                }
            }
            NpcPotDay after = Plan(day + 2, long2);
            Assert.IsFalse(after.StaysIn);
            Assert.IsTrue(Enumerable.Range(0, def.PotCount).All(after.WorkedToday), "the first fair day she lifts them all");
            Assert.AreEqual(Plan(day - 1, long2).SetEnd[0], Plan(day + 1, long2).SetEnd[0], "and they have soaked since they were last set");

            Assert.Greater(Caught(day + 2, long2).KeptCount, 0, "and there is something in them");

            // Only the afternoon.
            Func<double, float> pm = Blow(day + 14.0 / 24, day + 20.0 / 24);
            NpcPotDay half = Plan(day, pm);
            Assert.IsTrue(half.LeavesTheAfternoon);
            Assert.AreEqual(1, half.TripDepartSeconds.Length);
            Assert.Less(half.ActiveUntilSeconds, (day + 14.0 / 24) * spd, "home and on her mooring before it");
            Assert.AreEqual(def.PotCount - def.SecondTripPots, Enumerable.Range(0, def.PotCount).Count(half.WorkedToday));
            for (int p = def.PotCount - def.SecondTripPots; p < def.PotCount; p++) Assert.AreEqual(0, Caught(day, pm).Animals(p).Count);
            NpcPotLanding sold = NpcPotLanding.Build(def, half, Caught(day, pm));
            Assert.AreEqual(Caught(day, pm).KeptCount, sold.SoldCount);

            // Never blowing, or no limit of her own: the day she has always had.
            Assert.AreEqual(NpcPotDay.Build(def, seed, day, spd).TripReturnSeconds, Plan(day, _ => 5.9f).TripReturnSeconds);
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef"))
            {
                var other = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (other.CatchRegionId == Island) continue;
                Assert.AreEqual(0f, other.StaysInFromWind, other.Id + " is another region's");
                Assert.AreEqual(NpcPotDay.Build(other, seed, day, spd).DepartSeconds, NpcPotDay.Build(other, seed, day, spd, _ => 30f).DepartSeconds);
            }

            // A setting day blown out is put off, not lost.
            GameConfig config = Config();
            int opens = Enumerable.Range(1, config.DaysPerSeason * 8).First(d => NpcPotDay.FishesOn(def, d, config.DaysPerSeason, config.StartDayOfYear)
                                                         && !NpcPotDay.FishesOn(def, d - 1, config.DaysPerSeason, config.StartDayOfYear));
            NpcPotDay On(int d) => NpcPotDay.Build(def, seed, d, spd, config.DaysPerSeason, config.StartDayOfYear, Blow(opens, opens + 1));
            Assert.IsTrue(On(opens).StaysIn);
            Assert.IsFalse(On(opens).Fishing, "the pots are still on the wharf");
            Assert.IsTrue(On(opens + 1).SettingDay, "she sets them the first day she can");
            Assert.IsFalse(On(opens + 2).SettingDay);
        }

        [Test]
        public void WhoeverReadsHerCatch_ReadsTheDayShePlayedOut()
        {
            StockTheSea();
            NpcPotDayDef def = Landry();
            float spd = Config().SecondsPerDay;
            Func<double, float> blow = t => t / spd >= 20 && t / spd < 21 ? 10f : 2f;
            NpcFleetLandingSource Source(Func<NpcPotDayDef, Func<double, float>> over) => new NpcFleetLandingSource(
                new[] { def }, () => 12345, _ => 0f, () => spd, (_, __) => Season.HighSummer, null, over);
            var rows = new List<NpcFleetLanding>();
            Source(_ => blow).LandingsOn(20, rows);
            Assert.IsEmpty(rows, "she stayed in: nothing came over the wharf");
            Source(null).LandingsOn(20, rows);
            int usual = rows.Sum(r => r.Count);
            Assert.Greater(usual, 0, "control: on an ordinary day there is");
            rows.Clear();
            Source(_ => blow).LandingsOn(21, rows);
            Assert.Greater(rows.Sum(r => r.Count), 0, "and the day after she lands again");
        }

        // ---- the look ----------------------------------------------------------------------------------

        [Test]
        public void NothingOfAGaleShows_InTheWeeksFairHours_AndAllOfItAtSaturdaysWorst()
        {
            GaleLookSettings look = Config().GaleLook;
            Assert.AreEqual(0f, look.Strength01(6f));
            Assert.AreEqual(1f, look.Strength01(12f));
            for (float w = 0f; w < 20f; w += 0.1f) Assert.LessOrEqual(look.Strength01(w), look.Strength01(w + 0.1f));
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            Assert.AreEqual(1f, look.Strength01(service.WaveWindAt(At(Saturday, 23)).Wind.magnitude), 1e-4f);
            for (int day = 0; day < Saturday; day++)
                Assert.Less(look.Strength01(Puff(service, day, AshoreHour, 24)), 0.05f, $"day {day + 1}");
        }

        [Test]
        public void ABoatAtHerLine_IsThrownUnevenly_AndNeverTowardsWhatSheIsTiedTo()
        {
            var peaks = new List<float>();
            float peak = 0f, last = GaleBeat.Jerk01(0, 42, GaleLookSettings.Default.BoatBeatSeconds, out _);
            for (double t = 0; t < 120; t += 1 / 60.0)
            {
                float back = GaleBeat.Jerk01(t, 42, GaleLookSettings.Default.BoatBeatSeconds, out float side);
                Assert.That(back, Is.InRange(0f, 1f));
                Assert.LessOrEqual(Mathf.Abs(side), back + 1e-5f);
                Assert.Less(Mathf.Abs(back - last), 0.09f, $"she jumps at {t:0.00}");
                if (back < 0.02f && peak > 0.1f) { peaks.Add(peak); peak = 0f; }
                peak = Mathf.Max(peak, back);
                last = back;
            }
            Assert.GreaterOrEqual(peaks.Count, 25);
            Assert.Greater(peaks.Max() - peaks.Min(), 0.3f, "every jerk is the same");
            for (int a = 0; a < 360; a += 7)
                for (int b = 0; b < 360; b += 11)
                {
                    Vector2 wind = NpcPotDay.Along(a) * 14f, off = NpcPotDay.Along(b) * 3f;
                    Vector2 way = MooredTug.AwayFrom(Vector2.zero, off, wind);
                    Assert.GreaterOrEqual(Vector2.Dot(way, off), -1e-4f, $"wind {a}, boat {b}: into the pier");
                    Assert.LessOrEqual(way.magnitude, 1.0001f);
                }
        }

        [Test]
        public void EveryPlantShader_TakesTheGale_AndTheSeaDoesNot()
        {
            const string dir = "Assets/_Project/Art/Shaders/";
            foreach (string s in new[] { "Grass", "Flower", "TreeWind", "TreeStepped", "Plant", "PlantShadow" })
            {
                string source = File.ReadAllText(dir + "HiddenHarbours" + s + ".shader");
                StringAssert.Contains("Include/GaleBend.hlsl", source, s);
                StringAssert.IsMatch(@"Gale(Tree)?Bend\(", source, s);
                StringAssert.DoesNotContain("_Time.y", source, s + " sways on through a pause");
                Assert.IsFalse(ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(dir + "HiddenHarbours" + s + ".shader")), s);
            }
            foreach (string s in new[] { "Water", "TerrainSplat" })
                StringAssert.DoesNotContain("GaleBend", File.ReadAllText(dir + "HiddenHarbours" + s + ".shader"), s);
        }
    }
}