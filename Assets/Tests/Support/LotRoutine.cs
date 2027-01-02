using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>
    /// Works a lot through the same buttons a person has: it walks, holds, waits for its own hands and sleeps.
    /// Its ways are the floor's; they are turned to the screen's as the last thing, so one round fits any heading.
    /// </summary>
    public sealed partial class LotRoutine
    {
        public float HandSeconds = 0.15f;
        public bool Runs;
        public float Seconds { get; private set; }

        private readonly Lot _lot;
        private readonly FactoryWalker _me;
        private readonly LotHands _hands;
        private float _frame = 1f / 60f;

        public LotRoutine(Lot lot, FactoryWalker me, LotHands hands) { _lot = lot; _me = me; _hands = hands; }

        public FactoryButtons Next(IEnumerator<FactoryButtons> round, float seconds, out bool more)
        {
            _frame = seconds;
            Seconds += seconds;
            more = round.MoveNext();
            if (!more) return default;
            FactoryButtons b = round.Current;
            _me.Frame.ToScreen(b.Across, b.Down, out b.Across, out b.Down);
            return b;
        }

        public IEnumerable<FactoryButtons> Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += _frame) yield return default;
        }

        private FloorCell Here => new FloorCell((int)Math.Floor(_me.Across), (int)Math.Floor(_me.Down));

        // ---- feet ----

        private IEnumerable<FactoryButtons> StepTo(float across, float down)
        {
            for (float t = 0f; t < 20f; t += _frame)
            {
                float dx = across - _me.Across, dy = down - _me.Down, far = (float)Math.Sqrt(dx * dx + dy * dy);
                if (far < 0.12f) yield break;
                float push = Math.Min(1f, far * 3f) / far;
                yield return new FactoryButtons { Across = dx * push, Down = dy * push, Run = Runs };
            }
            throw new InvalidOperationException("never got to " + across + "," + down + ", stuck at " + _me.Across + "," + _me.Down);
        }

        /// <summary>The shortest way over free squares to the first one that will do.</summary>
        private List<FloorCell> WayTo(Func<FloorCell, bool> good)
        {
            FloorCell from = Here;
            var came = new Dictionary<FloorCell, FloorCell> { [from] = from };
            var open = new Queue<FloorCell>();
            open.Enqueue(from);
            while (open.Count > 0)
            {
                FloorCell at = open.Dequeue();
                if (good(at))
                {
                    var way = new List<FloorCell>();
                    for (; !at.Equals(from); at = came[at]) way.Add(at);
                    way.Reverse();
                    return way;
                }
                for (int i = 0; i < 4; i++)
                {
                    FloorCell next = at.Step((Facing)i);
                    if (came.ContainsKey(next) || next.Col < 0 || next.Row < 0 || next.Col >= _lot.Def.Cols || next.Row > _lot.Def.Rows || !_lot.Floor.CanWalk(next)) continue;
                    came[next] = at;
                    open.Enqueue(next);
                }
            }
            throw new InvalidOperationException("no way there from " + from.Col + "," + from.Row);
        }

        private IEnumerable<FactoryButtons> Go(Func<FloorCell, bool> good, Func<FloorCell, Facing> look)
        {
            foreach (FloorCell cell in WayTo(good))
                foreach (FactoryButtons b in StepTo(cell.Col + 0.5f, cell.Row + 0.5f)) yield return b;
            foreach (FactoryButtons b in StepTo(Here.Col + 0.5f, Here.Row + 0.5f)) yield return b;
            var way = new FloorCell(0, 0).Step(look(Here));
            for (int i = 0; i < 2; i++) yield return new FactoryButtons { Across = way.Col * 0.15f, Down = way.Row * 0.15f };
        }

        private static bool Beside(FactoryPiece piece, FloorCell at, out Facing look)
        {
            for (int i = 0; i < 4; i++)
            {
                look = (Facing)i;
                if (piece.Covers(at.Step(look))) return true;
            }
            look = Facing.Up;
            return false;
        }

        public IEnumerable<FactoryButtons> GoTo(LotThing thing)
            => Go(at => Beside(thing.Piece, at, out _), at => { Beside(thing.Piece, at, out Facing look); return look; });

        public IEnumerable<FactoryButtons> GoToDoor()
            => Go(at => at.Col == _lot.Def.Doorstep.x && at.Row == _lot.Def.Doorstep.y, _ => Facing.Up);

        // ---- hands ----

        private IEnumerable<FactoryButtons> Tap()
        {
            yield return new FactoryButtons { Act = true };
            yield return new FactoryButtons { Act = true };
            yield return default;
            for (float t = 0f; _hands.Busy; t += _frame)
            {
                if (t > 5f) throw new InvalidOperationException("the hands never came back");
                yield return default;
            }
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        /// <summary>Walk to it and press once.</summary>
        public IEnumerable<FactoryButtons> Use(LotThing thing)
        {
            foreach (FactoryButtons b in GoTo(thing)) yield return b;
            if (_me.Target != thing.Id) throw new InvalidOperationException("reaches for " + _me.Target + " and not for " + thing.Def.Id);
            foreach (FactoryButtons b in Tap()) yield return b;
        }

        /// <summary>Walk to it and hold until this is so.</summary>
        public IEnumerable<FactoryButtons> Work(LotThing thing, Func<bool> done)
        {
            foreach (FactoryButtons b in GoTo(thing)) yield return b;
            if (_me.Target != thing.Id) throw new InvalidOperationException("reaches for " + _me.Target + " and not for " + thing.Def.Id);
            for (float t = 0f; !done(); t += _frame)
            {
                if (t > 60f) throw new InvalidOperationException("the work at " + thing.Def.Id + " never ends");
                yield return new FactoryButtons { Act = true };
            }
            do yield return default; while (_hands.Busy);
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        public LotThing HeapAt(int col, int row)
        {
            FactoryPiece piece = _lot.Floor.On(new FloorCell(col, row));
            LotThing thing = piece == null ? null : _lot.Find(piece.Id);
            return thing != null && thing.Def.IsHeap ? thing : throw new InvalidOperationException("no heap at " + col + "," + row);
        }

        public IEnumerable<FactoryButtons> Clear(int col, int row)
        {
            LotThing heap = HeapAt(col, row);
            return Work(heap, () => _lot.Find(heap.Id) == null);
        }

        public IEnumerable<FactoryButtons> Clipboard()
        {
            bool had = _lot.Floor.ClipboardHolder != null;
            foreach (FactoryButtons b in Go(at => at.Col == _lot.Def.Nail.x && at.Row == _lot.Def.Nail.y + 1, _ => Facing.Up)) yield return b;
            foreach (FactoryButtons b in Tap()) yield return b;
            if (_lot.Floor.ClipboardHolder != null == had) throw new InvalidOperationException("the clipboard stays where it is");
        }

        /// <summary>With the clipboard in hand: pick this piece, stand before its place and set it down.</summary>
        public IEnumerable<FactoryButtons> SetDown(LotKind kind, int col, int row)
        {
            LotPieceDef def = _lot.Def.ToSetDown.Find(it => it.Kind == kind);
            var place = new FloorCell(col, row);
            int along = (def.Length - 1) / 2, side = (def.Depth - 1) / 2;
            // From one of its four sides, on the square whose middle lines up with the middle of the piece.
            FloorCell[] stands =
            {
                new FloorCell(col - 1, row + side), new FloorCell(col + along, row - 1),
                new FloorCell(col + def.Length, row + side), new FloorCell(col + along, row + def.Depth)
            };
            foreach (FactoryButtons b in Go(at => Array.IndexOf(stands, at) >= 0, at => (Facing)Array.IndexOf(stands, at))) yield return b;
            for (int i = 0; _hands.Chosen != def || _hands.ChosenFacing != Facing.Right; i++)
            {
                if (i > 20) throw new InvalidOperationException(def.Id + " is not on the clipboard");
                bool next = _hands.Chosen != def;
                yield return new FactoryButtons { Next = next, Turn = !next };
                yield return default;
                foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
            }
            if (!_hands.ChosenAt.Equals(place) || _hands.ChosenAnswer != LotAct.None)
                throw new InvalidOperationException(def.Id + " would stand at " + _hands.ChosenAt.Col + "," + _hands.ChosenAt.Row + ": " + _hands.ChosenAnswer);
            int had = _lot.Built;
            foreach (FactoryButtons b in Tap()) yield return b;
            if (_lot.Built != had + 1) throw new InvalidOperationException(def.Id + " was not set down: " + _hands.No);
        }

        public IEnumerable<FactoryButtons> Sleep()
        {
            foreach (FactoryButtons b in GoToDoor()) yield return b;
            for (float t = 0f; !_hands.Asleep; t += _frame)
            {
                if (t > 5f) throw new InvalidOperationException("the door does not open");
                yield return new FactoryButtons { Act = true };
            }
            while (_hands.Asleep) yield return default;
        }

        // ---- three days ----

        private LotThing The(LotKind kind) => _lot.First(kind) ?? throw new InvalidOperationException("no " + kind);

        public IEnumerable<FactoryButtons> SaltAndHang()
        {
            LotThing table = The(LotKind.SaltTable);
            foreach (FactoryButtons b in Use(The(LotKind.FishTub))) yield return b;
            foreach (FactoryButtons b in Use(table)) yield return b;
            foreach (FactoryButtons b in Work(table, () => table.Count(LotGoods.RawFish) == 0)) yield return b;
            foreach (FactoryButtons b in Use(table)) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.DryRack))) yield return b;
        }

        /// <summary>Clear two heaps of boards, build table, rack and bed, salt the catch and sow.</summary>
        public IEnumerable<FactoryButtons> FirstDay()
        {
            foreach (FactoryButtons b in Clear(4, 5)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.SaltTable, 4, 5)) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.DryRack, 7, 4)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SaltAndHang()) yield return b;
            foreach (FactoryButtons b in Clear(7, 6)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.GardenBed, 7, 6)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            LotThing bed = The(LotKind.GardenBed);
            foreach (FactoryButtons b in Use(bed)) yield return b;
            foreach (FactoryButtons b in Use(bed)) yield return b;
        }

        /// <summary>The dried fish to the gate, water, the junk away and hens in its place.</summary>
        public IEnumerable<FactoryButtons> SecondDay()
        {
            foreach (FactoryButtons b in Use(The(LotKind.DryRack))) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.SellTable))) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.GardenBed))) yield return b;
            foreach (FactoryButtons b in SaltAndHang()) yield return b;
            foreach (FactoryButtons b in Clear(0, 5)) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.StoreBox))) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
            foreach (FactoryButtons b in SetDown(LotKind.HenPen, 0, 5)) yield return b;
            foreach (FactoryButtons b in Clipboard()) yield return b;
        }

        /// <summary>The radishes and the egg to the gate, and the coins out of the tin.</summary>
        public IEnumerable<FactoryButtons> ThirdDay()
        {
            LotThing table = The(LotKind.SellTable);
            foreach (FactoryButtons b in Use(The(LotKind.GardenBed))) yield return b;
            foreach (FactoryButtons b in Use(table)) yield return b;
            foreach (FactoryButtons b in Use(The(LotKind.HenPen))) yield return b;
            foreach (FactoryButtons b in Use(table)) yield return b;
            foreach (FactoryButtons b in Use(table)) yield return b;
        }

        public IEnumerable<FactoryButtons> ThreeDays()
        {
            foreach (FactoryButtons b in FirstDay()) yield return b;
            foreach (FactoryButtons b in Sleep()) yield return b;
            foreach (FactoryButtons b in SecondDay()) yield return b;
            foreach (FactoryButtons b in Sleep()) yield return b;
            foreach (FactoryButtons b in ThirdDay()) yield return b;
            foreach (FactoryButtons b in Sleep()) yield return b;
        }
    }
}
