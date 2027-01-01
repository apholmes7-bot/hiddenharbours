using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>What the wind moves in a lived-in place (rule 6): washing and flags already standing in the scenes, known
    /// by the sheet they are drawn from, and the leaves that blow past.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Village Wind", fileName = "VillageWind")]
    public sealed class VillageWindDef : ScriptableObject
    {
        public const string ResourcePath = "Weather/VillageWind";

        [Tooltip("Stable id, append-only (village_wind.snake_case).")]
        public string Id = "village_wind.";

        [Serializable]
        public sealed class Piece
        {
            [Tooltip("The sheet it is drawn from. Every sprite of it in a scene moves.")]
            public Texture2D Sheet;
            [Tooltip("Off = washing on a line. On = a flag on a staff.")]
            public bool Flag;
            [Tooltip("Washing: the line's row. Flag: the staff's column. Pixels up or across inside one frame.")]
            public float Pin;
            [Tooltip("Washing: the first and last column that may move. Flag: x = the lowest row of the flag's band.")]
            public Vector2 Span;
            [Tooltip("A flag drawn in eight headings: the frames in order, so it flies down the wind. Empty = left as placed.")]
            public Sprite[] Headings;
        }

        public Material Cloth;
        public Piece[] Pieces = Array.Empty<Piece>();

        [Header("Leaves and small litter blowing past")]
        [Tooltip("The wind the grass reads (0 to 1, and to 2 in a gale) at which the first is lifted, and at which there are most.")]
        public Vector2 LeafWind = new Vector2(0.45f, 1.5f);
        [Range(0, 64)] public int MostLeaves = 48;
        [Tooltip("Metres a second they go along the ground, for each 1 of that wind.")]
        [Range(0.5f, 10f)] public float LeafSpeed = 4.5f;
        [Tooltip("How far from the tree they came off they are gone again, metres.")]
        [Min(1f)] public float LeafRangeMetres = 13f;
        [Tooltip("Seconds from one gust to the next, about. Between gusts hardly a leaf comes off.")]
        [Min(1f)] public float GustSeconds = 7f;
        [Range(0f, 1f)] public float LeavesBetweenGusts = 0.12f;
        [Tooltip("Metres they are tossed up at the most.")]
        [Min(0f)] public float LeafHopMetres = 0.7f;
        [Tooltip("Only over ground this many metres above the water.")]
        public float LeafAboveWaterMetres = 0.6f;
        public Color[] LeafColours = { new Color(0.44f, 0.36f, 0.2f), new Color(0.55f, 0.42f, 0.2f), new Color(0.36f, 0.42f, 0.2f) };
    }
}
