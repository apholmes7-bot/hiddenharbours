using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// Draws a lot in plain boxes at any of the eight headings, with the camper's real pictures. It decides
    /// nothing: every frame it reads the lot, the feet and the hands and shows them.
    /// </summary>
    [Serializable]
    public sealed partial class LotPictures
    {
        private const int OwnLayer = 31, GroundOrder = 1, FirstOrder = 100, OrderStep = 12, TopOrder = 3000, NightOrder = 4000, WordOrder = 5000;
        private const float BodyHalf = 0.18f, CatchUp = 9f;

        [SerializeField] private Color _grass = new Color(0.36f, 0.46f, 0.27f), _ground = new Color(0.47f, 0.5f, 0.31f), _lane = new Color(0.6f, 0.53f, 0.4f),
            _chalk = new Color(0.97f, 0.96f, 0.92f), _ink = new Color(0.11f, 0.12f, 0.14f), _coat = new Color(0.85f, 0.72f, 0.22f), _skin = new Color(0.9f, 0.74f, 0.6f);
        [Tooltip("The camper from each of its eight sides, the first with its hitch away from the watcher; each side from door shut to door open.")]
        [SerializeField] private Sprite[] _camper = new Sprite[FloorFrame.Headings];
        [SerializeField, Min(0.01f)] private float _doorSeconds = 0.35f;
        [Tooltip("Where the middle of the camper's body stands on its squares: along, and to the side.")]
        [SerializeField] private Vector2 _camperMiddle = new Vector2(4f, 1.5f);
        [Tooltip("Half the height of the look at the door on waking, and room above and below the whole place, in metres.")]
        [SerializeField, Min(1f)] private float _halfHeightAtDoor = 2.6f;
        [SerializeField] private Vector2 _room = new Vector2(3f, 2f);
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.45f, _newsEvery = 0.4f, _newsAfter = 1.3f;
        [Tooltip("Hours a neighbour takes from the lane's end to the table.")]
        [SerializeField, Min(0.01f)] private float _walkHours = 0.4f;

        [Tooltip("The drawn pictures. Empty: the plain boxes.")]
        [SerializeField] private OwnLotArtDef _art;

        private sealed class Look
        {
            public int Id, Stage = int.MinValue;
            public Transform Root;
            public MeshRenderer Shown;
            public SpriteRenderer Picture;
            public Mesh Mesh;
            public Vector2 At;
            public float Pop, Shake, News = -1f;
            public bool Alive, Placed;
            public FloorBox Box;
        }

        private sealed class Figure
        {
            public Transform Root;
            public SpriteRenderer Shade, Coat, Arms, Head, Load, LoadTop, Tool, Back;
            public GreyWord Says;
            public float Pace;
            public Vector2 At;
            public FloorBox Box;
        }

        private readonly List<Look> _looks = new List<Look>();
        private readonly LotShape _shape = new LotShape();
        private readonly FloorDepthOrder _sorter = new FloorDepthOrder();
        private FloorBox[] _boxes = new FloorBox[64];
        private int[] _order = new int[64];
        private Transform _root;
        private Camera _camera;
        private GreyWords _writing;
        private Material _plain;
        private Sprite _box, _disc;
        private FloorFrame _frame;
        private Figure _me;
        private Figure[] _neighbours;
        private Look _ghost;
        private SpriteRenderer _night, _dot;
        private readonly SpriteRenderer[] _outline = new SpriteRenderer[4];
        private long _seen;
        private Vector3 _whole;
        private float _door, _inside, _clock, _wakes = 100f, _halfHeight = 6f;
        private int _newsCount;

        public Camera Camera => _camera;
        public FloorFrame Frame => _frame;

        internal void Open(Transform parent, Lot lot, in FloorFrame frame)
        {
            if (_box == null) MakeSprites();
            if (_root != null) { _root.gameObject.SetActive(false); UnityEngine.Object.Destroy(_root.gameObject); }
            foreach (Look old in _looks) if (old.Mesh != null) UnityEngine.Object.Destroy(old.Mesh);
            _looks.Clear();
            _frame = frame;
            _root = new GameObject("Own lot").transform;
            _root.SetParent(parent, false);
            _seen = lot.EventCount; _clock = 0f; _wakes = 100f; _newsCount = 0; _door = _inside = 0f;
            OpenCamera(parent);
            _writing = GreyWords.Open(_root, _camera);
            if (_art != null) { OpenArt(lot); LayWords(lot); return; }
            LayGround(lot);
            _me = BuildFigure(_coat);
            _neighbours = new Figure[lot.Def.Neighbours.Count];
            for (int i = 0; i < _neighbours.Length; i++) _neighbours[i] = BuildFigure(lot.Def.Neighbours[i].Coat);
            LayWords(lot);
        }

        private void OpenCamera(Transform parent)
        {
            if (_camera == null)
            {
                var eye = new GameObject("Own lot camera");
                eye.transform.SetParent(parent, false);
                _camera = eye.AddComponent<Camera>();
                _camera.orthographic = true;
                _camera.cullingMask = 1 << OwnLayer;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                eye.AddComponent<AudioListener>();
            }
            _camera.backgroundColor = _grass;
        }

        // ---- the ground ----

        private void LayGround(Lot lot)
        {
            int cols = lot.Def.Cols, rows = lot.Def.Rows;
            float half = 0.5f * Mathf.Max(Mathf.Abs(_frame.South(cols, rows)), Mathf.Abs(_frame.South(cols, -rows))) * _frame.Depth;
            _halfHeight = half + (_room.x + _room.y) * 0.5f;
            _whole = new Vector3(0f, (_room.x - _room.y) * 0.5f, -10f);
            _shape.Begin(_frame, Facing.Right, cols, rows);
            _shape.Box(-9f, rows + 0.25f, cols + 9f, rows + 1.25f, 0f, 0f, _lane);
            Bake("Lane", GroundOrder);
            _shape.Begin(_frame, Facing.Right, cols, rows);
            _shape.Box(0f, 0f, cols, rows, 0f, 0f, _ground);
            Bake("Ground", GroundOrder + 1);
            Color faint = Color.Lerp(_ground, _chalk, 0.2f);
            _shape.Begin(_frame, Facing.Right, cols, rows);
            for (int col = 0; col <= cols; col++) _shape.Box(col - 0.015f, 0f, col + 0.015f, rows, 0f, 0f, faint);
            for (int row = 0; row <= rows; row++) _shape.Box(0f, row - 0.02f, cols, row + 0.02f, 0f, 0f, faint);
            foreach (Vector2Int mark in lot.Def.DoorMarks) _shape.Box(mark.x + 0.12f, mark.y + 0.15f, mark.x + 0.88f, mark.y + 0.85f, 0f, 0f, _lane);
            Bake("Squares", GroundOrder + 2);

            // Stakes and string: the far sides behind everything, the near ones in front, with a gap at the gate.
            LotThing table = lot.First(LotKind.SellTable);
            float gate = table != null ? table.Piece.At.Col : cols;
            Fence("Far fence", cols, rows, gate, false, GroundOrder + 5);
            Fence("Near fence", cols, rows, gate, true, TopOrder - 10);

            _night = Flat(_root, _box, new Color(0.03f, 0.05f, 0.14f, 0f), NightOrder);
            _night.transform.localScale = new Vector3(60f, 40f, 1f);
            _dot = Flat(_root, _disc, _chalk, TopOrder);
            _dot.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
            for (int i = 0; i < _outline.Length; i++) _outline[i] = Flat(_root, _box, _chalk, TopOrder + 1);
            _ghost = NewLook(0);
        }

        private void Fence(string name, float cols, float rows, float gate, bool near, int order)
        {
            _shape.Begin(_frame, Facing.Right, 1, 1);
            for (int side = 0; side < 4; side++)
            {
                float outAcross = side == 0 ? -1f : side == 1 ? 1f : 0f, outDown = side == 2 ? -1f : side == 3 ? 1f : 0f;
                if (_frame.South(outAcross, outDown) > 0.01f != near) continue;
                float length = side < 2 ? rows : cols;
                for (float at = 0f; at <= length; at += 1.5f)
                {
                    if (side == 3 && at > gate - 1f && at < gate + 3f) continue;
                    float x = side == 0 ? -0.06f : side == 1 ? cols + 0.06f : at, y = side == 2 ? -0.06f : side == 3 ? rows + 0.06f : at;
                    _shape.Box(x - 0.04f, y - 0.04f, x + 0.04f, y + 0.04f, 0f, 0.42f, new Color(0.7f, 0.6f, 0.45f));
                    bool toGate = side == 3 && at + 1.5f > gate - 1f && at < gate + 3f;
                    if (at + 1.5f > length || toGate) continue;
                    if (side < 2) _shape.Box(x - 0.01f, y, x + 0.01f, y + 1.5f, 0.34f, 0.37f, _chalk);
                    else _shape.Box(x, y - 0.01f, x + 1.5f, y + 0.01f, 0.34f, 0.37f, _chalk);
                }
            }
            Bake(name, order);
        }

        private void Bake(string name, int order)
        {
            Look look = NewLook(order);
            look.Root.name = name;
            _shape.Finish(look.Mesh);
            look.Root.localPosition = World(0f, 0f);
        }

        private Look NewLook(int order)
        {
            var look = new Look { Root = new GameObject("Shape").transform, Mesh = new Mesh { hideFlags = HideFlags.DontSave } };
            look.Root.SetParent(_root, false);
            look.Root.gameObject.layer = OwnLayer;
            look.Root.gameObject.AddComponent<MeshFilter>().sharedMesh = look.Mesh;
            look.Shown = look.Root.gameObject.AddComponent<MeshRenderer>();
            look.Shown.sharedMaterial = _plain;
            look.Shown.sortingOrder = order;
            return look;
        }

        private int DoorSteps => _camper.Length / FloorFrame.Headings;

        internal Vector3 World(float across, float down, float high = 0f)
        {
            _frame.ToWorld(across, down, out float x, out float y);
            return new Vector3(x, y + high * IsoGround.HeightScale, 0f);
        }

        /// <summary>The floor point under a spot on the screen.</summary>
        public Vector2 FloorPoint(Vector2 screen)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f)) - _root.position;
            _frame.ToFloor(world.x, world.y, out float across, out float down);
            return new Vector2(across, down);
        }

        // ---- each frame ----

        /// <summary>Called when the night is over: the look starts at the door and opens onto the whole place.</summary>
        internal void Wake()
        {
            if (_wakes > 0f) _inside = _door = 1f;
            _wakes = 0f; _newsCount = 0;
        }

        internal void Draw(Lot lot, FactoryWalker walker, LotHands hands, float hour, float dark, float seconds)
        {
            _clock += seconds;
            _wakes += seconds;
            ReadEvents(lot);
            if (_art != null) { DrawArt(lot, walker, hands, hour, dark, seconds); return; }
            // The door opens under his hand, he goes in, and in the morning he comes out before it shuts.
            bool goesIn = hands.Asleep;
            _door = Mathf.MoveTowards(_door, hands.DoorHeld > 0f || hands.Asleep || _inside > 0f ? 1f : 0f, seconds / _doorSeconds);
            if (!goesIn || _door >= 1f) _inside = Mathf.MoveTowards(_inside, goesIn ? 1f : 0f, seconds / _doorSeconds);
            for (int i = 0; i < _looks.Count; i++) _looks[i].Alive = false;
            for (int i = 0; i < lot.Floor.PieceCount; i++) DrawPiece(lot, lot.Floor.PieceAt(i), walker, seconds);
            for (int i = _looks.Count - 1; i >= 0; i--)
            {
                Look look = _looks[i];
                if (look.Alive) continue;
                look.Root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(look.Mesh);
                UnityEngine.Object.Destroy(look.Root.gameObject);
                _looks.RemoveAt(i);
            }
            DrawMe(lot, walker, hands, seconds);
            for (int i = 0; i < _neighbours.Length; i++) DrawNeighbour(lot, i, hour, seconds);
            PutInOrder();
            DrawChalk(lot, walker, hands);
            DrawSky(hour, dark);
            DrawWords(lot, walker, hands, hour);
        }

        private void ReadEvents(Lot lot)
        {
            for (; _seen < lot.EventCount; _seen++)
            {
                if (!lot.TryReadEvent(_seen, out LotEvent it)) continue;
                Look look = Find(it.Thing);
                if (look == null) continue;
                switch (it.Kind)
                {
                    case LotEventKind.Stroke: look.Shake = 0.7f; break;
                    case LotEventKind.Refused: look.Shake = 1f; break;
                    case LotEventKind.Changed: look.News = _newsAfter + _newsEvery * _newsCount++; break;
                    case LotEventKind.PutDown: case LotEventKind.Salted: case LotEventKind.Mended: case LotEventKind.Sold:
                    case LotEventKind.Sown: case LotEventKind.PriceChanged: look.Pop = 0.5f; break;
                }
            }
        }

        private Look Find(int id)
        {
            if (id == 0) return null;
            for (int i = 0; i < _looks.Count; i++) if (_looks[i].Id == id) return _looks[i];
            return null;
        }

        private static void Extent(FactoryPiece piece, out int left, out int top, out int wide, out int deep)
        {
            FloorCell a = piece.At, z = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            left = Math.Min(a.Col, z.Col); top = Math.Min(a.Row, z.Row);
            wide = Math.Abs(a.Col - z.Col) + 1; deep = Math.Abs(a.Row - z.Row) + 1;
        }

        private void DrawPiece(Lot lot, FactoryPiece piece, FactoryWalker walker, float seconds)
        {
            LotThing thing = lot.Find(piece.Id);
            Extent(piece, out int left, out int top, out int wide, out int deep);
            Look look = Find(piece.Id);
            if (look == null)
            {
                look = NewLook(FirstOrder);
                look.Id = piece.Id; look.At = new Vector2(left, top);
                look.Pop = lot.Built > 0 ? 1f : 0f;
                look.Root.name = piece.Spec.Id;
                if (thing != null && thing.Kind == LotKind.Camper) look.Picture = Flat(look.Root, _camper[_frame.PictureFor(piece.Facing) * DoorSteps], Color.white, FirstOrder);
                _looks.Add(look);
            }
            look.Alive = true;
            var home = new Vector2(left, top);
            if (piece.Pusher == walker.Who && walker.SlideLeft > 0f)
            {
                FloorCell one = new FloorCell(0, 0).Step(walker.SlideWay);
                look.At = home - new Vector2(one.Col, one.Row) * walker.SlideLeft;
            }
            else look.At = Vector2.MoveTowards(look.At, home, seconds * CatchUp);
            look.Box = new FloorBox(look.At.x, look.At.y, look.At.x + wide, look.At.y + deep);

            if (look.Picture == null)
            {
                int stage = thing != null ? LotLooks.Stage(lot, thing) : LotLooks.Stage(piece);
                if (stage != look.Stage)
                {
                    look.Stage = stage;
                    _shape.Begin(_frame, piece.Facing, piece.Spec.Length, piece.Spec.Depth);
                    if (thing != null) LotLooks.Draw(_shape, lot, thing);
                    else LotLooks.Draw(_shape, piece);
                    _shape.Finish(look.Mesh);
                }
            }
            else
            {
                look.Picture.transform.localPosition = World(look.At.x + _camperMiddle.x, look.At.y + _camperMiddle.y) - World(look.At.x, look.At.y);
                Sprite shows = _camper[_frame.PictureFor(piece.Facing) * DoorSteps + Mathf.RoundToInt(_door * (DoorSteps - 1))];
                if (!ReferenceEquals(look.Picture.sprite, shows)) look.Picture.sprite = shows;
            }

            if (look.News >= 0f && _wakes >= look.News && _wakes < 60f) { look.News = -1f; look.Pop = 1f; NewsShown?.Invoke(piece.Id); }
            look.Pop = Mathf.Max(0f, look.Pop - seconds / _popSeconds);
            look.Shake = Mathf.Max(0f, look.Shake - seconds / 0.25f);
            float hop = Mathf.Sin(look.Pop * Mathf.PI) * 0.22f + (piece.Pusher != null ? 0.05f : 0f);
            look.Root.localPosition = World(look.At.x, look.At.y, hop) + new Vector3(Mathf.Sin(look.Shake * 24f) * 0.06f * look.Shake, 0f, 0f);
        }

        /// <summary>Told when a thing the night has changed gives its little hop.</summary>
        internal Action<int> NewsShown { get; set; }

        private void PutInOrder()
        {
            int count = _looks.Count + 1 + _neighbours.Length;
            if (_boxes.Length < count) { Array.Resize(ref _boxes, count * 2); Array.Resize(ref _order, count * 2); }
            for (int i = 0; i < _looks.Count; i++) _boxes[i] = _looks[i].Box;
            _boxes[_looks.Count] = _me.Box;
            for (int i = 0; i < _neighbours.Length; i++) _boxes[_looks.Count + 1 + i] = _neighbours[i].Box;
            _sorter.Sort(_boxes, count, _frame, _order);
            for (int place = 0; place < count; place++)
            {
                int which = _order[place], order = FirstOrder + place * OrderStep;
                if (which >= _looks.Count) { SetOrder(which == _looks.Count ? _me : _neighbours[which - _looks.Count - 1], order); continue; }
                Look look = _looks[which];
                if (look.Shown.sortingOrder != order) look.Shown.sortingOrder = order;
                if (look.Picture != null && look.Picture.sortingOrder != order) look.Picture.sortingOrder = order;
            }
        }

        private void DrawSky(float hour, float dark)
        {
            // First light, full day, and the dark coming on; then the caller's own dark for going to sleep.
            float early = Mathf.Clamp01((7.5f - hour) / 1.5f) * 0.28f, late = Mathf.Clamp01((hour - 18.5f) / 3.5f) * 0.55f;
            Color sky = _night.color;
            sky.a = Mathf.Clamp01(Mathf.Max(Mathf.Max(early, late), dark));
            _night.color = sky;
            _writing.Night = sky.a;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_wakes - 0.5f) / 1.4f));
            _camera.orthographicSize = Mathf.Lerp(_halfHeightAtDoor, _halfHeight, open);
            Vector3 door = _doorstep; door.z = -10f;
            _camera.transform.localPosition = Vector3.Lerp(door, _whole, open);
            float scale = _camera.orthographicSize / _halfHeight;
            _words.localScale = new Vector3(scale, scale, 1f);
            _words.localPosition = _camera.transform.localPosition + new Vector3(0f, 0f, 10f);
        }

        // ---- chalk ----

        private void DrawChalk(Lot lot, FactoryWalker walker, LotHands hands)
        {
            bool clipboard = lot.Floor.ClipboardHolder == walker.Who;
            FactoryPiece held = walker.Holding, touch = lot.Floor.Find(walker.Target);
            bool ghost = hands.Chosen != null || hands.Sets != null && !hands.Touched;
            _ghost.Root.gameObject.SetActive(ghost);
            if (ghost)
            {
                LotPieceDef def = hands.Chosen != null ? hands.Chosen : hands.Sets;
                bool fits = hands.Chosen == null || hands.ChosenAnswer == LotAct.None;
                int stage = def.Id.GetHashCode() * 31 + (int)hands.ChosenFacing * 2 + (fits ? 1 : 0);
                if (stage != _ghost.Stage)
                {
                    _ghost.Stage = stage;
                    _shape.Begin(_frame, hands.ChosenFacing, def.Length, def.Depth);
                    Color colour = fits ? _chalk : _ink;
                    colour.a = 0.45f;
                    _shape.Box(0.05f, 0.05f, def.Length - 0.05f, def.Depth - 0.05f, 0f, 0.5f, colour);
                    _shape.Finish(_ghost.Mesh);
                    _ghost.Shown.sortingOrder = TopOrder - 1;
                }
                FloorCell z = hands.ChosenAt.Step(hands.ChosenFacing, def.Length - 1).Step(hands.ChosenFacing.Clockwise(), def.Depth - 1);
                int left = Math.Min(z.Col, hands.ChosenAt.Col), top = Math.Min(z.Row, hands.ChosenAt.Row);
                _ghost.Root.localPosition = World(left, top);
                Outline(left, top, Math.Max(z.Col, hands.ChosenAt.Col) + 1, Math.Max(z.Row, hands.ChosenAt.Row) + 1, fits);
            }
            else if (held != null)
            {
                bool blocked = walker.Shoves && walker.SlideLeft <= 0f && walker.ShoveAnswer != FloorAnswer.Done;
                Extent(held, out int left, out int top, out int wide, out int deep);
                Outline(left, top, left + wide, top + deep, !blocked);
            }
            else if (clipboard && touch != null)
            {
                Extent(touch, out int left, out int top, out int wide, out int deep);
                Outline(left, top, left + wide, top + deep, true);
            }
            else for (int i = 0; i < 4; i++) Show(_outline[i], false);

            bool dot = !clipboard && !hands.Busy && (walker.AtNail || touch != null);
            Show(_dot, dot);
            if (!dot) return;
            float hover = 1.45f + 0.08f * Mathf.Sin(_clock * 5f);
            if (walker.AtNail) _dot.transform.localPosition = World(lot.Def.Nail.x + 0.5f, lot.Def.Nail.y + 1f, hover + 0.55f);
            else if (lot.Find(touch.Id)?.Kind == LotKind.Camper) _dot.transform.localPosition = World(lot.Def.Doorstep.x + 0.1f, lot.Def.Doorstep.y, hover + 1.1f);
            else
            {
                Extent(touch, out int left, out int top, out int wide, out int deep);
                _dot.transform.localPosition = World(left + wide * 0.5f, top + deep * 0.5f, hover);
            }
        }

        private void Outline(float left, float top, float right, float bottom, bool good)
        {
            Stroke(0, left, top, right, top, good); Stroke(1, right, top, right, bottom, good);
            Stroke(2, right, bottom, left, bottom, good); Stroke(3, left, bottom, left, top, good);
        }

        private void Stroke(int which, float a0, float d0, float a1, float d1, bool good)
        {
            Vector3 from = World(a0, d0), to = World(a1, d1), along = to - from;
            SpriteRenderer line = _outline[which];
            Show(line, true);
            // A no is shorter and thinner as well as darker: colour is never the only sign.
            line.color = good ? _chalk : _ink;
            line.transform.localPosition = (from + to) * 0.5f;
            line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(good ? along.magnitude + 0.06f : along.magnitude * 0.55f, good ? 0.08f : 0.05f, 1f);
        }

        // ---- plain shapes ----

        private static void Show(Renderer shape, bool shown)
        {
            if (shape.enabled != shown) shape.enabled = shown;
        }

        private SpriteRenderer Flat(Transform parent, Sprite sprite, Color colour, int order)
        {
            var shape = new GameObject(sprite != null ? sprite.name : "Nothing").AddComponent<SpriteRenderer>();
            shape.transform.SetParent(parent, false);
            shape.gameObject.layer = OwnLayer;
            shape.sharedMaterial = _plain;
            shape.sprite = sprite;
            shape.color = colour;
            shape.sortingOrder = order;
            return shape;
        }

        private void MakeSprites()
        {
            const int Cell = 64;
            var texture = new Texture2D(Cell * 2, Cell, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[Cell * 2 * Cell];
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    float u = (x + 0.5f) / Cell - 0.5f, v = (y + 0.5f) / Cell - 0.5f;
                    pixels[y * Cell * 2 + x] = new Color32(255, 255, 255, 255);
                    pixels[y * Cell * 2 + x + Cell] = new Color32(255, 255, 255, u * u + v * v < 0.235f ? (byte)255 : (byte)0);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _box = Sprite.Create(texture, new Rect(16, 16, 32, 32), new Vector2(0.5f, 0.5f), 32, 0, SpriteMeshType.FullRect);
            _disc = Sprite.Create(texture, new Rect(Cell, 0, Cell, Cell), new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
            _box.name = "Box"; _disc.name = "Disc";
            _plain = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        }
    }
}
