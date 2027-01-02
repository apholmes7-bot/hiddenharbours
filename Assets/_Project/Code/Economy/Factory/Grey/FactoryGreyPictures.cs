using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// Draws a working floor as flat grey boxes with chalk lines and large arrows. Nothing here decides
    /// anything: it reads the floor every frame and shows it. All pictures share one small texture made at
    /// the start, and nothing is made while the floor runs except when a new piece appears.
    /// </summary>
    [Serializable]
    public sealed partial class FactoryGreyPictures
    {
        /// <summary>How much of a figure stays while it pushes: the piece behind it has to be seen landing.</summary>
        private const float SeeThrough = 0.35f;
        private const float Rise = 0.3f, Edge = 0.94f, CatchUp = 9f;
        private const int RowOrder = 20, FirstOrder = 200, MostStacked = 24;

        [SerializeField] private Color _ground = new Color(0.16f, 0.16f, 0.17f), _floorGrey = new Color(0.33f, 0.33f, 0.34f),
            _dark = new Color(0.2f, 0.2f, 0.21f), _middle = new Color(0.55f, 0.55f, 0.56f), _light = new Color(0.74f, 0.74f, 0.75f),
            _chalk = new Color(0.96f, 0.96f, 0.94f), _muddy = new Color(0.12f, 0.12f, 0.13f);
        [SerializeField, Min(0.01f)] private float _turnSeconds = 0.18f, _popSeconds = 0.16f, _flapSeconds = 0.22f;
        [Tooltip("Half the height of the picture, in metres.")]
        [SerializeField, Min(1f)] private float _halfHeight = 4.35f;

        /// <summary>A layer no other thing uses, so the game's own weather and lights stay out of this picture.</summary>
        private const int OwnLayer = 31;

        private sealed class PieceLook
        {
            public Transform Body, Top;
            public SpriteRenderer Deck, Front, Inset, Arrow, Goods, GoodsRim, Done, DoneRim, Flap, Bar, BarBack, CrossA, CrossB, CrossRim;
            public readonly SpriteRenderer[] Layers = new SpriteRenderer[8];
            public readonly SpriteRenderer[] Rollers = new SpriteRenderer[3];
            public Vector2 At;
            public float Angle, Pop, FlapOpen, Shake;
            public bool Placed, Alive, ComesHome;
            /// <summary>How far the mending has come; below 0 when nobody mends it.</summary>
            public float Mending = -1f;
        }

        private sealed class PersonLook
        {
            public Transform Root;
            public SpriteRenderer Shade, Rim, Coat, Arms, Head, HeadRim, Load, LoadRim, Tool, NoA, NoB, NoRim;
            public string Name;
            public Vector2 At;
            public float Pace;
            public bool Placed, WillShake;
            public float ShakeLeft;
            public FloorErrand Errand;
        }

        private Transform _root;
        private Camera _camera;
        private Material _plain;
        private Sprite _box, _disc, _arrowhead;
        private readonly List<PieceLook> _pieces = new List<PieceLook>();
        private readonly List<PersonLook> _people = new List<PersonLook>();
        private readonly SpriteRenderer[] _outline = new SpriteRenderer[40], _feet = new SpriteRenderer[8];
        private readonly SpriteRenderer[] _waiting = new SpriteRenderer[MostStacked], _shipped = new SpriteRenderer[MostStacked];
        private SpriteRenderer _clipboard, _clip, _clipboardInHand, _weight, _wheel, _spoke, _hint;
        private long _seen;
        private float _clock, _run, _jolt;
        private Vector3 _cameraHome;

        public Camera Camera => _camera;

        internal void Open(Transform parent, FactoryFloor floor, FloorCell nail)
        {
            if (_box == null) MakeSprites();
            if (_root != null) { _root.gameObject.SetActive(false); UnityEngine.Object.Destroy(_root.gameObject); }
            _root = new GameObject("Grey floor").transform;
            _root.SetParent(parent, false);
            _pieces.Clear(); _people.Clear();
            _seen = floor.EventCount; _clock = 0f; _jolt = 0f;
            OpenCamera(parent, floor);
            LayGround(floor, nail);
            LayWays(floor);
            LayCard(floor.Spec.Wears);
        }

        private void OpenCamera(Transform parent, FactoryFloor floor)
        {
            if (_camera == null)
            {
                var eye = new GameObject("Grey floor camera");
                eye.transform.SetParent(parent, false);
                _camera = eye.AddComponent<Camera>();
                _camera.orthographic = true;
                _camera.cullingMask = 1 << OwnLayer;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                eye.AddComponent<AudioListener>();
            }
            _camera.backgroundColor = _ground;
            _camera.orthographicSize = Mathf.Max(_halfHeight, (floor.Spec.Rows + 3) * 0.5f);
            _cameraHome = new Vector3(floor.Spec.Cols * 0.5f, -(floor.Spec.Rows - 0.4f) * 0.5f, -10f);
            _camera.transform.localPosition = _cameraHome;
        }

        private void LayGround(FactoryFloor floor, FloorCell nail)
        {
            int cols = floor.Spec.Cols, rows = floor.Spec.Rows;
            Box(_root, cols * 0.5f, -rows * 0.5f, cols, rows, _floorGrey, 0);
            Box(_root, cols * 0.5f, 0.75f, cols + 0.3f, 1.5f, _dark, 1);
            Box(_root, cols * 0.5f, 1.52f, cols + 0.3f, 0.1f, _middle, 2);
            Box(_root, -0.08f, -rows * 0.5f, 0.14f, rows, _dark, 2);
            Box(_root, cols + 0.08f, -rows * 0.5f, 0.14f, rows, _dark, 2);
            Color faint = _chalk; faint.a = 0.13f;
            for (int col = 1; col < cols; col++) Box(_root, col, -rows * 0.5f, 0.03f, rows, faint, 3);
            for (int row = 1; row < rows; row++) Box(_root, cols * 0.5f, -row, cols, 0.03f, faint, 3);

            Color patch = _middle; patch.a = 0.5f;
            Box(_root, nail.Col + 0.5f, 0.75f, 0.56f, 0.72f, patch, 4);
            _clipboard = Box(_root, nail.Col + 0.5f, 0.75f, 0.5f, 0.66f, _chalk, 5);
            _clip = Box(_root, nail.Col + 0.5f, 1.02f, 0.26f, 0.13f, _middle, 6);
            _clipboardInHand = Box(_root, 0f, 0f, 0.26f, 0.34f, _chalk, FirstOrder);
            _hint = Disc(_root, 0.16f, _chalk, FirstOrder * 4);
            for (int i = 0; i < _outline.Length; i++) _outline[i] = Box(_root, 0f, 0f, 1f, 1f, _chalk, 8);
            for (int i = 0; i < _feet.Length; i++) _feet[i] = Disc(_root, 0.18f, _chalk, 6);
            Box(_root, -1.2f, -1.28f, 2.1f, 1.2f, _middle, 9);
            for (int i = 0; i < MostStacked; i++)
            {
                _waiting[i] = Box(_root, -0.5f - i / 6 * 0.5f, -1.7f + i % 6 * 0.17f, 0.44f, 0.14f, _muddy, 10 + i % 6);
                _shipped[i] = Box(_root, cols + 0.5f + i / 6 * 0.5f, -2.6f + i % 6 * 0.42f, 0.44f, 0.36f, _light, 10 + i % 6);
            }
            _weight = null;
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                if (piece.Kind != FactoryPieceKind.Crank) continue;
                float x = piece.At.Col + 0.5f;
                Box(_root, x, 0.8f, 0.05f, 1.3f, _middle, 5);
                _weight = Box(_root, x, 0f, 0.5f, 0.36f, _light, 6);
            }
        }

        /// <summary>The floor point under a spot on the screen: metres across, metres down.</summary>
        public Vector2 FloorPoint(Vector2 screen)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f)) - _root.position;
            return new Vector2(world.x, -world.y);
        }

        internal void Draw(FactoryFloor floor, FactoryWalker walker, float restMs, float seconds)
        {
            _clock += seconds;
            bool running = floor.WeightMs > 0 && floor.ClipboardHolder == null;
            if (running) _run += seconds;
            ReadEvents(floor);
            for (int i = 0; i < _pieces.Count; i++) if (_pieces[i] != null) { _pieces[i].Alive = false; _pieces[i].Mending = -1f; }
            SeeWhoMends(floor);
            MoveFeet(floor, walker, seconds);
            for (int i = 0; i < floor.PieceCount; i++) DrawPiece(floor, floor.PieceAt(i), walker, running, restMs, seconds);
            for (int i = 0; i < _pieces.Count; i++)
                if (_pieces[i] != null && _pieces[i].Placed != _pieces[i].Alive)
                {
                    _pieces[i].Placed = _pieces[i].Alive;
                    _pieces[i].Body.gameObject.SetActive(_pieces[i].Alive);
                }
            for (int i = 0; i < floor.PersonCount; i++) DrawPerson(floor, floor.PersonAt(i), walker, i, seconds);
            for (int i = floor.PersonCount; i < _people.Count; i++) _people[i].Root.gameObject.SetActive(false);
            DrawChalk(floor, walker);
            DrawWays(floor, walker);
            for (int i = 0; i < MostStacked; i++)
            {
                Show(_waiting[i], i < floor.Waiting);
                Show(_shipped[i], i < floor.CratesShipped);
            }
            _jolt = Mathf.Max(0f, _jolt - seconds * 0.4f);
            _camera.transform.localPosition = _cameraHome + new Vector3(0f, Mathf.Sin(_clock * 70f) * _jolt, 0f);
        }

        private void ReadEvents(FactoryFloor floor)
        {
            for (; _seen < floor.EventCount; _seen++)
            {
                if (!floor.TryReadEvent(_seen, out FloorEvent it) || it.Piece >= _pieces.Count) continue;
                PieceLook look = _pieces[it.Piece];
                if (look == null) continue;
                switch (it.Kind)
                {
                    case FloorEventKind.Joined: look.ComesHome = true; break;
                    case FloorEventKind.Refused: look.Shake = 1f; break;
                    case FloorEventKind.TrayMoved: look.FlapOpen = 1f; break;
                    case FloorEventKind.LayerPacked:
                    case FloorEventKind.CrateFilled: look.Pop = 1f; break;
                    case FloorEventKind.WeightDown: _jolt = 0.05f; break;
                }
            }
        }

        // ---- pieces ----

        private PieceLook LookOf(FactoryPiece piece)
        {
            while (_pieces.Count <= piece.Id) _pieces.Add(null);
            return _pieces[piece.Id] ?? (_pieces[piece.Id] = BuildPiece(piece));
        }

        private PieceLook BuildPiece(FactoryPiece piece)
        {
            FactoryPieceSpec spec = piece.Spec;
            var look = new PieceLook { Body = new GameObject(spec.Id).transform, Alive = true, Placed = true };
            look.Body.SetParent(_root, false);
            look.Top = new GameObject("Top").transform;
            look.Top.SetParent(look.Body, false);
            float midAlong = (spec.Length - 1) * 0.5f, midSide = -(spec.Depth - 1) * 0.5f, end = spec.Length - 0.5f;
            Color deck = piece.Kind == FactoryPieceKind.PackingTable ? _light : _middle;
            look.Front = Box(look.Body, 0f, 0f, 1f, Rise, _dark, 0);
            look.Deck = Box(look.Top, midAlong, midSide, spec.Length - 1f + Edge, spec.Depth - 1f + Edge, deck, 0);
            if (piece.Kind == FactoryPieceKind.WashTrough)
                look.Inset = Box(look.Top, midAlong - 0.15f, midSide, spec.Length - 0.6f, spec.Depth - 0.3f, _floorGrey, 0);
            if (piece.Kind == FactoryPieceKind.CrateStand || piece.Kind == FactoryPieceKind.Tote)
                look.Inset = Box(look.Top, 0f, 0f, 0.74f, 0.74f, _dark, 0);
            if (piece.Kind == FactoryPieceKind.Belt)
                for (int i = 0; i < look.Rollers.Length; i++) look.Rollers[i] = Box(look.Top, 0f, 0f, 0.05f, 0.8f, _dark, 0);
            if (spec.HasChute)
            {
                float size = piece.Kind == FactoryPieceKind.Belt ? 0.8f : 0.5f;
                look.Arrow = Make(look.Top, _arrowhead, _chalk, 0);
                look.Arrow.transform.localPosition = new Vector3(piece.Kind == FactoryPieceKind.Belt ? 0f : end - 0.28f, 0f, 0f);
                look.Arrow.transform.localScale = new Vector3(size, size, 1f);
            }
            if (piece.Kind == FactoryPieceKind.Crank)
            {
                _wheel = Disc(look.Top, 0.78f, _light, 0);
                _spoke = Box(look.Top, 0f, 0f, 0.7f, 0.12f, _dark, 0);
            }
            if (spec.Mouth != MouthSides.None && piece.Kind != FactoryPieceKind.CrateStand)
                look.Flap = Box(look.Top, -0.47f, 0f, 0.1f, 0.7f, _dark, 0);
            look.Goods = Box(look.Top, 0f, 0f, 0.5f, 0.5f, _muddy, 0);
            look.GoodsRim = Box(look.Goods.transform, 0f, 0f, 1.3f, 1.3f, _chalk, 0);
            look.Done = Box(look.Top, 0f, 0f, 0.5f, 0.5f, _chalk, 0);
            look.DoneRim = Box(look.Done.transform, 0f, 0f, 1.3f, 1.3f, _chalk, 0);
            look.BarBack = Box(look.Body, 0f, 0f, 1.5f, 0.24f, _muddy, 0);
            look.Bar = Box(look.Body, 0f, 0f, 1.4f, 0.14f, _chalk, 0);
            look.CrossRim = Disc(look.Body, 0.8f, _muddy, 0);
            look.CrossA = Box(look.Body, 0f, 0f, 0.62f, 0.15f, _chalk, 0);
            look.CrossB = Box(look.Body, 0f, 0f, 0.62f, 0.15f, _chalk, 0);
            for (int i = 0; i < look.Layers.Length; i++) look.Layers[i] = Box(look.Body, 0f, 0f, 0.6f, 0.15f, _chalk, 0);
            look.At = new Vector2(piece.At.Col, piece.At.Row);
            look.Angle = AngleOf(piece.Facing);
            return look;
        }

        private static float AngleOf(Facing facing) => -90f * (int)facing;

        private void DrawPiece(FactoryFloor floor, FactoryPiece piece, FactoryWalker walker, bool running, float restMs, float seconds)
        {
            PieceLook look = LookOf(piece);
            look.Alive = true;
            var home = new Vector2(piece.At.Col, piece.At.Row);
            if (piece.Pusher == walker.Who && walker.SlideLeft > 0f)
            {
                FloorCell one = new FloorCell(0, 0).Step(walker.SlideWay);
                look.At = home - new Vector2(one.Col, one.Row) * walker.SlideLeft;
            }
            else look.At = Vector2.MoveTowards(look.At, home, seconds * CatchUp);
            if (look.ComesHome && !walker.StillSliding(piece.Id))
            {
                look.ComesHome = false;
                look.Pop = 1f; look.FlapOpen = 1f; _jolt = 0.05f;
            }
            look.Angle = Mathf.MoveTowardsAngle(look.Angle, AngleOf(piece.Facing), 90f * seconds / _turnSeconds);
            look.Pop = Mathf.Max(0f, look.Pop - seconds / _popSeconds);
            look.Shake = Mathf.Max(0f, look.Shake - seconds / 0.25f);
            look.FlapOpen = Mathf.Max(0f, look.FlapOpen - seconds / _flapSeconds);

            float lift = piece.Pusher != null ? 0.06f : 0f, shake = Mathf.Sin(look.Shake * 26f) * 0.06f * look.Shake;
            look.Body.localPosition = new Vector3(look.At.x + 0.5f + shake, -(look.At.y + 0.5f) + lift, 0f);
            look.Top.localPosition = new Vector3(0f, Rise * 0.5f, 0f);
            look.Top.localEulerAngles = new Vector3(0f, 0f, look.Angle);
            float pop = 1f + look.Pop * 0.07f;
            look.Top.localScale = new Vector3(pop, pop, 1f);

            FloorCell a = new FloorCell(0, 0), z = a.Step(piece.Facing, piece.Spec.Length - 1).Step(piece.Facing.Clockwise(), piece.Spec.Depth - 1);
            int left = Mathf.Min(a.Col, z.Col), right = Mathf.Max(a.Col, z.Col), bottom = Mathf.Max(a.Row, z.Row);
            look.Front.transform.localPosition = new Vector3((left + right) * 0.5f, -bottom - 0.42f, 0f);
            look.Front.transform.localScale = new Vector3(right - left + Edge, Rise, 1f);

            int order = OrderAt(look.At.y + bottom);
            Order(look.Front, order); Order(look.Deck, order + 1); Order(look.Inset, order + 2);
            Order(look.Arrow, order + 3); Order(look.GoodsRim, order + 4); Order(look.DoneRim, order + 4); Order(look.Goods, order + 5); Order(look.Done, order + 6); Order(look.Flap, order + 7);
            FactoryTrouble trouble = floor.TroubleAt(piece);
            if (piece.Kind == FactoryPieceKind.Belt)
                for (int i = 0; i < look.Rollers.Length; i++)
                {
                    float along = Mathf.Repeat((piece.Worn ? 0f : _run) + i / (float)look.Rollers.Length, 1f) - 0.5f;
                    look.Rollers[i].transform.localPosition = new Vector3(along * 0.86f, 0f, 0f);
                    Order(look.Rollers[i], order + 2);
                }
            if (look.Flap != null) look.Flap.transform.localScale = new Vector3(0.1f * (1f - 0.8f * look.FlapOpen), 0.7f, 1f);
            if (look.Arrow != null)
                look.Arrow.color = trouble == FactoryTrouble.PointsWrongWay || trouble == FactoryTrouble.Gap ? Blink(_chalk, _dark) : _chalk;
            DrawCare(floor, piece, look, left, right, order);
            DrawGoods(piece, look, running && !piece.Worn, restMs);
            DrawBar(piece, look, left, right, order);
            DrawLayers(piece, look, order);
            if (piece.Kind == FactoryPieceKind.Crank) DrawCrank(floor, piece, order);
        }

        private Color Blink(Color a, Color b) => Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(_clock * 7f));

        private void DrawGoods(FactoryPiece piece, PieceLook look, bool running, float restMs)
        {
            bool has = piece.Goods != FactoryGoods.None;
            Show(look.Goods, has);
            Show(look.GoodsRim, has);
            float done = piece.Spec.WorkMs > 0 ? Mathf.Clamp01(piece.ProgressMs / (float)piece.Spec.WorkMs) : 0f;
            if (has)
            {
                var at = new Vector3((piece.Spec.Length - 1) * 0.5f - 0.15f, 0f, 0f);
                Color colour = ColourOf(piece.Goods);
                float size = 0.5f;
                if (piece.Kind == FactoryPieceKind.Belt)
                {
                    if (running && done < 1f) done = Mathf.Clamp01((piece.ProgressMs + restMs) / piece.Spec.WorkMs);
                    int turned = ((int)piece.EnteredWay - (int)piece.Facing) & 3;
                    // Seen from the belt itself: in from the back, or in from one side and round the corner.
                    Vector3 from = turned == 1 ? new Vector3(0f, 0.5f, 0f) : turned == 3 ? new Vector3(0f, -0.5f, 0f) : new Vector3(-0.5f, 0f, 0f);
                    at = done < 0.5f ? from * (1f - done * 2f) : new Vector3(done - 0.5f, 0f, 0f);
                }
                else if (piece.Kind == FactoryPieceKind.WashTrough)
                {
                    colour = Color.Lerp(_muddy, _chalk, done);
                    if (piece.ProgressMs > 0 && piece.Post != null)
                        at += new Vector3(Mathf.Sin(_clock * 17f) * 0.09f, Mathf.Cos(_clock * 13f) * 0.05f, 0f);
                }
                else if (piece.Kind == FactoryPieceKind.PackingTable) size = 0.5f - 0.16f * done;
                look.Goods.transform.localPosition = at;
                look.Goods.transform.localScale = new Vector3(size, size, 1f);
                look.Goods.color = colour;
                look.GoodsRim.color = RimOf(colour);
            }
            Show(look.Done, piece.Finished != FactoryGoods.None);
            Show(look.DoneRim, piece.Finished != FactoryGoods.None);
            if (piece.Finished == FactoryGoods.None) return;
            look.Done.color = ColourOf(piece.Finished);
            look.DoneRim.color = RimOf(look.Done.color);
            look.Done.transform.localPosition = new Vector3(piece.Spec.Length - 0.72f, 0f, 0f);
        }

        /// <summary>How far the work at a station has come.</summary>
        private void DrawBar(FactoryPiece piece, PieceLook look, int left, int right, int order)
        {
            bool mends = look.Mending >= 0f;
            bool shown = mends || (piece.Goods != FactoryGoods.None && piece.Spec.HasStandingSquare && piece.ProgressMs > 0);
            Show(look.Bar, shown);
            Show(look.BarBack, shown);
            if (!shown) return;
            float part = mends ? look.Mending : Mathf.Clamp01(piece.ProgressMs / (float)piece.Spec.WorkMs), middle = (left + right) * 0.5f;
            look.BarBack.transform.localPosition = new Vector3(middle, 0.84f, 0f);
            look.Bar.transform.localPosition = new Vector3(middle - 0.7f * (1f - part), 0.84f, 0f);
            look.Bar.transform.localScale = new Vector3(1.4f * part, 0.14f, 1f);
            Order(look.BarBack, order + 7); Order(look.Bar, order + 8);
        }

        /// <summary>A light tray has a dark edge and a dark one a light edge, so both show on every grey.</summary>
        private Color RimOf(Color tray) => tray.grayscale > 0.45f ? _muddy : _chalk;

        private Color ColourOf(FactoryGoods goods)
            => goods == FactoryGoods.MuddyTray ? _muddy : goods == FactoryGoods.RinsedTray ? _chalk : _light;

        private void DrawLayers(FactoryPiece piece, PieceLook look, int order)
        {
            int held = piece.LayersHeld + piece.MuddyHeld + piece.RinsedHeld;
            for (int i = 0; i < look.Layers.Length; i++)
            {
                SpriteRenderer layer = look.Layers[i];
                Show(layer, i < held);
                if (i >= held) continue;
                layer.color = i < piece.MuddyHeld ? _muddy : i < piece.MuddyHeld + piece.RinsedHeld ? _chalk : _light;
                layer.transform.localPosition = new Vector3(0f, 0.02f + i * 0.18f, 0f);
                Order(layer, order + 8 + i);
            }
        }

        private void DrawCrank(FactoryFloor floor, FactoryPiece piece, int order)
        {
            float wound = piece.Spec.RunMs > 0 ? floor.WeightMs / (float)piece.Spec.RunMs : 0f;
            _weight.transform.localPosition = new Vector3(piece.At.Col + 0.5f, 0.36f + wound * 0.95f, 0f);
            Order(_wheel, order + 2); Order(_spoke, order + 3);
            // The wheel goes round with the weight: fast under the hands, slowly back again by itself.
            _spoke.transform.localEulerAngles = new Vector3(0f, 0f, -floor.WeightMs * 360f / 9000f);
            _weight.color = wound <= 0f && floor.ClipboardHolder == null ? Blink(_light, _dark) : _light;
        }

        // ---- people ----

        private void DrawPerson(FactoryFloor floor, FactoryFloor.Person person, FactoryWalker walker, int index, float seconds)
        {
            while (_people.Count <= index) _people.Add(BuildPerson());
            PersonLook look = _people[index];
            if (!look.Root.gameObject.activeSelf) look.Root.gameObject.SetActive(true);
            bool mine = person.Name == walker.Who;
            if (!ReferenceEquals(look.Name, person.Name)) { look.Name = person.Name; look.Placed = false; look.Coat.color = mine ? _chalk : person.IsMender ? _middle : _muddy; look.Rim.color = mine ? _muddy : _chalk; }
            Vector2 target = mine ? new Vector2(walker.Across, walker.Down) : FeetOf(index);
            Vector2 before = look.At;
            // Letting go in the middle of a slide sets the feet on the square at once; the eye sees them get there.
            if (!look.Placed) look.At = target;
            else if (mine) look.At = Vector2.MoveTowards(look.At, target, seconds * CatchUp);
            else look.At = target;   // it finds its own way, square by square
            bool walks = look.Placed && (look.At - before).sqrMagnitude > 0.000001f;
            look.Placed = true;
            look.Pace = walks ? look.Pace + seconds * 9f : 0f;
            FactoryPiece at = person.Post;
            bool there = mine || HasArrived(index);
            bool busy = there && person.Working && (at == null || !at.Worn) && at != null && (at.Kind == FactoryPieceKind.Crank || at.Goods != FactoryGoods.None);
            busy |= there && person.Errand == FloorErrand.Mend && person.ErrandEndsMs > 0;
            float bob = walks ? Mathf.Abs(Mathf.Sin(look.Pace)) * 0.06f : 0f, arms = busy ? Mathf.Sin(_clock * 15f) * 0.07f : 0f;
            int order = OrderAt(look.At.y - 0.5f) + 9;
            look.Root.localPosition = new Vector3(look.At.x, -look.At.y, 0f);
            Vector2 lean = person.Pushing != null && walker.Shoves && mine ? OnScreen(walker.SlideWay) * 0.12f : Vector2.zero;
            look.Coat.transform.localPosition = new Vector3(lean.x, 0.36f + bob + lean.y, 0f);
            look.Rim.transform.localPosition = look.Coat.transform.localPosition;
            look.Head.transform.localPosition = new Vector3(lean.x * 1.6f, 0.86f + bob + lean.y, 0f);
            DrawHeadShake(person, look, there, bob, order, seconds);
            Show(look.Tool, person.IsMender);
            look.Tool.transform.localPosition = new Vector3(0.3f, 0.42f + bob + arms * 1.6f + (busy ? 0.16f : 0f), 0f);
            Order(look.Tool, order + 3);
            bool loaded = person.Carrying != FactoryGoods.None;
            look.Arms.transform.localPosition = new Vector3(lean.x, (loaded ? 0.5f : 0.42f) + bob + arms + (busy ? 0.12f : 0f), 0f);
            Order(look.Shade, 7); Order(look.Rim, order); Order(look.HeadRim, order); Order(look.Coat, order + 1); Order(look.Head, order + 1);
            Order(look.Arms, order + 2); Order(look.LoadRim, order + 2); Order(look.Load, order + 3);
            Show(look.Load, loaded); Show(look.LoadRim, loaded);
            if (loaded)
            {
                look.Load.color = ColourOf(person.Carrying);
                look.LoadRim.color = RimOf(look.Load.color);
                look.Load.transform.localPosition = new Vector3(0f, 0.6f + bob, 0f);
            }
            float solid = person.Pushing != null ? SeeThrough : 1f;
            Fade(look.Coat, solid); Fade(look.Head, solid); Fade(look.Arms, solid);
            Show(look.Rim, solid >= 1f); Show(look.HeadRim, solid >= 1f);
            if (!mine) return;
            Fade(_clipboardInHand, solid);
            bool clipboard = floor.ClipboardHolder == person.Name;
            Show(_clipboardInHand, clipboard);
            Show(_clipboard, floor.ClipboardHolder == null);
            Show(_clip, floor.ClipboardHolder == null);
            if (!clipboard) return;
            _clipboardInHand.transform.localPosition = new Vector3(look.At.x + 0.3f, -look.At.y + 0.42f + bob, 0f);
            Order(_clipboardInHand, order + 4);
        }

        private static Vector2 OnScreen(Facing way)
        {
            FloorCell one = new FloorCell(0, 0).Step(way);
            return new Vector2(one.Col, -one.Row);
        }

        private PersonLook BuildPerson()
        {
            var look = new PersonLook { Root = new GameObject("Figure").transform };
            look.Root.SetParent(_root, false);
            look.Shade = Disc(look.Root, 0.6f, new Color(0f, 0f, 0f, 0.3f), 7);
            look.Shade.transform.localScale = new Vector3(0.62f, 0.26f, 1f);
            look.Coat = Box(look.Root, 0f, 0f, 0.42f, 0.66f, _light, 0);
            look.Arms = Box(look.Root, 0f, 0f, 0.6f, 0.12f, _dark, 0);
            look.Rim = Box(look.Root, 0f, 0f, 0.54f, 0.78f, _muddy, 0);
            look.Head = Disc(look.Root, 0.4f, _chalk, 0);
            look.HeadRim = Disc(look.Head.transform, 1.32f, _muddy, 0);
            look.Load = Box(look.Root, 0f, 0f, 0.66f, 0.34f, _muddy, 0);
            look.LoadRim = Box(look.Load.transform, 0f, 0f, 1.24f, 1.45f, _chalk, 0);
            look.Tool = Box(look.Root, 0f, 0f, 0.12f, 0.5f, _light, 0);
            look.Tool.transform.localEulerAngles = new Vector3(0f, 0f, -35f);
            look.NoRim = Disc(look.Root, 0.52f, _muddy, 0);
            look.NoA = Box(look.Root, 0f, 0f, 0.4f, 0.1f, _chalk, 0);
            look.NoB = Box(look.Root, 0f, 0f, 0.4f, 0.1f, _chalk, 0);
            look.Root.localScale = new Vector3(1.2f, 1.2f, 1f);
            return look;
        }

        // ---- chalk ----

        private void DrawChalk(FactoryFloor floor, FactoryWalker walker)
        {
            int used = 0, feet = 0;
            FactoryPiece held = walker.Holding, touch = floor.Find(walker.Target);
            bool clipboard = floor.ClipboardHolder == walker.Who;
            if (held != null)
            {
                bool blocked = walker.Shoves && walker.SlideLeft <= 0f && walker.ShoveAnswer != FloorAnswer.Done;
                used = Outline(held, blocked ? held.At.Step(walker.SlideWay) : held.At, !blocked, used);
            }
            else if (clipboard && touch != null)
                used = Outline(touch, touch.At, true, used);   // broken means one thing only: this push is blocked
            for (int i = used; i < _outline.Length; i++) Show(_outline[i], false);

            for (int i = 0; i < floor.PieceCount && !ArrowsShown(floor, walker) && feet + 2 <= _feet.Length; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                if (!piece.Spec.HasStandingSquare) continue;
                FloorCell stand = piece.StandingSquare;
                Color colour = _chalk;
                colour.a = floor.TroubleAt(piece) == FactoryTrouble.NoHands ? 0.55f + 0.4f * Mathf.Sin(_clock * 7f) : 0.35f;
                for (int side = -1; side <= 1; side += 2, feet++)
                {
                    Show(_feet[feet], true);
                    _feet[feet].color = colour;
                    _feet[feet].transform.localPosition = new Vector3(stand.Col + 0.5f + side * 0.13f, -(stand.Row + 0.5f), 0f);
                    _feet[feet].transform.localScale = new Vector3(0.16f, 0.3f, 1f);
                }
            }
            for (int i = feet; i < _feet.Length; i++) Show(_feet[i], false);

            // A small dot over what a press would touch while things work.
            if (clipboard) touch = null;
            FactoryFloor.Person me = floor.FindPerson(walker.Who);
            bool dot = (touch != null || walker.AtNail) && me != null && !me.Working && held == null;
            Show(_hint, dot);
            if (!dot) return;
            float hover = 0.08f * Mathf.Sin(_clock * 5f);
            FloorCell last = touch == null ? default : touch.Square(touch.Spec.Length - 1, 0);
            _hint.transform.localPosition = touch == null
                ? _clipboard.transform.localPosition + new Vector3(0f, 0.52f + hover, 0f)
                : new Vector3((touch.At.Col + last.Col) * 0.5f + 0.5f, -(touch.At.Row + last.Row) * 0.5f + 0.45f + hover, 0f);
        }

        /// <summary>Whole where the piece can go, in short strokes where it cannot.</summary>
        private int Outline(FactoryPiece piece, FloorCell at, bool whole, int used)
        {
            FloorCell z = at.Step(piece.Facing, piece.Spec.Length - 1).Step(piece.Facing.Clockwise(), piece.Spec.Depth - 1);
            float left = Mathf.Min(at.Col, z.Col) - 0.04f, right = Mathf.Max(at.Col, z.Col) + 1.04f;
            float top = -Mathf.Min(at.Row, z.Row) + 0.2f, bottom = -Mathf.Max(at.Row, z.Row) - 1.1f;
            used = Stroke(left, top, right, top, whole, used);
            used = Stroke(left, bottom, right, bottom, whole, used);
            used = Stroke(left, bottom, left, top, whole, used);
            return Stroke(right, bottom, right, top, whole, used);
        }

        private int Stroke(float x0, float y0, float x1, float y1, bool whole, int used)
        {
            const float Wide = 0.09f, Dash = 0.3f;
            float length = Mathf.Max(x1 - x0, y1 - y0);
            bool level = x1 - x0 > y1 - y0;
            int parts = whole ? 1 : Mathf.Max(2, Mathf.RoundToInt(length / Dash / 1.8f));
            for (int i = 0; i < parts && used < _outline.Length; i++, used++)
            {
                float middle = whole ? 0.5f : (i + 0.5f) / parts, size = whole ? length + Wide : Dash;
                SpriteRenderer line = _outline[used];
                Show(line, true);
                Order(line, FirstOrder * 3);
                line.transform.localPosition = new Vector3(Mathf.Lerp(x0, x1, middle), Mathf.Lerp(y0, y1, middle), 0f);
                line.transform.localScale = level ? new Vector3(size, Wide, 1f) : new Vector3(Wide, size, 1f);
            }
            return used;
        }

        // ---- plain shapes ----

        private static int OrderAt(float row) => FirstOrder + Mathf.RoundToInt(row * RowOrder);

        private static void Show(SpriteRenderer shape, bool shown)
        {
            if (shape.enabled != shown) shape.enabled = shown;
        }

        private static void Fade(SpriteRenderer shape, float solid)
        {
            Color colour = shape.color;
            if (colour.a == solid) return;
            colour.a = solid;
            shape.color = colour;
        }

        private static void Order(SpriteRenderer shape, int order)
        {
            if (shape != null && shape.sortingOrder != order) shape.sortingOrder = order;
        }

        private SpriteRenderer Make(Transform parent, Sprite sprite, Color colour, int order)
        {
            var shape = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            shape.transform.SetParent(parent, false);
            shape.gameObject.layer = OwnLayer;
            shape.sharedMaterial = _plain;
            shape.sprite = sprite;
            shape.color = colour;
            shape.sortingOrder = order;
            return shape;
        }

        private SpriteRenderer Box(Transform parent, float x, float y, float wide, float high, Color colour, int order)
        {
            SpriteRenderer shape = Make(parent, _box, colour, order);
            shape.transform.localPosition = new Vector3(x, y, 0f);
            shape.transform.localScale = new Vector3(wide, high, 1f);
            return shape;
        }

        private SpriteRenderer Disc(Transform parent, float across, Color colour, int order)
        {
            SpriteRenderer shape = Make(parent, _disc, colour, order);
            shape.transform.localScale = new Vector3(across, across, 1f);
            return shape;
        }

        private void MakeSprites()
        {
            const int Cell = 64;
            var texture = new Texture2D(Cell * 3, Cell, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[Cell * 3 * Cell];
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    float u = (x + 0.5f) / Cell, du = u - 0.5f, v = Mathf.Abs((y + 0.5f) / Cell - 0.5f);
                    bool disc = du * du + v * v < 0.235f;
                    bool arrow = (u > 0.06f && u < 0.52f && v < 0.13f) || (u >= 0.48f && u < 0.95f && v < (0.95f - u) * 0.85f);
                    int row = y * Cell * 3 + x;
                    pixels[row] = White(true);
                    pixels[row + Cell] = White(disc);
                    pixels[row + Cell * 2] = White(arrow);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _box = Sprite.Create(texture, new Rect(16, 16, 32, 32), new Vector2(0.5f, 0.5f), 32, 0, SpriteMeshType.FullRect);
            _disc = Sprite.Create(texture, new Rect(Cell, 0, Cell, Cell), new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
            _arrowhead = Sprite.Create(texture, new Rect(Cell * 2, 0, Cell, Cell), new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
            _box.name = "Box"; _disc.name = "Disc"; _arrowhead.name = "Arrow";
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _plain = new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        private static Color32 White(bool solid) => new Color32(255, 255, 255, solid ? (byte)255 : (byte)0);
    }
}
