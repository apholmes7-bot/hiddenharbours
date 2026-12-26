#if UNITY_EDITOR
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The Cape Islander and the redrawn lobster boats: what the new drawing
    /// must give the people aboard, and what it may not change about playing them.
    /// </summary>
    public class RedrawnCapeAndInshoreBoatTests
    {
        const string Root = "Assets/_Project/Data/Boats/";

        /// <summary>One boat: her soles, the front of her house, and the deck the old hull had
        /// (half breadth at each station), which is where a skipper of an older game can be standing.</summary>
        public sealed class Boat
        {
            public string Stem, Def;
            public float Sole, HouseFront;
            public int Pots;
            public float[] OldStations, OldHalf;
            public override string ToString() => Def;
        }

        static readonly Boat[] Boats =
        {
            new Boat
            {
                Stem = "CapeIslanderIso", Def = "CapeIslander", Sole = 0.72f, HouseFront = 2.54f, Pots = 45,
                OldStations = new[] { -6.4f, -5.216f, -4.032f, -2.848f, -1.664f, -0.48f, 0.704f, 1.888f, 3.072f },
                OldHalf = new[] { 1.186f, 1.404f, 1.546f, 1.626f, 1.657f, 1.629f, 1.543f, 1.387f, 1.13f },
            },
            new Boat
            {
                Stem = "LobsterInshoreHardtopNorthumberlandIso", Def = "LobsterInshoreHardtopNorthumberland",
                Sole = 0.44f, HouseFront = 3.13f, Pots = 20,
                OldStations = new[] { -4.3f, -3.632f, -2.963f, -2.295f, -1.626f, -0.958f, -0.289f, 0.379f, 1.048f, 1.716f, 2.385f, 3.053f },
                OldHalf = new[] { 1.186f, 1.282f, 1.355f, 1.388f, 1.385f, 1.364f, 1.312f, 1.218f, 1.091f, 0.901f, 0.686f, 0.436f },
            },
            new Boat
            {
                Stem = "LobsterInshoreOpenNorthumberlandIso", Def = "LobsterInshoreOpenNorthumberland",
                Sole = 0.44f, HouseFront = 3.13f, Pots = 20,
                OldStations = new[] { -4.3f, -3.632f, -2.963f, -2.295f, -1.626f, -0.958f, -0.289f, 0.379f, 1.048f, 1.716f, 2.385f, 3.053f },
                OldHalf = new[] { 1.186f, 1.282f, 1.355f, 1.388f, 1.385f, 1.364f, 1.312f, 1.218f, 1.091f, 0.901f, 0.686f, 0.436f },
            },
        };

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            Assert.IsNotNull(asset, Root + path);
            return asset;
        }

        static BoatDeckDef Deck(Boat b) => Load<BoatDeckDef>($"Decks/{b.Stem}.asset");
        static BoatVisualDef Visual(Boat b) => Load<BoatVisualDef>($"Visuals/{b.Stem}.asset");
        static BoatInteriorDef Interior(Boat b) => Load<BoatInteriorDef>($"Interiors/{b.Stem}.asset");

        [Test]
        public void SheIsDrawnFromTheHullLayout([ValueSource(nameof(Boats))] Boat b)
        {
            StringAssert.EndsWith(".walk.json", Deck(b).SourceSidecar);
            Assert.AreSame(Interior(b), Visual(b).Interior);
            Assert.AreSame(Deck(b), Visual(b).Deck);
        }

        /// <summary>Her house has a floor of its own, drawn apart from the deck. Stepping back from the wheel must stand her on
        /// it: a stair on the deck outside (the washboard steps) once made the inshore boat's house count as a room with no
        /// way out, and she was left on the strip between the door posts.</summary>
        [Test]
        public void SteppingBackFromTheWheelStandsHerOnTheHouseFloor([ValueSource(nameof(Boats))] Boat b)
        {
            BoatDeckDef deck = Deck(b);
            BoatInteriorDef cabin = Interior(b);
            var floors = new FrozenFloors(cabin, cabin.Levels.Select(_ => true).ToArray());
            int room = DeckWalkController.ChooseTheFloorNearest(deck, floors, deck.HelmStationLocalMeters, false,
                                                                out Vector2 seat, out _, out _, out _, out _);
            Assert.GreaterOrEqual(room, 0, "she is stood on the deck, not in the house");
            Assert.AreEqual("house_sole", cabin.Levels[room].Id);
            Assert.IsTrue(BoatCabinWalkMath.IsStandable(cabin.Levels[room], seat), $"she is left on no floor, at {seat}");
            // The Cape alone may stand her farther off: her chair touches the console, so there is no floor between them and
            // she gets down sideways, beside the chair.
            float farthest = b.Stem == "CapeIslanderIso" ? 0.30f : 0.15f;
            Assert.Less(Vector2.Distance(seat, deck.HelmStationLocalMeters), farthest, "she is stood away from the wheel");
        }

        /// <summary>Nothing hangs in the air over the opened house: the mast and the gear on the roof lift with it.</summary>
        [Test]
        public void TheMastLiftsWithTheRoofItStandsOn([ValueSource(nameof(Boats))] Boat b)
        {
            const int roof = 7, rigging = 5;   // the level tags of the hull layout
            var cut = Load<HullMeshDef>($"HullMeshes/{b.Stem}HullMesh.asset").CutawayForDeck("house_sole");
            Assert.AreEqual(1 << roof | 1 << rigging, cut.LiftLevels & (1 << roof | 1 << rigging));
        }

        /// <summary>A lit window of a wall that is taken away is not drawn: it hung in the air over the man at the wheel.</summary>
        [Test]
        public void TheWindowsOfTheOpenedHouseAreNotLit([ValueSource(nameof(Boats))] Boat b)
        {
            var def = Load<HullMeshDef>($"HullMeshes/{b.Stem}HullMesh.asset");
            var host = new GameObject(b.Stem);
            try
            {
                var hull = (IsoFacetHullRenderer)new IsoFacetHullPresentationService().Install(host, def);
                Assert.Greater(def.Panes.Length, 3);
                for (int i = 0; i < def.Panes.Length; i++) Assert.IsFalse(hull.PaneLifted(i), "closed, every window is drawn");
                hull.ShowCutaway(def.CutawayForDeck("house_sole"));
                for (int i = 0; i < def.Panes.Length; i++) Assert.IsTrue(hull.PaneLifted(i), $"pane {i} at {def.Panes[i].CentreMetres}");
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ASkipperOfAnOlderGameIsSeatedOnADeckThatIsThere([ValueSource(nameof(Boats))] Boat b)
        {
            BoatDeckDef deck = Deck(b);
            int asked = 0, moved = 0;
            float farthest = 0f;
            for (int i = 0; i < b.OldStations.Length; i++)
                for (int s = -4; s <= 4; s++)
                {
                    var was = new Vector3(b.OldHalf[i] * s / 4f, b.OldStations[i], b.Sole);
                    int area = -1;
                    Vector2 at = deck.SeatNearest(was, ref area, out float z);
                    asked++;
                    Assert.GreaterOrEqual(area, 0, $"{b}: nowhere to stand for {was}");
                    // The old floor ran on under the house's front, where nobody could walk; the open deck is what counts.
                    if (was.y < b.HouseFront - 1.5f) Assert.LessOrEqual(Mathf.Abs(z - b.Sole), 0.32f,
                        $"{b}: {was} is put on '{deck.Areas[area].Id}' {z:F2} m up, not on the deck he stood on");
                    float gone = Vector2.Distance(at, was);
                    farthest = Mathf.Max(farthest, gone);
                    if (gone > 0.01f) moved++;
                    foreach (DeckAreaHole hole in deck.Areas[area].Holes)
                        Assert.IsFalse(DeckPotPacker.Inside(at, Shrunk(hole.Outline)), $"{b}: {was} is put inside a fitting");
                }
            Debug.Log($"[{b}] {asked} old places, {moved} moved, farthest {farthest:F2} m");
            Assert.LessOrEqual(farthest, 3.2f, $"{b}: he is carried across the boat");
        }

        static Vector2[] Shrunk(Vector2[] outline)
        {
            var middle = new Vector2(outline.Average(p => p.x), outline.Average(p => p.y));
            return outline.Select(p => Vector2.Lerp(p, middle, 0.05f)).ToArray();
        }

        [Test]
        public void TheOpenDeckStopsAtTheHouse([ValueSource(nameof(Boats))] Boat b)
        {
            foreach (DeckArea a in Deck(b).Areas.Where(a => a.Kind == DeckAreaKind.Deck))
                foreach (Vector2 p in a.Outline)
                {
                    float z = a.HeightPlane.x * p.x + a.HeightPlane.y * p.y + a.HeightPlane.z;
                    if (z > b.Sole + 0.2f) continue;   // the washboards and the foredeck, over the side of the house
                    Assert.Less(p.y, b.HouseFront - 1.5f, $"{b}: '{a.Id}' runs through the house at {p}");
                }
        }

        [Test]
        public void ALobsterBoatHasNoForwardCabin([ValueSource(nameof(Boats))] Boat b)
        {
            if (b.Def == "CapeIslander") return;   // hers is drawn
            foreach (var level in Interior(b).Levels)
                foreach (Vector2 p in level.Outline)
                    Assert.Less(p.y, b.HouseFront, $"'{level.Id}' reaches forward of her house at {p}");
        }

        /// <summary>As many as before she was redrawn; the cape 45, clear of her engine casing (she was 64, through it).</summary>
        [Test]
        public void SheCarriesHerLoadOfPots([ValueSource(nameof(Boats))] Boat b)
        {
            var stowage = Load<DeckPotStowageDef>($"DeckGear/PotStowage/{b.Def}PotStowage.asset");
            var pot = AssetDatabase.FindAssets("t:PotStackDef").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<PotStackDef>).First();
            Assert.AreEqual(b.Pots, DeckPotPacker.Capacity(DeckPotPacker.Pack(Deck(b), stowage, pot)));
        }

        [Test]
        public void HeSitsInReachOfTheWheel([ValueSource(nameof(Boats))] Boat b)
        {
            BoatVisualDef visual = Visual(b);
            Assert.IsNotEmpty(visual.SeatedHelmState);
            Assert.AreEqual(b.Sole, visual.SeatedHelmFloorOrigin.z, 1e-3f, "his feet are on her house sole");
            Assert.AreEqual(Deck(b).HelmStationLocalMeters.x, visual.SeatedHelmFloorOrigin.x, 0.05f);
            Assert.IsTrue(visual.HelmUsesRoomDepth, "he is drawn inside her house, not over its roof");
        }

        [Test]
        public void EveryLampStandsOnAFittingOfTheRedrawnHull([ValueSource(nameof(Boats))] Boat b)
        {
            var hull = Load<HullMeshDef>($"HullMeshes/{b.Stem}HullMesh.asset");
            var points = hull.Mesh.vertices;
            var kinds = hull.Lamps.Select(l => l.Kind).ToList();
            CollectionAssert.AllItemsAreUnique(kinds);
            foreach (HullLamp lamp in hull.Lamps)
            {
                float nearest = points.Min(p => Vector3.Distance(p, lamp.RigLocalMetres));
                Assert.LessOrEqual(nearest, 0.2f, $"{b}: her {lamp.Kind} hangs in the air, {nearest:F2} m from the drawing");
            }
        }

        /// <summary>A step can end a hair's breadth off the chair (nine microns, in the arrival at the berth); the next
        /// one must still walk her round it.</summary>
        [Test]
        public void SheWalksRoundTheChair_FromAnyNearnessToIt()
        {
            var interior = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatInteriorDef>("Assets/_Project/Data/Boats/Interiors/CapeIslanderIso.asset");
            BoatInteriorLevel house = interior.Levels.Single(l => l.Id == "house_sole");
            Vector2 key = new Vector2(-0.39f, 0.92f).normalized;
            foreach (float gap in new[] { 1e-3f, 1e-4f, 8.8e-6f, 3e-6f })
            {
                var at = new Vector2(-0.18f, 0.9f - gap);
                Vector2 next = BoatCabinWalkMath.StepRound(house, at, key, 1.4f, 1f / 144f);
                Assert.Greater(at.x - next.x, 0.005f, $"{gap} m off the chair she stands still");
            }
        }
    }
}
#endif