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
        Touchscreen _screen;
        public bool Boarded, Steered, Braked, Landed, Entered, Talked;

        public DeviceRoute(DeviceThumbs pad, ControlSwitcher controls, Transform walker, Transform boat)
        {
            _pad = pad;
            _controls = controls;
            _walker = walker;
            _boat = boat.GetComponent<BoatController>();
            _folder = System.Environment.GetEnvironmentVariable("DEVICE_PLATES");
        }

        void Finger(int id, Vector2 point, Phase phase) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, position = point, phase = phase });

        static IEnumerator Frames(int count)
        {
            while (count-- > 0) yield return null;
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
            var overlays = new System.Collections.Generic.List<(Canvas canvas, Camera previous, float distance)>();
            try
            {
                camera.targetTexture = target;
                foreach (var c in Object.FindObjectsByType<Canvas>())
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add((c, c.worldCamera, c.planeDistance));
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
            for (int i = 0; i < 250 && _controls.IsBoardingMove; i++) yield return null;
            yield return Frames(5);
        }

        #if HH_DEVICE_TEST && UNITY_STANDALONE_WIN && !UNITY_EDITOR
        public IEnumerator Measure()
        {
            // Compare at the same ladder with the same camera, clock and weather.
            // Each condition gets 2 pairs, reversing the order in the second pass.
            var clock = GameServices.Clock;
            var config = GameServices.Config;
            var sea = GameServices.Environment;
            double hour = config.SecondsPerHour;
            double rough = 0;
            for (int i = 0; i < 24 * 28; ++i)
                if (sea.SeaState01At(i * hour) > sea.SeaState01At(rough)) rough = i * hour;
            double[] times = { 13 * hour, rough, 22 * hour };
            string[] cases = { "day", "rough", "night" };
            float[] frames = new float[4096];
            int original = config.HullReflectionResolutionDivisor;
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
                int n = 0;
                float elapsed = 0;
                int late = 0;
                while (elapsed < 50 && n < frames.Length)
                {
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;
                    if (dt > 0.035f) late++;
                    frames[n++] = dt * 1000;
                }
                System.Array.Sort(frames, 0, n);
                Debug.Log($"[Phone] bench {cases[scene]} divisor={divisor} pass={pass} hour={clock.HourOfDay:F2} sea={sea.Sample().SeaState01:F3} n={n} elapsed={elapsed:F3} p50={frames[n/2]:F2} p95={frames[Mathf.CeilToInt(n*0.95f)-1]:F2} late35={late} mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} texture={Texture.currentTextureMemory}");
            }
            config.HullReflectionResolutionDivisor = original;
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
                    Vector2 ladder = _walker.position;
                    foreach (var fitting in Object.FindObjectsByType<WharfLadder>())
                        if (fitting.Id == "wharf.st_peters.ladder_1") ladder = fitting.WorldPosition;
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
                    var tavern = Object.FindAnyObjectByType<TavernDoor>().GetComponent<BuildingInterior>();
                    Debug.Log($"[Phone] door={tavern.DoorWorld} street={_walker.position}");
                    yield return Record("street");
                    for (int i = 0; i < 20 && !tavern.IsInside; i++)
                        yield return Move(Vector2.up, 5);
                    Entered = tavern.IsInside;
                    if (Entered) yield return Move(Vector2.up, 7);
                    foreach (var speaker in Object.FindObjectsByType<Interactable>())
                        if (Vector2.Distance(speaker.transform.position, _walker.position) < 10)
                            Debug.Log($"[Nearby] {speaker.Speaker} {speaker.transform.position} {speaker.Kind}");
                    yield return Record("tavern");
                    var talk = Object.FindAnyObjectByType<DialoguePresenter>();
                    for (int i = 0; i < 24 && Entered && !talk.IsShowing; i++)
                    {
                        if (InteractOffer.Current.Source == InteractOfferSource.Conversation || InteractChooser.IsOpen)
                        {
                            yield return Tap(_pad.ActionCentre);
                            continue;
                        }
                        Vector2 to = Vector2.zero;
                        float best = float.MaxValue;
                        foreach (var npc in Object.FindObjectsByType<Interactable>())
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
