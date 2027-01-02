using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>One kind of thing on a lot: how much ground it takes, what it costs and what it gives.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lot/Piece")]
    public sealed class LotPieceDef : ScriptableObject
    {
        [Tooltip("Stable id, lotpiece.snake_case. Never changed once used.")]
        public string Id;
        public LotKind Kind;
        [Tooltip("What the player reads.")]
        public string Name;
        [Tooltip("Squares along the arrow, and squares to its right. One square is one metre.")]
        [Min(1)] public int Length = 1;
        [Min(1)] public int Depth = 1;
        [Tooltip("Stays where it is: cannot be pushed or turned.")]
        public bool Fixed;
        [Header("To set one down")]
        [Min(0)] public int CostBoards;
        [Min(0)] public int CostCoins;
        [Header("To clear one away")]
        [Min(0)] public int Strokes;
        [Min(0)] public int GivesBoards, GivesCoins, GivesPots;
        [Header("To use one")]
        [Tooltip("How many things it holds.")]
        [Min(0)] public int Holds;
        [Tooltip("Seconds of hand work for each thing.")]
        [Min(0f)] public float WorkSeconds;

        [Header("Where people come to it")]
        [Tooltip("The squares people need round it.")]
        public PlaceNeeds Needs = new PlaceNeeds();

        [Header("Cleared in four steps")]
        [Tooltip("What it is once it lies loose. None: it is gone with the last stroke.")]
        public LotGoods CarriedAs;
        [Min(1)] public int CarriedCount = 1;
        [Tooltip("Dug round with the shovel first, then levered loose with the iron bar.")]
        public bool Barred;
        [Tooltip("Prised up with the bar from the first stroke; otherwise the axe has it.")]
        public bool Prised;
        [Tooltip("Too wide for the arms: rolled along the ground.")]
        public bool Rolls;
        [Tooltip("The steps in which nobody walks through it.")]
        public LotSteps BlocksIn = LotSteps.Whole | LotSteps.Half | LotSteps.Loose;

        [Header("A camper that has seen better days")]
        [Min(0)] public int WashStrokes;
        [Min(0)] public int PaintStrokes, PaintCoins;

        [Header("Its pictures")]
        public LotPicture Picture = new LotPicture();

        private FactoryPieceSpec _spec;

        public FactoryPieceSpec Spec => _spec != null && _spec.Id == Id && _spec.Length == Length && _spec.Depth == Depth && _spec.Fixed == Fixed
            ? _spec : _spec = new FactoryPieceSpec(Id, FactoryPieceKind.Fixture, Length, Depth, Fixed, 0, MouthSides.None, false, false, 0, 0, 0, 0, NeedsNow());

        public bool IsHeap => Strokes > 0;

        /// <summary>
        /// What lies on the ground is worked at from whichever side is open, whatever square its picture is drawn
        /// for, and so is a thing whose squares nobody has named. A fence asks for nobody.
        /// </summary>
        private PlaceNeeds NeedsNow()
        {
            if (Kind == LotKind.Fence || (!IsHeap && Needs.Free.Count > 0)) return Needs;
            var any = new PlaceNeeds { Pass = Needs.Pass, MendAlongLine = Needs.MendAlongLine };
            for (int along = 0; along < Length; along++)
            {
                any.Free.Add(new FreeSquare(FreeUse.Work, along, Depth, 1));
                any.Free.Add(new FreeSquare(FreeUse.Work, along, -1, 1, Facing.Down));
            }
            for (int side = 0; side < Depth; side++)
            {
                any.Free.Add(new FreeSquare(FreeUse.Work, -1, side, 1, Facing.Right));
                any.Free.Add(new FreeSquare(FreeUse.Work, Length, side, 1, Facing.Left));
            }
            return any;
        }
    }
}
