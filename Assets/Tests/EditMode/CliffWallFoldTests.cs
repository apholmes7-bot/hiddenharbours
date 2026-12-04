using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// ⭐ <b>THE ROUGHNESS NEVER FOLDS A CLIFF FACE (owner 11 27: rough AND vertical).</b> A steep east or west wall is a
    /// sliver on screen and its columns run nearly along its brow, so a jag or relief push that swings one column across
    /// its neighbour, or turns a column back across the row beside it, folds the face: the folded triangles wind
    /// backwards, the cell cut reads garbage off them and the edge draws finer than a texel. St Peters is opened as it
    /// ships and every wall builds itself; every rock band (the chunk's own and its join pieces) is counted for
    /// triangles that wind against the rest of their mesh. The same walls are then built bare (no jag, no kit
    /// relief): a few south-west ledge chunks' own stations fold there (their drawn toe runs back against their brow),
    /// which no push can mend; those bands are listed and their number pinned. Everywhere else, and on the steep east
    /// wall named in the ruling, no triangle may fold at all, and that wall must still be jagged (a wall flattened to
    /// stop it folding would pass the count). Triangles with no area (a column clipped to nothing, or rows held at one
    /// point) have no winding. The roughness is laid down each wall's own columns (<see cref="CliffJagMath.PushVector"/>),
    /// which is what keeps them from crossing.
    /// </summary>
    public class CliffWallFoldTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string SceneName = "StPeters";
        /// <summary>Square metres under which a triangle has no winding worth the name (a texel is 1/1024 m²).</summary>
        const double NoArea = 1e-7;
        /// <summary>The wall the owner's ruling was read on.</summary>
        const string RulingWall = "E_steep_007";
        /// <summary>The south-west ledge chunks' bands whose own stations fold with no roughness at all (their drawn toe
        /// runs back against their brow), counted when the guard landed. A known fault of the stations, not of this.</summary>
        const int KnownBareFoldedBands = 19;
        /// <summary>The least share of the foot's reach the ruling wall's rock must still spread over, in and out.</summary>
        const float RulingJagShare = 0.5f;
        const string RulingRockChild = CliffWallSurface.BandChildPrefix + "Rock";

        static CliffJag ColumnJag(Vector2 bounds, float least) =>
            new CliffJag(0.8f, 0.6f, new Vector3(2.5f, 0.75f, 0.25f), new Vector3(0.55f, 0.4f, 0.25f), 1f, 6,
                         new Vector2(0.8f, 0.86f), default, bounds, least);

        [Test]
        public void PushVector_OnASliverSlidesDownItsOwnColumnToTheSameOutwardLine()
        {
            CliffJag jag = ColumnJag(new Vector2(0.8f, 0.93f), 0.2f);
            Vector2 outward = Vector2.right;                                  // an east wall
            Vector2 down = new Vector2(0.3f, -1f).normalized;                 // its column, nearly down the screen
            foreach (float metres in new[] { 0.5f, -0.25f, 0.03125f })
            {
                Vector2 push = CliffJagMath.PushVector(in jag, outward, down, metres);
                Assert.That(Vector2.Dot(push, outward), Is.EqualTo(metres).Within(1e-5f), "the outline lost depth");
                Assert.That(push.x * down.y - push.y * down.x, Is.EqualTo(0f).Within(1e-5f), "the point left its column");
            }
            // Square to its column, the slide is held at the least facing and the outline takes less.
            Vector2 flat = new Vector2(0.05f, -1f).normalized;
            Vector2 held = CliffJagMath.PushVector(in jag, outward, flat, 0.5f);
            Assert.That(held.magnitude, Is.EqualTo(0.5f / 0.2f).Within(1e-4f));
        }

        [Test]
        public void PushVector_OnASouthWallAndWithNoBoundsIsThePlainPush()
        {
            Vector2 south = Vector2.down, column = new Vector2(0.1f, -1f).normalized;
            CliffJag on = ColumnJag(new Vector2(0.8f, 0.93f), 0.2f);
            Assert.That(CliffJagMath.PushVector(in on, south, column, 0.5f), Is.EqualTo(south * 0.5f));
            CliffJag off = ColumnJag(Vector2.zero, 0.2f);
            Vector2 east = Vector2.right, sliver = new Vector2(0.3f, -1f).normalized;
            Assert.That(CliffJagMath.PushVector(in off, east, sliver, 0.5f), Is.EqualTo(east * 0.5f));
        }

        [Test]
        public void StPeters_TheRoughnessFoldsNoRockBand()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            CliffFaceMixDef mix = CliffFaceMixDef.ForScene(SceneName);
            Assert.That(mix, Is.Not.Null, "St Peters has no cliff face mix");
            float browJag = mix.BrowJagMetres, footJag = mix.FootJagMetres;
            try
            {
                CliffWallSurface[] walls = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<CliffWallSurface>(true)).ToArray();
                Assert.That(walls.Length, Is.GreaterThan(50), "St Peters' walls did not load");
                Assert.That(walls.Any(w => w.name.Contains(RulingWall)), Is.True, $"{RulingWall} is not among St Peters' walls");

                Dictionary<string, int[]> built = Count(walls, out int meshes, out int triangles);
                Assert.That(meshes, Is.GreaterThan(100), "too few rock bands were built");
                Vector3[] rulingBuilt = RulingRock(walls);
                Assert.That(rulingBuilt, Is.Not.Null, $"{RulingWall} built no rock band");

                // The same walls, bare.
                mix.BrowJagMetres = 0f;
                mix.FootJagMetres = 0f;
                // Set straight on the field: through a SerializedObject it would run OnValidate, which may not
                // destroy the old meshes there.
                FieldInfo profile = typeof(CliffWallSurface).GetField("_profileMetres",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(profile, Is.Not.Null, "CliffWallSurface has no _profileMetres");
                foreach (CliffWallSurface w in walls)
                {
                    profile.SetValue(w, 0f);
                    w.enabled = false;
                    w.enabled = true;
                }
                Dictionary<string, int[]> bare = Count(walls, out _, out _);
                Vector3[] rulingBare = RulingRock(walls);

                // ⭐ The jag is still there on the ruling's wall: the rock is pushed in and out along the wall's outward
                // (east, screen +x), its spread at least half the foot's reach. Taking the roughness off folds nothing,
                // so a guard that only flattened the wall would pass the fold count; it must not pass this.
                Assert.That(rulingBare, Is.Not.Null, $"{RulingWall} built no bare rock band");
                Assert.That(rulingBare.Length, Is.EqualTo(rulingBuilt.Length), $"{RulingWall}'s rock band changed shape bare");
                float least = float.MaxValue, most = float.MinValue;
                for (int i = 0; i < rulingBuilt.Length; i++)
                {
                    float dx = rulingBuilt[i].x - rulingBare[i].x;
                    least = Mathf.Min(least, dx);
                    most = Mathf.Max(most, dx);
                }
                float spread = most - least;
                Debug.Log($"[cliff-folds] {RulingWall} rock: outward spread {spread:0.000} m ({least:0.000} to {most:0.000}); " +
                          $"foot reach {footJag:0.00} m");
                Assert.That(spread, Is.GreaterThanOrEqualTo(RulingJagShare * footJag),
                    $"{RulingWall}'s rock is no longer jagged: its outward spread is {spread:0.000} m");

                int folded = 0, bareFolded = 0, known = 0;
                var added = new StringBuilder();
                var knownList = new StringBuilder();
                foreach (KeyValuePair<string, int[]> e in built)
                {
                    int back = e.Value[1];
                    int was = bare.TryGetValue(e.Key, out int[] b) ? b[1] : 0;
                    folded += back;
                    bareFolded += was;
                    if (was > 0) { known++; knownList.Append($" {e.Key} {back}/{was};"); }
                    // A band folded bare has no single winding left to count against: its count moves with any push,
                    // so it is listed, not judged. Every other band, and the ruling's wall, must not fold at all.
                    bool ruling = e.Key.Contains(RulingWall);
                    if (back > 0 && (was == 0 || ruling))
                        added.AppendLine($"{e.Key}: {back} of {e.Value[0]} back-wound");
                }
                Debug.Log($"[cliff-folds] {walls.Length} walls, {meshes} rock bands, {triangles} triangles, {folded} back-wound " +
                          $"({bareFolded} bare, on {known} bands whose own stations fold:{knownList})");
                Assert.That(added.Length, Is.Zero, "the roughness folds these rock bands:\n" + added);
                Assert.That(known, Is.LessThanOrEqualTo(KnownBareFoldedBands),
                    "more rock bands fold with no roughness at all than the ledge chunks known to (their drawn toe runs back " +
                    "against their brow): the stations themselves have changed");
            }
            finally
            {
                mix.BrowJagMetres = browJag;
                mix.FootJagMetres = footJag;
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Every rock band's triangles with area and how many wind against the majority, by wall and child.</summary>
        static Dictionary<string, int[]> Count(CliffWallSurface[] walls, out int meshes, out int triangles)
        {
            var counts = new Dictionary<string, int[]>();
            meshes = 0;
            triangles = 0;
            foreach (CliffWallSurface wall in walls)
                foreach (MeshFilter mf in wall.GetComponentsInChildren<MeshFilter>(true))
                {
                    string child = mf.gameObject.name;
                    bool band = child.StartsWith(CliffWallSurface.BandChildPrefix)
                                || (child.StartsWith(CliffWallSurface.JoinChildPrefix)
                                    && !child.EndsWith("_Brow") && !child.EndsWith("_Toe"));
                    if (!band || mf.sharedMesh == null) continue;
                    Count(mf.sharedMesh, out int tris, out int back);
                    meshes++;
                    triangles += tris;
                    counts[$"{wall.name}/{child}"] = new[] { tris, back };
                }
            return counts;
        }

        /// <summary>The ruling wall's own rock band's vertices, in world space, or null.</summary>
        static Vector3[] RulingRock(CliffWallSurface[] walls)
        {
            foreach (CliffWallSurface wall in walls)
            {
                if (!wall.name.Contains(RulingWall)) continue;
                foreach (MeshFilter mf in wall.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.gameObject.name != RulingRockChild || mf.sharedMesh == null) continue;
                    Vector3[] v = mf.sharedMesh.vertices;
                    for (int i = 0; i < v.Length; i++) v[i] = mf.transform.TransformPoint(v[i]);
                    return v;
                }
            }
            return null;
        }

        /// <summary>A mesh's triangles with area, and how many of them wind against the majority.</summary>
        static void Count(Mesh mesh, out int withArea, out int back)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            int pos = 0, neg = 0;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                double a = Signed(v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                if (a > NoArea) pos++;
                else if (a < -NoArea) neg++;
            }
            withArea = pos + neg;
            back = Mathf.Min(pos, neg);
        }

        static double Signed(Vector3 a, Vector3 b, Vector3 c) =>
            (((double)b.x - a.x) * ((double)c.y - a.y) - ((double)c.x - a.x) * ((double)b.y - a.y)) * 0.5;
    }
}
