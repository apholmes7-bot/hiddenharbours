using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Twin of the water shader's art grid ON THE SCREEN'S ART CELLS (<c>_ArtCellSnap</c>). The displaced stage
    /// lifts the sea up the screen by the wave, so an art cell of the GROUND landed across the screen's art grid,
    /// a whole cell taller or shorter than its neighbour and stepped where the lift changed, and foam and
    /// highlights drew in part cells. The fragment is snapped where it is SHOWN (ground + lift) and read back at
    /// that cell's ground, so each screen art cell is one colour. Change one, change BOTH in the same PR.
    /// </summary>
    public static class WaterArtCell
    {
        // A colour sample may serve several display pixels only at an integral zoom.
        // At fractional zoom the centres drift through the art grid, so use the native path.
        // The view's middle must also fall between two cells: with an odd number of cells across or down it falls on a
        // cell's middle, the replayed sample lands exactly on a cell edge, and rounding sends rows of it one cell off.
        public static int RenderStride(int width, int height, float orthoSize, float ppu)
        {
            if (ppu <= 0 || orthoSize <= 0 || width <= 0 || height <= 0) return 1;
            float scale = height / (2f * orthoSize * ppu);
            int stride = Mathf.RoundToInt(scale);
            return stride >= 2 && Mathf.Approximately(scale, stride)
                && width % (2 * stride) == 0 && height % (2 * stride) == 0 ? stride : 1;
        }

        /// <summary>
        /// The ground y a fragment at <paramref name="groundY"/>, lifted <paramref name="lift"/> metres, is shaded
        /// at. Off, or with no lift, it is the ground art cell's centre (the older art grid, bit for bit); on, it
        /// is the centre of the screen art cell it is shown in, less the lift there (the lift read at that cell's
        /// centre; here taken as constant across the cell).
        /// </summary>
        public static float ShownCellGroundY(float groundY, float lift, float pixelsPerUnit, bool on)
        {
            float ppu = Mathf.Max(pixelsPerUnit, 1f);
            if (!on) return (Mathf.Floor(groundY * ppu) + 0.5f) / ppu;
            float cellY = (Mathf.Floor((groundY + lift) * ppu) + 0.5f) / ppu;
            return cellY - lift;
        }

        /// <summary>
        /// Twin of WHOLE GROUND CELLS (<c>_ArtCellGround</c>.x): the shown cell's ground y is read back at the
        /// centre of the ground art cell it falls in. Where a shown cell straddled two mesh triangles, its lift was
        /// read on two planes and the cell split into two ground points, a stray pixel or a one-pixel line at
        /// closest zoom; rounded to one ground cell, the whole cell takes one colour. Off returns
        /// <paramref name="y"/> unchanged.
        /// </summary>
        public static float NearestGroundCellY(float y, float pixelsPerUnit, bool on)
        {
            if (!on) return y;
            float ppu = Mathf.Max(pixelsPerUnit, 1f);
            return (Mathf.Floor(y * ppu) + 0.5f) / ppu;
        }
    }
}
