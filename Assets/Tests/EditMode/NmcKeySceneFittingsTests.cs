#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Step = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Step 21's fittings: the creek's placed key scenes carry the lamps, window spills, decks and footprints
    /// their bakes and records give, each through <see cref="KeySceneFittingsDef"/>, and the pure helpers behind them.</summary>
    public class NmcKeySceneFittingsTests
    {
        static string Text => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        // ---- pure helpers ------------------------------------------------------------------------------------------------

        static bool[] Mask(int w, int h, params RectInt[] lit)
        {
            var m = new bool[w * h];
            foreach (RectInt r in lit)
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++) m[y * w + x] = true;
            return m;
        }

        [Test]
        public void Clusters_FarBlobsAreTwo_NearBlobsJoin_GlintsDrop_AndTheCapMerges()
        {
            bool[] m = Mask(100, 40, new RectInt(5, 5, 6, 6), new RectInt(13, 5, 6, 6), new RectInt(80, 20, 6, 6), new RectInt(50, 35, 1, 1));
            List<WindowSpillSites.GlowCluster> c = WindowSpillSites.Clusters(m, 100, 40, cellPixels: 4, minPixels: 4, maxClusters: 5);
            Assert.That(c.Count, Is.EqualTo(2), "the two near panes are one window, the far one another, the glint nothing");
            Assert.That(c[0].Pixels, Is.EqualTo(72));
            Assert.That(c[0].X, Is.EqualTo(11.5f).Within(0.01f));
            Assert.That(c[1].X, Is.EqualTo(82.5f).Within(0.01f));
            List<WindowSpillSites.GlowCluster> one = WindowSpillSites.Clusters(m, 100, 40, cellPixels: 4, minPixels: 4, maxClusters: 1);
            Assert.That(one.Count, Is.EqualTo(1));
            Assert.That(one[0].Pixels, Is.EqualTo(108));
        }

        [Test]
        public void FootRow_IsTheLowestDrawnPixelBelowTheGlass()
        {
            bool[] m = Mask(10, 10, new RectInt(2, 3, 4, 6));
            Assert.That(WindowSpillSites.FootRow(m, 10, 3, 8), Is.EqualTo(3));
            Assert.That(WindowSpillSites.FootRow(m, 10, 8, 8), Is.EqualTo(-1));
        }

        [Test]
        public void WallFoot_IsTheNearestFrontFaceBelowTheGlass_NeverABackEdge()
        {
            // A house body, a terrace in front of its middle, a garage to the east (the creek houses' blocks).
            var walls = new List<Vector2[]>
            {
                new[] { new Vector2(-7f, -4.5f), new Vector2(7f, -4.5f), new Vector2(7f, 4.5f), new Vector2(-7f, 4.5f) },
                new[] { new Vector2(-2.8f, -5.8f), new Vector2(2.8f, -5.8f), new Vector2(2.8f, -1.5f), new Vector2(-2.8f, -1.5f) },
            };
            Assert.That(WindowSpillSites.WallFootMetres(walls, -5f, 2f), Is.EqualTo(-4.5f).Within(1e-4f), "a main-floor window: the body's front");
            Assert.That(WindowSpillSites.WallFootMetres(walls, 0f, 2f), Is.EqualTo(-4.5f).Within(1e-4f), "the nearer front under the doors");
            Assert.That(WindowSpillSites.WallFootMetres(walls, 0f, -5f), Is.EqualTo(-5.8f).Within(1e-4f), "a walkout window: the terrace's front");
            Assert.That(WindowSpillSites.WallFootMetres(walls, -5f, -5f), Is.Null, "no wall under a window below the body's front");
            Assert.That(WindowSpillSites.WallFootMetres(walls, 9f, 2f), Is.Null, "no block under it");
            Assert.That(WindowSpillSites.WallFootMetres(null, 0f, 2f), Is.Null);
        }

        [Test]
        public void ClearOfLamps_DropsASpillOnALampsGround_AndZeroKeepsThemAll()
        {
            var sites = new List<WindowSpillSites.GlowSite>
            {
                new WindowSpillSites.GlowSite { Foot = new Vector2(0f, -2.3f) }, new WindowSpillSites.GlowSite { Foot = new Vector2(-6f, -2f) },
            };
            var lamps = new List<Vector2> { new Vector2(-2f, -3.4f), new Vector2(2f, -3.4f) };
            List<WindowSpillSites.GlowSite> kept = WindowSpillSites.ClearOfLamps(sites, lamps, 2.5f);
            Assert.That(kept.Count, Is.EqualTo(1));
            Assert.That(kept[0].Foot.x, Is.EqualTo(-6f));
            Assert.That(WindowSpillSites.ClearOfLamps(sites, lamps, 0f).Count, Is.EqualTo(2));
            Assert.That(WindowSpillSites.ClearOfLamps(sites, new List<Vector2>(), 2.5f).Count, Is.EqualTo(2));
        }

        [Test]
        public void NightGlass_WithNoClock_ShowsTheGlassLit()
        {
            var go = new GameObject("glass");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.enabled = false;
                var glass = go.AddComponent<NightGlass>();
                glass.Bind(sr);
                Assert.That(glass.IsLit, Is.True);
                Assert.That(sr.enabled, Is.True);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AFootprint_TurnsWithTheFacing()
        {
            Vector2[] east = Step.FootprintWall(4f, 2f, 6);
            Assert.That(east.Max(p => p.x), Is.EqualTo(2f).Within(1e-4f), "hitch east: the body runs east-west");
            Assert.That(east.Max(p => p.y), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void ADeck_IsARectangleSquareToTheWorld_AndRefusedOnADiagonal()
        {
            var run = Step.DeckStrip.Run(new Vector2(-3.5f, 0f), new Vector2(3.5f, 0f), 1.5f, 2.8f);
            Rect? r = run.Turned(2).RectAt(new Vector2(10f, 20f), 0.001f);
            Assert.That(r.HasValue, Is.True);
            Assert.That(r.Value.width, Is.EqualTo(1.5f).Within(1e-3f));
            Assert.That(r.Value.height, Is.EqualTo(7f).Within(1e-3f));
            Assert.That(r.Value.center.x, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(run.Turned(1).RectAt(Vector2.zero, 0.001f).HasValue, Is.False);
        }

        // ---- the record and the plan ---------------------------------------------------------------------------------------

        [Test]
        public void TheFittingsRecord_NamesOnlyRealPresets()
        {
            KeySceneFittingsDef f = Step.Fittings();
            Assert.That(f.Id, Is.EqualTo("fittings.nmc_key_scenes"));
            foreach (var look in f.LampLooks)
                Assert.That(System.Enum.TryParse(look.Preset, out LightPresets.Kind _), Is.True, look.Colour + " " + look.Preset);
            Assert.That(System.Enum.TryParse(f.WindowGlowPreset, out LightPresets.Kind _), Is.True);
        }

        [Test]
        public void EveryPlacedLight_HasALook_AndTheSceneHoldsOneLampForEach()
        {
            KeySceneFittingsDef f = Step.Fittings();
            SceneYaml scene = SceneYaml.Parse(Text);
            int total = 0;
            foreach (Step.ScenePlan plan in Step.PlanScenes())
            {
                int lit = 0;
                foreach (var (row, art) in plan.Placed)
                    foreach (Step.PieceLight l in art.Lights)
                    {
                        if (f.UnlitWhen.Contains(l.When)) continue;
                        Assert.That(f.LitWhen, Does.Contain(l.When), row.Id);
                        Assert.That(f.LookFor(l.Colour), Is.Not.Null, row.Id + " " + l.Colour);
                        lit++;
                    }
                Doc root = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == plan.RootName);
                HashSet<long> under = scene.SubtreeOf(root.FileId);
                int lamps = scene.Docs.Count(d => d.ClassId == 1 && under.Contains(d.FileId) && (d.Field("m_Name") ?? "").StartsWith("lamp_"));
                Assert.That(lamps, Is.EqualTo(lit), plan.Scene.Id);
                total += lit;
            }
            Assert.That(total, Is.GreaterThan(0), "the creek's key scenes carry no lamps");
        }

        [Test]
        public void TheCampgroundsLamps_AreTheRecordsAndTheSidecars()
        {
            Step.ScenePlan camp = Step.PlanScenes().Single(p => p.Scene.Id == "keyscene.nmc_campground");
            int lights = camp.Placed.Sum(p => p.art.Lights.Count);
            Assert.That(lights, Is.GreaterThanOrEqualTo(camp.Scene.Lights.Count(l => camp.Placed.Any(p => p.row.Id == l.PieceId))),
                "a placed row's record light was dropped");
        }

        [Test]
        public void EveryLitOverlay_GivesAWindowSpill()
        {
            KeySceneFittingsDef f = Step.Fittings();
            int overlays = 0;
            foreach (Step.ScenePlan plan in Step.PlanScenes())
                foreach (var (row, art) in plan.Placed)
                {
                    if (art.GlowPath == null) continue;
                    overlays++;
                    List<WindowSpillSites.GlowSite> sites = Step.GlowSites(art.GlowPath, art.Sprite, f, row.Id);
                    Assert.That(sites.Count, Is.InRange(1, f.MaxGlowsPerPiece), row.Id + " " + art.GlowPath);
                    foreach (WindowSpillSites.GlowSite s in sites) Assert.That(s.Rise, Is.GreaterThanOrEqualTo(0f), row.Id);
                }
            Assert.That(overlays, Is.GreaterThan(0), "no placed row has a lit-window overlay");
        }

        [Test]
        public void EveryLitOverlay_IsLitGlassOverTheNight_HiddenInTheSceneFile()
        {
            Assert.That(Step.Fittings().PlaceLitGlass, Is.True);
            SceneYaml scene = SceneYaml.Parse(Text);
            int glass = 0;
            foreach (Step.ScenePlan plan in Step.PlanScenes())
                foreach (var (row, art) in plan.Placed)
                {
                    if (art.Glow == null) continue;
                    Doc piece = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == row.Id);
                    HashSet<long> under = scene.SubtreeOf(piece.FileId);
                    Doc go = scene.Docs.SingleOrDefault(d => d.ClassId == 1 && under.Contains(d.FileId) && d.Field("m_Name") == Step.LitGlassName);
                    Assert.That(go, Is.Not.Null, row.Id + " has no lit glass");
                    Doc sr = scene.Docs.Single(d => d.ClassId == 212 && d.Text.Contains("m_GameObject: {fileID: " + go.FileId + "}"));
                    Assert.That(sr.Field("m_Enabled"), Is.EqualTo("0"), row.Id + ": the scene file shows the day");
                    Assert.That(sr.Field("m_SortingOrder"), Is.EqualTo(SceneLight.MaxSortingOrder.ToString()), row.Id + ": over the darkness");
                    Assert.That(scene.Docs.Any(d => d.ClassId == 114 && d.Text.Contains("m_GameObject: {fileID: " + go.FileId + "}")
                        && d.Text.Contains("_glass: {fileID: " + sr.FileId + "}")), Is.True, row.Id + ": no NightGlass drives it");
                    glass++;
                }
            Assert.That(glass, Is.GreaterThan(0), "no placed row draws lit glass");
        }

        [Test]
        public void TheCreekDocks_AreStoodOn_AndTheCampersBlock()
        {
            Step.ScenePlan creek = Step.PlanScenes().Single(p => p.Scene.Id == "keyscene.nmc_north_creek");
            var docks = creek.Placed.Where(p => p.row.Piece == "creekDock").ToList();
            Assert.That(docks.Count, Is.GreaterThan(0));
            foreach (var (row, art) in docks)
            {
                Assert.That(art.Deck, Is.Not.Null, row.Id);
                Assert.That(art.Deck.RectAt(row.At, 0.001f).HasValue, Is.True, row.Id);
            }
            Step.ScenePlan camp = Step.PlanScenes().Single(p => p.Scene.Id == "keyscene.nmc_campground");
            var campers = camp.Placed.Where(p => p.row.Piece == "CamperIso").ToList();
            Assert.That(campers.Count, Is.GreaterThan(0));
            foreach (var (row, art) in campers) Assert.That(art.Walls.Count, Is.GreaterThan(0), row.Id);
        }

        [Test]
        public void ShoreLaneLotSix_StaysEmpty()
        {
            Step.ScenePlan lane = Step.PlanScenes().Single(p => p.Scene.Id == "keyscene.nmc_shore_lane");
            Assert.That(lane.Placed.Select(p => p.row.Id), Has.No.Member("structure.nmc_shore_lane_6"));
        }
    }
}
#endif
