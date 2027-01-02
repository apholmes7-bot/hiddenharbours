using System;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// Things wear and somebody has to get to them. Nothing here asks where a figure is drawn: a way takes
    /// as long as it is long, so a floor nobody watches fares exactly as a watched one.
    /// </summary>
    public sealed partial class FactoryFloor
    {
        private bool _careChanged;

        /// <summary>Can everybody this piece needs get to it? If not it shows a cross.</summary>
        public bool PeopleCanCome(FactoryPiece piece) => _room.Reached(piece.Id);

        private int WalkMs(FloorCell from, FloorCell to)
        {
            long walk = (long)Math.Max(0, _room.StepsBetween(from, to)) * Spec.WalkMsASquare;
            walk = (walk + Spec.StepMs - 1) / Spec.StepMs * Spec.StepMs;
            return (int)Math.Max(Spec.ChangeJobMs, walk);
        }

        private void WearDown(FactoryPiece piece)
        {
            if (!Spec.Wears || piece.Spec.CareAfter == 0) return;
            piece.Uses++;
            if (piece.Uses < piece.Spec.CareAfter || piece.Worn) return;
            piece.Worn = true;
            piece.WornSinceMs = NowMs;
            _careChanged = true;
            Tell(FloorEventKind.WornOut, piece);
        }

        /// <summary>At the end of a step, once no list is being walked: who goes where now?</summary>
        private bool SeeToCare()
        {
            if (!_careChanged) return false;
            _careChanged = false;
            ForgetMarks();
            FillJobs(Spec.ChangeJobMs);
            Relink();
            return true;
        }

        /// <summary>A worker whose square is built over or cut off has no job any more.</summary>
        private void LeaveLostJobs()
        {
            for (int i = 0; i < _people.Count; i++)
            {
                FactoryPiece post = _people[i].IsWorker ? _people[i].Post : null;
                if (post != null && post.Pusher == null && !StandIsOpen(post)) LeavePost(_people[i]);
            }
        }

        /// <summary>
        /// Menders go to what has stopped, those with a job nobody can get to go and see why. Each such place
        /// is looked at once; after that only a change of the floor brings anybody back.
        /// </summary>
        private void SendOnErrands()
        {
            if (ClipboardHolder != null) return;   // things are being moved about
            for (int i = 0; i < _people.Count; i++)
            {
                Person person = _people[i];
                if (!person.IsWorker || person.Post != null || person.Errand != FloorErrand.None) continue;
                FactoryPiece best = null, shut = null;
                for (int j = 0; j < _pieces.Count; j++)
                {
                    FactoryPiece piece = _pieces[j];
                    bool wanted = person.IsMender ? piece.Worn : IsWorkersJob(piece) && piece.Post == null && !StandIsOpen(piece);
                    if (!wanted || SomebodySentTo(piece, person.IsMender)) continue;
                    if (person.IsMender && _room.TryPlaceFor(piece.Id, FreeUse.Mend, out _, out _))
                    {
                        if (best == null || piece.WornSinceMs < best.WornSinceMs) best = piece;
                    }
                    else if (shut == null && piece.SeenAt != _room.Version) shut = piece;
                }
                if (best != null) Send(person, FloorErrand.Mend, best, MendingSquare(best));
                else if (shut != null) Send(person, FloorErrand.SeeWhy, shut, _room.NearestTo(WantedSquare(shut, person.IsMender), person.Cell));
            }
        }

        private bool SomebodySentTo(FactoryPiece piece, bool mender)
        {
            for (int i = 0; i < _people.Count; i++) if (_people[i].ErrandPiece == piece && _people[i].IsMender == mender) return true;
            return false;
        }

        private FloorCell MendingSquare(FactoryPiece piece)
            => _room.TryPlaceFor(piece.Id, FreeUse.Mend, out FloorCell cell, out _) ? cell : piece.At;

        private static FloorCell WantedSquare(FactoryPiece piece, bool toMend)
        {
            PlaceShape shape = piece.Spec.Shape;
            int free = toMend ? shape.FirstFree(FreeUse.Mend) : -1;
            if (free < 0) free = shape.FirstFree(FreeUse.Work);
            return free < 0 ? piece.At : shape.FreeCell(free, piece.At, piece.Facing);
        }

        private void Send(Person person, FloorErrand errand, FactoryPiece piece, FloorCell to)
        {
            person.Errand = errand; person.ErrandPiece = piece; person.ErrandEndsMs = 0;
            person.ArrivesMs = NowMs + WalkMs(person.Cell, to);
            person.Cell = to;
        }

        private static void EndErrand(Person person)
        {
            person.Errand = FloorErrand.None; person.ErrandPiece = null; person.ErrandEndsMs = 0;
        }

        private void GoOnWithErrand(Person person)
        {
            if (person.ArrivesMs > NowMs) return;
            FactoryPiece piece = person.ErrandPiece;
            bool mends = person.Errand == FloorErrand.Mend;
            bool stillGood = Find(piece.Id) == piece && (!mends || (piece.Worn && piece.Pusher == null && MendingSquare(piece).Equals(person.Cell)));
            if (stillGood && person.ErrandEndsMs == 0)
            {
                person.ErrandEndsMs = NowMs + (mends ? piece.Spec.MendMs : Spec.ShakeMs);
                if (!mends) Tell(FloorEventKind.ShookHead, piece);
                return;
            }
            if (stillGood && NowMs < person.ErrandEndsMs) return;
            if (stillGood && mends)
            {
                piece.Worn = false; piece.Uses = 0;
                Tell(FloorEventKind.Mended, piece);
            }
            else if (stillGood) piece.SeenAt = _room.Version;
            EndErrand(person);
            _careChanged = true;
        }

        /// <summary>A thing was set down: workers it stands on step off, those whose square is free again step back.</summary>
        private void WorkersStepOff()
        {
            for (int i = 0; i < _people.Count; i++)
            {
                Person person = _people[i];
                if (!person.IsWorker) continue;
                if (person.Post != null && CanWalk(person.Post.StandingSquare)) person.Cell = person.Post.StandingSquare;
                else if (!CanWalk(person.Cell)) StepClear(person);
            }
        }
    }
}
