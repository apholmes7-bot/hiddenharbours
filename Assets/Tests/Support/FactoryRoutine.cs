using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>
    /// Works the test floor through the same buttons a person has: it walks at walking pace, holds, taps and
    /// lets go, and between two presses it needs as long as a hand does. So what it measures is a round
    /// somebody could play, not a sum.
    /// </summary>
    public sealed class FactoryRoutine
    {
        /// <summary>Between seeing something finished and doing the next thing.</summary>
        public float HandSeconds = 0.15f;

        private readonly FactoryFloor _floor;
        private readonly FactoryWalker _me;
        public bool Runs;
        public float Seconds { get; private set; }

        public FactoryRoutine(FactoryFloor floor, FactoryWalker me) { _floor = floor; _me = me; }

        /// <summary>The buttons for the next frame; nothing pressed once the round is over.</summary>
        public FactoryButtons Next(IEnumerator<FactoryButtons> round, float seconds) => Next(round, seconds, out _);

        public FactoryButtons Next(IEnumerator<FactoryButtons> round, float seconds, out bool more)
        {
            _frame = seconds;
            Seconds += seconds;
            more = round.MoveNext();
            if (!more) return default;
            FactoryButtons b = round.Current;
            // The rounds are written in the floor's own ways; buttons are pressed as the screen shows it.
            _me.Frame.ToScreen(b.Across, b.Down, out b.Across, out b.Down);
            return b;
        }

        private float _frame = 1f / 60f;

        private FactoryPiece First(FactoryPieceKind kind)
        {
            for (int i = 0; i < _floor.PieceCount; i++) if (_floor.PieceAt(i).Kind == kind) return _floor.PieceAt(i);
            throw new InvalidOperationException("no " + kind);
        }

        public long Packed
        {
            get
            {
                long total = (long)_floor.CratesShipped * _floor.LayersPerCrate;
                for (int i = 0; i < _floor.PieceCount; i++)
                    if (_floor.PieceAt(i).Kind == FactoryPieceKind.CrateStand) total += _floor.PieceAt(i).LayersHeld;
                return total;
            }
        }

        public IEnumerable<FactoryButtons> Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += _frame) yield return default;
        }

        public IEnumerable<FactoryButtons> WalkTo(float across, float down)
        {
            for (int guard = 0; guard * _frame < 50f; guard++)
            {
                float dx = across - _me.Across, dy = down - _me.Down;
                if (Math.Abs(dx) < 0.08f && Math.Abs(dy) < 0.08f) yield break;
                yield return new FactoryButtons
                {
                    Across = Math.Abs(dx) < 0.06f ? 0f : Math.Sign(dx) * Math.Min(1f, Math.Abs(dx) * 8f),
                    Down = Math.Abs(dy) < 0.06f ? 0f : Math.Sign(dy) * Math.Min(1f, Math.Abs(dy) * 8f), Run = Runs
                };
            }
            throw new InvalidOperationException("never got to " + across + "," + down + ", stuck at " + _me.Across + "," + _me.Down);
        }

        public IEnumerable<FactoryButtons> Tap()
        {
            for (int i = 0; i < 4; i++) yield return new FactoryButtons { Act = true };
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        /// <summary>Hold the button at a station until this is true.</summary>
        public IEnumerable<FactoryButtons> HoldUntil(Func<bool> done)
        {
            // Counted in seconds: a fast screen draws many frames in one.
            for (float held = 0f; !done(); held += _frame)
            {
                if (held > 100f) throw new InvalidOperationException("the work never ends");
                yield return new FactoryButtons { Act = true };
            }
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        public IEnumerable<FactoryButtons> GoTo(FactoryPieceKind kind)
        {
            FloorCell stand = First(kind).StandingSquare;
            // Up against the wall there are machines on both sides, so go along first and in last.
            if (stand.Row + 1f < _me.Down)
                foreach (FactoryButtons b in WalkTo(stand.Col + 0.5f, _me.Down)) yield return b;
            foreach (FactoryButtons b in WalkTo(stand.Col + 0.5f, stand.Row + 0.5f)) yield return b;
            foreach (FactoryButtons b in FaceBack()) yield return b;
        }

        /// <summary>Hold and walk until the piece has gone this many squares, then let go.</summary>
        public IEnumerable<FactoryButtons> Shove(Facing way, int squares)
        {
            var step = new FloorCell(0, 0).Step(way);
            for (int guard = 0; _me.Holding == null; guard++)
            {
                if (guard * _frame > 1f) throw new InvalidOperationException("got no hold: " + _me.LastAnswer);
                yield return new FactoryButtons { Act = true };
            }
            FactoryPiece piece = _me.Holding;
            FloorCell goal = piece.At.Step(way, squares);
            for (int guard = 0; !piece.At.Equals(goal) || _me.SlideLeft > 0f; guard++)
            {
                if (guard * _frame > 20f) throw new InvalidOperationException("it would not go: " + _me.LastAnswer);
                bool there = piece.At.Equals(goal);
                yield return new FactoryButtons { Act = true, Across = there ? 0 : step.Col, Down = there ? 0 : step.Row };
            }
            foreach (FactoryButtons b in Wait(HandSeconds)) yield return b;
        }

        /// <summary>One person, no belts: wash, carry, pack.</summary>
        public IEnumerable<FactoryButtons> ByHand(int trays)
        {
            FactoryPiece trough = First(FactoryPieceKind.WashTrough), table = First(FactoryPieceKind.PackingTable);
            for (int i = 0; i < trays; i++)
            {
                foreach (FactoryButtons b in GoTo(FactoryPieceKind.WashTrough)) yield return b;
                foreach (FactoryButtons b in HoldUntil(() => trough.Finished != FactoryGoods.None)) yield return b;
                foreach (FactoryButtons b in Tap()) yield return b;
                foreach (FactoryButtons b in GoTo(FactoryPieceKind.PackingTable)) yield return b;
                foreach (FactoryButtons b in Tap()) yield return b;
                long before = Packed;
                foreach (FactoryButtons b in HoldUntil(() => Packed > before || table.Finished != FactoryGoods.None)) yield return b;
                if (table.Finished == FactoryGoods.None) continue;
                // The table stands apart from the crate: the packed layer is carried across as well.
                FloorCell crate = First(FactoryPieceKind.CrateStand).At;
                foreach (FactoryButtons b in Tap()) yield return b;
                foreach (FactoryButtons b in WalkTo(crate.Col + 0.5f, _me.Down)) yield return b;
                foreach (FactoryButtons b in WalkTo(crate.Col + 0.5f, crate.Row + 1.5f)) yield return b;
                foreach (FactoryButtons b in FaceBack()) yield return b;
                foreach (FactoryButtons b in Tap()) yield return b;
            }
        }

        private static IEnumerable<FactoryButtons> FaceBack()
        {
            for (int i = 0; i < 2; i++) yield return new FactoryButtons { Down = -0.2f };
        }

        private IEnumerable<FactoryButtons> Along(params float[] corners)
        {
            for (int i = 0; i < corners.Length; i += 2)
                foreach (FactoryButtons b in WalkTo(corners[i], corners[i + 1])) yield return b;
            foreach (FactoryButtons b in FaceBack()) yield return b;
        }

        /// <summary>From the line apart to the line whole: two pushes and one turn, clipboard and all.</summary>
        public IEnumerable<FactoryButtons> PutTheLineRight()
        {
            foreach (FactoryButtons b in Along(_me.Across, 2.5f, 0.5f, 2.5f, 0.5f, 1.5f)) yield return b;
            foreach (FactoryButtons b in Tap()) yield return b;
            foreach (FactoryButtons b in Along(0.5f, 2.5f, 7.5f, 4.5f)) yield return b;
            foreach (FactoryButtons b in Shove(Facing.Up, 2)) yield return b;
            foreach (FactoryButtons b in Along(7.5f, 4.5f, 8.5f, 4.5f)) yield return b;
            foreach (FactoryButtons b in Shove(Facing.Up, 2)) yield return b;
            foreach (FactoryButtons b in Along(5.5f, 2.5f)) yield return b;
            foreach (FactoryButtons b in Tap()) yield return b;
            foreach (FactoryButtons b in Along(0.5f, 2.5f, 0.5f, 1.5f)) yield return b;
            foreach (FactoryButtons b in Tap()) yield return b;
            foreach (FactoryButtons b in Along(0.5f, 2.5f)) yield return b;
        }

        private const float NailAcross = 0.5f, NailDown = 0.5f, Aisle = 4.5f;

        /// <summary>To the nail and press: the clipboard comes off it or goes back.</summary>
        public IEnumerable<FactoryButtons> ToTheNail()
        {
            foreach (FactoryButtons b in Along(_me.Across, Aisle, NailAcross, Aisle, NailAcross, NailDown)) yield return b;
            foreach (FactoryButtons b in Tap()) yield return b;
        }

        /// <summary>From the nail to this square of the aisle, then look at the machines.</summary>
        public IEnumerable<FactoryButtons> ToTheAisle(float across, float down)
            => Along(NailAcross, Aisle, across, Aisle, across, down);

        /// <summary>One person with the belt: wind, wash until the line is full, then pack what has come.</summary>
        public IEnumerable<FactoryButtons> WithTheBelt(int trays)
        {
            FactoryPiece trough = First(FactoryPieceKind.WashTrough), table = First(FactoryPieceKind.PackingTable),
                crank = First(FactoryPieceKind.Crank);
            long goal = Packed + trays;
            while (Packed < goal)
            {
                if (_floor.WeightMs < crank.Spec.RunMs / 3)
                {
                    foreach (FactoryButtons b in GoTo(FactoryPieceKind.Crank)) yield return b;
                    foreach (FactoryButtons b in HoldUntil(() => _floor.WeightMs >= crank.Spec.RunMs - 200)) yield return b;
                }
                int room = Math.Max(0, _floor.Waiting - (int)(goal - Packed - OnTheLine()));
                foreach (FactoryButtons b in GoTo(FactoryPieceKind.WashTrough)) yield return b;
                foreach (FactoryButtons b in HoldUntil(() => _floor.WeightMs == 0 || (_floor.Waiting <= room && trough.Goods == FactoryGoods.None) ||
                             (trough.Finished != FactoryGoods.None && trough.ProgressMs >= trough.Spec.WorkMs))) yield return b;
                foreach (FactoryButtons b in GoTo(FactoryPieceKind.PackingTable)) yield return b;
                float empty = 0f;
                foreach (FactoryButtons b in HoldUntil(() =>
                         {
                             empty = table.Goods == FactoryGoods.None ? empty + _frame : 0f;
                             return Packed >= goal || empty > 1.2f || (_floor.WeightMs == 0 && table.Goods == FactoryGoods.None);
                         })) yield return b;
            }
        }

        private long OnTheLine()
        {
            long total = 0;
            for (int i = 0; i < _floor.PieceCount; i++)
            {
                FactoryPiece piece = _floor.PieceAt(i);
                if (piece.Kind == FactoryPieceKind.Belt || piece.Kind == FactoryPieceKind.PackingTable || piece.Kind == FactoryPieceKind.WashTrough)
                    total += piece.TraysHere;
            }
            return total;
        }

        /// <summary>One person washes and winds; a second one stands at the table.</summary>
        public IEnumerable<FactoryButtons> WithASecondWorker(int trays)
        {
            FactoryPiece crank = First(FactoryPieceKind.Crank);
            long goal = Packed + trays;
            while (Packed < goal)
            {
                if (_floor.WeightMs < crank.Spec.RunMs / 6)
                {
                    foreach (FactoryButtons b in GoTo(FactoryPieceKind.Crank)) yield return b;
                    foreach (FactoryButtons b in HoldUntil(() => _floor.WeightMs >= crank.Spec.RunMs - 200)) yield return b;
                }
                foreach (FactoryButtons b in GoTo(FactoryPieceKind.WashTrough)) yield return b;
                foreach (FactoryButtons b in HoldUntil(() => Packed >= goal || _floor.WeightMs < crank.Spec.RunMs / 6)) yield return b;
            }
        }
    }
}
