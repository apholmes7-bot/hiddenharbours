using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The island blows its own wind, and only the island does.</b> The committed scene carries
    /// <c>Wind_StPeters</c> through one named step; every read of the wind and the sea agrees with it; the first
    /// week holds one blow, on Saturday night, and a gentle first day; and the wind stays behind when the player
    /// sails to another region.
    /// </summary>
    public partial class StPetersIslandWindTests
    {
        private const string BasilPath = "Assets/_Project/Data/NPCs/Dialogue/BasilWeatherRead.asset";
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const string Island = "region.st_peters";
        private const int Monday = 0, Thursday = 3, Saturday = 5, Sunday = 6;
        private const float TakeCare = 6f, StayHome = 8f;
        private const double AshoreHour = 7.5;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void PutBack()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private static WindProfileDef IslandWind() =>
            AssetDatabase.LoadAssetAtPath<WindProfileDef>(StPetersLayerRefresh.WindAssetPath);

        private static GameConfig Config() => AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

        /// <summary>The committed scene's environment service: every value its document states, read back from the
        /// file, so the week below is the scene's and not a copy of its numbers.</summary>
        private EnvironmentService SceneService()
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            var doc = scene.ComponentsOf(scene.RootNamed("GameRoot"))
                .Single(d => d.IsScript(typeof(EnvironmentService).FullName));
            var go = new GameObject("island wind service");
            go.SetActive(false);
            _made.Add(go);
            var service = go.AddComponent<EnvironmentService>();
            Set(service, "_config", Config());
            Set(service, "_worldSeed", int.Parse(doc.Field("_worldSeed")));
            service.ActiveWindProfile = InlineWind(doc.Text);
            string wind = doc.Field(StPetersLayerRefresh.WindField);
            if (wind != null)
            {
                string guid = System.Text.RegularExpressions.Regex.Match(wind, "guid: ([0-9a-f]{32})").Groups[1].Value;
                Set(service, StPetersLayerRefresh.WindField,
                    AssetDatabase.LoadAssetAtPath<WindProfileDef>(AssetDatabase.GUIDToAssetPath(guid)));
            }
            return service;
        }

        private static WindProfile InlineWind(string docText)
        {
            object p = new WindProfile();
            string block = docText.Substring(docText.IndexOf("  _activeWindProfile:", System.StringComparison.Ordinal));
            foreach (FieldInfo f in typeof(WindProfile).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var m = System.Text.RegularExpressions.Regex.Match(block, @"^    " + f.Name + @": (\S+)$",
                    System.Text.RegularExpressions.RegexOptions.Multiline);
                if (m.Success)
                    f.SetValue(p, float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
            }
            return (WindProfile)p;
        }

        private static void Set(EnvironmentService service, string field, object value) =>
            typeof(EnvironmentService).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(service, value);

        private static double At(int day, double hour) => (day + hour / 24.0) * Config().SecondsPerDay;

        /// <summary>The strongest puff between two hours of a day, read every game minute.</summary>
        private static float Puff(EnvironmentService service, int day, double from, double to)
        {
            float most = 0f;
            for (int minute = Mathf.RoundToInt((float)from * 60f); minute < to * 60.0; minute++)
                most = Mathf.Max(most, service.WaveWindAt(At(day, minute / 60.0)).Wind.magnitude);
            return most;
        }

        /// <summary>The first moment from an hour on that the wind reaches a strength, in clock seconds.</summary>
        private static double FirstReach(EnvironmentService service, int day, double from, float strength)
        {
            for (double t = At(day, from); t < At(day, from) + Config().SecondsPerDay; t += 0.25)
                if (service.WaveWindAt(t).Wind.magnitude >= strength) return t;
            return double.NaN;
        }

        /// <summary>The rising-wind warning's own number, off its source (this assembly cannot see the sound one).</summary>
        private static float WarningWind(string name)
        {
            string source = File.ReadAllText("Assets/_Project/Code/Audio/AudioDirectorLogic.cs");
            var m = System.Text.RegularExpressions.Regex.Match(source, name + @"\s*= ([0-9.]+)f;");
            Assert.IsTrue(m.Success, name);
            return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        // ---- the join ----------------------------------------------------------------------------------

        [Test]
        public void TheCommittedScene_HoldsTheIslandsWind_AndTheStepPlansNothingMore()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            StringAssert.Contains("  " + StPetersLayerRefresh.WindField + ": " + StPetersLayerRefresh.IslandWindReference() + "\n", text);
            Assert.IsTrue(StPetersLayerRefresh.PlanIslandWind(text).IsEmpty, "the committed scene is the step's own result");
        }

        [Test]
        public void TheStep_WritesOneLine_AndNothingElse()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            string line = "  " + StPetersLayerRefresh.WindField + ": " + StPetersLayerRefresh.IslandWindReference() + "\n";
            string without = text.Replace(line, "");
            Assert.AreEqual(text.Length - line.Length, without.Length, "the scene joins the wind once");
            var patch = StPetersLayerRefresh.PlanIslandWind(without);
            Assert.AreEqual(1, patch.Ops.Count);
            Assert.IsTrue(patch.ApplyTo(without) == text, "putting the line back gives the committed scene to the byte");
            string unjoined = text.Replace(line, "  " + StPetersLayerRefresh.WindField + ": {fileID: 0}\n");
            Assert.IsTrue(StPetersLayerRefresh.PlanIslandWind(unjoined).ApplyTo(unjoined) == text, "an empty field is filled");
        }

        [Test]
        public void TheBuilder_JoinsTheSameWind_SoARebuildKeepsIt()
        {
            string builder = File.ReadAllText("Assets/_Project/Code/App/Editor/StPetersBuilder.cs");
            StringAssert.Contains("LoadAssetAtPath<WindProfileDef>(StPetersLayerRefresh.WindAssetPath)", builder);
            string core = File.ReadAllText("Assets/_Project/Code/App/Editor/PersistentCoreBuilder.cs");
            StringAssert.Contains("SetRef(env, \"" + StPetersLayerRefresh.WindField + "\", p.Wind)", core);
        }

        // ---- one wind, every read ----------------------------------------------------------------------

        [Test]
        public void EveryRead_BlowsTheSameWind()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            WindProfile law = IslandWind().Profile;
            Assert.AreEqual(law, service.ActiveWindProfile);
            for (int hour = 0; hour < 7 * 24; hour++)
            {
                double t = At(0, hour);
                float want = WeatherModel.SampleWind(t, service.WorldSeed, Config().SecondsPerHour, law).magnitude;
                Assert.AreEqual(want, service.WaveWindAt(t).Wind.magnitude, 1e-3f, $"hour {hour}: the waves' wind");
                Assert.AreEqual(WeatherModel.SeaState01(want), service.SeaState01At(t), 1e-3f,
                    $"hour {hour}: the sea the fish, the gulls and the seals read is not the sea of the wind that blows");
            }
        }

        [Test]
        public void AnotherRegion_KeepsTheWindItHad()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            Assert.Greater(Puff(service, Saturday, 23, 24), 15f, "the blow is on at the island");
            WindProfile inline = InlineWind(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            Assert.AreEqual(5.7f, inline.CalmMaxStrength, 1e-4f);
            foreach (string region in new[] { "region.nine_mile_creek", "region.east_water", "region.south_water",
                                              "region.coddle_cove", "region.rice_point", "region.cumberland" })
            {
                service.StandIn(region);
                for (double hour = 0; hour < 7 * 24; hour += 0.5)
                {
                    double t = At(0, hour);
                    Vector2 want = WeatherModel.SampleWind(t, service.WorldSeed, Config().SecondsPerHour, inline);
                    Assert.AreEqual(want.x, service.WaveWindAt(t).Wind.x, 1e-3f, region);
                    Assert.AreEqual(want.y, service.WaveWindAt(t).Wind.y, 1e-3f, region);
                    Assert.AreEqual(WeatherModel.SeaState01(want.magnitude), service.SeaState01At(t), 1e-3f, region);
                }
                Assert.AreEqual(inline, service.ActiveWindProfile, region);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:WindProfileDef"))
            {
                var def = AssetDatabase.LoadAssetAtPath<WindProfileDef>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(def.Id == "wind.st_peters" ? Island : "", def.OnlyInRegionId ?? "", def.name);
            }
        }

        // ---- the week ----------------------------------------------------------------------------------

        [Test]
        public void TheFirstWeek_BlowsAsItWasSetOut()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            float[] strongest = { 9.6f, 4.9f, 4.2f, 6.2f, 3.5f, 15.5f, 15.5f };
            var home = new List<string>();
            var care = new List<string>();
            for (int day = 0; day < 7; day++)
            {
                float most = 0f;
                for (int hour = 0; hour < 24; hour++)
                {
                    float puff = Puff(service, day, hour, hour + 1);
                    most = Mathf.Max(most, puff);
                    if (puff >= StayHome) home.Add($"{day}:{hour}");
                    else if (puff >= TakeCare) care.Add($"{day}:{hour}");
                }
                TestContext.WriteLine($"  day {day + 1}: strongest puff {most:0.0} m/s");
                Assert.AreEqual(strongest[day], most, 0.1f, $"day {day + 1}'s strongest puff");
            }
            TestContext.WriteLine("  over 8: " + string.Join(" ", home) + "\n  6 to 8: " + string.Join(" ", care));
            CollectionAssert.AreEqual(new[] { "0:0", "0:1", "5:20", "5:21", "5:22", "5:23",
                                              "6:0", "6:1", "6:2", "6:3", "6:4", "6:5" }, home, "the hours a dory stays home");
            CollectionAssert.AreEqual(new[] { "0:2", "0:3", "3:10", "3:11", "5:19", "6:6" }, care, "the hours that need care");
        }

        [Test]
        public void TheFirstDayAshore_IsGentle_AndEveryDayLeavesADoryItsMorning()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            float first = Puff(service, Monday, AshoreHour, 24);
            TestContext.WriteLine($"  strongest puff from 07:30 on Monday: {first:0.0} m/s; at 07:30 {service.WaveWindAt(At(Monday, AshoreHour)).Wind.magnitude:0.0}");
            Assert.Less(Puff(service, Monday, AshoreHour, 12), 2f, "the older blow is over before he lands");
            Assert.Less(first, 5f, "nothing gets up behind it on his first day");
            for (int day = 1; day < 7; day++)
                Assert.Less(Puff(service, day, 7, 9.5), TakeCare, $"day {day + 1} has no quiet morning for the dory");
        }

        [Test]
        public void SaturdaysWarning_StartsAtTheFirstHardPuff_HoursBeforeTheWorst()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            double care = FirstReach(service, Saturday, 12, TakeCare);
            double tell = FirstReach(service, Saturday, 12, WarningWind("TellOnsetMs"));
            double gale = FirstReach(service, Saturday, 12, 11f);
            double storm = FirstReach(service, Saturday, 12, 14f);
            double top = FirstReach(service, Saturday, 12, 15.4f);
            double hour = Config().SecondsPerHour;
            string Clock(double t) { double h = t / hour - Saturday * 24; return $"{(int)h % 24:00}:{(int)(h * 60 % 60):00}"; }
            TestContext.WriteLine($"  6 m/s {Clock(care)}, the warning {Clock(tell)}, 11 m/s {Clock(gale)}, 14 m/s {Clock(storm)}, 15.4 m/s {Clock(top)}; " +
                $"minutes of play from the warning: {(gale - tell) / 60:0.0} to 11, {(storm - tell) / 60:0.0} to 14, {(top - tell) / 60:0.0} to the top; " +
                $"the warning to 8 m/s: {(FirstReach(service, Saturday, 12, 8f) - tell) / 60:0.0}");
            Assert.AreEqual(6f, WarningWind("TellOnsetMs"), "the warning starts with the first fresh puff");
            Assert.AreEqual(16f, WarningWind("TellFullMs"), "and is at full voice no later");
            Assert.GreaterOrEqual(gale - care, 90.0, "a minute and a half of play between the first fresh puff and the first at gale strength");
            Assert.GreaterOrEqual(storm - tell, 120.0, "two minutes or more before it is at its worst");
        }

        [Test]
        public void Basil_ReadsTheIslandsWindEachMorning()
        {
            EnvironmentService service = SceneService();
            service.StandIn(Island);
            var basil = AssetDatabase.LoadAssetAtPath<WeatherReadDef>(BasilPath);
            for (int day = 0; day < 7; day++)
            {
                WeatherRead.Reading r = WeatherRead.Read(basil, service, day, Config().SecondsPerDay);
                TestContext.WriteLine($"  day {day + 1}: {r.NowStrength:0.0} then {r.LaterStrength:0.0}, {r.Outlook}: " +
                    WeatherRead.LineFor(basil, service, service.WorldSeed, day, Config().SecondsPerDay));
                Assert.AreEqual(WeatherRead.Look(service, At(day, basil.ReadHour), basil, Config().SecondsPerHour).magnitude, r.NowStrength, 1e-4f);
                Assert.Less((int)r.NowBand, (int)WindBand.TooMuch, $"day {day + 1}: he would keep the dory in, and nothing is blowing at seven");
            }
        }

        [Test]
        public void TheNeighboursBoat_IsHomeBeforeTheBlow()
        {
            EnvironmentService service = SceneService();
            var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>("Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset");
            float spd = Config().SecondsPerDay;
            double hour = Config().SecondsPerHour;
            for (int day = 0; day < 7; day++)
            {
                NpcPotDay plan = NpcPotDay.Build(def, service.WeatherSeeds, day, spd, NpcPotDay.WindOver(def, service));
                for (int i = 0; i < plan.TripDepartSeconds.Length; i++)
                {
                    double from = plan.TripDepartSeconds[i] / hour - day * 24, to = plan.TripReturnSeconds[i] / hour - day * 24;
                    float puff = Puff(service, day, from, to);
                    TestContext.WriteLine($"  day {day + 1}: out {from:00.00}, home {to:00.00}, strongest puff {puff:0.0} m/s");
                    Assert.Less(puff, def.StaysInFromWind, $"day {day + 1}: a neighbour is out hauling pots in a blow");
                }
            }
        }
    }
}
