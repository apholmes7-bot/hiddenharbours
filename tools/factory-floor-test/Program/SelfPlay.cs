using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Tests.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

/// <summary>Only with -selfplay on the command line: one round through a made-up keyboard and pad.</summary>
public sealed class SelfPlay : MonoBehaviour
{
    private const string Switch = "-selfplay";
    private string _folder;
    private StreamWriter _said;
    private FactoryGreyFloor _place;
    private Keyboard _keys;
    private Gamepad _pad;
    private int _errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Look()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, Switch);
        if (at < 0 || at + 1 >= args.Length) return;
        var me = new GameObject("Self play").AddComponent<SelfPlay>();
        me._folder = args[at + 1];
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(_folder);
        _said = new StreamWriter(Path.Combine(_folder, "result.txt")) { AutoFlush = true };
        Application.logMessageReceived += (text, stack, kind) =>
        {
            if (kind == LogType.Log) return;
            _errors++;
            Say(kind + ": " + text + " " + stack);
        };
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        _keys = InputSystem.AddDevice<Keyboard>();
        _pad = InputSystem.AddDevice<Gamepad>();
        _place = Object.FindAnyObjectByType<FactoryGreyFloor>();
        Say("window title " + Application.productName + ", " + Screen.width + " x " + Screen.height + ", " + SystemInfo.graphicsDeviceType);
        Say("own folder " + Application.persistentDataPath);
        yield return new WaitForSecondsRealtime(1.5f);
        Check("the card is up at the start", _place.Pictures.CardShown);
        yield return Shot("1-card");
        yield return Tap(Key.Enter);
        Check("Enter puts the card away", !_place.Pictures.CardShown);
        yield return Tap(Key.F1);
        Check("F1 brings it back", _place.Pictures.CardShown);
        yield return Tap(Key.E);
        Check("E puts it away and does nothing else", !_place.Pictures.CardShown && _place.Walker.Orders == 0);

        yield return new WaitForSecondsRealtime(1f);
        yield return Tap(Key.Tab);
        yield return Shot("6-ways");
        yield return Tap(Key.Tab);
        Check("four starts with a crew of three", _place.Floor.PersonCount == 4);
        yield return Tap(Key.Digit1);
        var hand = new FactoryRoutine(_place.Floor, _place.Walker);
        yield return Round(hand, hand.ByHand(1), "2-by-hand", 5.5f);
        Say("one tray by hand, line apart: " + Number(hand.Seconds) + " s");
        float before = hand.Seconds;
        yield return Round(hand, hand.PutTheLineRight(), null, 0f, () => _place.Walker.Holding != null && _place.Walker.SlideLeft > 0.3f, "3-pushing");
        Say("line put right: " + Number(hand.Seconds - before) + " s");
        int pieces = 0;
        for (FactoryPiece at = _place.Floor.On(new FloorCell(1, 1)); at != null; at = at.Next) pieces++;
        Check("eight pieces stand in one line", pieces == 8);

        foreach (int way in new[] { 0, 1, 2 })
        {
            yield return Tap(way == 2 ? Key.Digit3 : Key.Digit2);
            hand = new FactoryRoutine(_place.Floor, _place.Walker);
            const int Trays = 8;
            yield return Round(hand, way == 0 ? hand.ByHand(Trays) : way == 1 ? hand.WithTheBelt(Trays) : hand.WithASecondWorker(Trays),
                way == 2 ? "4-second-worker" : null, 26f);
            Check("eight trays packed", hand.Packed >= Trays);
            Say(new[] { "by hand", "with the belt", "with a second worker" }[way] + ": " + Number(hand.Seconds / Trays) + " s a tray");
        }

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        for (int full = 0; full < 2; full++)
        {
            FactoryFloor floor = FactoryBusyFloor.Build(_place.Whole, full == 1);
            _place.Begin(floor, new FloorCell(0, 0), new FloorCell(0, floor.Spec.Rows), 0.2f, 15f);
            yield return new WaitForSecondsRealtime(2f);
            const int Frames = 2000;
            var took = new List<float>(Frames);
            int swept = GC.CollectionCount(0);
            for (int i = 0; i < Frames; i++) { yield return null; took.Add(Time.unscaledDeltaTime * 1000f); }
            swept = GC.CollectionCount(0) - swept;
            took.Sort();
            float sum = 0f;
            foreach (float t in took) sum += t;
            Say(floor.PieceCount + " machines: " + Number(sum / Frames) + " ms a frame, 99 in 100 under " + Number(took[Frames * 99 / 100]) +
                " ms, garbage sweeps " + swept);
            if (full == 1) yield return Shot("5-eighty-machines");
        }
        Say("errors and warnings: " + _errors);
        Say("pressing Escape");
        yield return Tap(Key.Escape);
        yield return new WaitForSecondsRealtime(5f);
        Say("FAILED: still open five seconds after Escape");
    }

    private IEnumerator Round(FactoryRoutine hand, IEnumerable<FactoryButtons> round, string shot, float shotAt,
        Func<bool> when = null, string whenShot = null)
    {
        float began = hand.Seconds;
        using IEnumerator<FactoryButtons> steps = round.GetEnumerator();
        for (bool more = true; more;)
        {
            FactoryButtons b = hand.Next(steps, Time.deltaTime, out more);
            GamepadState state = new GamepadState { leftStick = new Vector2(Stick(b.Across), -Stick(b.Down)), leftTrigger = b.Run ? 1f : 0f }
                .WithButton(GamepadButton.South, b.Act);
            _pad.MakeCurrent();
            InputSystem.QueueStateEvent(_pad, state);
            if (shot != null && hand.Seconds - began >= shotAt) { yield return Shot(shot); shot = null; }
            else if (when != null && when()) { when = null; yield return Shot(whenShot); }
            else yield return null;
        }
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        yield return null;
        yield return null;
    }

    /// <summary>Undoes the pad's dead middle, so a small push arrives as the small push it was.</summary>
    private static float Stick(float want)
    {
        float low = InputSystem.settings.defaultDeadzoneMin, high = InputSystem.settings.defaultDeadzoneMax;
        return want == 0f ? 0f : Mathf.Sign(want) * (low + Mathf.Min(1f, Mathf.Abs(want)) * (high - low));
    }

    private IEnumerator Tap(Key key)
    {
        _keys.MakeCurrent();
        InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(_keys, new KeyboardState());
        yield return null;
        yield return null;
    }

    private IEnumerator Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
        yield return null;
    }

    private void Check(string what, bool good) => Say((good ? "ok: " : "FAILED: ") + what);
    private void Say(string what) => _said.WriteLine(what);
    private static string Number(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private void OnApplicationQuit()
    {
        Say("closed");
        _said.Dispose();
    }
}
