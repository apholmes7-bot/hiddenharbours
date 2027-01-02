using System;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>What a press does on the lot: one offer for the whole ground, for whatever is in front of him.</summary>
    public sealed partial class LotHere
    {
        private LotTouch _touch;
        private LotThing _thing;
        private FloorCell _cell;
        private LotAct _act;
        private bool _fishInHand, _again;
        private Vector2 _spot;
        private Facing _way;
        private string _label = "";

        /// <summary>Whether the key is down. Tests give their own.</summary>
        public Func<bool> KeyHeld { get; set; }

        public LotAct Offers => _act;
        public int OffersOn => _thing?.Id ?? 0;

        private bool Held => KeyHeld != null ? KeyHeld()
            : Keyboard.current != null && Keyboard.current[Key.E].isPressed || PadInput.Held(PadAct.Interact);

        // ---- what is in front of him ----

        private void LookAt(in InteractActor actor)
        {
            _thing = null; _act = LotAct.None; _fishInHand = false; _label = "";
            _movable = null;
            if (!InteractActorProbe.Has || !IsHis || actor.Context != InteractContext.OnFoot) { _chosenShown = false; return; }
            Vector2 feet = ToFloor(actor.Position);
            _frame.FromScreen(actor.Facing.x, -actor.Facing.y, out float across, out float down);
            var ahead = new Vector2(across, down);
            _way = Mathf.Abs(across) > Mathf.Abs(down) ? across > 0f ? Facing.Right : Facing.Left : down > 0f ? Facing.Down : Facing.Up;
            if (_board != null) { LookWithBoard(feet, ahead); return; }

            for (int i = 0; i < Place.LooksAhead.Length && _thing == null; i++)
            {
                FactoryPiece on = Lot.Floor.On(CellAt(feet + ahead * Place.LooksAhead[i]));
                if (on != null) TryOffer(Lot.Find(on.Id), true);
            }
            if (_thing == null) LookAtTheGrass(feet, ahead);
            if (_thing == null && _act == LotAct.None) LookBeside(feet);
            if (_act == LotAct.None) return;
            _spot = _thing != null ? Clasp(_thing.Piece, feet) : ToWorld(_cell.Col + 0.5f, _cell.Row + 0.5f);
            _label = _act.IsNo() ? LotPictures.InTheBox(_act) : Words();
        }

        private bool TryOffer(LotThing thing, bool sayNo)
        {
            if (thing == null || thing.Kind == LotKind.Camper || thing.Kind == LotKind.LampPost) return false;
            bool fish = false;
            LotAct act = Lot.Carrying == LotGoods.None && thing.Kind == LotKind.SaltTable && FishInHand() ? LotAct.PutIn : Lot.WouldDo(thing, false);
            if (act == LotAct.PutIn && Lot.Carrying == LotGoods.None) { fish = true; if (Lot.RoomIn(thing) <= 0) act = LotAct.NoRoom; }
            if (act == LotAct.None || act == LotAct.NotHere || act.IsNo() && !sayNo) return false;
            _thing = thing; _act = act; _fishInHand = fish;
            return true;
        }

        private void LookAtTheGrass(Vector2 feet, Vector2 ahead)
        {
            _cell = CellAt(feet + ahead * Place.GrassAhead);
            _act = Lot.WouldDoGround(_cell);
        }

        private void LookBeside(Vector2 feet)
        {
            LotThing best = null;
            float near = Place.Beside;
            for (int i = 0; i < Lot.ThingCount; i++)
            {
                LotThing it = Lot.ThingAt(i);
                float off = Vector2.Distance(Nearest(Ground(it.Piece), feet), feet);
                if (off > near || !TryOffer(it, false)) continue;
                best = it; near = off;
            }
            if (best != null) TryOffer(best, false);
        }

        // The spot of a thing his hand comes to: its near edge, a little in from the corners.
        private Vector2 Clasp(FactoryPiece piece, Vector2 feet)
        {
            const float In = 0.3f;
            Rect ground = Ground(piece);
            Vector2 at = Nearest(Rect.MinMaxRect(ground.xMin + In, ground.yMin + In, ground.xMax - In, ground.yMax - In), feet);
            return ToWorld(at.x, at.y);
        }

        private ICatchHands HandsForFish => HandActs.HandsOf(Actor) as ICatchHands;

        private bool FishInHand()
        {
            ICatchHands hands = HandsForFish;
            return hands != null && hands.TryPeekHand(out CatchItem item) && item.Category != FishCategory.Shellfish && item.Category != FishCategory.Tidepool;
        }

        private string Words()
        {
            switch (_act)
            {
                case LotAct.Clear: return LotPictures.Joined(ClearWords, _thing.Def.Name);
                case LotAct.Take: return LotPictures.Joined(TakeWords, LotPictures.NameOf(Lot.NextOut(_thing)));
                case LotAct.PutIn:
                    return LotPictures.Joined(_thing.Kind == LotKind.DryRack ? HangWords : PutWords, LotPictures.NameOf(_fishInHand ? LotGoods.RawFish : Lot.Carrying));
                case LotAct.Sow: return LotPictures.Joined(SowWords, LotPictures.NameOf(Lot.NextCrop));
                case LotAct.Pull: return LotPictures.Joined(PullWords, LotPictures.NameOf(_thing.Crop));
                default: return PlainWords(_act);
            }
        }

        internal const string ClearWords = "clear the ", TakeWords = "take the ", PutWords = "put down the ", HangWords = "hang up the ", SowWords = "sow ", PullWords = "pull the ";

        /// <summary>The deeds that name nothing.</summary>
        internal static string PlainWords(LotAct act)
        {
            switch (act)
            {
                case LotAct.Mow: return "cut the grass";
                case LotAct.Gather: return "gather the hay";
                case LotAct.Chop: return "split it for the stove";
                case LotAct.OpenGate: return "open the gate";
                case LotAct.ShutGate: return "shut the gate";
                case LotAct.Salt: return "salt the fish";
                case LotAct.Mend: return "mend it with a board";
                case LotAct.Water: return "water the bed";
                default: return "";
            }
        }

        // ---- the press ----

        private static bool FillsArms(LotAct act) => act == LotAct.Take || act == LotAct.Gather || act == LotAct.Pull;

        private bool NoRoomInArms => _held == null && (Hands == null || !Hands.HasRoomFor(2));

        private bool TryReachOnLot(out HandReach reach)
        {
            reach = default;
            if (_act.IsNo() || _act == LotAct.Clear || _act == LotAct.Chop || _act == LotAct.Mow) return false;
            bool low = _act == LotAct.Gather || _act == LotAct.Sow || _act == LotAct.Pull || _thing.IsLoose
                       || _act == LotAct.PutIn && (_thing.Kind == LotKind.HeapCorner || _thing.Kind == LotKind.StoneHeap);
            HandPlace place = low ? HandPlace.Ground : HandPlace.Waist;
            if (FillsArms(_act))
            {
                if (NoRoomInArms) return false;
                reach = new HandReach(HandMove.Take, place, _spot, bothArms: true);
            }
            else if (_act == LotAct.PutIn)
            {
                ICarriable what = _fishInHand ? CarriedItem.Held(HandActs.HandsOf(Actor), HandLoad.Catch) : _held?.Load as ICarriable;
                reach = new HandReach(HandMove.Put, place, _spot, what, bothArms: !_fishInHand);
            }
            else if (_act == LotAct.OpenGate || _act == LotAct.ShutGate) reach = new HandReach(HandMove.Take, HandPlace.Handle, _spot);
            else reach = new HandReach(_act == LotAct.Sow ? HandMove.Put : HandMove.Take, place, _spot);
            return true;
        }

        private void Press(in InteractActor actor)
        {
            if (_act == LotAct.None) return;
            if (_act.IsNo()) { Say(LotPictures.Why(_act)); return; }
            if (FillsArms(_act) && NoRoomInArms) { Hands?.SayFull(); return; }
            switch (_act)
            {
                case LotAct.Clear: Strike(actor, _thing.Id, LotAct.Clear); return;
                case LotAct.Chop: Strike(actor, _thing.Id, LotAct.Chop); return;
                case LotAct.Mow: Mow(actor); return;
            }
            ByHand(_thing, _act, _spot);
            _again = _act.GoesOn();
        }

        /// <summary>What an act takes and what it gives go into one and the same file, whatever asks for a save in between.</summary>
        private static IDisposable OneFile() => GameServices.Save?.DeferWrites();

        // The deed itself, at the moment the hand is there.
        private void ByHand(LotThing thing, LotAct act, Vector2 spot)
        {
            using IDisposable whole = OneFile();
            LotAct did;
            if (act == LotAct.PutIn && _fishInHand)
            {
                if (!Lot.PutOne(thing, LotGoods.RawFish)) { Say(LotPictures.Why(LotAct.NoRoom)); return; }
                HandsForFish?.TryTakeFromHand(out _);
                return;
            }
            did = thing == null ? Lot.DoGround(_cell, _way) : Lot.Do(thing, false);
            if (did.IsNo()) Say(LotPictures.Why(did));
            Settle(spot);
        }

        // Salting goes on fish by fish while the key is down.
        private void GoOnByHand(InteractActor actor, IHandFigure hand)
        {
            if (!Held || hand == null || _thing == null || Lot.Find(_thing.Id) != _thing || Lot.WouldDo(_thing, false) != _act) { _again = false; return; }
            LotThing thing = _thing;
            LotAct act = _act;
            Vector2 spot = _spot;
            if (!TryReachOnLot(out HandReach reach) || !hand.TryReach(reach, (in InteractActor _) => ByHand(thing, act, spot))) _again = false;
        }

        // ---- work with both hands ----

        private WorkMoveDef MoveFor(LotThing thing, LotAct act)
            => act == LotAct.Clear && (thing.Def.Prised || thing.Def.Barred && thing.Step == LotStep.Half) ? Place.Bar : Place.Axe;

        private void Begin(in InteractActor actor, WorkMoveDef move, Vector2 at, WorkDeed deed)
        {
            IWorkFigure figure = WorkActs.FigureOf(actor);
            if (figure == null || !figure.TryWork(move, at, deed)) Hands?.SayFull();
        }

        private void Strike(in InteractActor actor, int id, LotAct act)
        {
            LotThing thing = Lot.Find(id);
            WorkMoveDef move = MoveFor(thing, act);
            Begin(actor, move, _spot, () =>
            {
                using IDisposable whole = OneFile();
                for (int i = 0; i < move.StrokesAContact; i++)
                {
                    if (Lot.Find(id) != thing || Lot.WouldDo(thing, false) != act) break;
                    Lot.Do(thing, false);
                    if (act == LotAct.Chop) break;   // one billet a blow
                }
                Settle(_spot);
                if (Lot.Find(id) != thing) return false;
                LotAct next = Lot.WouldDo(thing, false);
                if (next == LotAct.ArmsDone) Say(LotPictures.Why(next));
                return next == act && MoveFor(thing, act) == move;
            });
        }

        private void Mow(in InteractActor actor)
        {
            Facing way = _way;
            Vector2 from = ToFloor(actor.Position), to = new Vector2(_cell.Col + 0.5f, _cell.Row + 0.5f);
            // Straight ahead of him, so that the swath is as straight as the squares.
            if (way == Facing.Left || way == Facing.Right) to.y = from.y; else to.x = from.x;
            FloorCell cell = _cell;
            Begin(actor, Place.Scythe, ToWorld(to.x, to.y), () =>
            {
                if (Lot.WouldDoGround(cell) == LotAct.Mow) Lot.DoGround(cell, way);   // never the hay he has just laid
                FloorCell one = new FloorCell(0, 0).Step(way);
                cell = CellAt(ToFloor(Actor.Position) + new Vector2(one.Col, one.Row) * (Place.GrassAhead + Place.Scythe.StepMeters));
                // The scythe goes half a square a turn: while the next square still stands he walks on to it.
                LotAct next = Lot.WouldDoGround(cell);
                if (next != LotAct.Mow) next = Lot.WouldDoGround(cell.Step(way));
                if (next == LotAct.ArmsDone) Say(LotPictures.Why(next));
                return next == LotAct.Mow;
            });
        }

        /// <summary>The lot as the common key sees it.</summary>
        private sealed class LotTouch : IInteractable, IMultiActionInteractable, IHandAct
        {
            private readonly LotHere _here;
            public LotTouch(LotHere here) => _here = here;

            public string Id => _here.Place.Id;
            public string VerbLabel => _here._board != null ? _here.BoardLabel(0) : _here._label;
            public Vector2 WorldPosition => _here._spot;
            public float ReachMeters => _here.Place.ReachMeters;
            // With the clipboard and nothing before him, its nail comes first.
            public int Priority => _here._held != null || _here._board != null && (_here._chosenShown || _here._movable != null) || _here._fishInHand ? InteractPriority.NearContainer : InteractPriority.Fixture;
            public InteractContext Contexts => InteractContext.OnFoot;
            public bool RequiresFacing => false;
            public bool IsAvailable => _here._board != null ? _here._chosenShown || _here._movable != null || _here.OnHisGround : _here._act != LotAct.None;

            public int ActionCount => _here._board != null ? _here.BoardActions : 1;
            public string ActionLabel(int index) => _here._board != null ? _here.BoardLabel(index) : _here._label;
            public bool ActionAvailable(int index) => _here._board == null || _here.BoardMay(index);

            public bool TryHandReach(in InteractActor actor, int action, out HandReach reach)
                => _here._board != null ? _here.TryReachWithBoard(action, out reach) : _here.TryReachOnLot(out reach);

            public void Interact(in InteractActor actor) => Interact(actor, 0);

            public void Interact(in InteractActor actor, int index)
            {
                using System.IDisposable whole = OneFile();
                if (_here._board != null) _here.PressWithBoard(actor, index); else _here.Press(actor);
            }
        }
    }
}
