using System;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The clipboard on the camper's side. In his hand the squares show, a thing in front of him can be pushed or turned, and
    /// something new can be set down in front of him. Hung up again, the ground is for work.
    /// </summary>
    public sealed partial class LotHere
    {
        private LotNail _nail;
        private LotList _list;
        private ILooseLoad _board;
        private LoadLook _boardLook;
        private LotPieceDef _chosen;
        private Facing _chosenFacing;
        private FloorCell _chosenAt;
        private LotAct _chosenAnswer;
        private bool _chosenShown;
        private LotThing _movable;
        private int _pushed;

        public bool HasClipboard => _board != null;
        public LotPieceDef Chosen => _chosen;
        public LotAct ChosenAnswer => _chosenAnswer;
        public FloorCell ChosenAt => _chosenAt;
        public Facing ChosenFacing => _chosenFacing;

        private bool OnHisGround
        {
            get
            {
                Vector2 feet = ToFloor(Actor.Position);
                return feet.x > -1f && feet.y > -1f && feet.x < Lot.Def.Cols + 1f && feet.y < Lot.Def.Rows + 1f;
            }
        }

        private Vector2 NailSpot => ToWorld(Lot.Def.Nail.x + 0.5f, Lot.Def.Nail.y + 1.1f);

        // ---- taking it and hanging it up ----

        private void TakeBoard()
        {
            if (_board != null) return;
            FloorAnswer may = Lot.Floor.Do(new FloorOrder(FloorOrderKind.TakeClipboard, Me));
            if (may != FloorAnswer.Done) return;
            _boardLook ??= new LoadLook
            {
                Id = "clipboard", Cells = new[] { BoardPicture }, Hands = 1, Tucks = true,
                TakeLabel = TakeBoardWords, PutLabel = HangBoardWords,
            };
            _board = Hands?.TakeLoad(_boardLook, NailSpot);
            if (_board == null || !_board.IsCarried) { PutBoardAway(); return; }
            _board.StandsBack = AlwaysBack;
            _board.Placed += OnBoardPlaced;
            if (!_noteSaid && !HasBuilt) { _noteSaid = true; Say(NoteWords); }
        }

        // The camper's note, once a visit, until something of his own stands on the lot.
        internal const string NoteWords = "The clipboard is for moving things and setting down new ones.";
        private bool _noteSaid;

        private bool HasBuilt
        {
            get
            {
                for (int i = 0; i < Lot.Floor.PieceCount; i++)
                {
                    LotThing thing = Lot.Find(Lot.Floor.PieceAt(i).Id);
                    if (thing != null && thing.Def.CostBoards > 0) return true;
                }
                return false;
            }
        }

        private static readonly Func<bool> AlwaysBack = () => true;

        // It is never left lying: let go of for any reason, it is on its nail again.
        private void OnBoardPlaced(ILooseLoad _) => PutBoardAway();

        private void PutBoardAway()
        {
            _chosen = null; _chosenShown = false; _movable = null;
            if (Lot.Floor.ClipboardHolder == Me) { LetGoOfPushed(); Lot.Floor.Do(new FloorOrder(FloorOrderKind.HangClipboard, Me)); }
            if (_board == null) return;
            ILooseLoad was = _board;
            _board = null;
            was.Placed -= OnBoardPlaced;
            was.Spend();
        }

        // ---- what it offers ----

        // How far in from its edge his hand sets a thing down. He steps up until his palm is there, and must not step onto its
        // ground by it, or it no longer fits: an arm is shortest to the north and south.
        private const float Grip = 0.1f;

        private void LookWithBoard(Vector2 feet, Vector2 ahead)
        {
            _spot = Actor.Position;
            _chosenShown = _chosen != null && OnHisGround;
            if (_chosen != null)
            {
                _chosenAt = Before(_chosen, _chosenFacing, CellAt(feet), _way);
                _chosenAnswer = Lot.CanSetDown(_chosen, _chosenAt, _chosenFacing);
                if (_chosenShown)
                {
                    FloorCell z = FactoryPiece.SquareFrom(_chosenAt, _chosenFacing, _chosen.Length - 1, _chosen.Depth - 1);
                    Vector2 edge = Nearest(Rect.MinMaxRect(Mathf.Min(_chosenAt.Col, z.Col) + Grip, Mathf.Min(_chosenAt.Row, z.Row) + Grip,
                        Mathf.Max(_chosenAt.Col, z.Col) + 1f - Grip, Mathf.Max(_chosenAt.Row, z.Row) + 1f - Grip), feet);
                    _spot = ToWorld(edge.x, edge.y);
                }
                return;
            }
            for (int i = 0; i < Place.LooksAhead.Length && _movable == null; i++)
            {
                FactoryPiece on = Lot.Floor.On(CellAt(feet + ahead * Place.LooksAhead[i]));
                if (on != null && !on.Spec.Fixed) _movable = Lot.Find(on.Id);
            }
            if (_movable != null) _spot = Clasp(_movable.Piece, feet);
        }

        /// <summary>The square a new thing stands on, counted from the one under his feet, so that it holds still while he shifts about in it.</summary>
        public static FloorCell Before(LotPieceDef def, Facing facing, FloorCell feet, Facing way)
        {
            bool lies = facing == Facing.Right || facing == Facing.Left;
            int wide = lies ? def.Length : def.Depth, deep = lies ? def.Depth : def.Length;
            int left = way == Facing.Right ? feet.Col + 1 : way == Facing.Left ? feet.Col - wide : feet.Col - (wide - 1) / 2;
            int top = way == Facing.Down ? feet.Row + 1 : way == Facing.Up ? feet.Row - deep : feet.Row - (deep - 1) / 2;
            switch (facing)
            {
                case Facing.Right: return new FloorCell(left, top);
                case Facing.Down: return new FloorCell(left + wide - 1, top);
                case Facing.Left: return new FloorCell(left + wide - 1, top + deep - 1);
                default: return new FloorCell(left, top + deep - 1);
            }
        }

        internal const string TakeBoardWords = "take the clipboard", HangBoardWords = "hang the clipboard up",
            SetDownWords = "set it down", TurnWords = "turn", NewWords = "something new", PushWords = "push it", NextWords = "next";

        private int BoardActions => _chosenShown ? 3 : _movable != null ? 3 : 1;

        private string BoardLabel(int index)
        {
            if (_chosenShown)
                return index == 0 ? _chosenAnswer == LotAct.None ? SetDownWords : LotPictures.Why(_chosenAnswer) : index == 1 ? TurnWords : NewWords;
            if (_movable != null) return index == 0 ? PushWords : index == 1 ? TurnWords : NewWords;
            return NewWords;
        }

        private bool BoardMay(int index) => !_chosenShown || index != 0 || _chosenAnswer == LotAct.None;

        private bool TryReachWithBoard(int action, out HandReach reach)
        {
            reach = default;
            int index = Mathf.Max(0, action);
            if (_chosenShown && index == 0 && _chosenAnswer == LotAct.None) { reach = new HandReach(HandMove.Put, HandPlace.Ground, _spot); return true; }
            if (!_chosenShown && _movable != null && index == 1) { reach = new HandReach(HandMove.Take, HandPlace.Waist, _spot, comesUp: true); return true; }
            return false;
        }

        private void PressWithBoard(in InteractActor actor, int index)
        {
            if (_chosenShown)
            {
                if (index == 1) { _chosenFacing = _chosenFacing.Clockwise(); return; }
                if (index == 2) { OpenList(actor); return; }
                LotAct no = _chosenAnswer == LotAct.None ? Lot.SetDown(_chosen, _chosenAt, _chosenFacing, out _) : _chosenAnswer;
                if (no != LotAct.None) { Say(LotPictures.Why(no)); return; }
                _chosen = null; _chosenShown = false;
                return;
            }
            if (_movable == null || index == 2) { OpenList(actor); return; }
            if (index == 1) { Refuse(Lot.Floor.Do(new FloorOrder(FloorOrderKind.Turn, Me, _movable.Id))); return; }
            StartPushing(actor);
        }

        private static void Refuse(FloorAnswer no) { if (no != FloorAnswer.Done) Say(LotPictures.Why(Lot.WhyNot(no))); }

        // ---- something new ----

        private void OpenList(in InteractActor actor) => (_list ??= new LotList(this)).Open(actor, 0);

        internal static string HeadWords(int boards, int coins) => "boards " + boards + "      coins " + coins;
        internal static string RowWords(LotPieceDef def) => def.Name + ":  " + LotPictures.Cost(def);

        private void Choose(LotPieceDef def) { _chosen = def; _chosenFacing = Facing.Right; }

        // ---- pushing ----

        private void StartPushing(in InteractActor actor)
        {
            LotThing thing = _movable;
            Facing way = _way;
            FloorAnswer no = Lot.Floor.Do(new FloorOrder(FloorOrderKind.Grab, Me, thing.Id));
            if (no == FloorAnswer.Done)
            {
                _pushed = thing.Id;
                no = Lot.Floor.PushWouldBe(Me, way);
            }
            if (no != FloorAnswer.Done) { LetGoOfPushed(); Refuse(no); return; }
            Begin(actor, Place.Push, _spot, () =>
            {
                FloorAnswer went = Lot.Floor.Do(new FloorOrder(FloorOrderKind.Push, Me, thing.Id, way));
                if (went != FloorAnswer.Done) { Refuse(went); return false; }
                return Lot.Floor.PushWouldBe(Me, way) == FloorAnswer.Done;
            });
            if (!WorkActs.IsBusy(actor)) LetGoOfPushed();
        }

        private void LetGoOfPushed()
        {
            if (_pushed == 0) return;
            _pushed = 0;
            Lot.Floor.Do(new FloorOrder(FloorOrderKind.LetGo, Me));
        }

        /// <summary>The nail on the camper's side: the clipboard is taken from it and hung on it.</summary>
        private sealed class LotNail : IInteractable, IHandAct
        {
            private readonly LotHere _here;
            public LotNail(LotHere here) => _here = here;

            public string Id => _here.Place.Id + ".nail";
            public string VerbLabel => _here._board != null ? HangBoardWords : TakeBoardWords;
            public Vector2 WorldPosition => _here.NailSpot;
            public float ReachMeters => 0.9f;
            public int Priority => _here._board != null ? InteractPriority.NearContainer : InteractPriority.Fixture;
            public InteractContext Contexts => InteractContext.OnFoot;
            public bool RequiresFacing => false;
            public bool IsAvailable => _here.IsHis && _here._held == null;

            public bool TryHandReach(in InteractActor actor, int action, out HandReach reach)
            {
                reach = _here._board != null
                    ? new HandReach(HandMove.Put, HandPlace.Waist, WorldPosition, _here._board as ICarriable, comesUp: true)
                    : new HandReach(HandMove.Take, HandPlace.Waist, WorldPosition, comesUp: true, needsHand: true);
                return _here._board != null || _here.Hands != null && _here.Hands.HasRoomFor(1);
            }

            public void Interact(in InteractActor actor)
            {
                if (_here._board != null) _here.PutBoardAway();
                else if (_here.Hands != null && _here.Hands.HasRoomFor(1)) _here.TakeBoard();
                else _here.Hands?.SayFull();
            }
        }

        /// <summary>The list of what can be set down, a page at a time.</summary>
        private sealed class LotList : IInteractable, IMultiActionInteractable, IHandAct
        {
            private readonly LotHere _here;
            private readonly InteractChoiceList _rows = new InteractChoiceList();
            private int _from, _shown;

            public LotList(LotHere here) => _here = here;

            public void Open(in InteractActor actor, int from)
            {
                GameConfig config = GameServices.Config;
                int most = config != null ? config.InteractChooserMaxRows : GameConfig.DefaultInteractChooserMaxRows, all = Things.Count;
                _from = from < all ? from : 0;
                _shown = all <= most ? all : Mathf.Min(most - 1, all - _from);
                _rows.Clear();
                _rows.BuildActionsOf(this, most);
                string has = HeadWords(_here.Lot.Boards, _here.Lot.Coins);
                if (!InteractChooser.OpenUnregistered(_rows, actor, 360f, has)) Say(LotPictures.Why(LotAct.NeedsBoard));
            }

            private System.Collections.Generic.List<LotPieceDef> Things => _here.Lot.Def.ToSetDown;
            private bool IsNext(int index) => index == _shown && _shown < Things.Count;

            public string Id => _here.Place.Id + ".list";
            public string VerbLabel => NewWords;
            public Vector2 WorldPosition => Actor.Position;
            public float ReachMeters => _here.Place.ReachMeters;
            public int Priority => InteractPriority.Fixture;
            public InteractContext Contexts => InteractContext.OnFoot;
            public bool RequiresFacing => false;
            public bool IsAvailable => _here._board != null;

            public int ActionCount => _shown + (_shown < Things.Count ? 1 : 0);
            public string ActionLabel(int index)
                => IsNext(index) ? NextWords : RowWords(Things[_from + index]);
            public bool ActionAvailable(int index)
                => IsNext(index) || Things[_from + index].CostBoards <= _here.Lot.Boards && Things[_from + index].CostCoins <= _here.Lot.Coins;

            // A choice on paper: no thing changes place.
            public bool TryHandReach(in InteractActor actor, int action, out HandReach reach) { reach = default; return false; }
            public void Interact(in InteractActor actor) { }
            public void Interact(in InteractActor actor, int index)
            {
                if (IsNext(index)) Open(actor, _from + _shown); else _here.Choose(Things[_from + index]);
            }
        }
    }
}
