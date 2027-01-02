using System;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// One kind of piece. Its first square carries the mouth and its last square the chute, both along
    /// the arrow. The piece turns about its first square, so four quarter turns bring it home.
    /// </summary>
    public sealed class FactoryPieceSpec
    {
        public string Id { get; }
        public FactoryPieceKind Kind { get; }
        /// <summary>Squares along the arrow.</summary>
        public int Length { get; }
        /// <summary>Squares to the right of the arrow.</summary>
        public int Depth { get; }
        public bool Fixed { get; }
        /// <summary>Time to wash, carry, pack or wind once.</summary>
        public int WorkMs { get; }
        public MouthSides Mouth { get; }
        public bool HasChute { get; }
        public bool HasStandingSquare { get; }
        public int StandAlong { get; }
        public int StandSide { get; }
        /// <summary>Layers in a crate, or trays in a tote.</summary>
        public int Holds { get; }
        /// <summary>How long a full wind drives the belts.</summary>
        public int RunMs { get; }
        /// <summary>The squares it fills and the squares people need round it.</summary>
        public PlaceShape Shape { get; }
        /// <summary>It stops after this many trays until somebody has cleared and greased it; 0 never does.</summary>
        public int CareAfter { get; }
        /// <summary>How long that takes.</summary>
        public int MendMs { get; }

        public FactoryPieceSpec(string id, FactoryPieceKind kind, int length, int depth, bool fixedInPlace,
            int workMs, MouthSides mouth, bool hasChute, bool hasStandingSquare, int standAlong, int standSide,
            int holds, int runMs, PlaceNeeds needs = null, int careAfter = 0, int mendMs = 0)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A piece needs an id.", nameof(id));
            if (length < 1 || depth < 1) throw new ArgumentOutOfRangeException(nameof(length), id + " has no size.");
            bool works = kind != FactoryPieceKind.CrateStand && kind != FactoryPieceKind.Tote && kind != FactoryPieceKind.Fixture;
            if (works && workMs <= 0) throw new ArgumentOutOfRangeException(nameof(workMs), id + " takes no time.");
            if ((kind == FactoryPieceKind.CrateStand || kind == FactoryPieceKind.Tote) && holds < 1)
                throw new ArgumentOutOfRangeException(nameof(holds), id + " holds nothing.");
            if (kind == FactoryPieceKind.Crank && runMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(runMs), id + " drives nothing.");
            bool worked = kind == FactoryPieceKind.WashTrough || kind == FactoryPieceKind.PackingTable ||
                          kind == FactoryPieceKind.Crank;
            if (worked && !hasStandingSquare) throw new ArgumentException(id + " has nowhere to stand.");
            if (hasStandingSquare && standAlong >= 0 && standAlong < length && standSide >= 0 && standSide < depth)
                throw new ArgumentException(id + " has its standing square inside itself.");
            if (careAfter < 0 || mendMs < 0 || (careAfter > 0 && mendMs == 0))
                throw new ArgumentOutOfRangeException(nameof(careAfter), id + " needs care that takes no time.");
            CareAfter = careAfter; MendMs = mendMs;
            if (needs != null && (needs.Free.Count > 0 || needs.Pass != PassRule.Blocks))
            {
                Shape = needs.Build(id, length, depth);
                int work = Shape.FirstFree(FreeUse.Work);
                if (hasStandingSquare && (work < 0 || Shape.Free(work).Along != standAlong || Shape.Free(work).Side != standSide))
                    throw new ArgumentException(id + " names two different standing squares.");
            }
            else Shape = new PlaceShape(id, length, depth, free: hasStandingSquare
                ? new[] { new FreeSquare(FreeUse.Work, standAlong, standSide, 0, LooksAt(length, depth, standAlong, standSide)) } : null);
            Id = id; Kind = kind; Length = length; Depth = depth; Fixed = fixedInPlace; WorkMs = workMs;
            Mouth = mouth; HasChute = hasChute; HasStandingSquare = hasStandingSquare;
            StandAlong = standAlong; StandSide = standSide; Holds = holds; RunMs = runMs;
        }

        private static Facing LooksAt(int length, int depth, int along, int side)
            => side >= depth ? Facing.Up : side < 0 ? Facing.Down : along < 0 ? Facing.Right : Facing.Left;
    }

    /// <summary>The floor itself: its size, its clock and the few rules shared by every piece.</summary>
    public sealed class FactoryFloorSpec
    {
        public string Id { get; }
        public int Cols { get; }
        public int Rows { get; }
        /// <summary>The floor moves in steps of this length, however often it is asked.</summary>
        public int StepMs { get; }
        /// <summary>How many squares away a person can still reach a piece.</summary>
        public int ReachSquares { get; }
        /// <summary>How long a worker takes to walk to another job.</summary>
        public int ChangeJobMs { get; }
        /// <summary>Finished crates the shipping corner has room for.</summary>
        public int ShippingRoom { get; }
        public FactoryPieceSpec Tote { get; }
        /// <summary>How long a worker walks over one square; 0 leaves every way at the time for changing jobs.</summary>
        public int WalkMsASquare { get; }
        /// <summary>How long somebody stands before a thing they cannot get to.</summary>
        public int ShakeMs { get; }
        /// <summary>Do things need care on this floor?</summary>
        public bool Wears { get; }

        public FactoryFloorSpec(string id, int cols, int rows, int stepMs, int reachSquares, int changeJobMs,
            int shippingRoom, FactoryPieceSpec tote, int walkMsASquare = 0, int shakeMs = 0, bool wears = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A floor needs an id.", nameof(id));
            if (cols < 1 || rows < 1) throw new ArgumentOutOfRangeException(nameof(cols), "The floor has no squares.");
            if (stepMs < 1) throw new ArgumentOutOfRangeException(nameof(stepMs), "The floor's clock stands still.");
            if (reachSquares < 1 || changeJobMs < 0 || shippingRoom < 0)
                throw new ArgumentOutOfRangeException(nameof(reachSquares), "Reach, walking and room cannot be negative.");
            if (tote == null || tote.Kind != FactoryPieceKind.Tote || tote.Length != 1 || tote.Depth != 1)
                throw new ArgumentException("The floor needs a tote of one square.", nameof(tote));
            if (walkMsASquare < 0 || shakeMs < 0) throw new ArgumentOutOfRangeException(nameof(walkMsASquare));
            WalkMsASquare = walkMsASquare; ShakeMs = shakeMs; Wears = wears;
            Id = id; Cols = cols; Rows = rows; StepMs = stepMs; ReachSquares = reachSquares;
            ChangeJobMs = changeJobMs; ShippingRoom = shippingRoom; Tote = tote;
        }

        /// <summary>Times must be whole steps, or the promised rate and the shown trays would drift apart.</summary>
        public bool KeepsTime(FactoryPieceSpec piece) => piece.WorkMs % StepMs == 0 && piece.RunMs % StepMs == 0 && piece.MendMs % StepMs == 0;
    }
}
