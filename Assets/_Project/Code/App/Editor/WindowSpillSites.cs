#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Where a lit window throws its light on the ground</b>, worked out from the pictures alone: the lit glass is
    /// found in a mask, binned and joined into windows (<see cref="Clusters"/>), and each window's pool stands at the
    /// foot of the wall below it (<see cref="FootRow"/>, or a wall block's front face, <see cref="WallFootMetres"/>),
    /// with the glass's height over that foot as its rise. Lifted out of Nine Mile Creek's fittings step so every
    /// builder that lights windows (the creek's key scenes, the St Peters tavern) reads them the one way.
    ///
    /// <para>Pure: plain arrays in, plain values out, deterministic in scan order. Reading the pictures stays with
    /// each caller, which knows its own art and its own refusals.</para>
    /// </summary>
    public static class WindowSpillSites
    {
        /// <summary>One window spill: where its pool stands from the picture's pivot (metres) and how high the
        /// glass is over that foot.</summary>
        public struct GlowSite
        {
            public Vector2 Foot;
            public float Rise;
            public int Pixels;
        }

        /// <summary>A lit-glass cluster in picture pixels (x right, y up from the bottom row).</summary>
        public struct GlowCluster
        {
            public float X, Y;
            public int Pixels;
        }

        /// <summary>The cell size, in picture pixels, that joins glass closer than <paramref name="mergeMetres"/>:
        /// half the merge distance, at least one pixel.</summary>
        public static int CellPixels(float mergeMetres, float pixelsPerUnit) =>
            Math.Max(1, Mathf.RoundToInt(mergeMetres * pixelsPerUnit * 0.5f));

        /// <summary>
        /// The clusters of lit pixels in a <paramref name="width"/> x <paramref name="height"/> mask (row 0 at the bottom).
        /// Pixels are binned into cells <paramref name="cellPixels"/> wide; lit cells touching (eight ways) are one cluster;
        /// clusters under <paramref name="minPixels"/> are dropped; then the two nearest are joined, weighted by size,
        /// until at most <paramref name="maxClusters"/> remain. Pure and deterministic (scan order).
        /// </summary>
        public static List<GlowCluster> Clusters(bool[] lit, int width, int height, int cellPixels, int minPixels, int maxClusters)
        {
            int cell = Math.Max(1, cellPixels);
            int cw = (width + cell - 1) / cell, ch = (height + cell - 1) / cell;
            var count = new int[cw * ch];
            var sx = new double[cw * ch];
            var sy = new double[cw * ch];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!lit[y * width + x]) continue;
                    int c = (y / cell) * cw + x / cell;
                    count[c]++; sx[c] += x; sy[c] += y;
                }
            var seen = new bool[cw * ch];
            var clusters = new List<(double x, double y, int n)>();
            var stack = new Stack<int>();
            for (int start = 0; start < count.Length; start++)
            {
                if (count[start] == 0 || seen[start]) continue;
                double tx = 0, ty = 0; int tn = 0;
                seen[start] = true; stack.Push(start);
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    tx += sx[c]; ty += sy[c]; tn += count[c];
                    int cx = c % cw, cy = c / cw;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                            int n = ny * cw + nx;
                            if (count[n] == 0 || seen[n]) continue;
                            seen[n] = true; stack.Push(n);
                        }
                }
                if (tn >= minPixels) clusters.Add((tx / tn, ty / tn, tn));
            }
            while (clusters.Count > Math.Max(1, maxClusters))
            {
                int bi = 0, bj = 1; double best = double.MaxValue;
                for (int i = 0; i < clusters.Count; i++)
                    for (int j = i + 1; j < clusters.Count; j++)
                    {
                        double ddx = clusters[i].x - clusters[j].x, ddy = clusters[i].y - clusters[j].y, d = ddx * ddx + ddy * ddy;
                        if (d < best) { best = d; bi = i; bj = j; }
                    }
                var a = clusters[bi]; var b = clusters[bj]; int m = a.n + b.n;
                clusters[bi] = ((a.x * a.n + b.x * b.n) / m, (a.y * a.n + b.y * b.n) / m, m);
                clusters.RemoveAt(bj);
            }
            return clusters.Select(c => new GlowCluster { X = (float)c.x, Y = (float)c.y, Pixels = c.n }).ToList();
        }

        /// <summary>The lowest drawn pixel of column <paramref name="x"/> at or below row <paramref name="top"/>, or -1.</summary>
        public static int FootRow(bool[] drawn, int width, int x, int top)
        {
            for (int y = 0; y <= top; y++) if (drawn[y * width + x]) return y;
            return -1;
        }

        /// <summary>
        /// The foot of the wall below a window, metres in the piece's shown frame from its ground point: of the wall blocks
        /// whose span holds <paramref name="x"/>, each block's front face there (its lowest edge crossing), and of those at
        /// or below <paramref name="below"/> the one nearest it. Null when no block stands under the window. Pure.
        /// </summary>
        public static float? WallFootMetres(IReadOnlyList<Vector2[]> walls, float x, float below)
        {
            float? best = null;
            if (walls == null) return null;
            foreach (Vector2[] wall in walls)
            {
                if (wall == null || wall.Length < 3) continue;
                float? front = null;
                for (int i = 0; i < wall.Length; i++)
                {
                    Vector2 a = wall[i], b = wall[(i + 1) % wall.Length];
                    if (Mathf.Approximately(a.x, b.x) || x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x)) continue;
                    float y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x));
                    if (front == null || y < front.Value) front = y;
                }
                if (front == null || front.Value > below) continue;
                if (best == null || front.Value > best.Value) best = front;
            }
            return best;
        }

        /// <summary>
        /// The window spills of one picture: each cluster of <paramref name="lit"/> glass, standing at the foot of the
        /// wall below it (<paramref name="wallFoot"/>, given the glass's x and y in metres from the pivot, when it has
        /// one there), else at the foot of the <paramref name="drawn"/> silhouette below it, else at the pivot's row.
        /// Both masks are <paramref name="width"/> x <paramref name="height"/>, row 0 at the bottom; the pivot is in
        /// the same pixels. Pure.
        /// </summary>
        public static List<GlowSite> Sites(bool[] lit, bool[] drawn, int width, int height, Vector2 pivot, float pixelsPerUnit,
            int cellPixels, int minPixels, int maxClusters, Func<float, float, float?> wallFoot = null)
        {
            if (lit == null || drawn == null || lit.Length != width * height || drawn.Length != width * height)
                throw new ArgumentException("the lit and drawn masks must both be width x height.");
            float ppu = Mathf.Max(1e-4f, pixelsPerUnit);
            var sites = new List<GlowSite>();
            foreach (GlowCluster c in Clusters(lit, width, height, cellPixels, minPixels, maxClusters))
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(c.X), 0, width - 1), top = Mathf.Clamp(Mathf.RoundToInt(c.Y), 0, height - 1);
                int foot = FootRow(drawn, width, x, top);
                float footY = foot < 0 ? pivot.y : foot;
                float? atWall = wallFoot?.Invoke((c.X - pivot.x) / ppu, (c.Y - pivot.y) / ppu);
                if (atWall.HasValue) footY = pivot.y + atWall.Value * ppu;
                sites.Add(new GlowSite
                {
                    Foot = new Vector2((c.X - pivot.x) / ppu, (footY - pivot.y) / ppu),
                    Rise = Mathf.Max(0f, (c.Y - footY) / ppu),
                    Pixels = c.Pixels,
                });
            }
            return sites;
        }

        /// <summary>The spills whose foot is at least <paramref name="clearance"/> metres from every one of the piece's own
        /// lamps (zero keeps them all): a spill on a lamp's ground doubles its pool into a hot spot. Pure.</summary>
        public static List<GlowSite> ClearOfLamps(List<GlowSite> sites, IReadOnlyList<Vector2> lampFeet, float clearance)
        {
            if (clearance <= 0f || lampFeet == null || lampFeet.Count == 0) return sites;
            return sites.Where(s => lampFeet.All(f => (s.Foot - f).sqrMagnitude >= clearance * clearance)).ToList();
        }
    }
}
#endif
