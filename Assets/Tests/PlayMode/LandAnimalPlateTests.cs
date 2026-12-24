using System;
using System.Collections;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class LandAnimalPlateTests
    {
        WharfNightStage _stage;
        GameClock _clock;
        LandAnimalHost _host;
        PlayerWalkController _player;
        Behaviour _lens;
        string _root;
        LandSpeciesDef _fox;
        bool _original;
        int _oldSeed;

        [UnityTest, Timeout(1800000)]
        public IEnumerator BarrenAndWoods()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _root = System.Environment.GetEnvironmentVariable("LAND_PROOF");
            if (string.IsNullOrEmpty(_root)) Assert.Ignore("Set LAND_PROOF for the island plates.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            _stage = new WharfNightStage("StPeters", "LandAnimals", 1080);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            _clock = Object.FindFirstObjectByType<GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _clock.IsPaused = true;
            _clock.IsHeld = false;
            _host = Object.FindFirstObjectByType<LandAnimalHost>();
            Assert.IsNotNull(_host);
            _player = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(_player);
            _player.enabled = true;
            _fox = Resources.Load<LandAnimalLibrary>("LandAnimals").Places[0].Species;
            _original = _fox.LeaveAfterPathAlert;
            _oldSeed = GameServices.Environment.WorldSeed;
            _clock.SeekTo(600);
            var camera = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            camera.aspect = 16f / 9;
            yield return _stage.FrameOn(new Vector2(60, 47.83f));
            Object.FindFirstObjectByType<CameraFollow>().enabled = false;
            _lens = (Behaviour)_stage.Camera.GetComponent("PixelPerfectCamera");
            _lens.enabled = true;
            Directory.CreateDirectory(Path.Combine(_root, "stills"));
            File.WriteAllText(Path.Combine(_root, "shots.txt"), "");
            foreach (var shot in new[] { ("0800", 6, 600d), ("1800", 95, 1350d), ("2030", 1549, 1537.5d) })
            {
                foreach (bool wide in new[] { false, true })
                    yield return Pair("Barren-" + shot.Item1 + (wide ? "-wide" : ""), shot.Item2, shot.Item3,
                        new Vector2(60, 47.83333f), wide);
            }
            yield return Pair("Ginny-walk-wide", 28, 600, new Vector2(91, 33.1f), true);
            yield return Pair("North-wood", 28, 600, new Vector2(98, 34), false);
            yield return Pair("North-wood-winter", 27, 56 * 1800 + 600, new Vector2(98, 34), false);
            foreach (bool winter in new[] { false, true })
            {
                double t = (winter ? 56 * 1800 : 0) + 600;
                yield return Pair("West-den-" + (winter ? "winter" : "summer"), 6, t, new Vector2(34, 69), false, false);
                yield return Pair("East-den-" + (winter ? "winter" : "summer"), 6, t, new Vector2(75.5f, 69), false, false);
            }
            yield return Timing();
            if (System.Environment.GetEnvironmentVariable("LAND_STILLS_ONLY") == "1") yield break;
            foreach (string name in new[] { "kit", "path", "stop", "approach" })
                yield return Walk(name);
        }

        void Lens(bool wide, Vector2 centre)
        {
            _lens.GetType().GetProperty("refResolutionY").SetValue(_lens, wide ? 540 : 360);
            _lens.GetType().GetProperty("refResolutionX").SetValue(_lens, wide ? 960 : 640);
            _stage.Camera.transform.position = new Vector3(centre.x, centre.y, _stage.Camera.transform.position.z);
        }

        void Set(int seed, double t, Vector2 walker, LandPoint wind)
        {
            var env = GameServices.Environment;
            typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(env, seed);
            _clock.SeekTo(t);
            _player.transform.position = walker;
            _host.Step(seed, t, t, _clock.DayIndex, (int)_clock.Season,
                new LandWeather { visibility = 1, wind = wind.Distance(default) }, wind);
        }

        IEnumerator Pair(string name, int seed, double t, Vector2 centre, bool wide, bool onFoot = true)
        {
            Lens(wide, centre);
            _player.Face(Facing.Up);
            Vector2 walker = onFoot ? centre : centre + Vector2.down * 15;
            _host.enabled = false;
            typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(GameServices.Environment, seed);
            _clock.SeekTo(t);
            _player.transform.position = walker;
            for (int i = 0; i < 6; i++) yield return null;
            Save("stills/" + name + "-before", wide);
            _host.enabled = true;
            Set(seed, t, walker, default);
            SunCasterInstaller.Instance.ScanLoadedScenes();
            for (int i = 0; i < 6; i++) yield return null;
            Save("stills/" + name, wide);
            Note(name);
        }

        void Note(string label)
        {
            string line = label + " " + _clock.Season + " " + _stage.Camera.orthographicSize;
            foreach (Transform child in _host.transform)
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (!sr || !sr.enabled) continue;
                var cast = sr.GetComponents<SpriteShadow>();
                line += $" {sr.sprite.name} {child.position} casts={cast.Length}/{(cast.Length > 0 && cast[0].IsDrawing)}";
            }
            File.AppendAllText(Path.Combine(_root, "shots.txt"), line + "\n");
        }

        void Save(string name, bool wide)
        {
            byte[] pixels = _stage.Capture();
            int scale = wide ? 2 : 3;
            int w = _stage.Width / scale, h = _stage.Height / scale;
            var small = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int src = ((y * scale + 1) * _stage.Width + x * scale + 1) * 4;
                int dst = (y * w + x) * 4;
                small[dst] = pixels[src];
                small[dst+1] = pixels[src+1];
                small[dst+2] = pixels[src+2];
                small[dst+3] = 255;
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(small);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(_root, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        IEnumerator Timing()
        {
            var view = new Vector2(60, 47.83333f);
            Lens(false, view);
            foreach (bool on in new[] { false, true, true, false })
            {
                _host.enabled = on;
                _player.transform.position = view;
                _clock.SeekTo(600);
                if (on) Set(6, 600, view, default);
                SunCasterInstaller.Instance.ScanLoadedScenes();
                for (int i = 0; i < 10; i++) yield return null;
                var ms = new double[90];
                for (int i = 0; i < ms.Length; i++)
                {
                    double start = Time.realtimeSinceStartupAsDouble;
                    _clock.SeekTo(600 + i / 60.0);
                    yield return null;
                    ms[i] = 1000 * (Time.realtimeSinceStartupAsDouble - start);
                }
                Array.Sort(ms);
                File.AppendAllText(Path.Combine(_root, "shots.txt"), $"Frame ms animals={on} median={ms[45]:F3} p95={ms[85]:F3}\n");
            }
        }

        static Vector2 PathPoint(float metres)
        {
            var a = new Vector2(41, 43.5f);
            var b = new Vector2(50, 43.5f);
            var c = new Vector2(58, 46);
            if (metres <= 9) return Vector2.MoveTowards(a, b, metres);
            metres -= 9;
            if (metres <= Vector2.Distance(b, c)) return Vector2.MoveTowards(b, c, metres);
            return Vector2.MoveTowards(c, new Vector2(64, 51.5f), metres - Vector2.Distance(b, c));
        }

        IEnumerator Walk(string name)
        {
            Directory.CreateDirectory(Path.Combine(_root, name));
            _host.enabled = false;
            _host.enabled = true;
            _fox.LeaveAfterPathAlert = name == "kit";
            bool stop = name == "stop", approach = name == "approach";
            int length = stop ? 16 : 9;
            for (int frame = 0; frame < length * 10; frame++)
            {
                float seconds = frame / 10f;
                var player = PathPoint(Mathf.Min(seconds, stop || approach ? 3f : 9f) * 3);
                if (approach && seconds > 3)
                    player = Vector2.MoveTowards(player, new Vector2(53, 50.5f), (seconds - 3) * 3);
                Lens(true, player);
                _player.Face((stop || approach) && seconds >= 3 ? Facing.Up : Facing.Right);
                Set(6, 597 + frame / 10d, player, new LandPoint(1.5, 0));
                if (frame == 0) SunCasterInstaller.Instance.ScanLoadedScenes();
                for (int i = 0; i < 3; i++) yield return null;
                Save(name + "/" + frame.ToString("D3"), true);
                Note(name + frame + " path=" + WalkedPaths.IsOnPath(player));
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_fox)
            {
                _fox.LeaveAfterPathAlert = _original;
                typeof(EnvironmentService).GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(GameServices.Environment, _oldSeed);
            }
            if (_stage != null) yield return _stage.TearDown();
        }
    }
}
