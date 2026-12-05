using System.Collections.Generic;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The turf lip on a bank with no cliff wall is laid in upright columns of whole ground texels, so it
    /// cannot shear or scale a texel wherever the brow runs. CI has no graphics device; these pin the arithmetic.</summary>
    public sealed class ShoreBrowLipMathTests
    {
        const float T = ShoreBrowLipMath.TexelsPerMetre;
        static readonly ShoreBrowLip Lip = new ShoreBrowLip(4f, 0.5f, 2f, 0.15f, 0.4f, 0.75f, 0.75f);
        static readonly CliffJag Jag = new CliffJag(0.8f, 0.6f, new Vector3(2.5f, 0.75f, 0.25f),
                                                    new Vector3(0.55f, 0.4f, 0.25f), 1f, 6, Vector2.zero, Vector4.zero);

        static ShoreLineDerivation.Segment Brow(Vector2 a, Vector2 b, Vector2 seaward) =>
            new ShoreLineDerivation.Segment(a, b, seaward, 0f, 1f);

        // Turf above a sloping edge, bare below it.
        static float Edge(float x) => 3f + 0.2f * x;
        static float Turf(Vector2 p) => p.y > Edge(p.x) ? 1f : 0f;

        [Test]
        public void TheEdge_IsWhereTheTurfEndsGoingDownTheScreen()
        {
            Assert.IsTrue(ShoreBrowLipMath.EdgeBelow(Turf, 5f, 5f, 4f, out float edge));
            Assert.AreEqual(Edge(5f), edge, 0.01f);
            Assert.IsFalse(ShoreBrowLipMath.EdgeBelow(p => 1f, 5f, 5f, 4f, out _), "all turf has no edge");
            Assert.IsFalse(ShoreBrowLipMath.EdgeBelow(Turf, 5f, 20f, 4f, out _), "an edge out of reach is not found");
            // Bare above and turf below is the far side of a patch, not a brow.
            Assert.IsFalse(ShoreBrowLipMath.EdgeBelow(p => p.y < 5f ? 1f : 0f, 5f, 5f, 4f, out _));
        }

        [Test]
        public void ABankFacingDownTheScreen_HangsOneColumnATexel_OnWholeRows_InsideTheTurf()
        {
            var brows = new[] { Brow(new Vector2(0f, 4f), new Vector2(10f, 6f), new Vector2(0.2f, -0.98f)) };
            List<ShoreBrowLipMath.Column[]> runs = ShoreBrowLipMath.Runs(brows, Turf, Lip, Jag);
            Assert.AreEqual(1, runs.Count);
            ShoreBrowLipMath.Column[] run = runs[0];
            Assert.Greater(run.Length, 8f * T, "most of ten metres of bank keeps its columns");
            var rows = new HashSet<int>();
            for (int i = 0; i < run.Length; i++)
            {
                if (i > 0) Assert.Greater(run[i].X, run[i - 1].X, "columns run left to right, one a texel at most");
                float edge = Edge((run[i].X + 0.5f) / T);
                float line = run[i].Row / T;
                Assert.GreaterOrEqual(line, edge + Lip.InsetMetres - 1.5f / T, "the line is never outside the turf");
                Assert.LessOrEqual(line, edge + Lip.InsetMetres + Lip.JagMetres + 1.5f / T, "the jag bites no further than its reach");
                rows.Add(run[i].Row - Mathf.RoundToInt((edge + Lip.InsetMetres) * T));
            }
            Assert.Greater(rows.Count, 3, "the line is jagged, not the edge redrawn");
            // The same bank is the same lip: no randomness.
            ShoreBrowLipMath.Column[] again = ShoreBrowLipMath.Runs(brows, Turf, Lip, Jag)[0];
            Assert.AreEqual(run.Length, again.Length);
            for (int i = 0; i < run.Length; i++) { Assert.AreEqual(run[i].X, again[i].X); Assert.AreEqual(run[i].Row, again[i].Row); }
        }

        [Test]
        public void ABankFacingAcrossTheScreenOrAway_OrAShortScrap_HangsNothing()
        {
            Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { Brow(new Vector2(5f, 0f), new Vector2(5f, 10f), new Vector2(0.95f, -0.3f)) }, p => p.x < 5f ? 1f : 0f, Lip, Jag).Count,
                "a bank facing across the screen cannot be crossed by upright columns");
            Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { Brow(new Vector2(0f, 5f), new Vector2(10f, 5f), new Vector2(0f, 1f)) }, p => p.y < 5f ? 1f : 0f, Lip, Jag).Count,
                "a bank facing away hangs no lip down the screen");
            Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { Brow(new Vector2(0f, 3f), new Vector2(1f, 3.2f), new Vector2(0f, -1f)) }, Turf, Lip, Jag).Count,
                "a scrap shorter than the minimum run is dropped");
            Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { Brow(new Vector2(0f, 4f), new Vector2(10f, 6f), new Vector2(0f, -1f)) }, Turf, default, Jag).Count,
                "a region with no reach hangs no lip");
        }

        [Test]
        public void EveryFacingsFrame_IsAQuarterTurnOrAMirror_AndHangsItsFaceDown()
        {
            var p = new Vector2(3.25f, -7.5f);
            foreach (ShoreBrowLipMath.Facing f in new[] { ShoreBrowLipMath.Facing.Down, ShoreBrowLipMath.Facing.Up,
                                                          ShoreBrowLipMath.Facing.Right, ShoreBrowLipMath.Facing.Left })
            {
                Vector2 back = ShoreBrowLipMath.FromFrame(f, ShoreBrowLipMath.ToFrame(f, p));
                Assert.AreEqual(p.x, back.x, 1e-6f, f + " round trip");
                Assert.AreEqual(p.y, back.y, 1e-6f, f + " round trip");
                Assert.AreEqual(p.magnitude, ShoreBrowLipMath.ToFrame(f, p).magnitude, 1e-5f, f + " keeps lengths");
            }
            Assert.AreEqual(ShoreBrowLipMath.Facing.Down, ShoreBrowLipMath.FacingOf(new Vector2(0.2f, -0.98f), 0.5f));
            Assert.AreEqual(ShoreBrowLipMath.Facing.Up, ShoreBrowLipMath.FacingOf(new Vector2(0f, 1f), 0.5f));
            Assert.AreEqual(ShoreBrowLipMath.Facing.Right, ShoreBrowLipMath.FacingOf(new Vector2(0.95f, -0.3f), 0.5f));
            Assert.AreEqual(ShoreBrowLipMath.Facing.Left, ShoreBrowLipMath.FacingOf(new Vector2(-0.95f, 0.3f), 0.5f));
            // Each facing's seaward lands pointing down its frame, so it is laid like the lip a bank always had.
            Assert.Less(ShoreBrowLipMath.ToFrame(ShoreBrowLipMath.Facing.Up, Vector2.up).y, -0.99f);
            Assert.Less(ShoreBrowLipMath.ToFrame(ShoreBrowLipMath.Facing.Right, Vector2.right).y, -0.99f);
            Assert.Less(ShoreBrowLipMath.ToFrame(ShoreBrowLipMath.Facing.Left, Vector2.left).y, -0.99f);
        }

        [Test]
        public void BanksFacingAwayOrAcross_HangTheirOwnLip_OnTheTexelGrid_InsideTheTurf()
        {
            // Turf below a line facing away (up the screen), and turf left of a line facing right.
            float Away(Vector2 p) => p.y < 5f ? 1f : 0f;
            float Across(Vector2 p) => p.x < 5f ? 1f : 0f;
            float Leftward(Vector2 p) => p.x > 5f ? 1f : 0f;
            var cases = new (ShoreBrowLipMath.Facing f, ShoreLineDerivation.Segment b, System.Func<Vector2, float> turf)[]
            {
                (ShoreBrowLipMath.Facing.Up, Brow(new Vector2(0f, 5f), new Vector2(10f, 5f), Vector2.up), Away),
                (ShoreBrowLipMath.Facing.Right, Brow(new Vector2(5f, 0f), new Vector2(5f, 10f), Vector2.right), Across),
                (ShoreBrowLipMath.Facing.Left, Brow(new Vector2(5f, 0f), new Vector2(5f, 10f), Vector2.left), Leftward),
            };
            foreach (var c in cases)
            {
                Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { c.b }, c.turf, Lip, Jag, ShoreBrowLipMath.Facing.Down).Count,
                    c.f + ": the down lip never takes it");
                List<ShoreBrowLipMath.Column[]> runs = ShoreBrowLipMath.Runs(new[] { c.b }, c.turf, Lip, Jag, c.f);
                Assert.AreEqual(1, runs.Count, c.f + " hangs one run");
                Assert.Greater(runs[0].Length, 8f * T, c.f + ": most of ten metres keeps its columns");
                foreach (ShoreBrowLipMath.Column col in runs[0])
                {
                    // The line is inside the turf, by the inset and at most the jag's reach more.
                    Vector2 w = ShoreBrowLipMath.FromFrame(c.f, new Vector2((col.X + 0.5f) / T, col.Row / T));
                    float inside = c.f == ShoreBrowLipMath.Facing.Up ? 5f - w.y : c.f == ShoreBrowLipMath.Facing.Right ? 5f - w.x : w.x - 5f;
                    Assert.GreaterOrEqual(inside, Lip.InsetMetres - 1.5f / T, c.f + ": the line is never outside the turf");
                    Assert.LessOrEqual(inside, Lip.InsetMetres + Lip.JagMetres + 1.5f / T, c.f + ": the jag bites no further than its reach");
                }
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                ShoreBrowLipMath.Mesh(runs, new Vector2Int(2048, 32), 8, Vector2.zero, verts, uvs, tris, c.f);
                Assert.Greater(verts.Count, 0);
                foreach (Vector3 v in verts)
                {
                    Assert.AreEqual(Mathf.Round(v.x * T), v.x * T, 1e-3f, c.f + ": a corner off the texel grid in x");
                    Assert.AreEqual(Mathf.Round(v.y * T), v.y * T, 1e-3f, c.f + ": a corner off the texel grid in y");
                }
                // Each quad is the strip's height deep, measured along the way the bank faces.
                Vector2 dir = c.f == ShoreBrowLipMath.Facing.Up ? Vector2.up : c.f == ShoreBrowLipMath.Facing.Right ? Vector2.right : Vector2.left;
                float deep = Vector2.Dot((Vector2)(verts[3] - verts[0]), dir) * T;
                Assert.AreEqual(32f, deep, 1e-3f, c.f + ": the strip hangs seaward, its own height, never squeezed");
            }
        }

        [Test]
        public void ACreekBankWhoseSeawardPointsIntoItsTurf_IsTurnedByTheTurf()
        {
            // The creek bed lies west of x = 4; the brow is traced 0.7 m inside the turf, its seaward toward the sea, east.
            float Creek(Vector2 p) => p.x > 4f ? 1f : 0f;
            var bank = Brow(new Vector2(4.7f, 0f), new Vector2(4.7f, 10f), new Vector2(0.92f, 0.39f));
            Assert.AreEqual(ShoreBrowLipMath.Facing.Left, ShoreBrowLipMath.LipFacing(bank, Creek, Lip));
            Assert.AreEqual(0, ShoreBrowLipMath.Runs(new[] { bank }, Creek, Lip, Jag, ShoreBrowLipMath.Facing.Right).Count);
            List<ShoreBrowLipMath.Column[]> runs = ShoreBrowLipMath.Runs(new[] { bank }, Creek, Lip, Jag, ShoreBrowLipMath.Facing.Left);
            Assert.AreEqual(1, runs.Count, "the bank hangs its lip toward its own bed");
            // A brow whose seaward faces down the screen is never turned.
            var south = Brow(new Vector2(0f, 4f), new Vector2(10f, 6f), new Vector2(0.2f, -0.98f));
            Assert.AreEqual(ShoreBrowLipMath.Facing.Down, ShoreBrowLipMath.LipFacing(south, p => 1f, Lip));
        }

        [Test]
        public void StPeters_HangsTheLipOnItsBanks_AndDrawsNoSoftTurfStrip()
        {
            CliffFaceMixDef mix = CliffFaceMixDef.ForScene("StPeters");
            Assert.IsNotNull(mix);
            Assert.IsTrue(ShoreBrowLip.From(mix).On, "the region's banks hang a lip");
            Assert.IsNotNull(mix.ShoreBrowMaterial, "the lip needs the cliff face's material");
            Assert.IsNotNull(mix.TurfLip);
            Assert.IsNotNull(mix.ShoreBrowEdgeTurfLip, "banks facing across the screen or away hang a lip too");
            Assert.AreNotSame(mix.ShoreBrowTurfLip, mix.ShoreBrowEdgeTurfLip, "with no rock riser: only the turf's own edge shows");
            Assert.IsFalse(mix.ShoreBrowEdgeAcross,
                "laid a quarter turn the strip's blades lie sideways and its runs break into dashes: across-facing banks wait for their own strip");
            var lines = Resources.Load<TerrainShoreLinesDef>("TerrainShoreLines/StPetersShoreLines");
            Assert.IsNotNull(lines);
            Assert.AreEqual(TerrainShoreLinesDef.Step.Off, lines.Turf,
                "the soft strip is drawn at its own scale; the lip replaces it here");
        }

        [Test]
        public void TheMesh_IsQuadsOnTheTexelGrid_EachTheStripTall_AStripTexelAGroundTexel()
        {
            var brows = new[] { Brow(new Vector2(0f, 4f), new Vector2(10f, 6f), new Vector2(0.2f, -0.98f)) };
            List<ShoreBrowLipMath.Column[]> runs = ShoreBrowLipMath.Runs(brows, Turf, Lip, Jag);
            var strip = new Vector2Int(2048, 96);
            const int lineRow = 10;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            ShoreBrowLipMath.Mesh(runs, strip, lineRow, Vector2.zero, verts, uvs, tris);
            Assert.Greater(verts.Count, 0);
            Assert.AreEqual(0, verts.Count % 4);
            Assert.AreEqual(verts.Count / 4 * 6, tris.Count);
            int columns = 0;
            for (int q = 0; q < verts.Count; q += 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    Assert.AreEqual(Mathf.Round(verts[q + i].x * T), verts[q + i].x * T, 1e-3f, "a corner off the texel grid in x");
                    Assert.AreEqual(Mathf.Round(verts[q + i].y * T), verts[q + i].y * T, 1e-3f, "a corner off the texel grid in y");
                }
                float wide = (verts[q + 1].x - verts[q].x) * T, tall = (verts[q].y - verts[q + 3].y) * T;
                Assert.AreEqual(strip.y, tall, 1e-3f, "a quad is the strip's height, never squeezed");
                Assert.AreEqual(wide / strip.x, uvs[q + 1].x - uvs[q].x, 1e-5f, "a strip texel is a ground texel across");
                Assert.AreEqual(1f, uvs[q].y); Assert.AreEqual(0f, uvs[q + 3].y);
                columns += Mathf.RoundToInt(wide);
            }
            Assert.AreEqual(runs[0].Length, columns, "every column is drawn once");
            // The line row of the strip lies on the column's row.
            Assert.AreEqual((runs[0][0].Row + lineRow) / T, verts[0].y, 1e-4f);
        }
    }
}
