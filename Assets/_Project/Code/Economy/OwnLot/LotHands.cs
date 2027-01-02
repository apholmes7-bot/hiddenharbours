using System;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>How long the hands take. Set by hand in the test place.</summary>
    [Serializable]
    public struct LotFeel
    {
        /// <summary>Seconds until the hand touches, and to straighten up again.</summary>
        public float ReachSeconds, BackSeconds;
        /// <summary>How far through a stroke the tool lands.</summary>
        public float StrokeLands;
        /// <summary>The door wants a longer press, so nobody goes to bed by brushing past it.</summary>
        public float DoorSeconds;
        /// <summary>Seconds a refusal shakes its head.</summary>
        public float NoSeconds;
        /// <summary>Seconds of one stroke with the scythe or the iron bar. 0: the lot's usual stroke.</summary>
        public float LongStroke;
        /// <summary>How fast a stone too wide to lift is rolled along, of the usual walk. 0: no slower.</summary>
        public float RollPace;
    }

    /// <summary>
    /// One person's hands on their own lot. Every act is a movement with a moment of touch, and the rules are
    /// asked at that moment: a thing leaves its place when the hand is on it, never before.
    /// </summary>
    public sealed class LotHands : IFloorHands
    {
        private readonly Lot _lot;
        private int _thing, _orders;
        private float _length, _touch;
        private bool _touched, _nextWas, _turnWas, _doorSpent;

        public LotFeel Feel;

        /// <summary>The act under way, how far it has come (0 to 1) and how far along is the touch.</summary>
        public LotAct Act { get; private set; }
        /// <summary>The act last begun; its picture may take a moment longer than the act.</summary>
        public LotAct LastAct { get; private set; }
        public float Gone { get; private set; }
        /// <summary>This stroke is a heave on the iron bar, and whether it is the one that loosens the thing.</summary>
        public bool Bars { get; private set; }
        public bool Loosens { get; private set; }
        public float TouchAt => _length > 0f ? _touch / _length : 1f;
        public bool Touched => _touched;
        public int ActsOn => _thing;
        public bool Busy => Act != LotAct.None || Sets != null || Asleep;
        public bool Full => _lot.Carrying != LotGoods.None;

        /// <summary>The last no and how long it still shows.</summary>
        public LotAct No { get; private set; }
        public float NoLeft { get; private set; }

        /// <summary>The door has been held long enough. The one who draws the night calls <see cref="WakeUp"/>.</summary>
        public bool Asleep { get; private set; }
        public float DoorHeld { get; private set; }

        /// <summary>What a press would do now, and the open ground it would do it to when it is not a thing.</summary>
        public LotAct Offers { get; private set; }
        public bool OnGround { get; private set; }
        public FloorCell Ground { get; private set; }

        /// <summary>The new piece being chosen, the square it would stand on, and whether it may.</summary>
        public LotPieceDef Chosen { get; private set; }
        public FloorCell ChosenAt { get; private set; }
        public Facing ChosenFacing { get; private set; }
        public LotAct ChosenAnswer { get; private set; }
        /// <summary>The piece on its way from the hands to the ground.</summary>
        public LotPieceDef Sets { get; private set; }

        public LotHands(Lot lot, in LotFeel feel) { _lot = lot; Feel = feel; }

        public bool Useful(FactoryPiece piece, FloorCell from)
        {
            LotThing thing = _lot.Find(piece.Id);
            if (thing == null || thing.Kind == LotKind.LampPost) return false;
            if (thing.Kind == LotKind.Camper)
                return !Full && (AtDoor(from) || Near(piece, from, _lot.Def.ReachSquares) && _lot.WouldDo(thing, false) != LotAct.None);
            if (!Full && _lot.WouldDo(thing) == LotAct.None) return false;
            if (Full && !_lot.Accepts(thing, _lot.Carrying)) return false;
            return Near(piece, from, _lot.Def.ReachSquares);
        }

        private bool AtDoor(FloorCell from)
            => Math.Abs(from.Col - _lot.Def.Doorstep.x) <= _lot.Def.DoorReach && from.Row == _lot.Def.Doorstep.y;

        private static bool Near(FactoryPiece piece, FloorCell from, int reach)
        {
            FloorCell a = piece.At, z = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            return from.Col >= Math.Min(a.Col, z.Col) - reach && from.Col <= Math.Max(a.Col, z.Col) + reach &&
                   from.Row >= Math.Min(a.Row, z.Row) - reach && from.Row <= Math.Max(a.Row, z.Row) + reach;
        }

        public bool Step(FactoryWalker walker, in FactoryButtons b, bool pressed, bool clipboard, float seconds)
        {
            NoLeft = Math.Max(0f, NoLeft - seconds);
            walker.Pace = Feel.RollPace > 0f && _lot.CarriedDef != null && _lot.CarriedDef.Rolls ? Feel.RollPace : 1f;
            if (walker.Orders != _orders)
            {
                _orders = walker.Orders;
                if ((walker.LastOrder == FloorOrderKind.Turn || walker.LastOrder == FloorOrderKind.Undo) && walker.LastAnswer.IsAboutGround()) Refuse(Lot.WhyNot(walker.LastAnswer));
            }
            if (!b.Act) { DoorHeld = 0f; _doorSpent = false; }
            bool next = b.Next && !_nextWas, turn = b.Turn && !_turnWas;
            _nextWas = b.Next; _turnWas = b.Turn;
            Offers = LotAct.None; OnGround = false;
            if (Asleep) return true;
            if (Act != LotAct.None || Sets != null) { GoOn(b, seconds); return true; }
            if (clipboard) return Choose(walker, b, pressed, next, turn);
            Chosen = null;
            if (walker.AtNail && pressed) return false;
            LotThing thing = _lot.Find(walker.Target);
            _atDoor = AtDoor(Under(walker));
            if (thing != null && thing.Kind == LotKind.Camper && _atDoor) { Offers = LotAct.Sleep; AtTheDoor(b, seconds); return true; }
            LookAtTheGround(walker, thing);
            if (!OnGround && thing != null) Offers = _lot.WouldDo(thing, false);
            // Walking on with the button down goes on mowing.
            if (!b.Act) _mows = false;
            if (OnGround && (pressed || _mows && Offers == LotAct.Mow)) { BeginOnGround(walker); return true; }
            if (!pressed) return true;
            if (thing == null) { if (Full) Refuse(LotAct.NotHere); return true; }
            Begin(walker, thing);
            return true;
        }

        private bool _atDoor, _mows;
        private Facing _sweeps;

        private static FloorCell Under(FactoryWalker walker) => new FloorCell((int)Math.Floor(walker.Across), (int)Math.Floor(walker.Down));

        /// <summary>What lies right in front of the feet comes before a thing at the side.</summary>
        private void LookAtTheGround(FactoryWalker walker, LotThing thing)
        {
            const float Ahead = 0.85f;
            Ground = new FloorCell((int)Math.Floor(walker.Across + walker.LookAcross * Ahead), (int)Math.Floor(walker.Down + walker.LookDown * Ahead));
            if (thing != null && thing.Piece.Covers(Ground)) return;
            LotAct act = _lot.WouldDoGround(Ground);
            if (act == LotAct.None) return;
            if (act == LotAct.ArmsDone && thing != null) return;
            Offers = act; OnGround = true;
        }

        private void BeginOnGround(FactoryWalker walker)
        {
            if (Offers.IsNo()) { _lot.DoGround(Ground, Facing.Up); Refuse(Offers); return; }
            _sweeps = Math.Abs(walker.LookAcross) > Math.Abs(walker.LookDown) ? walker.LookAcross > 0f ? Facing.Right : Facing.Left
                : walker.LookDown > 0f ? Facing.Down : Facing.Up;
            _mows = Offers == LotAct.Mow;
            Start(Offers, null);
        }

        private void AtTheDoor(in FactoryButtons b, float seconds)
        {
            if (!b.Act || _doorSpent) return;
            DoorHeld += seconds;
            if (DoorHeld < Feel.DoorSeconds) return;
            DoorHeld = 0f; _doorSpent = true; Asleep = true;
        }

        public void WakeUp() { Asleep = false; }

        private void Begin(FactoryWalker walker, LotThing thing)
        {
            FloorCell a = thing.Piece.At, z = thing.Piece.Square(thing.Def.Length - 1, thing.Def.Depth - 1);
            float left = Math.Min(a.Col, z.Col), right = Math.Max(a.Col, z.Col) + 1f, top = Math.Min(a.Row, z.Row), bottom = Math.Max(a.Row, z.Row) + 1f;
            walker.LookAt(Math.Max(left + 0.3f, Math.Min(right - 0.3f, walker.Across)), Math.Max(top + 0.3f, Math.Min(bottom - 0.3f, walker.Down)));
            LotAct act = _lot.WouldDo(thing, _atDoor);
            if (act.IsNo()) { _lot.Do(thing, _atDoor); Refuse(act); return; }
            Start(act, thing);
        }

        private void Start(LotAct act, LotThing thing)
        {
            LastAct = act;
            Act = act; _thing = thing == null ? 0 : thing.Id; _touched = false; Gone = 0f; _at = 0f;
            Bars = act == LotAct.Clear && thing.Def.Barred && thing.Step == LotStep.Half;
            Loosens = act == LotAct.Clear && thing.StrokesDone == thing.Def.Strokes - 1;
            if (act.GoesOn() || act.IsStroke())
            {
                float stroke = Feel.LongStroke > 0f && (Bars || act == LotAct.Mow) ? Feel.LongStroke : _lot.Def.StrokeSeconds;
                _length = act.IsStroke() ? stroke : Math.Max(0.1f, thing.Def.WorkSeconds);
                _touch = act.IsStroke() ? _length * Feel.StrokeLands : _length * 0.98f;
            }
            else { _length = Feel.ReachSeconds + Feel.BackSeconds; _touch = Feel.ReachSeconds; }
        }

        private float _at;

        private void GoOn(in FactoryButtons b, float seconds)
        {
            _at += seconds;
            Gone = Math.Min(1f, _at / _length);
            // Letting go before the fish is salted or the pot is mended leaves it as it was.
            if (!_touched && Act.GoesOn() && !Act.IsStroke() && !b.Act) { Stop(); return; }
            if (!_touched && _at >= _touch) Touch();
            if (_at < _length) return;
            LotAct did = Act;
            LotThing thing = _lot.Find(_thing);
            Stop();
            if (!did.GoesOn() || !b.Act || thing == null) return;
            LotAct again = _lot.WouldDo(thing, _atDoor);
            if (again == did) Start(did, thing);
            else if (again == LotAct.ArmsDone || again == LotAct.NeedsBoard) Refuse(again);
        }

        private void Touch()
        {
            _touched = true;
            if (Sets != null)
            {
                LotAct no = _lot.SetDown(Sets, ChosenAt, ChosenFacing, out LotThing built);
                if (no != LotAct.None) { Refuse(no); return; }
                _thing = built.Id;
                return;
            }
            LotThing thing = _lot.Find(_thing);
            LotAct did = _thing == 0 ? _lot.DoGround(Ground, _sweeps) : _lot.Do(thing, _atDoor);
            if (did.IsNo()) Refuse(did);
        }

        private void Stop() { Act = LotAct.None; Sets = null; Gone = 0f; _touched = false; }

        private void Refuse(LotAct why) { No = why; NoLeft = Feel.NoSeconds; }

        // ---- clipboard in hand: something new to set down ----

        private bool Choose(FactoryWalker walker, in FactoryButtons b, bool pressed, bool next, bool turn)
        {
            if (next && walker.Holding == null)
            {
                int at = Chosen == null ? 0 : _lot.Def.ToSetDown.IndexOf(Chosen) + 1;
                Chosen = at < _lot.Def.ToSetDown.Count ? _lot.Def.ToSetDown[at] : null;
            }
            if (Chosen == null) return false;
            if (b.Undo || (pressed && walker.AtNail)) { Chosen = null; return b.Undo; }
            if (turn) ChosenFacing = ChosenFacing.Clockwise();
            PutBefore(walker);
            ChosenAnswer = _lot.CanSetDown(Chosen, ChosenAt, ChosenFacing);
            if (!pressed) return true;
            if (ChosenAnswer != LotAct.None) { Refuse(ChosenAnswer); return true; }
            Sets = Chosen; Chosen = null; _touched = false; _at = 0f; Gone = 0f;
            _length = Feel.ReachSeconds + Feel.BackSeconds; _touch = Feel.ReachSeconds;
            return true;
        }

        /// <summary>The squares right in front of the feet, along whichever of the floor's axes he looks.</summary>
        private void PutBefore(FactoryWalker walker)
        {
            bool lies = ChosenFacing == Facing.Right || ChosenFacing == Facing.Left;
            int wide = lies ? Chosen.Length : Chosen.Depth, deep = lies ? Chosen.Depth : Chosen.Length;
            bool level = Math.Abs(walker.LookAcross) > Math.Abs(walker.LookDown);
            // Counted from the square under his feet, so it stays put while he shifts about in it.
            int col = (int)Math.Floor(walker.Across), row = (int)Math.Floor(walker.Down);
            int left = level ? walker.LookAcross > 0f ? col + 1 : col - wide : col - (wide - 1) / 2;
            int top = level ? row - (deep - 1) / 2 : walker.LookDown > 0f ? row + 1 : row - deep;
            switch (ChosenFacing)
            {
                case Facing.Right: ChosenAt = new FloorCell(left, top); break;
                case Facing.Down: ChosenAt = new FloorCell(left + wide - 1, top); break;
                case Facing.Left: ChosenAt = new FloorCell(left + wide - 1, top + deep - 1); break;
                default: ChosenAt = new FloorCell(left, top + deep - 1); break;
            }
        }
    }
}
