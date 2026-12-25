using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>What a tiller card shows this frame.</summary>
    public readonly struct TillerReading
    {
        /// <summary>The helm steer, −1..+1 (+ to starboard).</summary>
        public readonly float Steer;
        /// <summary>The signed drive, −1..+1.</summary>
        public readonly float Drive;
        public readonly bool Night;
        /// <summary>How full her tank is, 0..1 (negative = it cannot be read, and no tank is drawn).</summary>
        public readonly float Fuel01;

        public TillerReading(float steer, float drive, bool night, float fuel01 = -1f)
        {
            Fuel01 = fuel01;
            Steer = steer; Drive = drive; Night = night;
        }
    }

    /// <summary>
    /// A hull's own tiller card, drawn from her <see cref="HelmDashDef"/>: her stern, the gear lamps, then
    /// the tiller at the lean she is steered to, its lit throttle steps and its run lamps. Owned by
    /// <see cref="HelmOverlayHost"/>, which decides when it stands and where. At a manned helm the motor
    /// always runs, on a dry tank too, so the lamps burn and the needle alone says empty.
    ///
    /// <para>Every picture is an image showing a cut of its sheet at a whole-number scale. Nothing is
    /// rotated, copied or uploaded: the art is drawn at each lean, and a change of lean moves the arm by
    /// that lean's own pivot so the clamp stands still. An image is touched only when what it shows
    /// changes (rule 7).</para>
    /// </summary>
    public sealed class HelmTillerCard
    {
        private const int GearAhead = 0, GearNeutral = 1, GearAstern = 2;

        private readonly RectTransform _root;
        private readonly Cut _stern, _sternTrim, _gearBody, _gearLamp, _gearOverlay, _arm, _runLamps, _tankBody, _tankNeedle, _tankOverlay;
        private Cut[] _steps = System.Array.Empty<Cut>();

        private HelmDashDef _dash;
        private int _armPart = -1, _stepPart = -1, _lampPart = -1, _gearPart = -1, _needlePart = -1;
        private int _leans, _stepsPerLean;
        private Rect _rect;
        private int _k = 1;

        public HelmTillerCard(Transform canvas)
        {
            _root = new GameObject("TillerCard", typeof(RectTransform)).GetComponent<RectTransform>();
            _root.SetParent(canvas, false);
            _root.anchorMin = _root.anchorMax = _root.pivot = Vector2.zero;
            // Back to front.
            _stern = new Cut(_root, "Stern");
            _sternTrim = new Cut(_root, "SternTrim");
            _tankBody = new Cut(_root, "FuelTank");
            _tankNeedle = new Cut(_root, "FuelNeedle");
            _tankOverlay = new Cut(_root, "FuelGlass");
            _gearBody = new Cut(_root, "Gear");
            _gearLamp = new Cut(_root, "GearLamp");
            _gearOverlay = new Cut(_root, "GearGlass");
            _arm = new Cut(_root, "Arm");
            _runLamps = new Cut(_root, "RunLamps");
            _root.gameObject.SetActive(false);
        }

        /// <summary>The dash shown (null = none bound).</summary>
        public HelmDashDef Dash => _dash;

        /// <summary>Where the bound dash's card draws.</summary>
        public TillerCardShape Shape { get; private set; }

        /// <summary>Where the card last stood, screen px.</summary>
        public Rect Rect => _rect;

        /// <summary>Is the card on screen?</summary>
        public bool Up => _root != null && _root.gameObject.activeSelf;

        /// <summary>The arm frame drawn (−1 before the first draw).</summary>
        public int LeanShown { get; private set; } = -1;

        /// <summary>How many throttle steps are lit.</summary>
        public int StepsLit { get; private set; }

        /// <summary>Do the run lamps burn?</summary>
        public bool RunLampsLit => _runLamps.On;

        /// <summary>The fuel needle's frame, 0 empty to the last full (null when no tank is drawn).</summary>
        public int? FuelFrame => _tankNeedle.On ? _tankNeedle.Frame : (int?)null;

        /// <summary>The gear lamp lit: +1 ahead, 0 neutral, −1 astern (null for none).</summary>
        public int? GearLit => _gearLamp.On ? GearNeutral - _gearLamp.Frame : (int?)null;

        /// <summary>Image changes since construction (a steady frame makes none).</summary>
        public int Changes => _stern.Changes + _sternTrim.Changes + _gearBody.Changes + _gearLamp.Changes + _gearOverlay.Changes
                              + _arm.Changes + _runLamps.Changes
                              + _tankBody.Changes + _tankNeedle.Changes + _tankOverlay.Changes + StepChanges();

        private int StepChanges()
        {
            int n = 0;
            for (int i = 0; i < _steps.Length; i++) n += _steps[i].Changes;
            return n;
        }

        // ---- the art's own arithmetic ---------------------------------------------------------------

        /// <summary>
        /// The arm's frame for a steer. Frame 0 leans the handle to PORT, the last to starboard, and the
        /// handle swings opposite the turn, as <see cref="HelmOverlayLayout.TillerHandleAngleZDeg"/> has
        /// it: helm to starboard puts the handle to port.
        /// </summary>
        public static int LeanFrame(float steer, int leans)
            => leans < 2 ? 0 : DrawSurface.JsRound((1f - Mathf.Clamp(steer, -1f, 1f)) * 0.5f * (leans - 1));

        /// <summary>How many throttle steps are lit, ahead or astern.</summary>
        public static int LitSteps(float drive, int steps)
            => DrawSurface.JsRound(Mathf.Clamp01(Mathf.Abs(drive)) * steps);

        /// <summary>The gear lamp's frame for a drive: the neutral snap makes 0 exact.</summary>
        public static int GearFrame(float drive) => drive > 0f ? GearAhead : drive < 0f ? GearAstern : GearNeutral;

        /// <summary>The fuel needle's frame: the first empty, the last full.</summary>
        public static int FuelFrameFor(float fuel01, int frames)
            => frames < 2 ? 0 : DrawSurface.JsRound(Mathf.Clamp01(fuel01) * (frames - 1));


        // ---- binding ----------------------------------------------------------------------------------

        /// <summary>Show <paramref name="dash"/>'s pictures from now on. Allocates only the first time a
        /// tiller with more steps than the last one comes aboard.</summary>
        public void Bind(HelmDashDef dash)
        {
            Unbind();
            if (dash == null || !dash.HasTillerCard) return;
            _dash = dash;
            Shape = TillerCardShape.Of(dash);
            _rect = default;
            HelmPieceDef tiller = dash.Tiller;
            _armPart = tiller.PartIndex(HelmDashDef.ArmPart);
            _leans = tiller.Parts[_armPart].Frames;
            _stepPart = Drawn(tiller, HelmDashDef.ThrottlePart);
            _lampPart = Drawn(tiller, HelmDashDef.RunLampsPart);
            _gearPart = Drawn(dash.Gear, HelmDashDef.GearLampPart);
            _needlePart = Drawn(dash.FuelTank, HelmDashDef.FuelNeedlePart);
            _stepsPerLean = _stepPart < 0 ? 0 : tiller.Parts[_stepPart].Frames / _leans;
            if (_steps.Length < _stepsPerLean)
            {
                var more = new Cut[_stepsPerLean];
                for (int i = 0; i < more.Length; i++)
                    more[i] = i < _steps.Length ? _steps[i] : new Cut(_root, "Step" + i);
                _steps = more;
            }
        }

        private static int Drawn(HelmPieceDef piece, string part)
        {
            if (piece == null) return -1;
            int i = piece.PartIndex(part);
            return i >= 0 && piece.Parts[i].Sheet != null ? i : -1;
        }

        /// <summary>Drop every picture, so the dash can be freed.</summary>
        public void Unbind()
        {
            Hide();
            _stern.Clear(); _sternTrim.Clear(); _gearBody.Clear(); _gearLamp.Clear(); _gearOverlay.Clear();
            _arm.Clear(); _runLamps.Clear();
            _tankBody.Clear(); _tankNeedle.Clear(); _tankOverlay.Clear();
            for (int i = 0; i < _steps.Length; i++) _steps[i].Clear();
            _dash = null;
            _armPart = _stepPart = _lampPart = _gearPart = _needlePart = -1;
            LeanShown = -1;
            StepsLit = 0;
        }

        public void Hide()
        {
            if (Up) _root.gameObject.SetActive(false);
        }

        // ---- drawing ------------------------------------------------------------------------------------

        /// <summary>Stand the card at <paramref name="card"/> (screen px) and draw the reading.</summary>
        public void Draw(Rect card, int k, in TillerReading r)
        {
            if (_dash == null) return;
            if (card != _rect || k != _k)
            {
                _rect = card;
                _k = k;
                _root.anchoredPosition = card.position;
                _root.sizeDelta = _dash.CardSize;
                _root.localScale = new Vector3(k, k, 1f);
            }
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);

            int row = r.Night ? 1 : 0;
            Picture(_stern, in _dash.Stern, row);
            Picture(_sternTrim, in _dash.SternTrim, row);

            HelmPieceState state = HelmPieceBlit.StateFor(r.Night);
            bool tank = r.Fuel01 >= 0f && _needlePart >= 0;
            Housing(_tankBody, _tankOverlay, tank ? _dash.FuelTank : null, _dash.FuelTankAt, state);
            if (tank)
            {
                HelmPiecePart[] tankParts = _dash.FuelTank.Parts;
                Part(_tankNeedle, in tankParts[_needlePart], _dash.FuelTankAt,
                     FuelFrameFor(r.Fuel01, tankParts[_needlePart].Frames), row);
            }
            else _tankNeedle.Hide();

            Housing(_gearBody, _gearOverlay, _dash.Gear, _dash.GearAt, state);
            if (_gearPart >= 0) Part(_gearLamp, in _dash.Gear.Parts[_gearPart], _dash.GearAt, GearFrame(r.Drive), row);
            else _gearLamp.Hide();

            HelmPiecePart[] parts = _dash.Tiller.Parts;
            int lean = LeanFrame(r.Steer, _leans);
            Vector2Int corner = ArmCorner(lean);
            Part(_arm, in parts[_armPart], corner, lean, row);
            LeanShown = lean;

            StepsLit = LitSteps(r.Drive, _stepsPerLean);
            for (int i = 0; i < _steps.Length; i++)
            {
                if (i < StepsLit) Part(_steps[i], in parts[_stepPart], corner, lean * _stepsPerLean + i, row);
                else _steps[i].Hide();
            }
            if (_lampPart >= 0) Part(_runLamps, in parts[_lampPart], corner, lean, row);
            else _runLamps.Hide();
        }

        /// <summary>The arm's own cell on screen at the lean drawn: where a press takes the throttle.</summary>
        public Rect ArmRect
        {
            get
            {
                if (_dash == null || LeanShown < 0) return default;
                Vector2Int at = ArmCorner(LeanShown), cell = _dash.Tiller.Parts[_armPart].Cell;
                return new Rect(_rect.x + at.x * _k, _rect.y + (_dash.CardSize.y - at.y - cell.y) * _k,
                                cell.x * _k, cell.y * _k);
            }
        }

        // Each lean's frame is cut to its own extent: its pivot goes on the clamp.
        private Vector2Int ArmCorner(int lean) => _dash.Clamp - _dash.Tiller.Parts[_armPart].PivotEach[lean];

        private static void Picture(Cut cut, in HelmDashPicture p, int row)
        {
            if (p.IsSet) cut.Show(p.Sheet, p.At, p.Cell, 0, row * p.Cell.y, row);
        }

        private static void Housing(Cut body, Cut overlay, HelmPieceDef piece, Vector2Int at, HelmPieceState state)
        {
            if (piece == null) { body.Hide(); overlay.Hide(); return; }
            int x = (int)state * piece.Size.x;
            if (piece.Body != null) body.Show(piece.Body, at, piece.Size, x, 0, (int)state);
            if (piece.Overlay != null) overlay.Show(piece.Overlay, at, piece.Size, x, 0, (int)state);
        }

        private static void Part(Cut cut, in HelmPiecePart part, Vector2Int corner, int frame, int row)
        {
            part.CellOrigin(frame, row, out int x, out int y);
            cut.Show(part.Sheet, corner + part.AtFor(frame), part.Cell, x, y, frame);
        }

        /// <summary>One image showing one cell of a sheet.</summary>
        private sealed class Cut
        {
            private readonly RawImage _image;
            private readonly RectTransform _rect;
            private Texture2D _sheet;
            private Vector2Int _at, _cell;
            private int _x = -1, _y = -1;

            public bool On { get; private set; }
            public int Frame { get; private set; } = -1;
            public int Changes { get; private set; }

            public Cut(Transform parent, string name)
            {
                _image = new GameObject(name, typeof(RawImage)).GetComponent<RawImage>();
                _image.raycastTarget = false;    // the host hit-tests; never block other UI
                _image.enabled = false;
                _rect = _image.rectTransform;
                _rect.SetParent(parent, false);
                _rect.anchorMin = _rect.anchorMax = _rect.pivot = Vector2.up;
            }

            public void Hide()
            {
                if (!On) return;
                On = false;
                Changes++;
                _image.enabled = false;
            }

            public void Clear()
            {
                Hide();
                _image.texture = null;
                _sheet = null;
                _x = _y = Frame = -1;
            }

            /// <summary>Show the cell whose top-left is (x, y) in the sheet, top-down px, with its own
            /// top-left at <paramref name="at"/> in the card.</summary>
            public void Show(Texture2D sheet, Vector2Int at, Vector2Int cell, int x, int y, int frame)
            {
                Frame = frame;
                if (!On)
                {
                    On = true;
                    Changes++;
                    _image.enabled = true;
                }
                if (ReferenceEquals(sheet, _sheet) && x == _x && y == _y && at == _at && cell == _cell) return;
                Changes++;
                if (!ReferenceEquals(sheet, _sheet)) _image.texture = sheet;
                float w = sheet.width, h = sheet.height;
                _image.uvRect = new Rect(x / w, 1f - (y + cell.y) / h, cell.x / w, cell.y / h);
                _rect.anchoredPosition = new Vector2(at.x, -at.y);
                _rect.sizeDelta = cell;
                _sheet = sheet; _at = at; _cell = cell; _x = x; _y = y;
            }
        }
    }
}