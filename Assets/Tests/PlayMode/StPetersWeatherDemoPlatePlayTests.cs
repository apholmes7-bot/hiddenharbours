#if UNITY_EDITOR
using System.Collections;
using System.Diagnostics;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HiddenHarbours.Tests.PlayMode
{
    // The demo's weather, filmed from the play camera at St Peters. Local evidence only: on a graphics device and only
    // when a folder is named; nothing here writes a save.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        const string WeatherPlatesVariable = "HH_WEATHER_PLATES";

        string WeatherDir()
        {
            RequireAGraphicsDevice();
            string dir = System.Environment.GetEnvironmentVariable(WeatherPlatesVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore($"SKIPPED: set {WeatherPlatesVariable} to a folder to film the weather.");
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>The storm wall's own look, laid by hand where the camera stands.</summary>
        static void LayTheStorm(float look, float loom, Vector2 toward)
        {
            LocalWeather.Set(new LocalWeatherShade(look, -toward * 22f, 0.12f, 1f), true);
            LocalWeather.SetSquall(new LocalSquall(loom, toward, 0.6f, 0.5f, new Color(0.05f, 0.07f, 0.1f, 1f), look, new Vector2(8f, 2f)));
        }

        int _filmFrame;

        void WriteFilmFrame(string dir)
        {
            var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(Capture());
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"{_filmFrame++:00000}.jpg"), tex.EncodeToJPG(93));
            Object.DestroyImmediate(tex);
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_ThunderAndLightning()
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "lightning";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            Vector2 pier = BlowStations()[0].At + new Vector2(3f, 4f), shore = BlowStations()[1].At;
            StormLightning sky = StormLightning.Instance;
            Assert.IsNotNull(sky);
            StormFlashes setting = GameSettings.StormFlashes;
            // Only the strikes asked for: the hour's own storm must not put one in between.
            StormLightningDef committed = sky.Def, still = Object.Instantiate(committed);
            still.StormChance = 0f; still.FrontChance = 0f;
            sky.Def = still;
            string film = Path.Combine(dir, "film");
            Directory.CreateDirectory(film);
            _filmFrame = 0;
            // name, hour of Friday, where, how much of the storm, how much of the front, seconds, strikes (second, metres, bolt, seed)
            var shots = new (string Name, float Hour, Vector2 At, float Look, float Loom, float Seconds, (float At, float Metres, bool Bolt, int Seed)[] Strikes)[]
            {
                ("front_day", 16f, shore, 0f, 0.45f, 5f, new[] { (1.2f, 4200f, false, 12) }),
                ("storm_day", 16f, pier, 1f, 1f, 10f, new[] { (1.5f, 900f, true, 3001), (6.5f, 2600f, false, 47) }),
                ("storm_night", 23f, pier, 1f, 1f, 11f, new[] { (1.5f, 2400f, false, 77), (6.0f, 800f, true, 5522) }),
            };
            try
            {
                GameSettings.StormFlashes = StormFlashes.Full;
                foreach (var shot in shots)
                {
                    LocalWeather.Clear();
                    Time.captureFramerate = 0;
                    yield return PinTheHour(3 * 24 + shot.Hour, 6f);
                    yield return FrameOn(OnTheHalfMetre(shot.At), tall);
                    yield return ShadersReady();
                    LayTheStorm(shot.Look, shot.Loom, new Vector2(1f, 0.35f).normalized);
                    yield return RunFor(shot.Look >= 1f ? 15f : 4f);   // the gulls come down out of it
                    WriteWindFrame(Path.Combine(dir, $"A_{shot.Name}_0before.png"));
                    Time.captureFramerate = FilmFramesPerSecond;
                    int next = 0; float light = 0f; bool shot1 = false;
                    for (int f = 0; f < FilmFramesPerSecond * shot.Seconds; f++)
                    {
                        float t = f / (float)FilmFramesPerSecond;
                        if (next < shot.Strikes.Length && t >= shot.Strikes[next].At)
                        {
                            var s = shot.Strikes[next++];
                            var strike = new LightningStrike(0, s.Metres, s.Seed % 2 == 0 ? 0.3f : -0.3f, 0f, s.Bolt, s.Seed);
                            Assert.IsTrue(sky.Strike(in strike, new Vector2(1f, 0.35f)), "too close behind the last");
                            Debug.Log($"[Weather] STRIKE frame {_filmFrame} metres {s.Metres} bolt {sky.BoltFoot} up {s.Bolt}");
                            shot1 = false;
                        }
                        yield return null;
                        if (!shot1 && sky.Light > 0f && sky.Light < light)
                        {
                            shot1 = true;
                            WriteWindFrame(Path.Combine(dir, $"A_{shot.Name}_{next}peak.png"));
                        }
                        light = sky.Light;
                        WriteFilmFrame(film);
                    }
                    Time.captureFramerate = 0;
                    if (shot.Look < 1f) continue;
                    yield return TheOtherBolt(sky, shot.Name, dir);
                    yield return CostOfLightning(sky, shot.Name);
                    yield return WithoutAnyOfThis(shot.Name, dir);
                }
                Debug.Log("[Weather] FILM_COMPLETE " + dir);
            }
            finally
            {
                GameSettings.StormFlashes = setting;
                sky.Def = committed;
                Object.Destroy(still);
                LocalWeather.Clear();
                Time.captureFramerate = 0;
                Time.timeScale = 1f;
            }
        }

        /// <summary>The fog lifting off the harbour, and the storm drawing off it.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_TheClearing([Values("fog", "storm")] string which)
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "clearing_" + which;
            string film = Path.Combine(dir, "film_clearing_" + which);
            Directory.CreateDirectory(film);
            _filmFrame = 0;
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 1, 32);
            var director = HiddenHarbours.World.CampaignBarrierDirector.Instance;
            var committed = Resources.LoadAll<HiddenHarbours.World.FogBankDef>(HiddenHarbours.World.CampaignBarrierDirector.ResourcesFolder);
            var fog = Object.Instantiate(committed[0]);
            fog.StandsInsteadOfStorm = which == "fog";
            ISaveService save = GameServices.Save;
            try
            {
                yield return PinTheHour(24 + 9f, 6f);
                Vector2 at = OnTheHalfMetre(BlowStations()[0].At + new Vector2(3f, 2f));
                yield return FrameOn(at, tall);
                yield return ShadersReady();
                GameServices.Save = new WeekOneSave(save);
                director.LoadFog(fog);
                yield return RunFor(1f);   // FrameOn leaves the game stopped
                // The storm needs its own wind behind the waves before it can be seen to settle.
                Assert.IsTrue(director.BeginClearing(fromFull: true, wait: false));
                yield return null;
                Time.captureFramerate = FilmFramesPerSecond;
                int f = 0;
                for (; f < FilmFramesPerSecond * 40 && (director.Clearing || f < 4); f++)
                {
                    yield return null;
                    WriteFilmFrame(film);
                    if (f % (FilmFramesPerSecond * 5) == 0) WriteWindFrame(Path.Combine(dir, $"B_{which}_{f / FilmFramesPerSecond:00}s.png"));
                }
                yield return null;
                WriteWindFrame(Path.Combine(dir, $"B_{which}_after.png"));
                Debug.Log($"[Weather] CLEARING {which} took {f / (float)FilmFramesPerSecond:0.0} s of film");
            }
            finally
            {
                Time.captureFramerate = 0;
                GameServices.Save = save;
                GameServices.Clock.TimeScale = 0f;
                director.LoadFog(committed);
                LocalWeather.Clear();
                Object.Destroy(fog);
            }
        }

        /// <summary>The wind and the rain in the village: calm, breeze and gale; and where the rain lands.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_WindAndRainAshore()
        {
            string dir = WeatherDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "ashore";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            Debug.Log($"[Weather] ASHORE moving {VillageWind.Instance.Moving} eaves {RainLanding.Instance.Eaves}");
            Assert.AreEqual(4, VillageWind.Instance.Moving, "the line, the two staffs and the school's flag");
            Assert.Greater(RainLanding.Instance.Eaves, 0);
            var shots = new (string Name, Vector2 At, float Wind, float Rain, float Seconds)[]
            {
                ("line_calm", new Vector2(188f, 56f), 1f, 0f, 3f), ("line_breeze", new Vector2(188f, 56f), 6f, 0f, 4f),
                ("line_gale", new Vector2(188f, 56f), 17f, 0f, 5f), ("school_gale", new Vector2(-14f, 33f), 17f, 0f, 9f),
                ("rain_store", new Vector2(3f, 31f), 5f, 1f, 5f), ("rain_ginny", new Vector2(84f, 27f), 5f, 1f, 4f),
                ("rain_road", new Vector2(10f, 24f), 5f, 1f, 3f),
            };
            string film = Path.Combine(dir, "film_ashore");
            Directory.CreateDirectory(film);
            _filmFrame = 0;
            try
            {
                foreach (var shot in shots)
                {
                    LocalWeather.Clear();
                    yield return PinTheHour(24 + (shot.Rain > 0f ? 10f : 13f), 6f);
                    yield return FrameOn(OnTheHalfMetre(shot.At), tall);
                    yield return ShadersReady();
                    Vector2 sim = GameServices.Environment.Sample().WindVector;
                    LocalWeather.Set(new LocalWeatherShade(1f, new Vector2(0.94f, 0.34f) * shot.Wind - sim, shot.Rain > 0f ? 0.3f : 1f, shot.Rain > 0f ? 0.9f : 0f), false);
                    if (shot.Rain > 0f)
                    {
                        LocalWeather.SetSquall(new LocalSquall(0f, Vector2.right, 0f, 0.5f, Color.black, shot.Rain, new Vector2(8f, 2f)));
                        Time.timeScale = 1f;
                        GameServices.Clock.IsPaused = false;
                        for (float until = Time.time + 3.5f; Time.time < until;)
                        {
                            GameServices.Clock.TimeScale = 60f;   // the puddles fill
                            yield return null;
                        }
                    }
                    yield return RunFor(2.5f);
                    Time.captureFramerate = FilmFramesPerSecond;
                    for (int f = 0; f < FilmFramesPerSecond * shot.Seconds; f++) { yield return null; WriteFilmFrame(film); }
                    Time.captureFramerate = 0;
                    WriteWindFrame(Path.Combine(dir, $"CD_{shot.Name}.png"));
                    Debug.Log($"[Weather] ASHORE {shot.Name} wind {AmbientGlobals.Wind.magnitude:0.0} gale {AmbientGlobals.Gale01:0.0} rain {VisibleRain.Intensity01:0.00} wet {RainLanding.Instance.Wet01:0.00} " +
                              $"leaves {VillageWind.Instance.LeavesUp} frame {FrameMs():0.00} ms");
                }
            }
            finally
            {
                Time.captureFramerate = 0;
                GameServices.Clock.TimeScale = 0f;
                LocalWeather.Clear();
            }
        }

        // The bolt that crosses the corner of the view, beside the one that lands.
        IEnumerator TheOtherBolt(StormLightning sky, string name, string dir)
        {
            StormLightningDef lands = sky.Def, crosses = Object.Instantiate(lands);
            crosses.BoltLands = false;
            string film = Path.Combine(dir, "film_crosses");
            Directory.CreateDirectory(film);
            int kept = _filmFrame;
            _filmFrame = Directory.GetFiles(film).Length;
            try
            {
                sky.Def = crosses;
                for (int k = 0; k < 2; k++)
                {
                    yield return RunFor(3.5f);
                    Time.captureFramerate = FilmFramesPerSecond;
                    var strike = new LightningStrike(0, 800f, 0.3f, 0f, true, 3001 + k * 2521);
                    Assert.IsTrue(sky.Strike(in strike, new Vector2(1f, 0.35f)));
                    Debug.Log($"[Weather] CROSSES {name} at {sky.BoltFoot}");
                    for (int f = 0; f < 36; f++)
                    {
                        yield return null;
                        WriteFilmFrame(film);
                        if (f == 3) WriteWindFrame(Path.Combine(dir, $"A_{name}_crosses_{k}.png"));
                    }
                    Time.captureFramerate = 0;
                }
            }
            finally { sky.Def = lands; Object.Destroy(crosses); _filmFrame = kept; Time.captureFramerate = 0; }
        }

        // The same place and hour with nothing of this work running, to tell its marks from the game's own.
        IEnumerator WithoutAnyOfThis(string name, string dir)
        {
            var off = new[] { StormLightning.Instance.gameObject, RainLanding.Instance.gameObject, VillageWind.Instance.gameObject, FogBank.Instance.gameObject };
            try
            {
                foreach (GameObject host in off) host.SetActive(false);
                yield return RunFor(3f);
                WriteWindFrame(Path.Combine(dir, $"A_{name}_mine_off_storm_on.png"));
                LocalWeather.Clear();
                yield return RunFor(8f);
                WriteWindFrame(Path.Combine(dir, $"A_{name}_mine_off_storm_off.png"));
            }
            finally { foreach (GameObject host in off) host.SetActive(true); }
        }

        IEnumerator CostOfLightning(StormLightning sky, string where)
        {
            Time.timeScale = 0f;
            for (int i = 0; i < 60 && sky.Showing; i++) { sky.Step(0.2f); yield return null; }
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 20000; i++) sky.Step(0f);
            Debug.Log($"[Weather] COST {where} idle script {clock.Elapsed.TotalMilliseconds / 20000:0.00000} ms a frame");
            float without = 0f, with = 0f;
            for (int round = 0; round < 3; round++)
            {
                sky.Step(10f);
                without += FrameMs();
                var strike = new LightningStrike(0, 800f, 0f, 0f, true, 5522);
                sky.Strike(in strike, new Vector2(1f, 0.35f));
                sky.Step(0.09f);
                Assert.Greater(sky.Light, 0.5f);
                with += FrameMs();
            }
            Debug.Log($"[Weather] COST {where} frame {without / 3f:0.00} ms without, {with / 3f:0.00} ms with a near strike lit");
            sky.Step(10f);
            Time.timeScale = 1f;
        }

        /// <summary>Milliseconds to draw the picture through to the last pixel, processor and graphics card together.</summary>
        float FrameMs(int frames = 60)
        {
            var one = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
            RenderTexture before = RenderTexture.active;
            for (int i = 0; i < 4; i++) { UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups(); _cam.Render(); }
            RenderTexture.active = _rt;
            one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < frames; i++) { UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups(); _cam.Render(); }
            RenderTexture.active = _rt;
            one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            float ms = (float)clock.Elapsed.TotalMilliseconds / frames;
            RenderTexture.active = before;
            Object.DestroyImmediate(one);
            return ms;
        }
    }
}
#endif
