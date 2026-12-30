#if UNITY_EDITOR
using System.Collections;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Opt-in pictures of the sailing dinghy: set HH_DINGHY_FILM to a folder. Boarded and steered at St
    /// Peters through the development picker, in the game's own camera, under a steady wind.
    /// </summary>
    public class ZzSailingDinghyFilm
    {
        const string Variable = "HH_DINGHY_FILM";
        const string HullPath = "Assets/_Project/Data/Boats/SailingDinghy.asset";
        const int Fps = 30;
        const float WindKn = 11f, SailingMs = 2.1f;

        /// <summary>The scene's own weather and tide, with the wind held.</summary>
        sealed class SteadyWind : IEnvironmentService
        {
            public IEnvironmentService Of;
            public Vector2 Wind;
            public int WorldSeed => Of.WorldSeed;
            public WeatherSeeds WeatherSeeds => Of.WeatherSeeds;
            public TideProfile ActiveTideProfile { get => Of.ActiveTideProfile; set => Of.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                EnvironmentSample e = Of.Sample();
                return new EnvironmentSample(Wind, e.CurrentVector, e.TideHeight, e.SeaState, e.Visibility, e.SeaState01);
            }
            public float TideHeightAt(double t) => Of.TideHeightAt(t);
            public float WaterLevelAt(double t) => Of.WaterLevelAt(t);
            public float SeaState01At(double t) => Of.SeaState01At(t);
        }

        WharfNightStage _stage;
        bool _intro;
        float _capture;
        IEnvironmentService _was;
        BoatController _boat;
        PlayerWalkController _player;
        DevBoatPicker _picker;
        CameraFollow _follow;
        string _out;

        [UnityTearDown]
        public IEnumerator Release()
        {
            Time.captureDeltaTime = _capture;
            if (_was != null) GameServices.Environment = _was;
            _was = null;
            if (_stage == null) yield break;
            yield return _stage.TearDown();
            GameServices.OpeningCinematicRunning = _intro;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _stage = null;
        }

        static Vector2 Along(float bearing) =>
            new Vector2(Mathf.Sin(bearing * Mathf.Deg2Rad), Mathf.Cos(bearing * Mathf.Deg2Rad));

        static float Depth(Vector2 at) => BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment,
            GameServices.Clock.TotalSeconds, at);

        static readonly (float OffWind, float Seconds)[] Course =
            { (65f, 9f), (-50f, 8f), (-160f, 6f), (155f, 6f) };

        /// <summary>Where the whole course has water under it and as much shore as possible in the picture.</summary>
        static Vector2 FindCourse(Vector2 near, out float windFrom)
        {
            float best = -1f;
            Vector2 start = near;
            windFrom = 0f;
            for (int dx = -160; dx <= 160; dx += 8)
                for (int dy = -160; dy <= 160; dy += 8)
                    for (int w = 0; w < 360; w += 45)
                    {
                        Vector2 at = near + new Vector2(dx, dy), p = at;
                        bool wet = Depth(p) > 1f;
                        float shore = 0f;
                        foreach (var leg in Course)
                        {
                            for (float d = 0f; d < leg.Seconds * SailingMs && wet; d += 3f)
                            {
                                p += Along(w + leg.OffWind) * 3f;
                                for (int k = 0; k < 8 && wet; k++) wet = Depth(p + Along(k * 45f) * 5f) > 0.9f;
                                for (int x = -9; x <= 9; x += 3)
                                    if (Depth(p + new Vector2(x, 6f)) < -0.3f || Depth(p + new Vector2(x, 8f)) < -0.3f) shore += 1f;
                            }
                            if (!wet) break;
                        }
                        if (wet && shore > best) { best = shore; start = at; windFrom = w; }
                    }
            Assert.GreaterOrEqual(best, 0f, "no water for the course");
            Debug.Log($"[dinghy film] start {start}, wind from {windFrom}, shore score {best}");
            return start;
        }

        IEnumerator Aboard()
        {
            _out = System.Environment.GetEnvironmentVariable(Variable);
            _capture = Time.captureDeltaTime;
            if (string.IsNullOrEmpty(_out)) Assert.Ignore($"Set {Variable} to a folder to film her.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(_out);
            _intro = GameServices.OpeningCinematicRunning;
            _stage = new WharfNightStage("StPeters", _out, 720);
            yield return _stage.Load();
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = false;
            var clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            yield return _stage.SetNight(11);
            // The first bright day of the scene's own weather, so she and the water can be seen.
            for (int day = 1; day < 60; day++)
            {
                clock.SeekTo((day + 11.0 / 24.0) * clock.Config.SecondsPerDay);
                EnvironmentSample e = GameServices.Environment.Sample();
                if (e.Visibility < 0.97f || e.SeaState01 > 0.35f) continue;
                Debug.Log($"[dinghy film] day {day}: visibility {e.Visibility:0.00}, sea {e.SeaState01:0.00}");
                break;
            }

            DevBoatPicker picker = _picker = Object.FindAnyObjectByType<DevBoatPicker>();
            var sw = Object.FindAnyObjectByType<ControlSwitcher>();
            _player = Object.FindAnyObjectByType<PlayerWalkController>();
            _boat = picker.GetComponent<BoatController>();
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(HullPath);
            Vector2 sea = FindCourse(_boat.transform.position, out _windFrom);
            _was = GameServices.Environment;
            GameServices.Environment = new SteadyWind { Of = _was, Wind = -Along(_windFrom) * SailDrive.ToMetresPerSecond(WindKn) };
            _boat.GetComponent<HullTideRide>().Configure(0f);
            _boat.transform.position = sea;
            Physics2D.SyncTransforms();
            picker.Show(hull);
            yield return null;
            RepairLedger.MarkRepaired(GameServices.Save?.Current, hull.Id);
            sw.ConfigureInTheWater(() => false);
            _player.transform.position = _boat.transform.position + _boat.transform.right;
            Assert.IsTrue(sw.BeginInteract(), "climb aboard");
            for (float t = 0; t < 10 && sw.IsBoardingMove; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            _player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.BeginInteract(), "take the tiller");
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            yield return null;
            _boat.GetComponent<DevBoatInput>().enabled = false;
            _follow = Object.FindFirstObjectByType<CameraFollow>();
            Transform target = _follow.Target;
            float smooth = _follow.Smooth;
            Camera.main.aspect = 16f / 9f;
            yield return _stage.FrameOn(_boat.transform.position);
            _follow = _stage.Camera.GetComponent<CameraFollow>();
            _follow.Target = target != null ? target : _boat.transform;
            _follow.Smooth = smooth;
            Time.captureDeltaTime = 1f / Fps;
            Time.timeScale = 1f;
        }

        float _windFrom;
        int _frame;

        /// <summary>Takes each frame after every boat has moved and laid her foam. A picture taken any earlier
        /// uses up the camera's one foam step of the frame before there is foam to lay, and films no wake.</summary>
        [DefaultExecutionOrder(32000)]
        sealed class FrameTaker : MonoBehaviour
        {
            public System.Action Take;
            void LateUpdate() => Take?.Invoke();
        }

        IEnumerator Leg(float offWind, float seconds, string save)
        {
            FrameTaker taker = save != null ? new GameObject("FrameTaker").AddComponent<FrameTaker>() : null;
            if (taker != null) taker.Take = () => _stage.SavePlate($"{save}-{_frame++:0000}.png", _stage.Capture());
            for (int i = 0; i < seconds * Fps; i++)
            {
                float left = Mathf.DeltaAngle(BoatKinematics.BearingDegrees(_boat.transform.up), _windFrom + offWind);
                _boat.SetControl(0f, Mathf.Clamp(left / 18f, -1f, 1f));
                yield return null;
            }
            if (taker != null) Object.DestroyImmediate(taker.gameObject);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film()
        {
            yield return Aboard();
            var rb = _boat.GetComponent<Rigidbody2D>();
            rb.rotation = -(_windFrom + 65f);
            _boat.transform.rotation = Quaternion.Euler(0f, 0f, rb.rotation);
            yield return Leg(65f, 4f, null);
            foreach (var leg in Course)
            {
                yield return Leg(leg.OffWind, leg.Seconds, "f");
                var sail = _boat.GetComponentInChildren<SailMeshLayer>();
                Debug.Log($"[dinghy film] frame {_frame}: off the wind {leg.OffWind}, " +
                          $"{SailDrive.ToKnots(rb.linearVelocity.magnitude):0.0} kn, boom {sail.Drawn.BoomDegrees:0}, heel {sail.Drawn.HeelDegrees:0}");
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Stills()
        {
            yield return Aboard();
            _follow.FramingHeld = true;
            _follow.SetFraming(8f, false);
            var rb = _boat.GetComponent<Rigidbody2D>();
            var presenter = _player.GetComponent<DeckRiderMeshPresenter>();
            Vector2 start = _boat.transform.position;
            foreach (bool night in new[] { false, true })
            {
                if (night)
                {
                    Time.captureDeltaTime = _capture;
                    yield return _stage.SetNight(23);
                    Time.captureDeltaTime = 1f / Fps;
                    Time.timeScale = 1f;
                }
                for (int h = 0; h < 360; h += night ? 90 : 45)
                {
                    float off = Mathf.DeltaAngle(_windFrom, h);
                    rb.position = start;
                    rb.rotation = -h;
                    _boat.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 0f, -h));
                    rb.linearVelocity = Along(h) * (Mathf.Abs(off) < 40f ? 0f : SailingMs);
                    rb.angularVelocity = 0f;
                    yield return Leg(off, 2.5f, null);
                    // The mast is taller than the hull is long: lift the view so the whole sail is in it.
                    _follow.enabled = false;
                    Vector3 c = _boat.transform.position;
                    _stage.Camera.transform.position = new Vector3(c.x, c.y + 1.6f, _stage.Camera.transform.position.z);
                    yield return null;
                    _stage.SavePlate($"s-{(night ? "night" : "day")}-{h:000}-off{off:0}.png", _stage.Capture());
                    _follow.enabled = true;
                    Debug.Log($"[dinghy film] still {h} night {night}: rider mesh {presenter.DrawsInsteadOfSprite} " +
                              $"'{presenter.NotDrawingReason}' state {presenter.DrawnStateKey}, helm side " +
                              $"{_boat.GetComponentInChildren<SailMeshLayer>().HelmSide:0.0}, hour {GameServices.Clock.HourOfDay:0.0}");
                }
            }
        }

        const string BoatFolder = "Assets/_Project/Data/Boats/";

        /// <summary>Her wake beside other small boats', each held at the same speed on the same water.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator Wakes()
        {
            yield return Aboard();
            _follow.FramingHeld = true;
            _follow.SetFraming(8f, false);
            var rb = _boat.GetComponent<Rigidbody2D>();
            Vector2 start = _boat.transform.position;
            float h = _windFrom + 65f;
            // Each small boat twice, first and last alike, on water left to clear between them: laid one straight
            // after another on one track, the later boat's trail stands on the earlier one's foam.
            var course = new[] { "SailingDinghy", "Dory", "DoryOutboard", "DoryOutboard", "Dory", "SailingDinghy" };
            for (int run = 0; run < course.Length; run++)
            {
                string name = course[run];
                rb.position = start + Vector2.right * 40f;
                for (int i = 0; i < 40 * Fps; i++) { rb.linearVelocity = Vector2.zero; yield return null; }
                _picker.Show(AssetDatabase.LoadAssetAtPath<BoatHullDef>(BoatFolder + name + ".asset"));
                yield return null;
                rb.position = start;
                rb.rotation = -h;
                _boat.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 0f, -h));
                for (int i = 0; i < 8 * Fps; i++)
                {
                    rb.linearVelocity = Along(h) * SailingMs;
                    rb.angularVelocity = 0f;
                    yield return null;
                }
                _stage.SavePlate($"w-{run}-{name}.png", _stage.Capture());
                Debug.Log($"[dinghy film] wake {run} {name}: {SailDrive.ToKnots(rb.linearVelocity.magnitude):0.0} kn");
            }
        }

        /// <summary>What she costs a frame beside the outboard dory, the two taken turn about. An editor figure.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator Cost()
        {
            yield return Aboard();
            Time.captureDeltaTime = 0f;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true);
            var rb = _boat.GetComponent<Rigidbody2D>();
            Vector2 start = _boat.transform.position;
            float h = _windFrom + 65f;
            string[] names = { "SailingDinghy", "DoryOutboard" };
            var frames = new[] { new System.Collections.Generic.List<double>(), new System.Collections.Generic.List<double>() };
            var watch = new System.Diagnostics.Stopwatch();
            for (int turn = 0; turn < 16; turn++)
            {
                int who = (turn + turn / 2) % 2;   // A B B A, so a drift over the run falls on both alike
                _picker.Show(AssetDatabase.LoadAssetAtPath<BoatHullDef>(BoatFolder + names[who] + ".asset"));
                yield return null;
                rb.position = start;
                rb.rotation = -h;
                _boat.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 0f, -h));
                var own = new System.Collections.Generic.List<double>();
                for (int i = 0; i < 260; i++)
                {
                    rb.linearVelocity = Along(h) * SailingMs;
                    rb.angularVelocity = 0f;
                    watch.Restart();
                    yield return null;
                    _stage.Camera.Render();
                    RenderTexture was = RenderTexture.active;
                    RenderTexture.active = _stage.Camera.targetTexture;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // waits for the graphics card
                    RenderTexture.active = was;
                    if (i >= 100) own.Add(watch.Elapsed.TotalMilliseconds);
                }
                frames[who].AddRange(own);
                own.Sort();
                Debug.Log($"[dinghy cost] turn {turn} {names[who]}: median {own[own.Count / 2]:0.000} ms");
                var sail = _boat.GetComponentInChildren<SailMeshLayer>();
                if (sail == null) continue;
                watch.Restart();
                for (int i = 0; i < 1000; i++) sail.Step(0.0001f);
                Debug.Log($"[dinghy cost] turn {turn} laying the sail once: {watch.Elapsed.TotalMilliseconds / 1000.0:0.0000} ms");
            }
            for (int who = 0; who < 2; who++)
            {
                frames[who].Sort();
                Debug.Log($"[dinghy cost] {names[who]}: {frames[who].Count} frames, median {frames[who][frames[who].Count / 2]:0.000} ms, " +
                          $"95th {frames[who][frames[who].Count * 95 / 100]:0.000} ms");
            }
            Object.DestroyImmediate(pixel);
        }
    }
}
#endif
