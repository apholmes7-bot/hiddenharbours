using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using Room = HiddenHarbours.App.Editor.StPetersTavern.TavernRoom;
using Fixture = HiddenHarbours.App.Editor.RoomFixturePlan.Kind;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The Dory &amp; Lantern, round 5</b> (owner 2026-12-03: "the tavern should be larger with a backroom for
    /// stores/kegs/maintenance", "create an apartment above it"). The rooms' drawn pieces agree with the numbers
    /// the builder lays furniture by (round 6: the partition a wall base with a post under each lamp on it), every
    /// indoor lamp's pool stays inside the house's outer walls, the flat is a home
    /// (kitchen and bathroom, a bed, somewhere to sit), and its lit windows go out when the keeper goes to bed.
    /// </summary>
    public sealed class StPetersTavernRoomsTests
    {
        const float Tol = 0.011f;
        /// <summary>The room kit's floor projection: a metre of depth draws 0.64 up the screen (Interiors.json).</summary>
        const float RoomKitDepthScale = 0.64f;

        static TavernDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath);
            Assert.That(def, Is.Not.Null, StPetersTavern.DefPath);
            return def;
        }

        // ---- size --------------------------------------------------------------------------------

        [Test]
        public void ItIsTheVillagesPublicHouse_ClearlyBiggerThanACottage()
        {
            float wide = StPetersTavern.Rooms.OuterHalfWidth * 2f;
            float deep = StPetersTavern.Rooms.OuterHalfDepth * 2f / RoomKitDepthScale;
            Assert.That(wide, Is.EqualTo(12.04f).Within(Tol), "12.04 m along the street");
            Assert.That(deep, Is.EqualTo(8.88f).Within(Tol), "8.88 m deep");
            Assert.That(wide * deep, Is.GreaterThan(9.52f * 7.44f * 1.4f), "well over the round-4 house's floor");
        }

        // ---- the drawn pieces against the builder's numbers -----------------------------------------

        [Test]
        public void TheDrawnPartitionStairStairwellAndCloset_StandWhereTheRoomsSay()
        {
            StPetersTavern.RoomPiecesRecord rec = StPetersTavern.ReadRoomPieces();
            StPetersTavern.RoomPieceEntry Piece(string stem) =>
                rec.pieces.SingleOrDefault(p => p.stem == stem) ?? throw new AssertionException("no " + stem + " in the record");

            var partition = Piece(StPetersTavern.Rooms.PartitionStem);
            Assert.That(partition.storey, Is.EqualTo(0));
            Assert.That(partition.anchorX, Is.EqualTo((StPetersTavern.Rooms.PartitionX0 + StPetersTavern.Rooms.PartitionX1) / 2f).Within(Tol));
            Assert.That(partition.anchorY, Is.EqualTo(StPetersTavern.Rooms.PartitionDoorY0).Within(Tol), "its doorway behind the bar");

            var stair = Piece(StPetersTavern.Rooms.StairStem);
            Assert.That(stair.storey, Is.EqualTo(0), "the stair rises from the backroom");
            Assert.That(stair.anchorX, Is.EqualTo((StPetersTavern.Rooms.StairX0 + StPetersTavern.Rooms.StairX1) / 2f).Within(Tol));
            Assert.That(stair.anchorY, Is.EqualTo(StPetersTavern.Rooms.StairY1).Within(Tol));

            var well = Piece(StPetersTavern.Rooms.StairwellStem);
            Assert.That(well.storey, Is.EqualTo(1), "and comes up through the flat's floor");
            Assert.That(well.anchorX, Is.EqualTo(stair.anchorX).Within(Tol), "over the stair");
            Assert.That(well.anchorY, Is.EqualTo(StPetersTavern.Rooms.StairY0).Within(Tol));

            var closet = Piece(StPetersTavern.Rooms.ClosetStem);
            Assert.That(closet.storey, Is.EqualTo(1));
            Assert.That(closet.anchorX, Is.EqualTo((StPetersTavern.Rooms.ClosetX0 + StPetersTavern.Rooms.ClosetX1) / 2f).Within(Tol));
            Assert.That(closet.anchorY, Is.EqualTo(StPetersTavern.Rooms.ClosetFrontY0).Within(Tol));
        }

        [Test]
        public void TheStairIsInTheBackroom_AndThePartitionDoorIsBehindTheBar()
        {
            (float bx0, float bx1) = StPetersTavern.Rooms.Span(Room.Backroom);
            Assert.That(StPetersTavern.Rooms.StairX0, Is.GreaterThanOrEqualTo(bx0));
            Assert.That(StPetersTavern.Rooms.StairX1, Is.LessThanOrEqualTo(bx1 + Tol));
            StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Name == "bar counter");
            Assert.That(StPetersTavern.Rooms.PartitionDoorY0, Is.GreaterThan(counter.Offset.y),
                        "the staff door opens behind the counter, out of the customers' side");
        }

        /// <summary>Round 9: the way behind the bar, from the counter's back to the front of what stands on the
        /// back wall behind it (the furniture kit's back bar since it replaced the plain shelf), takes a man's
        /// feet with room to spare (the walker's foot circle and its contact skin), or the staff door and the
        /// stair beyond it are out of reach. At the old row the gap was exactly the feet: impassable. And the
        /// back bar's east end leaves him the same room to turn up into the staff door.</summary>
        [Test]
        public void TheWayBehindTheBar_TakesHisFeet()
        {
            const float FootRadius = 0.35f;   // the player's foot circle (PersistentCoreBuilder)
            const float Spare = 0.1f;
            StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Name == "bar counter");
            Assert.That(counter.Facing % 4, Is.EqualTo(0), "the counter stands square to the room");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                var plan = StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(),
                                                  StPetersTavern.UpperLift(go.GetComponent<BuildingInterior>()));
                StPetersTavernKit.Stood bar = plan.Single(s => s.Piece.Name == "back bar");
                Assert.That(bar.Piece.RigDir, Is.EqualTo(StPetersTavernKit.FacingCamera), "the back bar stands square to the room");
                float back = counter.Offset.y + counter.Sheet.FootD * SpriteLightMath.GroundDepthScale * 0.5f;
                float front = bar.FootMin.y;
                Assert.That(front - back, Is.GreaterThanOrEqualTo(2f * FootRadius + Spare),
                            $"behind the bar: {back:0.00} to {front:0.00}");
                Assert.That(StPetersTavern.Rooms.PartitionX0 - bar.FootMax.x, Is.GreaterThanOrEqualTo(FootRadius + Spare),
                            "room to turn up into the staff door past the back bar's east end");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the backroom ------------------------------------------------------------------------

        [Test]
        public void TheBackroomHoldsTheStores_KegsCratesAWorkbenchAndTools()
        {
            var back = StPetersTavern.Furniture.Where(p => p.Room == Room.Backroom).ToArray();
            Assert.That(back.Count(p => p.Sheet.Stem == StPetersTavern.Keg.Stem), Is.GreaterThanOrEqualTo(2), "kegs");
            Assert.That(back.Count(p => p.Sheet.Stem == StPetersTavern.Crate.Stem), Is.GreaterThanOrEqualTo(1), "crates");
            Assert.That(back.Any(p => p.Sheet.Stem == StPetersTavern.Workbench.Stem), Is.True, "a workbench");
            Assert.That(back.Any(p => p.Sheet.Stem == StPetersTavern.ToolShelf.Stem), Is.True, "tools");
            Assert.That(back.Any(p => p.Lamp), Is.True, "a lamp to work by");
            (float x0, float x1) = StPetersTavern.Rooms.Span(Room.Backroom);
            Assert.That(back.All(p => p.Offset.x > x0 && p.Offset.x < x1), Is.True, "all of it east of the partition");
        }

        [Test]
        public void EveryNewPropIsData_OnePropPieceDefPerFile_WithAStableId()
        {
            foreach (StPetersTavern.PieceDefRow row in StPetersTavern.PieceDefRows)
            {
                string path = row.AssetPath;
                var def = AssetDatabase.LoadAssetAtPath<PropPieceDef>(path);
                Assert.That(def, Is.Not.Null, path);
                Assert.That(def.Id, Is.EqualTo(row.Id), path);
                Assert.That(def.Id, Does.Match(@"^proppiece\.[a-z0-9]+(_[a-z0-9]+)*$"));
                Assert.That(def.Sprites.Length, Is.EqualTo(8), def.Id + ": eight facings");
                Assert.That(def.Sprites.All(s => s != null), Is.True, def.Id);
            }
        }

        [Test]
        public void TheFrontShowsTheBackroomsDeliveryDoor_WithKegsAndACrateBesideIt()
        {
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(StPetersTavern.FrontPath);
            Assert.That(front, Is.Not.Null);
            StoreFrontPiece door = front.Pieces.Single(p => p.Id == "front.delivery_door");
            Assert.That(door.Sprite, Is.Not.Null, "the delivery door is drawn on the front");
            Assert.That(front.Pieces.Count(p => p.Id.StartsWith("front.keg_by_the_delivery_door")), Is.GreaterThanOrEqualTo(1));
            Assert.That(front.Pieces.Any(p => p.Id == "front.crate_by_the_delivery_door"), Is.True);
            Assert.That(StPetersTavern.YardKegOffset.x, Is.GreaterThan(StPetersTavern.Rooms.PartitionX1),
                        "the yard's kegs stand in front of the backroom, not the barroom");
        }

        // ---- the flat ----------------------------------------------------------------------------

        [Test]
        public void TheFlatIsAHome_WithAKitchenABathroomABedAndASittingCorner()
        {
            var kinds = StPetersTavern.FlatFixtures.Select(r => r.Kind).ToList();
            Assert.That(kinds, Does.Contain(Fixture.Stove), "a kitchen: the stove");
            Assert.That(kinds, Does.Contain(Fixture.KitchenSink), "its sink");
            Assert.That(kinds, Does.Contain(Fixture.Fridge), "its fridge");
            Assert.That(kinds, Does.Contain(Fixture.Toilet), "a bathroom: the toilet");
            Assert.That(kinds, Does.Contain(Fixture.BathroomSink), "its basin");
            Assert.That(kinds, Does.Contain(Fixture.Shower), "a shower");
            Assert.That(StPetersTavern.FlatFixtures.All(r => r.Level == 1), Is.True, "all of it upstairs");

            var flat = StPetersTavern.Furniture.Where(p => p.Room == Room.Flat).ToArray();
            Assert.That(flat.Any(p => p.Sheet.Stem == StPetersTavern.KitBed.Stem), Is.True, "a bed");
            Assert.That(flat.Count(p => p.Sheet.Stem == StPetersTavern.Armchair.Stem), Is.GreaterThanOrEqualTo(1), "a sitting corner");
            Assert.That(flat.Any(p => p.Lamp), Is.True, "lamps of its own");
        }

        [Test]
        public void TheFlatsFixturesStandUpstairs_InThePrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Transform upper = prefab.transform.Find(BuildingInteriorStander.UpperPropsChildName);
            Assert.That(upper, Is.Not.Null, "the flat stands");
            foreach (RoomFixturePlan.Row row in StPetersTavern.FlatFixtures)
            {
                string name = InteriorFixturePlacement.SiteOf(row).Name;
                Assert.That(upper.Find(name), Is.Not.Null, name + " stands in the flat");
            }
            Assert.That(prefab.GetComponentsInChildren<InteriorStair>(true).Length, Is.GreaterThanOrEqualTo(2),
                        "a stair up and a stair down, the island's own upper-level pattern");
        }

        [Test]
        public void TheFlatsKitchenAndBathroomAreApart_TheBathroomInItsCloset()
        {
            foreach (RoomFixturePlan.Row row in StPetersTavern.FlatFixtures)
            {
                bool bath = row.Kind == Fixture.Toilet || row.Kind == Fixture.BathroomSink || row.Kind == Fixture.Shower;
                // Plan frame: world x = -plan x. The closet is world x below its east wall.
                float worldX = -row.At.x;
                if (bath) Assert.That(worldX, Is.LessThan(StPetersTavern.Rooms.ClosetX0), row.Kind + " inside the closet");
                else Assert.That(worldX, Is.GreaterThan(StPetersTavern.Rooms.ClosetX1), row.Kind + " out in the kitchen");
            }
        }

        // ---- the lamps -----------------------------------------------------------------------------

        [Test]
        public void EveryIndoorLampsPool_StaysInsideTheHouse()
        {
            // Round 6: inside the outer walls, not each room's: the partition has no grass behind it.
            TavernDef def = Def();
            float x0 = -StPetersTavern.Rooms.OuterHalfWidth, x1 = StPetersTavern.Rooms.OuterHalfWidth;
            foreach (StPetersTavern.Piece p in StPetersTavern.Furniture.Where(p => p.Lamp))
            {
                float reach = StPetersTavern.LampReach(p, def);
                Vector2 at = p.Offset + StPetersTavern.GlowFootOffset(p);
                Assert.That(reach, Is.GreaterThan(0.5f), p.Name + " lights something");
                Assert.That(reach, Is.LessThanOrEqualTo(at.y + StPetersTavern.Rooms.OuterHalfDepth + 1e-4f), p.Name + ": not past the front wall");
                if (p.Wall != StPetersTavern.LampWall.Back)
                    Assert.That(reach, Is.LessThanOrEqualTo(StPetersTavern.Rooms.OuterHalfDepth - at.y + 1e-4f), p.Name + ": not past the back wall");
                if (p.Wall != StPetersTavern.LampWall.West)
                    Assert.That(reach, Is.LessThanOrEqualTo(at.x - x0 + 1e-4f), p.Name + ": not past the west wall");
                if (p.Wall != StPetersTavern.LampWall.East)
                    Assert.That(reach, Is.LessThanOrEqualTo(x1 - at.x + 1e-4f), p.Name + ": not past the east wall");
            }
        }

        [Test]
        public void TheBarroomsBackLampsPools_ReachOverThePartition()
        {
            // Round 6: the east back lamp lit a 2.5 m pool when the partition stopped it, and most of the floor was
            // lit by nothing but the evening tint.
            TavernDef def = Def();
            StPetersTavern.Piece east = StPetersTavern.Furniture.Single(p => p.Name == "wall lamp east");
            Vector2 at = east.Offset + StPetersTavern.GlowFootOffset(east);
            Assert.That(StPetersTavern.LampReach(east, def), Is.GreaterThan(StPetersTavern.Rooms.PartitionX0 - at.x + 1f));
        }

        [Test]
        public void ThePartitionIsAWallBase_WithAPostUnderEachLampOnIt()
        {
            StPetersTavern.RoomPiecesRecord rec = StPetersTavern.ReadRoomPieces();
            Assert.That(rec.geometry.partitionStubZ, Is.EqualTo(StPetersTavern.Rooms.PartitionStubZ).Within(Tol));
            Assert.That(rec.geometry.partitionPostZ, Is.EqualTo(StPetersTavern.Rooms.PartitionPostZ).Within(Tol));
            Assert.That(rec.geometry.partitionPostYs, Is.EqualTo(StPetersTavern.Rooms.PartitionPostYs).Within(Tol));
            Assert.That(StPetersTavern.Rooms.PartitionStubZ, Is.LessThan(1f), "a wall base, cut below the sills");

            // Every lamp hung on the partition (either face) hangs on one of its posts, and every post carries one.
            var onPartition = StPetersTavern.Furniture.Where(p => p.Lamp && p.Room != Room.Flat &&
                (p.Wall == StPetersTavern.LampWall.East && p.Room == Room.Public ||
                 p.Wall == StPetersTavern.LampWall.West && p.Room == Room.Backroom)).ToArray();
            Assert.That(onPartition.Select(p => p.Offset.y).OrderBy(y => y),
                        Is.EqualTo(StPetersTavern.Rooms.PartitionPostYs.OrderBy(y => y)).Within(Tol));

            // No post stands in front of the doorway behind the bar: its top's screen row stays south of the
            // doorway's sill.
            foreach (float y in StPetersTavern.Rooms.PartitionPostYs)
                Assert.That(y + 0.15f + StPetersTavern.Rooms.PartitionPostZ * SpriteLightMath.HeightScale,
                            Is.LessThan(StPetersTavern.Rooms.PartitionDoorY0 + StPetersTavern.Rooms.PartitionStubZ * SpriteLightMath.HeightScale),
                            "the post at " + y + " hides the doorway");
        }

        [Test]
        public void EveryGlowInThePrefab_IsAnIndoorLamp_WithItsRoomsReach()
        {
            TavernDef def = Def();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var glows = prefab.GetComponentsInChildren<PreconfiguredLight>(true);
            foreach (StPetersTavern.Piece p in StPetersTavern.Furniture.Where(p => p.Lamp))
            {
                PreconfiguredLight glow = glows.Single(g => g.name == StPetersTavern.GlowId(p));
                Assert.That(glow.GetComponent<SceneLight>().Indoor, Is.True, glow.name + ": the room's colours, not the dusk's");
                Assert.That(glow.ReachOverrideMetres, Is.EqualTo(StPetersTavern.LampReach(p, def)).Within(1e-4f), glow.name);
            }
        }

        [TestCase(20.4f, false, false)] [TestCase(20.5f, false, true)] [TestCase(23.5f, false, true)]
        [TestCase(0.5f, true, true)] [TestCase(0.75f, true, false)] [TestCase(3f, true, false)]
        [TestCase(9f, false, false)] [TestCase(13f, true, true)]
        public void TheFlatIsLit_FromDusk_UntilTheKeeperIsInBed(float hour, bool skyNight, bool lit) =>
            Assert.That(Def().FlatLitAt(hour, skyNight), Is.EqualTo(lit));

        [TestCase(21f, false, 1f)] [TestCase(0.5f, true, 1f)] [TestCase(1f, true, 0f)] [TestCase(9f, false, 0f)]
        public void TheFlatsWindowsOutside_GoOutWhenItsLampsDo(float hour, bool skyNight, float upperGain)
        {
            // The flat's windows are the shell's upper-storey emitters, gated by the flat's own lamps.
            var go = new GameObject("tavern");
            try
            {
                var shell = go.AddComponent<SpriteRenderer>();
                var lamps = go.AddComponent<TavernLamps>();
                lamps.Configure(Def(), new GameObject[0], new GameObject[0], shell);
                lamps.ApplyHour(hour, skyNight);
                HiddenHarbours.Core.EmitterSourceGains.Read(shell, out Vector4 low, out Vector4 high);
                Assert.That(HiddenHarbours.Core.EmitterSourceGains.GainOf(HiddenHarbours.Core.EmitterSourceGains.Upper, low, high),
                            Is.EqualTo(upperGain), $"the flat's windows at {hour}");
                Assert.That(upperGain == 1f, Is.EqualTo(Def().FlatLitAt(hour, skyNight)), "the same hours as the flat's lamps");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- StoreFrontPiece.PutOutAt --------------------------------------------------------------

        [TestCase(0.5f, 0.75f, false)] [TestCase(0.75f, 0.75f, true)] [TestCase(6f, 0.75f, true)]
        [TestCase(11.99f, 0.75f, true)] [TestCase(12f, 0.75f, false)] [TestCase(22f, 0.75f, false)]
        [TestCase(3f, 0f, false)]
        public void PutOutAt_FromItsHourUntilNoon_AndNeverWhenUnset(float hour, float until, bool outNow) =>
            Assert.That(StoreFrontPiece.PutOutAt(hour, until), Is.EqualTo(outNow));
    }
}
