using System.Collections.Generic;
using System.Linq;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// No clifftop of St Peters ends in an upright line (the owner's rule: no right-angled edge on any shore). Where a
    /// wall's brow jumps from one texel column to the next, the grass on the low side is cut off as if with a rule, and
    /// a strip of turf has to hang over that corner: a lip of the region's list with "over" set. The message of a
    /// failure is the list of corners that still need one.
    /// </summary>
    public sealed class StPetersBrowCornersTests
    {
        const string DefPath = "Assets/_Project/Data/Terrain/StPetersRocks/ShoreBanks_StPeters.asset";
        /// <summary>The smallest jump that reads as a corner, in ground texels (a third of a metre).</summary>
        const int LeastTexels = 11;

        public struct Corner
        {
            /// <summary>Texel column right of the jump, and the two line rows.</summary>
            public int X, Left, Right;
            public float SortY;
            public string Between;
        }

        /// <summary>The line row, the rows shown and the wall of every texel column of every wall's lip.</summary>
        static Dictionary<int, List<(int row, int shown, CliffWallSurface wall)>> Lips(IEnumerable<CliffWallSurface> walls)
        {
            const float T = CliffWaterlineMath.TexelsPerMetre;
            var at = new Dictionary<int, List<(int row, int shown, CliffWallSurface wall)>>();
            foreach (CliffWallSurface wall in walls)
            {
                int lineRow = wall.FaceMix != null && wall.FaceMix.TurfLip != null ? wall.FaceMix.TurfLip.MeshLineRow : 0;
                foreach (MeshFilter f in wall.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == CliffWallSurface.TurfLipChildName))
                {
                    Vector3[] v = f.sharedMesh.vertices;
                    Color[] c = f.sharedMesh.colors;
                    Vector3 o = f.transform.position;
                    for (int i = 0; i + 3 < v.Length; i += 4)
                    {
                        // Only strips laid in columns: corners top left, top right, foot right, foot left.
                        if (Mathf.Abs(v[i].y - v[i + 1].y) > 1e-3f || Mathf.Abs(v[i].x - v[i + 3].x) > 1e-3f || c[i].a < 0.5f) continue;
                        int x0 = Mathf.RoundToInt((v[i].x + o.x) * T), x1 = Mathf.RoundToInt((v[i + 1].x + o.x) * T);
                        int row = Mathf.RoundToInt((v[i].y + o.y) * T) - lineRow, shown = row - Mathf.RoundToInt((v[i + 2].y + o.y) * T);
                        if (shown < 4) continue;
                        for (int x = x0; x < x1; x++)
                        {
                            if (!at.TryGetValue(x, out var l)) at[x] = l = new List<(int, int, CliffWallSurface)>();
                            l.Add((row, shown, wall));
                        }
                    }
                }
            }
            return at;
        }

        /// <summary>Every jump of the drawn brows: the lips of all walls, texel column by texel column, the one in front first.</summary>
        static List<Corner> Corners(IEnumerable<CliffWallSurface> walls)
        {
            var at = Lips(walls);
            var found = new List<Corner>();
            // What shows at a place is the wall in front; the same brow drawn once more over a join is one brow.
            List<(int row, CliffWallSurface wall)> Seen(int x)
            {
                var seen = new List<(int row, CliffWallSurface wall)>();
                if (at.TryGetValue(x, out var l))
                    foreach (var e in l.OrderByDescending(e => e.wall.SortingOrder))
                        if (!seen.Any(s => Mathf.Abs(s.row - e.row) < 96)) seen.Add((e.row, e.wall));
                return seen;
            }
            foreach (int x in at.Keys.OrderBy(k => k).ToArray())
            {
                var left = Seen(x - 1);
                foreach (var r in Seen(x))
                {
                    if (left.Count == 0) continue;
                    var l = left.OrderBy(e => Mathf.Abs(e.row - r.row)).First();
                    int jump = Mathf.Abs(l.row - r.row);
                    if (jump < LeastTexels || jump > 128) continue;
                    found.Add(new Corner { X = x, Left = l.row, Right = r.row, SortY = Mathf.Min(l.wall.SortY, r.wall.SortY), Between = l.wall.name + " " + r.wall.name });
                }
            }
            return found;
        }

        [Test]
        public void EveryUprightStepOfABrow_HasTurfHangingOverIt()
        {
            var def = AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(DefPath);
            ShoreBanksDef.LipRow[] over = def.Read().lips.Where(l => l.over).ToArray();
            var scene = EditorSceneManager.OpenScene(StPetersTerrainPlan.ScenePath, OpenSceneMode.Additive);
            try
            {
                CliffWallSurface[] walls = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CliffWallSurface>()).ToArray();
                foreach (CliffWallSurface w in walls)
                    if (w.GetComponentsInChildren<MeshRenderer>(true).Length == 0) { w.enabled = false; w.enabled = true; }
                List<Corner> corners = Corners(walls);
                Assert.IsNotEmpty(corners, "the walls drew no lip at all, so nothing was looked at");
                var bare = new StringBuilder();
                int n = 0;
                foreach (Corner c in corners)
                {
                    const float T = CliffWaterlineMath.TexelsPerMetre;
                    string faces = c.Right > c.Left ? "right" : "left";
                    float x = c.X / T, low = Mathf.Min(c.Left, c.Right) / T, high = Mathf.Max(c.Left, c.Right) / T;
                    bool Covered(ShoreBanksDef.LipRow l) => l.faces == faces && l.sortY <= c.SortY - 0.1f && l.line.All(p => Mathf.Abs(p.x - x) < 1f) &&
                        l.line.Min(p => p.y) <= low + 0.2f && l.line.Max(p => p.y) >= high - 0.2f;
                    if (over.Any(Covered)) continue;
                    n++;
                    bare.AppendLine(Inv($"{{ x: {x:0.00000}, low: {low:0.00000}, high: {high:0.00000}, faces: '{faces}', sortY: {c.SortY:0.000} }}  {c.Between}"));
                }
                Assert.AreEqual(0, n, $"{n} of {corners.Count} corners of a brow are bare:\n" + bare);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        const string SeabedPath = "Assets/_Project/Data/Terrain/StPetersSeabed.asset";
        /// <summary>The highest the sea comes, and a hand's breadth.</summary>
        const float HighWater = 2.2f;

        /// <summary>The highest ground in the metre behind a drawn edge.</summary>
        static float Behind(HiddenHarbours.World.PaintedHeightField ground, float x, float y) =>
            new[] { 0.2f, 0.5f, 0.8f, 1.1f }.Max(u => ground.ElevationAt(new Vector2(x, y + u)));

        /// <summary>Whether a face drawn from foot to top at a column has no land to be the face of: the sea stands behind
        /// it at some water, or the ground there is no higher than at its foot.</summary>
        static bool StandsInTheOpen(float foot, float behind) => foot < HighWater ? behind < HighWater + 0.1f : behind < foot + 0.25f;

        /// <summary>The owner's mark on the west point (2027-01-01): the cliff ran out past the land and stood in open water
        /// with the sea behind it. Behind every drawn edge there is ground higher than its foot.</summary>
        [Test]
        public void BehindEveryBank_ThereIsLand()
        {
            var ground = AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PaintedHeightMap>(SeabedPath).Field;
            var def = AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(DefPath);
            var index = new List<Texture2D>();
            foreach (ShoreBanksDef.Page p in def.Pages)
            {
                var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                copy.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(p.Index)));
                index.Add(copy);
            }
            try
            {
                const float T = ShoreBanksMath.TexelsPerMetre;
                // A run is one bank laid as several pieces over each other: top and foot of all of them, column by column.
                var columns = new Dictionary<(string group, int x), (int top, int foot)>();
                foreach (ShoreBanksDef.PieceRow p in def.Read().pieces)
                {
                    if (p.kind != "bank" || p.ground) continue;
                    Texture2D page = index[p.page];
                    Color32[] all = page.GetPixels32();
                    int left = Mathf.RoundToInt(p.x * T) - p.foot[0], top = Mathf.RoundToInt(p.y * T) + p.foot[1];
                    for (int c = 0; c < p.box[2]; c++)
                    {
                        int first = -1, last = -1;
                        for (int y = 0; y < p.box[3]; y++)
                            if (all[(page.height - 1 - p.box[1] - y) * page.width + p.box[0] + c].a > 127) { if (first < 0) first = y; last = y; }
                        if (first < 0) continue;
                        (string, int) key = (p.group, left + c);
                        if (!columns.TryGetValue(key, out var was)) was = (int.MinValue, int.MaxValue);
                        columns[key] = (Mathf.Max(was.top, top - first), Mathf.Min(was.foot, top - last));
                    }
                }
                Assert.Greater(columns.Count, 1000, "no bank was looked at");
                StopRows = def.Read().wallStops;
                var bad = new StringBuilder();
                int n = 0;
                foreach (var e in columns.OrderBy(e => e.Key.group).ThenBy(e => e.Key.x))
                {
                    float x = e.Key.x / T, drawn = (e.Value.top - e.Value.foot) / ShoreBanksMath.FaceTexelsPerMetre;
                    // The last hand's breadths of a bank run in under the wall that takes over.
                    if (drawn < 0.5f || StopRows.Any(s => Mathf.Abs(s.x - x) < 1.2f)) continue;
                    float foot = ground.ElevationAt(new Vector2(x, e.Value.foot / T - 0.2f)), behind = Behind(ground, x, e.Value.top / T);
                    if (!StandsInTheOpen(foot, behind)) continue;
                    n++;
                    bad.AppendLine(Inv($"{e.Key.group} x {x:0.0}: {drawn:0.0} m drawn, the ground behind it at {behind:0.0} m, its foot at {foot:0.0} m"));
                }
                Assert.AreEqual(0, n, $"{n} columns of a bank stand with no land behind them:\n" + bad);
            }
            finally { foreach (Texture2D t in index) Object.DestroyImmediate(t); }
        }

        static ShoreBanksDef.StopRow[] StopRows;

        /// <summary>The rule sees the fault it was written for: the west point's cliff as it stood before, its brow at
        /// x -53 and its foot in the sea, and not the cliff that stands there now.</summary>
        [Test]
        public void TheWedgeThatStoodInOpenWater_WouldBeFound()
        {
            var ground = AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PaintedHeightMap>(SeabedPath).Field;
            Assert.IsTrue(StandsInTheOpen(ground.ElevationAt(new Vector2(-53f, -22.7f)), Behind(ground, -53f, -20.3f)));
            Assert.IsFalse(StandsInTheOpen(ground.ElevationAt(new Vector2(-49.5f, -23.9f)), Behind(ground, -49.5f, -19.5f)));
        }

        [Test]
        public void BehindEveryWallsEdge_ThereIsLand()
        {
            var ground = AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PaintedHeightMap>(SeabedPath).Field;
            var scene = EditorSceneManager.OpenScene(StPetersTerrainPlan.ScenePath, OpenSceneMode.Additive);
            try
            {
                CliffWallSurface[] walls = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CliffWallSurface>()).ToArray();
                foreach (CliffWallSurface w in walls)
                    if (w.GetComponentsInChildren<MeshRenderer>(true).Length == 0) { w.enabled = false; w.enabled = true; }
                var lips = Lips(walls);
                Assert.Greater(lips.Count, 1000, "no wall was looked at");
                var bad = new StringBuilder();
                int n = 0;
                foreach (var e in lips.OrderBy(e => e.Key))
                    foreach (var (row, shown, wall) in e.Value)
                    {
                        const float T = CliffWaterlineMath.TexelsPerMetre;
                        float x = e.Key / T, behind = Behind(ground, x, row / T);
                        // A wall's foot is the ground before it.
                        float foot = ground.ElevationAt(new Vector2(x, wall.SortY - 0.2f));
                        if (!StandsInTheOpen(foot, behind)) continue;
                        n++;
                        if (n % 8 == 1) bad.AppendLine(Inv($"{wall.name} at ({x:0.0}, {row / T:0.0}): the ground behind it at {behind:0.0} m, its foot at {foot:0.0} m, {shown} rows of lip"));
                    }
                Assert.AreEqual(0, n, $"{n} columns of a wall's edge have no land behind them (every eighth):\n" + bad);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void BehindEveryLip_TheGroundIsHigher()
        {
            var ground = AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.PaintedHeightMap>(SeabedPath).Field;
            var def = AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(DefPath);
            var bad = new StringBuilder();
            int n = 0;
            foreach (ShoreBanksDef.LipRow l in def.Read().lips.Where(l => !l.over))
            {
                Vector2 o = l.faces == "up" ? Vector2.up : l.faces == "right" ? Vector2.right : Vector2.left;
                for (int i = 0; i < l.line.Length; i++)
                {
                    if (l.keep != null && l.keep.Length == l.line.Length && l.keep[i] < 0.13f) continue; // barely a blade
                    Vector2 p = l.line[i];
                    float high = Mathf.Max(ground.ElevationAt(p - o * 0.4f), ground.ElevationAt(p - o * 1f)), low = ground.ElevationAt(p + o * 1.5f);
                    if (high >= low + 0.25f) continue;
                    n++;
                    bad.AppendLine(Inv($"{l.id} {l.group} at ({p.x:0.0}, {p.y:0.0}): {high:0.00} m before the edge, {low:0.00} m past it"));
                }
            }
            Assert.AreEqual(0, n, $"{n} points of a lip stand over no drop:\n" + bad);
        }

        static string Inv(System.FormattableString s) => System.FormattableString.Invariant(s);
    }
}
