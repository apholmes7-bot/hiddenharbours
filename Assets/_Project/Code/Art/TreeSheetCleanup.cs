using System;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The pass-6 bake's clean-up, after the rig and before the sheets are written</b> (TreePass6Baker). The rig's
    /// output is kept as drawn except where a single pixel reads as a fault at game zoom (the grove plates counted
    /// them), and the snow sheet gains caps on the upper edge of limbs so a bare tree in deep snow reads as snowed.
    /// Pure and deterministic: the same rig output gives the same bytes. Rows are top first, four bytes a texel, as
    /// the rig hands them.
    ///
    /// <list type="number">
    /// <item><b>Lone pixels</b>: an opaque texel with no opaque 4-neighbour is cleared in every channel.</item>
    /// <item><b>Isolated normals and steps</b>: a texel whose four neighbours agree with each other (same material,
    /// same normal, or same tone step or self-shadow) and not with it takes theirs: a one-pixel band error.</item>
    /// <item><b>Snow caps</b>: a bark or twig texel with nothing above it turns to snow at
    /// <see cref="BarkCapCover"/> / <see cref="TwigCapCover"/> of full cover (if the rig gave it no earlier cover).</item>
    /// <item><b>The shadow caster</b>: <see cref="ShadowCaster"/> is the coverage made coarser, in whole blocks of
    /// <see cref="ShadowBlockPx"/> laid from each cell's corner, so a twig's shadow is not a one-pixel sliver.</item>
    /// <item><b>Snow in the normal's alpha</b>: <see cref="PackSnowIntoNormal"/> moves each texel's snow byte into the
    /// normal sheet's alpha (which the shader only ever read as coverage), so the game imports no snow sheet.</item>
    /// </list>
    /// </summary>
    public static class TreeSheetCleanup
    {
        /// <summary>Bumped whenever the clean-up changes what it writes.</summary>
        public const int Version = 2;

        /// <summary>Snow-sheet thresholds (cover x 254) for a limb's upper edge: bark caps from heavy snow, twigs only
        /// near full cover, so 50 % snow is still the rig's own and 100 % caps every limb.</summary>
        public const int BarkCapCover = 160, TwigCapCover = 230;

        /// <summary>The shadow caster's block side, in art pixels.</summary>
        public const int ShadowBlockPx = 2;

        public const int MatNone = 0, MatFolA = 1, MatFolB = 2, MatBark = 3, MatTwig = 4;

        public struct Counts
        {
            public int Lone, Normals, Steps, Caps;
            public override string ToString() => $"{Lone} lone, {Normals} normals, {Steps} steps, {Caps} snow caps";
        }

        static int Mat(byte[] form, int i) => form[i + 2] >> 4;

        /// <summary>Clean one shape's five sheets in place (any of colour and mask may be null).</summary>
        public static Counts Apply(byte[] colour, byte[] mask, byte[] normal, byte[] form, byte[] snow, int w, int h)
        {
            if (form == null || normal == null || snow == null) throw new ArgumentNullException(nameof(form));
            int n = w * h * 4;
            if (form.Length != n || normal.Length != n || snow.Length != n) throw new ArgumentException("sheet sizes differ");
            var c = new Counts();
            // what an empty texel holds in each sheet: the top-left corner, which the rig always leaves empty
            byte[][] sheets = { colour, mask, normal, form, snow };

            bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && Mat(form, (y * w + x) * 4) != MatNone;

            // 1. lone pixels (decided on the rig's coverage, then cleared, so clearing one never makes another)
            var lone = new System.Collections.Generic.List<int>();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (On(x, y) && !On(x - 1, y) && !On(x + 1, y) && !On(x, y - 1) && !On(x, y + 1)) lone.Add(y * w + x);
            foreach (int p in lone)
            {
                foreach (byte[] s in sheets)
                    if (s != null) for (int k = 0; k < 4; k++) s[p * 4 + k] = s[k];
                c.Lone++;
            }

            // 2. isolated normals and steps, read from a copy so the result does not depend on scan order
            byte[] f0 = (byte[])form.Clone(), n0 = (byte[])normal.Clone();
            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = (y * w + x) * 4;
                int m = f0[i + 2] >> 4;
                if (m == MatNone) continue;
                int l = i - 4, r = i + 4, u = i - w * 4, d = i + w * 4;
                if ((f0[l + 2] >> 4) != m || (f0[r + 2] >> 4) != m || (f0[u + 2] >> 4) != m || (f0[d + 2] >> 4) != m) continue;
                if (Same3(n0, l, r) && Same3(n0, l, u) && Same3(n0, l, d) && !Same3(n0, l, i))
                {
                    for (int k = 0; k < 3; k++) normal[i + k] = n0[l + k];
                    c.Normals++;
                }
                int tone = (f0[i + 2] >> 2) & 3, self = f0[i + 2] & 3;
                int tl = (f0[l + 2] >> 2) & 3, sl = f0[l + 2] & 3;
                bool toneAgree = tl == ((f0[r + 2] >> 2) & 3) && tl == ((f0[u + 2] >> 2) & 3) && tl == ((f0[d + 2] >> 2) & 3);
                bool selfAgree = sl == (f0[r + 2] & 3) && sl == (f0[u + 2] & 3) && sl == (f0[d + 2] & 3);
                int nt = toneAgree && tl != tone ? tl : tone, ns = selfAgree && sl != self ? sl : self;
                if (nt != tone || ns != self)
                {
                    form[i + 2] = (byte)(m << 4 | nt << 2 | ns);
                    c.Steps++;
                }
            }

            // 3. snow caps on a limb's upper edge (row y - 1 is above: rows are top first)
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                int m = Mat(form, i);
                if (m != MatBark && m != MatTwig) continue;
                if (On(x, y - 1)) continue;
                int cap = m == MatBark ? BarkCapCover : TwigCapCover;
                if (snow[i] <= cap) continue;
                snow[i] = snow[i + 1] = snow[i + 2] = (byte)cap;
                c.Caps++;
            }
            return c;
        }

        /// <summary>The snow byte of every leaf and wood texel into the normal sheet's alpha, 0 elsewhere. The
        /// alpha stays a coverage gate (a covered texel is never 0: a snow byte of 0 is written 1, which
        /// <see cref="TreeSteppedLightMath.Snowed"/> treats the same, snowed at any cover). Returns how many were
        /// raised from 0.</summary>
        public static int PackSnowIntoNormal(byte[] form, byte[] normal, byte[] snow, int w, int h)
        {
            int raised = 0;
            for (int p = 0; p < w * h; p++)
            {
                int i = p * 4;
                if (Mat(form, i) == MatNone) { normal[i + 3] = 0; continue; }
                byte s = snow[i];
                if (s == 0) { s = 1; raised++; }
                normal[i + 3] = s;
            }
            return raised;
        }

        static bool Same3(byte[] a, int i, int j) => a[i] == a[j] && a[i + 1] == a[j + 1] && a[i + 2] == a[j + 2];

        /// <summary>The shadow caster for a sheet of <paramref name="cellW"/>-wide cells: white, alpha 255 over every
        /// block of <see cref="ShadowBlockPx"/> that holds any opaque texel, laid from each cell's top-left corner and
        /// the sheet's bottom row (the pivot row's side), 0 elsewhere.</summary>
        public static byte[] ShadowCaster(byte[] form, int w, int h, int cellW)
        {
            int b = ShadowBlockPx;
            var o = new byte[w * h * 4];
            for (int cx = 0; cx < w; cx += cellW)
            {
                int cw = Math.Min(cellW, w - cx);
                for (int by = h; by > 0; by -= b)            // blocks counted up from the bottom row
                for (int bx = 0; bx < cw; bx += b)
                {
                    int y0 = Math.Max(0, by - b), x0 = cx + bx, x1 = Math.Min(cx + cw, x0 + b);
                    bool any = false;
                    for (int y = y0; y < by && !any; y++)
                    for (int x = x0; x < x1 && !any; x++)
                        any = Mat(form, (y * w + x) * 4) != MatNone;
                    if (!any) continue;
                    for (int y = y0; y < by; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int i = (y * w + x) * 4;
                        o[i] = o[i + 1] = o[i + 2] = o[i + 3] = 255;
                    }
                }
            }
            return o;
        }
    }
}
