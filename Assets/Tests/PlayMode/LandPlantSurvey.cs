#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator StPeters_LandPlantSurvey()
        {
            string dir = System.Environment.GetEnvironmentVariable("HH_LAND_SURVEY");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set HH_LAND_SURVEY to a capture directory.");
            RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            var field = UnityEngine.Object.FindAnyObjectByType<PlantField>();
            var pixel = _cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "PixelPerfectCamera");
            bool pixelOn = pixel != null && pixel.enabled, follow = _follow.enabled;
            var stations = new[] {
                ("full",87,-52), ("field",2,-21), ("tavern",-12,7), ("houses",20,2),
                ("wood",41,-29), ("wet",17,53), ("bridge",149,-42), ("headland",174,-38)
            };
            string log = Path.Combine(dir,"cost.csv");
            File.WriteAllText(log,"view,medianMs,p95Ms,peakDraws,plants,visiblePlantPasses\n");
            try
            {
                _follow.enabled = false;
                if (pixel != null) pixel.enabled = false;
                bool maximumOnly = System.Environment.GetEnvironmentVariable("HH_LAND_MAX_ONLY") == "1";
                foreach (var (label,season,hour) in new[] {
                    ("summer13",Season.HighSummer,13f), ("autumn13",Season.TheTurn,13f),
                    ("winter13",Season.HardWinter,13f), ("summer1930",Season.HighSummer,19.5f),
                    ("winter23",Season.HardWinter,23f), ("summer12",Season.HighSummer,12f) })
                {
                    if (maximumOnly && hour != 12 && hour != 23 && hour != 13) continue;
                    int day = PlateCalendar.ElapsedDay(GameServices.Config, season, 14);
                    yield return PinTheHour((day - 1) * 24 + hour, ClearRunSeconds);
                    Assert.AreEqual(season, GameServices.Clock.Season);
                    PlantDate(season,14,season == Season.HardWinter ? .72f : 0,field);
                    foreach (var (place,x,y) in stations)
                    {
                        if (maximumOnly && place != "full") continue;
                        bool measure = (place == "full" || place == "field" || place == "tavern") && (hour == 12 || hour == 23);
                        if (System.Environment.GetEnvironmentVariable("HH_LAND_SUPPLEMENT") == "1" &&
                            place != "headland" && !measure) continue;
                        if (hour == 12 && !measure) continue;
                        PlantFrame(new Vector2(x,y),1920,1080,64);
                        yield return ShadersReady();
                        for (int i = 0; i < 12; i++) yield return null;
                        string id = place + "-" + label;
                        if (measure)
                        {
                            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                            var times = new double[120];
                            long peak = 0;
                            var timer = System.Diagnostics.Stopwatch.StartNew();
                            for (int i = 0; i < times.Length; i++)
                            {
                                _cam.Render();
                                peak = Math.Max(peak, UnityEditor.UnityStats.drawCalls);
                                yield return null;
                                times[i] = timer.Elapsed.TotalMilliseconds;
                                timer.Restart();
                                if (draws.Valid) peak = Math.Max(peak,draws.LastValue);
                            }
                            Array.Sort(times);
                            var planes = GeometryUtility.CalculateFrustumPlanes(_cam);
                            int passes = field.GetComponentsInChildren<MeshRenderer>()
                                .Count(r => r.enabled && GeometryUtility.TestPlanesAABB(planes,r.bounds));
                            File.AppendAllText(log,FormattableString.Invariant($"{id},{times[60]:F2},{times[113]:F2},{peak},{field.PlantCount},{passes}\n"));
                        }
                        if (hour != 12 || place == "full") PlantPng(Path.Combine(dir,id+".png"),Capture(),_w,_h);
                    }
                }
            }
            finally
            {
                TreeSeasonBridge.ClearOverride();
                FoliageSnowBridge.ClearOverride();
                _follow.enabled = follow;
                if (pixel != null) pixel.enabled = pixelOn;
            }
        }
    }
}
#endif
