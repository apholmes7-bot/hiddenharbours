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
    /// <b>A lit room at dusk, photographed.</b> An evidence run only, asked for on the command line with
    /// <c>-eveningIndoorsPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device, and the
    /// plates are for a person to look at). It takes the game's own camera on St Peters at 12:00, 20:00, 21:00
    /// and 23:00: outdoors on the green and at a house front, then inside that house with four wall lamps of
    /// the kind a lit barroom carries (the work-floodlight preset at a barroom's brightness and reach). No room
    /// on this branch carries its own lamps yet, so the fixture hangs them, the way a room builder would.
    ///
    /// <para>Inside, each hour is taken twice in the SAME frame (engine time stopped): once with the lamps
    /// marked as lamps in a room, once without. The pair is the before/after of the indoor pool colour alone,
    /// with nothing else in the frame able to move between them. The mark is found by name, so the same file
    /// runs on a build that does not have it (it then takes the unmarked plate only).</para>
    /// </summary>
    public class EveningIndoorsPlatePlayTests
    {
        const string Region = "StPeters";
        const string HouseName = "redSaltbox";
        const string GreenLampName = "light.st_peters.lantern_post_green";
        const string IndoorMark = "Indoor";
        const string OwnColourDial = "IndoorPoolOwnColour";
        const string ProfileResource = "LampShadowProfile";
        static readonly float[] OwnColourSweep = { 0.75f, 1f };
        static readonly float[] Hours = { 12f, 20f, 21f, 23f };

        // The lamps, as the barroom carries them: the work-floodlight look, the back pair dimmed and the
        // door-end pair brighter and farther, the flame a little under head height.
        const LightPresets.Kind LampPreset = LightPresets.Kind.Floodlight;
        const float BackLampIntensityScale = 0.3f, BackLampReachMetres = 6f;
        const float FrontLampIntensityScale = 1.2f, FrontLampReachMetres = 7f;
        const float LampHeightMetres = 1.7f;
        const float FramesPerSecond = 60f;
        const int SettleFrames = 90;   // a game second and a half at the fixed step, so every clock check has run

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        float _previousCapture;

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

        [UnityTest, Timeout(600000)]
        public IEnumerator ALitRoomAndTheVillage_AtNoonDuskAndNight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-eveningIndoorsPlates");
            if (output == null) Assert.Ignore("Evening-indoors plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / FramesPerSecond;   // the same engine time per frame on every run
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "EveningIndoorsPlates");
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

            GameObject house = GameObject.Find(HouseName);
            Assert.IsNotNull(house, "no " + HouseName + " in the scene");
            var interior = house.GetComponent<HiddenHarbours.World.BuildingInterior>();
            Assert.IsNotNull(interior, HouseName + " has no seamless interior");
            GameObject green = GameObject.Find(GreenLampName);
            Assert.IsNotNull(green, "no lantern on the green");

            var footprint = interior.Footprint;
            Vector2 centre = footprint.Centre;
            Vector2 greenAt = (Vector2)green.transform.position + new Vector2(0f, 1f);
            Vector2 houseFront = centre + new Vector2(0f, -footprint.LengthMetres * footprint.DepthScale);

            Time.timeScale = 1f;
            yield return _stage.FrameOn(greenAt);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;

            foreach (float hour in Hours)
                yield return Shoot(clock, output, "outside-green-" + Stamp(hour), greenAt, hour);
            foreach (float hour in Hours)
                yield return Shoot(clock, output, "outside-house-" + Stamp(hour), houseFront, hour);

            // Inside: the player stands in the room, so the shell comes away the way it does in play.
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = centre + new Vector2(0f, 0.3f);
            if (body != null) body.position = inside;
            player.transform.position = inside;
            HangLamps(footprint);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            PropertyInfo mark = typeof(SceneLight).GetProperty(IndoorMark, BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo ownColour = typeof(LampShadowProfile).GetProperty(OwnColourDial, BindingFlags.Public | BindingFlags.Instance);
            var profile = Resources.Load<LampShadowProfile>(ProfileResource);
            foreach (float hour in Hours)
            {
                SetMark(mark, mark != null);
                yield return Shoot(clock, output, "inside-" + Stamp(hour), centre, hour);
                if (mark == null) continue;
                // The dial, swept in the same frozen frame: how much of the tint the room's lamps take out.
                if (ownColour != null && profile != null)
                {
                    float shipped = (float)ownColour.GetValue(profile);
                    foreach (float w in OwnColourSweep)
                    {
                        ownColour.SetValue(profile, w);
                        for (int i = 0; i < 2; i++) yield return null;
                        SavePlate(clock, output, "inside-" + Stamp(hour) + "-own" + Mathf.RoundToInt(w * 100f).ToString("000", CultureInfo.InvariantCulture));
                    }
                    ownColour.SetValue(profile, shipped);
                }
                SetMark(mark, false);
                for (int i = 0; i < 2; i++) yield return null;
                SavePlate(clock, output, "inside-" + Stamp(hour) + "-unmarked");
            }
            File.WriteAllText(Path.Combine(output, "inside.txt"),
                "inside=" + interior.IsInside + "\nmarkFound=" + (mark != null) + "\nlamps=" + _lamps.Length + "\n");
        }

        GameObject[] _lamps = new GameObject[0];

        void HangLamps(HiddenHarbours.World.InteriorFootprint footprint)
        {
            float halfW = footprint.WidthMetres * 0.5f, halfL = footprint.LengthMetres * 0.5f * footprint.DepthScale;
            Vector2 c = footprint.Centre;
            _lamps = new[]
            {
                Lamp("evening.lamp.back_west", c + new Vector2(-halfW * 0.5f, halfL * 0.8f), BackLampIntensityScale, BackLampReachMetres),
                Lamp("evening.lamp.back_east", c + new Vector2(halfW * 0.5f, halfL * 0.8f), BackLampIntensityScale, BackLampReachMetres),
                Lamp("evening.lamp.front_west", c + new Vector2(-halfW * 0.9f, -halfL * 0.5f), FrontLampIntensityScale, FrontLampReachMetres),
                Lamp("evening.lamp.front_east", c + new Vector2(halfW * 0.9f, -halfL * 0.5f), FrontLampIntensityScale, FrontLampReachMetres),
            };
        }

        GameObject Lamp(string name, Vector2 at, float intensityScale, float reach)
        {
            var go = _stage.Track(new GameObject(name));
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var light = go.AddComponent<SceneLight>();
            LightPresets.ApplyFitting(light, LampPreset, 0f);
            light.Intensity = LightPresets.For(LampPreset).Intensity * intensityScale;
            light.ReachMetres = reach;
            light.LampHeightMeters = LampHeightMetres;
            light.CastsShadows = false;
            return go;
        }

        void SetMark(PropertyInfo mark, bool on)
        {
            if (mark == null) return;
            foreach (GameObject go in _lamps)
                if (go != null) mark.SetValue(go.GetComponent<SceneLight>(), on);
        }

        static string Stamp(float hour) => Mathf.RoundToInt(hour * 100f).ToString("0000", CultureInfo.InvariantCulture);

        IEnumerator Shoot(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, float hour)
        {
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            clock.SeekTo((1.0 + hour / 24.0) * clock.Config.SecondsPerDay);
            for (int i = 0; i < SettleFrames; i++) yield return null;
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
            SavePlate(clock, output, name);
        }

        void SavePlate(HiddenHarbours.Environment.GameClock clock, string output, string name)
        {
            byte[] frame = _stage.Capture();
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(frame);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            Vector3 cam = _stage.Camera.transform.position;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            File.WriteAllText(Path.Combine(output, name + ".txt"), string.Format(CultureInfo.InvariantCulture,
                "hour={0:R}\ncameraX={1:R}\ncameraY={2:R}\northoHalfHeight={3:R}\nwidth={4}\nheight={5}\ntint={6:R},{7:R},{8:R}\n",
                clock.HourOfDay, cam.x, cam.y, _stage.Camera.orthographicSize, _stage.Width, _stage.Height,
                tint.r, tint.g, tint.b));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            _lamps = new GameObject[0];
            Time.timeScale = 1f;
            Time.captureDeltaTime = _previousCapture;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
