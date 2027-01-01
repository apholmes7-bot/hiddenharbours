using System;
using System.Collections;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>The whole program: a plain choice, a ride, and back. Copied into the game's project only while the program
/// is built, so nothing in the game can reach it.</summary>
public sealed class DirtLoopTest : MonoBehaviour
{
    public const string Product = "Dirt Loop Test";
    private const int ScreenOrder = 900, Rows = 2, StartRow = 1;
    private const float TidySeconds = 1f, RowTop = 250f, RowStep = 72f, FirstX = 430f, OptionWidth = 230f, OptionHeight = 52f;
    private const int Days = 7, FirstHour = 9, LastHour = 15;
    private const float RunUpMetres = 8f, SeatedWithinSeconds = 10f;
    private static readonly string[] Titles = { "Machine" };
    private static readonly string[][] Options = { new[] { "quad", "trike", "dirt bike" } };
    private static readonly string[] Parked = { "UtilityQuadAtTheStore", "Trike200AtTheStore", "Enduro250AtTheStore" };

    private readonly int[] _chosen = { 0 };
    private readonly RectTransform[][] _boxes = new RectTransform[Rows][];
    private readonly Text[][] _words = new Text[Rows][];
    private int _row = StartRow;
    private DirtLoopChoices _all;
    private RectTransform _page;
    private Canvas _pageCanvas;
    private Vector2 _stickWas;
    private float _tidyAt;
    private bool _ready;
    private ControlSwitcher _hands;
    private PlayerWalkController _walker;
    private Vector3 _home;
    private Quaternion _homeTurn;

    private static readonly string[] SlideNames = { "off", "as proposed", "stronger" };
    private Canvas _labelCanvas;
    private Text _label;

    /// <summary>0 off, 1 as proposed, 2 stronger.</summary>
    public int SlideSetting { get; private set; } = 1;
    public bool Wet { get; private set; }
    public DirtLoopTrial Trial { get; private set; }
    public ParkedVehicle Machine { get; private set; }
    public bool Choosing => _ready && Trial == null;
    public bool Ready => _ready;
    public int Row => _row;
    public int Chosen(int row) => _chosen[row];

    // Before the game opens its save: this program keeps its own folder and starts it empty every time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OwnFolderOnly()
    {
        if (Application.isEditor) return;
        string folder = Application.persistentDataPath;
        if (Application.productName != Product || !folder.EndsWith(Product, StringComparison.Ordinal))
            throw new InvalidOperationException("This program must keep its own folder.");
        foreach (string file in Directory.Exists(folder) ? Directory.GetFiles(folder, "savegame*") : Array.Empty<string>()) File.Delete(file);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Open()
    {
        if (Application.isEditor) return;
        var program = new GameObject(Product).AddComponent<DirtLoopTest>();
        DontDestroyOnLoad(program.gameObject);
    }

    private IEnumerator Start()
    {
        _all = Resources.Load<DirtLoopChoices>(DirtLoopChoices.Name);
        BuildPage();
        BuildLabel();
        new GameObject("WheelPuffs").AddComponent<WheelPuffs>().transform.SetParent(transform, false);
        while (GameServices.Clock == null || GameServices.Environment == null || GameServices.Save == null) { Tidy(); yield return null; }
        for (int i = 0; i < 30; i++) { Tidy(); yield return null; }
        _ready = true;
        Paint();
    }

    // ---- the choice --------------------------------------------------------------------------------

    private void BuildPage()
    {
        _page = PaperUi.MakeScreen(transform, "Choice", ScreenOrder, pixelFace: true);
        _pageCanvas = _page.parent.GetComponent<Canvas>();
        Color ink = PaperUi.Scrim; ink.a = 1f;
        PaperUi.MakeScrim(_page, ink);
        Label("DIRT LOOP TEST 2", 48, 60f, 0f, PaperUi.ReferenceResolution.x, TextAnchor.MiddleCenter, PaperUi.Chalk);
        Label("Ride to the start, press E, and go once round the track. The walls go up when you start.", 24, 140f, 0f, PaperUi.ReferenceResolution.x, TextAnchor.MiddleCenter, PaperUi.Chalk);
        for (int row = 0; row < Rows; row++)
        {
            float y = RowTop + row * RowStep;
            int count = row == StartRow ? 1 : Options[row].Length;
            _boxes[row] = new RectTransform[count]; _words[row] = new Text[count];
            if (row < StartRow) Label(Titles[row], 32, y, 200f, 200f, TextAnchor.MiddleLeft, PaperUi.ChalkFaint);
            for (int i = 0; i < count; i++)
            {
                float width = OptionWidth;
                _boxes[row][i] = Box(FirstX + i * (width + 12f), y, width);
                _words[row][i] = PaperUi.MakeText(_boxes[row][i], row == StartRow ? "RIDE" : Options[row][i], 32,
                    TextAnchor.MiddleCenter, 0f, 0f, width, OptionHeight, PaperUi.Chalk);
            }
        }
        Label("Arrows and Enter, the mouse, or stick and A.   Esc or B: quit", 24, 570f, 0f, PaperUi.ReferenceResolution.x, TextAnchor.MiddleCenter, PaperUi.ChalkFaint);
        Label("W and S go and slow, A and D steer, Space brakes.   Backspace: again.   Esc: back", 24, 610f, 0f, PaperUi.ReferenceResolution.x, TextAnchor.MiddleCenter, PaperUi.ChalkFaint);
        Label("While riding   1 or Y: slide off, as proposed, stronger.   2 or RB: dry or wet ground", 24, 530f, 0f, PaperUi.ReferenceResolution.x, TextAnchor.MiddleCenter, PaperUi.Chalk);
        Paint();
    }

    // Plain words along the foot of the ride: what is being felt, and the key that changes it.
    private void BuildLabel()
    {
        RectTransform page = PaperUi.MakeScreen(transform, "Settings", ScreenOrder - 1, pixelFace: true);
        _labelCanvas = page.parent.GetComponent<Canvas>();
        var plate = new GameObject("Plate", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        plate.SetParent(page, false);
        plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 0f);
        plate.anchoredPosition = new Vector2(0f, 12f);
        plate.sizeDelta = new Vector2(620f, 36f);
        plate.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.1f, 0.6f);
        _label = PaperUi.MakeText(plate, "", 24, TextAnchor.MiddleCenter, 0f, 0f, 620f, 36f, PaperUi.Chalk);
        _labelCanvas.enabled = false;
    }

    /// <summary>The setting put on the machine being ridden, the ground and the sky.</summary>
    private void Apply()
    {
        _label.text = "1  slide: " + SlideNames[SlideSetting] + "      2  ground: " + (Wet ? "wet" : "dry");
        VehicleController on = Machine != null ? Machine.Controller : null;
        if (on == null) return;
        VehicleSlideDef slide = SlideSetting == 0 ? null : Array.Find(_all.Slides, one => one.Vehicle == on.Vehicle);
        if (on.Slide != slide) on.Slide = slide;
        VehicleJumpDef jump = Array.Find(_all.Jumps, one => one.Vehicle == on.Vehicle);
        if (on.Jump != jump) on.Jump = jump;
        on.SlideStrength = SlideSetting == 2 ? _all.Stronger : 1f;
        on.GroundWetForced = Wet ? 1f : 0f;
        LocalWeather.SetSquall(new LocalSquall(0f, Vector2.zero, 0f, 0f, Color.clear, Wet ? _all.WetRain : 0f, _all.WetStreaks));
    }

    private void Settings()
    {
        Keyboard keys = Keyboard.current; Gamepad pad = Gamepad.current;
        bool slide = (keys != null && keys.digit1Key.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
        bool ground = (keys != null && keys.digit2Key.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
        if (slide) SlideSetting = (SlideSetting + 1) % SlideNames.Length;
        if (ground) Wet = !Wet;
        if (slide || ground) Apply();
    }

    private void Label(string words, int size, float y, float x, float width, TextAnchor side, Color ink) =>
        PaperUi.MakeText(_page, words, size, side, x, -y, width, OptionHeight, ink);

    private RectTransform Box(float x, float y, float width)
    {
        var rt = new GameObject("Option", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(_page, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, OptionHeight);
        return rt;
    }

    private void Paint()
    {
        for (int row = 0; row < Rows; row++)
            for (int i = 0; i < _boxes[row].Length; i++)
            {
                bool chosen = row == StartRow || _chosen[row] == i;
                bool here = row == _row && chosen;
                _boxes[row][i].GetComponent<Image>().color = here ? PaperUi.Chalk : chosen ? PaperUi.RuleInk : Color.clear;
                _words[row][i].color = here ? new Color(0.05f, 0.07f, 0.1f) : chosen ? PaperUi.Chalk : PaperUi.ChalkFaint;
            }
        _words[StartRow][0].text = _ready ? "RIDE" : "loading";
    }

    private void Choose()
    {
        if (Machine != null) return;     // on the way there
        Keyboard keys = Keyboard.current; Gamepad pad = Gamepad.current; Mouse mouse = Mouse.current;
        Vector2 stick = pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
        Vector2 way = Vector2.zero;
        if (Pushed(stick.x, _stickWas.x)) way.x = Mathf.Sign(stick.x);
        else if (Pushed(stick.y, _stickWas.y)) way.y = Mathf.Sign(stick.y);
        _stickWas = stick;
        bool go = false;
        if (pad != null)
        {
            if (pad.dpad.right.wasPressedThisFrame) way.x = 1f;
            if (pad.dpad.left.wasPressedThisFrame) way.x = -1f;
            if (pad.dpad.up.wasPressedThisFrame) way.y = 1f;
            if (pad.dpad.down.wasPressedThisFrame) way.y = -1f;
            go |= pad.buttonSouth.wasPressedThisFrame;
        }
        if (keys != null)
        {
            if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) way.x = 1f;
            if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) way.x = -1f;
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) way.y = 1f;
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) way.y = -1f;
            go |= keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
        }
        bool changed = way != Vector2.zero;
        if (way.y != 0f) _row = Mathf.Clamp(_row - (int)way.y, 0, StartRow);
        else if (way.x != 0f && _row < StartRow)
            _chosen[_row] = Mathf.Clamp(_chosen[_row] + (int)way.x, 0, Options[_row].Length - 1);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < _boxes[row].Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(_boxes[row][i], mouse.position.ReadValue(), null)) continue;
                    _row = row; changed = true;
                    if (row == StartRow) go = true; else _chosen[row] = i;
                }
        if (changed) Paint();
        if (go) StartCoroutine(Ride());
    }

    private static bool Pushed(float now, float was) => Mathf.Abs(now) > 0.6f && Mathf.Abs(was) <= 0.6f;

    private static bool Back() => (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

    // ---- the ride ----------------------------------------------------------------------------------

    private IEnumerator Ride()
    {
        Machine = GameObject.Find(Parked[_chosen[0]]).GetComponentInChildren<ParkedVehicle>();
        Clear();
        Transform root = Machine.Controller.transform;
        _home = root.position; _homeTurn = root.rotation;
        Vector2 way = _all.Loop.StartForward, from = _all.Loop.StartPlace - way * RunUpMetres;
        Put(root, new Vector3(from.x, from.y, _home.z), Quaternion.LookRotation(Vector3.forward, way));
        yield return new WaitForFixedUpdate();

        _hands = FindAnyObjectByType<ControlSwitcher>();
        _hands.ConfigureDriveInput(new KeysAndPad());
        _walker = FindAnyObjectByType<PlayerWalkController>();
        float until = Time.time + SeatedWithinSeconds;
        while (!_hands.TryEnterDriving(Machine.Door) && Time.time < until) yield return null;
        if (_hands.Mode != ControlMode.Driving) throw new InvalidOperationException("The rider could not get on.");

        Trial = DirtLoopTrial.PutUp(_all.Loop, Machine.Door);
        LoopRunCard.Show(Trial, Camera.main).transform.SetParent(Trial.transform, false);
        _pageCanvas.enabled = false;
        _labelCanvas.enabled = true;
        Apply();
        Tidy();
    }

    /// <summary>Past the title, on the island itself: the opening is put away first or it would sail off with the region.</summary>
    private static void Clear()
    {
        foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
        ShellFlow.ContinueGame();
        ShellFlow.Reset();
        InteractionGate.Reset();
        GameServices.OpeningCinematicRunning = false;
        GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;
        GameServices.Clock.TimeScale = 1f;
        Time.timeScale = 1f;
        GameServices.Clock.SeekTo(ClearestHour());
    }

    /// <summary>The clearest, calmest hour of the first week in this world: the loop is for dry days.</summary>
    private static double ClearestHour()
    {
        double best = 0d;
        float most = float.NegativeInfinity;
        for (int day = 0; day < Days; day++)
            for (int hour = FirstHour; hour <= LastHour; hour++)
            {
                double at = (day + hour / 24.0) * GameServices.Config.SecondsPerDay;
                GameServices.Clock.SeekTo(at);
                EnvironmentSample sky = GameServices.Environment.Sample();
                float clear = sky.Visibility - sky.SeaState01;
                if (clear > most) { most = clear; best = at; }
            }
        return best;
    }

    private static void Put(Transform root, Vector3 place, Quaternion turn)
    {
        root.SetPositionAndRotation(place, turn);
        var body = root.GetComponent<Rigidbody2D>();
        body.position = place; body.rotation = turn.eulerAngles.z;
        body.linearVelocity = Vector2.zero; body.angularVelocity = 0f;
    }

    private void LeaveTheRide()
    {
        Destroy(Trial.gameObject);
        Trial = null;
        if (_hands.Mode == ControlMode.Driving) _hands.LeaveDriving();
        Put(Machine.Controller.transform, _home, _homeTurn);
        Machine.Controller.Slide = null;
        Machine.Controller.Jump = null;
        Machine.Controller.GroundWetForced = null;
        LocalWeather.SetSquall(default);
        Machine = null;
        _labelCanvas.enabled = false;
        _pageCanvas.enabled = true;
        Paint();
    }

    /// <summary>The game's own keys, and a pad for whoever has one: the program's own, not the game's.</summary>
    private sealed class KeysAndPad : IDriveInputSource
    {
        private readonly KeyboardDriveInputSource _keys = new KeyboardDriveInputSource();

        public DriveDemand Read()
        {
            DriveDemand keys = _keys.Read();
            Gamepad pad = Gamepad.current;
            if (pad == null) return keys;
            return new DriveDemand(Mathf.Clamp(keys.Throttle + pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue(), -1f, 1f),
                Mathf.Clamp(keys.Steer - pad.leftStick.ReadValue().x, -1f, 1f), keys.Brake || pad.buttonWest.isPressed, keys.Lift);
        }
    }

    private void Update()
    {
        if (Time.unscaledTime >= _tidyAt) Tidy();
        if (Back())
        {
            if (Trial != null) LeaveTheRide(); else if (Machine == null) Application.Quit();
            return;
        }
        if (Trial != null) Settings();
        // Coming off the title page gives the walker his legs back, even in the saddle: his boots would print the track.
        if (Trial != null && _hands.Mode == ControlMode.Driving && _walker != null && _walker.enabled) _walker.enabled = false;
        if (Choosing) Choose();
    }

    /// <summary>The game's own pages, dials and pause key are put away: the ride has its own card.</summary>
    private void Tidy()
    {
        _tidyAt = Time.unscaledTime + TidySeconds;
        foreach (MonoBehaviour one in FindObjectsByType<MonoBehaviour>())
            if (one.enabled && one.GetType().Namespace == "HiddenHarbours.UI" && !Ours(one)) one.enabled = false;
        foreach (Canvas canvas in FindObjectsByType<Canvas>())
            if (canvas.enabled && canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace && !Ours(canvas)) canvas.enabled = false;
        if (ShellPause.IsPaused) ShellPause.Resume();
    }

    private bool Ours(Component one) => one.transform.IsChildOf(transform) || (Trial != null && one.transform.IsChildOf(Trial.transform));
}
