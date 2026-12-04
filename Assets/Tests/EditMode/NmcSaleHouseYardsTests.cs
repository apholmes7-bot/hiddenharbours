using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The yards of Nine Mile Creek's three houses for sale (<see cref="NmcSaleHouseYards"/>, one
    /// <see cref="HouseYardDef"/> per house): each is sound data, its fence tiles whole panels, its walk runs from
    /// the house to a lane or the lot's drive, its beds stand inside the yard and clear of the shore-lane lot's
    /// drive pad, and the prefab carries the yard under its outside root with a blocking wall behind the fence.
    /// </summary>
    public class NmcSaleHouseYardsTests
    {
        const float Tolerance = 1e-3f;

        /// <summary>The shore-lane lot 6 drive pad (yard.nmc_shore_lane_6), world metres: the saltbox's walk ends on
        /// it, and everything else of the yards keeps two metres off it.</summary>
        static readonly Rect LotSixPad = Rect.MinMaxRect(-193.7f, -155f, -184.7f, -147.38f);
        const float PadClearMetres = 2f;

        static readonly string[] Houses = { "NmcHouseShoreLaneSaltbox", "NmcHouseCentreGable", "NmcHouseHipBungalow" };
        static IEnumerable<string> HouseNames() => Houses;

        static HouseYardDef Yard(string house)
        {
            HouseYardDef def = NmcSaleHouseYards.For(house);
            Assert.That(def, Is.Not.Null, house + " has no yard");
            return def;
        }

        static NmcBuildingShells.Shell Shell(string house) => NmcBuildingShells.All.Single(s => s.Name == house);

        static float DistanceToRect(Vector2 p, Rect r)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        [Test]
        public void EachHouseForSaleHasOneYard_AndTheYardsAreSoundData()
        {
            List<HouseYardDef> all = NmcSaleHouseYards.All();
            Assert.That(all.Count, Is.EqualTo(3));
            Assert.That(all.Select(d => d.Id).Distinct().Count(), Is.EqualTo(3), "ids");
            CollectionAssert.AreEquivalent(Houses, all.Select(d => d.BuildingName));
            foreach (HouseYardDef d in all)
            {
                Assert.That(d.Problems(), Is.Empty, d.Id);
                Assert.That(NmcBuildingArt.All.Any(a => !a.IsShop && a.Shell.Name == d.BuildingName), Is.True, d.Id + " is not a house for sale");
            }
            var pieceIds = all.SelectMany(d => d.FenceRuns.Select(r => r.Id).Concat(d.Dressing.Select(p => p.Id)).Concat(d.Walks.Select(w => w.Id))).ToList();
            Assert.That(pieceIds.Distinct().Count(), Is.EqualTo(pieceIds.Count), "piece ids are unique across the yards");
        }

        [Test]
        public void EachFence_TilesWholePanels_WithNothingTheKitLacks([ValueSource(nameof(HouseNames))] string house)
        {
            HouseYardDef def = Yard(house);
            YardKit.Contract contract = YardKit.Load();
            Assert.That(contract, Is.Not.Null, "the yard kit contract");
            var missing = new List<string>();
            List<NmcSaleHouseYards.FencePiece> fence = NmcSaleHouseYards.PlanFence(def, contract, missing, out int offcuts);
            Assert.That(missing, Is.Empty);
            Assert.That(offcuts, Is.Zero, "a run segment shorter than one panel");
            Assert.That(fence.Count(p => p.Role == YardKit.Role.Panel), Is.GreaterThan(0));
            Assert.That(fence.Count(p => p.Role == YardKit.Role.Gate), Is.EqualTo(def.Gates.Length), "a leaf per gate");
            foreach (HouseYardPiece piece in def.Dressing)
                Assert.That(YardCatalog.Find(contract, piece.Kind).IsValid, Is.True, piece.Id + ": the kit has no " + piece.Kind);
        }

        [Test]
        public void EachWalk_RunsFromTheHouseToALaneOrTheLotsDrive([ValueSource(nameof(HouseNames))] string house)
        {
            HouseYardDef def = Yard(house);
            NmcBuildingShells.Shell s = Shell(house);
            Rect walls = NmcBuildingShells.WorldRect(s);
            var net = NineMileCreekRoadNetwork.Load();
            Assert.That(def.Walks, Is.Not.Empty, "a walk to the lane");
            foreach (HouseYardWalk w in def.Walks)
            {
                Vector2 from = s.Centre + w.Path[0], to = s.Centre + w.Path[w.Path.Length - 1];
                Assert.That(DistanceToRect(from, walls), Is.LessThan(3.5f), w.Id + " starts at the house's step or deck");
                Assert.That(from.y, Is.LessThan(walls.yMin), w.Id + " starts at the front, where the door is");
                Rect end = new Rect(to - Vector2.one * 0.1f, Vector2.one * 0.2f);
                bool onRoad = net.Routes.Concat(net.Flares).Any(r => r.EdgeDistanceTo(end) <= 0f);
                Assert.That(onRoad || LotSixPad.Contains(to), Is.True, $"{w.Id} ends at {to}, on no lane and no drive");
            }
        }

        [Test]
        public void EachYardsBedsAndFences_StandInTheYard_ClearOfTheShoreLaneDrive([ValueSource(nameof(HouseNames))] string house)
        {
            HouseYardDef def = Yard(house);
            Vector2 at = Shell(house).Centre;
            Rect walls = NmcBuildingShells.WorldRect(Shell(house));
            foreach (HouseYardPiece p in def.Dressing)
            {
                Assert.That(def.Holds(p.At), Is.True, p.Id + " is outside the yard");
                Assert.That(walls.Contains(at + p.At), Is.False, p.Id + " stands inside the house");
                Assert.That(DistanceToRect(at + p.At, LotSixPad), Is.GreaterThanOrEqualTo(PadClearMetres), p.Id + " crowds the lot 6 drive");
            }
            foreach (HouseYardRun r in def.FenceRuns)
            foreach (Vector2 q in r.Path)
                Assert.That(DistanceToRect(at + q, LotSixPad), Is.GreaterThanOrEqualTo(PadClearMetres - Tolerance), r.Id + " crowds the lot 6 drive");
        }

        [Test]
        public void EachPrefab_CarriesItsYard_UnderTheOutsideRoot([ValueSource(nameof(HouseNames))] string house)
        {
            HouseYardDef def = Yard(house);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Shell(house).PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Transform yard = prefab.transform.Find(NmcBuildingArt.OutsideName + "/" + NmcSaleHouseYards.RootName);
            Assert.That(yard, Is.Not.Null, "no yard under the outside root");
            Assert.That(((Vector2)yard.position - (Vector2)prefab.transform.position).magnitude, Is.LessThan(Tolerance),
                        "the yard's points are metres from the building's ground point");
            Transform fence = yard.Find(NmcSaleHouseYards.FenceName), dressing = yard.Find(NmcSaleHouseYards.DressingName),
                      walks = yard.Find(NmcSaleHouseYards.WalksName);
            Assert.That(fence, Is.Not.Null); Assert.That(dressing, Is.Not.Null); Assert.That(walks, Is.Not.Null);
            var boundary = fence.Find(NmcSaleHouseYards.BoundaryName);
            Assert.That(boundary, Is.Not.Null, "the fence's blocking wall");
            Assert.That(boundary.GetComponent<PropertyBoundary>(), Is.Not.Null);

            List<NmcSaleHouseYards.FencePiece> plan = NmcSaleHouseYards.PlanFence(def, YardKit.Load(), new List<string>(), out _);
            Assert.That(fence.Cast<Transform>().Count(t => t.GetComponent<SpriteRenderer>() != null), Is.EqualTo(plan.Count), "fence pieces");
            Assert.That(dressing.childCount, Is.EqualTo(def.Dressing.Length));
            foreach (HouseYardPiece p in def.Dressing)
                Assert.That(dressing.Find(p.Id), Is.Not.Null, p.Id);
            Assert.That(walks.childCount, Is.GreaterThan(0), "planks");
            foreach (Transform plank in walks)
            {
                var r = plank.GetComponent<SpriteRenderer>();
                Assert.That(r.sprite, Is.Not.Null, plank.name);
                Assert.That(r.sortingOrder, Is.EqualTo(HiddenHarbours.Core.SortingBands.DecorFloor), plank.name + " lies on the floor");
                Assert.That(plank.lossyScale, Is.EqualTo(Vector3.one), plank.name + ": a scaled plank is a mixel");
                Vector2 px = (Vector2)plank.localPosition * 32f;
                Assert.That(px.x - Mathf.Round(px.x), Is.EqualTo(0f).Within(1e-3f), plank.name + " is between pixels");
                Assert.That(px.y - Mathf.Round(px.y), Is.EqualTo(0f).Within(1e-3f), plank.name + " is between pixels");
            }
        }

        [Test]
        public void TheSaltboxYard_RetiresTheMapleOverTheGearShed()
        {
            HouseYardDef def = Yard("NmcHouseShoreLaneSaltbox");
            YardKit.Contract contract = YardKit.Load();
            Vector2 at = Shell("NmcHouseShoreLaneSaltbox").Centre;
            Assert.That(NmcSaleHouseYards.TakesPlanting(def, contract, new Vector2(-205.4f, -167.03f) - at), Is.True,
                        "the red maple standing over the shed roof");
        }
    }
}
