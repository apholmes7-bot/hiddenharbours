using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A sitter is drawn between her seat and her table</b>: over the stool she sits on, under the top of the
    /// table she sits at. Furniture and people share one sorting axis ranked by the world Y of their feet
    /// (<see cref="SortingBands"/>, a rung every 0.25 m), and a sitter's feet, her stool and the table beside her
    /// all stand on one row: facing east or west across a table her feet are level with her stool and the table's
    /// middle, and a player on a stage stool has her feet on the stool's own point. On one rung the tie is broken by
    /// draw depth, and the furniture won it: stools and the tabletop were drawn across the sitters' bodies.
    ///
    /// <para><b>The rule</b> ranks the furniture, never the people, so nothing moves on a frame and nobody walking
    /// past is ranked off her feet. A seat is ranked <see cref="LeadMetres"/> behind whichever is further back of
    /// its own point and the feet of whoever sits on it (her heading and how far her seat is behind her feet are
    /// the sitter's data): one rung and a margin for a clip's seat landing a few centimetres off the point its def
    /// names. So the sitter out-ranks her seat for every facing. A table sitters sit at is ranked at its
    /// footprint's front edge (the room kit's front rank for a solid piece): a sitter at its side, on its row, is
    /// under its top, and anyone standing in front of the table is still in front of it.</para>
    /// </summary>
    public static class SeatSorting
    {
        /// <summary>Rig 12 seated clips place the seat this far behind the feet, in ground metres.</summary>
        public const float SeatBehindFeetMetres = 0.355f;

        /// <summary>How far off the point a def names a sitter's seat may land (the rig 12 clips' seats lie 0.315
        /// to 0.394 m behind the feet against the tavern's 0.355: 0.04 m), with room to spare.</summary>
        public const float SeatToleranceMetres = 0.05f;

        /// <summary>How far behind its sitter a seat is ranked: one rung of the band and the tolerance.</summary>
        public const float LeadMetres = 1f / SortingBands.OrdersPerMetre + SeatToleranceMetres;

        /// <summary>The way a heading faces on the floor (0 north, clockwise), as a unit vector; exact on the
        /// compass points.</summary>
        public static Vector2 Ahead(float headingDegrees)
        {
            switch (Mathf.RoundToInt(Mathf.Repeat(headingDegrees, 360f) * 1000f))
            {
                case 0: case 360000: return Vector2.up;
                case 90000: return Vector2.right;
                case 180000: return Vector2.down;
                case 270000: return Vector2.left;
                default:
                    float r = headingDegrees * Mathf.Deg2Rad;
                    return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            }
        }

        /// <summary>Where a sitter's feet are on the seat at <paramref name="seat"/>: <paramref name="seatBehindFeetMetres"/>
        /// ahead of it, facing <paramref name="headingDegrees"/>.</summary>
        public static Vector2 FeetOn(Vector2 seat, float headingDegrees, float seatBehindFeetMetres) =>
            seat + Ahead(headingDegrees) * seatBehindFeetMetres;

        /// <summary>The world Y a seat is ranked at: <see cref="LeadMetres"/> behind the further back of its own
        /// point and its sitter's feet (see the class remarks).</summary>
        public static float SeatSortY(Vector2 seat, float headingDegrees, float seatBehindFeetMetres) =>
            Mathf.Max(seat.y, FeetOn(seat, headingDegrees, seatBehindFeetMetres).y) + LeadMetres;

        /// <summary>The world Y a seat nobody's routine sits on is ranked at: <see cref="LeadMetres"/> behind its
        /// own point, so anyone standing on its row (at a bar, between its stools) is drawn over it.</summary>
        public static float SeatSortY(Vector2 seat) => seat.y + LeadMetres;

        /// <summary>The world Y a table sitters sit at is ranked at: its footprint's front edge.</summary>
        public static float TableSortY(Vector2 table, float footprintFrontOffsetY) => table.y + footprintFrontOffsetY;
    }
}
