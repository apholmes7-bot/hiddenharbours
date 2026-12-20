using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>One region's fixed shore lines. The height texture identifies the region without scene edits.
    /// Tide marks are elevations above datum; the strength dial selects the kit's three authored steps.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Terrain Shore Lines")]
    public sealed class TerrainShoreLinesDef : ScriptableObject
    {
        public enum Step { Off = -1, Low, Normal, High }

        public string Id;
        public Texture2D HeightTexture;
        public float SpringHigh = 2.2f;
        public float MeanHigh = 1.595f;
        public float MeanLow = -1.595f;
        public Step Turf = Step.Normal;
        public Step Scarp = Step.Normal;
        public Step Wrack = Step.Normal;
        public Step Weedline = Step.Normal;
        public Step Reefedge = Step.Normal;

        [Min(.125f)] public float AddressTexelMetres = 1f;
        [Min(.01f)] public float BlendMetres = .25f;
        [Min(.01f)] public float UnderlyingBlendMetres = 1f;
        [Header("Brow trace, inland from spring high, through the painted height field")]
        [Min(.125f)] public float BrowStepMetres = .5f;
        [Min(1f)] public float BrowSearchMetres = 40f;
        [Min(0f)] public float BrowRiseMetres = .25f;
        [Range(.01f, .99f)] public float BrowSlopeFallFraction = .35f;
        [Min(.001f)] public float ScarpMinimumSlope = .12f;
        [Min(.001f)] public float TurfMinimumSlope = 1f;
        [Tooltip("A connected brow run shorter than this is dropped: a strip on a scrap of brow draws a cut-off half disc of bank face on the grass.")]
        [Min(0f)] public float BrowMinimumRunMetres = 4f;
        [Tooltip("The bank face's own floor on that: a connected run of the scarp strip shorter than this is dropped as well (the larger of the two counts). A strip about four metres wide on a run under about twice that draws a brown half disc of bank face on the open grass. 0 = the brow minimum alone.")]
        [Min(0f)] public float ScarpMinimumRunMetres = 0f;
        /// <summary>The shortest connected run kept for the turf strip (kind 0) or the bank face (kind 1).</summary>
        public float MinimumRunMetres(bool turf) => turf ? BrowMinimumRunMetres : Mathf.Max(BrowMinimumRunMetres, ScarpMinimumRunMetres);
        [Tooltip("Off where the region's cliff walls draw their own turf lip: the strip's dark underside lies landward of the brow, and on open meadow above a wall it reads as a smudge.")]
        public bool TurfOnWallBrows = true;
        [Header("Seeded strip variation, in world metres")]
        public int PatternSeed = 17041;
        public Vector2 WrackLengthMetres = new Vector2(1, 3);
        public Vector2 WrackGapMetres = new Vector2(2, 6);
        [Range(.1f, 4f)] public float WrackAcrossMetres = 2.5f;
        [Tooltip("Fraction of art pixels kept inside each high-water wrack patch.")]
        [Range(0, 1)] public float WrackCoverage = 1f;
        public Vector2 LipDepthMetres = new Vector2(.5f, 1f);
        public Vector2 LipBreakMetres = new Vector2(1, 2);
        [Min(.1f)] public float LipPitchMetres = .6f;
        public Color LipShadow = new Color(.025f, .020f, .016f, 1);

        public Step Strength(int kind) => kind switch
        {
            0 => Turf, 1 => Scarp, 2 => Wrack, 3 => Weedline, 4 => Reefedge, _ => Step.Off,
        };

        internal static TerrainShoreLinesDef Find(Texture2D height)
        {
            if (height == null) return null;
            foreach (var def in Resources.LoadAll<TerrainShoreLinesDef>("TerrainShoreLines"))
                if (def.HeightTexture == height) return def;
            return null;
        }
    }
}
