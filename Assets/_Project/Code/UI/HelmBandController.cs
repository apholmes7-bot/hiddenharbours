using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>What the band shows of the sounder: the pilot bands' depth digits (the brief :142).
    /// Gathered by <see cref="HelmOverlayHost"/> from the Core instrument seam, so the controller is
    /// testable without a service.</summary>
    public readonly struct HelmBandGlance
    {
        /// <summary>True when the transducer has a reading (<see cref="IHelmInstruments.TryReadDepth"/>).</summary>
        public readonly bool HasDepth;

        /// <summary>The reading, metres (the sounder's own throttled read, never the raster).</summary>
        public readonly float DepthMetres;

        /// <summary>The hull's sounder units (<see cref="SounderPrefs.Feet"/>).</summary>
        public readonly bool Feet;

        /// <summary>The shallow alarm is sounding AND its blink is in the lit half
        /// (<see cref="DepthSounder.ShallowAlarm"/>, <see cref="DepthSounder.BlinkPhase"/>).</summary>
        public readonly bool AlarmLit;

        /// <summary>True when the hull's tank has been read (<see cref="IHelmInstruments.TryReadFuel"/>).
        /// False draws the unread gauge (<see cref="HelmDashGeometry.FuelUnread01"/>).</summary>
        public readonly bool HasFuel;

        /// <summary>The tank's fill, 0 (empty) to 1 (full). Every band carries a fuel gauge, so this is
        /// read on the skiff bands too, where the depth fields stay unread.</summary>
        public readonly float Fuel01;

        public HelmBandGlance(bool hasDepth, float depthMetres, bool feet, bool alarmLit)
            : this(hasDepth, depthMetres, feet, alarmLit, false, 0f) { }

        /// <summary>True when the fitted wind instrument has a reading (<see cref="IHelmInstruments.TryReadWind"/>).
        /// Read only for a band that carries a wind piece.</summary>
        public readonly bool HasWind;

        /// <summary>The apparent wind, as the instrument reports it (angle signed ±180 off the bow,
        /// positive = starboard; speed in knots). Zeroed unless <see cref="HasWind"/>.</summary>
        public readonly float WindAngleDeg, WindKn;

        /// <summary>True when the hull's speed over the ground has been read. Read only for a band that
        /// carries a speed log.</summary>
        public readonly bool HasSpeed;

        /// <summary>Speed over the ground, m/s (<see cref="MotionInstrumentReading.SpeedOverGroundMps"/>).</summary>
        public readonly float SpeedOverGroundMps;

        public HelmBandGlance(bool hasDepth, float depthMetres, bool feet, bool alarmLit,
                              bool hasFuel, float fuel01)
            : this(hasDepth, depthMetres, feet, alarmLit, hasFuel, fuel01, false, 0f, 0f, false, 0f)
        {
        }

        private HelmBandGlance(bool hasDepth, float depthMetres, bool feet, bool alarmLit,
                               bool hasFuel, float fuel01, bool hasWind, float windAngleDeg, float windKn,
                               bool hasSpeed, float speedOverGroundMps)
        {
            HasDepth = hasDepth; DepthMetres = depthMetres; Feet = feet; AlarmLit = alarmLit;
            HasFuel = hasFuel; Fuel01 = fuel01;
            HasWind = hasWind; WindAngleDeg = windAngleDeg; WindKn = windKn;
            HasSpeed = hasSpeed; SpeedOverGroundMps = speedOverGroundMps;
        }

        /// <summary>This glance with the tank read (or not) laid over it.</summary>
        public HelmBandGlance WithFuel(bool hasFuel, float fuel01)
            => new HelmBandGlance(HasDepth, DepthMetres, Feet, AlarmLit, hasFuel, fuel01,
                                  HasWind, WindAngleDeg, WindKn, HasSpeed, SpeedOverGroundMps);

        /// <summary>This glance with the wind instrument's reading (or none) laid over it: the apparent
        /// wind, which every grade reports.</summary>
        public HelmBandGlance WithWind(bool hasWind, in HelmWindReading reading)
            => new HelmBandGlance(HasDepth, DepthMetres, Feet, AlarmLit, HasFuel, Fuel01,
                                  hasWind, hasWind ? reading.ApparentAngleDeg : 0f, hasWind ? reading.ApparentKn : 0f,
                                  HasSpeed, SpeedOverGroundMps);

        /// <summary>This glance with the speed over the ground (or none) laid over it.</summary>
        public HelmBandGlance WithSpeed(bool hasSpeed, float speedOverGroundMps)
            => new HelmBandGlance(HasDepth, DepthMetres, Feet, AlarmLit, HasFuel, Fuel01,
                                  HasWind, WindAngleDeg, WindKn, hasSpeed, hasSpeed ? speedOverGroundMps : 0f);

        /// <summary>This glance with a motion instrument's reading laid over it: a speed only when the
        /// instrument is <see cref="InstrumentStatus.Ready"/>.</summary>
        public HelmBandGlance WithSpeed(in MotionInstrumentReading motion)
            => WithSpeed(motion.Status == InstrumentStatus.Ready, motion.SpeedOverGroundMps);

        /// <summary>No reading: the plates carry their names only.</summary>
        public static HelmBandGlance None => default;
    }

    /// <summary>
    /// The helm BAND's painter and controls (H2, the owner's 2026-09-24 ruling), owned by
    /// <see cref="HelmOverlayHost"/>: a plain class, so the repaint keys, the wheel session and the
    /// hit routing are testable without a canvas. It replaces the composed dash card (S2a/S4): the
    /// same chrome, wheel, lever and compass renders, laid out as a full-width band of pieces
    /// (<see cref="HelmBandGeometry"/>, <see cref="HelmBandLayout"/>) instead of one card.
    ///
    /// <para><b>Repaint discipline (rule 7):</b> every piece has its own surface, texture and change
    /// key, and is uploaded only when its key changes: the tach on the lever's 1/48 drive step, the
    /// wheel on its half degree, the compass on the whole degree (and only when one is fitted), the
    /// drive on its step, finish and gear, a plate on its name, digits and blink. The dash chrome is
    /// re-rastered only when one of its three cut pieces needs it, and each cut is a row copy. Nothing
    /// is allocated in the steady state; a depth string is formatted only when the reading or the
    /// units change.</para>
    ///
    /// <para><b>No focus.</b> The band's controls are always live: the wheel's top half steers, the
    /// lever drags in its window, the anchor switch flicks, and a fitted housing raises its card
    /// (<see cref="HelmInstrumentExpansion"/>). The pointer is read by the host and handed in, so this
    /// file reads no device (ADR 0043's burn-down cannot grow).</para>
    ///
    /// <para><b>One steer owner:</b> the wheel MIRRORS <see cref="IHelmControl.Steer"/> whenever no
    /// steer session is live; a rim grab opens the session (<see cref="IHelmControl.DragSteer"/>) and
    /// the {deg, vel} spin state here is only the input device's transient state. A key press breaking
    /// the session (<see cref="IHelmControl.SteerDragActive"/> going false) drops the grab the same
    /// frame: keys win, as on the dash.</para>
    ///
    /// <para><b>The anchor switch</b> (ADR 0039) is drawn from <see cref="IHelmControl.AnchorState"/>
    /// in the switches piece, and a press on it is <see cref="IHelmControl.ToggleAnchor"/>, the same
    /// toggle the anchor key presses, gated on the hull carrying a hook.</para>
    /// </summary>
    public sealed class HelmBandController
    {
        public const string SounderLabel = "SOUNDER", FinderLabel = "FINDER";
        public const string RadarLabel = "RADAR", PlotterLabel = "PLOTTER";
        public const string MetresUnit = "M", FeetUnit = "FT";
        public const string GearForward = "F", GearNeutral = "N", GearReverse = "R";

        private const int Max = HelmBandGeometry.MaxPieces;

        // ---- surfaces and textures (allocated on a rig change only) --------------------------------
        // The dash canvas the cuts come from, and the rig-drawn wheel and lever: each made when first drawn on, for a
        // strip of imported art never asks for the canvas: 1.3 MB for nothing in the frame he takes the wheel.
        private DrawSurface _chrome, _wheelCell, _leverCell;
        private readonly DrawSurface[] _surfaces = new DrawSurface[Max];
        private readonly Texture2D[] _textures = new Texture2D[Max];
        // One picture for the whole strip, its pieces side by side (null = a picture for each piece).
        private readonly bool _joined;
        private DrawSurface _sheet;
        private Texture2D _sheetTexture;
        private readonly int[] _sheetX = new int[Max];

        /// <param name="joined">Send the whole strip as one picture. For a strip that must be there whole in its first
        /// frame: eight pictures sent in one frame are what takes the time, and one does not.</param>
        public HelmBandController(bool joined = false) => _joined = joined;

        // ---- layout --------------------------------------------------------------------------------
        private ConsoleRigKind _rig = ConsoleRigKind.None;
        private HelmBandLayoutDef _layoutAsked;            // what the fit named (null = the rig's shipped)
        private HelmBand _band = HelmBand.Empty;            // what that resolved to
        private HelmBandDialSpec _dials = HelmBandDialSpec.Default;   // the band's dial frames (data)
        private bool _readsWind, _readsSpeed;               // does the band carry a wind / speed piece?
        private int _count;
        private int _k = 1;
        private int _screenW = -1, _screenH = -1;
        private readonly Rect[] _rects = new Rect[Max];

        // ---- shown keys ----------------------------------------------------------------------------
        private ConsoleRigKind _shownRig = ConsoleRigKind.None;
        private bool _shownRunning;
        private int _shownTachKey = int.MinValue;          // the step of the throttle the tach shows
        private int _shownFuelKey = int.MinValue;          // the tank step the fuel needle shows
        private int _shownBrowKey = int.MinValue;          // the fit the chrome was rastered for
        private bool _shownNight;                          // the chrome's panel lights
        private bool _shownAnchorFitted;
        private bool _shownAnchorDown;
        private int _shownWheelKey = int.MinValue;
        private HelmWheelRim _shownRim = (HelmWheelRim)(-1);
        private int _shownLeverKey = int.MinValue;
        private HelmLeverFinish _shownFinish = (HelmLeverFinish)(-1);
        private int _shownGear = int.MinValue;
        private bool _shownDriveNight;
        private int _shownHeadingKey = int.MinValue;
        private CompassMount _shownCompass = (CompassMount)(-1);
        private bool _shownCompassNight;
        private int _shownWindDialFrame = int.MinValue;    // the dial frames shown (HelmBandDials.Unread = none)
        private int _shownWindSpeedFrame = int.MinValue;
        private int _shownSpeedLogFrame = int.MinValue;
        private readonly string[] _shownLabel = new string[Max];
        private readonly string[] _shownDigits = new string[Max];
        private readonly bool[] _shownLit = new bool[Max];
        private readonly bool[] _shownPlateNight = new bool[Max];

        // ---- imported piece art (resolved on a layout change; null = the rig-drawn piece) ----------
        // The art record's part names the painter drives (helm-instruments pieces/<piece>.json).
        public const string NeedlePart = "needle", LampPart = "lamp", CardPart = "card", LitPart = "lit";
        public const string SpokesPart = "spokes", KingPart = "king", RockerPart = "rocker";
        // The switch art's names (its record's index): a socket's off frame is "<name>:off", its on frame
        // the next one, and an unwired or unfitted socket draws the blank cap.
        public const string AnchorSwitch = "anchor", CapFrame = "cap", OffSuffix = ":off";
        /// <summary>A lever's arms are the parts named so (lever_chrome, lever_a, lever_port).</summary>
        public const string LeverPrefix = "lever_";
        public static bool IsLever(string part) => part != null && part.StartsWith(LeverPrefix, System.StringComparison.Ordinal);
        // Two engines' needles, and the gear lamps drawn on a lever's own box.
        public const string PortNeedlePart = "needle_port", StbdNeedlePart = "needle_stbd";
        public const string GearPart = "gear", GearLampPart = "gear_lamp";
        private const int LeverAt = Max;                    // the drive's own lever stands past the pieces' art
        private readonly HelmPieceDef[] _art = new HelmPieceDef[Max + 1];
        // The drive's own lever.
        private int[] _leverParts = System.Array.Empty<int>();
        private float[] _leverY = System.Array.Empty<float>();   // the grip's height at each step, falling as the drive rises
        private int _leverGear = -1;                        // the gear lamps' part on the lever, or -1
        private float _leverGrab;                           // how far below its order's height the grip was taken, px
        private int _leverX;                                // where the lever starts in the drive piece, px
        // The switch bank drawn from art (resolved on a layout change): each socket's off frame (or the
        // cap's), which socket is the anchor's (−1 for none), the cap frame, and the anchor's hit box in
        // switches-piece px.
        private int[] _bankFrames = System.Array.Empty<int>();
        private int _bankAnchor = -1;
        private int _bankCap = -1;
        private RectInt _bankAnchorHit;
        private readonly int[] _partA = new int[Max];       // the piece's main part (needle, card, spokes, lamps)
        private readonly int[] _partB = new int[Max];       // its second part (fuel lamp, king spoke), or −1
        private readonly int[] _shownArtKey = new int[Max]; // the frame key each art piece shows
        private bool _cropTach, _cropSwitches, _cropFuel;   // which chrome cuts the band still draws

        // The pilot bands' depth string, formatted only when the reading or the units change.
        private bool _fmtHas;
        private float _fmtMetres = float.NaN;
        private bool _fmtFeet;
        private string _fmtDigits;

        // ---- wheel and lever device state (transient input state, never saved: rule 5) -------------
        private WheelRigGeometry.SpinState _spin;
        private bool _steerSession;
        private bool _wheelGrabbed;
        private double _lastPointerAngle;
        private bool _leverDragging;

        // ---- seams ---------------------------------------------------------------------------------

        /// <summary>The rig this band is laid out for.</summary>
        public ConsoleRigKind Rig => _rig;

        /// <summary>The resolved band this controller lays out and paints (<see cref="HelmBand.Empty"/>
        /// with no rig). A new instance whenever the rig or the layout changes.</summary>
        public HelmBand Band => _band;

        /// <summary>Does this band carry a wind piece (dial or speed)? The host reads the wind only then.</summary>
        public bool ReadsWind => _readsWind;

        /// <summary>Does this band carry a speed log? The host reads the speed only then.</summary>
        public bool ReadsSpeed => _readsSpeed;

        /// <summary>The wind dial's frame shown (<see cref="HelmBandDials.Unread"/> for no reading;
        /// <c>int.MinValue</c> before the first paint or on a band without the piece).</summary>
        public int WindDialFrameShown => _shownWindDialFrame;

        /// <summary>The wind-speed dial's frame shown (as <see cref="WindDialFrameShown"/>).</summary>
        public int WindSpeedFrameShown => _shownWindSpeedFrame;

        /// <summary>The speed log's frame shown (as <see cref="WindDialFrameShown"/>).</summary>
        public int SpeedLogFrameShown => _shownSpeedLogFrame;

        /// <summary>How many pieces the band has (0 with no rig).</summary>
        public int PieceCount => _count;

        /// <summary>The band's whole-number scale.</summary>
        public int K => _k;

        /// <summary>The <paramref name="i"/>th piece.</summary>
        public HelmBandPiece Piece(int i) => _band[i];

        /// <summary>The <paramref name="i"/>th piece's screen rect (after <see cref="Layout"/>).</summary>
        public Rect PieceRect(int i) => _rects[i];

        /// <summary>Has the <paramref name="i"/>th piece a place on this screen?</summary>
        public bool Shows(int i) => _rects[i].width > 0f;

        /// <summary>The <paramref name="i"/>th piece's texture (null for the caps, and until painted).</summary>
        public Texture2D TextureOf(int i) => !_joined ? _textures[i] : _surfaces[i] != null ? _sheetTexture : null;

        /// <summary>The part of <see cref="TextureOf"/> the <paramref name="i"/>th piece shows: all of it, unless the
        /// strip is one picture.</summary>
        public Rect UvOf(int i) => _joined && _sheet != null && _surfaces[i] != null
            ? new Rect((float)_sheetX[i] / _sheet.Width, 0f, (float)_surfaces[i].Width / _sheet.Width, 1f)
            : new Rect(0f, 0f, 1f, 1f);

        /// <summary>The <paramref name="i"/>th piece's surface (test seam; null for the caps).</summary>
        public DrawSurface SurfaceOf(int i) => _surfaces[i];

        /// <summary>Is the <paramref name="i"/>th piece drawn from imported art (its layout names art the
        /// band can read)? For the drive this is its gear column; the lever stays rig-drawn.</summary>
        public bool ArtShown(int i) => i >= 0 && i < Max && _art[i] != null;

        /// <summary>What the drawn screens show; a strip with none never reads them.</summary>
        public HelmDashScreens Screens { get; } = new HelmDashScreens();

        /// <summary>The drive's own lever (null = the lever the rig draws).</summary>
        public HelmPieceDef LeverShown => _art[LeverAt];

        /// <summary>The drawn step of the drive's own lever (test seam).</summary>
        public int LeverStepShown => LeverShown != null ? _shownLeverKey : -1;

        /// <summary>Texture uploads since construction (test seam: rule 7's "only on a change").</summary>
        public int UploadCount { get; private set; }

        /// <summary>The most pictures sent to the graphics card in one frame (0 = all that changed, at once). Sending
        /// is nearly all that a strip costs, and on a busy machine eight at once take a frame. A strip that is up
        /// takes turns: what had to wait goes first in the next frame.</summary>
        public int MostSentAFrame { get; set; }

        /// <summary>Has every piece of this strip been sent once? Until then the host does not show it.</summary>
        public bool Whole => !_comingUp;

        private bool _comingUp;
        private int _nextSend;
        private readonly bool[] _toSend = new bool[Max], _sent = new bool[Max];

        /// <summary>Is this layout painted and sent whole, so that only what changes is left to do?</summary>
        public bool Shown(HelmBandLayoutDef layout)
            => layout != null && ReferenceEquals(_layoutAsked, layout) && _shownRig == _rig && !_comingUp;

        /// <summary>The wheel angle currently rendered (test seam).</summary>
        public double WheelDeg => _spin.Deg;

        /// <summary>True while this band holds the steer session (test seam).</summary>
        public bool SteerSession => _steerSession;

        /// <summary>Is the anchor switch DRAWN thrown (what the band shows, not what the tackle does)?</summary>
        public bool AnchorShown => _shownAnchorDown;

        /// <summary>Is an anchor switch drawn at all (false on a hull that carries no hook)?</summary>
        public bool AnchorSwitchShown => _shownAnchorFitted;

        /// <summary>Are the panel lights on in what is DRAWN (the host tints the panel and caps by it)?</summary>
        public bool NightShown => _shownNight;

        /// <summary>The gear letter drawn (F, N or R; null before the first paint).</summary>
        public string GearShown => _shownGear == int.MinValue ? null
            : (_shownGear > 0 ? GearForward : (_shownGear < 0 ? GearReverse : GearNeutral));

        /// <summary>What the <paramref name="i"/>th piece's plate says (null when blank or not a plate).</summary>
        public string PlateLabelShown(int i) => _shownLabel[i];

        /// <summary>The depth digits the <paramref name="i"/>th plate shows (null for none).</summary>
        public string PlateDigitsShown(int i) => _shownDigits[i];

        /// <summary>Is the <paramref name="i"/>th plate's depth drawn in the alarm's red?</summary>
        public bool PlateAlarmShown(int i) => _shownLit[i];

        /// <summary>True while a wheel or lever drag is live (the host keeps routing to <see cref="Track"/>).</summary>
        public bool Interacting => _wheelGrabbed || _leverDragging;

        // ---- layout --------------------------------------------------------------------------------

        /// <summary>Lay the band out for a rig on a screen. Cheap when nothing changed (two int
        /// compares); a rig change rebuilds the surfaces, the only allocation on the path.</summary>
        public void Layout(ConsoleRigKind rig, int screenW, int screenH) => Layout(rig, null, screenW, screenH);

        /// <summary>Lay the band out for a rig and the layout its helm names (null = the rig's shipped
        /// layout, <see cref="HelmBandGeometry.Build"/>). A rig or layout change rebuilds the band and
        /// its surfaces, the only allocation on the path.</summary>
        public void Layout(ConsoleRigKind rig, HelmBandLayoutDef layout, int screenW, int screenH)
        {
            if (rig != _rig || !ReferenceEquals(layout, _layoutAsked)) SetRig(rig, layout);
            if (screenW == _screenW && screenH == _screenH) return;
            _screenW = screenW;
            _screenH = screenH;
            _k = HelmBandLayout.K(screenH);
            // Her own strip closes up on a screen too narrow for the whole of it.
            if (_band.Layout != null && _band.Layout.ClearEmptyMounts) { HelmBandLayout.Pack(_band, screenW, screenH, _rects); return; }
            for (int i = 0; i < _count; i++) _rects[i] = HelmBandLayout.PieceRect(_band, i, screenW, screenH);
        }

        /// <summary>Is this screen point on the band (its full width, 144·k up from the bottom)?</summary>
        public bool Contains(Vector2 screen)
            => _count > 0 && _screenW > 0 && screen.x >= 0f && screen.x < _screenW
               && screen.y >= 0f && screen.y < HelmBandGeometry.H * _k;

        private void SetRig(ConsoleRigKind rig, HelmBandLayoutDef layout)
        {
            _rig = rig;
            _layoutAsked = layout;
            _band = HelmBandGeometry.Build(rig, layout);
            _count = _band.Count;
            _dials = _band.Layout != null ? _band.Layout.Dials : HelmBandDialSpec.Default;
            _readsWind = _band.IndexOf(HelmBandPieceKind.WindDial) >= 0 || _band.IndexOf(HelmBandPieceKind.WindSpeed) >= 0;
            _readsSpeed = _band.IndexOf(HelmBandPieceKind.SpeedLog) >= 0;
            _screenW = _screenH = -1;      // the rects follow on the next Layout
            Invalidate();
            ResolveArt();
            if (_count == 0) return;
            for (int i = 0; i < _count; i++)
            {
                HelmBandPiece p = _band[i];
                // A cap with no art is the host's tinted quad; with art it is drawn like any piece.
                if (p.Kind == HelmBandPieceKind.Cap && _art[i] == null) { _surfaces[i] = null; continue; }
                DrawSurface s = _surfaces[i];
                if (s == null || s.Width != p.W || s.Height != HelmBandGeometry.H)
                    _surfaces[i] = new DrawSurface(p.W, HelmBandGeometry.H);
            }
            for (int i = _count; i < Max; i++) _surfaces[i] = null;
            if (_joined) JoinPieces();
        }

        private static void Room(ref DrawSurface s, int w, int h)
        {
            if (s == null || s.Width != w || s.Height != h) s = new DrawSurface(w, h);
        }

        /// <summary>Has this strip made the rig's dash canvas / its drawn wheel (test seam)?</summary>
        public bool HasDashCanvas => _chrome != null;
        /// <inheritdoc cref="HasDashCanvas"/>
        public bool HasDrawnWheel => _wheelCell != null;

        // Each piece's place in the one picture, side by side.
        private void JoinPieces()
        {
            int w = 0;
            for (int i = 0; i < _count; i++)
            {
                _sheetX[i] = w;
                if (_surfaces[i] != null) w += _surfaces[i].Width;
            }
            if (_sheet == null || _sheet.Width != w) _sheet = new DrawSurface(w, HelmBandGeometry.H);
        }

        // Which pieces draw from imported art: the layout names it, the painter drives that kind, the art
        // has the parts the kind reads, and its sheets can be read. Anything else keeps the rig's piece.
        private void ResolveArt()
        {
            _cropTach = _cropSwitches = _cropFuel = false;
            _bankFrames = System.Array.Empty<int>();
            _bankAnchor = _bankCap = -1;
            for (int i = 0; i < Max; i++)
            {
                _art[i] = null;
                _partA[i] = _partB[i] = -1;
            }
            _art[LeverAt] = null;
            Screens.Reset();
            for (int i = 0; i < _count; i++)
            {
                HelmBandPiece p = _band[i];
                HelmPieceDef art = p.Art;
                if (p.Lever != null) ResolveLever(p.Lever, p.W - (art != null ? HelmBandGeometry.GearW : 0), p.W, art != null);
                int room = p.Kind == HelmBandPieceKind.Drive ? HelmBandGeometry.GearW : p.W;
                if (art != null && PartsFor(p.Kind, art, out int a, out int b)
                    && (p.Kind != HelmBandPieceKind.Switches || ResolveBank(art, a, p.W))
                    && HelmPieceBlit.TryPrepare(art, room))
                {
                    _art[i] = art;
                    _partA[i] = a;
                    _partB[i] = b;
                }
                if (_art[i] != null) continue;
                if (p.Kind == HelmBandPieceKind.Tach) _cropTach = true;
                else if (p.Kind == HelmBandPieceKind.Switches) _cropSwitches = true;
                else if (p.Kind == HelmBandPieceKind.Fuel) _cropFuel = true;
            }
        }

        // A hull's own lever: its arms, the gear lamps on its box, and the heights a drag reads. The grips hang
        // still near full ahead, so each step is held at least a pixel above the last: every order can be reached.
        private void ResolveLever(HelmPieceDef lever, int room, int slotW, bool column)
        {
            int arms = 0;
            for (int i = 0; lever.Parts != null && i < lever.Parts.Length; i++) if (IsLever(lever.Parts[i].Name)) arms++;
            if (arms == 0 || !HelmPieceBlit.TryPrepare(lever, room)) return;
            _leverParts = new int[arms];
            arms = 0;
            for (int i = 0; i < lever.Parts.Length; i++) if (IsLever(lever.Parts[i].Name)) _leverParts[arms++] = i;
            HelmPiecePart arm = lever.Parts[_leverParts[0]];
            if (arm.PivotEach == null || arm.PivotEach.Length != arm.Frames) return;
            _leverY = new float[arm.Frames];
            for (int f = 0; f < arm.Frames; f++)
            {
                float y = arm.AtFor(f).y + arm.PivotEach[f].y;
                _leverY[f] = f == 0 ? y : Mathf.Min(y, _leverY[f - 1] - 1f);
            }
            _leverGear = lever.PartIndex(GearPart);
            if (_leverGear < 0) _leverGear = lever.PartIndex(GearLampPart);
            _leverX = (slotW - lever.Size.x - (column ? HelmBandGeometry.GearW : 0)) / 2;
            _art[LeverAt] = lever;
        }

        /// <summary>The step of <paramref name="frames"/> a lever shows at a drive of -1..1 (the art's own drive).</summary>
        public static int LeverStep(float drive, int frames) => HelmPieceBlit.NeedleFrame((drive + 1f) / 2f, frames);

        /// <summary>The order the drive's own lever stands for with its grip at this height of the piece, px.</summary>
        public float LeverOrderAt(float y)
        {
            int last = _leverY.Length - 1;
            if (last < 1) return 0f;
            if (y >= _leverY[0]) return -1f;
            for (int f = 1; f <= last; f++)
                if (y >= _leverY[f]) return (f - (y - _leverY[f]) / (_leverY[f - 1] - _leverY[f])) * 2f / last - 1f;
            return 1f;
        }

        // Where the grip of an order stands on that same scale.
        private float LeverHeightOf(float drive)
        {
            float at = Mathf.Clamp01((drive + 1f) / 2f) * (_leverY.Length - 1);
            int f = Mathf.Min((int)at, _leverY.Length - 2);
            return Mathf.Lerp(_leverY[f], _leverY[f + 1], at - f);
        }

        // Is the press on one of the lever's grips, as drawn now?
        private bool IsOnOwnGrip(Vector2 dl, float drive, float reach)
        {
            HelmPieceDef lever = LeverShown;
            for (int i = 0; i < _leverParts.Length; i++)
            {
                HelmPiecePart arm = lever.Parts[_leverParts[i]];
                if (arm.PivotEach == null || arm.PivotEach.Length != arm.Frames) continue;
                int f = LeverStep(drive, arm.Frames);
                Vector2 grip = arm.AtFor(f) + arm.PivotEach[f];
                grip.x += _leverX;
                if ((dl - grip).sqrMagnitude <= reach * reach) return true;
            }
            return false;
        }

        // The order under the pointer, on whichever lever this strip draws.
        private float OrderAt(Vector2 dl) => LeverShown != null
            ? LeverOrderAt(dl.y - _leverGrab) : HelmOverlayLayout.LeverSigAt(HelmBandGeometry.DriveToLeverCell(dl));

        private bool IsOnLever(Vector2 dl) => LeverShown != null
            ? dl.x >= _leverX && dl.x < _leverX + LeverShown.Size.x && dl.y >= 0f && dl.y <= HelmBandGeometry.H
            : HelmBandGeometry.IsInDriveWindow(dl);

        /// <summary>Read the drawn screens this strip shows, on their slow step.</summary>
        public void ReadScreens(IHelmInstruments seat, in HelmFit fit, float headingDeg, float time, in HelmOverlaySettings cfg)
        {
            bool any = false;
            Vector2Int glass = default;
            for (int i = 0; i < _count; i++)
            {
                if (_art[i] == null || !_band[i].IsPlate) continue;
                any = true;
                if (_band[i].Kind == HelmBandPieceKind.GpsPlate) glass = _art[i].Screen.size;
            }
            if (any) Screens.Read(seat, in fit, headingDeg, time, glass, in cfg);
        }

        // The switch bank the layout names, in the art's socket order: every name must be one the art
        // draws (its off frame, or the cap), else the switches keep their dash crop. The anchor's hit box
        // is its rocker's frame at its socket, padded about its centre to the band's 24-px floor.
        private bool ResolveBank(HelmPieceDef art, int rocker, int slotW)
        {
            _bankFrames = System.Array.Empty<int>();
            _bankAnchor = _bankCap = -1;
            string[] bank = _band.Layout != null ? _band.Layout.SwitchBank : null;
            HelmPiecePart part = art.Parts[rocker];
            Vector2Int[] sockets = part.Sockets;
            if (bank == null || bank.Length == 0 || sockets == null || bank.Length > sockets.Length) return false;
            int cap = part.FrameNamed(CapFrame);
            if (cap < 0) return false;
            var frames = new int[bank.Length];
            int anchor = -1;
            for (int s = 0; s < bank.Length; s++)
            {
                string name = bank[s];
                if (string.Equals(name, CapFrame, System.StringComparison.Ordinal)) { frames[s] = cap; continue; }
                int off = part.FrameNamed(name + OffSuffix);
                if (off < 0 || off + 1 >= part.Frames) return false;
                frames[s] = off;
                if (string.Equals(name, AnchorSwitch, System.StringComparison.Ordinal)) anchor = s;
            }
            _bankFrames = frames;
            _bankCap = cap;
            _bankAnchor = anchor;
            if (anchor >= 0)
            {
                int x = (slotW - art.Size.x) / 2 + sockets[anchor].x, y = sockets[anchor].y;
                int w = part.Cell.x, h = part.Cell.y;
                int floor = HelmBandGeometry.HitFloorPx;
                if (w < floor) { x -= (floor - w + 1) / 2; w = floor; }
                if (h < floor) { y -= (floor - h + 1) / 2; h = floor; }
                _bankAnchorHit = new RectInt(x, y, w, h);
            }
            return true;
        }

        /// <summary>The anchor switch's hit box in switches-piece px, as this band draws it: the art's
        /// socket when the bank is drawn from art, else the dash crop's box
        /// (<see cref="HelmBandGeometry.TryAnchorHitBox"/>). False when there is no anchor switch.</summary>
        public bool TryAnchorHitBox(out RectInt box)
        {
            if (TryArtAnchorHitBox(out box)) return true;
            int si = _band.IndexOf(HelmBandPieceKind.Switches);
            if (si >= 0 && _art[si] != null) { box = default; return false; }   // an art bank with no anchor socket
            return HelmBandGeometry.TryAnchorHitBox(_rig, out box);
        }

        private bool TryArtAnchorHitBox(out RectInt box)
        {
            box = _bankAnchorHit;
            int si = _band.IndexOf(HelmBandPieceKind.Switches);
            return si >= 0 && _art[si] != null && _bankAnchor >= 0;
        }

        // The parts each kind reads from its art (false = this kind is not drawn from art yet).
        private static bool PartsFor(HelmBandPieceKind kind, HelmPieceDef art, out int a, out int b)
        {
            a = b = -1;
            switch (kind)
            {
                case HelmBandPieceKind.Cap:
                    return true;                              // a housing only: nothing moves
                case HelmBandPieceKind.Switches:
                    a = art.PartIndex(RockerPart);
                    return a >= 0;
                case HelmBandPieceKind.WindDial:
                case HelmBandPieceKind.WindSpeed:
                case HelmBandPieceKind.SpeedLog:
                    a = art.PartIndex(NeedlePart);
                    return a >= 0;
                case HelmBandPieceKind.Tach:
                    a = art.PartIndex(NeedlePart);
                    if (a >= 0) return true;
                    a = art.PartIndex(PortNeedlePart);
                    b = art.PartIndex(StbdNeedlePart);
                    return a >= 0 && b >= 0;
                case HelmBandPieceKind.SounderPlate:
                case HelmBandPieceKind.RadarPlate:
                case HelmBandPieceKind.GpsPlate:
                    return HelmDashScreenPaint.Has(kind, art);
                case HelmBandPieceKind.Fuel:
                    a = art.PartIndex(NeedlePart);
                    b = art.PartIndex(LampPart);
                    return a >= 0;
                case HelmBandPieceKind.Compass:
                    a = art.PartIndex(CardPart);
                    return a >= 0;
                case HelmBandPieceKind.Drive:
                    a = art.PartIndex(LitPart);
                    return a >= 0 && art.Parts[a].Frames >= 3;
                case HelmBandPieceKind.Wheel:
                    a = art.PartIndex(SpokesPart);
                    b = art.PartIndex(KingPart);
                    return a >= 0 && b >= 0;
                default:
                    return false;
            }
        }

        /// <summary>Forget the band itself, so the next <see cref="Layout(ConsoleRigKind,int,int)"/> reads
        /// its art again. For when a boat with a strip of her own is left, and her art freed.</summary>
        public void ForgetArt()
        {
            _rig = ConsoleRigKind.None;
            _layoutAsked = null;
        }

        /// <summary>Let go of the pixel copies this strip does not draw from (the last strip's).</summary>
        public void KeepOnlyItsArt() => HelmPieceBlit.KeepOnly(_art, _art.Length);

        /// <summary>Forget everything shown (hull swap, style change) so the next paint is full.</summary>
        public void Invalidate()
        {
            _shownRig = ConsoleRigKind.None;
            _shownTachKey = int.MinValue;
            _shownFuelKey = int.MinValue;
            _shownBrowKey = int.MinValue;
            _shownWheelKey = int.MinValue;
            _shownLeverKey = int.MinValue;
            _shownGear = int.MinValue;
            _shownHeadingKey = int.MinValue;
            _shownCompass = (CompassMount)(-1);
            _shownWindDialFrame = int.MinValue;
            _shownWindSpeedFrame = int.MinValue;
            _shownSpeedLogFrame = int.MinValue;
            for (int i = 0; i < Max; i++)
            {
                _shownLabel[i] = null;
                _shownDigits[i] = null;
                _shownLit[i] = false;
                _shownArtKey[i] = int.MinValue;
            }
        }

        /// <summary>End every live interaction (helm lost, band hidden).</summary>
        public void Deactivate(IHelmControl helm)
        {
            if (_leverDragging && helm != null) helm.EndDrag();
            _leverDragging = false;
            if (_steerSession && helm != null) helm.EndSteerDrag();
            _steerSession = false;
            _wheelGrabbed = false;
        }

        /// <summary>
        /// Make one of the pictures <paramref name="layout"/>'s pieces will be shown on, so that the frame the wheel
        /// is taken in makes none. Call it each frame she is only aboard; false when there is nothing left to make.
        /// </summary>
        public bool MakeRoom(HelmBandLayoutDef layout)
        {
            if (layout == null) return false;
            HelmBandSlot[] left = layout.LeftOfWheel, right = layout.RightOfWheel;
            int count = Mathf.Min(Max, left.Length + 1 + right.Length);
            for (int i = 0; i < count; i++)
            {
                int w = i < left.Length ? left[i].Width : i == left.Length ? HelmBandGeometry.WheelW : right[i - left.Length - 1].Width;
                Texture2D t = _textures[i];
                if (t != null && t.width == w && t.height == HelmBandGeometry.H) continue;
                if (t != null) DestroyTexture(t);
                _textures[i] = null;
                new DrawSurface(w, HelmBandGeometry.H).ToTexture(ref _textures[i]);
                Invalidate();                     // whatever was drawn last is drawn whole again
                return true;
            }
            return false;
        }

        /// <summary>Destroy the piece textures (the host's teardown, or a test's).</summary>
        public void ReleaseTextures()
        {
            for (int i = 0; i < Max; i++)
            {
                if (_textures[i] != null) DestroyTexture(_textures[i]);
                _textures[i] = null;
            }
            if (_sheetTexture != null) DestroyTexture(_sheetTexture);
            _sheetTexture = null;
            Invalidate();
        }

        // ---- painting ------------------------------------------------------------------------------

        /// <summary>
        /// Advance the wheel device (mirror, or coast under a live session), repaint and upload every
        /// piece whose key changed, and nothing else. Returns true when any texture was uploaded.
        /// </summary>
        public bool UpdateAndPaint(IHelmControl helm, in HelmFit fit, float headingDeg, float dt,
                                   in HelmBandGlance glance)
        {
            if (helm == null) return false;
            if (fit.Rig != _rig || !ReferenceEquals(fit.BandLayout, _layoutAsked)) SetRig(fit.Rig, fit.BandLayout);
            if (_count == 0) return false;
            HelmWheelSettings wheelCfg = GameServices.HelmWheel;

            // The key layer may have broken the steer session under us (a real key press wins).
            if (_steerSession && !helm.SteerDragActive)
            {
                _steerSession = false;
                _wheelGrabbed = false;
            }
            // Wheel device: coast under a live session (the harness loop, dt clamped), else mirror.
            if (_steerSession && !_wheelGrabbed)
            {
                _spin = WheelRigGeometry.Step(_spin, System.Math.Min(WheelRigGeometry.StepDtMax, dt),
                                              wheelCfg.Turns, wheelCfg.Friction, wheelCfg.SelfCentre, out _);
                helm.DragSteer((float)WheelRigGeometry.SteerFromDeg(_spin.Deg, wheelCfg.Turns));
            }
            else if (!_steerSession)
            {
                _spin.Deg = WheelRigGeometry.DegFromSteer(helm.Steer, wheelCfg.Turns);
                _spin.Vel = 0.0;
            }

            // ---- change keys (the dash's, piece by piece) ----
            float drive = helm.Drive;
            bool running = true;                        // manned helm = running (S1 precedent)
            // The needle is the hull's own tank, on its repaint step (unread = the gauge's full face).
            float fuel01 = HelmDashGeometry.FuelNeedle01(glance.HasFuel, glance.Fuel01);
            int fuelKey = HelmDashGeometry.FuelKey(fuel01);
            // A dry engine only ticks over, whatever the lever orders.
            float revs = glance.HasFuel && glance.Fuel01 <= 0f ? drive * GameServices.HelmOverlay.DryTankRevShare : drive;
            float rpm01 = running ? Mathf.Clamp01(0.11f + 0.89f * Mathf.Abs(revs)) : 0f;
            int driveKey = LeverRigGeometry.QuantizeKey(drive), revsKey = LeverRigGeometry.QuantizeKey(revs);
            int leverKey = LeverShown != null ? LeverStep(drive, _leverY.Length) : driveKey;
            int wheelKey = WheelRigGeometry.QuantizeKey(_spin.Deg);
            int headingKey = DrawSurface.JsRound(CompassRigRender.Norm(headingDeg));
            HelmLeverFinish finish = helm.LeverFinish;
            HelmWheelRim rim = helm.WheelRim;
            bool night = HelmPanelLight.IsNight();
            bool anchorFitted = helm.HasAnchor;
            bool anchorDown = helm.AnchorState != AnchorState.Stowed;
            int browKey = (((int)fit.Sounder * 3 + (int)fit.Compass) << 2)
                        | (fit.Radar ? 2 : 0) | (fit.Gps ? 1 : 0);
            // The gear letter is the drive's sign: the neutral snap makes 0 exact.
            int gear = drive > 0f ? 1 : (drive < 0f ? -1 : 0);

            int uploadsBefore = UploadCount;
            bool all = _rig != _shownRig;
            if (all)
            {
                _comingUp = MostSentAFrame > 0;
                System.Array.Clear(_toSend, 0, Max);
                System.Array.Clear(_sent, 0, Max);
            }

            // ---- the three chrome cuts: one raster, then only the cuts whose own state moved ----
            // A piece drawn from imported art is not cut from the chrome, so its own state moving costs
            // no raster.
            bool chromeFrame = all || running != _shownRunning || night != _shownNight || browKey != _shownBrowKey;
            bool tachDirty = _cropTach && (chromeFrame || revsKey != _shownTachKey);
            bool switchDirty = _cropSwitches && (chromeFrame || anchorFitted != _shownAnchorFitted || anchorDown != _shownAnchorDown);
            bool fuelDirty = _cropFuel && (chromeFrame || fuelKey != _shownFuelKey);
            if (!_cropTach && !_cropSwitches && !_cropFuel)
            {
                _shownRunning = running;           // no cut to raster: the panel lights still switch
                _shownNight = night;
                _shownBrowKey = browKey;
                _shownAnchorFitted = anchorFitted;
                _shownAnchorDown = anchorDown;
            }
            if (tachDirty || switchDirty || fuelDirty)
            {
                RenderChrome(in fit, running, drive, rpm01, fuel01, night, anchorFitted, anchorDown);
                int toppad = HelmDashGeometry.Toppad(_rig);
                for (int i = 0; i < _count; i++)
                {
                    HelmBandPiece p = _band[i];
                    if (_art[i] != null) continue;
                    bool dirty = (p.Kind == HelmBandPieceKind.Tach && tachDirty)
                                 || (p.Kind == HelmBandPieceKind.Switches && switchDirty)
                                 || (p.Kind == HelmBandPieceKind.Fuel && fuelDirty);
                    if (!dirty) continue;
                    CopyRegion(_chrome, p.CropX, p.CropY + toppad, _surfaces[i]);
                    Upload(i);
                }
                _shownRunning = running;
                _shownNight = night;
                _shownBrowKey = browKey;
                _shownTachKey = revsKey;
                _shownFuelKey = fuelKey;
                _shownAnchorFitted = anchorFitted;
                _shownAnchorDown = anchorDown;
            }

            for (int i = 0; i < _count; i++)
            {
                HelmBandPiece p = _band[i];
                HelmPieceDef art = _art[i];
                if (art != null && p.Kind != HelmBandPieceKind.Drive)
                {
                    int key = ArtKey(p.Kind, i, art, in fit, rpm01, fuel01, headingDeg, night, in glance, anchorFitted, anchorDown);
                    if (!all && key == _shownArtKey[i]) continue;
                    if (p.Kind == HelmBandPieceKind.SounderPlate)
                        _shownDigits[i] = fit.Sounder != SounderKind.None && glance.HasDepth ? DepthDigits(glance.DepthMetres, glance.Feet) : null;
                    PaintArt(i, p.Kind, art, in fit, key, night);
                    Upload(i);
                    _shownArtKey[i] = key;
                    if (p.Kind == HelmBandPieceKind.Compass)
                    {
                        _shownCompass = fit.Compass;
                        _shownHeadingKey = headingKey;
                        _shownCompassNight = night;
                    }
                    else if (p.Kind == HelmBandPieceKind.SounderPlate) _shownLit[i] = fit.Sounder != SounderKind.None && glance.AlarmLit;
                    else if (p.Kind == HelmBandPieceKind.WindDial) _shownWindDialFrame = DialFrameOf(key);
                    else if (p.Kind == HelmBandPieceKind.WindSpeed) _shownWindSpeedFrame = DialFrameOf(key);
                    else if (p.Kind == HelmBandPieceKind.SpeedLog) _shownSpeedLogFrame = DialFrameOf(key);
                    continue;
                }
                switch (p.Kind)
                {
                    case HelmBandPieceKind.Wheel:
                        if (!all && wheelKey == _shownWheelKey && rim == _shownRim) break;
                        PaintWheel(_surfaces[i], rim);
                        Upload(i);
                        _shownWheelKey = wheelKey;
                        _shownRim = rim;
                        break;
                    case HelmBandPieceKind.Drive:
                        if (!all && leverKey == _shownLeverKey && finish == _shownFinish && gear == _shownGear
                            && night == _shownDriveNight) break;
                        PaintDrive(_surfaces[i], drive, finish, gear, night, art, _partA[i], leverKey);
                        Upload(i);
                        _shownLeverKey = leverKey;
                        _shownFinish = finish;
                        _shownGear = gear;
                        _shownDriveNight = night;
                        break;
                    case HelmBandPieceKind.Compass:
                        // The heading keys the picture only while a compass is drawn: a blank mount
                        // costs nothing however the hull turns.
                        bool headingMoved = fit.Compass != CompassMount.None && headingKey != _shownHeadingKey;
                        if (!all && fit.Compass == _shownCompass && !headingMoved && night == _shownCompassNight) break;
                        PaintCompass(_surfaces[i], fit.Compass, headingKey, night);
                        Upload(i);
                        _shownCompass = fit.Compass;
                        _shownHeadingKey = headingKey;
                        _shownCompassNight = night;
                        break;
                    case HelmBandPieceKind.SounderPlate:
                    case HelmBandPieceKind.RadarPlate:
                    case HelmBandPieceKind.GpsPlate:
                        PaintPlateIfChanged(i, p.Kind, in fit, in glance, night, all);
                        break;
                    case HelmBandPieceKind.WindDial:
                        PaintDialIfChanged(i, glance.HasWind
                            ? HelmBandDials.AngleFrame(glance.WindAngleDeg, _dials.WindDialFrames)
                            : HelmBandDials.Unread, ref _shownWindDialFrame, night, all);
                        break;
                    case HelmBandPieceKind.WindSpeed:
                        PaintDialIfChanged(i, glance.HasWind
                            ? HelmBandDials.ScaleFrame(glance.WindKn, _dials.WindSpeedFullScaleKn, _dials.WindSpeedFrames)
                            : HelmBandDials.Unread, ref _shownWindSpeedFrame, night, all);
                        break;
                    case HelmBandPieceKind.SpeedLog:
                        PaintDialIfChanged(i, glance.HasSpeed
                            ? HelmBandDials.SpeedLogFrame(glance.SpeedOverGroundMps, in _dials)
                            : HelmBandDials.Unread, ref _shownSpeedLogFrame, night, all);
                        break;
                }
            }

            _shownRig = _rig;
            SendWaiting();
            return UploadCount != uploadsBefore;
        }

        // The painted pieces, a few a frame, in turn. While the strip comes up each goes once before any goes twice,
        // so a turning needle never holds the others up.
        private void SendWaiting()
        {
            if (_joined) { SendJoined(); return; }
            if (MostSentAFrame <= 0 || _count == 0) { _comingUp = false; return; }
            bool more = false;
            int left = MostSentAFrame, from = _nextSend % _count;
            for (int n = 0; n < _count; n++)
            {
                int i = (from + n) % _count;
                if (!_toSend[i] || (_comingUp && _sent[i])) continue;
                if (left-- <= 0) { more = true; break; }
                Send(i);
                _nextSend = i + 1;
            }
            if (!more) _comingUp = false;
        }

        // Every piece painted in this frame goes into the one picture, and that is sent once.
        private void SendJoined()
        {
            _comingUp = false;
            bool any = false;
            for (int i = 0; i < _count; i++)
            {
                if (!_toSend[i]) continue;
                _toSend[i] = false;
                DrawSurface s = _surfaces[i];
                for (int y = 0; y < s.Height; y++)
                    System.Array.Copy(s.Pixels, y * s.Width, _sheet.Pixels, y * _sheet.Width + _sheetX[i], s.Width);
                any = true;
            }
            if (!any) return;
            if (_sheetTexture != null && _sheetTexture.width != _sheet.Width) { DestroyTexture(_sheetTexture); _sheetTexture = null; }
            _sheet.ToTexture(ref _sheetTexture);
            UploadCount++;
        }

        private void RenderChrome(in HelmFit fit, bool running, float drive, float rpm01, float fuel01,
                                  bool night, bool anchorFitted, bool anchorDown)
        {
            Room(ref _chrome, HelmDashGeometry.CanvasW(_rig), HelmDashGeometry.CanvasH(_rig));
            switch (fit.Rig)
            {
                case ConsoleRigKind.Sport:
                    SportDashRender.Render(_chrome, running, drive, rpm01, fuel01, night,
                                           anchorFitted: anchorFitted, anchorDown: anchorDown);
                    break;
                case ConsoleRigKind.Novi:
                    NoviDashRender.Render(_chrome, in fit, running, rpm01, fuel01, night, anchorDown: anchorDown);
                    break;
                case ConsoleRigKind.Cape:
                    CapeDashRender.Render(_chrome, in fit, running, rpm01, fuel01, night, anchorDown: anchorDown);
                    break;
                default:
                    ConsoleDashRender.Render(_chrome, running, drive, rpm01, fuel01, night,
                                             anchorFitted: anchorFitted, anchorDown: anchorDown);
                    break;
            }
        }

        // The wheel cell's top half, its hub on the piece's bottom edge; the rows above it are clear
        // so the panel shows through. (The console dash's painted cap is a dash-card detail and is
        // not drawn on the band.)
        private void PaintWheel(DrawSurface piece, HelmWheelRim rim)
        {
            Room(ref _wheelCell, WheelRigRender.W, WheelRigRender.H);
            WheelRigRender.Render(_wheelCell, _spin.Deg, rim);
            piece.Clear();
            int rows = WheelRigGeometry.PVY;
            System.Array.Copy(_wheelCell.Pixels, 0, piece.Pixels, HelmBandGeometry.WheelTopPad * piece.Width,
                              rows * _wheelCell.Width);
        }

        // The lever through its window, then the gear column: the imported gear lamps when the layout
        // names them (frame 0 ahead, 1 neutral, 2 astern, exactly one lit at a manned helm), else the letter.
        private void PaintDrive(DrawSurface piece, float drive, HelmLeverFinish finish, int gear, bool night,
                                HelmPieceDef gearArt, int litPart, int step)
        {
            HelmPieceState state = HelmPieceBlit.StateFor(night);
            int lamp = gear > 0 ? 0 : (gear < 0 ? 2 : 1), x = HelmBandGeometry.GearX;
            piece.Clear();
            if (LeverShown != null)
            {
                PaintLever(piece, LeverShown, step, lamp, state, night ? 1 : 0);
                if (gearArt == null) return;
                x = _leverX + LeverShown.Size.x;
            }
            else
            {
                Room(ref _leverCell, LeverRigRender.W, LeverRigRender.H);
                LeverRigRender.Render(_leverCell, drive, finish);
                int w = Mathf.Min(piece.Width, HelmBandGeometry.DriveWindowW);
                for (int y = 0; y < piece.Height; y++)
                    System.Array.Copy(_leverCell.Pixels,
                                      (HelmBandGeometry.DriveWindowY + y) * _leverCell.Width + HelmBandGeometry.DriveWindowX,
                                      piece.Pixels, y * piece.Width, w);
            }
            if (gearArt != null)
            {
                HelmPieceBlit.Body(piece, x, gearArt, state);
                HelmPieceBlit.Part(piece, x, gearArt, litPart, lamp, 0);
                HelmPieceBlit.Overlay(piece, x, gearArt, state);
                return;
            }
            string letter = gear > 0 ? GearForward : (gear < 0 ? GearReverse : GearNeutral);
            HelmBandPlateRender.GearLetter(piece, HelmBandGeometry.GearX, HelmBandGeometry.GearW, letter, night);
        }

        // Her own lever: every arm at the one step (two levers move together), and the gear lamps on its box,
        // one column for each x its record names.
        private void PaintLever(DrawSurface piece, HelmPieceDef lever, int step, int lamp, HelmPieceState state, int row)
        {
            HelmPieceBlit.Body(piece, _leverX, lever, state);
            for (int i = 0; i < _leverParts.Length; i++) HelmPieceBlit.Part(piece, _leverX, lever, _leverParts[i], step, row);
            if (_leverGear >= 0)
            {
                HelmPiecePart gear = lever.Parts[_leverGear];
                int columns = gear.Sockets != null ? gear.Sockets.Length : 0;
                if (columns == 0) HelmPieceBlit.Part(piece, _leverX, lever, _leverGear, lamp, row);
                for (int c = 0; c < columns; c++)
                    HelmPieceBlit.PartAt(piece, _leverX + gear.Sockets[c].x, gear.AtFor(lamp).y, lever, _leverGear, lamp, row);
            }
            HelmPieceBlit.Overlay(piece, _leverX, lever, state);
        }

        // An art piece's change key: the frames it would draw and the panel lights, packed into one int.
        private int ArtKey(HelmBandPieceKind kind, int i, HelmPieceDef art, in HelmFit fit, float rpm01,
                           float fuel01, float headingDeg, bool night,
                           in HelmBandGlance glance, bool anchorFitted, bool anchorDown)
        {
            int n = night ? 1 : 0;
            switch (kind)
            {
                case HelmBandPieceKind.Tach:
                    return HelmPieceBlit.NeedleFrame(rpm01, art.Parts[_partA[i]].Frames) * 2 + n;
                case HelmBandPieceKind.Fuel:
                    int lit = _partB[i] >= 0 && fuel01 < _dials.LowFuel01 ? 1 : 0;
                    return (HelmPieceBlit.NeedleFrame(fuel01, art.Parts[_partA[i]].Frames) * 2 + lit) * 2 + n;
                case HelmBandPieceKind.Compass:
                    // An empty mount is the blank housing whatever the heading: it costs nothing as the hull turns.
                    if (fit.Compass == CompassMount.None) return -2 + n;
                    return HelmBandDials.AngleFrame(headingDeg, art.Parts[_partA[i]].Frames) * 2 + n;
                case HelmBandPieceKind.Wheel:
                    return HelmPieceBlit.WheelStamp(_spin.Deg, art.Parts[_partB[i]].Frames) * 2 + n;
                case HelmBandPieceKind.Switches:
                    // Only the anchor is live: its rocker thrown, or the blank cap on a hull with no hook.
                    return ((anchorFitted ? 2 : 0) + (anchorDown ? 1 : 0)) * 2 + n;
                case HelmBandPieceKind.SounderPlate:
                    if (fit.Sounder == SounderKind.None) return -2 + n;
                    return (Screens.SounderStamp * 2 + (glance.AlarmLit ? 1 : 0)) * 2 + n;
                case HelmBandPieceKind.RadarPlate:
                    return fit.Radar ? Screens.RadarStamp * 2 + n : -2 + n;
                case HelmBandPieceKind.GpsPlate:
                    return fit.Gps ? Screens.ChartStamp * 2 + n : -2 + n;
                case HelmBandPieceKind.WindDial:
                    // The art's own drive: frame round((awa + 180) / step), frame 0 with the wind dead astern.
                    return DialKey(glance.HasWind
                        ? HelmBandDials.AngleFrame(glance.WindAngleDeg + HalfTurnDeg, art.Parts[_partA[i]].Frames)
                        : HelmBandDials.Unread, n);
                case HelmBandPieceKind.WindSpeed:
                    return DialKey(glance.HasWind
                        ? HelmBandDials.ScaleFrame(glance.WindKn, _dials.WindSpeedFullScaleKn, art.Parts[_partA[i]].Frames)
                        : HelmBandDials.Unread, n);
                case HelmBandPieceKind.SpeedLog:
                    return DialKey(glance.HasSpeed
                        ? HelmBandDials.ScaleFrame(SailDrive.ToKnots(glance.SpeedOverGroundMps), _dials.SpeedLogFullScaleKn,
                                                   art.Parts[_partA[i]].Frames)
                        : HelmBandDials.Unread, n);
                default:
                    return n;
            }
        }

        // The wind dial's art counts its frames from the wind dead astern (its record's drive).
        private const float HalfTurnDeg = 180f;

        // A dial's key packs its frame (Unread = −1 → 0) above the panel-light bit.
        private static int DialKey(int frame, int n) => (frame + 1) * 2 + n;

        /// <summary>The dial frame a dial key shows (<see cref="HelmBandDials.Unread"/> for none).</summary>
        private static int DialFrameOf(int key) => (key >> 1) - 1;

        // Paint an art piece from its key: body, parts, overlay, centred in its slot.
        private void PaintArt(int i, HelmBandPieceKind kind, HelmPieceDef art, in HelmFit fit, int key, bool night)
        {
            DrawSurface s = _surfaces[i];
            if (key < 0)                            // nothing fitted: her blank plate shows, or the blank housing
            {
                PaintEmpty(s, night);
                return;
            }
            HelmPieceState state = HelmPieceBlit.StateFor(night);
            int row = night ? 1 : 0;
            int frames = key >> 1;                  // the needle, card or wheel stamp (the fuel adds its lamp)
            int x = (s.Width - art.Size.x) / 2;
            s.Clear();
            HelmPieceBlit.Body(s, x, art, state);
            switch (kind)
            {
                case HelmBandPieceKind.Fuel:
                    HelmPieceBlit.Part(s, x, art, _partA[i], frames >> 1, row);
                    if ((frames & 1) == 1) HelmPieceBlit.Part(s, x, art, _partB[i], 0, row);
                    break;
                case HelmBandPieceKind.Wheel:
                    HelmPieceBlit.Part(s, x, art, _partA[i], frames % art.Parts[_partA[i]].Frames, row);
                    HelmPieceBlit.Part(s, x, art, _partB[i], frames, row);
                    break;
                case HelmBandPieceKind.Tach:
                    HelmPieceBlit.Part(s, x, art, _partA[i], frames, row);
                    if (_partB[i] >= 0) HelmPieceBlit.Part(s, x, art, _partB[i], frames, row);
                    break;
                case HelmBandPieceKind.SounderPlate:
                    HelmDashScreenPaint.Sounder(s, x, art, Screens, (frames & 1) == 1, _shownDigits[i], row);
                    break;
                case HelmBandPieceKind.RadarPlate:
                    HelmDashScreenPaint.Radar(s, x, art, Screens, row);
                    break;
                case HelmBandPieceKind.GpsPlate:
                    HelmDashScreenPaint.Plotter(s, x, art, Screens, row);
                    break;
                case HelmBandPieceKind.Cap:
                    break;                              // a housing only
                case HelmBandPieceKind.Switches:
                    PaintBank(s, x, art, _partA[i], (frames & 2) != 0, (frames & 1) != 0, row);
                    break;
                case HelmBandPieceKind.WindDial:
                    if (frames > 0) HelmPieceBlit.Part(s, x, art, _partA[i], frames - 1, row);   // unread: no needle
                    break;
                case HelmBandPieceKind.WindSpeed:
                case HelmBandPieceKind.SpeedLog:
                    // Unread rests the needle at the face's zero (the record's off frame).
                    HelmPieceBlit.Part(s, x, art, _partA[i], frames > 0 ? frames - 1 : 0, row);
                    break;
                default:
                    HelmPieceBlit.Part(s, x, art, _partA[i], frames, row);
                    break;
            }
            HelmPieceBlit.Overlay(s, x, art, state);
        }

        // The switch bank: each socket's rocker at its own socket, off (only the anchor is live), the
        // anchor's thrown while the hook is out, and the blank cap where the layout says so or where the
        // hull carries no hook.
        private void PaintBank(DrawSurface s, int x, HelmPieceDef art, int rocker, bool anchorFitted, bool anchorDown,
                               int row)
        {
            Vector2Int[] sockets = art.Parts[rocker].Sockets;
            for (int k = 0; k < _bankFrames.Length; k++)
            {
                int frame = _bankFrames[k];
                if (k == _bankAnchor) frame = !anchorFitted ? _bankCap : (anchorDown ? frame + 1 : frame);
                HelmPieceBlit.PartAt(s, x + sockets[k].x, sockets[k].y, art, rocker, frame, row);
            }
        }

        // An empty mount: the shared blank housing, or nothing where the hull's own blank plate shows.
        private void PaintEmpty(DrawSurface piece, bool night)
        {
            if (_band.Layout != null && _band.Layout.ClearEmptyMounts) piece.Clear();
            else HelmBandPlateRender.Blank(piece, night);
        }

        /// <summary>Does a place of <paramref name="kind"/> hold nothing at this fit? The gauges and controls
        /// every helm has are never empty.</summary>
        public static bool IsEmptyMount(HelmBandPieceKind kind, in HelmFit fit)
        {
            switch (kind)
            {
                case HelmBandPieceKind.Compass: return fit.Compass == CompassMount.None;
                case HelmBandPieceKind.SounderPlate: return fit.Sounder == SounderKind.None;
                case HelmBandPieceKind.RadarPlate: return !fit.Radar;
                case HelmBandPieceKind.GpsPlate: return !fit.Gps;
                case HelmBandPieceKind.WindDial:
                case HelmBandPieceKind.WindSpeed: return fit.Wind == WindInstrumentGrade.None;
                default: return false;
            }
        }

        private void PaintCompass(DrawSurface piece, CompassMount mount, int headingKey, bool night)
        {
            if (mount == CompassMount.Dome)
            {
                piece.Clear();
                CompassRigRender.PaintInto(piece, 0, 0, piece.Width, piece.Height, mount, headingKey, night);
                return;
            }
            PaintEmpty(piece, night);
            if (mount == CompassMount.Flush)
                CompassRigRender.PaintInto(piece, HelmBandGeometry.FlushX, HelmBandGeometry.FlushY,
                                           HelmBandGeometry.FlushW, HelmBandGeometry.FlushH, mount, headingKey, night);
        }

        private void PaintPlateIfChanged(int i, HelmBandPieceKind kind, in HelmFit fit, in HelmBandGlance glance,
                                         bool night, bool all)
        {
            string label = PlateLabel(kind, in fit);
            string digits = null, unit = null;
            bool lit = false;
            // The pilot bands carry the depth in the sounder's housing (the brief :142); the skiffs'
            // housing is a name only.
            if (kind == HelmBandPieceKind.SounderPlate && label != null && HelmDashGeometry.IsPilothouse(_rig)
                && glance.HasDepth)
            {
                digits = DepthDigits(glance.DepthMetres, glance.Feet);
                unit = glance.Feet ? FeetUnit : MetresUnit;
                lit = glance.AlarmLit;
            }
            if (!all && label == _shownLabel[i] && ReferenceEquals(digits, _shownDigits[i]) && lit == _shownLit[i]
                && night == _shownPlateNight[i] && TextureOf(i) != null)
                return;
            DrawSurface s = _surfaces[i];
            if (label == null) PaintEmpty(s, night);
            else if (digits == null) HelmBandPlateRender.Named(s, label, night);
            else HelmBandPlateRender.NamedWithDepth(s, label, digits, unit, lit, night);
            Upload(i);
            _shownLabel[i] = label;
            _shownDigits[i] = digits;
            _shownLit[i] = lit;
            _shownPlateNight[i] = night;
        }

        // A dial piece repaints only when its frame (or the panel lights) moves. Its face art is not
        // imported yet, so the piece is the blank housing; the frame is what the art will index.
        private void PaintDialIfChanged(int i, int frame, ref int shownFrame, bool night, bool all)
        {
            if (!all && frame == shownFrame && night == _shownPlateNight[i] && TextureOf(i) != null) return;
            PaintEmpty(_surfaces[i], night);
            Upload(i);
            shownFrame = frame;
            _shownPlateNight[i] = night;
        }

        // Formats only when the reading or the units moved, so a steady reading reuses one string.
        private string DepthDigits(float metres, bool feet)
        {
            if (_fmtHas && metres == _fmtMetres && feet == _fmtFeet) return _fmtDigits;
            string next = DepthRigGeometry.FmtDepth(metres, feet);
            // Keep the old reference when the digits read the same, so the plate's key holds still.
            if (!(_fmtHas && next == _fmtDigits)) _fmtDigits = next;
            _fmtHas = true;
            _fmtMetres = metres;
            _fmtFeet = feet;
            return _fmtDigits;
        }

        /// <summary>What a housing says for this fit: the instrument's name, or null (blank) when the
        /// mount is empty.</summary>
        public static string PlateLabel(HelmBandPieceKind kind, in HelmFit fit)
        {
            switch (kind)
            {
                case HelmBandPieceKind.SounderPlate:
                    return fit.Sounder == SounderKind.Depth ? SounderLabel
                         : (fit.Sounder == SounderKind.Fish ? FinderLabel : null);
                case HelmBandPieceKind.RadarPlate:
                    return fit.Radar ? RadarLabel : null;
                case HelmBandPieceKind.GpsPlate:
                    return fit.Gps ? PlotterLabel : null;
            }
            return null;
        }

        /// <summary>Which instrument a housing raises for this fit (None for an empty mount).</summary>
        public static HelmInstrumentSlot SlotOf(HelmBandPieceKind kind, in HelmFit fit)
        {
            switch (kind)
            {
                case HelmBandPieceKind.SounderPlate: return HelmInstrumentExpansion.SlotFor(fit.Sounder);
                case HelmBandPieceKind.RadarPlate: return fit.Radar ? HelmInstrumentSlot.Radar : HelmInstrumentSlot.None;
                case HelmBandPieceKind.GpsPlate: return fit.Gps ? HelmInstrumentSlot.Chartplotter : HelmInstrumentSlot.None;
            }
            return HelmInstrumentSlot.None;
        }

        private static void CopyRegion(DrawSurface src, int sx, int sy, DrawSurface dst)
        {
            // A cut that runs past the drawing (a place narrower or wider than the shared strip's) is left short.
            int skip = Mathf.Max(0, -sx), w = Mathf.Min(dst.Width, src.Width - sx) - skip;
            for (int y = 0; w > 0 && y < dst.Height; y++)
                if (sy + y >= 0 && sy + y < src.Height)
                    System.Array.Copy(src.Pixels, (sy + y) * src.Width + sx + skip, dst.Pixels, y * dst.Width + skip, w);
        }

        private void Upload(int i)
        {
            if (_joined || MostSentAFrame > 0) _toSend[i] = true;
            else Send(i);
        }

        private void Send(int i)
        {
            _toSend[i] = false;
            _sent[i] = true;
            DrawSurface s = _surfaces[i];
            Texture2D t = _textures[i];
            if (t != null && (t.width != s.Width || t.height != s.Height))
            {
                DestroyTexture(t);
                _textures[i] = null;
            }
            s.ToTexture(ref _textures[i]);
            UploadCount++;
        }

        private static void DestroyTexture(Texture2D t)
        {
            if (Application.isPlaying) Object.Destroy(t);
            else Object.DestroyImmediate(t);
        }

        // ---- interaction (screen px in; each piece maps it into its own px) -------------------------

        /// <summary>The button of a fitted instrument whose housing the screen has no room for (the radar's and the
        /// plotter's on a phone); a zero rect when it is not fitted or stands in the strip itself.</summary>
        public Rect CardButton(HelmBandPieceKind kind, in HelmFit fit)
        {
            if (_count == 0 || SlotOf(kind, in fit) == HelmInstrumentSlot.None) return Rect.zero;
            int i = _band.IndexOf(kind), wheel = _band.WheelIndex;
            if (i < 0 || wheel < 0 || Shows(i)) return Rect.zero;
            return HelmBandLayout.CardButtonRect(_rects[wheel], _k, kind == HelmBandPieceKind.GpsPlate);
        }

        /// <summary>The instrument a press at <paramref name="screen"/> would raise: the fitted housing
        /// under it or its button, or None (an empty housing, or no housing at all).</summary>
        public HelmInstrumentSlot PlateAt(in HelmFit fit, Vector2 screen)
        {
            if (CardButton(HelmBandPieceKind.RadarPlate, in fit).Contains(screen)) return HelmInstrumentSlot.Radar;
            if (CardButton(HelmBandPieceKind.GpsPlate, in fit).Contains(screen)) return HelmInstrumentSlot.Chartplotter;
            for (int i = 0; i < _count; i++)
            {
                HelmBandPiece p = _band[i];
                if (!p.IsPlate || !_rects[i].Contains(screen)) continue;
                return SlotOf(p.Kind, in fit);
            }
            return HelmInstrumentSlot.None;
        }

        /// <summary>
        /// A press on the band's controls: the anchor switch's discrete flick first (the smallest,
        /// box-bounded control goes ahead of the two bounded by a radius), then a wheel rim grab, then
        /// the lever (a grip drag, or a travel-guide jump). True when a control took the press.
        /// </summary>
        public bool PressControls(IHelmControl helm, Vector2 screen, in HelmOverlaySettings cfg)
        {
            if (helm == null || _count == 0) return false;
            int si = _band.IndexOf(HelmBandPieceKind.Switches);
            if (si >= 0 && helm.HasAnchor && HelmBandLayout.ToPieceLocal(screen, _rects[si], _k, out Vector2 sw)
                && IsOnAnchorSwitch(sw))
            {
                helm.ToggleAnchor();
                return true;
            }

            int wi = _band.WheelIndex;
            HelmWheelSettings wheelCfg = GameServices.HelmWheel;
            if (wi >= 0 && HelmBandLayout.ToPieceLocal(screen, _rects[wi], _k, out Vector2 wl)
                && HelmBandGeometry.IsOnWheel(wl, wheelCfg.RimGrabPadPx))
            {
                _wheelGrabbed = true;
                _steerSession = true;
                _lastPointerAngle = HelmBandGeometry.WheelPointerAngleDeg(wl);
                helm.DragSteer(helm.Steer);      // open the session at the current steer (no jump)
                return true;
            }

            int di = _band.IndexOf(HelmBandPieceKind.Drive);
            if (di >= 0 && HelmBandLayout.ToPieceLocal(screen, _rects[di], _k, out Vector2 dl)
                && IsOnLever(dl))
            {
                bool grip = LeverShown != null ? IsOnOwnGrip(dl, helm.Drive, cfg.GrabRadiusPx)
                    : HelmOverlayLayout.IsOnGrip(HelmBandGeometry.DriveToLeverCell(dl), helm.Drive, cfg.GrabRadiusPx);
                // Taking hold of her own lever changes nothing: the order moves as the hand does from there.
                _leverGrab = grip && LeverShown != null ? dl.y - LeverHeightOf(helm.Drive) : 0f;
                float sig = OrderAt(dl);
                if (grip)
                {
                    _leverDragging = true;       // continuous drag, live while held
                    helm.DragDrive(sig);
                }
                else
                {
                    helm.DragDrive(sig);         // travel-guide click: jump-to-sig, then hold
                    helm.EndDrag();
                }
                return true;
            }
            return false;
        }

        // The anchor rocker's box: the drawn art's socket when the bank is art, else the dash crop's.
        private bool IsOnAnchorSwitch(Vector2 piecePx)
        {
            if (!TryAnchorHitBox(out RectInt b)) return false;
            return piecePx.x >= b.xMin && piecePx.x < b.xMax && piecePx.y >= b.yMin && piecePx.y < b.yMax;
        }

        /// <summary>Continue a live drag with the pointer's screen position. A drag that leaves its
        /// piece still tracks (the dash's precedent).</summary>
        public void Track(IHelmControl helm, Vector2 screen, bool held, float dt)
        {
            if (helm == null) return;
            if (_wheelGrabbed)
            {
                int wi = _band.WheelIndex;
                if (held && _steerSession && wi >= 0)
                {
                    HelmWheelSettings wheelCfg = GameServices.HelmWheel;
                    HelmBandLayout.ToPieceLocal(screen, _rects[wi], _k, out Vector2 wl);
                    double ang = HelmBandGeometry.WheelPointerAngleDeg(wl);
                    double delta = ang - _lastPointerAngle;
                    _lastPointerAngle = ang;
                    _spin = WheelRigGeometry.Drag(_spin, delta, dt, wheelCfg.Turns, out _);
                    helm.DragSteer((float)WheelRigGeometry.SteerFromDeg(_spin.Deg, wheelCfg.Turns));
                }
                else
                {
                    _wheelGrabbed = false;       // released: the spin coasts under the live session
                }
                return;
            }
            if (_leverDragging)
            {
                int di = _band.IndexOf(HelmBandPieceKind.Drive);
                if (held && di >= 0)
                {
                    HelmBandLayout.ToPieceLocal(screen, _rects[di], _k, out Vector2 dl);
                    helm.DragDrive(OrderAt(dl));
                }
                else
                {
                    helm.EndDrag();
                    _leverDragging = false;
                }
            }
        }
    }
}
