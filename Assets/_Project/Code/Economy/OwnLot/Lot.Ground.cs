using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>Where something was carried off, and when: the ground shows it until the grass is back.</summary>
    public readonly struct LotPatch
    {
        public readonly LotPieceDef Def;
        public readonly FloorCell At;
        public readonly Facing Facing;
        public readonly int Day;
        public LotPatch(LotPieceDef def, FloorCell at, Facing facing, int day) { Def = def; At = at; Facing = facing; Day = day; }
    }

    /// <summary>The ground of a lot: what is cut, dug out and carried off it, and what grows back.</summary>
    public sealed partial class Lot
    {
        private const int SplitFromBrush = 3, SplitFromStump = 2;

        private readonly List<LotPatch> _patches = new List<LotPatch>();
        private int _sownBeds;

        /// <summary>Null on a lot without rough grass.</summary>
        public LotGrass Grass { get; private set; }
        public IReadOnlyList<LotPatch> Patches => _patches;
        /// <summary>The very thing in the hands, when it was lifted off the ground.</summary>
        public LotPieceDef CarriedDef { get; private set; }
        public LotGoods NextCrop => Def.Crops.Count == 0 ? LotGoods.Radishes : Def.Crops[_sownBeds % Def.Crops.Count];

        private void OpenGround()
        {
            foreach (LotThing thing in _things) LetWalk(thing);
            if (Def.GrassNights.Length == 0) return;
            Grass = new LotGrass(Def.Cols, Def.Rows, Def.GrassNights);
            foreach (UnityEngine.Vector2Int cell in Def.Trodden) Grass.Tread(new FloorCell(cell.x, cell.y));
            LookAtTheGrass();
        }

        private void LookAtTheGrass()
        {
            if (Grass == null) return;
            for (int row = 0; row < Def.Rows; row++)
                for (int col = 0; col < Def.Cols; col++)
                {
                    var cell = new FloorCell(col, row);
                    Grass.Cover(cell, Floor.On(cell) != null, Day);
                }
        }

        private void LetWalk(LotThing thing)
        {
            if (thing.Def.CarriedAs == LotGoods.None) return;
            Floor.LetWalkOver(thing.Piece, ((int)thing.Def.BlocksIn & (1 << (int)thing.Step)) == 0);
        }

        /// <summary>Must the grass on this square go before anything can stand there?</summary>
        public bool GrassIsInTheWay(FloorCell cell)
            => Grass != null && Grass.Has(cell) && (Grass.At(cell, Day) >= GrassStage.Middle || Grass.HayAt(cell));

        /// <summary>Why nothing can be set down on this square, or None.</summary>
        public LotAct SquareAnswer(FloorCell cell, FloorCell feet)
        {
            if (!Floor.OnFloor(cell) || Floor.On(cell) != null || Floor.IsDoorMark(cell) || cell.Equals(feet)) return LotAct.DoesNotFit;
            return GrassIsInTheWay(cell) ? LotAct.GrassInTheWay : LotAct.None;
        }

        // ---- grass ----

        /// <summary>What a press on the open ground here does, or None where there is nothing to do.</summary>
        public LotAct WouldDoGround(FloorCell cell)
        {
            if (Grass == null || !Grass.Has(cell) || Floor.On(cell) != null) return LotAct.None;
            if (Grass.HayAt(cell) && (Carrying == LotGoods.None || Carrying == LotGoods.Hay && CarryCount < Def.HayArmful)) return LotAct.Gather;
            if (Carrying != LotGoods.None || Grass.At(cell, Day) < GrassStage.Low) return LotAct.None;
            return StrokesLeft > 0 ? LotAct.Mow : LotAct.ArmsDone;
        }

        /// <summary>One sweep: this square and the one on either side of it as seen along the way he looks.</summary>
        public LotAct DoGround(FloorCell cell, Facing looks)
        {
            LotAct act = WouldDoGround(cell);
            if (act == LotAct.Mow)
            {
                StrokesLeft--;
                int cut = 0;
                for (int side = -1; side <= 1; side++)
                {
                    FloorCell at = cell.Step(looks.Clockwise(), side);
                    if (Grass.Has(at) && Floor.On(at) == null && Grass.Mow(at, Day)) cut++;
                }
                Tell(LotEventKind.Mown, 0, cut);
            }
            else if (act == LotAct.Gather)
            {
                if (Carrying == LotGoods.None) { Carrying = LotGoods.Hay; CarriedDef = null; CarryCount = 0; }
                if (Grass.Gather(cell)) CarryCount++;
                for (int row = -1; row <= 1; row++)
                    for (int col = -1; col <= 1; col++)
                        if (CarryCount < Def.HayArmful && Grass.Gather(new FloorCell(cell.Col + col, cell.Row + row))) CarryCount++;
                Tell(LotEventKind.Gathered, 0, CarryCount);
            }
            else if (act.IsNo() && act != LotAct.None) Tell(LotEventKind.Refused, 0, (int)act);
            return act;
        }

        // ---- things out of the ground ----

        private void CarryOff(LotThing thing)
        {
            _things.Remove(thing);
            Floor.TakeAway(thing.Piece);
            LookAtTheGrass();
            _patches.Add(new LotPatch(thing.Def, thing.Piece.At, thing.Piece.Facing, Day));
            Carrying = thing.Def.CarriedAs; CarryCount = thing.Def.CarriedCount; CarriedDef = thing.Def;
            Cleared++;
            Tell(LotEventKind.Took, thing.Id, CarryCount);
            Tell(LotEventKind.Cleared, thing.Id, Cleared);
        }

        private void Chop(LotThing block)
        {
            LotGoods what = block.Count(LotGoods.Brushwood) > 0 ? LotGoods.Brushwood : LotGoods.Stump;
            block.Held[(int)what]--;
            block.Held[(int)LotGoods.Firewood] += what == LotGoods.Brushwood ? SplitFromBrush : SplitFromStump;
            Tell(LotEventKind.Chopped, block.Id, block.Count(LotGoods.Firewood));
        }

        /// <summary>The free square nearest to this one from which one can walk to the door. That is the square itself when it has a way.</summary>
        public bool NearestWithAWay(FloorCell from, out FloorCell to)
        {
            to = new FloorCell(Def.Doorstep.x, Def.Doorstep.y);
            bool Free(FloorCell cell) => Floor.OnFloor(cell) && (Floor.On(cell) == null || Floor.On(cell).WalkedOver);
            if (!Free(to)) return false;
            var seen = new HashSet<FloorCell> { to };
            var next = new Queue<FloorCell>();
            next.Enqueue(to);
            int best = int.MaxValue;
            while (next.Count > 0)
            {
                FloorCell cell = next.Dequeue();
                int across = cell.Col - from.Col, down = cell.Row - from.Row, far = across * across + down * down;
                if (far < best) { best = far; to = cell; }
                for (Facing way = 0; (int)way < 4; way++)
                {
                    FloorCell step = cell.Step(way);
                    if (Free(step) && seen.Add(step)) next.Enqueue(step);
                }
            }
            return true;
        }

        /// <summary>A gate opens over the squares behind it, and shuts only when nobody stands in it.</summary>
        private bool MoveGate(LotThing gate)
        {
            if (!gate.Open)
                for (int along = 0; along < gate.Def.Length; along++)
                {
                    FloorCell behind = gate.Piece.Square(along, -1);
                    if (Floor.OnFloor(behind) && Floor.On(behind) != null) return false;
                }
            for (int along = 0; gate.Open && Floor.Taken != null && along < gate.Def.Length; along++)
                if (Floor.Taken(gate.Piece.Square(along, 0))) return false;
            if (!Floor.LetWalkOver(gate.Piece, !gate.Open)) return false;
            gate.Open = !gate.Open;
            Tell(LotEventKind.GateMoved, gate.Id, gate.Open ? 1 : 0);
            return true;
        }

        // ---- the camper's outside ----

        private LotAct WouldTend(LotThing camper)
        {
            if (Carrying != LotGoods.None) return LotAct.None;
            bool wash = camper.Tended == 0 && camper.Def.WashStrokes > 0, paint = camper.Tended == 1 && camper.Def.PaintStrokes > 0;
            if (!wash && !paint) return LotAct.None;
            if (StrokesLeft <= 0) return LotAct.ArmsDone;
            if (wash) return LotAct.Wash;
            return camper.StrokesDone > 0 || Coins >= camper.Def.PaintCoins ? LotAct.Paint : LotAct.NeedsPay;
        }

        private void Tend(LotThing camper, LotAct act)
        {
            if (act == LotAct.Paint && camper.StrokesDone == 0) Spend(camper.Def.PaintCoins);   // the tin is bought when it is opened
            StrokesLeft--;
            camper.StrokesDone++;
            Tell(LotEventKind.Stroke, camper.Id, camper.StrokesDone);
            if (camper.StrokesDone < (act == LotAct.Wash ? camper.Def.WashStrokes : camper.Def.PaintStrokes)) return;
            camper.StrokesDone = 0;
            camper.Tended++;
            Tell(act == LotAct.Wash ? LotEventKind.Washed : LotEventKind.Painted, camper.Id, camper.Tended);
        }
    }
}
