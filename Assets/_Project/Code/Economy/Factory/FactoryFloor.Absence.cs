using System;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// Catching up a long absence. A crewed line soon does the same thing over and over: the same trays
    /// stand in the same places, only the goods waiting are fewer and the crates more. Once the floor is
    /// seen standing exactly as before, whole rounds are counted instead of walked. The answer is the one
    /// the steps would have given; nothing is estimated.
    /// </summary>
    public sealed partial class FactoryFloor
    {
        /// <summary>Shorter stretches are simply walked through. It changes the work done, never the result.</summary>
        private const long LongAbsenceMs = 60000;
        private const int FactsPerPiece = 6;

        private int[] _mark = Array.Empty<int>(), _look = Array.Empty<int>(), _markUses = Array.Empty<int>();
        private int _markLength = -1;
        private long _marksSeen, _markAt, _markMs, _markCrates, _cratesEver;
        private int _markWaiting;
        private bool _watchForRepeat;
        private long _catchingUpTo = -1;

        /// <summary>
        /// Rounds repeat only while nobody at the controls has their hands on anything and the belts do not
        /// hang on a weight that is running down. Otherwise the floor walks on step by step.
        /// </summary>
        private bool RepeatsCanBeTrusted
        {
            get
            {
                for (int i = 0; i < _people.Count; i++) if (!_people[i].IsWorker && _people[i].Working) return false;
                return ClipboardHolder == null;
            }
        }

        /// <summary>A catch-up spread over frames keeps what it has seen, as long as nobody has touched the floor.</summary>
        private void WatchForRepeats(long nowMs)
        {
            if (_catchingUpTo == nowMs && NowMs < nowMs) return;
            _catchingUpTo = nowMs;
            _watchForRepeat = nowMs - NowMs >= LongAbsenceMs && RepeatsCanBeTrusted;
            ForgetMarks();
        }

        private void FloorTouched() => _catchingUpTo = -1;

        private void SkipRepeats(long nowMs)
        {
            if (BeltsRun && !CrewKeepsItWound) return;
            for (int i = 0; i < _people.Count; i++)
                if (_people[i].Errand != FloorErrand.None || (_people[i].IsWorker && _people[i].Post != null && !_people[i].Working)) return;
            int length = Look();
            bool same = length == _markLength;
            for (int i = 0; same && i < length; i++) same = _look[i] == _mark[i];
            if (same)
            {
                long round = NowMs - _markMs, crates = _cratesEver - _markCrates;
                int trays = _markWaiting - Waiting;
                long rounds = (nowMs - NowMs) / round;
                if (trays > 0) rounds = Math.Min(rounds, Waiting / trays);
                if (crates > 0) rounds = Math.Min(rounds, Math.Max(0, CratesRoom - CratesShipped) / crates);
                long untilCare = RoundsUntilCare();
                bool careComesFirst = untilCare < rounds;
                if (careComesFirst) { rounds = untilCare; ForgetMarks(); }
                else _watchForRepeat = false;   // what is left is less than one round, or the goods or room run out
                if (rounds <= 0 || trays < 0) return;
                long skipped = rounds * round;
                NowMs += skipped;
                Waiting -= (int)(rounds * trays);
                CratesShipped += (int)(rounds * crates);
                _cratesEver += rounds * crates;
                for (int i = 0; i < _pieces.Count; i++)
                {
                    _pieces[i].ReadySinceMs += skipped;
                    _pieces[i].Uses += (int)(rounds * (_pieces[i].Uses - _markUses[i]));
                }
                SinkWeight(skipped / Spec.StepMs);
                return;
            }
            // Keep an ever later picture to compare with, so the start-up is left behind and any round is found.
            if (++_marksSeen < _markAt) return;
            _markAt *= 2;
            int[] old = _mark; _mark = _look; _look = old;
            _markLength = length; _markMs = NowMs; _markCrates = _cratesEver; _markWaiting = Waiting;
            if (_markUses.Length < _pieces.Count) _markUses = new int[_pieces.Count];
            for (int i = 0; i < _pieces.Count; i++) _markUses[i] = _pieces[i].Uses;
        }

        /// <summary>Things that wear end the sameness: how many whole rounds pass before the first of them stops?</summary>
        private long RoundsUntilCare()
        {
            long rounds = long.MaxValue;
            for (int i = 0; Spec.Wears && i < _pieces.Count; i++)
            {
                int most = _pieces[i].Spec.CareAfter, each = _pieces[i].Uses - _markUses[i];
                if (most > 0 && each > 0) rounds = Math.Min(rounds, Math.Max(0, most - 1 - _pieces[i].Uses) / each);
            }
            return rounds;
        }

        private void ForgetMarks() { _marksSeen = 0; _markAt = 1; _markLength = -1; }

        /// <summary>Everything that decides what happens next, but for the clock, the goods waiting and the room.</summary>
        private int Look()
        {
            int size = _pieces.Count * FactsPerPiece, n = 0;
            if (_look.Length < size) _look = new int[size];
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece piece = _pieces[i];
                _look[n++] = (int)piece.Goods; _look[n++] = piece.ProgressMs; _look[n++] = (int)piece.Finished;
                _look[n++] = piece.LayersHeld; _look[n++] = (int)piece.EnteredWay; _look[n++] = PlaceInQueue(piece);
            }
            return n;
        }

        /// <summary>Where two pieces feed one, the one that waited longest goes first; only that order matters.</summary>
        private static int PlaceInQueue(FactoryPiece piece)
        {
            FactoryPiece into = piece.Next;
            if (into == null || into.FeederCount < 2 || Offered(piece) == FactoryGoods.None) return 0;
            int place = 1;
            for (int i = 0; i < into.FeederCount; i++)
                if (Offered(into.Feeders[i]) != FactoryGoods.None && into.Feeders[i].ReadySinceMs < piece.ReadySinceMs) place++;
            return place;
        }
    }
}
