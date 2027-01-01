using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>The pure half of <see cref="ShoreBanksSurface"/>: where a piece's quad and a lip's columns lie, on the
    /// ground's own 1/32 m grid. No scene, no textures.</summary>
    public static class ShoreBanksMath
    {
        public const float TexelsPerMetre = 32f;
        /// <summary>Screen texels one metre of drop is drawn at (the pieces' own scale).</summary>
        public const float FaceTexelsPerMetre = 24.5f;
        /// <summary>Rows past the line that never thin away: the fringe itself.</summary>
        public const int FringeRows = 5;

        /// <summary>A piece's box in the world, metres. The foot point's texel corner lies on the grid.</summary>
        public static Rect PieceRect(ShoreBanksDef.PieceRow p)
        {
            float left = Mathf.Round(p.x * TexelsPerMetre) - p.foot[0];
            float top = Mathf.Round(p.y * TexelsPerMetre) + p.foot[1];
            return new Rect(left / TexelsPerMetre, (top - p.box[3]) / TexelsPerMetre,
                            p.box[2] / TexelsPerMetre, p.box[3] / TexelsPerMetre);
        }

        /// <summary>The ground height a row of the piece stands for: the foot's, then up the face at its own scale. Rows
        /// above the brow are grass that stands on it and count on upwards.</summary>
        public static float ElevationAt(ShoreBanksDef.PieceRow p, float rowFromTop) =>
            p.footElevation + (p.foot[1] - rowFromTop) / FaceTexelsPerMetre;

        /// <summary>A piece's runs of columns that stand at one height: from column, to column, rows up.</summary>
        public static List<Vector3Int> Strips(ShoreBanksDef.PieceRow p)
        {
            var strips = new List<Vector3Int>();
            int wide = p.box[2];
            if (p.steps != null)
                for (int i = 0; i + 1 < p.steps.Length; i += 2)
                {
                    int to = i + 2 < p.steps.Length ? p.steps[i + 2] : wide;
                    if (to > p.steps[i]) strips.Add(new Vector3Int(p.steps[i], to, p.steps[i + 1]));
                }
            if (strips.Count == 0) strips.Add(new Vector3Int(0, wide, 0));
            return strips;
        }

        /// <summary>The strips' corners on their page, for a picture whose top left texel is (x, y): foot left, foot right, top left, top right.</summary>
        public static List<Vector2> PageCorners(ShoreBanksDef.PieceRow p, List<Vector3Int> strips, int x, int y, float pageWidth, float pageHeight)
        {
            var uv = new List<Vector2>(strips.Count * 4);
            float top = 1f - y / pageHeight, low = 1f - (y + p.box[3]) / pageHeight;
            foreach (Vector3Int s in strips)
            {
                float a = (x + s.x) / pageWidth, b = (x + s.y) / pageWidth;
                uv.Add(new Vector2(a, low)); uv.Add(new Vector2(b, low)); uv.Add(new Vector2(a, top)); uv.Add(new Vector2(b, top));
            }
            return uv;
        }

        /// <summary>One rectangle of a lip: strip texels [U0, U1) along the shore and [V0, V1) down the strip, laid from
        /// <see cref="At"/> + <see cref="Out0"/> texels outward from the line.</summary>
        public struct LipPart
        {
            public int U0, U1, V0, V1, At, Out0;
        }

        /// <summary>How whole a lip is at a texel along it: 0 at a thinned end, 1 once past the thinning.</summary>
        static float Whole(int u, int u0, int u1, float from, float to) => Mathf.Clamp01(Mathf.Min(
            from > 0f ? (u - u0) / TexelsPerMetre / from : 1f, to > 0f ? (u1 - u) / TexelsPerMetre / to : 1f));

        /// <summary>
        /// A lip's rectangles, column by column of the ground's texels, equal neighbours joined. A thin end loses rows
        /// from the MIDDLE of the drop, so its fringe and its foot both stay and it comes down in steps, whole pixels
        /// throughout. No column is left out, whatever the line does. A lip over a corner is turf and fringe without a
        /// drop, and <paramref name="inFront"/> is the part of it that is drawn with the wall.
        /// </summary>
        public static List<LipPart> LipParts(ShoreBanksDef.LipRow lip, int stripRows, int lineRow, bool inFront = false)
        {
            var parts = new List<LipPart>();
            if (lip.line == null || lip.line.Length < 2) return parts;
            bool across = lip.faces == "up";
            float Along(Vector2 p) => across ? p.x : p.y;
            float Out(Vector2 p) => across ? p.y : p.x;
            int first = Mathf.RoundToInt(Along(lip.line[0]) * TexelsPerMetre);
            int last = Mathf.RoundToInt(Along(lip.line[lip.line.Length - 1]) * TexelsPerMetre);
            int seg = 0, start = first;
            (int at, int gone, int inland)? held = null;

            void Close(int end)
            {
                if (held == null || end <= start) return;
                (int at, int gone, int inland) = held.Value;
                if (inFront) inland = Mathf.Min(inland, Mathf.RoundToInt(lip.back * TexelsPerMetre));
                parts.Add(new LipPart { U0 = start, U1 = end, V0 = lineRow - inland, V1 = lineRow + FringeRows, At = at, Out0 = -inland });
                int rest = lineRow + FringeRows + gone;
                if (rest < stripRows && !lip.over)
                    parts.Add(new LipPart { U0 = start, U1 = end, V0 = rest, V1 = stripRows, At = at, Out0 = FringeRows });
            }

            for (int u = first; u < last; u++)
            {
                while (seg + 2 < lip.line.Length && u >= Mathf.RoundToInt(Along(lip.line[seg + 1]) * TexelsPerMetre)) seg++;
                Vector2 a = lip.line[seg], b = lip.line[seg + 1];
                float span = Along(b) - Along(a);
                float f = span > 1e-5f ? Mathf.Clamp01(((u + 0.5f) / TexelsPerMetre - Along(a)) / span) : 0f;
                int at = Mathf.RoundToInt(Mathf.Lerp(Out(a), Out(b), f) * TexelsPerMetre);
                float q = Whole(u, first, last, lip.thinFrom, lip.thinTo);
                if (lip.keep != null && lip.keep.Length == lip.line.Length) q *= Mathf.Clamp01(Mathf.Lerp(lip.keep[seg], lip.keep[seg + 1], f));
                int gone = Mathf.RoundToInt((stripRows - lineRow - FringeRows) * (1f - Mathf.Pow(q, 0.85f)));
                int inland = q >= 1f ? lineRow : Mathf.FloorToInt(lineRow * Mathf.Min(1f, q * 1.6f));
                var now = (at, gone, inland);
                if (held.HasValue && held.Value.Equals(now)) continue;
                Close(u);
                held = now;
                start = u;
            }
            Close(last);
            return parts;
        }

        /// <summary>A lip rectangle's four corners, metres: along-out (0,0), (1,0), (0,1), (1,1).</summary>
        public static void LipCorners(string faces, in LipPart p, Vector2[] into)
        {
            float u0 = p.U0 / TexelsPerMetre, u1 = p.U1 / TexelsPerMetre;
            float o0 = p.Out0 / TexelsPerMetre, o1 = (p.Out0 + p.V1 - p.V0) / TexelsPerMetre, at = p.At / TexelsPerMetre;
            Vector2 Of(float u, float o) => faces == "up" ? new Vector2(u, at + o)
                : faces == "left" ? new Vector2(at - o, u) : new Vector2(at + o, u);
            into[0] = Of(u0, o0);
            into[1] = Of(u1, o0);
            into[2] = Of(u0, o1);
            into[3] = Of(u1, o1);
        }

        /// <summary>The solid pieces of ground between a brow and a foot, one quad a stretch; a stretch of no width or no
        /// depth is none.</summary>
        public static List<Vector2[]> BlockQuads(ShoreBanksDef.BlockRow b)
        {
            var quads = new List<Vector2[]>();
            if (b.brow == null || b.foot == null) return quads;
            for (int i = 0; i + 1 < Mathf.Min(b.brow.Length, b.foot.Length); i++)
            {
                var q = new[] { b.brow[i], b.brow[i + 1], b.foot[i + 1], b.foot[i] };
                float area = 0f;
                for (int k = 0; k < 4; k++) { Vector2 p = q[k], n = q[(k + 1) % 4]; area += p.x * n.y - n.x * p.y; }
                if (Mathf.Abs(area) > 0.01f) quads.Add(q);
            }
            return quads;
        }
    }
}