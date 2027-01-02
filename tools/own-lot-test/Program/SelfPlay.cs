using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Tests.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

/// <summary>Only with -selfplay on the command line: three days through a made-up keyboard and pad.</summary>
public sealed class SelfPlay : MonoBehaviour
{
    private const string Switch = "-selfplay";
    private string _folder;
    private StreamWriter _said;
    private LotGrey _place;
    private Keyboard _keys;
    private Gamepad _pad;
    private int _errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Look()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, Switch);
        if (at < 0 || at + 1 >= args.Length) return;
        new GameObject("Self play").AddComponent<SelfPlay>()._folder = args[at + 1];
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
        _place = Object.FindAnyObjectByType<LotGrey>();
        Say("window title " + Application.productName + ", " + Screen.width + " x " + Screen.height + ", " + SystemInfo.graphicsDeviceType);
        Say("own folder " + Application.persistentDataPath);
        yield return new WaitForSecondsRealtime(1.5f);
        Check("the card is up at the start", _place.Pictures.CardShown);
        yield return Shot("1-card");
        yield return Tap(Key.E);
        Check("E puts it away and does nothing else", !_place.Pictures.CardShown && !_place.Hands.Busy);

        for (int heading = 0; heading < 2; heading++)
        {
            yield return Tap(heading == 0 ? Key.Digit1 : Key.Digit2);
            Check("heading " + heading, _place.Pictures.Frame.Heading == (heading == 0 ? 0 : _place.Slanted));
            string name = heading == 0 ? "straight" : "slanted";
            var hand = new LotRoutine(_place.Lot, _place.Walker, _place.Hands);
            int frames = Time.frameCount;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (_place.Pictures.IsDrawn)
            {
                yield return Rough(hand, name, watch, frames);
                continue;
            }
            yield return Round(hand, hand.FirstDay());
            yield return Shot("2-first-evening-" + name);
            yield return Round(hand, hand.Sleep());
            yield return new WaitForSeconds(3f);
            yield return Shot("3-second-morning-" + name);
            yield return Round(hand, hand.SecondDay());
            yield return Round(hand, hand.Sleep());
            yield return new WaitForSeconds(3f);
            yield return Shot("4-third-morning-" + name);
            yield return Round(hand, hand.ThirdDay());
            yield return Round(hand, hand.Sleep());
            Say(name + ": three days in " + Number(hand.Seconds) + " s, " + Number((float)watch.Elapsed.TotalMilliseconds / (Time.frameCount - frames)) + " ms a frame, " +
                _place.Lot.Cleared + " heaps, " + _place.Lot.Built + " set down, " + _place.Lot.CoinsTaken + " coins");
            Check("four things stand", _place.Lot.Built == 4);
            yield return new WaitForSeconds(5f);
            Check("the two mornings are shown side by side", _place.Pictures.AlbumShown);
            yield return Shot("5-album-" + name);
            yield return Tap(Key.E);
            Check("and put away", !_place.Pictures.AlbumShown);
        }
        Say("errors and warnings: " + _errors);
        Say("pressing Escape");
        yield return Tap(Key.Escape);
        yield return new WaitForSecondsRealtime(5f);
        Say("FAILED: still open five seconds after Escape");
    }

    private IEnumerator Rough(LotRoutine hand, string name, System.Diagnostics.Stopwatch watch, int frames)
    {
        yield return Shot("2-rough-" + name);
        yield return Round(hand, hand.RoughDay());
        yield return Shot("3-worked-" + name);
        yield return Round(hand, hand.Sleep());
        yield return new WaitForSeconds(4f);
        yield return Shot("4-second-morning-" + name);
        yield return Round(hand, hand.NextRoughDay());
        yield return Shot("5-second-day-" + name);
        Say(name + ": two days in " + Number(hand.Seconds) + " s, " + Number((float)watch.Elapsed.TotalMilliseconds / (Time.frameCount - frames)) + " ms a frame, " +
            _place.Lot.Built + " set down");
        Check("five things stand", _place.Lot.Built == 5);
        Check("the camper is painted", _place.Lot.First(LotKind.Camper).Tended == 2);
    }

    private IEnumerator Round(LotRoutine hand, IEnumerable<FactoryButtons> round)
    {
        using IEnumerator<FactoryButtons> steps = round.GetEnumerator();
        for (bool more = true; more;)
        {
            FactoryButtons b = default;
            try { b = hand.Next(steps, Time.deltaTime, out more); }
            catch (Exception broken) { Say("FAILED: " + broken); Application.Quit(1); yield break; }
            var stick = new Vector2(b.Across, -b.Down);
            GamepadState state = new GamepadState { leftStick = Stick(stick), leftTrigger = b.Run ? 1f : 0f }
                .WithButton(GamepadButton.South, b.Act).WithButton(GamepadButton.West, b.Next).WithButton(GamepadButton.North, b.Turn);
            _pad.MakeCurrent();
            InputSystem.QueueStateEvent(_pad, state);
            yield return null;
        }
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        yield return null;
        yield return null;
    }

    /// <summary>Undoes the pad's dead middle, so a small push arrives as the small push it was.</summary>
    private static Vector2 Stick(Vector2 want)
    {
        float low = InputSystem.settings.defaultDeadzoneMin, high = InputSystem.settings.defaultDeadzoneMax, length = want.magnitude;
        return length < 0.0001f ? Vector2.zero : want / length * (low + Mathf.Min(1f, length) * (high - low));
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
