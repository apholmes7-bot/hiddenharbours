using System;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>The way a thing points, seen from above. Each value is one clockwise quarter after the last.</summary>
    public enum Facing { Right = 0, Down = 1, Left = 2, Up = 3 }

    public static class FacingMath
    {
        public static Facing Clockwise(this Facing way) => (Facing)(((int)way + 1) & 3);
        public static Facing Opposite(this Facing way) => (Facing)(((int)way + 2) & 3);
        /// <summary>A way named on a thing that points right, once that thing points <paramref name="facing"/>.</summary>
        public static Facing Turned(this Facing way, Facing facing) => (Facing)(((int)way + (int)facing) & 3);
    }

    /// <summary>
    /// One 1 m square of a floor, in the floor's own directions whichever way the building stands. Columns run
    /// right; rows run from the back wall towards the front.
    /// </summary>
    public readonly struct FloorCell : IEquatable<FloorCell>
    {
        public readonly int Col, Row;

        public FloorCell(int col, int row) { Col = col; Row = row; }

        public FloorCell Step(Facing way, int squares = 1)
        {
            switch (way)
            {
                case Facing.Right: return new FloorCell(Col + squares, Row);
                case Facing.Down: return new FloorCell(Col, Row + squares);
                case Facing.Left: return new FloorCell(Col - squares, Row);
                default: return new FloorCell(Col, Row - squares);
            }
        }

        public bool Equals(FloorCell other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object other) => other is FloorCell cell && Equals(cell);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public override string ToString() => "(" + Col + "," + Row + ")";
    }
}
