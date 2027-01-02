using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>What a fully crewed line promises, worked out from its layout alone.</summary>
    public static class CrewedLineRate
    {
        /// <summary>Rates are trays in this many milliseconds, so a whole number is fine enough.</summary>
        public const long Per = 1000000000L;

        public static long Of(int workMs) => Per / workMs;

        public static long TraysIn(long rate, long ms) => rate * ms / Per;
    }

    public sealed partial class FactoryFloor
    {
        /// <summary>Pieces from the end of each line back to its start, so a whole queue moves up together.</summary>
        private readonly List<FactoryPiece> _order = new List<FactoryPiece>();
        private readonly List<FactoryPiece> _walk = new List<FactoryPiece>();

        /// <summary>A fully crewed line winds its own weight between trays.</summary>
        public bool CrewKeepsItWound { get; private set; }

        /// <summary>
        /// Trays all fully crewed lines make in a time: the slowest station's rate, never more than the
        /// goods at hand or the room left. A line that starts empty is behind this by the trays that fill it.
        /// </summary>
        public long CrewedTraysIn(long ms)
        {
            long rate = 0, unfinished = Waiting, roomLeft = (long)Math.Max(0, CratesRoom - CratesShipped) * LayersPerCrate;
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece piece = _pieces[i];
                rate += piece.CrewedRate;
                if (piece.Kind == FactoryPieceKind.CrateStand) roomLeft += piece.Spec.Holds - piece.LayersHeld;
                else if (piece.Kind != FactoryPieceKind.Tote) unfinished += piece.TraysHere;
            }
            return Math.Min(CrewedLineRate.TraysIn(rate, ms), Math.Min(unfinished, roomLeft));
        }

        /// <summary>
        /// Run up to this moment. Looking often or once makes no difference: the floor takes the same
        /// steps, and only a stretch in which nothing can happen is passed over in one go.
        /// </summary>
        public void AdvanceTo(long nowMs) => AdvanceTowards(nowMs, long.MaxValue);

        /// <summary>
        /// The same, but stopping after this many walked steps, so a long absence can be caught up over
        /// several frames: ask again for the same time until it answers true. An order in between only costs speed.
        /// </summary>
        public bool AdvanceTowards(long nowMs, long mostSteps)
        {
            if (nowMs < NowMs) throw new ArgumentOutOfRangeException(nameof(nowMs), "The clock cannot run back.");
            WatchForRepeats(nowMs);
            while (nowMs - NowMs >= Spec.StepMs)
            {
                if (mostSteps-- <= 0) return false;
                long crates = _cratesEver;
                if (Step())
                {
                    if (_watchForRepeat && _cratesEver != crates) SkipRepeats(nowMs);
                    continue;
                }
                long steps = (nowMs - NowMs) / Spec.StepMs;
                NowMs += steps * Spec.StepMs;
                SinkWeight(steps);
            }
            return true;
        }

        /// <summary>True if anything but the weight changed, or is still about to.</summary>
        private bool Step()
        {
            NowMs += Spec.StepMs;
            bool busy = SomeoneArrives();
            bool run = BeltsRun;
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece piece = _pieces[i];
                if (piece.Kind == FactoryPieceKind.Belt)
                {
                    if (!run || piece.Worn || piece.Goods == FactoryGoods.None || piece.ProgressMs >= piece.Spec.WorkMs) continue;
                    piece.ProgressMs += Spec.StepMs;
                    if (piece.ProgressMs >= piece.Spec.WorkMs) piece.ReadySinceMs = NowMs;
                    busy = true;
                }
                else
                {
                    if (piece.Post != null && Works(piece, out _)) busy |= WorkOn(piece);
                    if (piece.Goods != FactoryGoods.None && piece.ProgressMs >= piece.Spec.WorkMs) busy |= Finish(piece);
                }
            }
            if (run) SinkWeight(1);
            if (ClipboardHolder == null)
                for (int i = 0; i < _order.Count; i++) busy |= TakeIn(_order[i], run);
            return SeeToCare() || busy;
        }

        private bool SomeoneArrives()
        {
            bool walking = false, arrived = false;
            for (int i = 0; i < _people.Count; i++)
            {
                Person person = _people[i];
                if (person.Errand != FloorErrand.None) { walking = true; GoOnWithErrand(person); continue; }
                if (!person.IsWorker || person.Post == null || person.Working) continue;
                if (person.ArrivesMs > NowMs) { walking = true; continue; }
                person.Working = true; arrived = true;
            }
            if (arrived) Relink();
            return walking || arrived;
        }

        private void SinkWeight(long steps)
        {
            if (_crank == null || !BeltsRun) return;
            long left = WeightMs - steps * Spec.StepMs;
            if (left > 0) { WeightMs = (int)left; return; }
            int full = _crank.Spec.RunMs;
            WeightMs = CrewKeepsItWound ? full - (int)(-left % full) : 0;
            Tell(FloorEventKind.WeightDown, _crank);
        }

        private bool WorkOn(FactoryPiece piece)
        {
            if (piece.Kind == FactoryPieceKind.Crank)
            {
                int full = piece.Spec.RunMs;
                if (WeightMs >= full) return false;
                WeightMs = (int)Math.Min(full, WeightMs + (long)full * Spec.StepMs / piece.Spec.WorkMs);
                return true;
            }
            if (piece.Goods == FactoryGoods.None)
            {
                if (piece.Kind != FactoryPieceKind.WashTrough || Waiting == 0) return false;
                Waiting--;
                piece.Goods = FactoryGoods.MuddyTray;
                piece.ProgressMs = 0;
            }
            // The next tray is begun while the last one still waits at the chute. Without that, two troughs
            // feeding one belt would keep stopping each other and the line could not hold its promised rate.
            if (piece.ProgressMs >= piece.Spec.WorkMs) return false;
            piece.ProgressMs += Spec.StepMs;
            return true;
        }

        /// <summary>A tray that is done slides to the chute by itself, once the chute is clear.</summary>
        private bool Finish(FactoryPiece piece)
        {
            if (piece.Finished != FactoryGoods.None || piece.Pusher != null) return false;
            bool washed = piece.Kind == FactoryPieceKind.WashTrough;
            piece.Finished = washed ? FactoryGoods.RinsedTray : FactoryGoods.PackedLayer;
            piece.Goods = FactoryGoods.None;
            piece.ProgressMs = 0;
            piece.ReadySinceMs = NowMs;
            Tell(washed ? FloorEventKind.TrayRinsed : FloorEventKind.LayerPacked, piece);
            WearDown(piece);
            return true;
        }

        /// <summary>A piece with room takes the tray that has waited longest. A full one takes nothing, so the queue holds.</summary>
        private bool TakeIn(FactoryPiece into, bool run)
        {
            bool shipped = into.Kind == FactoryPieceKind.CrateStand && ShipFullCrate(into);
            FactoryPiece best = null;
            for (int i = 0; i < into.FeederCount; i++)
            {
                FactoryPiece from = into.Feeders[i];
                FactoryGoods goods = Offered(from);
                if (goods == FactoryGoods.None || !HasRoomFor(into, goods)) continue;
                // A standing belt takes nothing, so a tray washed by hand stays at the chute to be picked up.
                if (into.Kind == FactoryPieceKind.Belt && !run) continue;
                if (best == null || from.ReadySinceMs < best.ReadySinceMs) best = from;
            }
            if (best == null) return shipped;
            FactoryGoods moved = Offered(best);
            if (best.Kind == FactoryPieceKind.Belt) { best.Goods = FactoryGoods.None; best.ProgressMs = 0; WearDown(best); }
            else best.Finished = FactoryGoods.None;
            if (into.Kind == FactoryPieceKind.CrateStand) AddLayer(into);
            else { into.Goods = moved; into.ProgressMs = 0; into.EnteredWay = best.Facing; }
            Tell(FloorEventKind.TrayMoved, into);
            return true;
        }

        private static FactoryGoods Offered(FactoryPiece from)
        {
            if (from.Kind != FactoryPieceKind.Belt) return from.Finished;
            return from.ProgressMs >= from.Spec.WorkMs ? from.Goods : FactoryGoods.None;
        }

        private static bool Suits(FactoryPiece into, FactoryGoods goods)
            => into.Kind == FactoryPieceKind.Belt ||
               (into.Kind == FactoryPieceKind.PackingTable && goods == FactoryGoods.RinsedTray) ||
               (into.Kind == FactoryPieceKind.CrateStand && goods == FactoryGoods.PackedLayer);

        private static bool HasRoomFor(FactoryPiece into, FactoryGoods goods)
            => !into.Worn && Suits(into, goods) && (into.Kind == FactoryPieceKind.CrateStand
                ? into.LayersHeld < into.Spec.Holds : into.Goods == FactoryGoods.None);

        private void AddLayer(FactoryPiece stand)
        {
            stand.LayersHeld++;
            ShipFullCrate(stand);
        }

        private bool ShipFullCrate(FactoryPiece stand)
        {
            if (stand.LayersHeld < stand.Spec.Holds || CratesShipped >= CratesRoom) return false;
            stand.LayersHeld = 0;
            CratesShipped++;
            _cratesEver++;
            Tell(FloorEventKind.CrateFilled, stand);
            return true;
        }

        /// <summary>After any change of place or people: who feeds whom, in which order, and how fast.</summary>
        private void Relink()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece piece = _pieces[i];
                piece.Next = null; piece.FeederCount = 0; piece.Marked = false; piece.CrewedRate = 0;
                piece.StandClear = CanStandAt(piece);
            }
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece piece = _pieces[i];
                FactoryPiece ahead = piece.Spec.HasChute ? On(piece.ChuteTarget) : null;
                if (ahead == null || !ahead.MouthMeets(piece.ChuteTarget, piece.Facing)) continue;
                piece.Next = ahead;
                ahead.Feeders[ahead.FeederCount++] = piece;
            }
            _order.Clear();
            for (int i = 0; i < _pieces.Count; i++)
            {
                _walk.Clear();
                for (FactoryPiece at = _pieces[i]; at != null && !at.Marked; at = at.Next) { at.Marked = true; _walk.Add(at); }
                for (int j = _walk.Count - 1; j >= 0; j--) _order.Add(_walk[j]);
            }
            RateLines();
        }

        /// <summary>
        /// A line is one packing table, the washing troughs that reach it and the crate stand it reaches. It
        /// has a rate only when all of them have a worker and nothing is missing in between.
        /// </summary>
        private void RateLines()
        {
            CrewKeepsItWound = false;
            for (int i = 0; i < _pieces.Count; i++)
            {
                FactoryPiece table = _pieces[i];
                if (table.Kind != FactoryPieceKind.PackingTable || !HasWorker(table)) continue;
                int slowestBelt = 0;
                if (!Reaches(table, FactoryPieceKind.CrateStand, null, ref slowestBelt)) continue;
                long washed = 0;
                bool allCrewed = true;
                for (int j = 0; j < _pieces.Count; j++)
                {
                    FactoryPiece trough = _pieces[j];
                    if (trough.Kind != FactoryPieceKind.WashTrough) continue;
                    int belt = 0;
                    if (!Reaches(trough, FactoryPieceKind.PackingTable, table, ref belt)) continue;
                    slowestBelt = Math.Max(slowestBelt, belt);
                    allCrewed &= HasWorker(trough);
                    washed += CrewedLineRate.Of(trough.Spec.WorkMs);
                }
                if (washed == 0 || !allCrewed || (slowestBelt > 0 && _crank == null)) continue;
                long rate = Math.Min(washed, CrewedLineRate.Of(table.Spec.WorkMs));
                if (slowestBelt > 0) rate = Math.Min(rate, CrewedLineRate.Of(slowestBelt));
                table.CrewedRate = rate;
                CrewKeepsItWound |= slowestBelt > 0;
            }
        }

        private bool HasWorker(FactoryPiece piece)
            => piece.Post != null && Works(piece, out Person person) && person.IsWorker;

        private bool Reaches(FactoryPiece from, FactoryPieceKind kind, FactoryPiece exactly, ref int slowestBelt)
        {
            FactoryPiece at = from.Next;
            for (int i = 0; i < _pieces.Count && at != null; i++, at = at.Next)
            {
                if (at.Kind == kind) return exactly == null || at == exactly;
                if (at.Kind != FactoryPieceKind.Belt || at.Worn) return false;
                slowestBelt = Math.Max(slowestBelt, at.Spec.WorkMs);
            }
            return false;
        }

        /// <summary>What stops this piece, if anything does. A full line behind a working one is no trouble.</summary>
        public FactoryTrouble TroubleAt(FactoryPiece piece)
        {
            if (piece.Worn) return FactoryTrouble.WornOut;
            FactoryPiece ahead = piece.Spec.HasChute ? On(piece.ChuteTarget) : null;
            if (piece.Spec.HasChute && piece.Next == null && ahead != null && ahead.Spec.Mouth != MouthSides.None)
                return FactoryTrouble.PointsWrongWay;
            FactoryGoods offered = Offered(piece);
            if (offered != FactoryGoods.None)
            {
                if (piece.Next == null) return OnFloor(piece.ChuteTarget) && ahead == null
                    ? FactoryTrouble.Gap : FactoryTrouble.PointsWrongWay;
                if (!Suits(piece.Next, offered)) return FactoryTrouble.WrongGoods;
            }
            if (piece.Kind == FactoryPieceKind.CrateStand && piece.LayersHeld >= piece.Spec.Holds)
                return FactoryTrouble.WaitingForRoom;
            if (piece.Kind == FactoryPieceKind.Belt && piece.Goods != FactoryGoods.None && ClipboardHolder == null && !BeltsRun)
                return FactoryTrouble.NoDrive;
            bool hasWork = piece.Goods != FactoryGoods.None || (piece.Kind == FactoryPieceKind.WashTrough && Waiting > 0);
            return IsWorkersJob(piece) && hasWork && piece.Post == null ? FactoryTrouble.NoHands : FactoryTrouble.None;
        }
    }
}
