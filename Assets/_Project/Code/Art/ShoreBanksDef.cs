using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The banks, path steps, brook ledges and turf lips one region's shore wears: pages of drawn pieces, the lip
    /// strips, and the layout that says where each lies (<see cref="Layout"/>, made by
    /// <c>docs/art/rigs/coast-11/game11.js</c>). Held by the region's own <see cref="ShoreBanksSurface"/> and by
    /// nothing else, so a region loads only the pages it uses.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Art/Shore Banks", fileName = "ShoreBanks")]
    public sealed class ShoreBanksDef : ScriptableObject
    {
        /// <summary>One page of pieces in the cliff face shader's own maps.</summary>
        [Serializable]
        public struct Page
        {
            [Tooltip("Palette row and light band of each texel; blue 255 = rock, 128 = the colour page is the colour.")]
            public Texture2D Index;
            public Texture2D Normal;
            [Tooltip("Blue 255 = snow lies here in winter; alpha = the piece's shape.")]
            public Texture2D Mask;
            public Texture2D Colour;

            public bool IsWhole => Index != null && Normal != null && Mask != null && Colour != null;
        }

        /// <summary>One lip strip: a tile along the shore, its line row counted down from the top.</summary>
        [Serializable]
        public struct Strip
        {
            public string Name;
            public Texture2D Art;
            public Vector2Int Texels;
            public int LineRow;
        }

        [Tooltip("Stable id, append only.")]
        public string Id = "shorebanks.unnamed";
        [Tooltip("Where every piece, lip and blocked run lies (json).")]
        public TextAsset Layout;
        public Page[] Pages = Array.Empty<Page>();
        public Strip[] Strips = Array.Empty<Strip>();
        [Tooltip("The red rock's colour table, and the tan rock's.")]
        public Texture2D RedPalette;
        public Texture2D TanPalette;
        [Tooltip("The cliff face material the region's walls use.")]
        public Material FaceMaterial;
        [Tooltip("The material the turf lips are drawn with.")]
        public Material LipMaterial;
        [Tooltip("Pictures a second of a piece that moves: the brook over its ledges.")]
        [Min(0f)] public float FramesPerSecond = 7f;
        [Tooltip("Parts of the layout that are not laid yet.")]
        public string[] LeftOut = Array.Empty<string>();
        [TextArea] public string Why = "";

        [Serializable]
        public sealed class Rows
        {
            public string schema, region;
            public PieceRow[] pieces;
            public LipRow[] lips;
            public BlockRow[] blocks;
            public StopRow[] wallStops;
        }

        [Serializable]
        public sealed class PieceRow
        {
            public string id, group, kind;
            public bool tan, ground;
            public int page, browRow;
            public int[] box, foot;
            public float x, y, footElevation;
            /// <summary>Metres it is sorted nearer than its foot point: a bank's end that covers the upright edge of the wall it runs into.</summary>
            public float ahead;
            public float SortY => y - ahead;
            /// <summary>A stone lying by itself, painted in its own colours and no part of a bank.</summary>
            public bool IsLooseStone => kind == "rock";
            /// <summary>The calm water shows this piece only between these two (world x); equal = not at all, because
            /// it stands on dry ground.</summary>
            public float mirrorFrom, mirrorTo;
            /// <summary>Pairs: from this column of the box on, the drawing stands this many rows higher than drawn.</summary>
            public int[] steps;
            /// <summary>Threes: page, x and y of each further picture of a piece that moves (water over a ledge).</summary>
            public int[] frames;
        }

        [Serializable]
        public sealed class LipRow
        {
            public string id, group, strip, faces;
            public float thinFrom, thinTo;
            public Vector2[] line;
            /// <summary>How whole the lip is at each point of its line, 0 (the bare fringe) to 1; none = whole all along.</summary>
            public float[] keep;
            /// <summary>A lip that hangs over the upright corner of a wall or a bank is drawn with what stands there, by
            /// <see cref="sortY"/>; every other lip lies on the ground.</summary>
            public bool over;
            public float sortY;
            /// <summary>How much turf behind such a lip's line is drawn with the wall, metres. The rest lies on the ground,
            /// so nobody walking there is covered.</summary>
            public float back;
        }

        [Serializable]
        public sealed class BlockRow
        {
            public string group;
            public Vector2[] brow, foot;
        }

        [Serializable]
        public sealed class StopRow
        {
            public string group;
            public float x, y;
        }

        /// <summary>The layout, read afresh. Null when there is none.</summary>
        public Rows Read() => Layout == null ? null : JsonUtility.FromJson<Rows>(Layout.text);

        public bool IsLaid(string group) => Array.IndexOf(LeftOut, group) < 0;

        public bool TryStrip(string name, out Strip strip)
        {
            foreach (Strip s in Strips)
                if (s.Name == name && s.Art != null) { strip = s; return true; }
            strip = default;
            return false;
        }
    }
}