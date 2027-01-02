using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>One placed piece. Anyone may read it; only its floor changes it.</summary>
    public sealed class FactoryPiece
    {
        private const int MostFeeders = 4;

        public int Id { get; }
        public FactoryPieceSpec Spec { get; }
        public FactoryPieceKind Kind => Spec.Kind;
        public FloorCell At { get; internal set; }
        public Facing Facing { get; internal set; }

        /// <summary>The tray on the belt, in the water or under the packer's hands.</summary>
        public FactoryGoods Goods { get; internal set; }
        /// <summary>How far that tray has come, in milliseconds of <see cref="FactoryPieceSpec.WorkMs"/>.</summary>
        public int ProgressMs { get; internal set; }
        /// <summary>A finished tray or layer that has not left the chute yet.</summary>
        public FactoryGoods Finished { get; internal set; }
        /// <summary>The way a belt's tray was travelling when it came on. For the picture only.</summary>
        public Facing EnteredWay { get; internal set; }

        /// <summary>Trays of each sort in a tote; layers in a crate use the packed count.</summary>
        public int MuddyHeld { get; internal set; }
        public int RinsedHeld { get; internal set; }
        public int LayersHeld { get; internal set; }

        /// <summary>The worker or player at the standing square, or null.</summary>
        public string Post { get; internal set; }
        /// <summary>The person pushing it now, or null. Never more than one.</summary>
        public string Pusher { get; internal set; }

        /// <summary>Feet may cross it where it lies: something loose on the ground, a gate that stands open.</summary>
        public bool WalkedOver { get; internal set; }
        /// <summary>Its leaf swings over the squares behind it; walked over means it stands open.</summary>
        public bool IsGate => Spec.Shape.Pass == PassRule.Gate;

        /// <summary>The piece its chute feeds, when the two meet correctly.</summary>
        public FactoryPiece Next { get; internal set; }

        /// <summary>For a packing table: trays per thousand million milliseconds with its present crew; 0 if not fully crewed.</summary>
        public long CrewedRate { get; internal set; }

        /// <summary>Trays since it was last mended, and whether it has stopped for want of care.</summary>
        public int Uses { get; internal set; }
        public bool Worn { get; internal set; }
        /// <summary>The floor as it was when somebody last found no way here; no use coming back before it changes.</summary>
        internal int SeenAt = -1;
        internal long WornSinceMs;

        internal readonly FactoryPiece[] Feeders = new FactoryPiece[MostFeeders];
        internal int FeederCount;
        internal long ReadySinceMs;
        internal bool Marked;
        /// <summary>Kept from the last change of place or people, so a running floor need not look around.</summary>
        internal bool StandClear;
        internal FactoryFloor.Person AtPost;

        internal FactoryPiece(int id, FactoryPieceSpec spec, FloorCell at, Facing facing)
        {
            Id = id; Spec = spec; At = at; Facing = facing; EnteredWay = facing;
        }

        /// <summary>How many trays' worth stand on or in this piece.</summary>
        public int TraysHere => (Goods == FactoryGoods.None ? 0 : 1) + (Finished == FactoryGoods.None ? 0 : 1) +
                                MuddyHeld + RinsedHeld + LayersHeld;

        public FloorCell Square(int along, int side) => SquareFrom(At, Facing, along, side);

        internal static FloorCell SquareFrom(FloorCell at, Facing facing, int along, int side)
            => at.Step(facing, along).Step(facing.Clockwise(), side);

        public FloorCell StandingSquare => Square(Spec.StandAlong, Spec.StandSide);

        /// <summary>The square the chute drops onto.</summary>
        public FloorCell ChuteTarget => Square(Spec.Length, 0);

        public bool Covers(FloorCell cell) => CoversFrom(At, Facing, cell);

        internal bool CoversFrom(FloorCell at, Facing facing, FloorCell cell)
        {
            for (int along = 0; along < Spec.Length; along++)
                for (int side = 0; side < Spec.Depth; side++)
                    if (SquareFrom(at, facing, along, side).Equals(cell)) return true;
            return false;
        }

        /// <summary>Would goods travelling this way onto this square find an open mouth?</summary>
        public bool MouthMeets(FloorCell cell, Facing travelling)
        {
            if (Spec.Mouth == MouthSides.None || !cell.Equals(At)) return false;
            int turned = ((int)travelling - (int)Facing) & 3;
            return (Spec.Mouth & (MouthSides)(1 << turned)) != 0;
        }

        internal void ClearGoods()
        {
            Goods = FactoryGoods.None; Finished = FactoryGoods.None; ProgressMs = 0;
            MuddyHeld = 0; RinsedHeld = 0; LayersHeld = 0;
        }

        internal void AddHeld(FactoryGoods goods, int count)
        {
            if (goods == FactoryGoods.MuddyTray) MuddyHeld += count;
            else if (goods == FactoryGoods.RinsedTray) RinsedHeld += count;
            else if (goods == FactoryGoods.PackedLayer) LayersHeld += count;
        }

        internal int CountOf(FactoryGoods goods)
        {
            int slots = (Goods == goods ? 1 : 0) + (Finished == goods ? 1 : 0);
            if (goods == FactoryGoods.MuddyTray) return slots + MuddyHeld;
            if (goods == FactoryGoods.RinsedTray) return slots + RinsedHeld;
            return slots + LayersHeld;
        }
    }
}
