using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>The rough ground: cutting, digging out, carrying off, and what is done to the camper.</summary>
    public sealed partial class LotRoutine
    {
        private bool LooksAt(FloorCell at, out Facing look, Func<FloorCell, bool> good)
        {
            for (int i = 0; i < 4; i++)
            {
                look = (Facing)i;
                if (good(at.Step(look))) return true;
            }
            look = Facing.Up;
            return false;
        }

        private IEnumerable<FactoryButtons> HandsBack()
        {
            for (float t = 0f; _hands.Busy; t += _frame)
            {
                if (t > 5f) throw new InvalidOperationException("the hands never came back");
                yield return default;
            }
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        /// <summary>Go to the nearest square of these that still needs it, and hold or press before it, until none does.</summary>
        private IEnumerable<FactoryButtons> OnGround(LotAct act, Func<FloorCell, bool> needs, bool all)
        {
            bool Any()
            {
                for (int i = 0; i < _lot.Def.Cols * _lot.Def.Rows; i++) if (needs(new FloorCell(i % _lot.Def.Cols, i / _lot.Def.Cols))) return true;
                return false;
            }
            while (Any())
            {
                foreach (FactoryButtons b in Go(at => LooksAt(at, out _, needs), at => { LooksAt(at, out Facing look, needs); return look; })) yield return b;
                FloorCell before = _hands.Ground;
                if (!_hands.OnGround || _hands.Offers != act) throw new InvalidOperationException("before " + before.Col + "," + before.Row + " a press would " + _hands.Offers + " and not " + act);
                do yield return new FactoryButtons { Act = true }; while (!_hands.Busy);
                foreach (FactoryButtons b in HandsBack()) yield return b;
                if (!all) yield break;
            }
        }

        /// <summary>Cut everything on these squares that is as high as low grass, and carry the hay to the heap.</summary>
        public IEnumerable<FactoryButtons> Mow(int left, int top, int wide, int deep)
        {
            bool Mine(FloorCell at) => at.Col >= left && at.Col < left + wide && at.Row >= top && at.Row < top + deep && _lot.Floor.On(at) == null;
            foreach (FactoryButtons b in OnGround(LotAct.Mow, at => Mine(at) && _lot.Grass.At(at, _lot.Day) >= GrassStage.Low, true)) yield return b;
            bool HasHay(FloorCell at) => Mine(at) && _lot.Grass.HayAt(at);
            for (bool more = true; more;)
            {
                foreach (FactoryButtons b in OnGround(LotAct.Gather, HasHay, false)) yield return b;
                more = _lot.Carrying == LotGoods.Hay;
                if (more) foreach (FactoryButtons b in Use(The(LotKind.HeapCorner))) yield return b;
            }
        }

        /// <summary>Work at it until it lies loose, lift it, and carry it where it goes.</summary>
        public IEnumerable<FactoryButtons> CarryOff(int col, int row)
        {
            LotThing thing = HeapAt(col, row);
            foreach (FactoryButtons b in Work(thing, () => thing.IsLoose)) yield return b;
            foreach (FactoryButtons b in Use(thing)) yield return b;
            if (_lot.CarriedDef != thing.Def) throw new InvalidOperationException("the arms hold " + _lot.Carrying);
            foreach (FactoryButtons b in Use(The(_lot.Carrying == LotGoods.Stone ? LotKind.StoneHeap : LotKind.HeapCorner))) yield return b;
        }

        /// <summary>Scrub or paint the camper from any side but its door.</summary>
        public IEnumerable<FactoryButtons> Tend(int until)
        {
            LotThing camper = The(LotKind.Camper);
            foreach (FactoryButtons b in Go(at => at.Row == camper.Piece.At.Row + camper.Def.Depth && at.Col > _lot.Def.Doorstep.x && camper.Piece.Covers(at.Step(Facing.Up)) && !NearNail(at), _ => Facing.Up)) yield return b;
            for (float t = 0f; camper.Tended < until; t += _frame)
            {
                if (t > 60f) throw new InvalidOperationException("the camper stays as it is: " + _hands.No);
                yield return new FactoryButtons { Act = true };
            }
            foreach (FactoryButtons b in HandsBack()) yield return b;
        }

        private bool NearNail(FloorCell at) => at.Col == _lot.Def.Nail.x && at.Row == _lot.Def.Nail.y + 1;

        /// <summary>One day on the rough lot: grass and stump away, the camper scrubbed, the first things set down.</summary>
        public IEnumerable<FactoryButtons> RoughDay()
        {
            foreach (FactoryButtons b in CarryOff(6, 5)) yield return b;
            foreach (FactoryButtons b in Mow(5, 4, 4, 2)) yield return b;
            foreach (FactoryButtons b in Tend(1)) yield return b;
            foreach (FactoryButtons b in CarryOff(6, 9)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.DryRack, 5, 5)) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.SaltTable, 4, 5)) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.GardenBed, 5, 4)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SaltAndHang()) yield return b;
            LotThing bed = The(LotKind.GardenBed);
            foreach (FactoryButtons b in Use(bed)) yield return b;
            foreach (FactoryButtons b in Use(bed)) yield return b;
        }

        /// <summary>The next: paint, a bush into firewood, a gate, and the dried fish to the table.</summary>
        public IEnumerable<FactoryButtons> NextRoughDay()
        {
            foreach (FactoryButtons b in Use(The(LotKind.DryRack))) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.SellTable))) yield return b;
            foreach (FactoryButtons b in Tend(2)) yield return b;
            foreach (FactoryButtons b in CarryOff(9, 4)) yield return b;
            foreach (FactoryButtons b in CarryOff(5, 7)) yield return b;
            foreach (FactoryButtons b in CarryOff(7, 7)) yield return b;
            foreach (FactoryButtons b in Mow(5, 6, 4, 3)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.ChopBlock, 8, 6)) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.Gate, 6, 8)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            LotThing block = The(LotKind.ChopBlock), gate = The(LotKind.Gate);
            foreach (FactoryButtons b in Use(The(LotKind.HeapCorner))) yield return b;
            foreach (FactoryButtons b in Use(block)) yield return b;
            foreach (FactoryButtons b in Work(block, () => block.Count(LotGoods.Brushwood) + block.Count(LotGoods.Stump) == 0)) yield return b;
            foreach (FactoryButtons b in Use(gate)) yield return b;
            if (!gate.Open) throw new InvalidOperationException("the gate stays shut: " + _hands.No);
        }

        public IEnumerable<FactoryButtons> TwoRoughDays()
        {
            foreach (FactoryButtons b in RoughDay()) yield return b;
            foreach (FactoryButtons b in Sleep()) yield return b;
            foreach (FactoryButtons b in NextRoughDay()) yield return b;
            foreach (FactoryButtons b in Sleep()) yield return b;
        }
    }
}
