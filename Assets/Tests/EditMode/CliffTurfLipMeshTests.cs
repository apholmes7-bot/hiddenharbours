using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests
{
    /// <summary>
    /// The turf lip is laid RIGID on a jagged brow (owner 11 26: the brow strip's grass was stretched). Every
    /// station carries the same metres of strip above and below its own line point, so a jag moves the strip's
    /// rows and never squeezes them, and a face cut short cuts the strip instead of squeezing it.
    /// </summary>
    public class CliffTurfLipMeshTests
    {
        const float StripS = 64f, Inland = 10f / 32f, Face = 86f / 32f;

        static CliffWallSample[] Wall(int n, float drop)
        {
            var s = new CliffWallSample[n];
            for (int i = 0; i < n; i++)
            {
                var brow = new Vector2(i * 0.5f, 0f);
                s[i] = new CliffWallSample(brow, brow + new Vector2(0f, -1.5f), drop);
            }
            return s;
        }

        // A brow pushed in and out by station, like the mix's jag.
        static float Jag(float u, float t) => t > 0f ? 0f : 0.6f * Mathf.Sin(u * 97f);

        [Test]
        public void EveryStationCarriesTheSameMetresOfStrip_HoweverTheBrowJags()
        {
            CliffWallColumns columns = CliffWallSurface.Unsliced(Wall(24, 6f));
            CliffWallMeshData m = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 3f, 12f, Jag, 1f, Vector3.zero);
            Assert.AreEqual(24 * 2, m.Verts.Length, "two vertices a station");
            float texelsPerMetreV = 1f / (Inland + Face);
            bool moved = false;
            for (int c = 0; c < 24; c++)
            {
                Vector3 top = m.Verts[c * 2], bottom = m.Verts[c * 2 + 1];
                float metres = Vector2.Distance(top, bottom);
                Assert.AreEqual(Inland + Face, metres, 1e-4f, $"station {c}: the strip is squeezed or stretched");
                Assert.AreEqual(metres * texelsPerMetreV, m.Uvs[c * 2].y - m.Uvs[c * 2 + 1].y, 1e-5f,
                    $"station {c}: v does not count the metres drawn");
                Assert.AreEqual((3f + c * 0.5f) / StripS, m.Uvs[c * 2].x, 1e-5f, $"station {c}: u is not metres along the brow");
                if (c > 0 && Mathf.Abs(m.Verts[c * 2].y - m.Verts[(c - 1) * 2].y) > 0.05f) moved = true;
            }
            Assert.IsTrue(moved, "the lip did not follow the jag at all");
        }

        // A wall whose brows run up the screen and whose toes lie east of them: it faces across the screen.
        static CliffWallSample[] EastWall(int n, float drop)
        {
            var s = new CliffWallSample[n];
            for (int i = 0; i < n; i++)
            {
                var brow = new Vector2(0f, i * 0.5f);
                s[i] = new CliffWallSample(brow, brow + new Vector2(1.5f, 0f), drop);
            }
            return s;
        }

        // One step in the brow line, half a metre out, a quarter of the way down the tile.
        static float OneStep(float u, float t) => u > 0.25f ? 0.5f : 0f;

        [Test]
        public void OnAWallAcrossTheScreen_TheLipDissolvesAtAStepInTheBrow_AndNowhereElse()
        {
            var jag = new CliffJag(0f, 0f, Vector3.zero, Vector3.zero, 0f, 1, new Vector2(0.9f, 0.95f));
            CliffWallColumns columns = CliffWallSurface.Unsliced(EastWall(24, 6f));
            CliffWallMeshData plain = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 0f, 12f, OneStep, 1f,
                                                                   Vector3.zero, default, jag, 0f);
            CliffWallMeshData faded = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 0f, 12f, OneStep, 1f,
                                                                   Vector3.zero, default, jag, 0.25f);
            CollectionAssert.AreEqual(plain.Verts, faded.Verts, "the fade moves no vertex");
            int dropped = 0;
            for (int c = 0; c < 24; c++)
            {
                float was = plain.Colors[c * 2].a, now = faded.Colors[c * 2].a;
                Assert.AreEqual(now, faded.Colors[c * 2 + 1].a, "a station's two vertices fade together");
                if (now < was - 0.5f) dropped++;
                else Assert.AreEqual(was, now, $"station {c}: the lip faded away from any step");
            }
            Assert.AreEqual(2, dropped, "the lip must dissolve at the two stations of the step, and only there");
        }

        [Test]
        public void OnAWallDownTheScreen_TheRiserFadeChangesNothing()
        {
            var jag = new CliffJag(0f, 0f, Vector3.zero, Vector3.zero, 0f, 1, new Vector2(0.9f, 0.95f));
            CliffWallColumns columns = CliffWallSurface.Unsliced(Wall(24, 6f));
            CliffWallMeshData plain = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 0f, 12f, OneStep, 1f,
                                                                   Vector3.zero, default, jag, 0f);
            CliffWallMeshData faded = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 0f, 12f, OneStep, 1f,
                                                                   Vector3.zero, default, jag, 0.25f);
            CollectionAssert.AreEqual(plain.Verts, faded.Verts);
            CollectionAssert.AreEqual(plain.Colors, faded.Colors, "a south wall has no riser to see: its lip is untouched");
        }

        [Test]
        public void AShortFaceCutsTheStrip_ItDoesNotSqueezeIt()
        {
            // A 0.5 m drop draws far less face than the strip is long.
            CliffWallColumns columns = CliffWallSurface.Unsliced(Wall(4, 0.5f));
            CliffWallMeshData m = CliffWallSurface.TurfLipMesh(columns, StripS, Inland, Face, 0f, 12f, (u, t) => 0f, 1f, Vector3.zero);
            for (int c = 0; c < 4; c++)
            {
                float metres = Vector2.Distance(m.Verts[c * 2], m.Verts[c * 2 + 1]);
                Assert.Less(metres, Inland + Face - 0.5f, "the face is short: the strip must be too");
                Assert.AreEqual(metres / (Inland + Face), 1f - m.Uvs[c * 2 + 1].y, 1e-5f,
                    "a cut strip keeps its texel size: v stops where the metres stop");
            }
        }
        static CliffWallSample[] SlantWall(int n, Vector2 step, Vector2 toeOffset, float drop)
        {
            var s = new CliffWallSample[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 brow = new Vector2(0.37f, 0.11f) + step * i;
                s[i] = new CliffWallSample(brow, brow + toeOffset, drop);
            }
            return s;
        }

        static void AssertOnTheTexelGrid(CliffWallMeshData m, string what)
        {
            Assert.Greater(m.Verts.Length, 0, what + ": nothing drawn");
            Assert.AreEqual(m.Verts.Length / 4 * 6, m.Tris.Length, what + ": quads");
            foreach (Vector3 v in m.Verts)
            {
                Assert.AreEqual(Mathf.Round(v.x * 32f), v.x * 32f, 1e-3f, what + ": a corner off the texel grid in x");
                Assert.AreEqual(Mathf.Round(v.y * 32f), v.y * 32f, 1e-3f, what + ": a corner off the texel grid in y");
            }
        }

        [Test]
        public void OnAWallLaidOnTheScreenGrid_TheLipStandsInColumns_ItsTexelsNeverSheared()
        {
            var strip = new Vector2Int(2048, 96);
            const int lineRow = 10;
            float inland = lineRow / 32f, face = (strip.y - lineRow) / 32f;
            // A brow slanting up the screen at a third, its face drawn down: the old lip sheared every texel.
            CliffWallColumns slant = CliffWallSurface.Unsliced(SlantWall(24, new Vector2(0.5f, 0.17f), new Vector2(0f, -4f), 6f));
            CliffWallMeshData m = CliffWallSurface.TurfLipMesh(slant, StripS, inland, face, 0f, 12f, (u, t) => 0f, 1f,
                                                               Vector3.zero, columned: true, stripTexels: strip, lineRow: lineRow);
            AssertOnTheTexelGrid(m, "down the screen");
            int columns = 0;
            for (int q = 0; q < m.Verts.Length; q += 4)
            {
                Assert.AreEqual(m.Verts[q].y, m.Verts[q + 1].y, 1e-6f, "a quad's top is level: no shear");
                Assert.AreEqual(m.Verts[q].x, m.Verts[q + 3].x, 1e-6f, "a quad's side is upright: no shear");
                float wide = (m.Verts[q + 1].x - m.Verts[q].x) * 32f, tall = (m.Verts[q].y - m.Verts[q + 3].y) * 32f;
                Assert.AreEqual(strip.y, tall, 1e-3f, "a quad hangs the whole strip where the face is tall enough");
                Assert.AreEqual(wide / strip.x, m.Uvs[q + 1].x - m.Uvs[q].x, 1e-5f, "a strip texel is a ground texel across");
                Assert.AreEqual(1f, m.Uvs[q].y); Assert.AreEqual(0f, m.Uvs[q + 3].y, 1e-6f);
                columns += Mathf.RoundToInt(wide);
            }
            Assert.AreEqual(Mathf.RoundToInt(23 * 0.5f * 32f), columns, 1, "every texel column along the brow once");

            // A wall whose face is drawn sideways keeps the strip along its brow: turned a quarter round, its level
            // soil and rock would stand as upright stripes.
            CliffWallColumns east = CliffWallSurface.Unsliced(SlantWall(24, new Vector2(0.13f, -0.5f), new Vector2(3.5f, 0f), 0.5f));
            CliffWallMeshData e = CliffWallSurface.TurfLipMesh(east, StripS, inland, face, 0f, 12f, (u, t) => 0f, 1f,
                                                               Vector3.zero, columned: true, stripTexels: strip, lineRow: lineRow);
            Assert.AreEqual(24 * 2, e.Verts.Length, "a wall drawn sideways keeps the rigid strip");
            Assert.IsTrue(CliffWallSurface.ColumnsSuit(new[] { Vector2.down, Vector2.down, Vector2.right }, 0.5f));
            Assert.IsFalse(CliffWallSurface.ColumnsSuit(new[] { Vector2.right, Vector2.right, Vector2.right, Vector2.down }, 0.5f));
        }

        [Test]
        public void ColumnsOnAShortFace_CutTheStrip_AndOffTheScreenGridTheLipIsLaidAsItWas()
        {
            var strip = new Vector2Int(2048, 96);
            const int lineRow = 10;
            float inland = lineRow / 32f, face = (strip.y - lineRow) / 32f;
            CliffWallColumns columns = CliffWallSurface.Unsliced(Wall(8, 0.5f));
            CliffWallMeshData m = CliffWallSurface.TurfLipMesh(columns, StripS, inland, face, 0f, 12f, (u, t) => 0f, 1f,
                                                               Vector3.zero, columned: true, stripTexels: strip, lineRow: lineRow);
            AssertOnTheTexelGrid(m, "short face");
            for (int q = 0; q < m.Verts.Length; q += 4)
            {
                float tall = (m.Verts[q].y - m.Verts[q + 3].y) * 32f;
                Assert.Less(tall, strip.y - 8, "the face is short: the strip must be too");
                Assert.AreEqual(tall / strip.y, 1f - m.Uvs[q + 3].y, 1e-5f, "a cut strip keeps its texel size");
            }
            CliffWallMeshData rigid = CliffWallSurface.TurfLipMesh(columns, StripS, inland, face, 0f, 12f, (u, t) => 0f, 1f, Vector3.zero);
            Assert.AreEqual(8 * 2, rigid.Verts.Length, "unasked, the lip is the rigid strip it always was");
        }

        [Test]
        public void ANeighboursLip_LaidPastTheJoin_KeepsItsOwnPixels()
        {
            CliffWallMeshData Lip(int stations) => CliffWallSurface.TurfLipMesh(
                CliffWallSurface.Unsliced(Wall(stations, 6f)), StripS, Inland, Face, 0f, 12f, (u, t) => 0f, 1f, Vector3.zero,
                columned: true, stripTexels: new Vector2Int(2048, 96), lineRow: 10);
            CliffWallMeshData own = Lip(4), next = Lip(3);
            int verts = own.Verts.Length, tris = own.Tris.Length;
            CliffWallMeshData both = CliffWallSurface.JoinLips(own, new System.Collections.Generic.List<CliffWallMeshData> { next });
            Assert.Greater(next.Verts.Length, 0);
            Assert.AreEqual(verts + next.Verts.Length, both.Verts.Length);
            Assert.AreEqual(both.Verts.Length, both.Uvs.Length);
            Assert.AreEqual(both.Verts.Length, both.Colors.Length);
            Assert.AreEqual(tris + next.Tris.Length, both.Tris.Length);
            for (int i = 0; i < next.Tris.Length; i++)
            {
                Assert.AreEqual(next.Verts[next.Tris[i]], both.Verts[both.Tris[tris + i]], "it moved");
                Assert.AreEqual(next.Uvs[next.Tris[i]], both.Uvs[both.Tris[tris + i]], "it draws other pixels");
            }
        }

        [Test]
        public void StPeters_LaysItsScreenGridWallLipsInColumns()
        {
            CliffFaceMixDef mix = CliffFaceMixDef.ForScene("StPeters");
            Assert.IsNotNull(mix);
            Assert.IsTrue(mix.ColumnTurfLips, "a wall on the screen grid hangs its lip in columns (no mixels)");
        }
    }
}
