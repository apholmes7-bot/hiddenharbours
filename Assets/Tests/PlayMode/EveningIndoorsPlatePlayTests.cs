using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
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
    /// <para>Every view is taken twice in the SAME frame (engine time stopped): with the room light
    /// (<see cref="RoomAmbient"/>, put on the room sheet as a builder would) on and off. The pair is the
    /// before/after of the room light alone, with nothing else in the frame able to move between them. The
    /// player stands in the room for every plate, so the outdoor pairs (21:00 and 23:00) show whether
    /// anything beyond the walls changed. <c>-eveningIndoorsHouse tavern -eveningIndoorsOwnLamps</c> runs
    /// the same pairs on a room that carries its own lamps, framed from its pivot as its own plates are.</para>
    /// </summary>
    public class EveningIndoorsPlatePlayTests
    {
        const string Region = "StPeters";
        const string HouseName = "redSaltbox";
        const string GreenLampName = "light.st_peters.lantern_post_green";
        const string HouseArg = "-eveningIndoorsHouse";
        const string OwnLampsArg = "-eveningIndoorsOwnLamps";
        const string BloomCheckArg = "-eveningIndoorsBloomCheck";
        // Where the player stands: a step up from the hung-lamp room's centre, or from a lamp-carrying
        // room's pivot (the tavern's own plates stand him 0.6 m in and frame its front 1.5 m up).
        const float HungLampsStandStepMetres = 0.3f;
        const float OwnLampsStandStepMetres = 0.6f;
        const float OwnLampsFrontStepMetres = 1.5f;
        static readonly float[] Hours = { 12f, 20f, 21f, 23f };
        static readonly float[] OutsideHours = { 21f, 23f };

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

            // The house: the fixture saltbox (lamps hung here), or a room that carries its own lamps
            // ("-eveningIndoorsHouse tavern -eveningIndoorsOwnLamps"), framed from its pivot as its own
            // plates frame it.
            string houseName = Arg(HouseArg) ?? HouseName;
            bool ownLamps = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), OwnLampsArg) >= 0;
            GameObject house = GameObject.Find(houseName);
            Assert.IsNotNull(house, "no " + houseName + " in the scene");
            var interior = house.GetComponent<HiddenHarbours.World.BuildingInterior>();
            Assert.IsNotNull(interior, houseName + " has no seamless interior");
            GameObject green = GameObject.Find(GreenLampName);
            Assert.IsNotNull(green, "no lantern on the green");

            var footprint = interior.Footprint;
            Vector2 pivot = house.transform.position;
            Vector2 centre = ownLamps ? pivot : footprint.Centre;
            Vector2 standAt = centre + new Vector2(0f, ownLamps ? OwnLampsStandStepMetres : HungLampsStandStepMetres);
            Vector2 greenAt = (Vector2)green.transform.position + new Vector2(0f, 1f);
            Vector2 houseFront = ownLamps ? pivot + new Vector2(0f, OwnLampsFrontStepMetres)
                                          : centre + new Vector2(0f, -footprint.LengthMetres * footprint.DepthScale);

            Time.timeScale = 1f;
            yield return _stage.FrameOn(centre);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;

            // The player stands in the room for EVERY plate, so the shell is off and the room sheet shown
            // the way it is in play, and the outdoor pairs prove the room light stops at the walls.
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = standAt;
            player.transform.position = standAt;
            if (!ownLamps) HangLamps(footprint);
            SetMark(true);
            // The room light, put on the room sheet the way a room builder would.
            RoomAmbient ambient = RoomAmbient.Attach(interior.RoomRenderer);
            Assert.IsNotNull(ambient, houseName + " has no room sheet");
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;

            var report = new StringBuilder();
            foreach (float hour in Hours)
            {
                yield return Pair(clock, output, ambient, interior.RoomRenderer, "inside-" + Stamp(hour), centre, hour, report);
                if (System.Array.IndexOf(OutsideHours, hour) < 0) continue;
                yield return Pair(clock, output, ambient, interior.RoomRenderer, "outside-house-" + Stamp(hour), houseFront, hour, report);
                yield return Pair(clock, output, ambient, interior.RoomRenderer, "outside-green-" + Stamp(hour), greenAt, hour, report);
            }
            report.Append("inside=").Append(interior.IsInside).Append("\nhouse=").Append(houseName)
                  .Append("\nownLamps=").Append(ownLamps).Append("\nhungLamps=").Append(_lamps.Length).Append('\n');
            File.WriteAllText(Path.Combine(output, "inside.txt"), report.ToString());
        }

        /// <summary>One view, twice in the same frozen frame: the room light on ("-after") and off ("-before").
        /// Nothing else in the frame can move between the two.</summary>
        IEnumerator Pair(HiddenHarbours.Environment.GameClock clock, string output, RoomAmbient ambient,
                         SpriteRenderer room, string name, Vector2 at, float hour, StringBuilder report)
        {
            ambient.enabled = true;
            yield return Shoot(clock, output, name + "-after", at, hour);
            report.Append(name).Append(": lit=").Append(ambient.IsLit).Append(" factor=")
                  .Append(ambient.Factor.ToString("F3")).Append('\n');
            WriteRoomRect(output, name, ambient, room);
            File.WriteAllText(Path.Combine(output, name + "-after-pools.txt"), PoolReport());
            ambient.enabled = false;
            for (int i = 0; i < 2; i++) yield return null;
            SavePlate(clock, output, name + "-before");
            File.WriteAllText(Path.Combine(output, name + "-before-pools.txt"), PoolReport());
            ambient.enabled = true;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), BloomCheckArg) < 0) yield break;
            // The same pair with the grade's bloom held off at the moment of capture: what of the outdoor
            // change is the post-process halo of the brighter room, and what (if anything) is light.
            var cameraData = _stage.Camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            bool post = cameraData != null && cameraData.renderPostProcessing;
            for (int i = 0; i < 2; i++) yield return null;
            int volumes = HoldBloomOff();
            if (cameraData != null) cameraData.renderPostProcessing = false;
            SavePlate(clock, output, name + "-nobloom-after");
            WriteRoomRect(output, name + "-nobloom", ambient, room);
            if (cameraData != null) cameraData.renderPostProcessing = post;
            ambient.enabled = false;
            for (int i = 0; i < 2; i++) yield return null;
            HoldBloomOff();
            if (cameraData != null) cameraData.renderPostProcessing = false;
            SavePlate(clock, output, name + "-nobloom-before");
            if (cameraData != null) cameraData.renderPostProcessing = post;
            ambient.enabled = true;
            report.Append(name).Append(": post=").Append(post).Append(" bloomVolumes=").Append(volumes).Append('\n');
        }

        /// <summary>Every lamp pool drawn this frame, as its property block holds it.</summary>
        static string PoolReport()
        {
            var sb = new StringBuilder();
            var mpb = new MaterialPropertyBlock();
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())   // the pools are hidden objects
            {
                if (r.sharedMaterial == null || r.sharedMaterial.shader == null) continue;
                if (r.sharedMaterial.shader.name != "HiddenHarbours/LampPool") continue;
                r.GetPropertyBlock(mpb);
                sb.Append(r.name).Append(" on=").Append(r.enabled && r.gameObject.activeInHierarchy)
                  .Append(" layer=").Append(r.sortingLayerName).Append(" order=").Append(r.sortingOrder)
                  .Append(" color=").Append(mpb.GetVector("_PoolColor").ToString("F4"))
                  .Append(" room=").Append(mpb.GetVector("_PoolRoom").ToString("F2"))
                  .Append(" roomColor=").Append(mpb.GetVector("_PoolRoomColor").ToString("F4"))
                  .Append(" lamp=").Append(mpb.GetVector("_PoolLamp").ToString("F2")).Append('\n');
            }
            foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.InstanceID))
                if (r.name == "RoomLight")
                    sb.Append("RoomLight on=").Append(r.enabled).Append(" layer=").Append(r.sortingLayerName)
                      .Append(" order=").Append(r.sortingOrder).Append(" bounds=").Append(r.bounds).Append('\n');
            return sb.ToString();
        }

        static int HoldBloomOff()
        {
            int found = 0;
            foreach (var volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            {
                var profile = volume.profile;   // the volume's own runtime copy, never the asset
                if (profile != null && profile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom))
                {
                    bloom.active = false;
                    bloom.intensity.value = 0f;
                    found++;
                }
            }
            return found;
        }

        /// <summary>The room sheet's screen rectangle in plate pixels (origin bottom-left, as captured).</summary>
        void WriteRoomRect(string output, string name, RoomAmbient ambient, SpriteRenderer room)
        {
            Bounds b = ambient.IsLit ? ambient.Edge : room.bounds;
            Vector3 lo = _stage.Camera.WorldToScreenPoint(b.min), hi = _stage.Camera.WorldToScreenPoint(b.max);
            float sx = (float)_stage.Width / _stage.Camera.pixelWidth, sy = (float)_stage.Height / _stage.Camera.pixelHeight;
            File.WriteAllText(Path.Combine(output, name + "-room.txt"), string.Format(CultureInfo.InvariantCulture,
                "roomMinX={0:R}\nroomMinY={1:R}\nroomMaxX={2:R}\nroomMaxY={3:R}\n", lo.x * sx, lo.y * sy, hi.x * sx, hi.y * sy));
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

        void SetMark(bool on)
        {
            foreach (GameObject go in _lamps)
                if (go != null) go.GetComponent<SceneLight>().Indoor = on;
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
