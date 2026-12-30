#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // Saturday's blow, shot from the play camera: the shore and the pier before, as it gets up, at night and on Sunday
    // morning, with the island's wind and (the same minute) with the scene's old one, and frames for a short film.
    // Local evidence only, on a graphics device and only when a folder is named; nothing here writes a save.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        const string WindPlatesVariable = "HH_WIND_PLATES";
        const int FilmFramesPerSecond = 24;
        const float FilmSecondsPerShot = 4f;

        static readonly (string Name, float Hours)[] BlowTimes =
        {
            // Hours after TUESDAY's midnight, which is where PinTheHour counts from.
            ("1_saturday_1800", 4 * 24 + 18f), ("2_saturday_2030", 4 * 24 + 20.5f),
            ("3_saturday_2300", 4 * 24 + 23f), ("4_sunday_0700", 5 * 24 + 7f),
        };

        static (string Name, Vector2 At)[] BlowStations()
        {
            Rect pier = StPetersWharf.WholeFootprint();
            return new[] { ("pier", OnTheHalfMetre(new Vector2(pier.xMax - 1f, pier.center.y))), ("shore", new Vector2(6f, -68f)) };
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_SaturdaysBlow_FromCalmToSundayMorning()
        {
            RequireAGraphicsDevice();
            string dir = System.Environment.GetEnvironmentVariable(WindPlatesVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore($"SKIPPED: set {WindPlatesVariable} to a folder to shoot the blow.");
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "wind";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);

            var service = GameServices.Environment as EnvironmentService;
            Assert.IsNotNull(service);
            FieldInfo joined = typeof(EnvironmentService).GetField("_windProfileAsset", BindingFlags.NonPublic | BindingFlags.Instance);
            object wind = joined.GetValue(service);
            Assert.IsNotNull(wind, "the scene does not hold the island's wind");
            try
            {
                foreach (bool island in new[] { true, false })
                {
                    joined.SetValue(service, island ? wind : null);
                    foreach (var time in BlowTimes)
                    {
                        yield return PinTheHour(time.Hours, 6f);
                        foreach (var station in BlowStations())
                        {
                            yield return FrameOn(station.At, tall);
                            yield return ShadersReady();
                            Time.timeScale = 1f;
                            GameServices.Clock.TimeScale = 1f;   // the sea and the leaves run with the clock
                            float until = Time.time + 3f;
                            while (Time.time < until) yield return null;
                            for (int i = 0; i < 3; i++) yield return null;
                            string name = $"{station.Name}_{time.Name}_{(island ? "after" : "before")}";
                            WriteWindFrame(Path.Combine(dir, name + ".png"));
                            EnvironmentSample e = GameServices.Environment.Sample();
                            Debug.Log($"[WindPlates] {name}: {e.WindVector.magnitude:0.0} m/s, {e.SeaState}, tide {e.TideHeight:0.00}, {GameServices.Clock.HourOfDay:0.00} h");
                            if (island)
                            {
                                string film = Path.Combine(dir, "film", station.Name + "_" + time.Name);
                                Directory.CreateDirectory(film);
                                Time.captureFramerate = FilmFramesPerSecond;
                                for (int f = 0; f < FilmFramesPerSecond * FilmSecondsPerShot; f++)
                                {
                                    yield return null;
                                    WriteWindFrame(Path.Combine(film, $"{f:0000}.png"));
                                }
                                Time.captureFramerate = 0;
                            }
                            GameServices.Clock.TimeScale = 0f;
                        }
                    }
                }
                Debug.Log("[WindPlates] PLATES_COMPLETE " + dir);
            }
            finally
            {
                joined.SetValue(service, wind);
                Time.captureFramerate = 0;
                Time.timeScale = 1f;
            }
        }

        void WriteWindFrame(string path)
        {
            var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(Capture());
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
#endif