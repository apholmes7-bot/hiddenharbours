using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The same lot in its drawn pictures. The rules are read exactly as the plain boxes read them. Everything
    /// stands on whole art pixels and the window shows each of them as a whole number of its own.
    /// </summary>
    public sealed partial class LotPictures
    {
        private const float Pixel = 1f / 32f, ArtHalfHeight = 5.625f;
        private const int ArtLines = 360, FlatOrder = 10, StringOrder = 20, MarkOrder = TopOrder, GhostOrder = TopOrder + 2, MostPools = 8, MostWay = 24;

        private static readonly int HourId = Shader.PropertyToID("_LotHour"), LampsId = Shader.PropertyToID("_LotLamps"),
            PoolsId = Shader.PropertyToID("_LotPools"), PoolCountId = Shader.PropertyToID("_LotPoolCount"),
            ShinesId = Shader.PropertyToID("_Shines"), GhostId = Shader.PropertyToID("_Ghost"), PivotId = Shader.PropertyToID("_Pivot");

        private Material _things, _groundLook;
        private MaterialPropertyBlock _own;
        private readonly Vector4[] _pools = new Vector4[MostPools];
        private int _poolCount;
        private float _lamps;
        private SpriteRenderer _ghostPicture, _ghostStand;
        private SpriteRenderer[] _marks;
        private Texture2D _dots;
        private Sprite _arrow, _shade;

        /// <summary>Lamps as far as they are lit now, for whoever wants to check the evening.</summary>
        public float LampsLit => _lamps;
        public bool IsDrawn => _art != null;

        private static Vector3 Snap(Vector3 at) => new Vector3(Mathf.Round(at.x / Pixel) * Pixel, Mathf.Round(at.y / Pixel) * Pixel, at.z);

        /// <summary>On whole pixels, and a hair nearer the lower it stands, so grass covers grass the right way.</summary>
        private Vector3 Place(float across, float down, float high = 0f)
        {
            Vector3 at = World(across, down);
            float near = at.y * 0.01f;
            at.y += high * IsoGround.HeightScale;
            at = Snap(at);
            at.z = near;
            return at;
        }

        /// <summary>Metres to the right of a piece and away behind it, as it faces the watcher, turned the way it stands.</summary>
        private static Vector2 Turned(Facing facing, float right, float away)
        {
            Vector2 at = new Vector2(right, -away);
            for (int i = 0; i < (int)facing; i++) at = new Vector2(-at.y, at.x);
            return at;
        }

        private int CellFor(Facing facing) => (_frame.PictureFor(facing) + 2) % FloorFrame.Headings;

        private SpriteRenderer Drawn(Transform parent, Sprite picture, int order)
        {
            SpriteRenderer it = Flat(parent, picture, Color.white, order);
            it.sharedMaterial = _things;
            return it;
        }

        private void OpenArt(Lot lot)
        {
            if (_things == null)
            {
                _things = new Material(_art.Things) { hideFlags = HideFlags.DontSave };
                _groundLook = new Material(_art.Ground) { hideFlags = HideFlags.DontSave };
                _own = new MaterialPropertyBlock();
                MakePixels();
            }
            _halfHeight = ArtHalfHeight;
            _whole = new Vector3(0f, 0f, -10f);
            MeasureTheView(lot);
            LayArtGround(lot);
            OpenGrass(lot);
            LayString(lot);
            OpenPeople(lot);
            _night = Flat(_root, _box, new Color(0.03f, 0.05f, 0.14f, 0f), NightOrder);
            _night.transform.localScale = new Vector3(60f, 40f, 1f);
            _dot = Drawn(_root, _arrow, TopOrder + 3);
            _marks = new SpriteRenderer[lot.Def.Cols * lot.Def.Rows];
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = Drawn(_root, null, MarkOrder);
                _marks[i].enabled = false;
                _marks[i].transform.localPosition = Place(i % lot.Def.Cols + 0.5f, i / lot.Def.Cols + 0.5f);
            }
            _ghostPicture = Drawn(_root, null, GhostOrder);
            _ghostStand = Drawn(_root, null, MarkOrder);
            _ghostPicture.enabled = _ghostStand.enabled = false;
        }

        private void MakePixels()
        {
            // Two little pictures in hard pixels: the arrow over what a press would touch, and the shade under feet.
            const int Wide = 24, High = 10, ArrowWide = 7;
            _dots = new Texture2D(Wide + ArrowWide + 1, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[(Wide + ArrowWide + 1) * High];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide + ArrowWide + 1; x++)
                {
                    int at = y * (Wide + ArrowWide + 1) + x;
                    if (x < Wide)
                    {
                        float u = (x + 0.5f - Wide * 0.5f) / (Wide * 0.42f), v = (y + 0.5f - High * 0.5f) / (High * 0.46f);
                        if (u * u + v * v < 1f) pixels[at] = new Color32(16, 24, 20, 90);
                    }
                    else if (x > Wide && y < 6)
                    {
                        int off = Mathf.Abs(x - Wide - 1 - ArrowWide / 2);
                        if (y >= off + 1 && y < 5) pixels[at] = new Color32(196, 236, 246, 255);
                        else if (y >= off && y < 6) pixels[at] = new Color32(30, 62, 78, 255);
                    }
                }
            _dots.SetPixels32(pixels);
            _dots.Apply(false, true);
            _shade = Sprite.Create(_dots, new Rect(0, 0, Wide, High), new Vector2(0.5f, 0.5f), 32, 0, SpriteMeshType.FullRect);
            _arrow = Sprite.Create(_dots, new Rect(Wide + 1, 0, ArrowWide, 6), new Vector2(3f / ArrowWide, 0f), 32, 0, SpriteMeshType.FullRect);
            _shade.name = "Shade"; _arrow.name = "Arrow";
            MakeTheClipboard();
        }

        private Texture2D _boardDots;
        private Sprite _boardPicture;

        /// <summary>A board with a clip and a sheet with four lines on it, nine by twelve.</summary>
        private void MakeTheClipboard()
        {
            const int Wide = 9, High = 12;
            Color32 wood = new Color32(133, 94, 58, 255), paper = new Color32(236, 230, 208, 255), line = new Color32(140, 146, 140, 255), clip = new Color32(84, 92, 96, 255);
            var pixels = new Color32[Wide * High];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    bool sheet = x > 0 && x < Wide - 1 && y > 0 && y < High - 1;
                    pixels[y * Wide + x] = !sheet ? wood : x > 1 && x < Wide - 2 && y % 2 == 0 && y < High - 3 ? line : paper;
                    if (y >= High - 2 && x >= 3 && x <= 5) pixels[y * Wide + x] = clip;
                }
            _boardDots = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            _boardDots.SetPixels32(pixels);
            _boardDots.Apply(false, true);
            _boardPicture = Sprite.Create(_boardDots, new Rect(0, 0, Wide, High), new Vector2(4f / Wide, 0.5f), 32, 0, SpriteMeshType.FullRect);
            _boardPicture.name = "Clipboard";
        }

        private void LayArtGround(Lot lot)
        {
            Look ground = NewLook(GroundOrder);
            ground.Root.name = "Ground";
            ground.Mesh.vertices = new[] { new Vector3(-16f, -10f), new Vector3(-16f, 10f), new Vector3(16f, 10f), new Vector3(16f, -10f) };
            ground.Mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            ground.Mesh.RecalculateBounds();
            ground.Shown.sharedMaterial = _groundLook;
            _frame.ToFloor(0f, 0f, out float a0, out float d0);
            _frame.ToFloor(1f, 0f, out float ax, out float dx);
            _frame.ToFloor(0f, 1f, out float ay, out float dy);
            _groundLook.SetTexture("_MainTex", _art.GroundPicture);
            _groundLook.SetTexture("_PathTex", _art.PathPicture);
            _groundLook.SetFloat("_Metres", _art.GroundMetres);
            _groundLook.SetFloat("_PathHalf", _art.PathHalfWidth);
            _groundLook.SetFloat("_LaneHalf", _art.LaneHalfWidth);
            _groundLook.SetFloat("_LaneDown", lot.Def.Rows + _art.LaneBelow);
            _groundLook.SetVector("_FloorX", new Vector4(ax - a0, ay - a0, a0, 0f));
            _groundLook.SetVector("_FloorY", new Vector4(dx - d0, dy - d0, d0, 0f));
            _groundLook.SetVector("_Origin", _root.position);
            var way = new Vector4[MostWay];
            int count = Mathf.Min(lot.Def.Trodden.Count, MostWay - 1);
            for (int i = 0; i < count; i++) way[i] = new Vector4(lot.Def.Trodden[i].x + 0.5f, lot.Def.Trodden[i].y + 0.5f, 0f, 0f);
            if (count > 0) { way[count] = new Vector4(way[count - 1].x, lot.Def.Rows + _art.LaneBelow, 0f, 0f); count++; }
            _groundLook.SetVectorArray("_Way", way);
            _groundLook.SetFloat("_WayCount", count);
        }

        // ---- each frame ----

        private void DrawArt(Lot lot, FactoryWalker walker, LotHands hands, float hour, float dark, float seconds)
        {
            SetTheHour(hour);
            _poolCount = 0;
            for (int i = 0; i < _looks.Count; i++) _looks[i].Alive = false;
            for (int i = 0; i < lot.Floor.PieceCount; i++) DrawArtPiece(lot, lot.Floor.PieceAt(i), walker, seconds);
            for (int i = _looks.Count - 1; i >= 0; i--)
            {
                Look look = _looks[i];
                if (look.Alive) continue;
                look.Root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(look.Mesh);
                UnityEngine.Object.Destroy(look.Root.gameObject);
                _looks.RemoveAt(i);
            }
            DrawGrass(lot);
            DrawMeInArt(lot, walker, hands, dark, seconds);
            for (int i = 0; i < _artNeighbours.Length; i++) DrawArtNeighbour(lot, i, hour, seconds);
            DrawHens(lot);
            PutArtInOrder();
            DrawMarks(lot, walker, hands);
            Color sky = _night.color;
            sky.a = Mathf.Clamp01(dark);
            _night.color = sky;
            _writing.Night = sky.a;
            Shader.SetGlobalVectorArray(PoolsId, _pools);
            Shader.SetGlobalFloat(PoolCountId, _poolCount);
            Follow(walker, seconds);
            FitTheCamera();
            DrawWords(lot, walker, hands, hour);
        }

        private float _viewLow, _viewHigh;

        /// <summary>How low and how high the picture reaches: the lane before the lot, and the camper's roof under the upper line of words.</summary>
        private void MeasureTheView(Lot lot)
        {
            const float Roof = 3.2f, Before = 0.8f;
            _viewLow = float.MaxValue; _viewHigh = float.MinValue;
            LotThing camper = lot.First(LotKind.Camper);
            for (int i = 0; i < 4; i++)
            {
                float across = i % 2 * lot.Def.Cols, down = i / 2 * lot.Def.Rows;
                _viewLow = Mathf.Min(_viewLow, Place(across, down).y - Before);
                _viewHigh = Mathf.Max(_viewHigh, Place(across, down).y);
                if (camper == null) continue;
                Extent(camper.Piece, out int left, out int top, out int wide, out int deep);
                _viewHigh = Mathf.Max(_viewHigh, Place(left + i % 2 * wide, top + i / 2 * deep, Roof).y - 0.4f);
            }
        }

        /// <summary>Up and down with the player where the lot is higher than the screen; it stands still where all of it fits.</summary>
        private void Follow(FactoryWalker walker, float seconds)
        {
            const float Words = 0.95f, Quickly = 4f;
            float half = _camera.orthographicSize, low = _viewLow + half - Words, high = _viewHigh - half + Words;
            float to = low >= high ? (low + high) * 0.5f : Mathf.Clamp(Place(walker.Across, walker.Down).y, low, high);
            _whole.y = seconds <= 0f ? to : Mathf.Lerp(_whole.y, to, 1f - Mathf.Exp(-Quickly * seconds));
        }

        private void FitTheCamera()
        {
            if (_art == null) return;
            int zoom = Mathf.Max(1, _camera.pixelHeight / ArtLines);
            _camera.orthographicSize = _camera.pixelHeight / (64f * zoom);
            // Slid by whole pixels of the screen, so that nothing drawn swims.
            float dot = 1f / (32f * zoom);
            _camera.transform.localPosition = new Vector3(_whole.x, Mathf.Round(_whole.y / dot) * dot, _whole.z);
            float scale = _camera.orthographicSize / _halfHeight;
            _words.localScale = new Vector3(scale, scale, 1f);
            _words.localPosition = new Vector3(_whole.x, _camera.transform.localPosition.y, 0f);
        }

        private void SetTheHour(float hour)
        {
            List<OwnLotArtDef.Hour> hours = _art.Hours;
            Vector3 light = Vector3.one;
            _lamps = 0f;
            for (int i = 0; i < hours.Count; i++)
            {
                if (hour < hours[i].At && i > 0)
                {
                    float part = Mathf.InverseLerp(hours[i - 1].At, hours[i].At, hour);
                    light = Vector3.Lerp(hours[i - 1].Light, hours[i].Light, part);
                    _lamps = Mathf.Lerp(hours[i - 1].Lamps, hours[i].Lamps, part);
                    break;
                }
                light = hours[i].Light; _lamps = hours[i].Lamps;
                if (hour < hours[i].At) break;
            }
            Shader.SetGlobalVector(HourId, light);
            Shader.SetGlobalFloat(LampsId, _lamps);
        }

        private void AddPool(Vector3 at, float reach, float strength)
        {
            if (_poolCount < MostPools) _pools[_poolCount++] = new Vector4(at.x + _root.position.x, at.y + _root.position.y, reach, strength);
        }

        // ---- marks on the squares, and the piece in hand ----

        private void DrawMarks(Lot lot, FactoryWalker walker, LotHands hands)
        {
            bool clipboard = lot.Floor.ClipboardHolder == walker.Who;
            LotPieceDef chosen = hands.Chosen;
            FactoryPiece held = walker.Holding;
            int cell = CellFor(Facing.Right), cols = lot.Def.Cols;
            bool blocked = held != null && walker.Shoves && walker.SlideLeft <= 0f && walker.ShoveAnswer != FloorAnswer.Done;
            var feet = new FloorCell((int)Math.Floor(walker.Across), (int)Math.Floor(walker.Down));
            for (int i = 0; i < _marks.Length; i++)
            {
                var at = new FloorCell(i % cols, i / cols);
                Sprite mark = null;
                int order = MarkOrder;
                if (chosen != null && Covers(chosen, hands.ChosenAt, hands.ChosenFacing, at))
                {
                    bool no = lot.SquareAnswer(at, feet) != LotAct.None;
                    mark = no ? _art.No[cell] : hands.ChosenAnswer == LotAct.None ? _art.Fits[cell] : _art.Free[cell];
                    if (no) order = GhostOrder + 1;
                }
                else if (held != null && held.Covers(at)) mark = blocked ? _art.No[cell] : _art.Fits[cell];
                else if (clipboard) mark = _art.Free[cell];
                Show(_marks[i], mark != null);
                if (mark == null) continue;
                if (!ReferenceEquals(_marks[i].sprite, mark)) _marks[i].sprite = mark;
                if (_marks[i].sortingOrder != order) _marks[i].sortingOrder = order;
            }

            Show(_ghostPicture, chosen != null);
            bool stands = false;
            if (chosen != null)
            {
                Vector2 middle = MiddleOf(chosen, hands.ChosenAt, hands.ChosenFacing);
                _ghostPicture.sprite = chosen.Picture.States[0].Cell(CellFor(hands.ChosenFacing));
                _ghostPicture.transform.localPosition = Place(middle.x, middle.y);
                _ghostPicture.GetPropertyBlock(_own);
                _own.SetFloat(GhostId, hands.ChosenAnswer == LotAct.None ? 1f : 2f);
                _own.SetVector(PivotId, _ghostPicture.transform.position);
                _ghostPicture.SetPropertyBlock(_own);
                foreach (FreeSquare free in chosen.Needs.Free)
                {
                    if (free.Use != FreeUse.Work) continue;
                    FloorCell on = FactoryPiece.SquareFrom(hands.ChosenAt, hands.ChosenFacing, free.Along, free.Side);
                    _ghostStand.sprite = _art.Stand[(_frame.PictureFor(hands.ChosenFacing) + 2 * (int)free.Looks + 4) % FloorFrame.Headings];
                    _ghostStand.transform.localPosition = Place(on.Col + 0.5f, on.Row + 0.5f);
                    stands = true;
                    break;
                }
            }
            Show(_ghostStand, stands);

            bool dot = !clipboard && !hands.Busy && (walker.AtNail || hands.Offers != LotAct.None && (hands.OnGround || walker.Target != 0));
            Show(_dot, dot);
            if (!dot) return;
            float hover = Mathf.Sin(_clock * 5f) > 0f ? Pixel * 2f : 0f;
            if (walker.AtNail) _dot.transform.localPosition = Place(lot.Def.Nail.x + 0.5f, lot.Def.Nail.y + 1f, 1.75f + hover);
            else if (hands.OnGround) _dot.transform.localPosition = Place(hands.Ground.Col + 0.5f, hands.Ground.Row + 0.5f, 0.75f + hover);
            else if (hands.Offers == LotAct.Sleep) _dot.transform.localPosition = Place(lot.Def.Doorstep.x + 0.5f, lot.Def.Doorstep.y, 2.4f + hover);
            else
            {
                Look touch = Find(walker.Target);
                if (touch == null || touch.Picture == null || touch.Picture.sprite == null) { Show(_dot, false); return; }
                Vector3 at = touch.Root.localPosition;
                float top = Mathf.Min(touch.Picture.sprite.bounds.max.y, 1.6f);
                _dot.transform.localPosition = Snap(new Vector3(at.x, at.y + top + 0.1f + hover, 0f));
            }
        }

        internal static bool Covers(LotPieceDef def, FloorCell at, Facing facing, FloorCell cell)
        {
            for (int along = 0; along < def.Length; along++)
                for (int side = 0; side < def.Depth; side++)
                    if (FactoryPiece.SquareFrom(at, facing, along, side).Equals(cell)) return true;
            return false;
        }

        internal static Vector2 MiddleOf(LotPieceDef def, FloorCell at, Facing facing)
        {
            FloorCell z = FactoryPiece.SquareFrom(at, facing, def.Length - 1, def.Depth - 1);
            return new Vector2((at.Col + z.Col + 1) * 0.5f, (at.Row + z.Row + 1) * 0.5f);
        }
    }
}
