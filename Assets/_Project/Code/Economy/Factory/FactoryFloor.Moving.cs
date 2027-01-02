using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    public sealed partial class FactoryFloor
    {
        private readonly struct Move
        {
            public readonly int Piece;
            public readonly FloorCell At;
            public readonly Facing Facing;
            public Move(int piece, FloorCell at, Facing facing) { Piece = piece; At = at; Facing = facing; }
        }

        /// <summary>The holder's own moves since the clipboard came off its nail. Hanging it up forgets them.</summary>
        private readonly List<Move> _moves = new List<Move>();
        public int MovesToUndo => _moves.Count;

        /// <summary>The only door for a person's wishes. A refusal changes nothing.</summary>
        public FloorAnswer Do(in FloorOrder order)
        {
            FloorTouched();
            Person person = FindPerson(order.Who);
            if (person == null || person.IsWorker) return FloorAnswer.UnknownPerson;
            FactoryPiece piece = null;
            if (NeedsPiece(order.Kind))
            {
                piece = Find(order.Piece);
                if (piece == null) return FloorAnswer.NoSuchPiece;
                if (order.Kind != FloorOrderKind.StepUp && !InReach(person, piece)) return FloorAnswer.OutOfReach;
            }
            bool moves = order.Kind == FloorOrderKind.Grab || order.Kind == FloorOrderKind.Push ||
                         order.Kind == FloorOrderKind.LetGo || order.Kind == FloorOrderKind.Turn ||
                         order.Kind == FloorOrderKind.Undo || order.Kind == FloorOrderKind.HangClipboard;
            bool hasClipboard = ClipboardHolder == person.Name;
            if (moves && !hasClipboard) return FloorAnswer.NeedsClipboard;
            if (IsHandWork(order.Kind) && hasClipboard) return FloorAnswer.HandsBusy;

            FloorAnswer answer;
            switch (order.Kind)
            {
                case FloorOrderKind.TakeClipboard: answer = TakeClipboard(person); break;
                case FloorOrderKind.HangClipboard: answer = HangUp(); break;
                case FloorOrderKind.Grab: answer = Grab(person, piece); break;
                case FloorOrderKind.Push: answer = Push(person, order.Way); break;
                case FloorOrderKind.LetGo: answer = LetGo(person); break;
                case FloorOrderKind.Turn: answer = Turn(person, piece); break;
                case FloorOrderKind.Undo: answer = Undo(person); break;
                case FloorOrderKind.StepUp: answer = StepUp(person, piece); break;
                case FloorOrderKind.StepAway: answer = StepAway(person); break;
                case FloorOrderKind.StartWork:
                    if (person.Post == null) return FloorAnswer.NoPost;
                    if (person.Carrying != FactoryGoods.None) return FloorAnswer.HandsBusy;
                    person.Working = true; return FloorAnswer.Done;
                case FloorOrderKind.StopWork: person.Working = false; return FloorAnswer.Done;
                case FloorOrderKind.PickUp: answer = PickUp(person, piece); break;
                case FloorOrderKind.PutIn: answer = PutIn(person, piece); break;
                case FloorOrderKind.SetDown: answer = SetDown(person); break;
                default: answer = Leave(person); break;
            }
            if (answer == FloorAnswer.Done) PlaceAside();
            return answer;
        }

        private static bool NeedsPiece(FloorOrderKind kind)
            => kind == FloorOrderKind.Grab || kind == FloorOrderKind.Turn || kind == FloorOrderKind.StepUp ||
               kind == FloorOrderKind.PickUp || kind == FloorOrderKind.PutIn;

        private static bool IsHandWork(FloorOrderKind kind)
            => kind == FloorOrderKind.StepUp || kind == FloorOrderKind.StartWork || kind == FloorOrderKind.PickUp ||
               kind == FloorOrderKind.PutIn;

        /// <summary>What a push one square this way would meet. Draws the whole or the broken outline.</summary>
        public FloorAnswer PushWouldBe(string who, Facing way)
        {
            Person person = FindPerson(who);
            return person?.Pushing == null ? FloorAnswer.NotHolding : PushAnswer(person, way, out _);
        }

        /// <summary>What a quarter turn would meet.</summary>
        public FloorAnswer TurnWouldBe(int pieceId)
        {
            FactoryPiece piece = Find(pieceId);
            if (piece == null) return FloorAnswer.NoSuchPiece;
            if (piece.Spec.Fixed) return FloorAnswer.FixedInPlace;
            FloorAnswer answer = Landing(piece, piece.At, piece.Facing.Clockwise(), null);
            return answer == FloorAnswer.Done ? WaysAfter(piece, piece.At, piece.Facing.Clockwise(), null, default) : answer;
        }

        private bool Far(FloorCell a, FloorCell b)
            => Math.Abs(a.Col - b.Col) > Spec.ReachSquares || Math.Abs(a.Row - b.Row) > Spec.ReachSquares;

        private bool InReach(Person person, FactoryPiece piece)
        {
            for (int along = 0; along < piece.Spec.Length; along++)
                for (int side = 0; side < piece.Spec.Depth; side++)
                    if (!Far(person.Cell, piece.Square(along, side))) return true;
            return piece.Spec.HasStandingSquare && person.Cell.Equals(piece.StandingSquare);
        }

        private FloorAnswer TakeClipboard(Person person)
        {
            if (ClipboardHolder == person.Name) return FloorAnswer.Done;
            if (ClipboardHolder != null) return FloorAnswer.SomeoneHasClipboard;
            if (person.Carrying != FactoryGoods.None) return FloorAnswer.HandsBusy;
            if (person.Post != null) StepAway(person);
            ClipboardHolder = person.Name;
            _moves.Clear();
            return FloorAnswer.Done;
        }

        private FloorAnswer HangUp()
        {
            Person holder = FindPerson(ClipboardHolder);
            if (holder?.Pushing != null) LetGo(holder);
            ClipboardHolder = null;
            _moves.Clear();
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        private FloorAnswer Grab(Person person, FactoryPiece piece)
        {
            if (person.Pushing == piece) return FloorAnswer.Done;
            if (person.Pushing != null) return FloorAnswer.HandsBusy;
            if (piece.Spec.Fixed) return FloorAnswer.FixedInPlace;
            if (piece.Pusher != null) return FloorAnswer.HeldBySomeone;
            piece.Pusher = person.Name;
            person.Pushing = piece;
            person.PushedFrom = piece.At;
            return FloorAnswer.Done;
        }

        private FloorAnswer Push(Person person, Facing way)
        {
            if (person.Pushing == null) return FloorAnswer.NotHolding;
            FactoryPiece piece = person.Pushing;
            FloorAnswer answer = PushAnswer(person, way, out FloorCell stand);
            if (answer == FloorAnswer.Done) answer = Shift(piece, piece.At.Step(way), piece.Facing, way);
            if (answer != FloorAnswer.Done) { Tell(FloorEventKind.Refused, piece); return answer; }
            person.Cell = stand;
            Tell(FloorEventKind.Moved, piece);
            return FloorAnswer.Done;
        }

        private FloorAnswer PushAnswer(Person person, Facing way, out FloorCell stand)
        {
            FactoryPiece piece = person.Pushing;
            FloorCell to = piece.At.Step(way);
            stand = person.Cell.Step(way);
            FloorAnswer answer = Landing(piece, to, piece.Facing, person);
            if (answer != FloorAnswer.Done) return answer;
            FactoryPiece underFoot = On(stand);
            bool walks = stand.Col >= 0 && stand.Col < Spec.Cols && stand.Row >= 0 && stand.Row <= Spec.Rows &&
                         (underFoot == null || underFoot == piece) && !piece.CoversFrom(to, piece.Facing, stand);
            if (!walks) return FloorAnswer.NoRoomToWalk;
            return WaysAfter(piece, to, piece.Facing, person, stand);
        }

        private FloorAnswer LetGo(Person person)
        {
            FactoryPiece piece = person.Pushing;
            if (piece == null) return FloorAnswer.NotHolding;
            piece.Pusher = null;
            person.Pushing = null;
            if (!piece.At.Equals(person.PushedFrom)) _moves.Add(new Move(piece.Id, person.PushedFrom, piece.Facing));
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        private FloorAnswer Turn(Person person, FactoryPiece piece)
        {
            if (piece.Pusher != null) return FloorAnswer.HeldBySomeone;
            FloorAnswer answer = TurnWouldBe(piece.Id);
            if (answer != FloorAnswer.Done) { Tell(FloorEventKind.Refused, piece); return answer; }
            _moves.Add(new Move(piece.Id, piece.At, piece.Facing));
            TurnTo(piece, piece.Facing.Clockwise());
            return FloorAnswer.Done;
        }

        /// <summary>
        /// A turned piece keeps its goods: it never left its square. A tray on a belt comes to rest in the
        /// middle, the one spot that is the same whichever way the arrow points.
        /// </summary>
        private void TurnTo(FactoryPiece piece, Facing facing)
        {
            Rest(piece, piece.At, facing);
            if (piece.Kind == FactoryPieceKind.Belt)
            {
                int middle = piece.Spec.WorkMs / 2;
                piece.ProgressMs = Math.Min(piece.ProgressMs, middle - middle % Spec.StepMs);
                piece.EnteredWay = facing;
            }
            Tell(FloorEventKind.Turned, piece);
            AfterMoving(piece);
        }

        private FloorAnswer Undo(Person person)
        {
            if (person.Pushing != null) LetGo(person);
            while (_moves.Count > 0)
            {
                Move move = _moves[_moves.Count - 1];
                FactoryPiece piece = Find(move.Piece);
                if (piece == null) { _moves.RemoveAt(_moves.Count - 1); continue; }   // a tote emptied since
                FloorAnswer answer = Landing(piece, move.At, move.Facing, person);
                if (answer == FloorAnswer.Done && KeepsWaysOpen) answer = WaysAfter(piece, move.At, move.Facing, null, default);
                if (answer == FloorAnswer.Done && !move.At.Equals(piece.At))
                    answer = Shift(piece, move.At, move.Facing, null);
                else if (answer == FloorAnswer.Done) TurnTo(piece, move.Facing);
                if (answer != FloorAnswer.Done) { Tell(FloorEventKind.Refused, piece); return answer; }
                _moves.RemoveAt(_moves.Count - 1);
                if (piece.Covers(person.Cell)) StepClear(person);
                return FloorAnswer.Done;
            }
            return FloorAnswer.NothingToUndo;
        }

        /// <summary>Whoever pushed a piece away stands where it came from, so undoing moves them aside.</summary>
        private void StepClear(Person person)
        {
            person.Cell = _room.NearestFree(person.Cell);
        }

        /// <summary>
        /// May this piece rest here? The person pushing it does not block it. The order of the answers is
        /// fixed, so a square with two faults always names the same one.
        /// </summary>
        private FloorAnswer Landing(FactoryPiece piece, FloorCell at, Facing facing, Person mover)
        {
            FloorAnswer worst = FloorAnswer.Done;
            for (int along = 0; along < piece.Spec.Length; along++)
                for (int side = 0; side < piece.Spec.Depth; side++)
                {
                    FloorCell cell = FactoryPiece.SquareFrom(at, facing, along, side);
                    if (!OnFloor(cell)) return FloorAnswer.Wall;
                    FactoryPiece there = On(cell);
                    if (there != null && there != piece) worst = FloorAnswer.PieceInTheWay;
                    else if (worst != FloorAnswer.PieceInTheWay && UnderALeaf(cell, piece)) worst = FloorAnswer.PieceInTheWay;
                    else if (worst == FloorAnswer.Done && IsDoorMark(cell)) worst = FloorAnswer.DoorMark;
                    else if (worst == FloorAnswer.Done && SomebodyOn(cell, mover)) worst = FloorAnswer.PersonInTheWay;
                }
            for (int along = 0; piece.IsGate && piece.WalkedOver && along < piece.Spec.Length; along++)
            {
                FactoryPiece behind = On(FactoryPiece.SquareFrom(at, facing, along, -1));
                if (behind != null && behind != piece) return FloorAnswer.PieceInTheWay;
            }
            return worst;
        }

        /// <summary>Does the leaf of an open gate stand over this square?</summary>
        private bool UnderALeaf(FloorCell cell, FactoryPiece moving)
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece gate = _pieces[i];
                if (gate == moving || !gate.WalkedOver || !gate.IsGate) continue;
                for (int along = 0; along < gate.Spec.Length; along++) if (gate.Square(along, -1).Equals(cell)) return true;
            }
            return false;
        }

        /// <summary>Does anything else stand on this square that the floor itself knows nothing of, such as a parked machine? Null: nothing does.</summary>
        public System.Func<FloorCell, bool> Taken;

        /// <summary>Somebody at the controls is never pushed about. Workers step off by themselves.</summary>
        private bool SomebodyOn(FloorCell cell, Person mover)
        {
            if (Taken != null && Taken(cell)) return true;
            for (int i = 0; i < _people.Count; i++)
                if (_people[i] != mover && !_people[i].IsWorker && _people[i].Cell.Equals(cell)) return true;
            return false;
        }

        private bool AnybodyOn(FloorCell cell)
        {
            for (int i = 0; i < _people.Count; i++) if (_people[i].Cell.Equals(cell)) return true;
            return false;
        }

        private readonly List<FloorCell> _stood = new List<FloorCell>(), _stands = new List<FloorCell>();

        private readonly List<int> _cutOff = new List<int>();

        /// <summary>
        /// The ways once this piece stands there, on squares that are free: does everybody still get out, and where
        /// ways are kept open, is everything still reached that is reached now?
        /// </summary>
        private FloorAnswer WaysAfter(FactoryPiece piece, FloorCell at, Facing facing, Person mover, FloorCell moverAfter)
        {
            if (ShutsIn(piece, at, facing, mover, moverAfter)) return FloorAnswer.ShutsSomeoneIn;
            if (!KeepsWaysOpen) return FloorAnswer.Done;
            int moving = Find(piece.Id) == piece ? piece.Id : -1;
            _room.WouldCutOff(piece.Spec.Shape, at, facing, moving, _cutOff, out bool itself);
            return _cutOff.Count > 0 || (itself && (moving < 0 || _room.Reached(moving))) ? FloorAnswer.BlocksTheWay : FloorAnswer.Done;
        }

        /// <summary>Would anybody who can get out now have no way out? The one pushing ends up on another square.</summary>
        private bool ShutsIn(FactoryPiece piece, FloorCell at, Facing facing, Person mover, FloorCell moverAfter)
        {
            _stood.Clear(); _stands.Clear();
            for (int i = 0; i < _people.Count; i++)
            {
                Person person = _people[i];
                if (person.IsWorker && (person.Post == piece || piece.CoversFrom(at, facing, person.Cell))) continue;   // steps along, or off
                _stood.Add(person.Cell);
                _stands.Add(person == mover ? moverAfter : person.Cell);
            }
            return _room.May(piece.Spec.Shape, at, facing, Find(piece.Id) == piece ? piece.Id : -1, _stood, _stands) == MayStand.ShutsPersonIn;
        }

        /// <summary>Move a piece to another square, leaving whatever stood on it in a tote behind.</summary>
        private FloorAnswer Shift(FactoryPiece piece, FloorCell to, Facing facing, Facing? along)
        {
            FloorCell from = piece.At;
            Facing before = piece.Facing;
            Rest(piece, to, facing);
            bool rides = piece.Kind == FactoryPieceKind.Tote || piece.Kind == FactoryPieceKind.CrateStand;   // a crate stays on its stand
            if (!rides && piece.TraysHere > 0)
            {
                if (!TryTote(from, piece, along, piece.CountOf(FactoryGoods.MuddyTray),
                        piece.CountOf(FactoryGoods.RinsedTray), piece.CountOf(FactoryGoods.PackedLayer)))
                {
                    Rest(piece, from, before);
                    return FloorAnswer.NoRoomForGoods;
                }
                piece.ClearGoods();
            }
            piece.ProgressMs = 0;
            AfterMoving(piece);
            return FloorAnswer.Done;
        }

        private void AfterMoving(FactoryPiece piece)
        {
            int before = Joints(piece);
            Person at = piece.AtPost;
            if (at != null && at.IsWorker) at.Cell = piece.StandingSquare;
            else if (at != null && !at.Cell.Equals(piece.StandingSquare)) LeavePost(at);
            WorkersStepOff();
            Relink();
            if (Joints(piece) > before) Tell(FloorEventKind.Joined, piece);
        }

        private static int Joints(FactoryPiece piece) => (piece.Next == null ? 0 : 1) + piece.FeederCount;

        /// <summary>
        /// Goods go to the nearest free square, or into a tote already standing there with room. First
        /// choice keeps clear of the path being pushed and of every place somebody has to stand.
        /// </summary>
        private bool TryTote(FloorCell near, FactoryPiece moving, Facing? along, int muddy, int rinsed, int layers)
        {
            const int Passes = 3;
            for (int pass = 0; pass < Passes; pass++)
            {
                int best = -1, bestAway = int.MaxValue;
                for (int i = 0; i < _map.Length; i++)
                {
                    var cell = new FloorCell(i % Spec.Cols, i / Spec.Cols);
                    int dx = cell.Col - near.Col, dy = cell.Row - near.Row, away = dx * dx + dy * dy;
                    if (away >= bestAway || IsDoorMark(cell)) continue;
                    FactoryPiece there = _map[i];
                    if (there != null && (there.Kind != FactoryPieceKind.Tote || there.Pusher != null ||
                                          there.TraysHere + muddy + rinsed + layers > there.Spec.Holds)) continue;
                    if (there == null && (AnybodyOn(cell) || (pass < 1 && InPath(cell, near, moving, along)) ||
                                          (pass < 2 && IsStandingSquare(cell)))) continue;
                    best = i; bestAway = away;
                }
                if (best < 0) continue;
                FactoryPiece tote = _map[best];
                if (tote == null)
                {
                    if (muddy + rinsed + layers > Spec.Tote.Holds) return false;
                    tote = new FactoryPiece(_lastPieceId + 1, Spec.Tote, new FloorCell(best % Spec.Cols, best / Spec.Cols), Facing.Right);
                    Add(tote);
                }
                tote.AddHeld(FactoryGoods.MuddyTray, muddy);
                tote.AddHeld(FactoryGoods.RinsedTray, rinsed);
                tote.AddHeld(FactoryGoods.PackedLayer, layers);
                Tell(FloorEventKind.ToteSet, tote);
                return true;
            }
            return false;
        }

        private static bool InPath(FloorCell cell, FloorCell from, FactoryPiece moving, Facing? along)
        {
            if (moving == null) return false;
            for (int a = 0; a < moving.Spec.Length; a++)
                for (int s = 0; s < moving.Spec.Depth; s++)
                {
                    FloorCell old = FactoryPiece.SquareFrom(from, moving.Facing, a, s);
                    if (old.Equals(cell)) return true;
                    if (along == null) continue;
                    bool sideways = along == Facing.Right || along == Facing.Left;
                    if (sideways ? old.Row == cell.Row : old.Col == cell.Col) return true;
                }
            return false;
        }

        private bool IsStandingSquare(FloorCell cell)
        {
            for (int i = 0; i < _pieces.Count; i++)
                if (_pieces[i].Spec.HasStandingSquare && _pieces[i].StandingSquare.Equals(cell)) return true;
            return false;
        }
    }
}
