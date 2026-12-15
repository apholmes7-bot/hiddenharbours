using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The St Peters village at dusk, photographed with the dusk stagger off and on.</b> An evidence run
    /// only, asked for with <c>-duskStaggerPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no
    /// graphics device). The same framing (the general store and the houses round the green) at 20:20, 20:30,
    /// 20:40, 20:50, 21:00 and 21:10, each taken two real seconds after the clock jump; first with the profile's
    /// stagger share held at 0 (every light on the one shared ramp, the old look), then at the shipped share; and
    /// the tavern front at 20:54 both ways. The profile is put back after; nothing is saved.
    /// </summary>
    public class DuskStaggerPlatePlayTests
    {
        const string Region = "StPeters";
        const float GameLensHalfHeight = 7.03125f;
        static readonly Vector2 Village = new Vector2(12f, 31f);
        static readonly float[] Hours = { 20f + 20f / 60f, 20.5f, 20f + 40f / 60f, 20f + 50f / 60f, 21f, 21f + 10f / 60f };
        const float TavernHour = 20.9f;   // 20:54

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        DayNightProfile _profile;
        float _shippedShare;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        static readonly FieldInfo ShareField =
            typeof(DayNightProfile).GetField("_lampStaggerShare", BindingFlags.NonPublic | BindingFlags.Instance);

        [UnityTest, Timeout(600000)]
        public IEnumerator TheVillageLightsUp_PieceByPiece()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-duskStaggerPlates");
            if (output == null) Assert.Ignore("Dusk stagger plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "DuskStaggerPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;

            // The very asset the controller loaded (Resources hands back the one loaded object).
            _profile = Resources.Load<DayNightProfile>("DayNightProfile");
            Assert.IsNotNull(_profile, "no shipped day/night profile");
            Assert.IsNotNull(ShareField);
            _shippedShare = _profile.LampStaggerShare;

            Time.timeScale = 1f;
            yield return _stage.FrameOn(Village);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            GameObject tavern = GameObject.Find("tavern");
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 tavernFront = (Vector2)tavern.transform.position + new Vector2(0f, 1.5f);

            foreach (bool staggered in new[] { false, true })
            {
                ShareField.SetValue(_profile, staggered ? _shippedShare : 0f);
                string tag = staggered ? "after" : "before";
                yield return Lens(2f);
                foreach (float hour in Hours)
                    yield return Shoot(clock, output, $"{tag}-village-{Clock(hour)}", Village, hour);
                yield return Lens(1f);
                yield return Shoot(clock, output, $"{tag}-tavern-{Clock(TavernHour)}", tavernFront, TavernHour);
            }
            ShareField.SetValue(_profile, _shippedShare);
        }

        static string Clock(float h)
        {
            int m = Mathf.RoundToInt(h * 60f);
            return $"{m / 60:00}{m % 60:00}";
        }

        IEnumerator Lens(float widen)
        {
            int referenceHeight = Mathf.RoundToInt(GameLensHalfHeight * 2f * widen * Read<int>("assetsPPU"));
            Write("refResolutionY", referenceHeight);
            Write("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            bool tallerThanPlate = referenceHeight > _stage.Height;
            _lens.enabled = !tallerThanPlate;
            if (tallerThanPlate)
                _stage.Camera.orthographicSize = referenceHeight * 0.5f / Read<int>("assetsPPU");
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        IEnumerator Shoot(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, float hour)
        {
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            clock.SeekTo((1.0 + hour / 24.0) * clock.Config.SecondsPerDay);
            // Two real seconds after the jump: every throttled light and every hour-driven piece has caught up.
            yield return new WaitForSecondsRealtime(2f);
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            foreach (var light in Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None))
                light.PushLookNow();
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
            byte[] frame = _stage.Capture();
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(frame);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Vector3 cam = _stage.Camera.transform.position;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int staggered = 0, lamps = 0;
            foreach (var light in Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None))
            {
                lamps++;
                if (light.Staggers) staggered++;
            }
            File.WriteAllText(Path.Combine(output, name + ".txt"), string.Format(CultureInfo.InvariantCulture,
                "hour={0:R}\ncameraX={1:R}\ncameraY={2:R}\northoHalfHeight={3:R}\nwidth={4}\nheight={5}\n" +
                "darkness={6:R}\nstaggerShare={7:R}\nstaggerGlobal={8}\nsceneLights={9}\nstaggeredLights={10}\n",
                clock.HourOfDay, cam.x, cam.y, _stage.Camera.orthographicSize, _stage.Width, _stage.Height,
                1f - LightMath.Luminance(tint), _profile.LampStaggerShare, Shader.GetGlobalVector("_HHLampStagger"),
                lamps, staggered));
        }

        T Read<T>(string property) => (T)_lens.GetType().GetProperty(property).GetValue(_lens);
        void Write(string property, object value) => _lens.GetType().GetProperty(property).SetValue(_lens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            if (_profile != null && ShareField != null) ShareField.SetValue(_profile, _shippedShare);
            if (_lens != null)
            {
                Write("refResolutionX", _refX);
                Write("refResolutionY", _refY);
                _lens.enabled = _lensEnabled;
                _lens = null;
            }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
