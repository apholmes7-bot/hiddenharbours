#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Pieces = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;
using Approaches = HiddenHarbours.App.Editor.NineMileCreekBridgeApproaches;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The Route 91 river bridge as something to cross: whoever stands on its deck draws over it (step 21 sorts it
    /// from the deck's far edge), its parapets block the walk off its sides without a wall on the deck, and the road meets
    /// it on both banks (step 22's approaches, measured against the road network's seats).</summary>
    public class NmcTownBridgeDeckTests
    {
        const string BridgeId = "structure.nmc_route91_bridge";

        static Json Deck(string box, string walks) =>
            Json.Parse("{\"deck\":{\"z\":6,\"box\":" + box + ",\"roadway\":[-3.3,3.3],\"sidewalks\":" + walks + "}}", "test");

        [Test]
        public void DeckOf_ReadsTheBox_AndLaysEachParapetWallAgainstItsOutsideFace()
        {
            var deck = Pieces.DeckOf(Deck("[-4.75,4.75,-18,18]", "[[-4.3,-3.45],[3.45,4.3]]"), "test");
            Assert.That(deck, Is.Not.Null);
            Assert.That(deck.Value.box, Is.EqualTo(new Vector4(-4.75f, 4.75f, -18f, 18f)));
            Assert.That(deck.Value.parapets.Count, Is.EqualTo(2));
            float westMin = deck.Value.parapets[0].Min(p => p.x), westMax = deck.Value.parapets[0].Max(p => p.x);
            float eastMin = deck.Value.parapets[1].Min(p => p.x), eastMax = deck.Value.parapets[1].Max(p => p.x);
            Assert.That(westMax, Is.EqualTo(-4.76f).Within(1e-4f), "the west wall ends just off the deck's edge");
            Assert.That(westMin, Is.EqualTo(-5.21f).Within(1e-4f), "a parapet's thickness outside it");
            Assert.That(eastMin, Is.EqualTo(4.76f).Within(1e-4f));
            Assert.That(eastMax, Is.EqualTo(5.21f).Within(1e-4f));
            Assert.That(deck.Value.parapets.All(w => w.Min(p => p.y) == -18f && w.Max(p => p.y) == 18f), "the walls run the deck's length");
        }

        [Test]
        public void DeckOf_IsNullWithoutAWholeDeck_AndRefusesSidewalksOutsideTheBox()
        {
            Assert.That(Pieces.DeckOf(Json.Parse("{\"deck\":3}", "test"), "test"), Is.Null, "a boardwalk's deck is a height, not a box");
            Assert.That(Pieces.DeckOf(Json.Parse("{}", "test"), "test"), Is.Null);
            Assert.Throws<Refusal>(() => Pieces.DeckOf(Deck("[-4.75,4.75,-18,18]", "[[-5,-3.45],[3.45,4.3]]"), "test"));
        }

        [Test]
        public void CutToLand_LeavesTheWaterOpen_AndKeepsTheBanks()
        {
            var strip = new[] { new Vector2(-5.2f, -18f), new Vector2(-4.76f, -18f), new Vector2(-4.76f, 18f), new Vector2(-5.2f, 18f) };
            var land = Pieces.CutToLand(new List<Vector2[]> { strip }, new List<Vector2> { new Vector2(-11f, 11f) });
            Assert.That(land.Count, Is.EqualTo(2));
            Assert.That(land[0].Min(p => p.y), Is.EqualTo(-18f)); Assert.That(land[0].Max(p => p.y), Is.EqualTo(-11f));
            Assert.That(land[1].Min(p => p.y), Is.EqualTo(11f)); Assert.That(land[1].Max(p => p.y), Is.EqualTo(18f));
            Assert.That(Pieces.CutToLand(new List<Vector2[]> { strip }, new List<Vector2> { new Vector2(-30f, 30f) }), Is.Empty, "all water: no wall");
            Assert.That(Pieces.CutToLand(new List<Vector2[]> { strip }, new List<Vector2>()).Count, Is.EqualTo(1), "no water: the whole wall");
        }

        [Test]
        public void DeckFarEdge_IsTheNorthEdgeAtEveryFacing()
        {
            var box = new Vector4(-4.75f, 4.75f, -18f, 18f);
            Assert.That(Pieces.DeckFarEdge(box, 0), Is.EqualTo(18f).Within(1e-4f));
            Assert.That(Pieces.DeckFarEdge(box, 4), Is.EqualTo(18f).Within(1e-4f), "turned half round, the same deck");
            Assert.That(Pieces.DeckFarEdge(box, 2), Is.EqualTo(4.75f).Within(1e-4f), "turned a quarter, its width faces north");
        }

        [Test]
        public void TheBridge_SortsFromItsDeckFarEdge_AndCarriesTwoParapetWallsOffTheDeck()
        {
            var plan = Pieces.PlanScenes(Pieces.ScenesById(new[] { "keyscene.nmc_town_bridge" })).Single();
            var (row, art) = plan.Placed.Single(p => p.row.Id == BridgeId);
            Assert.That(art.SortY, Is.EqualTo(row.At.y + 18f).Within(1e-3f), "the far edge of the deck, not the record's near-end line");
            // two parapets, each cut where the creek runs under the deck: a wall over each bank, none over the water
            Assert.That(art.Walls.Count, Is.EqualTo(4));
            var water = NineMileCreekRoadNetwork.Load().Bridges.Single(b => b.Id == "bridge.nmc_route91_river").WaterY();
            Assert.That(water, Is.Not.Empty, "the network measures the creek under the bridge");
            foreach (Vector2[] wall in art.Walls)
            {
                float y0 = wall.Min(p => p.y) + row.At.y, y1 = wall.Max(p => p.y) + row.At.y;
                Assert.That(water.All(w => w.y <= y0 + 1e-3f || w.x >= y1 - 1e-3f), Is.True, $"a wall {y0:0.##}..{y1:0.##} stands over the water");
            }
            Rect deck = NineMileCreekGroundPlan.BridgeDeck;
            foreach (Vector2[] wall in art.Walls)
            {
                Vector2 mid = wall.Aggregate(Vector2.zero, (a, p) => a + p) / wall.Length + row.At;
                Assert.That(deck.Contains(mid), Is.False, "a parapet wall stands outside the deck the network makes standable");
                Assert.That(Mathf.Abs(mid.x - row.At.x), Is.LessThan(5.3f), "and against its side");
            }
        }

        [Test]
        public void TheApproaches_MeetTheRoadOnBothBanks_AndSortEitherSideOfTheBridge()
        {
            Approaches.ApproachPlan plan = Approaches.PlanApproaches(bridgePlaced: true);
            Assert.That(plan.Approaches.Select(a => a.Id), Is.EquivalentTo(new[] { "structure.nmc_route91_approach_south", "structure.nmc_route91_approach_north" }));
            var net = NineMileCreekRoadNetwork.Load();
            var bridge = net.Bridges.Single(b => b.Id == "bridge.nmc_route91_river");
            foreach (var a in plan.Approaches)
            {
                Assert.That(a.Sprite, Is.Not.Null, a.Id);
                float roadEnd = a.Side > 0 ? Mathf.Max(bridge.A.y, bridge.B.y) : Mathf.Min(bridge.A.y, bridge.B.y);
                Assert.That(a.Side * (a.FarEdgeY - roadEnd), Is.GreaterThanOrEqualTo(0f), a.Id + " reaches past the road's end");
                if (a.Side < 0) Assert.That(a.SortY, Is.LessThan(plan.BridgeSortY), "south: drawn over the bridge's abutment");
                else Assert.That(a.SortY, Is.GreaterThan(plan.BridgeSortY), "north: drawn behind the bridge's newels");
            }
        }

        [Test]
        public void TheApproachStep_IsTheSameTwice_AndASecondPlanIsEmpty()
        {
            string text = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            Approaches.ApproachPlan plan = Approaches.PlanApproaches(bridgePlaced: true);
            LayerPatch a = Approaches.Plan(text, plan, out string afterA);
            LayerPatch b = Approaches.Plan(text, Approaches.PlanApproaches(bridgePlaced: true), out string afterB);
            Assert.That(b.ToYaml(), Is.EqualTo(a.ToYaml()));
            Assert.That(afterB, Is.EqualTo(afterA));
            Assert.That(Approaches.Plan(afterA, Approaches.PlanApproaches(bridgePlaced: true), out _).IsEmpty, Is.True);
        }

        [Test]
        public void TheCommittedScene_IsWhatTheApproachStepAsks()
        {
            List<LayerPatch> all = Approaches.PlanAll(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), Approaches.PlanApproaches(), out _);
            Assert.That(all.All(p => p.IsEmpty), Is.True, "apply the town bridge approaches step: " + string.Join(" | ", all.Select(p => p.Summary())));
        }

        [Test]
        public void ThePlantingUnderTheBridge_IsCleared_OnceAndOnlyThere()
        {
            string text = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            Approaches.ApproachPlan plan = Approaches.PlanApproaches(bridgePlaced: true);
            // the bridge's deck across, from the south approach's far end to the north one's
            Assert.That(plan.Clearance.xMin, Is.EqualTo(-181.55f).Within(0.01f));
            Assert.That(plan.Clearance.xMax, Is.EqualTo(-172.05f).Within(0.01f));
            Assert.That(plan.Clearance.yMin, Is.LessThan(187f));
            Assert.That(plan.Clearance.yMax, Is.GreaterThan(223f));
            List<LayerPatch> all = Approaches.PlanAll(text, plan, out string after);
            Assert.That(all.Count, Is.EqualTo(1 + Approaches.PlantingRoots.Length));
            int Count(string s, string name) => s.Split('\n').Count(l => l.Trim() == "m_Name: " + name);
            // the spruce and the sweet gale the field planter stood where the deck now runs were cleared when the step was
            // applied (one each, 12-11): the committed scene holds nothing more for it to clear
            Assert.That(all.All(p => p.IsEmpty), Is.True, "the committed scene is the cleared one");
            Assert.That(Count(text, "BlackSpruce_3") - Count(after, "BlackSpruce_3"), Is.EqualTo(0));
            Assert.That(Count(text, "SweetGale_3") - Count(after, "SweetGale_3"), Is.EqualTo(0));
            Assert.That(Approaches.PlanAll(after, Approaches.PlanApproaches(bridgePlaced: true), out _).All(p => p.IsEmpty), Is.True);
            // and, with the approaches standing, the step refuses to plan as if the bridge were not placed (it never
            // leaves approaches without their bridge)
            Assert.That(() => Approaches.PlanAll(text, Approaches.PlanApproaches(bridgePlaced: false), out _),
                Throws.Exception.With.Message.Contains("while the town bridge is not placed"));
        }
    }
}
#endif
