using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The redrawn banks, steps, ledges and lips of St Peters: the list is whole, lies on the ground's own grid,
    /// leaves no gap in a lip, and opens at every way up.</summary>
    public sealed class ShoreBanksTests
    {
        static ShoreBanksDef Def() => AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(StPetersLayerRefresh.ShoreBanksPath);
        static CliffFaceMixDef Mix() => AssetDatabase.LoadAssetAtPath<CliffFaceMixDef>("Assets/_Project/Data/Resources/CliffFaceMixes/CliffFaceMix_StPeters.asset");

        [Test]
        public void TheList_NamesOnlyWhatItCanDraw()
        {
            ShoreBanksDef def = Def();
            Assert.IsNotNull(def, StPetersLayerRefresh.ShoreBanksPath + " did not import");
            Assert.IsNotNull(def.FaceMaterial); Assert.IsNotNull(def.LipMaterial);
            Assert.IsNotNull(def.RedPalette); Assert.IsNotNull(def.TanPalette);
            ShoreBanksDef.Rows rows = def.Read();
            Assert.Greater(rows.pieces.Length, 90); Assert.Greater(rows.lips.Length, 30); Assert.Greater(rows.blocks.Length, 20);
            Assert.AreEqual(rows.pieces.Length, rows.pieces.Select(p => p.id).Distinct().Count(), "a piece is listed twice");
            foreach (ShoreBanksDef.Page page in def.Pages) Assert.IsTrue(page.IsWhole, "a page lacks one of its four maps");
            foreach (ShoreBanksDef.PieceRow p in rows.pieces)
            {
                Assert.That(p.page, Is.InRange(0, def.Pages.Length - 1), p.id);
                Texture2D map = def.Pages[p.page].Index;
                Assert.LessOrEqual(p.box[0] + p.box[2], map.width, p.id);
                Assert.LessOrEqual(p.box[1] + p.box[3], map.height, p.id + ": the page came in smaller than it was drawn");
            }
            foreach (ShoreBanksDef.LipRow l in rows.lips)
            {
                Assert.IsTrue(def.TryStrip(l.strip, out ShoreBanksDef.Strip s), l.id + " names a strip that is not there");
                Assert.AreEqual(s.Texels, new Vector2Int(s.Art.width, s.Art.height), s.Name);
            }
        }

        /// <summary>A stone's texels all carry their own colour, which no sun reaches, so it must be told apart to darken
        /// after sunset. A bank must not be: its rock already steps down and its grass goes with the ground.</summary>
        [Test]
        public void ALooseStone_AndNothingElse_IsToldToTheShaderAsOne()
        {
            ShoreBanksDef def = Def();
            var index = def.Pages.Select(p =>
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(p.Index)));
                return t;
            }).ToArray();
            int stones = 0;
            foreach (ShoreBanksDef.PieceRow p in def.Read().pieces.Where(p => !p.ground))
            {
                Texture2D t = index[p.page];
                var texels = t.GetPixels(p.box[0], t.height - p.box[1] - p.box[3], p.box[2], p.box[3]).Where(c => c.a > .5f).ToArray();
                Assert.IsNotEmpty(texels, p.id);
                bool ownColour = texels.All(c => c.b > .25f && c.b < .75f);
                Assert.AreEqual(ownColour, p.IsLooseStone, p.id + ": its picture and its kind disagree");
                Assert.AreEqual(ownColour ? 2f : 1f, ShoreBanksSurface.EdgeOf(Mix(), p).z, p.id);
                if (ownColour) stones++;
            }
            foreach (Texture2D t in index) Object.DestroyImmediate(t);
            Assert.Greater(stones, 10);
        }

        [Test]
        public void EveryPiece_LiesOnTheGroundsGrid()
        {
            foreach (ShoreBanksDef.PieceRow p in Def().Read().pieces)
            {
                Rect r = ShoreBanksMath.PieceRect(p);
                foreach (float v in new[] { r.xMin, r.yMin, r.xMax, r.yMax })
                    Assert.AreEqual(Mathf.Round(v * 32f), v * 32f, 1e-2f, p.id);
                // A way up a bank that falls away ends a little above its foot: the path under it is the ground's own.
                // 0.75 m is one tread and its riser as drawn (24 texels): the last tread is painted by the ground, so
                // the picture may stop one tread short of the foot point and never two.
                // Any other piece may stop fifteen centimetres short: a bank on a bending run is cut along the run's own foot,
                // which can lie up to eight texels above the one foot point the piece is named by.
                Assert.That(p.y, Is.InRange(r.yMin - (p.kind == "steps" ? 0.75f : 0.15f), r.yMax), p.id + ": the foot point lies outside its own picture");
                Assert.AreEqual(p.footElevation, ShoreBanksMath.ElevationAt(p, p.foot[1]), 1e-3f, p.id);
            }
        }

        [Test]
        public void APiecesStrips_CoverItOnce_AndFollowItsFoot()
        {
            int stepped = 0, moving = 0;
            ShoreBanksDef def = Def();
            foreach (ShoreBanksDef.PieceRow p in def.Read().pieces)
            {
                List<Vector3Int> strips = ShoreBanksMath.Strips(p);
                Assert.AreEqual(0, strips[0].x, p.id); Assert.AreEqual(p.box[2], strips[strips.Count - 1].y, p.id);
                for (int i = 1; i < strips.Count; i++) Assert.AreEqual(strips[i - 1].y, strips[i].x, p.id + ": a gap or an overlap between two strips");
                if (strips.Count > 1) stepped++;
                if (p.frames == null || p.frames.Length == 0) continue;
                moving++;
                Assert.AreEqual(0, p.frames.Length % 3, p.id);
                Assert.GreaterOrEqual(p.frames.Length, 6, p.id + ": falling water needs more than one picture");
                for (int f = 0; f < p.frames.Length; f += 3)
                {
                    Texture2D map = def.Pages[p.frames[f]].Index;
                    Assert.LessOrEqual(p.frames[f + 1] + p.box[2], map.width, p.id); Assert.LessOrEqual(p.frames[f + 2] + p.box[3], map.height, p.id);
                }
            }
            Assert.Greater(stepped, 10, "no bank bends"); Assert.AreEqual(1, moving, "Heath Brook falls over its bank; Gap Brook runs out over the open beach");
        }

        [Test]
        public void ALip_HasNoGap_AndNoColumnTwice()
        {
            ShoreBanksDef def = Def();
            foreach (ShoreBanksDef.LipRow l in def.Read().lips)
            {
                def.TryStrip(l.strip, out ShoreBanksDef.Strip s);
                List<ShoreBanksMath.LipPart> fringe = ShoreBanksMath.LipParts(l, s.Texels.y, s.LineRow).Where(p => p.Out0 <= 0).ToList();
                Assert.IsNotEmpty(fringe, l.id);
                for (int i = 1; i < fringe.Count; i++)
                {
                    Assert.AreEqual(fringe[i - 1].U1, fringe[i].U0, l.id + " is broken mid run");
                    Assert.LessOrEqual(Mathf.Abs(fringe[i].At - fringe[i - 1].At), 16, l.id + " jumps half a metre in one texel");
                }
            }
        }

        [Test]
        public void AThinEnd_KeepsItsFringe_AndLosesOnlyWholeRows()
        {
            var lip = new ShoreBanksDef.LipRow { faces = "up", thinFrom = 1f, thinTo = 0f, line = new[] { new Vector2(0f, 2f), new Vector2(4f, 2f) } };
            List<ShoreBanksMath.LipPart> parts = ShoreBanksMath.LipParts(lip, 96, 26);
            int RowsAt(int u) => parts.Where(p => p.U0 <= u && p.U1 > u).Sum(p => p.V1 - p.V0);
            Assert.AreEqual(96, RowsAt(127), "the whole lip lies past its thin end");
            Assert.Less(RowsAt(0), 40); Assert.Greater(RowsAt(0), 0);
            for (int u = 1; u < 128; u++) Assert.GreaterOrEqual(RowsAt(u), RowsAt(u - 1), "the end does not come down in one direction");
        }

        [Test]
        public void NobodyIsShutOut_AtAPieceThatLiesOnTheGround()
        {
            ShoreBanksDef.Rows rows = Def().Read();
            foreach (ShoreBanksDef.PieceRow way in rows.pieces.Where(p => p.ground))
            {
                Rect r = ShoreBanksMath.PieceRect(way);
                for (float y = r.yMin + .1f; y < r.yMax; y += .25f)
                    foreach (ShoreBanksDef.BlockRow b in rows.blocks)
                        foreach (Vector2[] q in ShoreBanksMath.BlockQuads(b))
                            Assert.IsFalse(Inside(q, new Vector2(way.x, y)), $"{way.id} is shut at {way.x}, {y} by {b.group}");
            }
        }

        [Test]
        public void TheWallsStop_WhereTheListSaysAPieceStands()
        {
            ShoreBanksDef def = Def();
            Vector2[] want = def.Read().wallStops.Where(s => def.IsLaid(s.group)).Select(s => new Vector2(s.x, s.y)).ToArray();
            CollectionAssert.AreEquivalent(want, Mix().WallStops);
        }

        /// <summary>The calm water mirrors rock that stands at the sea, and no bank on dry ground: those showed in the water as
        /// blocks with ruled edges.</summary>
        [Test]
        public void OnlyRockAtTheSea_ShowsInTheCalmWater()
        {
            ShoreBanksDef.Rows rows = Def().Read();
            int shown = 0, dry = 0;
            foreach (ShoreBanksDef.PieceRow p in rows.pieces)
            {
                Assert.LessOrEqual(p.mirrorFrom, p.mirrorTo, p.id);
                bool mirrored = p.mirrorTo > p.mirrorFrom;
                if (p.ground || p.footElevation >= 1.2f) Assert.IsFalse(mirrored, $"{p.id} stands on dry ground");
                if (mirrored) shown++; else dry++;
            }
            Assert.Greater(shown, 0, "no rock is mirrored");
            Assert.Greater(dry, 0, "every piece is mirrored");
        }

        [Test]
        public void TheSceneStep_AddsOneObject_AndASecondRunChangesNothing()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            string after = StPetersLayerRefresh.PlanShoreBanks(text).ApplyTo(text);
            Assert.IsTrue(StPetersLayerRefresh.PlanShoreBanks(after).IsEmpty);
            StringAssert.Contains("m_Name: " + StPetersLayerRefresh.ShoreBanksRootName, after);
        }

        static bool Inside(Vector2[] q, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
                if (q[i].y > p.y != q[j].y > p.y && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) inside = !inside;
            return inside;
        }
    }

    /// <summary>Where the two rocks meet, and where a wall stops against another piece.</summary>
    public sealed class CliffSkinLineTests
    {
        [Test]
        public void TheLineWeight_IsHalfExactlyWhereTheSkinChanges()
        {
            int sides = 0;
            for (int i = 0; i < 4000; i++)
            {
                var p = new Vector2(i * .05f, -60f + Mathf.Sin(i * .01f) * 4f);
                float line = CliffFaceMixMath.LineWeight(p, .5f, 10f, 1.5f, 6);
                Assert.That(line, Is.InRange(0f, 1f));
                if (Mathf.Abs(line - .5f) < 1e-3f) continue;
                Assert.AreEqual(CliffFaceMixMath.VariantWeight(p, .5f, 10f, 0f, 6) > .5f, line > .5f, $"at {p}");
                sides++;
            }
            Assert.Greater(sides, 3000);
        }

        [Test]
        public void AStop_IsFoundOnTheOpenEnd_AndEveryChunkAgrees()
        {
            var brows = new List<Vector2[]>
            {
                new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 0) },
                new[] { new Vector2(2, 0), new Vector2(3, 0), new Vector2(4, 0) },
            };
            var stops = new[] { new Vector2(3.5f, .1f) };
            CliffWallGeometry.RunStops a = CliffWallGeometry.StopsOf(brows, 0, stops), b = CliffWallGeometry.StopsOf(brows, 1, stops);
            Assert.AreEqual(.5f, a.FromEnd, 1e-3f); Assert.AreEqual(.5f, b.FromEnd, 1e-3f);
            Assert.AreEqual(2f, a.EndDistance, 1e-3f); Assert.AreEqual(0f, b.EndDistance, 1e-3f);
            Assert.IsTrue(float.IsNaN(CliffWallGeometry.StopsOf(brows, 0, new Vector2[0]).FromEnd));
            Assert.IsTrue(float.IsNaN(CliffWallGeometry.StopsOf(brows, 0, new[] { new Vector2(3.5f, 2f) }).FromEnd));
        }
    }
}