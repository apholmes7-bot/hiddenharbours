using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>The lot drawn in the world: the game's own light and its own sorting, each thing at the depth of its middle.</summary>
    public sealed partial class LotHere
    {
        private const float Pixel = 1f / 32f;
        private const int FlatOrder = SortingBands.DecorFloor, MarkOrder = SortingBands.ContactShade;

        private sealed class Look
        {
            public SpriteRenderer Shown;
            public BoxCollider2D Solid;
            public Vector2 At;
            public bool Alive;
        }

        private sealed class Hen { public SpriteRenderer Shown; public int Way; }

        private readonly Dictionary<int, Look> _looks = new Dictionary<int, Look>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<SpriteRenderer> _patches = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _string = new List<SpriteRenderer>();
        private SpriteRenderer[] _flats, _clumps, _marks;
        private long[] _grassShown;
        private SpriteRenderer _ghost, _ghostStand, _boardShown;
        private Hen[] _hens;
        private static readonly int SunHigh = Shader.PropertyToID("_SunElevation"), SunStrong = Shader.PropertyToID("_ShadowStrength");
        private float _sunOnGrass = -1f;
        private float _hensFor;   // how long they have been walking about
        private Texture2D _boardDots;
        private Sprite _boardPicture;

        public int ThingsDrawn => _looks.Count;
        public SpriteRenderer PictureOf(int id) => _looks.TryGetValue(id, out Look look) ? look.Shown : null;
        public bool SquaresShown => _marks != null && _marks[0].enabled;
        public bool GhostShown => _ghost != null && _ghost.enabled;

        private static int OrderAt(float y) => Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - y * SortingBands.OrdersPerMetre), SortingBands.DecorFloor, SortingBands.DecorCeiling);

        private Vector3 Stand(float across, float down, float high = 0f)
        {
            Vector2 at = ToWorld(across, down);
            return new Vector3(Mathf.Round(at.x / Pixel) * Pixel, Mathf.Round((at.y + high * IsoGround.HeightScale) / Pixel) * Pixel, 0f);
        }

        private int CellFor(Facing facing) => (_frame.PictureFor(facing) + 2) % FloorFrame.Headings;

        private SpriteRenderer New(string what, Sprite picture, Vector3 at, int order)
        {
            var go = new GameObject(what);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var it = go.AddComponent<SpriteRenderer>();
            it.sprite = picture;
            it.sortingOrder = order;
            return it;
        }

        private static void Show(SpriteRenderer it, bool shown) { if (it.enabled != shown) it.enabled = shown; }

        // ---- laid out once ----

        private void OpenView()
        {
            OwnLotArtDef art = Place.Art;
            int cols = Lot.Def.Cols, rows = Lot.Def.Rows, all = cols * rows;
            _flats = new SpriteRenderer[all]; _clumps = new SpriteRenderer[all * 2]; _marks = new SpriteRenderer[all];
            _grassShown = new long[all];
            for (int i = 0; i < all; i++)
            {
                int col = i % cols, row = i / cols;
                Vector3 middle = Stand(col + 0.5f, row + 0.5f);
                _grassShown[i] = -1;
                int strewn = LotGrass.Mixed(col + 31, row + 17);   // every square a little off its middle, so that no rows show
                _flats[i] = New("Ground", null, middle + new Vector3((strewn % 13 - 6) * Pixel, (strewn / 13 % 9 - 4) * Pixel), FlatOrder);
                _flats[i].flipX = (strewn >> 9 & 1) != 0;
                _marks[i] = New("Square", art.Free[CellFor(Facing.Right)], middle, MarkOrder);
                _marks[i].enabled = false;
                for (int k = 0; k < 2; k++)
                {
                    int mixed = LotGrass.Mixed(col, row);
                    float aside = (mixed >> (k * 5 + 4)) % 9 - 4 + (k == 0 ? -5 : 6), up = (mixed >> (k * 5 + 12)) % 5 - 2 + (k == 0 ? 5 : -5);
                    Vector3 at = middle + new Vector3(aside * Pixel, up * Pixel);
                    _clumps[i * 2 + k] = New("Grass", null, at, OrderAt(at.y));
                }
            }
            LayString(art);
            _ghost = New("Ghost", null, Vector3.zero, MarkOrder);
            _ghostStand = New("Where he stands", null, Vector3.zero, MarkOrder);
            _ghost.enabled = _ghostStand.enabled = false;
            _boardShown = New("Clipboard", BoardPicture, Stand(Lot.Def.Nail.x + 0.5f, Lot.Def.Nail.y + 1f, Place.NailHigh),
                OrderAt(ToWorld(0f, Lot.Def.Nail.y + 1f).y));
            _hens = new Hen[art.Hens.Count];
            for (int i = 0; i < _hens.Length; i++) _hens[i] = new Hen { Shown = New("Hen", null, Vector3.zero, FlatOrder) };
        }

        private void CloseView()
        {
            if (_boardPicture != null) Destroy(_boardPicture);
            if (_boardDots != null) Destroy(_boardDots);
        }

        // Stakes and string round the ground, shown with the squares.
        private void LayString(OwnLotArtDef art)
        {
            const float Out = 0.12f;
            int cols = Lot.Def.Cols, rows = Lot.Def.Rows;
            void Lay(Sprite picture, float across, float down) { Vector3 at = Stand(across, down); _string.Add(New("String", picture, at, OrderAt(at.y))); }
            bool Gap(int col)
            {
                foreach (Vector2Int trodden in Lot.Def.Trodden) if (trodden.y == rows - 1 && trodden.x == col) return true;
                return false;
            }
            for (int col = 0; col < cols; col++)
            {
                if (Gap(col)) continue;
                bool toRight = col + 1 < cols && Gap(col + 1), toLeft = col > 0 && Gap(col - 1);
                Lay(toRight ? art.End[CellFor(Facing.Right)] : toLeft ? art.End[CellFor(Facing.Left)] : (col % 3 == 1 ? art.Stake : art.String)[CellFor(Facing.Right)], col + 0.5f, rows + Out);
            }
            for (int row = 0; row < rows; row++)
            {
                Sprite side = (row % 3 == 1 ? art.Stake : art.String)[CellFor(Facing.Down)];
                Lay(side, -Out, row + 0.5f);
                Lay(side, cols + Out, row + 0.5f);
            }
            Lay(art.Corner[CellFor(Facing.Right)], -Out, rows + Out);
            Lay(art.Corner[CellFor(Facing.Up)], cols + Out, rows + Out);
            foreach (SpriteRenderer it in _string) it.enabled = false;
        }

        private Sprite BoardPicture
        {
            get
            {
                if (_boardPicture != null) return _boardPicture;
                const int Wide = 9, High = 12;
                Color32 wood = new Color32(133, 94, 58, 255), paper = new Color32(236, 230, 208, 255), line = new Color32(140, 146, 140, 255), clip = new Color32(84, 92, 96, 255);
                var pixels = new Color32[Wide * High];
                for (int y = 0; y < High; y++)
                    for (int x = 0; x < Wide; x++)
                    {
                        bool sheet = x > 0 && x < Wide - 1 && y > 0 && y < High - 1;
                        pixels[y * Wide + x] = y >= High - 2 && x >= 3 && x <= 5 ? clip : !sheet ? wood : x > 1 && x < Wide - 2 && y % 2 == 0 && y < High - 3 ? line : paper;
                    }
                _boardDots = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                _boardDots.SetPixels32(pixels);
                _boardDots.Apply(false, true);
                _boardPicture = Sprite.Create(_boardDots, new Rect(0, 0, Wide, High), new Vector2(4f / Wide, 0.5f), 32, 0, SpriteMeshType.FullRect);
                _boardPicture.hideFlags = HideFlags.DontSave;
                return _boardPicture;
            }
        }

        // ---- each frame ----

        private void Draw(float seconds)
        {
            _hensFor += seconds;
            foreach (Look look in _looks.Values) look.Alive = false;
            for (int i = 0; i < Lot.Floor.PieceCount; i++) DrawThing(Lot.Floor.PieceAt(i), seconds);
            _gone.Clear();
            foreach (KeyValuePair<int, Look> it in _looks) if (!it.Value.Alive) _gone.Add(it.Key);
            for (int i = 0; i < _gone.Count; i++) { _looks[_gone[i]].Shown.gameObject.SetActive(false); Destroy(_looks[_gone[i]].Shown.gameObject); _looks.Remove(_gone[i]); }
            DrawGrass();
            LightTheGrass();
            DrawMarks();
            DrawHens();
            Show(_boardShown, _board == null);
        }

        private void DrawThing(FactoryPiece piece, float seconds)
        {
            LotThing thing = Lot.Find(piece.Id);
            if (thing == null || !thing.Def.Picture.IsDrawn) return;
            Rect ground = Ground(piece);
            if (!_looks.TryGetValue(piece.Id, out Look look))
            {
                look = new Look { Shown = New(thing.Def.Id, null, Vector3.zero, 0), At = ground.center };
                look.Solid = look.Shown.gameObject.AddComponent<BoxCollider2D>();
                look.Solid.offset = new Vector2(0f, -Place.SolidBelow);
                _looks[piece.Id] = look;
            }
            look.Alive = true;
            // Pushed, it goes one square in the time of one turn of the work; otherwise it is where it is.
            float pace = piece.Id == _pushed ? 1f / Place.Push.LoopSeconds : Place.SettleMetersASecond;
            look.At = Vector2.MoveTowards(look.At, ground.center, seconds * pace);
            Facing facing = piece.Facing;
            LotPicture pictures = thing.Def.Picture;
            LotPicture.State shows = pictures.Find(thing.Kind == LotKind.Fence ? LotPictures.FenceShape(Lot, piece, ref facing) : LotPictures.StateOf(Lot, thing));
            Sprite cell = thing.Kind == LotKind.HeapCorner && thing.CountAll() == 0 ? null : shows.Cell(shows.Cells.Length == 1 ? 0 : CellFor(facing));
            if (!ReferenceEquals(look.Shown.sprite, cell)) look.Shown.sprite = cell;
            Vector3 at = Stand(look.At.x, look.At.y);
            Transform its = look.Shown.transform;
            if (its.localPosition != at) { its.localPosition = at; look.Shown.sortingOrder = Mathf.Max(FlatOrder + 1, OrderAt(at.y) - 1); }   // whoever stands beside it is before it, never level with it
            bool solid = cell != null && !piece.WalkedOver;
            if (look.Solid.enabled != solid) look.Solid.enabled = solid;
            const float In = 0.16f;   // he may brush past
            var size = new Vector2(ground.width - In, (ground.height - In) * IsoGround.GroundDepthScale);
            if (look.Solid.size != size) look.Solid.size = size;
        }

        private void DrawGrass()
        {
            OwnLotArtDef art = Place.Art;
            for (; _patches.Count < Lot.Patches.Count;)
            {
                LotPatch patch = Lot.Patches[_patches.Count];
                Vector2 middle = LotPictures.MiddleOf(patch.Def, patch.At, patch.Facing);
                _patches.Add(New("Where it stood", patch.Def.Picture.Has("gone") ? patch.Def.Picture.Find("gone").Cell(CellFor(patch.Facing)) : null, Stand(middle.x, middle.y), FlatOrder));
            }
            for (int i = 0; i < _patches.Count; i++)
            {
                LotPatch patch = Lot.Patches[i];
                Show(_patches[i], (Lot.Grass == null || Lot.Grass.At(patch.At, Lot.Day) <= GrassStage.Sprout) && Lot.Floor.On(patch.At) == null);
            }
            if (Lot.Grass == null) return;
            int cols = Lot.Def.Cols;
            for (int i = 0; i < _flats.Length; i++)
            {
                var cell = new FloorCell(i % cols, i / cols);
                bool covered = Lot.Floor.On(cell) != null, patch = LotPictures.OnFreshPatch(Lot, cell);
                long shows = Lot.Grass.Number(cell, Lot.Day) * 4 + (covered ? 1 : 0) + (patch ? 2 : 0);
                if (shows == _grassShown[i]) continue;
                _grassShown[i] = shows;
                GrassStage stage = Lot.Grass.At(cell, Lot.Day);
                Sprite flat = null, clump = null;
                if (!covered && !Lot.Grass.IsTrodden(cell))
                {
                    clump = stage == GrassStage.Low ? art.Low : stage == GrassStage.Middle ? art.Middle : stage == GrassStage.Tall ? art.Tall : null;
                    if (clump != null && LotPictures.BesideTheCamper(Lot, cell)) clump = art.Low;
                    if (Lot.Grass.HayAt(cell)) flat = art.Hay;
                    else if (clump == null) flat = patch ? null : ShortGrass(art, cell, stage);
                }
                _flats[i].sprite = flat;
                Show(_flats[i], flat != null);
                for (int k = 0; k < 2; k++) { _clumps[i * 2 + k].sprite = clump; Show(_clumps[i * 2 + k], clump != null); }
            }
        }

        // Short grass is the lawn with a tuft here and there; now and then, and oftener where a thing stood, the earth shows.
        private Sprite ShortGrass(OwnLotArtDef art, FloorCell cell, GrassStage stage)
        {
            int mixed = LotGrass.Mixed(cell.Col + 5, cell.Row + 3);
            bool spot = stage <= GrassStage.Sprout && mixed % 100 < (Lot.Grass.IsMown(cell) ? Place.BareSpotsMown : Place.BareSpotsWhereStood);
            return spot ? art.Spots[mixed / 100 % art.Spots.Length] : art.Lawn[mixed / 100 % art.Lawn.Length];
        }

        // The ground is relit by the sun and grows dark without it; what stands on it is not. Grass goes with the ground.
        private void LightTheGrass()
        {
            float high = Shader.GetGlobalFloat(SunHigh), sun = high > 0.02f ? Mathf.Clamp01(Shader.GetGlobalFloat(SunStrong) / high) * Mathf.Pow(high, 1.25f) : 0f;
            float share = Mathf.Round(Mathf.Clamp01(sun / Place.GrassFullSun) * 64f) / 64f;
            if (share == _sunOnGrass) return;
            _sunOnGrass = share;
            Color flat = Color.Lerp(Place.GrassWithoutSun, Color.white, share), tall = flat * Place.GrassTint;
            tall.a = 1f;
            for (int i = 0; i < _flats.Length; i++) _flats[i].color = flat;
            for (int i = 0; i < _clumps.Length; i++) _clumps[i].color = tall;
        }

        private void DrawMarks()
        {
            OwnLotArtDef art = Place.Art;
            bool board = _board != null;
            for (int i = 0; i < _string.Count; i++) Show(_string[i], board);
            Show(_ghost, board && _chosenShown);
            if (!board) { if (_marks[0].enabled) for (int i = 0; i < _marks.Length; i++) _marks[i].enabled = false; Show(_ghostStand, false); return; }
            int cell = CellFor(Facing.Right), cols = Lot.Def.Cols;
            FloorCell feet = CellAt(ToFloor(Actor.Position));
            for (int i = 0; i < _marks.Length; i++)
            {
                var at = new FloorCell(i % cols, i / cols);
                Sprite mark = art.Free[cell];
                if (_chosenShown && LotPictures.Covers(_chosen, _chosenAt, _chosenFacing, at))
                    mark = Lot.SquareAnswer(at, feet) != LotAct.None ? art.No[cell] : _chosenAnswer == LotAct.None ? art.Fits[cell] : art.Free[cell];
                else if (_movable != null && _movable.Piece.Covers(at)) mark = art.Fits[cell];
                if (!ReferenceEquals(_marks[i].sprite, mark)) _marks[i].sprite = mark;
                Show(_marks[i], true);
            }
            bool stands = false;
            if (_chosenShown)
            {
                Vector2 middle = LotPictures.MiddleOf(_chosen, _chosenAt, _chosenFacing);
                Vector3 at = Stand(middle.x, middle.y);
                _ghost.sprite = _chosen.Picture.States[0].Cell(_chosen.Picture.States[0].Cells.Length == 1 ? 0 : CellFor(_chosenFacing));
                _ghost.transform.localPosition = at;
                _ghost.sortingOrder = OrderAt(at.y);
                _ghost.color = _chosenAnswer == LotAct.None ? new Color(1f, 1f, 1f, Place.GhostSolid) : new Color(1f, 0.45f, 0.4f, Place.GhostSolid);
                foreach (FreeSquare free in _chosen.Needs.Free)
                {
                    if (free.Use != FreeUse.Work) continue;
                    FloorCell on = FactoryPiece.SquareFrom(_chosenAt, _chosenFacing, free.Along, free.Side);
                    _ghostStand.sprite = art.Stand[(_frame.PictureFor(_chosenFacing) + 2 * (int)free.Looks + 4) % FloorFrame.Headings];
                    _ghostStand.transform.localPosition = Stand(on.Col + 0.5f, on.Row + 0.5f);
                    stands = true;
                    break;
                }
            }
            Show(_ghostStand, stands);
        }

        // A few hens about their house by day: they walk to a free square, peck there, and walk on.
        private void DrawHens()
        {
            const float Round = 5f, Walks = 1.4f, Out = 6f, In = 20f;
            LotThing house = _hens.Length == 0 ? null : Lot.First(LotKind.HenPen);
            float hour = GameServices.Clock?.HourOfDay ?? 12f;
            bool about = house != null && house.Def.Picture.IsDrawn && hour >= Out && hour < In;
            for (int i = 0; i < _hens.Length; i++)
            {
                Hen hen = _hens[i];
                Show(hen.Shown, about);
                if (!about) continue;
                float time = _hensFor + i * 1.7f;
                int round = (int)(time / Round);
                float into = time - round * Round;
                Vector2 from = HenSpot(house, i, round), to = HenSpot(house, i, round + 1);
                bool walks = into > Round - Walks && (to - from).sqrMagnitude > 0.01f;
                Vector2 at = walks ? Vector2.Lerp(from, to, (into - Round + Walks) / Walks) : from;
                if (walks) hen.Way = Mathf.RoundToInt(Mathf.Atan2(to.x - from.x, from.y - to.y) / (Mathf.PI * 0.25f)) & 7;
                OwnLotArtDef.Clip clip = Place.Art.Hens[i].Find(walks ? "walk" : (int)(into * 0.8f) % 3 == 1 ? "stand" : "peck");
                hen.Shown.sprite = clip.Cell(hen.Way, (int)(_hensFor / clip.FrameSeconds) % clip.Frames);
                Vector3 stands = Stand(at.x, at.y);
                hen.Shown.transform.localPosition = stands;
                hen.Shown.sortingOrder = OrderAt(stands.y);
            }
        }

        private Vector2 HenSpot(LotThing house, int hen, int round)
        {
            int mixed = LotGrass.Mixed(hen * 7 + 3, round);
            for (int go = 0; go < 8; go++)
            {
                FloorCell at = house.Piece.Square((mixed + go) % (house.Def.Length + 2) - 1, house.Def.Depth + (mixed / 16 + go / 4) % 2);
                if (Lot.Floor.OnFloor(at) && Lot.Floor.On(at) == null)
                    return new Vector2(at.Col + 0.25f + mixed % 7 * 0.08f, at.Row + 0.25f + mixed / 7 % 7 * 0.08f);
            }
            FloorCell last = house.Piece.Square(0, house.Def.Depth);
            return new Vector2(last.Col + 0.5f, last.Row + 0.5f);
        }
    }
}
