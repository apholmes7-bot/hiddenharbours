using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>The things of a lot in their drawn states, the grass between them, and who stands before whom.</summary>
    public sealed partial class LotPictures
    {
        /// <summary>Something thin that stands among the things: a clump of grass, a stake.</summary>
        private sealed class Stem
        {
            public SpriteRenderer Shown;
            public FloorBox Box;
            public int Order = int.MinValue;
        }

        private readonly List<Stem> _stems = new List<Stem>();
        private readonly List<SpriteRenderer> _patches = new List<SpriteRenderer>();
        private Stem[] _clumps;
        private SpriteRenderer[] _flats;
        private long[] _grassShown;
        private int _patchesShown;

        private Stem NewStem(Sprite picture, Vector3 at, float half = 0.12f)
        {
            var it = new Stem { Shown = Drawn(_root, picture, FirstOrder - 1) };
            it.Shown.transform.localPosition = at;
            _frame.ToFloor(at.x, at.y, out float across, out float down);
            it.Box = new FloorBox(across - half, down - half, across + half, down + half);
            _stems.Add(it);
            return it;
        }

        private void LayString(Lot lot)
        {
            const float Out = 0.12f;
            int cols = lot.Def.Cols, rows = lot.Def.Rows;
            bool Gap(int col)
            {
                foreach (Vector2Int trodden in lot.Def.Trodden) if (trodden.y == rows - 1 && Mathf.Abs(trodden.x - col) <= 0) return true;
                LotThing table = lot.First(LotKind.SellTable);
                return table != null && table.Piece.At.Row == rows - 1 && col >= table.Piece.At.Col && col < table.Piece.At.Col + table.Def.Length;
            }
            for (int col = 0; col < cols; col++)
            {
                NewStem((col % 3 == 1 ? _art.Stake : _art.String)[CellFor(Facing.Right)], Place(col + 0.5f, -Out));
                if (Gap(col)) continue;
                bool toRight = col + 1 < cols && Gap(col + 1), toLeft = col > 0 && Gap(col - 1);
                Sprite picture = toRight ? _art.End[CellFor(Facing.Right)] : toLeft ? _art.End[CellFor(Facing.Left)] : (col % 3 == 1 ? _art.Stake : _art.String)[CellFor(Facing.Right)];
                NewStem(picture, Place(col + 0.5f, rows + Out));
            }
            for (int row = 0; row < rows; row++)
            {
                NewStem((row % 3 == 1 ? _art.Stake : _art.String)[CellFor(Facing.Down)], Place(-Out, row + 0.5f));
                NewStem((row % 3 == 1 ? _art.Stake : _art.String)[CellFor(Facing.Down)], Place(cols + Out, row + 0.5f));
            }
            // A corner's two strings run along its arrow and away from its open side.
            NewStem(_art.Corner[CellFor(Facing.Right)], Place(-Out, rows + Out));
            NewStem(_art.Corner[CellFor(Facing.Down)], Place(-Out, -Out));
            NewStem(_art.Corner[CellFor(Facing.Left)], Place(cols + Out, -Out));
            NewStem(_art.Corner[CellFor(Facing.Up)], Place(cols + Out, rows + Out));
        }

        // ---- grass ----

        private void OpenGrass(Lot lot)
        {
            _stems.Clear(); _patches.Clear(); _patchesShown = 0;
            _clumps = null;
            foreach (OwnLotArtDef.Scenery it in _art.Around) NewStem(it.Picture, Place(it.At.x, it.At.y), 0.3f);
            if (lot.Grass == null) return;
            int cols = lot.Def.Cols, rows = lot.Def.Rows, around = _art.RoughAround;
            _clumps = new Stem[cols * rows * 2];
            _flats = new SpriteRenderer[cols * rows];
            _grassShown = new long[cols * rows];
            for (int row = -around; row < rows + around; row++)
                for (int col = -around; col < cols + around; col++)
                {
                    bool inside = col >= 0 && row >= 0 && col < cols && row < rows;
                    int mixed = LotGrass.Mixed(col, row);
                    if (inside)
                    {
                        int i = row * cols + col;
                        _clumps[i * 2] = NewStem(null, ClumpAt(col, row, 0, mixed));
                        _clumps[i * 2 + 1] = NewStem(null, ClumpAt(col, row, 1, mixed));
                        _flats[i] = Drawn(_root, null, FlatOrder);
                        _flats[i].transform.localPosition = Place(col + 0.5f, row + 0.5f);
                        _grassShown[i] = -1;
                        continue;
                    }
                    if (row > rows && row < rows + _art.LaneBelow + _art.LaneHalfWidth + 0.2f || row == rows) continue;
                    if (mixed % 100 >= _art.RoughShare * 100f) continue;
                    Sprite picture = mixed / 100 % 4 == 0 ? _art.Middle : _art.Tall;
                    NewStem(picture, ClumpAt(col, row, 0, mixed));
                    NewStem(picture, ClumpAt(col, row, 1, mixed));
                }
        }

        /// <summary>Two clumps to a square, one behind the other as the watcher sees it and never quite in line.</summary>
        private Vector3 ClumpAt(int col, int row, int which, int mixed)
        {
            Vector3 at = Place(col + 0.5f, row + 0.5f);
            float aside = ((mixed >> (which * 5 + 4)) % 9 - 4) * Pixel, up = ((mixed >> (which * 5 + 12)) % 5 - 2) * Pixel;
            at.x += aside + (which == 0 ? -5f : 6f) * Pixel;
            at.y += up + (which == 0 ? 5f : -5f) * Pixel;
            at.z = at.y * 0.01f;
            return at;
        }

        internal static bool OnFreshPatch(Lot lot, FloorCell cell)
        {
            for (int i = lot.Patches.Count - 1; i >= 0; i--)
                if (Covers(lot.Patches[i].Def, lot.Patches[i].At, lot.Patches[i].Facing, cell)) return true;
            return false;
        }

        /// <summary>Right beside the camper the grass is drawn low, or it seems to grow out of its side.</summary>
        internal static bool BesideTheCamper(Lot lot, FloorCell cell)
        {
            LotThing camper = lot.First(LotKind.Camper);
            if (camper == null) return false;
            for (int i = 0; i < 4; i++) if (camper.Piece.Covers(cell.Step((Facing)i))) return true;
            return false;
        }

        private void DrawGrass(Lot lot)
        {
            for (; _patchesShown < lot.Patches.Count; _patchesShown++)
            {
                LotPatch patch = lot.Patches[_patchesShown];
                SpriteRenderer flat = Drawn(_root, patch.Def.Picture.Has("gone") ? patch.Def.Picture.Find("gone").Cell(CellFor(patch.Facing)) : null, FlatOrder + 1);
                Vector2 middle = MiddleOf(patch.Def, patch.At, patch.Facing);
                flat.transform.localPosition = Place(middle.x, middle.y);
                _patches.Add(flat);
            }
            for (int i = 0; i < _patches.Count; i++)
            {
                LotPatch patch = lot.Patches[i];
                GrassStage stage = lot.Grass == null ? GrassStage.Bare : lot.Grass.At(patch.At, lot.Day);
                Show(_patches[i], stage <= GrassStage.Sprout && lot.Floor.On(patch.At) == null);
            }
            if (_clumps == null) return;
            int cols = lot.Def.Cols;
            for (int i = 0; i < _flats.Length; i++)
            {
                var cell = new FloorCell(i % cols, i / cols);
                bool covered = lot.Floor.On(cell) != null, patch = OnFreshPatch(lot, cell);
                long shows = lot.Grass.Number(cell, lot.Day) * 4 + (covered ? 1 : 0) + (patch ? 2 : 0);
                if (shows == _grassShown[i]) continue;
                _grassShown[i] = shows;
                GrassStage stage = lot.Grass.At(cell, lot.Day);
                Sprite flat = null, clump = stage == GrassStage.Low ? _art.Low : stage == GrassStage.Middle ? _art.Middle : stage == GrassStage.Tall ? _art.Tall : null;
                if (!covered && !lot.Grass.IsTrodden(cell))
                {
                    if (clump != null && BesideTheCamper(lot, cell)) clump = _art.Low;
                    if (lot.Grass.HayAt(cell)) flat = _art.Hay;
                    else if (stage == GrassStage.Thin) flat = _art.Thin;
                    else if (stage == GrassStage.Sprout) flat = patch ? null : _art.Sprout;
                    else if (stage == GrassStage.Bare)
                        flat = lot.Grass.IsMown(cell) ? _art.Stubble[LotGrass.Mixed(cell.Col, cell.Row) % _art.Stubble.Length] : patch ? null : _art.Bare;
                }
                _flats[i].sprite = flat;
                Show(_flats[i], flat != null);
                for (int k = 0; k < 2; k++)
                {
                    SpriteRenderer it = _clumps[i * 2 + k].Shown;
                    it.sprite = clump;
                    Show(it, clump != null);
                }
            }
        }

        // ---- things ----

        internal static string StateOf(Lot lot, LotThing thing)
        {
            switch (thing.Kind)
            {
                case LotKind.Camper: return thing.Tended == 0 ? "rundown" : thing.Tended == 1 ? "clean" : "home_sea";
                case LotKind.Wild: return thing.Step == LotStep.Whole ? "whole" : thing.Step == LotStep.Half ? "half" : "loose";
                case LotKind.DryRack:
                    int dry = lot.DryCount(thing);
                    return thing.HungCount == 0 ? "empty" : dry == thing.HungCount ? "dry" : dry > 0 || lot.DrynessAt(thing, 0) > 0 ? "half" : "fresh";
                case LotKind.WoodPile:
                    int wood = thing.Count(LotGoods.Firewood);
                    return wood == 0 ? "fill0" : wood * 3 < thing.Def.Holds ? "fill1" : wood < thing.Def.Holds ? "fill2" : "fill3";
                case LotKind.ChopBlock:
                    return thing.Count(LotGoods.Brushwood) + thing.Count(LotGoods.Stump) > 0 ? "billet" : thing.Count(LotGoods.Firewood) > 0 ? "split" : "only";
                case LotKind.HenPen: return lot.Eggs(thing) > 0 ? "eggs" : "only";
                case LotKind.SellTable: return thing.CountAll() > 0 ? "set" : "bare";
                case LotKind.Gate: return thing.Open ? "white_open" : "white_shut";
                case LotKind.StoreBox: case LotKind.FishTub:
                    int held = thing.CountAll();
                    return held == 0 ? thing.Kind == LotKind.StoreBox ? "shut" : "empty" : held * 3 <= thing.Def.Holds ? "low" : held < thing.Def.Holds ? "half" : "full";
                case LotKind.GardenBed: return BedState(lot, thing);
                default: return "";
            }
        }

        private static readonly string[] Crops = { "potato_", "carrot_", "cabbage_" }, Grown = { "s1", "s2", "s3", "ripe" };
        private static readonly string[,] CropStates = NameCrops();

        private static string[,] NameCrops()
        {
            var names = new string[Crops.Length, Grown.Length];
            for (int crop = 0; crop < Crops.Length; crop++) for (int step = 0; step < Grown.Length; step++) names[crop, step] = Crops[crop] + Grown[step];
            return names;
        }

        private static string BedState(Lot lot, LotThing bed)
        {
            if (bed.Sown < 0) return "bare";
            int nights = lot.GrownNights(bed), all = lot.Def.NightsToGrow;
            if (nights == 0) return "sown";
            int crop = bed.Crop == LotGoods.Carrots ? 1 : bed.Crop == LotGoods.Cabbage ? 2 : 0;
            return CropStates[crop, nights >= all ? 3 : Mathf.Min(2, (nights * 3 - 1) / all)];
        }

        /// <summary>A length of fence shows its neighbours: straight on, round a corner, or the last of its row.</summary>
        internal static string FenceShape(Lot lot, FactoryPiece piece, ref Facing facing)
        {
            int joined = 0, count = 0;
            for (int i = 0; i < 4; i++)
            {
                FactoryPiece next = lot.Floor.On(piece.At.Step((Facing)i));
                LotThing thing = next == null ? null : lot.Find(next.Id);
                if (thing == null || thing.Kind != LotKind.Fence && thing.Kind != LotKind.Gate) continue;
                joined |= 1 << i; count++;
            }
            if (count == 1)
            {
                for (int i = 0; i < 4; i++) if (joined == 1 << i) facing = (Facing)((i + 2) % 4);
                return "end";
            }
            if (count != 2) return "white";
            for (int i = 0; i < 4; i++)
            {
                if (joined == (1 << i | 1 << (i + 3) % 4)) { facing = (Facing)i; return "corner"; }
                if (joined == (1 << i | 1 << (i + 2) % 4)) { if (((int)facing & 1) != (i & 1)) facing = (Facing)i; return "white"; }
            }
            return "white";
        }

        private void DrawArtPiece(Lot lot, FactoryPiece piece, FactoryWalker walker, float seconds)
        {
            LotThing thing = lot.Find(piece.Id);
            Extent(piece, out int left, out int top, out int wide, out int deep);
            Look look = Find(piece.Id);
            if (look == null)
            {
                look = NewLook(FirstOrder);
                look.Id = piece.Id; look.At = new Vector2(left, top);
                look.Root.name = piece.Spec.Id;
                look.Shown.enabled = false;
                look.Picture = Drawn(look.Root, null, FirstOrder);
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
            Vector2 middle = look.At + new Vector2(wide, deep) * 0.5f;

            LotPicture pictures = thing != null ? thing.Def.Picture : null;
            if (pictures != null && pictures.IsDrawn)
            {
                Facing facing = piece.Facing;
                bool inside = thing.Kind == LotKind.Camper && _indoors;
                LotPicture.State shows = inside ? RoomState(thing) : pictures.Find(thing.Kind == LotKind.Fence ? FenceShape(lot, piece, ref facing) : StateOf(lot, thing));
                Sprite cell = shows.Cell(shows.Cells.Length == 1 ? 0 : CellFor(facing));
                if (thing.Kind == LotKind.HeapCorner && thing.CountAll() == 0) cell = null;
                if (!ReferenceEquals(look.Picture.sprite, cell))
                {
                    look.Picture.sprite = cell;
                    if (cell != null)
                    {
                        look.Picture.GetPropertyBlock(_own);
                        _own.SetTexture(ShinesId, shows.Shines != null ? shows.Shines : Texture2D.blackTexture);
                        look.Picture.SetPropertyBlock(_own);
                    }
                }
                if (pictures.LampReach > 0f && shows.Shines != null && _lamps > 0f)
                {
                    Vector2 lamp = middle + Turned(piece.Facing, pictures.Lamp.x, pictures.Lamp.y);
                    AddPool(World(lamp.x, lamp.y), pictures.LampReach, 0.9f);
                }
            }

            if (look.News >= 0f && _wakes >= look.News && _wakes < 60f) { look.News = -1f; look.Pop = 1f; NewsShown?.Invoke(piece.Id); }
            look.Pop = Mathf.Max(0f, look.Pop - seconds / _popSeconds);
            look.Shake = Mathf.Max(0f, look.Shake - seconds / 0.25f);
            float hop = Mathf.Sin(look.Pop * Mathf.PI) * 0.12f, aside = look.Shake > 0f ? Mathf.Sign(Mathf.Sin(look.Shake * 24f)) * Pixel : 0f;
            look.Root.localPosition = Place(middle.x, middle.y, hop) + new Vector3(aside, 0f, 0f);
        }

        // ---- who stands before whom ----

        private void PutArtInOrder()
        {
            int people = _bodies.Count, count = _looks.Count + people;
            if (_boxes.Length < count) { System.Array.Resize(ref _boxes, count * 2); System.Array.Resize(ref _order, count * 2); }
            for (int i = 0; i < _looks.Count; i++) _boxes[i] = _looks[i].Box;
            for (int i = 0; i < people; i++) _boxes[_looks.Count + i] = _bodies[i].Box;
            _sorter.Sort(_boxes, count, _frame, _order);
            for (int place = 0; place < count; place++)
            {
                int which = _order[place], order = FirstOrder + place * OrderStep;
                if (which >= _looks.Count) { _bodies[which - _looks.Count].SetOrder(order); continue; }
                SpriteRenderer picture = _looks[which].Picture;
                if (picture != null && picture.sortingOrder != order) picture.sortingOrder = order;
            }
            for (int i = 0; i < _stems.Count; i++)
            {
                Stem stem = _stems[i];
                if (!stem.Shown.enabled) continue;
                int order = FirstOrder - 1;
                for (int place = count - 1; place >= 0; place--)
                    if (FloorDepthOrder.Compare(_boxes[_order[place]], stem.Box, _frame) < 0) { order = FirstOrder + place * OrderStep + OrderStep - 1; break; }
                if (order == stem.Order) continue;
                stem.Order = order;
                stem.Shown.sortingOrder = order;
            }
        }
    }
}
