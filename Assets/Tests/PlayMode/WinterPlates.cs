using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Explicit game-camera evidence. HH_WINTER_DIR selects the output folder.
    /// Set HH_WINTER_DAY (zero-based days since start) and optionally HH_WINTER_KIND
    /// (None, Flurries, Steady, Blowing, Blizzard) to frame a custom noon preview.
    /// </summary>
    public class WinterPlates
    {
        sealed class Arrived : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        ISaveService _save;
        WharfNightStage _stage;
        RenderTexture _target;
        string _dir;
        int _rate;
        bool _intro;
        const int Width = 960, Height = 540;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage == null) yield break;
            RainEmitter.PreviewKind = null;
            Time.captureFramerate = _rate;
            if (_target != null)
            {
                _stage.Camera.targetTexture = null;
                _target.Release();
                Object.DestroyImmediate(_target);
            }
            yield return _stage.TearDown();
            _stage = null;
            GameServices.Reset();
            GameServices.Save = _save;
            GameServices.OpeningCinematicRunning = _intro;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest, Explicit("Set HH_WINTER_DIR and select by name"), Timeout(900000)]
        public IEnumerator Island()
        {
            yield return Begin("StPeters");
            Vector2 street = GameObject.Find("tavern").transform.position;
            street += Vector2.up * 2;
            var deck = StPetersWharf.DeckFootprint();
            Vector2 pier = new Vector2(deck.xMax - 4, deck.center.y);
            if (int.TryParse(System.Environment.GetEnvironmentVariable("HH_WINTER_DAY"), out int preview))
            {
                Assert.GreaterOrEqual(preview, 0);
                string kind = System.Environment.GetEnvironmentVariable("HH_WINTER_KIND");
                SnowKind? forced = string.IsNullOrEmpty(kind) ? null : System.Enum.Parse<SnowKind>(kind, true);
                yield return Shot("preview", street, 0, 12, 17, forced, preview);
                yield break;
            }
            yield return Shot("start", street, 0, 7.5f);
            yield return Shot("village", street + Vector2.up * 2, 14, 12, 22);
            yield return Shot("tavern", street, 14, 21, 12, SnowKind.Steady);
            yield return Shot("wharf", pier + Vector2.right * 5, 14, 12);
            yield return Shot("beach", new Vector2(31,-75), 14, 12, 17, SnowKind.Flurries);
            yield return Shot("thaw", street, 4, 12);
            yield return Shot("blizzard", street, 14, 12, 17, SnowKind.Blizzard);
            yield return Shot("street", street - Vector2.up * 3, 14, 21, 17, SnowKind.Steady);
            yield return Shot("berth", StPetersWharf.ExtensionFootprint().center - Vector2.up * 3, 14, 6, 17, SnowKind.Flurries);
            foreach (var boat in Object.FindObjectsByType<BoatController>())
            {
                if (boat.Hull == null || boat.Hull.Id != "boat.dory") continue;
                Vector2 sea = pier + Vector2.right * 42;
                var rb = boat.GetComponent<Rigidbody2D>();
                if (rb != null) { rb.position = sea; rb.simulated = false; }
                boat.transform.position = sea;
                yield return Shot("boat", sea - Vector2.up * 2, 14, 12, 10, SnowKind.Blowing);
                yield break;
            }
            Assert.Fail("No dory");
        }

        [UnityTest, Explicit("Set HH_WINTER_DIR and select by name"), Timeout(900000)]
        public IEnumerator Mainland()
        {
            yield return Begin("NineMileCreek");
            yield return Shot("creek", new Vector2(-74,257), 14, 12, 24);
        }

        IEnumerator Begin(string scene)
        {
            WharfNightStage.RequireAGraphicsDevice();
            _dir = System.Environment.GetEnvironmentVariable("HH_WINTER_DIR");
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore("Set HH_WINTER_DIR");
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(SaveStore.ActivePath));
            Directory.CreateDirectory(_dir);
            _intro = GameServices.OpeningCinematicRunning;
            _rate = Time.captureFramerate;
            _save = GameServices.Save;
            GameServices.Save = new Arrived();
            _stage = new WharfNightStage(scene, "winter");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            Time.captureFramerate = 60;
            var clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            if (clock != null) { GameServices.Clock = clock; GameServices.Config = clock.Config; }
            Assert.IsNotNull(GameServices.Clock);
            GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;
            GameServices.Clock.TimeScale = 1;
        }

        IEnumerator Shot(string name, Vector2 at, int day, float hour, float height = 17,
                         SnowKind? kind = SnowKind.None, int? previewDay = null)
        {
            var clock = GameServices.Clock;
            int elapsed = day == 0 ? 0 : 3 * GameServices.DaysPerSeason + day - 1 - GameServices.Config.StartDayOfYear;
            if (previewDay.HasValue) elapsed = previewDay.Value;
            RainEmitter.PreviewKind = kind;
            double instant = (elapsed + hour / 24d) * GameServices.Config.SecondsPerDay;
            clock.SeekTo(instant);
            var environment = GameServices.Environment as HiddenHarbours.Environment.EnvironmentService;
            if (environment != null)
            {
                environment.DevForceSeaState = true;
                environment.DevSeaState01 = name == "boat" || name == "blizzard" ? 0.85f : 0f;
            }
            FoliageSnowBridge.PublishFromClock();
            TreeSeasonBridge.ApplyAll();
            Assert.AreEqual(GameServices.SnowToday.Cover, FoliageSnowBridge.Published);
            if (name == "thaw") Assert.IsTrue(GameServices.SnowToday.Thaw);
            if (name == "start") Assert.AreEqual(0, FoliageSnowBridge.Published);
            if (_target == null)
            {
                yield return _stage.FrameOn(at);
                _target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGBHalf);
                _target.Create();
                _stage.Camera.targetTexture = _target;
            }
            var camera = _stage.Camera;
            var follow = camera.GetComponent<CameraFollow>();
            follow.Target.position = at;
            follow.SetFraming(height, 0);
            Time.timeScale = 1;
            for (int i = 0; i < 36; i++) { clock.SeekTo(instant); yield return null; }
            if (kind.HasValue && kind != SnowKind.None)
            {
                var rain = System.Array.Find(Resources.FindObjectsOfTypeAll<RainEmitter>(), r => r.isActiveAndEnabled);
                Assert.IsNotNull(rain);
                Assert.AreEqual(kind.Value, rain.CurrentKind);
                Assert.That(rain.FlakeCount, Application.isMobilePlatform ? Is.InRange(100, 200) : Is.InRange(250, 500));
            }
            Debug.Log($"WINTER {name} {clock.Season} {clock.DayOfSeason} {clock.HourOfDay} seed {GameServices.Environment?.WorldSeed} at {camera.transform.position} snow {FoliageSnowBridge.Published}");
            if (name == "blizzard")
            {
                var times = new double[240];
                for (int i = 0; i < times.Length; i++)
                {
                    clock.SeekTo(instant);
                    double start = Time.realtimeSinceStartupAsDouble;
                    yield return null;
                    times[i] = (Time.realtimeSinceStartupAsDouble - start) * 1000;
                }
                File.WriteAllLines(Path.Combine(_dir, "ms.txt"), System.Array.ConvertAll(times, x => x.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)));
            }
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0,0,Width,Height),0,0);
            RenderTexture.active = previous;
            var pixels = tex.GetPixels();
            Object.DestroyImmediate(tex);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = pixels[i].gamma;
            var png = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            png.SetPixels(pixels);
            png.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), png.EncodeToPNG());
            Object.DestroyImmediate(png);
        }
    }
}
