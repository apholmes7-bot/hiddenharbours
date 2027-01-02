using System;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>What one person's buttons say this frame. Which device they came from is not asked again.</summary>
    public struct FactoryButtons
    {
        /// <summary>The way to walk as the screen shows it: across to the right, and down it.</summary>
        public float Across, Down;
        public bool Act, Run, Undo;
        /// <summary>Only for hands that have more to choose from: the next thing to set down, and turning it.</summary>
        public bool Next, Turn;
        /// <summary>The mouse, in floor metres, while its button is down.</summary>
        public bool Pointer;
        public float PointerAcross, PointerDown;
    }

    /// <summary>How walking and pushing feel. All of it is set by hand in the test place.</summary>
    [Serializable]
    public struct FactoryFeel
    {
        public float WalkSpeed, RunSpeed;
        /// <summary>The walk with a full tray against the walk without one. Nobody runs with a full tray.</summary>
        [NonSerialized] public float LoadedWalk;
        /// <summary>Seconds for a piece to slide one square.</summary>
        public float PushSeconds;
        /// <summary>A press this short while walking past still turns the piece instead of shoving it.</summary>
        public float PushDelay;
        /// <summary>
        /// Seconds a piece rests when it has just met another, however hard it is still leaned on. Without it a
        /// belt that came home is a square too far before the button is up.
        /// </summary>
        public float HomePause;
        /// <summary>The same rest, much shorter, after every other square: room to let go a little late.</summary>
        public float SquarePause;
        /// <summary>Half the width of a body, in squares.</summary>
        public float BodyHalf;
    }

    /// <summary>What a person's hands do on a floor that is more than belts. The feet and the clipboard stay the walker's.</summary>
    public interface IFloorHands
    {
        /// <summary>True when this frame's buttons were for the hands and not for moving pieces.</summary>
        bool Step(FactoryWalker walker, in FactoryButtons buttons, bool pressed, bool clipboard, float seconds);
        /// <summary>Would a press do something to this piece from this square?</summary>
        bool Useful(FactoryPiece piece, FloorCell from);
        /// <summary>In the middle of a movement: the feet stay where they are.</summary>
        bool Busy { get; }
        /// <summary>Hands full of something: the clipboard stays on its nail.</summary>
        bool Full { get; }
    }

    /// <summary>
    /// One person's feet and buttons on a working floor. It knows where they stand between squares and what
    /// they are about to touch, and it sends the floor orders; the floor alone decides. Several of these can
    /// walk one floor, each with its own name.
    /// </summary>
    public sealed class FactoryWalker
    {
        private const float Still = 0.01f, TouchAhead = 0.45f;

        private readonly FactoryFloor _floor;
        private readonly TapOrHold _press, _drag;
        private readonly FloorCell _nail;
        private bool _actWas, _undoWas, _pointerWas, _dragging, _told;
        private float _heldFor, _gripAcross, _gripDown, _lookAcross = 0f, _lookDown = -1f, _homeFor;
        private Facing _way;

        public FactoryFeel Feel;
        /// <summary>Slower or faster than the usual walk, for the hands to say: a stone rolled along is heavy.</summary>
        public float Pace { get; set; } = 1f;
        /// <summary>How the floor lies in the world. Buttons are pressed as the screen shows it; everything else here is floor squares.</summary>
        public FloorFrame Frame { get; }
        /// <summary>Null where the floor's own belts and tables are worked.</summary>
        public IFloorHands Hands { get; set; }
        public string Who { get; }
        /// <summary>Where the feet are, in squares from the back wall's left corner.</summary>
        public float Across { get; private set; }
        public float Down { get; private set; }
        public float LookAcross => _lookAcross;
        public float LookDown => _lookDown;
        public bool Walks { get; private set; }

        /// <summary>The piece a press would act on now, or 0; and whether it would reach for the nail.</summary>
        public int Target { get; private set; }
        public bool AtNail { get; private set; }

        /// <summary>The square a held piece is still sliding from: 1 at the start of the slide, 0 when it has landed.</summary>
        public float SlideLeft { get; private set; }
        public Facing SlideWay => _way;
        public FactoryPiece Holding => _floor.FindPerson(Who)?.Pushing;
        /// <summary>True while this piece is still on its way to the square the floor already gave it.</summary>
        public bool StillSliding(int piece) => SlideLeft > 0f && Holding?.Id == piece;
        /// <summary>The way a held piece is being shoved, when it is, and what the floor says to that.</summary>
        public bool Shoves { get; private set; }
        public FloorAnswer ShoveAnswer { get; private set; }

        /// <summary>The last answer to a wish of this person, and how many wishes there have been.</summary>
        public FloorAnswer LastAnswer { get; private set; }
        public FloorOrderKind LastOrder { get; private set; }
        public int Orders { get; private set; }

        public FactoryWalker(FactoryFloor floor, string who, FloorCell at, FloorCell nail, in FactoryFeel feel, float holdSeconds,
            FloorFrame frame = default)
        {
            _floor = floor; Who = who; _nail = nail; Feel = feel; Frame = frame;
            _press = new TapOrHold(holdSeconds); _drag = new TapOrHold(holdSeconds);
            Across = at.Col + 0.5f; Down = at.Row + 0.5f;
            floor.Enter(who, at);
        }

        /// <summary>Turn to look at a spot on the floor.</summary>
        public void LookAt(float across, float down)
        {
            float dx = across - Across, dy = down - Down, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length > 0.001f) { _lookAcross = dx / length; _lookDown = dy / length; }
        }

        public void Step(in FactoryButtons pressed, float seconds)
        {
            FactoryFloor.Person me = _floor.FindPerson(Who);
            if (me == null) return;
            FactoryButtons b = pressed;
            Frame.FromScreen(pressed.Across, pressed.Down, out b.Across, out b.Down);
            bool walking = b.Across * b.Across + b.Down * b.Down > Still;
            Walks = false;
            if (walking && me.Pushing == null)
            {
                float length = (float)Math.Sqrt(b.Across * b.Across + b.Down * b.Down);
                _lookAcross = b.Across / length; _lookDown = b.Down / length;
            }
            bool clipboard = _floor.ClipboardHolder == Who;
            bool actPressed = b.Act && !_actWas;
            bool handled = Hands != null && Hands.Step(this, b, actPressed, clipboard, seconds);
            if (b.Undo && !_undoWas && clipboard && !handled) Ask(FloorOrderKind.Undo);
            if (handled) _press.Reset(b.Act);
            else if (clipboard) MoveThings(me, b, walking, actPressed, seconds);
            else WorkThings(me, b, actPressed);
            _actWas = b.Act; _undoWas = b.Undo; _pointerWas = b.Pointer;

            if (me.Pushing != null) return;
            SlideLeft = 0f;
            if (me.Working || (b.Act && me.Post != null && !clipboard)) Settle(me.Cell, seconds);
            else if (walking && (Hands == null || !Hands.Busy)) Walk(me, b, clipboard, seconds);
            Choose(me, clipboard);
        }

        // ---- clipboard in hand: things move ----

        private void MoveThings(FactoryFloor.Person me, in FactoryButtons b, bool walking, bool actPressed, float seconds)
        {
            if (actPressed && AtNail && me.Pushing == null)
            {
                Ask(FloorOrderKind.HangClipboard);
                _press.Reset(true);
                return;
            }
            if (me.Pushing != null && SlideLeft > 0f) Slide(seconds);

            if (!_dragging) ReadPress(_press.Read(b.Act, walking, seconds), Target);
            if (!b.Act || _dragging) ReadDrag(b, seconds);
            if (me.Pushing == null) { Shoves = false; _heldFor = 0f; return; }

            _heldFor += seconds;
            float across = b.Across, down = b.Down;
            if (_dragging)
            {
                // The piece follows the grip. Half a square's pull is enough to ask for the next one.
                across = b.PointerAcross - _gripAcross; down = b.PointerDown - _gripDown;
                if (Math.Abs(across) < 0.5f) across = 0f;
                if (Math.Abs(down) < 0.5f) down = 0f;
            }
            Shoves = across * across + down * down > Still;
            if (!Shoves) { _told = false; _shoving = false; }
            if (!Shoves || SlideLeft > 0f) return;
            Facing way = NearestAxis(across, down, me.Pushing);
            bool changed = way != _way;
            _shoving = true;
            _way = way;
            if (changed) _homeFor = 0f;
            if (_homeFor > 0f) { _homeFor -= seconds; return; }
            FloorAnswer would = _floor.PushWouldBe(Who, way);
            if (_heldFor < Feel.PushDelay) { ShoveAnswer = would; return; }
            if (would != FloorAnswer.Done)
            {
                // Say no once, not every frame the button is leaned on.
                if (!_told || changed) Ask(FloorOrderKind.Push, 0, way);
                _told = true;
                ShoveAnswer = would;
                return;
            }
            ShoveAnswer = would;
            _told = false;
            int met = Meets(me.Pushing);
            if (Ask(FloorOrderKind.Push, 0, way) != FloorAnswer.Done) return;
            _homeFor = Meets(me.Pushing) > met ? Feel.HomePause : Feel.SquarePause;
            var none = new FloorCell(0, 0).Step(way);
            _gripAcross += none.Col; _gripDown += none.Row;
            _slideAcross = none.Col; _slideDown = none.Row;
            SlideLeft = 1f;
        }

        private float _slideAcross, _slideDown;
        private bool _shoving;

        /// <summary>
        /// The floor's own axis nearest to where he heads. On a turned floor a plain key points exactly between
        /// two of them, so a near tie keeps the way he is already pushing, and otherwise takes the one that
        /// leads from his feet through the piece.
        /// </summary>
        private Facing NearestAxis(float across, float down, FactoryPiece piece)
        {
            const float Tie = 0.72f;   // about ten degrees either side of the middle
            Facing level = across > 0f ? Facing.Right : Facing.Left, steep = down > 0f ? Facing.Down : Facing.Up;
            float a = Math.Abs(across), d = Math.Abs(down);
            if (d < a * Tie) return level;
            if (a < d * Tie) return steep;
            if (_shoving && (_way == level || _way == steep)) return _way;
            FloorCell z = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            float left = Math.Min(piece.At.Col, z.Col), right = Math.Max(piece.At.Col, z.Col) + 1;
            float top = Math.Min(piece.At.Row, z.Row), bottom = Math.Max(piece.At.Row, z.Row) + 1;
            float besideAcross = Math.Max(left - Across, Across - right), besideDown = Math.Max(top - Down, Down - bottom);
            return besideAcross > besideDown ? level : steep;
        }

        private static int Meets(FactoryPiece piece) => (piece.Next == null ? 0 : 1) + piece.FeederCount;

        private void Slide(float seconds)
        {
            float part = Math.Min(SlideLeft, seconds / Math.Max(Feel.PushSeconds, 0.01f));
            SlideLeft -= part;
            if (SlideLeft < 0.0001f) SlideLeft = 0f;
            Across += _slideAcross * part; Down += _slideDown * part;
            Walks = true;
        }

        private void ReadPress(PressRead read, int target)
        {
            if (read == PressRead.Tap && target != 0) Ask(FloorOrderKind.Turn, target);
            else if (read == PressRead.HoldBegan && target != 0) Take(target);
            else if (read == PressRead.HoldEnded) Drop(target);
        }

        private void Take(int target)
        {
            _shoving = false;
            if (Ask(FloorOrderKind.Grab, target) != FloorAnswer.Done) return;
            _heldFor = 0f; _homeFor = 0f; SlideLeft = 0f; _told = false; ShoveAnswer = FloorAnswer.Done; _pushed = _floor.EventCount;
        }

        private long _pushed;

        private void Drop(int target)
        {
            FactoryPiece held = Holding;
            if (held == null) return;
            bool turned = _heldFor < Feel.PushDelay && _pushed == _floor.EventCount;
            Across += _slideAcross * SlideLeft; Down += _slideDown * SlideLeft;
            SlideLeft = 0f;
            Ask(FloorOrderKind.LetGo);
            if (turned) Ask(FloorOrderKind.Turn, held.Id);
        }

        private int _dragTarget;

        private void ReadDrag(in FactoryButtons b, float seconds)
        {
            if (b.Pointer && !_pointerWas)
            {
                _gripAcross = b.PointerAcross; _gripDown = b.PointerDown;
                _dragTarget = _floor.On(new FloorCell((int)Math.Floor(b.PointerAcross), (int)Math.Floor(b.PointerDown)))?.Id ?? 0;
            }
            bool moved = b.Pointer && (Math.Abs(b.PointerAcross - _gripAcross) > 0.3f || Math.Abs(b.PointerDown - _gripDown) > 0.3f);
            PressRead read = _drag.Read(b.Pointer, moved, seconds);
            if (read == PressRead.HoldBegan) _dragging = _dragTarget != 0;
            ReadPress(read, _dragTarget);
            if (read == PressRead.HoldBegan && Holding == null) _dragging = false;
            if (read == PressRead.HoldEnded) _dragging = false;
        }

        // ---- clipboard on its nail: things work ----

        private void WorkThings(FactoryFloor.Person me, in FactoryButtons b, bool pressed)
        {
            Shoves = false;
            if (!b.Act)
            {
                if (me.Working) Ask(FloorOrderKind.StopWork);
                return;
            }
            if (!pressed) return;
            if (AtNail)
            {
                if (Ask(FloorOrderKind.TakeClipboard) == FloorAnswer.Done) { _press.Reset(true); _drag.Reset(b.Pointer); }
                return;
            }
            if (Hands != null) return;
            FactoryPiece piece = _floor.Find(Target);
            if (me.Carrying != FactoryGoods.None)
            {
                if (piece == null) Ask(FloorOrderKind.SetDown);
                else Ask(FloorOrderKind.PutIn, piece.Id);
                return;
            }
            if (piece == null) return;
            if (HasSomethingToTake(piece)) { Ask(FloorOrderKind.PickUp, piece.Id); return; }
            if (piece.Spec.HasStandingSquare && Ask(FloorOrderKind.StepUp, piece.Id) == FloorAnswer.Done)
                Ask(FloorOrderKind.StartWork);
        }

        private bool BeltsStandStill => _floor.WeightMs == 0;

        /// <summary>A finished tray is taken by hand only when nothing else is going to take it.</summary>
        private bool HasSomethingToTake(FactoryPiece piece)
        {
            if (piece.Kind == FactoryPieceKind.Belt) return piece.Goods != FactoryGoods.None;
            if (piece.Kind == FactoryPieceKind.Tote) return true;
            if (piece.Finished == FactoryGoods.None) return false;
            return piece.Next == null || (piece.Next.Kind == FactoryPieceKind.Belt && BeltsStandStill);
        }

        // ---- feet ----

        private void Walk(FactoryFloor.Person me, in FactoryButtons b, bool clipboard, float seconds)
        {
            float length = (float)Math.Sqrt(b.Across * b.Across + b.Down * b.Down);
            float scale = length > 1f ? 1f / length : 1f;
            bool loaded = me.Carrying != FactoryGoods.None;
            float speed = loaded ? Feel.WalkSpeed * Feel.LoadedWalk : b.Run && !clipboard ? Feel.RunSpeed : Feel.WalkSpeed;
            speed *= Pace;
            // The screen's own speed is the same every way, as it is everywhere else in the game.
            float stretch = Frame.StretchAlong(b.Across, b.Down);
            float across = b.Across * scale * stretch * speed * seconds, down = b.Down * scale * stretch * speed * seconds;
            Walks = true;
            bool wentAcross = TryStand(Across + across, Down), wentDown = TryStand(Across, Down + down);
            // Leaning on a corner slides round it, so nobody is caught on the edge of a machine.
            if (!wentAcross && !wentDown || !wentAcross && down == 0f || !wentDown && across == 0f)
                RoundTheCorner(across, down, speed * seconds);
            _floor.Walked(Who, Here);
        }

        private FloorCell Here => new FloorCell((int)Math.Floor(Across), (int)Math.Floor(Down));

        private bool TryStand(float across, float down)
        {
            if (!Free(across, down)) return false;
            Across = across; Down = down;
            return true;
        }

        private void RoundTheCorner(float across, float down, float reach)
        {
            if (Math.Abs(across) > Math.Abs(down))
            {
                float middle = (float)Math.Floor(Down) + 0.5f, aim = Down < middle ? 1f : -1f;
                float step = Math.Min(reach, Math.Abs(middle - Down));
                if (step > 0.001f && Free(Across + across, middle)) TryStand(Across, Down + aim * step);
            }
            else
            {
                float middle = (float)Math.Floor(Across) + 0.5f, aim = Across < middle ? 1f : -1f;
                float step = Math.Min(reach, Math.Abs(middle - Across));
                if (step > 0.001f && Free(middle, Down + down)) TryStand(Across + aim * step, Down);
            }
        }

        /// <summary>Free where the body would be. A square the body already overlaps never holds it fast.</summary>
        private bool Free(float across, float down)
        {
            float r = Feel.BodyHalf;
            if (across < r || down < r || across > _floor.Spec.Cols - r || down > _floor.Spec.Rows + 1 - r) return false;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -r : r, y = (i & 2) == 0 ? -r : r;
                var cell = new FloorCell((int)Math.Floor(across + x), (int)Math.Floor(down + y));
                if (_floor.CanWalk(cell)) continue;
                if (!cell.Equals(new FloorCell((int)Math.Floor(Across + x), (int)Math.Floor(Down + y)))) return false;
            }
            return _floor.CanWalk(new FloorCell((int)Math.Floor(across), (int)Math.Floor(down)));
        }

        /// <summary>Feet glide to the middle of the square the floor put them on.</summary>
        private void Settle(FloorCell cell, float seconds)
        {
            float dx = cell.Col + 0.5f - Across, dy = cell.Row + 0.5f - Down;
            float away = (float)Math.Sqrt(dx * dx + dy * dy), step = Feel.WalkSpeed * seconds;
            if (away <= step) { Across = cell.Col + 0.5f; Down = cell.Row + 0.5f; }
            else { Across += dx / away * step; Down += dy / away * step; Walks = true; }
            _lookAcross = 0f; _lookDown = -1f;
        }

        // ---- what a press would touch ----

        private void Choose(FactoryFloor.Person me, bool clipboard)
        {
            FloorCell cell = me.Cell;
            // Working feet stand on their own square; the undo of a push may have moved them there too.
            if (!cell.Equals(Here) && me.Post == null) { Across = cell.Col + 0.5f; Down = cell.Row + 0.5f; }
            float x = Across + _lookAcross * TouchAhead, y = Down + _lookDown * TouchAhead;
            Target = 0; AtNail = false;
            float best = float.MaxValue;
            bool mayHang = clipboard || (_floor.ClipboardHolder == null && me.Carrying == FactoryGoods.None && (Hands == null || !Hands.Full));
            if (mayHang && Math.Abs(cell.Col - _nail.Col) <= 1 && Math.Abs(cell.Row - _nail.Row) <= 1)
            {
                best = Away(x, y, _nail.Col, _nail.Row, 1, 1);
                AtNail = true;
            }
            for (int i = 0; i < _floor.PieceCount; i++)
            {
                FactoryPiece piece = _floor.PieceAt(i);
                if (!clipboard && Hands != null ? !Hands.Useful(piece, me.Cell) : !Useful(me, piece, clipboard)) continue;
                float away = AwayFrom(x, y, piece);
                if (away >= best) continue;
                best = away; Target = piece.Id; AtNail = false;
            }
        }

        private bool Useful(FactoryFloor.Person me, FactoryPiece piece, bool clipboard)
        {
            int reach = _floor.Spec.ReachSquares;
            FloorCell first = piece.At, last = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            int left = Math.Min(first.Col, last.Col), right = Math.Max(first.Col, last.Col);
            int top = Math.Min(first.Row, last.Row), bottom = Math.Max(first.Row, last.Row);
            bool near = me.Cell.Col >= left - reach && me.Cell.Col <= right + reach &&
                        me.Cell.Row >= top - reach && me.Cell.Row <= bottom + reach;
            if (clipboard) return near && !piece.Spec.Fixed;
            if (me.Carrying != FactoryGoods.None)
            {
                if (!near) return false;
                switch (piece.Kind)
                {
                    case FactoryPieceKind.WashTrough: return me.Carrying == FactoryGoods.MuddyTray;
                    case FactoryPieceKind.PackingTable: return me.Carrying == FactoryGoods.RinsedTray;
                    case FactoryPieceKind.CrateStand: return me.Carrying == FactoryGoods.PackedLayer;
                    case FactoryPieceKind.Crank: return false;
                    default: return true;
                }
            }
            if (near && HasSomethingToTake(piece)) return true;
            if (!piece.Spec.HasStandingSquare) return false;
            FloorCell stand = piece.StandingSquare;
            return Math.Abs(me.Cell.Col - stand.Col) <= reach && Math.Abs(me.Cell.Row - stand.Row) <= reach &&
                   _floor.CanStandAt(piece);
        }

        private static float AwayFrom(float x, float y, FactoryPiece piece)
        {
            FloorCell a = piece.At, b = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            int left = Math.Min(a.Col, b.Col), top = Math.Min(a.Row, b.Row);
            return Away(x, y, left, top, Math.Abs(a.Col - b.Col) + 1, Math.Abs(a.Row - b.Row) + 1);
        }

        private static float Away(float x, float y, int left, int top, int wide, int deep)
        {
            float dx = Math.Max(0f, Math.Max(left - x, x - left - wide)), dy = Math.Max(0f, Math.Max(top - y, y - top - deep));
            // Inside or level with two at once, the nearer middle wins.
            float mx = left + wide * 0.5f - x, my = top + deep * 0.5f - y;
            return dx * dx + dy * dy + (mx * mx + my * my) * 0.01f;
        }

        private FloorAnswer Ask(FloorOrderKind kind, int piece = 0, Facing way = Facing.Right)
        {
            LastOrder = kind;
            LastAnswer = _floor.Do(new FloorOrder(kind, Who, piece, way));
            Orders++;
            return LastAnswer;
        }
    }
}
