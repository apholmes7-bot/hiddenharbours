using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    public sealed partial class FactoryFloor
    {
        /// <summary>Anybody on the floor: someone at the controls, or a worker who keeps at it alone.</summary>
        public sealed class Person
        {
            public string Name { get; }
            public bool IsWorker { get; }
            public FloorCell Cell { get; internal set; }
            public FactoryGoods Carrying { get; internal set; }
            /// <summary>The piece this person stands ready to work, or null.</summary>
            public FactoryPiece Post { get; internal set; }
            public FactoryPiece Pushing { get; internal set; }
            /// <summary>Hands on the job right now. Always true for a worker who has arrived.</summary>
            public bool Working { get; internal set; }
            public long ArrivesMs { get; internal set; }
            /// <summary>Goes round mending instead of standing at a station.</summary>
            public bool IsMender { get; internal set; }
            public FloorErrand Errand { get; internal set; }
            public FactoryPiece ErrandPiece { get; internal set; }
            /// <summary>When the hands (or the head) are done; 0 while still on the way.</summary>
            public long ErrandEndsMs { get; internal set; }

            internal FloorCell PushedFrom;
            internal Person(string name, bool isWorker, FloorCell cell) { Name = name; IsWorker = isWorker; Cell = cell; }
        }

        private readonly List<Person> _people = new List<Person>();
        private int _asideMuddy, _asideRinsed, _asideLayers;

        public int PersonCount => _people.Count;
        public Person PersonAt(int index) => _people[index];

        public Person FindPerson(string who)
        {
            for (int i = 0; i < _people.Count; i++)
                if (string.Equals(_people[i].Name, who, StringComparison.Ordinal)) return _people[i];
            return null;
        }

        /// <summary>People may stand on any floor square and on the strip along the open front.</summary>
        public bool CanWalk(FloorCell cell)
            => _room.CanStand(cell) || (On(cell)?.WalkedOver ?? false);

        /// <summary>
        /// Let feet cross a fixture, or shut it again. Shutting is refused while somebody stands on it. A gate
        /// counts as a way through either way, for whoever comes to it can open it.
        /// </summary>
        public bool LetWalkOver(FactoryPiece piece, bool may)
        {
            if (piece == null || piece.Kind != FactoryPieceKind.Fixture) throw new ArgumentException("Only a fixture is walked over.", nameof(piece));
            if (!may)
                for (int i = 0; i < _people.Count; i++) if (piece.Covers(_people[i].Cell)) return false;
            piece.WalkedOver = may;
            if (!piece.IsGate) _room.SetPass(piece.Id, may ? PassRule.Open : piece.Spec.Shape.Pass);
            return true;
        }

        /// <summary>Somebody at the controls steps onto the floor.</summary>
        public Person Enter(string who, FloorCell cell) => AddPerson(who, false, cell);

        /// <summary>A worker comes in and takes the first free job, or the one named.</summary>
        public Person AddWorker(string who, FloorCell cell, int atPiece = 0)
        {
            Person worker = AddPerson(who, true, cell);
            FactoryPiece piece = atPiece == 0 ? null : Find(atPiece);
            if (piece != null && IsWorkersJob(piece) && piece.Post == null && CanStandAt(piece)) GiveJob(worker, piece, 0);
            FillJobs(0);
            Relink();
            return worker;
        }

        /// <summary>A worker who goes to whatever needs mending, the longest waiting first.</summary>
        public Person AddMender(string who, FloorCell cell)
        {
            Person mender = AddPerson(who, true, cell);
            mender.IsMender = true;
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return mender;
        }

        /// <summary>The floor is told where somebody has walked. Walking off the standing square leaves the job.</summary>
        public void Walked(string who, FloorCell cell)
        {
            Person person = FindPerson(who);
            if (person == null || person.IsWorker || person.Pushing != null || person.Cell.Equals(cell)) return;
            FloorTouched();
            person.Cell = cell;
            if (person.Post == null || person.Post.StandingSquare.Equals(cell)) return;
            LeavePost(person);
            FillJobs(Spec.ChangeJobMs);
            Relink();
        }

        private Person AddPerson(string who, bool worker, FloorCell cell)
        {
            if (string.IsNullOrWhiteSpace(who)) throw new ArgumentException("A person needs a name.", nameof(who));
            if (FindPerson(who) != null) throw new ArgumentException(who + " is already here.", nameof(who));
            var person = new Person(who, worker, cell);
            _people.Add(person);
            FloorTouched();
            return person;
        }

        private static bool IsWorkersJob(FactoryPiece piece)
            => piece.Kind == FactoryPieceKind.WashTrough || piece.Kind == FactoryPieceKind.PackingTable;

        /// <summary>
        /// A piece pushed onto a standing square leaves nobody room to work there, and one nobody can walk to is no better. Where two stations share
        /// one square, one person has it; if both were already worked, the piece placed first keeps it.
        /// </summary>
        public bool CanStandAt(FactoryPiece piece)
        {
            if (!StandIsOpen(piece)) return false;
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece other = _pieces[i];
                if (other == piece || other.Post == null || !other.StandingSquare.Equals(piece.StandingSquare)) continue;
                if (piece.Post == null || other.Id < piece.Id) return false;
            }
            return true;
        }

        private bool StandIsOpen(FactoryPiece piece) => piece.Spec.HasStandingSquare && _room.CanReach(piece.StandingSquare);

        private bool Works(FactoryPiece piece, out Person person)
        {
            person = piece.AtPost;
            return person != null && person.Working && !piece.Worn && piece.Pusher == null && piece.StandClear;
        }

        private void GiveJob(Person person, FactoryPiece piece, int walkMs)
        {
            LeavePost(person);
            EndErrand(person);
            if (walkMs > 0) walkMs = WalkMs(person.Cell, piece.StandingSquare);
            piece.Post = person.Name;
            piece.AtPost = person;
            person.Post = piece;
            person.Cell = piece.StandingSquare;
            person.ArrivesMs = NowMs + walkMs;
            person.Working = person.IsWorker && walkMs == 0;
        }

        private static void LeavePost(Person person)
        {
            if (person.Post != null) { person.Post.Post = null; person.Post.AtPost = null; }
            person.Post = null;
            person.Working = false;
        }

        /// <summary>Workers without a job take the first free one, in the order the pieces were placed.</summary>
        private void FillJobs(int walkMs)
        {
            LeaveLostJobs();
            for (int i = 0; i < _people.Count; i++)
            {
                if (!_people[i].IsWorker || _people[i].IsMender || _people[i].Post != null) continue;
                for (int j = 0; j < _pieces.Count; j++)
                {
                    FactoryPiece piece = _pieces[j];
                    if (!IsWorkersJob(piece) || piece.Post != null || !CanStandAt(piece)) continue;
                    GiveJob(_people[i], piece, walkMs);
                    break;
                }
            }
            SendOnErrands();
        }

        private FloorAnswer StepUp(Person person, FactoryPiece piece)
        {
            if (!piece.Spec.HasStandingSquare || !CanStandAt(piece)) return FloorAnswer.NoPost;
            if (piece.Pusher != null) return FloorAnswer.HeldBySomeone;
            if (person.Post == piece) return FloorAnswer.Done;
            if (Far(person.Cell, piece.StandingSquare)) return FloorAnswer.OutOfReach;
            Person there = piece.AtPost;
            if (there != null && !there.IsWorker) return FloorAnswer.PostTaken;
            if (there != null) LeavePost(there);
            GiveJob(person, piece, 0);
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        private FloorAnswer StepAway(Person person)
        {
            if (person.Post == null) return FloorAnswer.NoPost;
            LeavePost(person);
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        private FloorAnswer PickUp(Person person, FactoryPiece piece)
        {
            if (person.Carrying != FactoryGoods.None) return FloorAnswer.HandsBusy;
            if (piece.Pusher != null) return FloorAnswer.HeldBySomeone;
            FactoryGoods found = FactoryGoods.None;
            if (piece.Kind == FactoryPieceKind.Tote)
            {
                found = piece.LayersHeld > 0 ? FactoryGoods.PackedLayer
                    : piece.RinsedHeld > 0 ? FactoryGoods.RinsedTray : FactoryGoods.MuddyTray;
                piece.AddHeld(found, -1);
                person.Carrying = found;
                person.Working = false;
                if (piece.TraysHere == 0) { Remove(piece); FillJobs(Spec.ChangeJobMs); Relink(); PlaceAside(); }
                return FloorAnswer.Done;
            }
            if (piece.Finished != FactoryGoods.None) { found = piece.Finished; piece.Finished = FactoryGoods.None; }
            else if (piece.Kind == FactoryPieceKind.Belt ||
                     (piece.Kind == FactoryPieceKind.PackingTable && piece.ProgressMs == 0))
            {
                found = piece.Goods; piece.Goods = FactoryGoods.None; piece.ProgressMs = 0;
            }
            if (found == FactoryGoods.None) return FloorAnswer.Empty;
            person.Carrying = found;
            person.Working = false;
            return FloorAnswer.Done;
        }

        private FloorAnswer PutIn(Person person, FactoryPiece piece)
        {
            FactoryGoods goods = person.Carrying;
            if (goods == FactoryGoods.None) return FloorAnswer.HandsEmpty;
            if (piece.Pusher != null) return FloorAnswer.HeldBySomeone;
            switch (piece.Kind)
            {
                case FactoryPieceKind.Tote:
                    if (piece.TraysHere >= piece.Spec.Holds) return FloorAnswer.Full;
                    piece.AddHeld(goods, 1);
                    break;
                case FactoryPieceKind.CrateStand:
                    if (goods != FactoryGoods.PackedLayer) return FloorAnswer.WrongGoods;
                    if (piece.LayersHeld >= piece.Spec.Holds) return FloorAnswer.Full;
                    AddLayer(piece);
                    break;
                case FactoryPieceKind.Crank:
                case FactoryPieceKind.Fixture:
                    return FloorAnswer.WrongGoods;
                default:
                    if (piece.Kind == FactoryPieceKind.WashTrough && goods != FactoryGoods.MuddyTray) return FloorAnswer.WrongGoods;
                    if (piece.Kind == FactoryPieceKind.PackingTable && goods != FactoryGoods.RinsedTray) return FloorAnswer.WrongGoods;
                    if (piece.Goods != FactoryGoods.None) return FloorAnswer.Full;
                    piece.Goods = goods; piece.ProgressMs = 0; piece.EnteredWay = piece.Facing;
                    break;
            }
            person.Carrying = FactoryGoods.None;
            return FloorAnswer.Done;
        }

        private FloorAnswer SetDown(Person person)
        {
            if (person.Carrying == FactoryGoods.None) return FloorAnswer.HandsEmpty;
            if (!TryTote(person.Cell, null, null, person.Carrying == FactoryGoods.MuddyTray ? 1 : 0,
                    person.Carrying == FactoryGoods.RinsedTray ? 1 : 0, person.Carrying == FactoryGoods.PackedLayer ? 1 : 0))
                return FloorAnswer.NoRoomForGoods;
            person.Carrying = FactoryGoods.None;
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        /// <summary>Somebody goes, by choice or because the line dropped. What they held stays here.</summary>
        private FloorAnswer Leave(Person person)
        {
            if (person.Pushing != null) LetGo(person);
            if (ClipboardHolder == person.Name) HangUp();
            LeavePost(person);
            if (person.Carrying != FactoryGoods.None && SetDown(person) != FloorAnswer.Done)
            {
                if (person.Carrying == FactoryGoods.MuddyTray) _asideMuddy++;
                else if (person.Carrying == FactoryGoods.RinsedTray) _asideRinsed++;
                else _asideLayers++;
                person.Carrying = FactoryGoods.None;
            }
            _people.Remove(person);
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return FloorAnswer.Done;
        }

        /// <summary>Goods that found no square when their carrier left are set down as soon as one is free.</summary>
        private void PlaceAside()
        {
            if (_asideMuddy + _asideRinsed + _asideLayers == 0) return;
            var middle = new FloorCell(Spec.Cols / 2, Spec.Rows / 2);
            if (_asideMuddy > 0 && TryTote(middle, null, null, 1, 0, 0)) _asideMuddy--;
            else if (_asideRinsed > 0 && TryTote(middle, null, null, 0, 1, 0)) _asideRinsed--;
            else if (_asideLayers > 0 && TryTote(middle, null, null, 0, 0, 1)) _asideLayers--;
            Relink();
        }
    }
}
