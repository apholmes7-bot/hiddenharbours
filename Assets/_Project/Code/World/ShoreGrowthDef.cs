using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>ONE PIECE OF CLIFF-FOOT SHORE GROWTH</b>: rockweed, moss and green weed, mussels or barnacles lying flat on the
    /// rock at the foot of a cliff. One asset per picture (<c>decor.cliff_foot_&lt;kind&gt;_&lt;piece&gt;</c>, ADR 0003),
    /// every field read off the kit's contract (<c>Art/Sprites/Shore/CliffFootGrowth/CliffFootGrowth.json</c>) by the
    /// Def builder, so nothing here is tuned here. Where the pieces grow and how often is the scatter's
    /// (<see cref="ShoreGrowthScatterDef"/>), not the piece's.
    ///
    /// <para><b>Two roles.</b> A <i>tile</i> is one of thirteen 2 m marching-squares pieces per kind that lay a patch
    /// on a grid (its <see cref="Corners"/> say which of NW, NE, SE, SW lie inside the patch). A <i>decal</i> is a loose
    /// piece scattered past a patch's edge or over bare rock. Only decals are scattered: a 2 m tile repeats visibly
    /// along a run, so a run of tiles would be the regular row the shore must never show.</para>
    ///
    /// <para><b>It lies on the ground.</b> No keyline, no cast shadow; it draws under every hull and under the sea
    /// plane (<c>SortingBands.UnderHulls</c>), so the tide covers it where the water stands and the ebb shows it.
    /// Decor only: nothing about it is saved.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Shore Growth", fileName = "ShoreGrowth")]
    public class ShoreGrowthDef : ScriptableObject
    {
        public const string RoleTile = "tile";
        public const string RoleDecal = "decal";

        [Header("Identity")]
        [Tooltip("Stable id, append-only (decor.cliff_foot_<kind>_<piece>), the contract's own.")]
        public string Id = "decor.cliff_foot_example";

        [Tooltip("rockweed, moss, mussel or barnacle: the kind decides where on the shore it grows.")]
        public string Kind = "";

        [Tooltip("The contract's piece name: fill, edge_n, outer_ne, inner_sw … for a tile; drape, clump, tuft … for a decal.")]
        public string Piece = "";

        [Tooltip("tile (laid on a 2 m grid by its corners) or decal (scattered).")]
        public string Role = RoleDecal;

        [Header("The picture")]
        public Sprite Sprite;

        [Tooltip("The picture's size in pixels (32 px a metre).")]
        public Vector2Int SizePx;

        [Tooltip("For a tile, which corners lie inside the patch, [NW, NE, SE, SW], 1 inside. Empty for a decal.")]
        public int[] Corners = new int[0];

        [Tooltip("Share of the picture's texels that are growth rather than clear.")]
        public float Coverage;

        /// <summary>The project's scale (canon): 32 picture pixels a metre.</summary>
        public const float PixelsPerMetre = 32f;

        /// <summary>The picture's size in world metres.</summary>
        public Vector2 SizeMetres => new Vector2(SizePx.x / PixelsPerMetre, SizePx.y / PixelsPerMetre);

        public bool IsDecal => Role == RoleDecal;
        public bool IsTile => Role == RoleTile;
    }
}
