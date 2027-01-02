using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// The one place where every push, turn and tray is decided. It knows no scene and no screen: people
    /// are names, time is handed in, and the same start with the same orders gives the same floor.
    ///
    /// <para>There is one count of the goods. The trays a watcher sees are the trays that are counted, and
    /// a floor nobody watches runs through exactly the same steps, only all at once.</para>
    /// </summary>
    public sealed partial class FactoryFloor
    {
        private const int EventsKept = 64;

        public FactoryFloorSpec Spec { get; }
        /// <summary>
        /// Nothing may be put where it cuts something off. A factory lets it stand and shows the trouble; a lot has
        /// one pair of hands and nobody who shakes their head at it, so there it is refused.
        /// </summary>
        public bool KeepsWaysOpen { get; }

        private readonly List<FactoryPiece> _pieces = new List<FactoryPiece>();
        private readonly FactoryPiece[] _map;
        private readonly PlacingRoom _room;
        private readonly FloorEvent[] _events = new FloorEvent[EventsKept];
        private int _lastPieceId;
        private FactoryPiece _crank;

        /// <summary>Muddy trays waiting to be washed.</summary>
        public int Waiting { get; private set; }
        /// <summary>Full crates in the shipping corner.</summary>
        public int CratesShipped { get; private set; }
        public int CratesRoom { get; private set; }
        /// <summary>The person carrying the clipboard, or null when it hangs on its nail.</summary>
        public string ClipboardHolder { get; private set; }
        public long NowMs { get; private set; }
        /// <summary>How much longer the weight will drive the belts.</summary>
        public int WeightMs { get; private set; }
        /// <summary>Counts every event since the start; a reader keeps its own place.</summary>
        public long EventCount { get; private set; }

        /// <summary>The floor as feet see it. It has one row more than the floor: the strip along the open front.</summary>
        public PlacingRoom Room => _room;

        public int PieceCount => _pieces.Count;
        public FactoryPiece PieceAt(int index) => _pieces[index];
        public bool BeltsRun => ClipboardHolder == null && _crank != null && (WeightMs > 0 || CrewKeepsItWound);

        public FactoryFloor(FactoryFloorSpec spec, int waiting = 0, IEnumerable<FloorCell> doorMarks = null, bool keepsWaysOpen = false)
        {
            KeepsWaysOpen = keepsWaysOpen;
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (waiting < 0) throw new ArgumentOutOfRangeException(nameof(waiting));
            Waiting = waiting;
            CratesRoom = spec.ShippingRoom;
            _map = new FactoryPiece[spec.Cols * spec.Rows];
            _room = new PlacingRoom(spec.Cols, spec.Rows + 1);
            for (int col = 0; col < spec.Cols; col++)
            {
                _room.SetGround(new FloorCell(col, spec.Rows), Ground.KeptFree);
                _room.AddWayIn(new FloorCell(col, spec.Rows), true);
            }
            if (doorMarks == null) return;
            foreach (FloorCell cell in doorMarks)
            {
                if (!OnFloor(cell)) throw new ArgumentOutOfRangeException(nameof(doorMarks), cell + " is off the floor.");
                _room.SetGround(cell, Ground.KeptFree);
            }
        }

        /// <summary>Set a piece down while the floor is being laid out, before anybody works on it.</summary>
        public FactoryPiece Place(FactoryPieceSpec spec, FloorCell at, Facing facing)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (spec.Kind == FactoryPieceKind.Tote) throw new ArgumentException("Totes come from spilled goods.");
            if (!Spec.KeepsTime(spec)) throw new ArgumentException(spec.Id + " does not keep the floor's time.");
            if (spec.Kind == FactoryPieceKind.Crank && _crank != null) throw new ArgumentException("One crank drives a floor.");
            var piece = new FactoryPiece(_lastPieceId + 1, spec, at, facing);
            FloorAnswer answer = Landing(piece, at, facing, null);
            if (answer != FloorAnswer.Done) throw new ArgumentException(spec.Id + " does not fit at " + at + ": " + answer);
            Add(piece);
            if (spec.Kind == FactoryPieceKind.Crank) _crank = piece;
            Relink();
            return piece;
        }

        /// <summary>Are its squares free, whatever ways it would close?</summary>
        internal bool HasGroundFor(FactoryPieceSpec spec, FloorCell at, Facing facing)
            => Landing(new FactoryPiece(0, spec, at, facing), at, facing, null) == FloorAnswer.Done;

        /// <summary>Would a new piece fit here now?</summary>
        public FloorAnswer WouldFit(FactoryPieceSpec spec, FloorCell at, Facing facing)
        {
            if (_trial == null || _trial.Spec != spec) _trial = new FactoryPiece(0, spec, at, facing);
            FloorAnswer answer = Landing(_trial, at, facing, null);
            return answer == FloorAnswer.Done ? WaysAfter(_trial, at, facing, null, default) : answer;
        }

        private FactoryPiece _trial;

        /// <summary>Set down a new fixture while people are about. A refusal changes nothing.</summary>
        public FloorAnswer Add(FactoryPieceSpec spec, FloorCell at, Facing facing, out FactoryPiece piece)
        {
            piece = null;
            if (spec == null || spec.Kind != FactoryPieceKind.Fixture) throw new ArgumentException("Only fixtures are added later.", nameof(spec));
            FloorAnswer answer = WouldFit(spec, at, facing);
            if (answer != FloorAnswer.Done) return answer;
            piece = new FactoryPiece(_lastPieceId + 1, spec, at, facing);
            Add(piece);
            Relink();
            return answer;
        }

        /// <summary>A fixture goes for good and its squares are free.</summary>
        public void TakeAway(FactoryPiece piece)
        {
            if (piece == null || piece.Kind != FactoryPieceKind.Fixture || Find(piece.Id) != piece)
                throw new ArgumentException("Only a fixture standing here can be taken away.", nameof(piece));
            if (piece.Pusher != null) LetGo(FindPerson(piece.Pusher));
            FloorTouched();
            Remove(piece);
            FillJobs(Spec.ChangeJobMs);
            Relink();
        }

        /// <summary>Goods already lying on a belt or table when the floor is laid out.</summary>
        public void StartWith(FactoryPiece piece, FactoryGoods goods)
        {
            if (piece == null || piece.Goods != FactoryGoods.None || goods == FactoryGoods.None ||
                (piece.Kind != FactoryPieceKind.Belt && !Suits(piece, goods)) || piece.Kind == FactoryPieceKind.CrateStand)
                throw new ArgumentException("These goods cannot start there.", nameof(goods));
            piece.Goods = goods;
            piece.ProgressMs = 0;
            FloorTouched();
        }

        /// <summary>How far the weight is wound when the floor is laid out.</summary>
        public void StartWound(int ms)
        {
            if (_crank == null || ms < 0 || ms > _crank.Spec.RunMs || ms % Spec.StepMs != 0)
                throw new ArgumentOutOfRangeException(nameof(ms));
            WeightMs = ms;
            FloorTouched();
        }

        public FactoryPiece Find(int id)
        {
            for (int i = 0; i < _pieces.Count; i++) if (_pieces[i].Id == id) return _pieces[i];
            return null;
        }

        public FactoryPiece On(FloorCell cell) => OnFloor(cell) ? _map[IndexOf(cell)] : null;
        public bool OnFloor(FloorCell cell) => cell.Col >= 0 && cell.Col < Spec.Cols && cell.Row >= 0 && cell.Row < Spec.Rows;
        public bool IsDoorMark(FloorCell cell) => OnFloor(cell) && _room.GroundAt(cell) == Ground.KeptFree;

        /// <summary>More muddy trays arrive.</summary>
        public void Deliver(int trays)
        {
            if (trays < 0) throw new ArgumentOutOfRangeException(nameof(trays));
            FloorTouched();
            Waiting = checked(Waiting + trays);
        }

        /// <summary>Finished crates leave, which makes room for more.</summary>
        public int CollectCrates(int most)
        {
            if (most < 0) throw new ArgumentOutOfRangeException(nameof(most));
            int taken = Math.Min(most, CratesShipped);
            FloorTouched();
            CratesShipped -= taken;
            return taken;
        }

        /// <summary>
        /// Every tray's worth on the floor, wherever it is and whatever it has become. Only a delivery or
        /// a collection may change it.
        /// </summary>
        public long TraysEverywhere()
        {
            long total = Waiting;
            for (int i = 0; i < _pieces.Count; i++) total += _pieces[i].TraysHere;
            for (int i = 0; i < _people.Count; i++) if (_people[i].Carrying != FactoryGoods.None) total++;
            total += _asideMuddy + _asideRinsed + _asideLayers;
            return total + (long)CratesShipped * LayersPerCrate;
        }

        /// <summary>Layers in one crate on this floor; 0 before a crate stand is placed.</summary>
        public int LayersPerCrate { get; private set; }

        /// <summary>Reads an event by its running number; false once it has been overwritten or never was.</summary>
        public bool TryReadEvent(long number, out FloorEvent happened)
        {
            bool kept = number >= 0 && number < EventCount && number >= EventCount - EventsKept;
            happened = kept ? _events[number % EventsKept] : default;
            return kept;
        }

        /// <summary>One number for the whole state, to compare two floors that should be equal.</summary>
        public ulong Fingerprint()
        {
            const ulong Start = 14695981039346656037UL;
            ulong hash = Start;
            Mix(ref hash, NowMs); Mix(ref hash, WeightMs); Mix(ref hash, Waiting);
            Mix(ref hash, CratesShipped); Mix(ref hash, ClipboardHolder);
            Mix(ref hash, _asideMuddy); Mix(ref hash, _asideRinsed); Mix(ref hash, _asideLayers);
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece p = _pieces[i];
                Mix(ref hash, p.Id); Mix(ref hash, p.At.Col); Mix(ref hash, p.At.Row); Mix(ref hash, (int)p.Facing);
                Mix(ref hash, (int)p.Goods); Mix(ref hash, p.ProgressMs); Mix(ref hash, (int)p.Finished);
                Mix(ref hash, p.MuddyHeld); Mix(ref hash, p.RinsedHeld); Mix(ref hash, p.LayersHeld);
                Mix(ref hash, p.Post); Mix(ref hash, p.Pusher);
                Mix(ref hash, p.Uses); Mix(ref hash, p.Worn ? 1 : 0);
            }
            for (int i = 0; i < _people.Count; i++)
            {
                Mix(ref hash, _people[i].Name); Mix(ref hash, (int)_people[i].Carrying);
                Mix(ref hash, _people[i].Working ? 1 : 0); Mix(ref hash, _people[i].ArrivesMs);
                Mix(ref hash, (int)_people[i].Errand); Mix(ref hash, _people[i].Cell.Col); Mix(ref hash, _people[i].Cell.Row);
            }
            return hash;
        }

        private static void Mix(ref ulong hash, long value)
        {
            const ulong Prime = 1099511628211UL;
            unchecked { hash = (hash ^ (ulong)value) * Prime; }
        }

        private static void Mix(ref ulong hash, string text)
        {
            Mix(ref hash, text == null ? -1 : text.Length);
            if (text != null) for (int i = 0; i < text.Length; i++) Mix(ref hash, text[i]);
        }

        private int IndexOf(FloorCell cell) => cell.Row * Spec.Cols + cell.Col;

        private void Add(FactoryPiece piece)
        {
            FloorTouched();
            _lastPieceId = piece.Id;
            _pieces.Add(piece);
            Mark(piece, piece);
            _room.Put(piece.Id, piece.Spec.Shape, piece.At, piece.Facing);
            piece.WalkedOver = piece.Spec.Shape.Pass == PassRule.Open;
            if (piece.Kind != FactoryPieceKind.CrateStand) return;
            if (LayersPerCrate != 0 && LayersPerCrate != piece.Spec.Holds)
                throw new ArgumentException("Every crate on one floor holds the same number of layers.");
            LayersPerCrate = piece.Spec.Holds;
        }

        private void Remove(FactoryPiece piece)
        {
            Mark(piece, null);
            _room.Remove(piece.Id);
            _pieces.Remove(piece);
        }

        private void Mark(FactoryPiece piece, FactoryPiece value)
        {
            for (int along = 0; along < piece.Spec.Length; along++)
                for (int side = 0; side < piece.Spec.Depth; side++)
                    _map[IndexOf(piece.Square(along, side))] = value;
        }

        /// <summary>The piece rests somewhere else now. Whether it may is asked before.</summary>
        private void Rest(FactoryPiece piece, FloorCell at, Facing facing)
        {
            Mark(piece, null);
            piece.At = at; piece.Facing = facing;
            Mark(piece, piece);
            _room.Move(piece.Id, at, facing);
        }

        private void Tell(FloorEventKind kind, FactoryPiece piece)
        {
            _events[EventCount % EventsKept] = new FloorEvent(kind, piece.Id, piece.At);
            EventCount++;
        }
    }
}
