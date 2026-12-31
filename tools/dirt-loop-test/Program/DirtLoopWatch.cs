using System;
using System.Collections;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Only with "-watch folder" on the command line: writes down what the program is doing, and what a fair
/// rider would do, so that somebody outside can press real keys. It never steers. With "-pad" as well, a made-up pad
/// goes through the choice and a little of a ride.</summary>
public sealed class DirtLoopWatch : MonoBehaviour
{
    private const float SaySeconds = 0.05f, PictureSeconds = 5f;
    private string _folder;
    private bool _pad;
    private DirtLoopTest _test;
    private DirtLoopTrial _trial;
    private int _pictures, _errors;
    private RouteDriver _rider;
    private DriveDemand _want;
    private LoopRunStage _stageWas;
    private float _sayAt, _pictureAt, _pace = 0.8f;
    private string _stage = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Look()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-watch");
        if (Application.isEditor || at < 0 || at + 1 >= args.Length) return;
        var me = new GameObject("Watch").AddComponent<DirtLoopWatch>();
        me._folder = args[at + 1]; int pace = Array.IndexOf(args, "-pace");
        if (pace >= 0) me._pace = float.Parse(args[pace + 1], CultureInfo.InvariantCulture);
        me._pad = Array.IndexOf(args, "-pad") >= 0;
        DontDestroyOnLoad(me.gameObject);
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(_folder);
        Application.logMessageReceived += (text, stack, kind) =>
        {
            if (kind != LogType.Error && kind != LogType.Exception && kind != LogType.Assert) return;
            _errors++;
            if (_errors < 40) Log(kind + ": " + text + " " + stack);
        };
        Log("own folder " + Application.persistentDataPath);
        Log("window " + Screen.width + " x " + Screen.height + ", " + SystemInfo.graphicsDeviceType);
        while (_test == null || !_test.Ready) { _test = FindAnyObjectByType<DirtLoopTest>(); yield return null; }
        Log("ready after " + Say(Time.realtimeSinceStartup) + " s");
        if (_pad) yield return Pad();
    }

    private Vector2 Place => _test.Machine != null ? (Vector2)_test.Machine.Controller.transform.position : Vector2.zero;
    private void Log(string words) => File.AppendAllText(Path.Combine(_folder, "log.txt"), words + "\n");
    private static string Say(double n) => n.ToString("0.00", CultureInfo.InvariantCulture);

    private void FixedUpdate()
    {
        DirtLoopTrial trial = _test != null ? _test.Trial : null;
        if (trial == null) { _trial = null; return; }
        Transform machine = _test.Machine.Controller.transform;
        if (trial != _trial || (trial.Stage == LoopRunStage.Countdown && _stageWas != LoopRunStage.Countdown))
        {
            _trial = trial;
            _rider = new RouteDriver(machine, new RouteFollowMath.RouteFollowTuning(3f, 7f, _pace, 0.5f, 16f, 18f));
            _rider.Follow(trial.Loop.RidingLine);
        }
        _stageWas = trial.Stage;
        _want = trial.Stage != LoopRunStage.Countdown ? _rider.Read() : DriveDemand.None;
    }

    private void Update()
    {
        if (_test == null || Time.unscaledTime < _sayAt) return;
        _sayAt = Time.unscaledTime + SaySeconds;
        LoopRunView v = default;
        bool riding = _test.Trial != null && _test.Trial.TryRead(out v);
        string stage = !_test.Ready ? "loading" : riding ? v.Stage.ToString() : "choice";
        float speed = _test.Machine != null ? _test.Machine.Controller.SpeedMetersPerSecond : 0f;
        float top = _test.Machine != null ? _test.Machine.Vehicle.MaxSpeedMetersPerSecond : 1f;
        string say = string.Join(" ", stage, _test.Row, _test.Chosen(0), speed < _want.Throttle * top ? 1 : 0, speed > _want.Throttle * top + 1f ? 1 : 0,
            Say(_want.Steer), v.Ready ? 1 : 0, v.NextGate, v.MissedGates, Say(v.TotalSeconds), Say(speed),
            Say(GameServices.Clock != null ? GameServices.Clock.HourOfDay : 0f), _errors, Time.frameCount,
            _test.SlideSetting, _test.Wet ? 1 : 0, Say(_test.Machine != null ? _test.Machine.Controller.SlideDegrees : 0f), Say(Place.x), Say(Place.y),
            Say(_test.Machine != null ? _test.Machine.Controller.HeightMetres : 0f), _test.Machine != null && _test.Machine.Controller.InAir ? 1 : 0,
            _test.Machine != null ? _test.Machine.Controller.EdgeTouches : 0, _test.Trial != null && _test.Trial.WallsUp ? 1 : 0);
        try { File.WriteAllText(Path.Combine(_folder, "state.txt"), say); } catch (IOException) { }
        string key = stage + v.NextGate + _test.Row + _test.Chosen(0) + v.Ready;
        if (key != _stage || Time.unscaledTime >= _pictureAt)
        {
            if (key != _stage) Log(Say(Time.realtimeSinceStartup) + " " + say);
            _stage = key; _pictureAt = Time.unscaledTime + PictureSeconds;
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"p{_pictures++:0000}_{stage}_{v.NextGate}.png"));
        }
    }

    // ---- the made-up pad -----------------------------------------------------------------------------

    private IEnumerator Pad()
    {
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Gamepad pad = InputSystem.AddDevice<Gamepad>();
        yield return Push(pad, new Vector2(0f, 1f)); yield return Push(pad, new Vector2(1f, 0f));     // the trike
        Log($"pad chose {_test.Chosen(0)}: wanted 1");
        yield return Press(pad, GamepadButton.South);
        yield return new WaitForSecondsRealtime(3f);
        Log("pad A goes riding: " + (_test.Trial != null));
        Transform machine = _test.Machine.Controller.transform;
        Vector3 from = machine.position;
        InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f, leftStick = new Vector2(1f, 0f) });
        yield return new WaitForSecondsRealtime(1.5f);
        Log("pad trigger and stick moved her " + Say(Vector3.Distance(from, machine.position)) + " m, turned to " + Say(machine.eulerAngles.z));
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return Press(pad, GamepadButton.East);
        Log("pad B goes back: " + _test.Choosing);
        yield return Press(pad, GamepadButton.East);
    }

    private static IEnumerator Push(Gamepad pad, Vector2 way)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = way });
        yield return new WaitForSecondsRealtime(0.2f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return new WaitForSecondsRealtime(0.2f);
    }

    private static IEnumerator Press(Gamepad pad, GamepadButton button)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        yield return new WaitForSecondsRealtime(0.2f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return new WaitForSecondsRealtime(0.2f);
    }
}
