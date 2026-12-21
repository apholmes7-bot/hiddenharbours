using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The tavern's doorstep path (2026-12-20): a short stone landing from under the planked step down to the road,
    /// cut from the tavern street kit's own tile the way Basil's walk is, and stood by the named
    /// <see cref="StPetersLayerRefresh.TavernStreetStep"/>. It starts under the bottom tread, reaches the painted road,
    /// lies on the tavern lane's last leg to the door, is a floor nobody bumps into, and leaves the lanes and the door's
    /// junction where they were.
    /// </summary>
    public class TavernDoorstepPathTests
    {
        const string WalkName = "tavern";
        const string PieceName = "walk_tavern";
        const string SiteId = "yardsite.st_peters_tavern_walk_tavern";
        const string SplatPath = "Assets/_Project/Data/Terrain/StPetersSplatF.png";

        static StPetersTavernStreetKit.Walk Walk() =>
            StPetersTavernStreetKit.Walks.Single(w => w.Name == WalkName);

        /// <summary>The bottom of the planked step: a stride out from the threshold, where the tavern's junction
        /// stands (<see cref="StPetersTavern.Dooryard"/>).</summary>
        static Vector2 StepFoot => StPetersTavern.Dooryard;

        /// <summary>The threshold: the junction plus the stride back to the door.</summary>
        static Vector2 Threshold => StPetersTavern.Dooryard + Vector2.up * StPetersTavern.DooryardStrideMetres;

        [Test]
        public void TheLanding_IsTheStreetKitsStoneWalk_StoodByTheTavernStreetStep()
        {
            StPetersTavernStreetKit.Walk basil = StPetersTavernStreetKit.Walks.Single(w => w.Name == "basil");
            StPetersTavernStreetKit.Walk w = Walk();
            Assert.AreEqual(basil.Tile, w.Tile, "the landing is not cut from the tile Basil's walk is");

            StPetersTavernStreetBuilder.Piece p = StPetersTavernStreetBuilder.Find(PieceName);
            Assert.AreEqual(StPetersTavernStreetBuilder.PieceKind.Walk, p.Kind);
            Assert.AreEqual(WalkName, p.Key);
            Assert.AreEqual(SiteId, p.SiteId);

            IslandYardSiteDef site = StPetersLayerRefresh.PlacedTavernStreetSites().SingleOrDefault(s => s.Id == SiteId);
            Assert.IsNotNull(site, "no placed site " + SiteId);
            Assert.AreEqual(StPetersTavernStreetKit.WalkOrigin(w), site.Position, "the site is not at the cut's corner");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
            Assert.IsNotNull(prefab, p.PrefabPath);
            var sr = prefab.GetComponent<SpriteRenderer>();
            Assert.AreEqual(StPetersTavernStreetKit.SpritePath(w.Stem), AssetDatabase.GetAssetPath(sr.sprite));
            Assert.AreEqual(SortingBands.DecorFloor, sr.sortingOrder, "the landing does not lie on the floor band");
            Assert.IsEmpty(prefab.GetComponentsInChildren<Collider2D>(true), "a walker would bump into the landing");
            Assert.IsNull(prefab.GetComponentInChildren<SpriteShadow>(true), "a floor casts no shadow");

            string scene = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            Assert.IsTrue(StPetersLayerRefresh.PlanTavernStreet(scene).IsEmpty, "the scene does not stand the landing: apply the tavern street step");
            string guid = AssetDatabase.AssetPathToGUID(p.PrefabPath);
            StringAssert.Contains(guid, scene, "the scene holds no instance of the landing's prefab");
        }

        [Test]
        public void TheLanding_StartsUnderTheBottomTread_AndReachesThePaintedRoad()
        {
            StPetersTavernStreetKit.Walk w = Walk();
            StPetersTavernStreetKit.Cut cut = StPetersTavernStreetKit.CutPixels(w);
            float ppu = StPetersTavernStreetKit.PixelsPerUnit;
            Vector2 At(int i) => new Vector2((cut.X0 + i % cut.W + 0.5f) / ppu, (cut.Y0 + i / cut.W + 0.5f) / ppu);
            var kept = Enumerable.Range(0, cut.Pixels.Length).Where(i => cut.Pixels[i].a > 0).Select(At).ToList();
            Assert.Greater(kept.Count, 0, "the landing lays no stone");

            // Centred on the door, and starting at or under the step's foot, short of the threshold.
            Assert.AreEqual(StepFoot.x, w.Line[0].x, 0.05f, "the landing is not on the door's line");
            Assert.GreaterOrEqual(w.Line[0].y, StepFoot.y, "the landing starts in front of the step, leaving grass under its foot");
            Assert.Less(kept.Max(k => k.y), Threshold.y - 0.5f, "the landing reaches up past the step's deck");
            Assert.Greater(kept.Max(k => k.y), StepFoot.y, "no stone lies under the bottom tread");

            // Its lowest stones lie on the painted road (the path splat), so it joins it.
            PlantFieldGroundData grid = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var splat = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(splat.LoadImage(File.ReadAllBytes(SplatPath)), "the path splat");
                bool Road(Vector2 p) => splat.GetPixel(Mathf.FloorToInt((p.x - grid.Origin.x) / grid.CellSize),
                                                       Mathf.FloorToInt((p.y - grid.Origin.y) / grid.CellSize)).r > 0.5f;
                float lowest = kept.Min(k => k.y);
                var bottomRow = kept.Where(k => k.y < lowest + 0.25f).ToList();
                Assert.IsTrue(bottomRow.Any(Road), $"the landing's lowest stones (y {lowest:0.00}) stop short of the painted road");
                Assert.IsFalse(kept.All(Road), "the landing lies wholly on the road: it does not cross the grass to the step");
            }
            finally { Object.DestroyImmediate(splat); }
        }

        [Test]
        public void TheLanding_LiesOnTheTavernLanesLastLeg_AndTheLanesStand()
        {
            StPetersTavernStreetKit.Walk w = Walk();
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            int at = t.IndexOf(StPetersRoutines.LaneTavern);
            Assert.GreaterOrEqual(at, 0, "no tavern lane");
            Assert.AreEqual(StPetersTavern.Dooryard, t.Positions[at], "the tavern's junction moved");
            Assert.Greater(t.ViaCount[at], 0, "the tavern lane has no way up from the road");

            // The lane's last leg comes straight up from the road to the junction at the step's foot; every point of it
            // north of the road's near edge is on the landing.
            Vector2 road = t.Via[t.ViaStart[at]], yard = t.Positions[at];
            int onGrass = 0;
            for (float f = 0f; f <= 1f; f += 0.05f)
            {
                Vector2 p = Vector2.Lerp(road, yard, f);
                if (StPetersTavernStreetKit.RoadSide(w, p) < 0f) continue;
                onGrass++;
                Assert.IsTrue(StPetersTavernStreetKit.Inside(w, p) || p.y > w.Line[0].y,
                    $"the lane's last leg at {p} is off the landing");
            }
            Assert.Greater(onGrass, 0, "the lane's last leg never leaves the road");
        }
    }
}
