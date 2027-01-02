using System;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    public enum FactoryPieceKind { WashTrough = 0, Belt = 1, PackingTable = 2, CrateStand = 3, Crank = 4, Tote = 5,
        /// <summary>Takes up squares and is moved like the rest, but the belts have nothing to do with it.</summary>
        Fixture = 6 }

    /// <summary>What one pair of hands, one belt or one slot can hold. Every value but None is one tray's worth.</summary>
    public enum FactoryGoods { None = 0, MuddyTray = 1, RinsedTray = 2, PackedLayer = 3 }

    /// <summary>The sides goods may enter by, named as if standing behind the piece and looking along its arrow.</summary>
    [Flags]
    public enum MouthSides { None = 0, Back = 1, Left = 2, Front = 4, Right = 8, All = Back | Left | Front | Right }

    /// <summary>Everything a person can ask of the floor. There is no other way to change it by hand.</summary>
    public enum FloorOrderKind
    {
        TakeClipboard, HangClipboard,
        Grab, Push, LetGo, Turn, Undo,
        StepUp, StepAway, StartWork, StopWork,
        PickUp, PutIn, SetDown,
        Leave
    }

    /// <summary>One request, small enough to send to whoever decides. Who is always named.</summary>
    public readonly struct FloorOrder
    {
        public readonly FloorOrderKind Kind;
        public readonly string Who;
        public readonly int Piece;
        public readonly Facing Way;

        public FloorOrder(FloorOrderKind kind, string who, int piece = 0, Facing way = Facing.Right)
        {
            Kind = kind; Who = who; Piece = piece; Way = way;
        }
    }

    /// <summary>The floor's answer. Everything after Done is a refusal that changed nothing.</summary>
    public enum FloorAnswer
    {
        Done = 0,
        Wall, PieceInTheWay, PersonInTheWay, DoorMark, NoRoomToWalk, NoRoomForGoods,
        FixedInPlace, SomeoneHasClipboard, NeedsClipboard, HandsBusy, HandsEmpty, HeldBySomeone,
        NotHolding, OutOfReach, PostTaken, NoPost, WrongGoods, Full, Empty, NothingToUndo, NoSuchPiece, UnknownPerson,
        /// <summary>Somebody would have no way out.</summary>
        ShutsSomeoneIn,
        /// <summary>Something could no longer be reached. Only a floor that keeps its ways open refuses this.</summary>
        BlocksTheWay
    }

    public static class FloorAnswers
    {
        /// <summary>A no that comes from the ground there and what stands on it, not from who asks.</summary>
        public static bool IsAboutGround(this FloorAnswer answer)
            => (answer >= FloorAnswer.Wall && answer <= FloorAnswer.NoRoomToWalk) || answer == FloorAnswer.ShutsSomeoneIn || answer == FloorAnswer.BlocksTheWay;
    }

    /// <summary>Things worth a sound or a small movement. Presentation only; no rule reads them back.</summary>
    public enum FloorEventKind { Joined, Refused, Moved, Turned, ToteSet, TrayMoved, TrayRinsed, LayerPacked, CrateFilled, WeightDown, WornOut, Mended, ShookHead }

    /// <summary>What a worker is away for, besides standing at a job.</summary>
    public enum FloorErrand { None, Mend, SeeWhy }

    public readonly struct FloorEvent
    {
        public readonly FloorEventKind Kind;
        public readonly int Piece;
        public readonly FloorCell At;
        public FloorEvent(FloorEventKind kind, int piece, FloorCell at) { Kind = kind; Piece = piece; At = at; }
    }

    /// <summary>Why a piece is standing still, so the floor can show the mistake instead of explaining it.</summary>
    public enum FactoryTrouble { None, PointsWrongWay, Gap, WrongGoods, NoHands, NoDrive, WaitingForRoom, WornOut }
}
