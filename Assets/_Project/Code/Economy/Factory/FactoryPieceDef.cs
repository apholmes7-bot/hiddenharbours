using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>One kind of piece for a working floor: its size, its time and where its worker stands.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Factory/Piece")]
    public sealed class FactoryPieceDef : ScriptableObject
    {
        [Tooltip("Stable id, factorypiece.snake_case. Never changed once used.")]
        public string Id;
        public FactoryPieceKind Kind;
        [Tooltip("Squares along the arrow. One square is one metre.")]
        [Min(1)] public int Length = 1;
        [Tooltip("Squares to the right of the arrow.")]
        [Min(1)] public int Depth = 1;
        [Tooltip("Bolted down: cannot be pushed or turned.")]
        public bool Fixed;
        [Tooltip("Time to wash, carry, pack or wind once, in thousandths of a second. Whole steps of the floor's clock.")]
        [Min(0)] public int WorkMs;
        [Tooltip("Sides goods may enter by, as seen from behind the piece looking along its arrow.")]
        public MouthSides Mouth;
        public bool HasChute;
        [Tooltip("Does somebody stand here to work it?")]
        public bool HasStandingSquare;
        [Tooltip("Where they stand: squares along the arrow from the first square, and squares to its right.")]
        public int StandAlong, StandSide;
        [Tooltip("Layers in a full crate, or trays a tote holds.")]
        [Min(0)] public int Holds;
        [Tooltip("How long a full wind drives the belts, in thousandths of a second.")]
        [Min(0)] public int RunMs;
        [Tooltip("The squares people need round it. Left empty, the standing square above is the only one.")]
        public PlaceNeeds Needs = new PlaceNeeds();
        [Tooltip("On a floor where things wear, it stops after this many trays until it is mended. 0: never.")]
        [Min(0)] public int CareAfter;
        [Tooltip("How long mending takes, in thousandths of a second. Whole steps of the floor's clock.")]
        [Min(0)] public int MendMs;

        public FactoryPieceSpec BuildSpec() => new FactoryPieceSpec(Id, Kind, Length, Depth, Fixed, WorkMs, Mouth,
            HasChute, HasStandingSquare, StandAlong, StandSide, Holds, RunMs, Needs, CareAfter, MendMs);
    }
}
