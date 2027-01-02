using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// A piece of ground of one's own: what stands on it, what the hands may do there and what the clock has
    /// done to it since. Squares, pushing and turning are the working floor's, unchanged. It knows no scene and
    /// no screen; the same start with the same acts at the same times gives the same lot.
    /// </summary>
    public sealed partial class Lot
    {
        private const int EventsKept = 64;

        public OwnLotDef Def { get; }
        public FactoryFloor Floor { get; }

        private readonly List<LotThing> _things = new List<LotThing>();
        private readonly List<LotVisit> _visits = new List<LotVisit>();
        private readonly LotEvent[] _events = new LotEvent[EventsKept];
        private readonly Func<int, bool> _foggy;
        private long _sold;

        /// <summary>Seconds of the lot's own time since the first midnight.</summary>
        public long Now { get; private set; }
        /// <summary>0 for the first day.</summary>
        public int Day => LotNight.DayAt(Now, Def.WakeHour);
        public float HourOfDay => Now % LotNight.Day / (float)LotNight.Hour;
        public bool IsLate => Now >= LateToday;

        public int Boards { get; private set; }
        public int Coins => _purse != null ? _purse.Coins : _coins;
        public int StrokesLeft { get; private set; }
        public LotGoods Carrying { get; private set; }
        public int CarryCount { get; private set; }
        public int PriceStep { get; private set; }
        public int PricePercent => Def.PricePercents[PriceStep];
        /// <summary>Coins neighbours have left in the tin on the table.</summary>
        public int Tin { get; private set; }
        public int Cleared { get; private set; }
        public int Built { get; private set; }
        public int CoinsTaken { get; private set; }
        public long EventCount { get; private set; }

        public int ThingCount => _things.Count;
        public LotThing ThingAt(int index) => _things[index];
        public IReadOnlyList<LotVisit> Visits => _visits;

        private readonly ILotPurse _purse;
        private int _coins;

        /// <summary>
        /// A lot at the start of its first day. In the game the player's own purse pays and is paid, and the weather says
        /// which nights were damp; left out, the lot has coins of its own and the nights written in its def.
        /// </summary>
        public Lot(OwnLotDef def, ILotPurse purse = null, Func<int, bool> dampNight = null) : this(def, purse, dampNight, null, null, 0L) { }

        private Lot(OwnLotDef def, ILotPurse purse, Func<int, bool> dampNight, PlacedGroundDto line, IReadOnlyList<PlacedThingDto> rows, long now)
        {
            Def = def != null ? def : throw new ArgumentNullException(nameof(def));
            Floor = def.BuildFloor();
            _purse = purse;
            _foggy = dampNight ?? (night => def.FoggyNights.Contains(night));
            Now = _sold = def.WakeHour * LotNight.Hour;
            _readAt = now;
            if (line != null && line.LaidOut) { ReadBack(line, rows); return; }
            foreach (OwnLotDef.StartingPiece start in def.Start)
                _things.Add(new LotThing(start.Piece, Floor.Place(start.Piece.Spec, new FloorCell(start.Col, start.Row), start.Facing), Now));
            Boards = def.FirstBoards; _coins = def.FirstCoins;
            StrokesLeft = def.StrokesADay;
            PriceStep = Math.Min(def.FirstPrice, def.PricePercents.Length - 1);
            OpenGround();
            BringFish();
            if (line != null) ReadBesides(line, rows);
        }

        public LotThing Find(int id)
        {
            for (int i = 0; i < _things.Count; i++) if (_things[i].Id == id) return _things[i];
            return null;
        }

        public LotThing First(LotKind kind)
        {
            for (int i = 0; i < _things.Count; i++) if (_things[i].Kind == kind) return _things[i];
            return null;
        }

        public bool Foggy(int night) => _foggy(night);

        private void Earn(int coins) { if (_purse != null) _purse.Earn(coins); else _coins += coins; }
        private void Spend(int coins) { if (_purse != null) _purse.Spend(coins); else _coins -= coins; }

        /// <summary>Everything the clock has done since it was last asked, whole nights slept or watched through among it.</summary>
        public void RunTo(long now)
        {
            while (now >= (Day + 1) * LotNight.Day + Def.WakeHour * LotNight.Hour) Sleep();
            AdvanceTo(now);
        }

        // ---- a load set down off the lot's things, and taken up again ----

        /// <summary>His arms are empty: the load lies somewhere, or somebody else has it.</summary>
        public void LayDown() { Carrying = LotGoods.None; CarriedDef = null; CarryCount = 0; CarriedRow = null; }

        /// <summary>A load that lay about is in his arms.</summary>
        public void TakeUp(LotGoods goods, int count, LotPieceDef from, PlacedLoadDto row = null) { Carrying = goods; CarryCount = count; CarriedDef = from; CarriedRow = row; }

        /// <summary>One thing from the hand, not from an armful: a fish straight off the line.</summary>
        public bool PutOne(LotThing thing, LotGoods goods)
        {
            if (Carrying != LotGoods.None || !Accepts(thing, goods) || RoomIn(thing) <= 0) return false;
            thing.Held[(int)goods]++;
            Tell(LotEventKind.PutDown, thing.Id, 1);
            return true;
        }

        // ---- what the clock has done ----

        public bool IsDry(LotThing rack, int place) => DrynessAt(rack, place) >= Def.DryEnough;

        public int DrynessAt(LotThing rack, int place)
            => LotNight.Dryness(rack.Hung[place], Now, Def.WakeHour, _foggy, Def.ClearNightDries, Def.FoggyNightDries);

        public int DryCount(LotThing rack)
        {
            int dry = 0;
            while (dry < rack.HungCount && IsDry(rack, dry)) dry++;   // the oldest hang first and dry first
            return dry;
        }

        public int GrownNights(LotThing bed)
            => bed.Sown < 0 ? 0 : LotNight.Grown(bed.Sown, bed.WateredDays, Now, Def.WakeHour, _foggy, Def.NightsToGrow);

        public bool IsRipe(LotThing bed) => bed.Sown >= 0 && GrownNights(bed) >= Def.NightsToGrow;
        public bool IsWatered(LotThing bed) => bed.Sown >= 0 && LotNight.WateredOn(bed.WateredDays, Day - LotNight.DayAt(bed.Sown, Def.WakeHour));
        public int Eggs(LotThing pen) => LotNight.Eggs(pen.Emptied, Now, Def.WakeHour, pen.Def.Holds);

        private long LateToday => Day * LotNight.Day + Def.LateHour * LotNight.Hour;

        /// <summary>Run up to this moment. The evening waits: only sleep brings the next day.</summary>
        public void AdvanceTo(long now)
        {
            LookAtTheGrass();
            now = Math.Min(now, LateToday);
            if (now <= Now) return;
            MeetNeighbours(now);
            Now = now;
        }

        /// <summary>To bed, and up again next morning. Whoever was still to come has been by then.</summary>
        public void Sleep()
        {
            var ripe = new int[_things.Count];
            for (int i = 0; i < ripe.Length; i++) ripe[i] = Shows(_things[i]);
            AdvanceTo(LateToday);
            Now = (Day + 1) * LotNight.Day + Def.WakeHour * LotNight.Hour;
            _sold = Now;
            StrokesLeft = Def.StrokesADay;
            BringFish();
            Tell(LotEventKind.Woke, 0, Day);
            for (int i = 0; i < ripe.Length; i++)
                if (Shows(_things[i]) != ripe[i]) Tell(LotEventKind.Changed, _things[i].Id, Shows(_things[i]));
        }

        /// <summary>One number for what a thing looks like, to see whether the night changed it.</summary>
        private int Shows(LotThing thing)
        {
            switch (thing.Kind)
            {
                case LotKind.DryRack:
                    int all = 0;
                    for (int i = 0; i < thing.HungCount; i++) all = all * 8 + Math.Min(7, DrynessAt(thing, i) + 1);
                    return all;
                case LotKind.GardenBed: return thing.Sown < 0 ? 0 : 1 + GrownNights(thing);
                case LotKind.HenPen: return Eggs(thing);
                case LotKind.FishTub: return thing.Count(LotGoods.RawFish);
                default: return 0;
            }
        }

        private void BringFish()
        {
            LotThing tub = First(LotKind.FishTub);
            if (tub != null) tub.Held[(int)LotGoods.RawFish] = Math.Min(tub.Def.Holds, tub.Count(LotGoods.RawFish) + Def.FishEachMorning);
        }

        // ---- neighbours ----

        /// <summary>When this one makes up their mind on that day.</summary>
        public long DecidesAt(int neighbour, int day)
            => day * LotNight.Day + (long)((Def.Neighbours[neighbour].Hour + Def.StopHours * 0.5f) * LotNight.Hour);

        private void MeetNeighbours(long until)
        {
            for (int guard = 0; guard <= Def.Neighbours.Count; guard++)
            {
                int next = -1;
                long when = long.MaxValue;
                for (int i = 0; i < Def.Neighbours.Count; i++)
                {
                    long at = DecidesAt(i, Day);
                    if (at > _sold && at <= until && at < when) { next = i; when = at; }
                }
                if (next < 0) return;
                _sold = when;
                Visit(next);
            }
        }

        private void Visit(int who)
        {
            OwnLotDef.Neighbour neighbour = Def.Neighbours[who];
            LotThing table = First(LotKind.SellTable);
            if (table == null) return;
            LotGoods found = LotGoods.None;
            for (int i = 0; i < neighbour.Wants.Length && found == LotGoods.None; i++)
                if (table.Count(neighbour.Wants[i]) > 0) found = neighbour.Wants[i];
            if (found == LotGoods.None || PricePercent > neighbour.PaysPercent)
            {
                _visits.Add(new LotVisit(Day, who, found == LotGoods.None ? VisitAnswer.NothingForMe : VisitAnswer.TooDear, found, 0, 0));
                Tell(LotEventKind.ShookHead, table.Id, who);
                return;
            }
            int count = Math.Min(neighbour.Most, table.Count(found)), coins = count * Def.PriceOf(found, PricePercent);
            table.Held[(int)found] -= count;
            Tin += coins;
            _visits.Add(new LotVisit(Day, who, VisitAnswer.Bought, found, count, coins));
            Tell(LotEventKind.Sold, table.Id, coins);
        }

        // ---- hands ----

        /// <summary>What a press on this thing does now, or the reason it does nothing.</summary>
        public LotAct WouldDo(LotThing thing, bool atDoor = true)
        {
            if (thing == null) return LotAct.None;
            if (thing.Kind == LotKind.Camper && !atDoor) return WouldTend(thing);
            if (thing.Kind == LotKind.Camper) return Carrying == LotGoods.None ? LotAct.Sleep : LotAct.None;
            if (Carrying != LotGoods.None)
            {
                if (!Accepts(thing, Carrying)) return LotAct.NotHere;
                return RoomIn(thing) > 0 ? LotAct.PutIn : LotAct.NoRoom;
            }
            if (thing.IsLoose) return LotAct.Take;
            switch (thing.Kind)
            {
                case LotKind.StoneHeap: case LotKind.RainBarrel: case LotKind.Fence: return LotAct.None;
                case LotKind.Gate: return thing.Open ? LotAct.ShutGate : LotAct.OpenGate;
                case LotKind.ChopBlock:
                    if (thing.Count(LotGoods.Brushwood) + thing.Count(LotGoods.Stump) > 0) return LotAct.Chop;
                    break;
                case LotKind.Brush: case LotKind.Boards: case LotKind.Junk: case LotKind.Wild:
                    return StrokesLeft > 0 ? LotAct.Clear : LotAct.ArmsDone;
                case LotKind.SaltTable:
                    if (thing.Count(LotGoods.RawFish) > 0) return LotAct.Salt;
                    break;
                case LotKind.Workbench:
                    if (thing.Count(LotGoods.BrokenPot) + thing.Count(LotGoods.Net) > 0) return Boards > 0 ? LotAct.Mend : LotAct.NeedsBoard;
                    break;
                case LotKind.DryRack:
                    if (DryCount(thing) > 0) return LotAct.Take;
                    return thing.HungCount > 0 ? LotAct.NotDryYet : LotAct.Empty;
                case LotKind.GardenBed:
                    if (thing.Sown < 0) return LotAct.Sow;
                    if (IsRipe(thing)) return LotAct.Pull;
                    return IsWatered(thing) ? LotAct.StillGrowing : LotAct.Water;
                case LotKind.HenPen: return Eggs(thing) > 0 ? LotAct.Take : LotAct.NoEggYet;
                case LotKind.SellTable: return Tin > 0 ? LotAct.TakeCoins : LotAct.ChangePrice;
                case LotKind.LampPost: return LotAct.None;
            }
            return NextOut(thing) != LotGoods.None ? LotAct.Take : LotAct.Empty;
        }

        public bool Accepts(LotThing thing, LotGoods goods)
        {
            switch (thing.Kind)
            {
                case LotKind.FishTub: case LotKind.SaltTable: return goods == LotGoods.RawFish;
                case LotKind.DryRack: return goods == LotGoods.SaltedFish;
                case LotKind.Workbench: return goods == LotGoods.BrokenPot || goods == LotGoods.Net;
                case LotKind.PotStack: return goods == LotGoods.MendedPot;
                case LotKind.StoreBox: return !IsRough(goods);
                case LotKind.HeapCorner: return IsRough(goods) && goods != LotGoods.Stone;
                case LotKind.StoneHeap: return goods == LotGoods.Stone;
                case LotKind.ChopBlock: return goods == LotGoods.Brushwood || goods == LotGoods.Stump;
                case LotKind.WoodPile: return goods == LotGoods.Firewood || goods == LotGoods.Planks;
                case LotKind.SellTable: return Def.PriceOf(goods, 100) > 0;
                default: return false;
            }
        }

        /// <summary>What comes off the ground as it is, before any hand has made something of it.</summary>
        public static bool IsRough(LotGoods goods) => goods >= LotGoods.Brushwood && goods <= LotGoods.Hay;

        public int RoomIn(LotThing thing) => Math.Max(0, thing.Def.Holds - thing.CountAll());

        /// <summary>What comes out first when hands reach in: finished things before unfinished ones.</summary>
        public LotGoods NextOut(LotThing thing)
        {
            if (thing.Kind == LotKind.DryRack) return DryCount(thing) > 0 ? LotGoods.DriedFish : LotGoods.None;
            if (thing.Kind == LotKind.HenPen) return Eggs(thing) > 0 ? LotGoods.Egg : LotGoods.None;
            if (thing.IsLoose) return thing.Def.CarriedAs;
            for (int i = 0; i < OutFirst.Length; i++) if (thing.Held[(int)OutFirst[i]] > 0) return OutFirst[i];
            return LotGoods.None;
        }

        private static readonly LotGoods[] OutFirst =
            { LotGoods.DriedFish, LotGoods.MendedPot, LotGoods.SaltedFish, LotGoods.Egg, LotGoods.Radishes, LotGoods.BrokenPot, LotGoods.RawFish,
              LotGoods.MendedNet, LotGoods.Firewood, LotGoods.Potatoes, LotGoods.Carrots, LotGoods.Cabbage, LotGoods.Brushwood, LotGoods.Stump, LotGoods.Net };

        /// <summary>
        /// Do it, once: one stroke, one fish salted, one armful. The hands call this at the moment they touch,
        /// so nothing changes place before it is reached. Answers what was done, or why not.
        /// </summary>
        public LotAct Do(LotThing thing, bool atDoor = true)
        {
            LotAct act = WouldDo(thing, atDoor);
            switch (act)
            {
                case LotAct.Clear: Stroke(thing); break;
                case LotAct.Take: TakeFrom(thing); break;
                case LotAct.PutIn: PutInto(thing); break;
                case LotAct.Salt:
                    thing.Held[(int)LotGoods.RawFish]--; thing.Held[(int)LotGoods.SaltedFish]++;
                    Tell(LotEventKind.Salted, thing.Id, thing.Count(LotGoods.SaltedFish)); break;
                case LotAct.Mend:
                    bool pot = thing.Count(LotGoods.BrokenPot) > 0;
                    Boards--; thing.Held[(int)(pot ? LotGoods.BrokenPot : LotGoods.Net)]--; thing.Held[(int)(pot ? LotGoods.MendedPot : LotGoods.MendedNet)]++;
                    Tell(LotEventKind.Mended, thing.Id, 1); break;
                case LotAct.Sow:
                    thing.Crop = NextCrop; _sownBeds++;
                    thing.Sown = Now; thing.WateredDays = 0UL;
                    Tell(LotEventKind.Sown, thing.Id, 0); break;
                case LotAct.Water:
                    int since = Day - LotNight.DayAt(thing.Sown, Def.WakeHour);
                    if (since < 64) thing.WateredDays |= 1UL << since;
                    Tell(LotEventKind.Watered, thing.Id, 0); break;
                case LotAct.Pull:
                    thing.Sown = -1; Carrying = thing.Crop; CarriedDef = null; CarryCount = Def.BunchesABed;
                    Tell(LotEventKind.Pulled, thing.Id, CarryCount); break;
                case LotAct.TakeCoins:
                    Earn(Tin); CoinsTaken += Tin;
                    Tell(LotEventKind.CoinsTaken, thing.Id, Tin);
                    Tin = 0; break;
                case LotAct.ChangePrice:
                    PriceStep = (PriceStep + 1) % Def.PricePercents.Length;
                    Tell(LotEventKind.PriceChanged, thing.Id, PriceStep); break;
                case LotAct.Wash: case LotAct.Paint: Tend(thing, act); break;
                case LotAct.Chop: Chop(thing); break;
                case LotAct.OpenGate: case LotAct.ShutGate:
                    if (!MoveGate(thing)) { Tell(LotEventKind.Refused, thing.Id, (int)LotAct.NoRoom); return LotAct.NoRoom; }
                    break;
                case LotAct.Sleep: break;   // the night is the caller's: the picture has to go dark first
                default: if (thing != null) Tell(LotEventKind.Refused, thing.Id, (int)act); break;
            }
            return act;
        }

        private void Stroke(LotThing heap)
        {
            StrokesLeft--;
            heap.StrokesDone++;
            Tell(LotEventKind.Stroke, heap.Id, heap.StrokesDone);
            if (heap.Def.CarriedAs != LotGoods.None)
            {
                LetWalk(heap);
                if (heap.IsLoose) Tell(LotEventKind.Loosened, heap.Id, 0);
                return;
            }
            if (heap.StrokesDone < heap.Def.Strokes) return;
            _things.Remove(heap);
            Floor.TakeAway(heap.Piece);
            Cleared++;
            Tell(LotEventKind.Cleared, heap.Id, Cleared);
            Boards += heap.Def.GivesBoards;
            Earn(heap.Def.GivesCoins);
            if (heap.Def.GivesBoards > 0) Tell(LotEventKind.FoundBoards, heap.Id, heap.Def.GivesBoards);
            if (heap.Def.GivesCoins > 0) Tell(LotEventKind.FoundCoins, heap.Id, heap.Def.GivesCoins);
            if (heap.Def.GivesPots == 0) return;
            Carrying = LotGoods.BrokenPot; CarryCount = heap.Def.GivesPots;
            Tell(LotEventKind.FoundPot, heap.Id, CarryCount);
        }

        private void TakeFrom(LotThing thing)
        {
            LotGoods goods = NextOut(thing);
            int count;
            if (thing.IsLoose) { CarryOff(thing); return; }
            if (thing.Kind == LotKind.DryRack)
            {
                count = Math.Min(Def.Armful, DryCount(thing));
                thing.HungCount -= count;
                Array.Copy(thing.Hung, count, thing.Hung, 0, thing.HungCount);
            }
            else if (thing.Kind == LotKind.HenPen) { count = Eggs(thing); thing.Emptied = Now; }
            else { count = Math.Min(Def.Armful, thing.Count(goods)); thing.Held[(int)goods] -= count; }
            Carrying = goods; CarriedDef = null; CarryCount = count;
            Tell(LotEventKind.Took, thing.Id, count);
        }

        private void PutInto(LotThing thing)
        {
            int count = Math.Min(CarryCount, RoomIn(thing));
            if (thing.Kind == LotKind.DryRack) for (int i = 0; i < count; i++) thing.Hung[thing.HungCount++] = Now;
            else if (Carrying == LotGoods.Planks) Boards += count;   // good boards are counted with the rest
            else thing.Held[(int)Carrying] += count;
            CarryCount -= count;
            if (CarryCount == 0) { Carrying = LotGoods.None; CarriedDef = null; CarriedRow = null; }
            Tell(LotEventKind.PutDown, thing.Id, count);
        }

        // ---- setting new things down ----

        public void AddBoards(int count) => Boards += Math.Max(0, count);

        public LotAct CanSetDown(LotPieceDef def, FloorCell at, Facing facing)
        {
            if (Coins < def.CostCoins) return LotAct.NeedsPay;
            if (Boards < def.CostBoards) return LotAct.NeedsBoard;
            FloorAnswer fits = Floor.WouldFit(def.Spec, at, facing);
            if (fits != FloorAnswer.Done) return WhyNot(fits);
            for (int along = 0; along < def.Length; along++)
                for (int side = 0; side < def.Depth; side++)
                    if (GrassIsInTheWay(at.Step(facing, along).Step(facing.Clockwise(), side))) return LotAct.GrassInTheWay;
            return LotAct.None;
        }

        /// <summary>The floor's no in the lot's few words.</summary>
        public static LotAct WhyNot(FloorAnswer no)
            => no == FloorAnswer.Done ? LotAct.None : no == FloorAnswer.BlocksTheWay ? LotAct.BlocksTheWay :
               no == FloorAnswer.ShutsSomeoneIn ? LotAct.ShutsYouIn : LotAct.DoesNotFit;

        /// <summary>None when it stands; otherwise the reason it does not.</summary>
        public LotAct SetDown(LotPieceDef def, FloorCell at, Facing facing, out LotThing thing)
        {
            thing = null;
            LotAct no = CanSetDown(def, at, facing);
            if (no == LotAct.None && Floor.Add(def.Spec, at, facing, out FactoryPiece piece) == FloorAnswer.Done)
            {
                Boards -= def.CostBoards; Spend(def.CostCoins);
                thing = new LotThing(def, piece, Now);
                _things.Add(thing);
                Built++;
                Tell(LotEventKind.Built, thing.Id, Built);
                return LotAct.None;
            }
            Tell(LotEventKind.Refused, 0, (int)no);
            return no == LotAct.None ? LotAct.DoesNotFit : no;
        }

        // ---- reading back ----

        public bool TryReadEvent(long number, out LotEvent happened)
        {
            bool kept = number >= 0 && number < EventCount && number >= EventCount - EventsKept;
            happened = kept ? _events[number % EventsKept] : default;
            return kept;
        }

        private void Tell(LotEventKind kind, int thing, int number)
        {
            _events[EventCount % EventsKept] = new LotEvent(kind, thing, number);
            EventCount++;
        }

        /// <summary>One number for the whole lot, to compare two that should be equal.</summary>
        public ulong Fingerprint()
        {
            ulong hash = Floor.Fingerprint();
            void Mix(long value) { unchecked { hash = (hash ^ (ulong)value) * 1099511628211UL; } }
            Mix(Now); Mix(Boards); Mix(Coins); Mix(StrokesLeft); Mix((int)Carrying); Mix(CarryCount); Mix(PriceStep); Mix(Tin);
            foreach (LotThing thing in _things)
            {
                Mix(thing.Id); Mix(thing.StrokesDone); Mix(thing.Sown); Mix((long)thing.WateredDays); Mix(thing.Emptied); Mix(thing.HungCount);
                for (int i = 0; i < thing.HungCount; i++) Mix(thing.Hung[i]);
                foreach (int held in thing.Held) Mix(held);
                Mix(thing.Tended); Mix(thing.Open ? 1 : 0); Mix((int)thing.Crop);
            }
            foreach (LotVisit visit in _visits) { Mix(visit.Neighbour); Mix((int)visit.Answer); Mix(visit.Coins); }
            if (Grass != null)
                for (int i = 0; i < Def.Cols * Def.Rows; i++) Mix(Grass.Number(new FloorCell(i % Def.Cols, i / Def.Cols), Day));
            return hash;
        }
    }
}
