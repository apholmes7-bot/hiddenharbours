using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>THE CLIFF-FOOT GROWTH SCATTER'S TUNABLES</b> (<c>scatter.snake_case</c>, rule 6). One asset says how the loose
    /// shore-growth decals (<see cref="ShoreGrowthDef"/>) are strewn along the toes of a region's cliff walls: how far
    /// apart, how far seaward of the toe, how patchy, and which kind grows in which height band of the tide.
    ///
    /// <para><b>Where each kind grows is a height band</b>, read against the region's one painted height map, the same
    /// ground the sea, the walkability gate and the shore plants read. Barnacles highest, rockweed below them, mussels
    /// lowest; green weed and moss at the top of the tide where the cliff seeps. A site whose ground falls in no band
    /// stays bare. The bands are what make the tide cover the growth where it would be wet and leave it dry where it
    /// would not.</para>
    ///
    /// <para><b>Never a row.</b> Candidate sites are one per jittered cell of a world grid laid over the toe, cells are
    /// grouped into patches of which a share is left bare, and each piece is drawn by weight and mirrored by a hash.
    /// Every roll is a hash of the cell and <see cref="Seed"/>: the same data always plans the same patch.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Shore Growth Scatter", fileName = "ShoreGrowthScatter")]
    public class ShoreGrowthScatterDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (scatter.snake_case).")]
        public string Id = "scatter.example_growth";

        [Tooltip("The region this scatter dresses (RegionDef id).")]
        public string RegionId = "";

        [Tooltip("Fixed seed every roll is hashed with. Changing it re-deals the whole scatter.")]
        public int Seed = 1;

        [Header("Along the toe")]
        [Tooltip("Side of a grid cell (m): at most SitesPerCell sites per cell, so this is the spacing along the toe.")]
        [Min(0.25f)] public float CellMetres = 1.4f;

        [Tooltip("How far a cell's target may move inside its cell, as a share of the cell (0 none, 0.5 anywhere).")]
        [Range(0f, 0.5f)] public float CellJitter = 0.45f;

        [Tooltip("A cell plants only where the toe passes within this share of a cell of its target.")]
        [Range(0.1f, 1.5f)] public float ToeReach = 0.75f;

        [Tooltip("Spacing (m) the toe is sampled at when looking for each cell's nearest toe point.")]
        [Min(0.05f)] public float ToeSampleMetres = 0.25f;

        [Tooltip("A toe whose seaward direction points further up-screen than this (its y, -1 straight down-screen, " +
                 "1 straight up) is the foot of a face turned away from the camera: in three-quarter view the face's " +
                 "own picture stands over that ground, so it is not dressed. 1 dresses every toe.")]
        [Range(-1f, 1f)] public float MaxSeawardUpScreen = 0.35f;

        [Header("Off the toe")]
        [Tooltip("How far seaward of the toe a site stands (m), from x to y.")]
        public Vector2 SeawardMetres = new Vector2(0.15f, 2.4f);

        [Tooltip("How far along the toe a site may slide from its toe point (m), either way.")]
        [Min(0f)] public float AlongJitterMetres = 0.5f;

        [Header("Patchiness")]
        [Tooltip("Side of a patch (m): cells group into patches, and a whole patch is either growing or bare.")]
        [Min(0.5f)] public float PatchMetres = 6f;

        [Tooltip("Share of patches left bare rock.")]
        [Range(0f, 1f)] public float BareShare = 0.35f;

        [Tooltip("Chance a growing cell takes a second, satellite piece beside its first.")]
        [Range(0f, 1f)] public float SatelliteChance = 0.35f;

        [Tooltip("How far (m) a satellite stands from its cell's first piece, from x to y.")]
        public Vector2 SatelliteMetres = new Vector2(0.45f, 0.95f);

        [Tooltip("No two sites closer than this (m), centre to centre.")]
        [Min(0f)] public float MinSpacingMetres = 0.55f;

        [Header("Who grows where")]
        [Tooltip("Each kind's height band (m above datum) and its weight where bands overlap.")]
        public ShoreGrowthBand[] Bands = new ShoreGrowthBand[0];

        [Tooltip("How far in from the picture's edge (share of its half-size, 0 the very edge, 1 the centre only) the " +
                 "ground is checked at its four corners, besides its centre. Every point checked must be ground its " +
                 "band allows.")]
        [Range(0f, 1f)] public float GroundCheckInset = 0.25f;

        [Tooltip("No piece stands within this distance (m, centre to centre) of one of the region's own shore plants " +
                 "(kelp, wrack, sea lettuce): the growth lies on bare rock beside them and is never pasted over them. " +
                 "0 ignores the plants.")]
        [Min(0f)] public float ShorePlantClearanceMetres = 0f;

        [Tooltip("Each decal's weight within its kind (by ShoreGrowthDef id). A decal with no row is not scattered.")]
        public ShoreGrowthWeight[] Weights = new ShoreGrowthWeight[0];

        [Tooltip("Chance a site is mirrored left to right.")]
        [Range(0f, 1f)] public float MirrorChance = 0.5f;

        [TextArea] public string Why = "";

        /// <summary>The weight of a decal, or 0 when it has no row.</summary>
        public int WeightOf(string pieceId)
        {
            if (Weights == null) return 0;
            foreach (var w in Weights)
                if (string.Equals(w.PieceId, pieceId, StringComparison.Ordinal)) return Mathf.Max(0, w.Weight);
            return 0;
        }
    }

    /// <summary>The height band a kind of growth stands in, and its weight where bands overlap.</summary>
    [Serializable]
    public struct ShoreGrowthBand
    {
        public string Kind;
        [Tooltip("Lowest ground (m above datum) it grows on.")]
        public float MinElevation;
        [Tooltip("Highest ground (m above datum) it grows on.")]
        public float MaxElevation;
        public int Weight;

        [Tooltip("The painted ground it may lie on, by the terrain's material names (Shelf, Shingle, Talus, Ledge, " +
                 "Rockweed, Irishmoss, Sand, ...). The whole picture must lie on one of them, so a kind that needs rock " +
                 "never lands on sand, and a kind is kept off a ground painted in its own colour, where it would not " +
                 "read. Empty: any ground.")]
        public string[] Grounds;

        public bool Holds(float elevation) => elevation >= MinElevation && elevation < MaxElevation;

        /// <summary>Whether the band lets this kind lie on <paramref name="ground"/> (any ground when the band names none).</summary>
        public bool AllowsGround(string ground)
        {
            if (Grounds == null || Grounds.Length == 0) return true;
            if (string.IsNullOrEmpty(ground)) return false;
            foreach (string g in Grounds)
                if (string.Equals(g, ground, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }

    /// <summary>One decal's weight within its kind.</summary>
    [Serializable]
    public struct ShoreGrowthWeight
    {
        public string PieceId;
        public int Weight;
    }
}
