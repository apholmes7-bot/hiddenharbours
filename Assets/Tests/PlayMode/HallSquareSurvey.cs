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
        [UnityTest, Timeout(900000)] public IEnumerator SunAndSnowCreek() => SunAndSnow("NineMileCreek", -31, 220);
        [UnityTest, Timeout(900000)] public IEnumerator SunAndSnowCumberland() => SunAndSnow("Cumberland", -150, -49);
        [UnityTest, Timeout(900000)] public IEnumerator SunAndSnowVillage() => SunAndSnow(StPeters, 31, 17);

        [UnityTest, Timeout(900000)]
        public IEnumerator StPeters_Courtyards()
        {
            string dir = System.Environment.GetEnvironmentVariable("HH_VILLAGE_SURVEY");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set HH_VILLAGE_SURVEY to a capture directory.");
            RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            var pixel = _cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "PixelPerfectCamera");
            bool pixelOn = pixel != null && pixel.enabled;
            try
            {
                _follow.enabled = false;
                if (pixel != null) pixel.enabled = false;
                int day = PlateCalendar.ElapsedDay(GameServices.Config, Season.HighSummer, 14);
                yield return PinTheHour((day - 1) * 24 + 12f, ClearRunSeconds);
                foreach (var (name, centre, room) in new[] {
                    ("Picket-gate", new Vector2(187,58), ""),
                    ("Basil-loft", new Vector2(-29,7), ""),
                    ("Hall-grounds", new Vector2(10,15), ""),
                    ("Saltbox-room", new Vector2(23.4f,18f), "redSaltbox"),
                    ("Farmhouse-room", new Vector2(39.2f,16.9f), "whiteFarmhouse") })
                {
                    if (room.Length > 0)
                    {
                        var player = GameServices.PlayerTransform;
                        player.position = new Vector3(centre.x,centre.y,player.position.z);
                        if (player.TryGetComponent<Rigidbody2D>(out var body))
                        {
                            body.position = centre;
                            body.linearVelocity = Vector2.zero;
                        }
                        Physics2D.SyncTransforms();
                    }
                    PlantFrame(centre,960,540,room.Length > 0 ? 64 : 32);
                    yield return ShadersReady();
                    for (int i=0; i<12; ++i) yield return null;
                    PlantPng(Path.Combine(dir,name+".png"), Capture(), _w, _h);
                    if (room.Length > 0)
                        Assert.IsTrue(GameObject.Find("IslandVillage/" + room).GetComponent<World.BuildingInterior>().IsInside,room);
                }
            }
            finally
            {
                _follow.enabled = true;
                if (pixel != null) pixel.enabled = pixelOn;
            }
        }

        IEnumerator SunAndSnow(string region, int x, int y)
        {
            string dir = System.Environment.GetEnvironmentVariable("HH_VILLAGE_SURVEY");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set HH_VILLAGE_SURVEY to a capture directory.");
            RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);
            if (region == StPeters)
            {
                yield return LoadRegion(region);
                EnsureTheFollow();
            }
            else
            {
                // The mainland development scenes boot their own camera, as in ShoreSurvey.
                Assert.IsNotEmpty(System.Environment.GetEnvironmentVariable("HH_TEST_RUN_SAVE"));
                _introOnEntry = GameServices.OpeningCinematicRunning;
                _loadedAny = true;
                LogAssert.ignoreFailingMessages = true;
                yield return SceneSettle.Load(region, UnityEngine.SceneManagement.LoadSceneMode.Single);
                for (int i = 0; i < 12; i++) yield return null;
                _cam = Camera.main;
                Assert.NotNull(_cam);
                _follow = _cam.GetComponent<HiddenHarbours.App.CameraFollow>();
                Assert.NotNull(_follow);
            }
            HoldTheMood();
            var field = UnityEngine.Object.FindAnyObjectByType<PlantField>();
            var pixel = _cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "PixelPerfectCamera");
            bool pixelOn = pixel != null && pixel.enabled;
            try
            {
                _follow.enabled = false;
                if (pixel != null) pixel.enabled = false;
                foreach (var (label, season, date, snow, hour) in new[] {
                    ("noon", Season.HighSummer,14,0f,12f),
                    ("light", Season.HardWinter,5,.26f,13f),
                    ("deep", Season.HardWinter,5,.72f,13f),
                    ("thaw", Season.EarlySpring,3,.43f,13f),
                    ("lamp-21h", Season.HighSummer,14,0f,21f),
                    ("lamp-23h", Season.HighSummer,14,0f,23f),
                    ("winter-21h", Season.HardWinter,5,.72f,21f),
                    ("winter-23h", Season.HardWinter,5,.72f,23f) })
                {
                    if (region != StPeters && hour > 13 && !(region == "NineMileCreek" && label == "lamp-23h")) continue;
                    int day = PlateCalendar.ElapsedDay(GameServices.Config, season, date);
                    yield return PinTheHour((day - 1) * 24 + hour, ClearRunSeconds);
                    FoliageSnowBridge.OverrideCoverage(snow);
                    TreeSeasonBridge.OverrideDay(TreeSeasonClock.DayOfYear(season, date, .5, TreeSeasonBridge.DaysPerSeason));
                    if (field != null) field.RefreshAppearance();
                    var centre = new Vector2(x, y);
                    if (region == StPeters && hour > 13)
                    {
                        centre = new Vector2(10,15);
                        var player = GameServices.PlayerTransform;
                        var to = new Vector2(6.55f,12.10f);
                        player.position = new Vector3(to.x,to.y,player.position.z);
                        if (player.TryGetComponent<Rigidbody2D>(out var body))
                        {
                            body.position = to;
                            body.linearVelocity = Vector2.zero;
                        }
                        Physics2D.SyncTransforms();
                    }
                    else if (hour > 13) centre = new Vector2(132,87);
                    else if (region == StPeters) centre = hour == 12 ? new Vector2(10,15) : new Vector2(43,20);
                    PlantFrame(centre,960,540,32);
                    yield return ShadersReady();
                    for (int i=0; i<12; ++i) yield return null;
                    yield return new WaitForSecondsRealtime(1f);
                    for (int i=0; i<3; ++i) yield return null;
                    PlantPng(Path.Combine(dir,region+"-"+label+".png"), Capture(), _w, _h);
                    if (region == StPeters && hour == 12)
                    {
                        PlantFrame(centre,1920,1080,64);
                        for (int j=0; j<12; ++j) yield return null;
                        var probe = new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
                        try
                        {
                            var timer = new System.Diagnostics.Stopwatch();
                            for (int j=0; j<33; ++j)
                            {
                                timer.Restart();
                                for (int i=0; i<8; ++i) _cam.Render();
                                var previous = RenderTexture.active;
                                RenderTexture.active = _rt;
                                probe.ReadPixels(new Rect(0,0,1,1),0,0,false);
                                RenderTexture.active = previous;
                                timer.Stop();
                                File.AppendAllText(Path.Combine(dir,"square.csv"),
                                    FormattableString.Invariant($"{j},{timer.Elapsed.TotalMilliseconds / 8:F4},{UnityEditor.UnityStats.drawCalls}\n"));
                                yield return null;
                            }
                        }
                        finally { UnityEngine.Object.DestroyImmediate(probe); }
                    }
                }
            }
            finally
            {
                TreeSeasonBridge.ClearOverride();
                FoliageSnowBridge.ClearOverride();
                _follow.enabled = true;
                if (pixel != null) pixel.enabled = pixelOn;
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator StPeters_VillageSurvey()
        {
            string dir = System.Environment.GetEnvironmentVariable("HH_VILLAGE_SURVEY");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set HH_VILLAGE_SURVEY to a capture directory.");
            RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            var field = UnityEngine.Object.FindAnyObjectByType<PlantField>();
            var pixel = _cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "PixelPerfectCamera");
            bool pixelOn = pixel != null && pixel.enabled, follow = _follow.enabled;
            bool native = System.Environment.GetEnvironmentVariable("HH_VILLAGE_NATIVE") == "1";
            bool flats = System.Environment.GetEnvironmentVariable("HH_VILLAGE_FLATS_ONLY") == "1";
            bool review = System.Environment.GetEnvironmentVariable("HH_VILLAGE_FINISH") == "1";
            var stations = flats ? new[] { ("flats", -58, -5) } : new[] {
                ("square",10,15), ("street",9,34), ("green",-9,23), ("lots",31,17),
                ("Basil",-24,9), ("wharf",180,6), ("boathouse",-36,41), ("cape",36,43),
                ("ell",64,34), ("ice-house",157,10), ("bell",206,57), ("cellar",50,14),
                ("garden",-20,21), ("road",100,-3), ("headland",181,-10), ("north",184,14), ("flats",-58,-5)
            };
            if (review)
            {
                var terrain = UnityEngine.Object.FindAnyObjectByType<World.TidalTerrain>();
                using var ground = new BinaryWriter(File.Create(Path.Combine(dir,"heights.bin")));
                for (int y=-70; y<=75; y++)
                    for (int x=100; x<=300; x++)
                        ground.Write(terrain.ElevationAt(new Vector2(x,y)));
            }
            if (review) File.WriteAllText(Path.Combine(dir,"pools.txt"),"");
            string log = Path.Combine(dir,"cost.csv");
            File.WriteAllText(log,"view,medianMs,p95Ms,peakDraws,plants,visiblePlantPasses,textureBytes\n");
            try
            {
                _follow.enabled = false;
                if (pixel != null) pixel.enabled = false;
                foreach (var (label,season,hour,date) in new[] {
                    ("noon",Season.HighSummer,12f,14), ("sunset",Season.HighSummer,19.5f,14),
                    ("21h",Season.HighSummer,21f,14), ("night",Season.HighSummer,23f,14), ("snow",Season.HardWinter,13f,5),
                    ("festive",Season.HardWinter,19f,14) })
                {
                    if (flats && hour != 12) continue;
                    if (!review && hour == 21) continue;
                    int day = PlateCalendar.ElapsedDay(GameServices.Config, season, date);
                    yield return PinTheHour((day - 1) * 24 + hour, ClearRunSeconds);
                    Assert.AreEqual(season, GameServices.Clock.Season);
                    Assert.AreEqual(label == "festive", GameServices.Festive);
                    PlantDate(season,date,season == Season.HardWinter ? .72f : 0,field);
                    foreach (var (place,x,y) in stations)
                    {
                        if (!review && !flats && (place == "headland" || place == "north" || place == "garden" || place == "road" || place == "flats")) continue;
                        if (review && !(label switch {
                            "noon" => place is "lots" or "street" or "green" or "wharf" or "cape" or "ell" or "cellar" or "flats" or "headland" or "north",
                            "sunset" => place is "square" or "Basil",
                            "festive" => place == "square",
                            "snow" => place is "lots" or "garden",
                            _ => place is "square" or "street" or "green" or "lots" or "road"
                        })) continue;
                        if (hour != 12 && (place == "boathouse" || place == "cape" || place == "ell" ||
                            place == "ice-house" || place == "bell" || place == "cellar")) continue;
                        bool measure = !native && place == "square" && (hour == 12 || hour == 23);
                        if (review && !native) PlantFrame(new Vector2(x,y),1920,1080,64);
                        else PlantFrame(new Vector2(x,y),960,540,32);
                        yield return ShadersReady();
                        for (int i = 0; i < 12; i++) yield return null;
                        // Allow the outgoing and incoming pools to complete their handover
                        // after a camera cut. They ease in elapsed seconds, not frames.
                        if (review && hour >= 21) yield return new WaitForSecondsRealtime(1f);
                        string id = place + "-" + label;
                        if (review && hour >= 21)
                        {
                            var pools = LampPoolSystem.Instance;
                            Assert.IsNotNull(pools);
                            Assert.LessOrEqual(pools.ActivePoolCount,pools.PoolSize);
                            File.AppendAllText(Path.Combine(dir,"pools.txt"),
                                $"{id} {pools.ActivePoolCount}/{pools.PoolSize} " +
                                string.Join(", ",Enumerable.Range(0,pools.ActivePoolCount)
                                    .Select(i => pools.SlotLight(i)?.name)) + "\n");
                        }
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
                            File.AppendAllText(log,FormattableString.Invariant($"{id},{times[60]:F2},{times[113]:F2},{peak},{field.PlantCount},{passes},{Texture.currentTextureMemory}\n"));
                        }
                        PlantPng(Path.Combine(dir,id+".png"),Capture(),_w,_h);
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
