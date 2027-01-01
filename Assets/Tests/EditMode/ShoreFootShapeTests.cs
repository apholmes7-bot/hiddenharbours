using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>No boxes on the shore of St Peters.</b> The line where rock or a bank meets the water, at five levels from the
    /// lowest tide to the highest, and the line where it meets dry ground, is traced round the whole island on the
    /// ground's own texels, walls and banks together. It may not run dead level or dead upright for more than a metre and
    /// a half, and it may not turn a square corner: a metre level against a metre upright with nothing broken or round between.
    /// Built things (path steps, the slip, the wharf) are not measured.
    /// </summary>
    public sealed class ShoreFootShapeTests
    {
        /// <summary>1.5 m of texels, the longest straight piece allowed.</summary>
        public const int StraightTexels = 48;
        /// <summary>A line still counts as straight while it stays inside three rows: one texel of stair is not a bend.</summary>
        public const int StraightBand = 2;
        /// <summary>The two arms of a square corner, and how far each may leave its axis.</summary>
        public const int CornerArm = 32, CornerBand = 4;
        const int S = 32, Tile = 48, Over = 4, Side = (Tile + 2 * Over) * S;
        static readonly float[] Shares = { -1f, -.5f, 0f, .5f, 1f };

        public struct Fault { public string Kind, Level, Who; public float Metres; public Vector2 At; }

        [Test]
        public void ALineWithSquareCorners_IsCaught_AndASlantIsNot()
        {
            var found = new List<Fault>();
            void Say(string kind, int from, int to, List<Vector3Int> c) => found.Add(new Fault { Kind = kind });
            Judge(Line((0, 0), (44, 0), (44, 44), (88, 44)), Say);
            Assert.AreEqual(2, found.Count(f => f.Kind == "corner"));
            found.Clear(); Judge(Line((0, 0), (60, 0)), Say);
            Assert.AreEqual(1, found.Count(f => f.Kind == "straight"));
            found.Clear();
            Judge(Line(Enumerable.Range(0, 80).SelectMany(i => new[] { (i * 4, i * 3), (i * 4 + 4, i * 3) }).ToArray()), Say);
            Assert.IsEmpty(found, "a slant in texel stairs is no box");
        }

        [Test]
        public void NoFootOfRockOrBank_StandsLikeABox()
        {
            List<Fault> faults = Measure();
            var sb = new System.Text.StringBuilder();
            foreach (Fault f in faults) sb.AppendLine($"{f.Kind} at {f.Level}, {f.Metres:0.00} m, ({f.At.x:0.00}, {f.At.y:0.00}), {f.Who}");
            Assert.IsEmpty(faults, faults.Count + " places on the shore are drawn with a ruler:\n" + sb);
        }

        static List<Vector3Int> Line(params (int x, int y)[] pts)
        {
            var c = new List<Vector3Int> { new Vector3Int(pts[0].x, pts[0].y, 0) };
            foreach ((int x, int y) in pts.Skip(1))
                while (c[c.Count - 1].x != x || c[c.Count - 1].y != y)
                {
                    Vector3Int l = c[c.Count - 1];
                    c.Add(new Vector3Int(l.x + System.Math.Sign(x - l.x), l.x == x ? l.y + System.Math.Sign(y - l.y) : l.y, 0));
                }
            return c;
        }

        struct Tri { public Vector3 A, B, C; public int Who, Order; }

        static List<Fault> Measure()
        {
            var ground = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath).Field;
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/StPeters.asset");
            float[] levels = Shares.Select(s => region.TideMeanLevel + s * region.TideAmplitude).ToArray();
            var def = AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(StPetersLayerRefresh.ShoreBanksPath);
            ShoreBanksDef.PieceRow[] pieces = def.Read().pieces;
            var pages = def.Pages.Select(p =>
            {
                var t = new Texture2D(2, 2);
                t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(p.Index)));
                var r = (w: t.width, h: t.height, px: t.GetPixels32());
                Object.DestroyImmediate(t);
                return r;
            }).ToArray();
            var names = new List<string>();
            var tris = new Dictionary<(int, int), List<Tri>>();
            var tiles = new HashSet<(int, int)>();
            IEnumerable<(int, int)> TilesOf(float x0, float x1, float y0, float y1)
            {
                for (int a = Mathf.FloorToInt((x0 - Over) / Tile); a <= Mathf.FloorToInt((x1 + Over) / Tile); a++)
                    for (int b = Mathf.FloorToInt((y0 - Over) / Tile); b <= Mathf.FloorToInt((y1 + Over) / Tile); b++) yield return (a, b);
            }
            var scene = EditorSceneManager.OpenScene(StPetersTerrainPlan.ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (CliffWallSurface wall in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CliffWallSurface>()))
                {
                    if (wall.GetComponentsInChildren<MeshRenderer>(true).Length == 0) { wall.enabled = false; wall.enabled = true; }
                    names.Add(wall.name);
                    foreach (MeshRenderer r in wall.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        // The strips along a brow and a toe and the walls that only stop a walker are no rock.
                        if (new[] { "Brow", "Toe", "Lip", "Block", "Shadow" }.Any(r.name.Contains)) continue;
                        Mesh m = r.GetComponent<MeshFilter>().sharedMesh;
                        if (m == null || m.uv2.Length != m.vertexCount) continue;
                        Vector3[] v = m.vertices; Vector2[] e = m.uv2; Color[] fade = m.colors; int[] t = m.triangles;
                        Vector3 P(int i) { Vector3 p = r.transform.TransformPoint(v[i]); return new Vector3(p.x, p.y, e[i].x); }
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            if (fade.Length == v.Length && fade[t[i]].a + fade[t[i + 1]].a + fade[t[i + 2]].a < 1.5f) continue;
                            var tri = new Tri { A = P(t[i]), B = P(t[i + 1]), C = P(t[i + 2]), Who = names.Count - 1, Order = r.sortingOrder };
                            foreach (var k in TilesOf(Mathf.Min(tri.A.x, tri.B.x, tri.C.x), Mathf.Max(tri.A.x, tri.B.x, tri.C.x),
                                                      Mathf.Min(tri.A.y, tri.B.y, tri.C.y), Mathf.Max(tri.A.y, tri.B.y, tri.C.y)))
                            {
                                if (!tris.TryGetValue(k, out var l)) tris[k] = l = new List<Tri>();
                                l.Add(tri); tiles.Add(k);
                            }
                        }
                    }
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
            int live = AssetDatabase.FindAssets("t:CliffWallDef", new[] { "Assets/_Project/Data/Terrain/StPetersWalls" })
                .Count(g => AssetDatabase.LoadAssetAtPath<CliffWallDef>(AssetDatabase.GUIDToAssetPath(g)).IsLive);
            Assert.Greater(live, 0); Assert.AreEqual(live, names.Count, "every live wall Def stands in the scene once, the light's head too");
            foreach (var p in pieces) foreach (var k in TilesOf(p.x - 2, p.x + 2, p.y, p.y + 8)) tiles.Add(k);

            var faults = new List<Fault>();
            var el = new float[Side * Side]; var own = new int[Side * Side]; var near = new bool[Side * Side]; var land = new float[Side * Side];
            var state = new sbyte[Side * Side]; var order = new int[Side * Side];
            foreach ((int a, int b) in tiles)
            {
                System.Array.Fill(own, -1); System.Array.Fill(order, int.MinValue); System.Array.Clear(near, 0, near.Length);
                int x0 = (a * Tile - Over) * S, y1 = ((b + 1) * Tile + Over) * S;
                if (tris.TryGetValue((a, b), out var mine)) foreach (Tri t in mine) Fill(t, x0, y1, el, own, order, ground);
                foreach (int k in Enumerable.Range(0, pieces.Length).Where(k => pieces[k].kind != "steps").OrderByDescending(k => pieces[k].SortY))
                    Stamp(pieces[k], k, pages[pieces[k].page], x0, y1, el, own, order);
                for (int y = 0; y < Side; y += 4)
                    for (int x = 0; x < Side; x += 4)
                        if (own[y * Side + x] >= 0)
                            for (int v = Mathf.Max(0, y - 8); v < Mathf.Min(Side, y + 12); v++)
                                for (int u = Mathf.Max(0, x - 8); u < Mathf.Min(Side, x + 12); u++) near[v * Side + u] = true;
                for (int i = 0; i < near.Length; i++)
                    if (near[i] && own[i] < 0) land[i] = ground.ElevationAt(new Vector2((x0 + i % Side + .5f) / S, (y1 - i / Side - .5f) / S));
                for (int l = 0; l <= levels.Length; l++)
                {
                    bool foot = l == levels.Length;
                    for (int i = 0; i < state.Length; i++)
                        state[i] = (sbyte)(!near[i] ? -1 : foot ? (own[i] >= 0 ? 0 : 1) : (own[i] >= 0 ? el[i] : land[i]) < levels[l] ? 1 : 0);
                    foreach (List<Vector3Int> chain in Chains(state, own, foot))
                        Judge(chain, (kind, from, to, c) =>
                        {
                            Vector3Int m = c[(from + to) / 2];
                            var at = new Vector2((x0 + m.x) / (float)S, (y1 - m.y) / (float)S);
                            if (Mathf.FloorToInt(at.x / Tile) != a || Mathf.FloorToInt(at.y / Tile) != b) return;
                            faults.Add(new Fault { Kind = kind, Level = foot ? "its foot" : levels[l].ToString("0.0") + " m", At = at,
                                Metres = Mathf.Max(Mathf.Abs(c[to].x - c[from].x), Mathf.Abs(c[to].y - c[from].y)) / (float)S,
                                Who = m.z >= 100000 ? names[m.z - 100000] : pieces[m.z].group + ", " + pieces[m.z].id });
                        });
                }
            }
            return faults;
        }

        static void Fill(Tri t, int x0, int y1, float[] el, int[] own, int[] order, PaintedHeightField ground)
        {
            float ax = t.A.x * S - x0, bx = t.B.x * S - x0, cx = t.C.x * S - x0, ay = y1 - t.A.y * S, by = y1 - t.B.y * S, cy = y1 - t.C.y * S;
            float d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
            if (Mathf.Abs(d) < 1e-6f) return;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, by, cy))); y <= Mathf.Min(Side - 1, Mathf.CeilToInt(Mathf.Max(ay, by, cy))); y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, bx, cx))); x <= Mathf.Min(Side - 1, Mathf.CeilToInt(Mathf.Max(ax, bx, cx))); x++)
                {
                    float u = ((by - cy) * (x + .5f - cx) + (cx - bx) * (y + .5f - cy)) / d, v = ((cy - ay) * (x + .5f - cx) + (ax - cx) * (y + .5f - cy)) / d, w = 1 - u - v;
                    if (u < -1e-3f || v < -1e-3f || w < -1e-3f) continue;
                    if (order[y * Side + x] > t.Order) continue;
                    float rock = u * t.A.z + v * t.B.z + w * t.C.z; var at = new Vector2((x0 + x + .5f) / S, (y1 - y - .5f) / S);
                    if (rock < CliffWaterlineMath.BuriedTop && CliffWaterlineMath.Buried(rock, ground.ElevationAt(at), ground.ElevationAt(at + Vector2.down * CliffWaterlineMath.BuriedAhead), .5f)) continue;
                    order[y * Side + x] = t.Order; el[y * Side + x] = rock; own[y * Side + x] = 100000 + t.Who;
                }
        }

        static void Stamp(ShoreBanksDef.PieceRow p, int k, (int w, int h, Color32[] px) page, int x0, int y1, float[] el, int[] own, int[] order)
        {
            int mine = p.ground ? SortingBands.UnderHulls : YSortSprite.OrderFor(p.SortY, SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
            int left = Mathf.RoundToInt(p.x * S) - p.foot[0] - x0, top = y1 - Mathf.RoundToInt(p.y * S) - p.foot[1];
            foreach (Vector3Int s in ShoreBanksMath.Strips(p))
                for (int x = Mathf.Max(s.x, -left); x < s.y && left + x < Side; x++)
                    for (int y = Mathf.Max(0, -top); y < p.box[3] && top + y < Side; y++)
                    {
                        if (page.px[(page.h - 1 - p.box[1] - y) * page.w + p.box[0] + x].a == 0) continue;
                        int i = (top + y) * Side + left + x;
                        if (order[i] > mine) continue;
                        order[i] = mine; el[i] = ShoreBanksMath.ElevationAt(p, y + .5f + s.z); own[i] = k;
                    }
        }

        /// <summary>The texel edges between rock above water and water beside it, joined into lines. z: whose rock.</summary>
        static IEnumerable<List<Vector3Int>> Chains(sbyte[] state, int[] own, bool foot)
        {
            const int W = Side + 1;
            var next = new Dictionary<int, List<(int to, int who)>>(); var into = new HashSet<int>();
            void Add(int p, int q, int who) { if (!next.TryGetValue(p, out var l)) next[p] = l = new List<(int, int)>(2); l.Add((q, who)); into.Add(q); }
            for (int y = 1; y < Side - 1; y++)
                for (int x = 1; x < Side - 1; x++)
                {
                    int i = y * Side + x, o = own[i];
                    if (state[i] != 0 || o < 0) continue;
                    int a = y * W + x, b = a + 1, c = a + W, d = c + 1;
                    if (state[i + Side] == 1) Add(c, d, o);
                    if (!foot && state[i - Side] == 1) Add(b, a, o);
                    if (state[i + 1] == 1) Add(d, b, o);
                    if (state[i - 1] == 1) Add(a, c, o);
                }
            foreach (int start in next.Keys.OrderBy(p => into.Contains(p) ? 1 : 0).ToList())
                while (next.TryGetValue(start, out var first) && first.Count > 0)
                {
                    var chain = new List<Vector3Int> { new Vector3Int(start % W, start / W, first[0].who) };
                    int at = start;
                    while (next.TryGetValue(at, out var l) && l.Count > 0)
                    {
                        (int to, int who) = l[0]; l.RemoveAt(0);
                        chain.Add(new Vector3Int(to % W, to / W, who)); at = to;
                    }
                    if (chain.Count >= 24) yield return chain;
                }
        }

        static void Judge(List<Vector3Int> c, System.Action<string, int, int, List<Vector3Int>> say)
        {
            for (int axis = 0; axis < 2; axis++)
                for (int i = 0; i < c.Count - 1;)
                {
                    int lo = c[i][1 - axis], hi = lo, j = i;
                    while (j + 1 < c.Count)
                    {
                        int v = c[j + 1][1 - axis];
                        if (Mathf.Max(hi, v) - Mathf.Min(lo, v) > StraightBand) break;
                        lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); j++;
                    }
                    if (Mathf.Abs(c[j][axis] - c[i][axis]) > StraightTexels) { say("straight", i, j, c); i = j; }
                    else i++;
                }
            int last = -99;
            int Far(int i, int k) => Mathf.Max(Mathf.Abs(c[k].x - c[i].x), Mathf.Abs(c[k].y - c[i].y));
            bool Level(int i, int k) => Mathf.Abs(c[k].x - c[i].x) >= CornerArm && Mathf.Abs(c[k].y - c[i].y) <= CornerBand;
            bool Upright(int i, int k) => Mathf.Abs(c[k].y - c[i].y) >= CornerArm && Mathf.Abs(c[k].x - c[i].x) <= CornerBand;
            for (int i = 1; i < c.Count - 1; i++)
            {
                if (i - last <= CornerArm) continue;
                int j = i, k = i;
                while (j > 0 && Far(i, j) < CornerArm) j--;
                while (k < c.Count - 1 && Far(i, k) < CornerArm) k++;
                if (!(Level(i, j) && Upright(i, k) || Upright(i, j) && Level(i, k))) continue;
                last = i; say("corner", i, i, c);
            }
        }
    }
}
