#if UNITY_EDITOR || (HH_DEVICE_TEST && UNITY_STANDALONE_WIN)
using System.Collections;
using System.IO;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace HiddenHarbours.App
{
    // Exercise the same contacts as the phone. Never set an intent or force a transition.
    public sealed class DeviceRoute
    {
        readonly DeviceThumbs _pad;
        readonly ControlSwitcher _controls;
        readonly Transform _walker;
        readonly BoatController _boat;
        readonly string _folder;
        readonly WharfLadder _ladder;
        readonly TavernDoor _door;
        Touchscreen _screen;
        public bool Boarded, Steered, Braked, Landed, Entered, Talked;

        public DeviceRoute(DeviceThumbs pad, ControlSwitcher controls, Transform walker, Transform boat,
            WharfLadder ladder, TavernDoor door)
        {
            _ladder = ladder;
            _door = door;
            _pad = pad;
            _controls = controls;
            _walker = walker;
            _boat = boat.GetComponent<BoatController>();
            _folder = System.Environment.GetEnvironmentVariable("DEVICE_LEG") == null
                ? System.Environment.GetEnvironmentVariable("DEVICE_PLATES") : null;
        }

        void Finger(int id, Vector2 point, Phase phase) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, position = point, phase = phase });

        Camera _manualCamera;
        IEnumerator Frames(int count)
        {
            while (count-- > 0)
            {
                if (_manualCamera != null) _manualCamera.Render();
                yield return null;
            }
        }

        IEnumerator Tap(Vector2 point)
        {
            Finger(2, point, Phase.Began);
            yield return Frames(3);
            Finger(2, point, Phase.Ended);
            yield return Frames(4);
        }

        IEnumerator Move(Vector2 direction, int count)
        {
            var at = _pad.StickCentre + direction.normalized * (_pad.Radius * 0.9f);
            Finger(1, at, Phase.Began);
            yield return Frames(count);
            Finger(1, at, Phase.Ended);
            yield return Frames(4);
        }

        public static void Capture(string path)
        {
            // Batchmode has no Game View present. Render the game camera and its overlay
            // canvases into a target of the same size without waiting for end-of-frame.
            var camera = Camera.main;
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var overlays = new System.Collections.Generic.List<(Canvas canvas, Camera previous, float distance, int layer)>();
            try
            {
                camera.targetTexture = target;
                // Include both the region overlay and the persistent rig's canvases.
                var region = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                var canvases = new System.Collections.Generic.List<Canvas>(
                    RegionTravelCoordinator.InTrialScene<Canvas>(region));
                if (camera.gameObject.scene != region)
                    canvases.AddRange(RegionTravelCoordinator.InTrialScene<Canvas>(camera.gameObject.scene));
                foreach (var c in canvases)
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add((c, c.worldCamera, c.planeDistance, c.sortingLayerID));
                    var layers = SortingLayer.layers;
                    c.sortingLayerID = layers[layers.Length - 1].id;
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = camera;
                    c.planeDistance = Mathf.Max(1, camera.nearClipPlane + 1);
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                foreach (var item in overlays)
                {
                    item.canvas.sortingLayerID = item.layer;
                    item.canvas.worldCamera = item.previous;
                    item.canvas.planeDistance = item.distance;
                    item.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(texture);
            }

        }

        IEnumerator Record(string stage)
        {
            yield return Frames(4);
            Debug.Log($"[Phone] {stage} mode={_controls.Mode} feet={_walker.position:F2} helm={_controls.HelmWorldPosition:F2} boat={_boat.transform.position:F2} label={InteractOffer.Current.Label} reach={_controls.CanInteract()} face={_controls.FacesTheStepAshore()} ladder={_controls.LooksAtALadderAshore()} oars={_boat.LeftOar},{_boat.RightOar}");
            if (!string.IsNullOrEmpty(_folder) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Capture(Path.Combine(_folder, stage + ".png"));
                yield return Frames(4);
            }
        }

        IEnumerator FinishClimb()
        {
            for (int i = 0; i < 900 && _controls.IsBoardingMove; i++) yield return Frames(1);
            yield return Frames(5);
        }

#if HH_DEVICE_TEST && UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // DEVICE_LEG 0..5 runs the contact route once under one of the same six
        // conditions. Do not take readbacks or encode PNGs in a timed journey.
        public IEnumerator Journey(int leg)
        {
            var camera = Camera.main;
            var previous = camera.targetTexture;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            camera.targetTexture = target;
            var frames = new float[4096];
            int n = 0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext context, Camera cam)
            {
                if (cam == camera && n < frames.Length) frames[n++] = 1000 * Time.unscaledDeltaTime;
            }
            try
            {
                var clock = GameServices.Clock;
                var config = GameServices.Config;
                config.HullReflectionResolutionDivisor = 1 + leg % 2;
                // St Peters still serializes the old calm ceiling. Drive a controlled
                // rough sea through the real weather model for this Windows probe only.
                var service = (HiddenHarbours.Environment.EnvironmentService)GameServices.Environment;
                var originalWind = service.ActiveWindProfile;
                if (leg / 2 == 1)
                {
                    var wind = originalWind;
                    wind.MeanStrength = wind.CalmMaxStrength =
                        HiddenHarbours.Environment.WeatherModel.WindStrengthFor(0.83f);
                    wind.StrengthVariability = wind.GustStrength = wind.SystemStrength = 0;
                    service.ActiveWindProfile = wind;
                }
                clock.SeekTo((leg / 2 == 2 ? 22 : 13) * config.SecondsPerHour);
                clock.IsHeld = true;
                yield return Frames(32);
                Debug.Log($"[Phone] leg={leg} hour={clock.HourOfDay:F2} sea={GameServices.Environment.Sample().SeaState01:F3}");
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
                yield return Frames(8);
                if (n == 0) _manualCamera = camera;
                if (leg / 2 == 1)
                {
                    string save = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
                    if (!string.IsNullOrEmpty(save))
                        Capture(Path.Combine(Path.GetDirectoryName(save), $"rough-{leg}.png"));
                    yield return Frames(10);
                    n = 0;
                    float elapsed = 0;
                    while (elapsed < 50 && n < frames.Length)
                    {
                        yield return Frames(1);
                        elapsed += Time.unscaledDeltaTime;
                    }
                    System.Array.Sort(frames, 0, n);
                    if (n > 0)
                        Debug.Log($"[Phone] exposed leg={leg} n={n} p50={frames[n/2]:F2} p95={frames[Mathf.CeilToInt(n*0.95f)-1]:F2}");
                }
                n = 0;
                yield return Run();
                service.ActiveWindProfile = originalWind;
                System.Array.Sort(frames, 0, n);
                if (n > 0)
                    Debug.Log($"[Phone] journey leg={leg} n={n} p50={frames[n/2]:F2} p95={frames[Mathf.CeilToInt(n*0.95f)-1]:F2} max={frames[n-1]:F2}");
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
                _manualCamera = null;
                GameServices.Clock.IsHeld = false;
                camera.targetTexture = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        static double[] TrialTimes()
        {
            // Use the same active region asset as the wave field. SeaState01At
            // can instead sample the scene's legacy inline wind profile.
            var sea = (IWaveWindSource)GameServices.Environment;
            double hour = GameServices.Config.SecondsPerHour;
            double rough = 0;
            float closest = float.MaxValue;
            for (int day = 0; day < 365; ++day)
            for (int h = 9; h <= 16; ++h)
            {
                double t = (day * 24 + h) * hour;
                float distance = Mathf.Abs(sea.WaveWindAt(t).SeaState01 - 0.83f);
                if (distance >= closest) continue;
                closest = distance;
                rough = t;
            }
            return new[] { 13 * hour, rough, 22 * hour };
        }

        public IEnumerator Measure()
        {
            // Compare at the same ladder with the same camera, clock and weather.
            // Each condition gets 2 pairs, reversing the order in the second pass.
            var clock = GameServices.Clock;
            var config = GameServices.Config;
            var sea = GameServices.Environment;
            double[] times = TrialTimes();
            string[] cases = { "day", "windiest", "night" };
            float[] frames = new float[4096];
            int original = config.HullReflectionResolutionDivisor;
            // A hidden Windows player may skip presenting the back buffer. Verify
            // the game camera rendered on every measured frame, including in CI.
            var camera = Camera.main;
            var previous = camera.targetTexture;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            camera.targetTexture = target;
            int rendered = 0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext context, Camera cam)
            {
                if (cam == camera) rendered++;
            }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
            try
            {
                clock.IsHeld = true;
                Debug.Log($"[Phone] start {Screen.width}x{Screen.height} cap={Application.targetFrameRate} gpu={SystemInfo.graphicsDeviceName} mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} texture={Texture.currentTextureMemory}");
                for (int pass = 0; pass < 2; ++pass)
                for (int scene = 0; scene < times.Length; ++scene)
                for (int test = 0; test < 2; ++test)
                {
                    int divisor = 1 + (pass ^ test);
                    config.HullReflectionResolutionDivisor = divisor;
                    clock.SeekTo(times[scene]);
                    yield return Frames(30);
                    yield return Record(cases[scene] + "-" + divisor);
                    int before = rendered;
                    yield return Frames(8);
                    bool manual = rendered == before;
                    before = rendered;
                    int n = 0;
                    float elapsed = 0;
                    int late = 0;
                    while (elapsed < 50 && n < frames.Length)
                    {
                        yield return null;
                        if (manual) camera.Render();
                        float dt = Time.unscaledDeltaTime;
                        elapsed += dt;
                        if (dt > 0.035f) late++;
                        frames[n++] = dt * 1000;
                    }
                    System.Array.Sort(frames, 0, n);
                    Debug.Log($"[Phone] bench {cases[scene]} divisor={divisor} pass={pass} hour={clock.HourOfDay:F2} sea={sea.Sample().SeaState01:F3} n={n} rendered={rendered-before} manual={manual} elapsed={elapsed:F3} p50={frames[n/2]:F2} p95={frames[Mathf.CeilToInt(n*0.95f)-1]:F2} late35={late} mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} texture={Texture.currentTextureMemory}");
                }
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
                camera.targetTexture = previous;
                RenderTexture.ReleaseTemporary(target);
                config.HullReflectionResolutionDivisor = original;
            }
            clock.IsHeld = false;
            clock.SeekTo(times[0]);
        }
#endif

        public IEnumerator Run()
        {
            _screen = InputSystem.AddDevice<Touchscreen>();
            InputSystem.EnableDevice(_screen);
            Debug.Log($"[Phone] route {_folder} {Screen.width}x{Screen.height} pad={_pad.StickCentre} tap={_pad.ActionCentre}");
            try
            {
                yield return Frames(25);
                yield return Record("wharf");
                yield return Tap(_pad.ActionCentre);
                yield return FinishClimb();
                Boarded = _controls.Mode == ControlMode.OnDeck;
                yield return Record("on-deck");
                for (int i = 0; i < 10 && Boarded && !_controls.TakesTheHelmOnThisPress(); i++)
                    yield return Move(_controls.HelmWorldPosition - _walker.position, 3);
                if (_controls.TakesTheHelmOnThisPress()) yield return Tap(_pad.ActionCentre);
                yield return Record("at-oars");
                if (_controls.Mode == ControlMode.Aboard)
                {
                    Vector2 push = _pad.StickCentre + new Vector2(0.65f, 0.65f) * _pad.Radius;
                    Finger(1, push, Phase.Began);
                    yield return Frames(5);
                    Steered = _boat.LeftOar != _boat.RightOar;
                    yield return Record("steering");
                    Finger(2, _pad.SecondCentre, Phase.Began);
                    yield return Frames(5);
                    Braked = Steered && _boat.LeftOar == 0 && _boat.RightOar == 0;
                    yield return Record("braking");
                    Finger(1, push, Phase.Ended);
                    Finger(2, _pad.SecondCentre, Phase.Ended);
                    yield return Frames(5);
                    yield return Tap(_pad.ActionCentre);
                }
                if (_controls.Mode == ControlMode.OnDeck)
                {
                    Vector2 ladder = _ladder.WorldPosition;
                    for (int i = 0; i < 5 && !_controls.LooksAtALadderAshore(); ++i)
                        yield return Move(ladder - (Vector2)_walker.position, 5);
                    yield return Record("face-ladder");
                    yield return Tap(_pad.ActionCentre);
                    yield return FinishClimb();
                }
                Landed = Boarded && _controls.Mode == ControlMode.OnFoot;
                yield return Record("landing");
                if (_controls.Mode == ControlMode.OnFoot)
                {
                    yield return Tap(_pad.RouteCentre);
                    yield return Frames(35);
                    var tavern = _door.GetComponent<BuildingInterior>();
                    Debug.Log($"[Phone] door={tavern.DoorWorld} street={_walker.position}");
                    yield return Record("street");
                    for (int i = 0; i < 20 && !tavern.IsInside; i++)
                        yield return Move(Vector2.up, 5);
                    Entered = tavern.IsInside;
                    // Crossing the cutaway can leave us just inside the threshold.
                    // Walk into the room before looking for the nearest speaker, or
                    // the villager outside the west wall wins at some frame rates.
                    for (int i = 0; Entered && i < 6 && _walker.position.y < tavern.DoorWorld.y + 1.6f; i++)
                        yield return Move(Vector2.up, 4);
                    yield return Record("tavern");
                    var talk = _pad.Talk;
                    for (int i = 0; i < 24 && Entered && !talk.IsShowing; i++)
                    {
                        if (InteractOffer.Current.Source == InteractOfferSource.Conversation || InteractChooser.IsOpen)
                        {
                            yield return Tap(_pad.ActionCentre);
                            continue;
                        }
                        Vector2 to = Vector2.zero;
                        float best = float.MaxValue;
                        foreach (var npc in RegionTravelCoordinator.InTrialScene<Interactable>(_door.gameObject.scene))
                        {
                            Vector2 delta = npc.transform.position - _walker.position;
                            if (npc.Kind != InteractKind.Talk || delta.sqrMagnitude >= best) continue;
                            best = delta.sqrMagnitude;
                            to = delta;
                        }
                        yield return Move(to, 4);
                    }
                    Talked = talk.IsShowing;
                    yield return Record("conversation");
                }
                Debug.Log($"[Phone] board={Boarded} steer={Steered} brake={Braked} land={Landed} enter={Entered} talk={Talked}");
            }
            finally { InputSystem.RemoveDevice(_screen); }
        }
    }
}
#endif
