#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE ST PETERS TAVERN</b> (owner, 2026-12-03: "a place for villagers to congregate at night and some
    /// through the day, it's open 12-12"). ONE movable prefab and two named text patches on the scene: the
    /// instance under IslandShops, and its seats and door-yard junction appended to the island's routine tables.
    ///
    /// <para><b>The building is the tavern art drop's</b> (<c>docs/art/st-peters-tavern</c>): the grey shingle
    /// shell with its brown roof, red door and porch hood (<see cref="StPetersTavernShell"/>), the TAVERN board
    /// under two gooseneck lamps on its store front, its windows lit on the shell's own emitter sheet by its hours, and the bar counter, back shelf,
    /// stools, round tables and wall lamps inside (<see cref="Furniture"/>), in a barroom baked to the shell's
    /// own footprint (the room kit's <c>stPetersTavern</c>).</para>
    ///
    /// <para><b>Moving it.</b> Change <see cref="Site"/> and re-run <see cref="ApplyBatch"/>: the instance, the
    /// seats and the junction all follow, because every one of them is derived from the site. Seats and
    /// furniture are offsets from the building's ground centre, in world metres at the shell's facing.</para>
    ///
    /// <para><b>Unstaffed, and nothing for sale.</b> The bar has no keeper until the owner names and dresses one
    /// (<see cref="TavernDef.KeeperStaffed"/>); no goods, no economy. The hours live in the
    /// <see cref="TavernDef"/> asset: <see cref="TavernDoor"/> shuts the door outside them and
    /// <see cref="TavernLamps"/> lights the barroom inside them from dusk.</para>
    /// </summary>
    public static class StPetersTavern
    {
        /// <summary>The room kit's key for the barroom, and the shell's sheet key.</summary>
        public const string RoomKey = StPetersTavernShell.Key;

        /// <summary>The room kit's key for the keeper's flat over the barroom (the same shell, one storey up).</summary>
        public const string UpperRoomKey = StPetersTavernShell.UpperKey;

        /// <summary>The building's GameObject name: what <see cref="TavernDef.BuildingName"/> and the store
        /// front's <c>BuildingName</c> find it by.</summary>
        public const string BuildingName = "tavern";

        public const string PrefabFolder = "Assets/_Project/Prefabs/Buildings/StPeters";
        public const string PrefabPath = PrefabFolder + "/Tavern.prefab";
        public const string DefPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern.st_peters.asset";
        public const string FrontPath = "Assets/_Project/Data/Resources/StoreFronts/StPetersTavernFront.asset";
        public const string PatchFolder = "artifacts/st-peters-tavern";

        /// <summary>The art drop's pieces, beside the shell's sheets.</summary>
        public const string ArtFolder = StPetersTavernShell.Folder;
        public const string InteriorArtFolder = ArtFolder + "/Interior";

        /// <summary>The two gooseneck lamps LeBlanc's board hangs under, unchanged.</summary>
        public const string LampLeftPath = "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront/StoreFront_LampLeft.png";
        public const string LampRightPath = "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront/StoreFront_LampRight.png";

        /// <summary>The cell of the shell drawn with its door to the camera and the road: the art drop's
        /// sidecar puts cell 2's door anchor on the cell's centre line, below the ground pivot.</summary>
        public const int ExteriorFacing = 2;

        /// <summary>The ground centre: on the road west of the green, door turned to the road. Clear of every
        /// path, building and the hearth ring (see the site overview in the hand-back).</summary>
        public static readonly Vector2 Site = new Vector2(-7.25f, 8.6875f);

        /// <summary>The junction the villagers walk to, from the ground centre: a stride out in front of the street
        /// door (the door in the middle of the 12.04 m eave front, the front wall 2.84 m south of centre at the
        /// ground's 0.64 depth scale; round 5 grew the house from 9.52 x 7.44 m).</summary>
        public static readonly Vector2 DooryardOffset = new Vector2(0f, -4.05f);

        /// <summary>How far the junction may sit from a stride in front of the door the room actually has.</summary>
        public const float DooryardToleranceMetres = 0.35f;

        /// <summary>The stride in front of the door the junction stands at.</summary>
        public const float DooryardStrideMetres = 1.2f;

        /// <summary>How far inside the walls every seat must stand, so a person never stands in one.</summary>
        public const float SeatInsetMetres = 0.4f;

        /// <summary>How far off the floor's edge a wall lamp's foot may stand (it hangs ON the back wall).</summary>
        public const float LampInsetMetres = 0f;

        /// <summary>The flame's row in the lit wall lamp's cell, pixels from the cell's top, measured off
        /// InteriorProp_wallLamp_lit.png (its bright rows run 1 to 6). The glow is hung there, so its bloom sits
        /// in the lamp's glass and not in the air in front of the wall.</summary>
        public const float LampFlameRowFromTopPx = 4f;

        /// <summary>The interior art drop's pixels per metre (its sheets are sliced at this).</summary>
        public const int ArtPixelsPerMetre = 32;

        /// <summary>Which village light the wall lamps carry. Not the window glow: its 2700 K amber, laid over the
        /// barroom's brown boards under the evening grade, read as a red wash in the 21:00 plate. Not the 4300 K
        /// work lamp either: the evening grade is already orange, and a lamp that multiplies the room by its own
        /// warm colour on top of it washed floor, tables and people into one orange in the round-3 21:00 plate.
        /// The 5600 K flood is nearly neutral, so it lifts the room's own colours and leaves the warmth to the
        /// grade. Since lamps burn their kind's colour (<see cref="LampKind"/>), the preset keeps the fitting and the falloff and the kind sets the colour. Its brightness and reach are the tavern's data (<see cref="TavernDef.LampGlowIntensityScale"/>,
        /// <see cref="TavernDef.LampGlowReachMetres"/> and the door-end pair's own two).</summary>
        public const LightPresets.Kind LampGlowPreset = LightPresets.Kind.Floodlight;

        /// <summary>What kind of lamp the wall lamps are (main's lamp colours by kind, <see cref="LampPalette"/>): an old
        /// public room's warm incandescent bulbs. The colour is the palette's row for the kind, not one of the tavern's own;
        /// the preset above still sets the fitting, the bloom and the falloff.</summary>
        public const LampType LampKind = LampType.Incandescent;

        /// <summary>The wall lamps' glows are named from this, the prefix their mount is listed under in
        /// Resources/LampMounts (a lamp on a wall facing the camera).</summary>
        public const string LampGlowIdPrefix = "light.st_peters.tavern_wall_lamp_";

        /// <summary>The door-end lamps on the west and east walls, each listed in Resources/LampMounts as a lamp on
        /// a wall facing across the room.</summary>
        public const string WestWallLampGlowIdPrefix = "light.st_peters.tavern_west_wall_lamp_",
                            EastWallLampGlowIdPrefix = "light.st_peters.tavern_east_wall_lamp_";

        public static Vector2 Dooryard => Site + DooryardOffset;

        /// <summary>
        /// How far off the drawn bar-head road's centre, on its sea side, the walk in from the green passes the front
        /// (<see cref="StPetersRoutines.TavernBends"/>). The road as drawn runs under the post lantern by the step and
        /// past the downspout's rain barrel at the east corner, with the kegs and crate by the delivery door just above
        /// it; out here a walker's feet clear all of them by a foot radius and skin and stay inside the road's 1.5 m
        /// (clip 2 had walkers through the kegs; clip 3 had Basil's line 0.75 m in front of the kegs, brushing them).
        /// </summary>
        public const float FrontPassOffsetMetres = 0.7f;

        /// <summary>Along the road from its point in front of the door toward the green: where the walk is out at
        /// <see cref="FrontPassOffsetMetres"/> (just past the post lantern, 1.3 m along), and where it turns back to
        /// the road's line (past the rain barrel, 6 m along, by a stride).</summary>
        public const float FrontPassFromMetres = 1.6f, FrontPassToMetres = 6.6f;

        /// <summary>The post lantern beside the door step and the downspout's rain barrel at the east corner, where
        /// their feet stand on the ground (measured off the 17:26 frame of the front at the game lens, ±0.05 m: both are
        /// painted with the house, not placed pieces, so no other data names them), and how far round each foot reaches.
        /// Read by the lane tests that keep walkers clear of them.</summary>
        public static readonly Vector2 PostLanternOffset = new Vector2(1.24f, -4.54f),
                                       RainBarrelOffset = new Vector2(5.57f, -3.07f);
        public const float PostLanternFootRadiusMetres = 0.13f, RainBarrelFootRadiusMetres = 0.31f;

        /// <summary>
        /// The barroom's aisle, as a y offset from the ground centre: the clear strip between the round tables'
        /// tops (y -1.35 + 0.62) and the bar stools (y 0.8 - 0.2). A seat is walked to from the door straight up to
        /// the aisle, along it, then straight to the seat, so nobody walks through a table (promo clip 2).
        /// </summary>
        public const float AisleY = -0.05f;

        /// <summary>The way across the barroom from the door to a ground-floor seat, door end first, as offsets
        /// from the ground centre: up the middle (the door is on the centre line) to the aisle, then along it to
        /// under the seat. Null for the keeper's places, which are walked to from behind the bar and the stair.</summary>
        public static Vector2[] InsideWayOffsets(Seat s)
        {
            if (s.Level != 0) return null;
            // A table seat: up the middle to the aisle, along it to over her stool, down beside the table to the stool,
            // then the station (her feet, half a stride in toward the table) is the last step, as she sits back onto
            // it. Straight down to the station would cut across the table's top.
            if (StoolOf(s) is Vector2 stool)
                return new[] { new Vector2(0f, AisleY), new Vector2(stool.x, AisleY), stool };
            // A seat: up the middle to the aisle, then along it to under the place.
            // The stage the same way: up to the aisle and along it to under the stage's front; each player's own
            // spot on it is the band part's to say (TavernBandDef), and the dance floor between is clear.
            if (Seats.Any(seat => seat.Id == s.Id) || Stage.Any(st => st.Id == s.Id))
                return new[] { new Vector2(0f, AisleY), new Vector2(s.Offset.x, AisleY) };
            // Behind the bar: up to the aisle west of the counter, then north past the counter's west end (between
            // it and the stage's east end) to the line he stands on. The walk up to his flat goes by the staff door and
            // never uses it.
            Vector2[] behindTheBar = { new Vector2(BehindBarWayX, AisleY), new Vector2(BehindBarWayX, KeeperPostOffset.y) };
            if (s.Id == StPetersRoutines.StationTavernKeeper) return behindTheBar;
            // The stove: THROUGH his place behind the bar, then east along it and through the staff door. Its way
            // begins as his does, so between the two he walks only the part they do not share (RoutinePlanner):
            // along behind the counter and through the doorway, never back out into the room.
            if (s.Id == StPetersRoutines.StationTavernStove)
                return behindTheBar.Concat(new[] { KeeperPostOffset }).ToArray();
            return null;
        }

        /// <summary>Where the keeper stands behind the bar: on the counter's column, between it and the back bar.</summary>
        public static Vector2 KeeperPostOffset => new Vector2(BarCounterX, 2.05f);

        /// <summary>The line the way behind the bar runs north on: half a walker's pass west of the counter's west
        /// end, so his feet clear it (the stage stops further west still).</summary>
        public static float BehindBarWayX =>
            BarCounterX - BarCounter.FootW * 0.5f - StPetersTavernKit.WalkerPassMetres * 0.5f;

        /// <summary>The counter's column (its row is <see cref="BarCounterY"/>), the keeper's post's column too.</summary>
        public const float BarCounterX = 1.77f;

        /// <summary>
        /// <b>The tavern's kitchen stove</b>: the room kit's own Stove (the same piece as the flat's upstairs), stood
        /// on the ground floor for the keeper to cook at while the bar is open. The barroom's back wall behind the
        /// counter has no room for it (the kit's back bar runs from the stage's east end to within half a metre of
        /// the partition, and that half metre is the way to the staff door), so it stands just through the staff
        /// door, on the backroom's back wall between the doorway and the tool shelf: its back on the wall's foot,
        /// its west end clear of the doorway by half a walker's pass. The tool shelf moved east to make the room.
        /// Not interactive for the player's cooking any differently from the flat's: its interact id is its own.
        /// </summary>
        public static readonly RoomFixturePlan.Row BarStove =
            new RoomFixturePlan.Row(StoveBuildingKey, ShopsRootName, BuildingName, RoomKey, null, 0, RoomFixturePlan.Kind.Stove,
                                    new Vector2(-StoveCentreX, -StoveCentreYOffset / SpriteLightMath.GroundDepthScale),
                                    RoomFixturePlan.Compass.South, RoomFixturePlan.Wall.Back);

        /// <summary>The id part of the ground-floor stove: <c>fixture.st_peters.tavern_kitchen.stove</c>, apart from
        /// the flat's <c>fixture.st_peters.tavern.stove</c>.</summary>
        public const string StoveBuildingKey = "tavern_kitchen";

        /// <summary>The stove's column, an x offset from the ground centre: its west corner a walker's whole pass from the
        /// partition's end at the staff doorway (so a man coming through turns south past it), its east end short of
        /// the stair.</summary>
        public const float StoveCentreX = 4.0f;

        /// <summary>
        /// <b>The backroom's tool shelf</b> (the placement pass): in the south-east corner, its back on the FRONT
        /// wall's inside face and its east end on the east wall, its shelves open to the room (facing north,
        /// <see cref="ToolShelfFacing"/>, so the camera sees its back), clear of the stair's foot landing.
        ///
        /// <para>Where it could not go. Face-on against a back wall: the backroom's back wall has no free run of
        /// 1.14 m (the staff doorway's pass, the stove and the stair take all but 0.45 m and 0.6 m), and the barroom's
        /// back wall is the stage, the bar and the back bar. End-on against the east wall south of the stair (the
        /// last place): a man the stair sets down at its foot has his feet 0.7 m below his pivot, in the corner it
        /// filled, and its collider pushed him off the landing; the corner south of his feet is 0.52 m, the shelf
        /// end-on 0.73 m. Along the front wall it is 0.19 m deep, so it fits south of his feet with room over.
        /// <see cref="CheckTheShelf"/> holds every one of these.</para>
        /// </summary>
        public const int ToolShelfFacing = 4;

        /// <summary>Where the tool shelf stands: its back on the front wall's inside face, its east end on the east
        /// wall's.</summary>
        public static Vector2 ToolShelfOffset
        {
            get
            {
                (Vector2 half, _) = ToolShelfHalfAndWall;
                return new Vector2(Rooms.OuterHalfWidth - Rooms.WallThickness - half.x,
                                   -(Rooms.OuterHalfDepth - Rooms.WallThickness) + half.y);
            }
        }

        /// <summary>The tool shelf's floor half extents as it faces, and which inside wall face its back is on
        /// (0 back, 2 east, 4 front, 6 the partition's east face): a piece's facing names the wall its back is to
        /// (facing 0 shows the camera its front from the back wall; the east-wall lamps are facing 2).</summary>
        static (Vector2 half, int wall) ToolShelfHalfAndWall
        {
            get
            {
                bool across = ToolShelfFacing % 4 == 0;
                var half = new Vector2(across ? ToolShelf.FootW : ToolShelf.FootD,
                                       (across ? ToolShelf.FootD : ToolShelf.FootW) * SpriteLightMath.GroundDepthScale) * 0.5f;
                return (half, ToolShelfFacing);
            }
        }

        /// <summary>The tool shelf's floor box (min, max), offsets from the ground centre, as it faces.</summary>
        public static (Vector2 min, Vector2 max) ToolShelfBox
        {
            get
            {
                (Vector2 half, _) = ToolShelfHalfAndWall;
                return (ToolShelfOffset - half, ToolShelfOffset + half);
            }
        }

        /// <summary>Where a stair sets a man down, or where he stands to climb it, on the ground floor: offsets from
        /// the ground centre, read off the prefab stood at <see cref="Site"/> (each up-stair, and each landing on the
        /// ground floor). These are his PIVOT; his feet are <see cref="StPetersTavernKit.WalkerFootBelowPivotMetres"/>
        /// below it.</summary>
        public static List<(string what, Vector2 at)> GroundStairPoints()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                         ?? throw new Refusal($"no prefab at {PrefabPath}.");
            var go = (GameObject)Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(Site.x, Site.y, 0f);
                var points = new List<(string, Vector2)>();
                foreach (InteriorStair s in go.GetComponentsInChildren<InteriorStair>(true))
                {
                    if (s.FromLevel == 0) points.Add(($"the foot of '{s.name}'", (Vector2)s.transform.position - Site));
                    if (s.ToLevel == 0 && s.Landing != null)
                        points.Add(($"the landing of '{s.name}'", (Vector2)s.Landing.position - Site));
                }
                if (points.Count == 0) throw new Refusal("the tavern has no stair on the ground floor to check the shelf against.");
                return points;
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>
        /// Refuses a tool shelf that is not inside the backroom with its back on a wall face, or that overlaps the
        /// stair's run, the stove, any other solid piece of the tavern's own or the kit's, or stands less than half a
        /// walker's pass from any ground-floor place (seats, posts, the street door, the staff doorway), or that
        /// comes within a walker's foot and skin of his FEET at any stair's foot or landing, or on the way from the
        /// staff doorway to the stair's foot. Returns a summary.
        /// </summary>
        public static string CheckTheShelf()
        {
            (Vector2 min, Vector2 max) = ToolShelfBox;
            static bool Overlap(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1) => a0.x < b1.x && a1.x > b0.x && a0.y < b1.y && a1.y > b0.y;
            float eastInside = Rooms.OuterHalfWidth - Rooms.WallThickness;
            float frontInside = -(Rooms.OuterHalfDepth - Rooms.WallThickness);
            if (min.x < Rooms.PartitionX1 - 1e-4f || max.x > eastInside + 1e-4f || min.y < frontInside - 1e-4f || max.y > StPetersTavernKit.BackWallFootY + 1e-4f)
                throw new Refusal($"the tool shelf ({min}..{max}) is not inside the backroom.");
            (_, int wall) = ToolShelfHalfAndWall;
            float off = wall switch
            {
                0 => max.y - StPetersTavernKit.BackWallFootY,
                2 => max.x - eastInside,
                4 => min.y - frontInside,
                6 => min.x - Rooms.PartitionX1,
                _ => float.PositiveInfinity,
            };
            if (Mathf.Abs(off) > 1e-3f) throw new Refusal($"the tool shelf's back is not on a wall (facing {ToolShelfFacing}).");
            if (Overlap(min, max, new Vector2(Rooms.StairX0, Rooms.StairY0), new Vector2(Rooms.StairX1, Rooms.StairY1)))
                throw new Refusal("the tool shelf overlaps the stair's run.");
            if (Overlap(min, max, StoveBox.min, StoveBox.max)) throw new Refusal("the tool shelf overlaps the stove.");
            float k = SpriteLightMath.GroundDepthScale;
            foreach (Piece own in Furniture)
            {
                if (!own.Solid || own.Level != 0 || own.Name == "tool shelf") continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * k) * 0.5f;
                if (Overlap(min, max, own.Offset - half, own.Offset + half)) throw new Refusal($"the tool shelf overlaps the tavern's {own.Name}.");
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
                if (kit.Piece.Level == 0 && kit.Walls.Count > 0 && Overlap(min, max, kit.FootMin, kit.FootMax))
                    throw new Refusal($"the tool shelf overlaps the kit's {kit.Piece.Name}.");
            foreach (var (what, at, level) in StPetersTavernKit.StandingPoints())
            {
                if (level != 0) continue;
                float gap = StPetersTavernKit.GapToBox(at, min, max);
                if (gap < StPetersTavernKit.WalkerPassMetres * 0.5f)
                    throw new Refusal($"the tool shelf stands {gap:0.00} m from {what}: a person there would be in it.");
            }
            // His feet, where every stair sets him down or he stands to climb, and all along his way from the staff
            // doorway to the stair's foot: the foot circle and its skin must not touch the shelf, or the physics
            // pushes him off the landing.
            var feetDown = new Vector2(0f, StPetersTavernKit.WalkerFootBelowPivotMetres);
            float feetClear = StPetersTavernKit.WalkerFootRadiusMetres + StPetersTavernKit.WalkerSkinMetres;
            float nearest = float.PositiveInfinity;
            foreach (var (what, at) in GroundStairPoints())
            {
                float gap = StPetersTavernKit.GapToBox(at - feetDown, min, max);
                if (gap < feetClear)
                    throw new Refusal($"the tool shelf comes {gap:0.00} m from his feet at {what} (needs {feetClear:0.00}): it would push him off it.");
                Vector2 from = PartitionDoorwayOffset - feetDown, to = at - feetDown;
                const int steps = 64;
                for (int i = 0; i <= steps; i++)
                {
                    float onWay = StPetersTavernKit.GapToBox(Vector2.Lerp(from, to, i / (float)steps), min, max);
                    if (onWay < feetClear)
                        throw new Refusal($"the tool shelf comes {onWay:0.00} m from his feet on the way from the staff doorway to {what}.");
                    nearest = Mathf.Min(nearest, onWay);
                }
            }
            return $"the tool shelf at ({ToolShelfOffset.x:0.###}, {ToolShelfOffset.y:0.###}) facing {ToolShelfFacing}, its back on a wall, clear of the stair, every piece and place, and {nearest:0.00} m from his feet at the stair's foot and on his way to it";
        }

        /// <summary>The stove's footprint as it stands on the back wall: across the wall, and out from it in floor
        /// metres (the plan's depth at the ground's depth scale).</summary>
        public static Vector2 StoveFoot =>
            new Vector2(RoomFixturePlan.FootprintOf(BarStove).x, RoomFixturePlan.FootprintOf(BarStove).y * SpriteLightMath.GroundDepthScale);

        /// <summary>The stove's centre row: its back on the back wall's foot. (The plan gives a counter piece as it
        /// stands on a side wall, its depth first: <see cref="RoomFixturePlan.Footprint"/>'s x.)</summary>
        public static float StoveCentreYOffset =>
            StPetersTavernKit.BackWallFootY - RoomFixturePlan.Footprint(RoomFixturePlan.Kind.Stove).x * SpriteLightMath.GroundDepthScale * 0.5f;

        /// <summary>The stove's centre, an offset from the ground centre: where its piece stands.</summary>
        public static Vector2 StoveOffset => new Vector2(StoveCentreX, StoveCentreYOffset);

        /// <summary>The stove's floor box (min, max), offsets from the ground centre.</summary>
        public static (Vector2 min, Vector2 max) StoveBox => (StoveOffset - StoveFoot * 0.5f, StoveOffset + StoveFoot * 0.5f);

        /// <summary>Where the keeper stands to cook: in front of the stove by half a walker's pass (his feet clear
        /// it), on its middle, facing it (north, his back to the room).</summary>
        public static Vector2 StoveStandOffset =>
            new Vector2(StoveCentreX, StoveBox.min.y - StPetersTavernKit.WalkerPassMetres * 0.5f);

        /// <summary>Facing the stove on the back wall: north (0 north, clockwise).</summary>
        public const float StoveStandHeading = 0f;

        /// <summary>The ground-floor stove's GameObject name under the barroom's furniture root (the kit's own
        /// fixture name, as the flat's is upstairs).</summary>
        public static string StoveName => InteriorFixturePlacement.SiteOf(BarStove).Name;

        /// <summary>
        /// Refuses a stove that would stand in anyone's way: its box less than half a walker's pass from any place a
        /// person is sent to or stands on the ground floor (the seats, the keeper's posts, the street door, the staff
        /// doorway; its own stand excepted), over any solid piece of the tavern's own or the furniture kit's, over
        /// the stair's run, or outside the backroom. Returns a one-line summary.
        /// </summary>
        public static string CheckTheStove()
        {
            (Vector2 min, Vector2 max) = StoveBox;
            float k = SpriteLightMath.GroundDepthScale;
            (float x0, float x1) = Rooms.Span(TavernRoom.Backroom);
            if (min.x < x0 || max.x > Rooms.OuterHalfWidth - Rooms.WallThickness || max.y > StPetersTavernKit.BackWallFootY + 1e-4f)
                throw new Refusal($"the stove ({min}..{max}) is not inside the backroom.");
            // Through the staff doorway a walker turns south between the partition's end and the stove: the two must be a
            // whole pass apart.
            float pinch = StPetersTavernKit.GapToBox(new Vector2(Rooms.PartitionX1, Rooms.PartitionDoorY0), min, max);
            if (pinch < StPetersTavernKit.WalkerPassMetres)
                throw new Refusal($"the stove is {pinch:0.00} m from the partition's end at the staff doorway: nobody passes.");
            foreach (var (what, at, level) in StPetersTavernKit.StandingPoints())
            {
                if (level != 0 || what == StPetersRoutines.StationTavernStove) continue;
                float gap = StPetersTavernKit.GapToBox(at, min, max);
                if (gap < StPetersTavernKit.WalkerPassMetres * 0.5f)
                    throw new Refusal($"the stove stands {gap:0.00} m from {what}: a person there would be in it.");
            }
            static bool Overlap(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1) => a0.x < b1.x && a1.x > b0.x && a0.y < b1.y && a1.y > b0.y;
            foreach (Piece own in Furniture)
            {
                if (!own.Solid || own.Level != 0) continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * k) * 0.5f;
                if (Overlap(min, max, own.Offset - half, own.Offset + half)) throw new Refusal($"the stove overlaps the tavern's {own.Name}.");
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
                if (kit.Piece.Level == 0 && kit.Walls.Count > 0 && Overlap(min, max, kit.FootMin, kit.FootMax))
                    throw new Refusal($"the stove overlaps the kit's {kit.Piece.Name}.");
            if (Overlap(min, max, new Vector2(Rooms.StairX0, Rooms.StairY0), new Vector2(Rooms.StairX1, Rooms.StairY1)))
                throw new Refusal("the stove overlaps the stair's run.");
            return $"the stove at ({StoveOffset.x:0.###}, {StoveOffset.y:0.###}) clear of every ground-floor place, piece and the stair";
        }

        /// <summary>The band's stage and dance floor as boxes (min, max), offsets from the ground centre: the band's
        /// rectangles measured from <see cref="StageStationOffset"/>.</summary>
        public static (Vector2 min, Vector2 max) StageBox(TavernBandDef band) => BoxOf(band.StageArea);
        public static (Vector2 min, Vector2 max) DanceFloorBox(TavernBandDef band) => BoxOf(band.DanceFloor);
        static (Vector2 min, Vector2 max) BoxOf(Rect r) => (StageStationOffset + r.min, StageStationOffset + r.max);

        /// <summary>The tavern's band as authored (its stage, dance floor and spots).</summary>
        public static TavernBandDef LoadBand() =>
            AssetDatabase.LoadAssetAtPath<TavernBandDef>(BandPath) ?? throw new Refusal($"no band at {BandPath}.");

        /// <summary>
        /// Refuses a stage or a dance floor that is not what the room needs: the stage not on the barroom's north
        /// wall's foot, the dance floor not straight in front of it, either one outside the barroom, any solid piece
        /// or stool standing on either (the stage's own stools excepted, on the stage only), any seat or post on
        /// either (the stage's own station on its front edge excepted), a band part's spot off the stage or a dance
        /// spot off the floor, or a seated part with no stage stool under it. Returns a one-line summary.
        /// </summary>
        public static string CheckTheStage(TavernBandDef band)
        {
            const float Edge = 1e-3f;
            float k = SpriteLightMath.GroundDepthScale;
            (Vector2 s0, Vector2 s1) = StageBox(band);
            (Vector2 d0, Vector2 d1) = DanceFloorBox(band);
            float west = -Rooms.OuterHalfWidth + Rooms.WallThickness;
            foreach ((string what, Vector2 a, Vector2 b) in new[] { ("stage", s0, s1), ("dance floor", d0, d1) })
                if (a.x < west - Edge || b.x > Rooms.PartitionX0 + Edge || a.y < -Rooms.OuterHalfDepth || b.y > StPetersTavernKit.BackWallFootY + Edge)
                    throw new Refusal($"the {what} ({a}..{b}) is not inside the barroom.");
            if (Mathf.Abs(s1.y - StPetersTavernKit.BackWallFootY) > Edge)
                throw new Refusal($"the stage's back ({s1.y}) is not on the north wall's foot ({StPetersTavernKit.BackWallFootY}).");
            if (Mathf.Abs(d1.y - s0.y) > Edge || d0.x < s0.x - Edge || d1.x > s1.x + Edge)
                throw new Refusal("the dance floor is not straight in front of the stage.");
            if (Mathf.Abs(StageStationOffset.y - s0.y) > Edge || StageStationOffset.x < s0.x || StageStationOffset.x > s1.x)
                throw new Refusal("the stage's station is not on its front edge.");

            static bool Overlap(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1) => a0.x < b1.x && a1.x > b0.x && a0.y < b1.y && a1.y > b0.y;
            int checkedPieces = 0;
            foreach (Piece own in Furniture)
            {
                if (own.Level != 0 || own.Lamp) continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * k) * 0.5f;
                Vector2 a = own.Offset - half, b = own.Offset + half;
                checkedPieces++;
                if (Overlap(a, b, d0, d1)) throw new Refusal($"the tavern's {own.Name} stands on the dance floor.");
                bool stageStool = StageStoolNames.Contains(own.Name);
                if (Overlap(a, b, s0, s1) && !stageStool) throw new Refusal($"the tavern's {own.Name} stands on the stage.");
                if (stageStool && (a.x < s0.x || b.x > s1.x || a.y < s0.y || b.y > s1.y))
                    throw new Refusal($"the {own.Name} is not wholly on the stage.");
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
            {
                if (kit.Piece.Level != 0 || kit.Piece.How == StPetersTavernKit.Mount.Wall || kit.Piece.How == StPetersTavernKit.Mount.OnTop) continue;
                checkedPieces++;
                Vector2 a = kit.FootMin, b = kit.FootMax;
                if (Overlap(a, b, d0, d1) || Overlap(a, b, s0, s1) || (a == b && (Inside(a, d0, d1) || Inside(a, s0, s1))))
                    throw new Refusal($"the kit's {kit.Piece.Name} stands on the stage or the dance floor.");
            }
            if (Overlap(StoveBox.min, StoveBox.max, d0, d1) || Overlap(StoveBox.min, StoveBox.max, s0, s1))
                throw new Refusal("the stove stands on the stage or the dance floor.");
            foreach (Seat s in AllStations)
            {
                if (s.Level != 0 || s.Id == StPetersRoutines.StationTavernStage) continue;
                if (Inside(s.Offset, d0, d1) || Inside(s.Offset, s0, s1))
                    throw new Refusal($"{s.Id} is a place on the stage or the dance floor.");
            }
            foreach (NpcBandActivityDef part in band.Players)
            {
                Vector2 at = StageStationOffset + part.OffsetFromStation;
                if (!Inside(at, s0, s1)) throw new Refusal($"{part.Id} plays off the stage, at {at}.");
                if (part.Seated && !Furniture.Any(p => StageStoolNames.Contains(p.Name) && Vector2.Distance(p.Offset, at) < 0.01f))
                    throw new Refusal($"{part.Id} sits, but no stage stool stands at {at}.");
            }
            foreach (NpcDanceActivityDef spot in band.Dancers)
            {
                Vector2 at = StageStationOffset + spot.OffsetFromStation;
                if (!Inside(at, d0, d1)) throw new Refusal($"{spot.Id} dances off the floor, at {at}.");
            }
            return $"the stage ({s0.x:0.##}..{s1.x:0.##}, {s0.y:0.##}..{s1.y:0.##}) and the dance floor ({d0.x:0.##}..{d1.x:0.##}, " +
                   $"{d0.y:0.##}..{d1.y:0.##}) clear of {checkedPieces} piece(s) and every place";
        }

        static bool Inside(Vector2 p, Vector2 min, Vector2 max) => p.x >= min.x && p.x <= max.x && p.y >= min.y && p.y <= max.y;

        /// <summary>One seat: an offset from the ground centre and the way the sitter faces (0 = north,
        /// clockwise).</summary>
        public readonly struct Seat
        {
            public readonly string Id;
            public readonly Vector2 Offset;
            public readonly float Heading;
            public readonly string Why;
            /// <summary>Which storey: 0 the barroom and backroom, 1 the flat. A flat station's offset is from the
            /// flat's own ground centre, and its row stands it where the flat is drawn (<see cref="UpperLift"/>).</summary>
            public readonly int Level;

            public Seat(string id, Vector2 offset, float heading, string why, int level = 0)
            {
                Id = id; Offset = offset; Heading = heading; Why = why; Level = level;
            }
        }

        /// <summary>The six seats the villagers' days name, each on a stool in <see cref="Furniture"/> (there are more
        /// seats than people: the room is laid for a busier night than the island has). The bar runs along the
        /// backroom partition east of the door. Since the stage took the back wall where the two booths stood, the
        /// table seats A and B are the two stools of the round table by the door (the sitters face each other
        /// across it, and the dance floor and the stage beyond it), and C is the west stool of the round table by the
        /// east window.</summary>
        public static readonly Seat[] Seats =
        {
            // The bar's three places are where a drinker STANDS at the counter, beside the stools rather than in
            // them (promo clip 2: stood on a stool's spot he was drawn between the stool and the counter): in the
            // two gaps between the stools and at the row's west end, facing the keeper. Nobody can sit yet (no skin
            // carries a seated clip); when one does, a stool seat is a station of its own.
            new Seat(StPetersRoutines.StationTavernBarA, new Vector2(BarStandWestGapX, 0.8f), 0f, "standing at the bar between the west and middle stools"),
            new Seat(StPetersRoutines.StationTavernBarB, new Vector2(BarStandEastGapX, 0.8f), 0f, "standing at the bar between the middle and east stools"),
            new Seat(StPetersRoutines.StationTavernBarC, new Vector2(BarStandWestEndX, 0.8f), 0f, "standing at the bar's west end, beside the west stool"),
            // A table seat's station is where the sitter's FEET are: her stool's seat is behind them (the placement
            // pass, SeatBehindFeetMetres), so the station stands that far ahead of its stool, toward the table.
            new Seat(StPetersRoutines.StationTavernTableA, FeetFor(new Vector2(DoorTableX - TableStoolAcross, DoorTableY), 90f), 90f, "the round table by the door, its west stool"),
            new Seat(StPetersRoutines.StationTavernTableB, FeetFor(new Vector2(DoorTableX + TableStoolAcross, DoorTableY), 270f), 270f, "the round table by the door, its east stool"),
            new Seat(StPetersRoutines.StationTavernTableC, FeetFor(new Vector2(EastTableX - TableStoolAcross, EastTableY), 90f), 90f, "the round table by the east window, its west stool"),
        };

        /// <summary>The seats a villager sits down on, each at a round table's stool: their stations are her feet,
        /// <see cref="SeatBehindFeetMetres"/> ahead of the stool.</summary>
        public static readonly string[] TableSeatIds =
            { StPetersRoutines.StationTavernTableA, StPetersRoutines.StationTavernTableB, StPetersRoutines.StationTavernTableC };

        /// <summary>
        /// How far behind a seated figure's feet (its ground point) its seat is, metres. The rig 12 seated clips put
        /// the pelvis on a seat behind the feet, the feet staying where idle has them (rig12 poses.js seatPose); the
        /// tavern clips' gameplay sidecars give that seat as <c>surface.seat.at</c>, from 0.315 m (cutter, nan) to
        /// 0.394 m (deckboss) behind for the grown builds (docs/art/rigs/character/rig12-tavern-clips/gameplay). A
        /// station on the stool itself drew every sitter that far back off it (Bernadette west of her stool top at the
        /// east table, Eileen east of hers at the door table). The middle of the grown range lands every grown sitter's
        /// seat within 0.04 m of the stool's middle, well inside its 0.2 m top (a test reads the sidecars).
        /// </summary>
        public const float SeatBehindFeetMetres = HiddenHarbours.Core.SeatSorting.SeatBehindFeetMetres;

        /// <summary>The way a heading faces on the floor (0 north, clockwise), as a unit vector. The tavern's seats face
        /// along the compass only, so it is exact.</summary>
        public static Vector2 Ahead(float heading)
        {
            switch (Mathf.RoundToInt(Mathf.Repeat(heading, 360f)))
            {
                case 0: return Vector2.up;
                case 90: return Vector2.right;
                case 180: return Vector2.down;
                case 270: return Vector2.left;
                default:
                    float r = heading * Mathf.Deg2Rad;
                    return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            }
        }

        /// <summary>Where a sitter's feet are for the stool at <paramref name="stool"/>, facing <paramref name="heading"/>.</summary>
        public static Vector2 FeetFor(Vector2 stool, float heading) => stool + Ahead(heading) * SeatBehindFeetMetres;

        /// <summary>The stool under a table seat's sitter (null for any other station).</summary>
        public static Vector2? StoolOf(Seat s) =>
            TableSeatIds.Contains(s.Id) ? s.Offset - Ahead(s.Heading) * SeatBehindFeetMetres : (Vector2?)null;

        /// <summary>The round table by the door, moved south-east out of the dance floor (it stood at -3.6, -1.35, whose
        /// top reached into the floor), and the one by the east window; each has a stool either side.</summary>
        public const float DoorTableX = -3.0f, DoorTableY = -1.75f, EastTableX = 1.7f, EastTableY = -1.35f;

        /// <summary>How far a round table's stool stands from the table's centre, east and west.</summary>
        public const float TableStoolAcross = 0.85f;

        // ---- the stage and the dance floor ----------------------------------------------------------------

        /// <summary>The stage's station: the middle of its front edge (the north wall's stage runs from here back to
        /// the wall's foot). The stage's and the dance floor's rectangles are the band's data
        /// (<see cref="TavernBandDef.StageArea"/>, <see cref="TavernBandDef.DanceFloor"/>), measured from here.</summary>
        public static readonly Vector2 StageStationOffset = new Vector2(-2.97f, 1.52f);

        /// <summary>The stage's place: where the band's blocks send the players, its front middle, facing the room.</summary>
        public static readonly Seat[] Stage =
        {
            new Seat(StPetersRoutines.StationTavernStage, StageStationOffset, 180f,
                     "the front of the stage on the north wall, where the band takes its places"),
        };

        /// <summary>The band's asset: its stage and dance floor rectangles and its parts' spots.</summary>
        public const string BandPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern_band.st_peters.asset";

        /// <summary>The stools the seated players sit on, on the stage: the tavern's own stool (no new art), one under
        /// each seated part's spot (a test holds the two together).</summary>
        public static readonly string[] StageStoolNames = { "stage stool west", "stage stool middle", "stage stool east" };

        /// <summary>The stage stools' row: far enough off the wall's foot that a seated player's back clears it.</summary>
        public const float StageStoolY = 2.15f;

        /// <summary>The stage's west player's column (the bodhran) and its east one's (the guitar), offsets from the
        /// ground centre. The west one stood at -4.845, its stool against the hearth's chimney on the west wall, the
        /// player squeezed into the corner (the placement pass): 0.3 m east of that she clears the stone.</summary>
        public const float StageWestPlayerX = -4.545f, StageEastPlayerX = -1.095f;

        /// <summary>The four players' columns, west to east (bodhran, accordion, fiddle, guitar), evenly spaced between
        /// <see cref="StageWestPlayerX"/> and <see cref="StageEastPlayerX"/>. The band's parts' spots
        /// (tavern_band.st_peters) are these, measured from the stage's station.</summary>
        public static float StagePlayerX(int i) =>
            StageWestPlayerX + (StageEastPlayerX - StageWestPlayerX) * i / 3f;

        /// <summary>The keeper's places: behind the bar, facing the room, and the foot of his stair in the backroom
        /// (round 5, when the routine engine had no storeys); and since round 8 his rooms upstairs in the flat, on
        /// storey 1: by his bed, at his stove, and in his armchair. Nobody else is sent up there.</summary>
        public static readonly Seat[] Posts =
        {
            new Seat(StPetersRoutines.StationTavernKeeper, KeeperPostOffset, 180f,
                     "behind the bar, between the counter and the back bar, facing the room"),
            new Seat(StPetersRoutines.StationHomeTavern, new Vector2(5.3f, -1.2f), 0f,
                     "the foot of the stair in the backroom, up to the flat over the barroom"),
            new Seat(StPetersRoutines.StationTavernFlatBed, new Vector2(-3.5f, -0.9f), 270f,
                     "upstairs in the flat, beside his bed", level: 1),
            new Seat(StPetersRoutines.StationTavernFlatKitchen, new Vector2(3.0f, 1.75f), 0f,
                     "upstairs in the flat, at his own stove on the north wall", level: 1),
            new Seat(StPetersRoutines.StationTavernFlatArmchair, new Vector2(1.9f, -1.55f), 90f,
                     "upstairs in the flat, in the west armchair by the front window", level: 1),
            // While the bar is open he goes through the staff door now and then to see to the stove, and back.
            new Seat(StPetersRoutines.StationTavernStove, StoveStandOffset, StoveStandHeading,
                     "at the kitchen stove just through the staff door behind the bar, seeing to the pot"),
        };

        /// <summary>The ground floor's way to the stair, from the barroom: the partition's doorway behind the bar
        /// (its middle), then the stair's foot, which the builder reads off the up-stair.</summary>
        public static Vector2 PartitionDoorwayOffset =>
            new Vector2((Rooms.PartitionX0 + Rooms.PartitionX1) * 0.5f, (Rooms.PartitionDoorY0 + Rooms.OuterHalfDepth) * 0.5f);

        /// <summary>Where the stair is, read off the stood prefab: the up-stair (the foot, on the ground floor), the
        /// down-stair (the head, where the flat is drawn) and how far up the screen the flat stands.</summary>
        public readonly struct StairFacts
        {
            public readonly Vector2 FootOffset, HeadOffset, Lift;
            public StairFacts(Vector2 footOffset, Vector2 headOffset, Vector2 lift)
            {
                FootOffset = footOffset; HeadOffset = headOffset; Lift = lift;
            }
        }

        /// <summary>Read <see cref="StairFacts"/> off a stood tavern whose root is at <paramref name="site"/>.</summary>
        public static StairFacts StairFactsOf(BuildingInterior interior, Vector2 site)
        {
            InteriorStair up = null, down = null;
            foreach (InteriorStair s in interior.GetComponentsInChildren<InteriorStair>(true))
            {
                if (s.FromLevel == 0 && s.ToLevel == 1 && up == null) up = s;
                if (s.FromLevel == 1 && s.ToLevel == 0 && down == null) down = s;
            }
            if (up == null || down == null) throw new Refusal("the tavern has no stair pair to send the keeper up.");
            return new StairFacts((Vector2)up.transform.position - site, (Vector2)down.transform.position - site,
                                  UpperLift(interior));
        }

        /// <summary>Read <see cref="StairFacts"/> off the prefab, stood for a moment at <see cref="Site"/>.</summary>
        public static StairFacts StairFactsFromPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                         ?? throw new Refusal($"no prefab at {PrefabPath}.");
            var go = (GameObject)Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(Site.x, Site.y, 0f);
                return StairFactsOf(go.GetComponent<BuildingInterior>(), Site);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Every station the tavern lays: the seats, then the keeper's places, then the stage.</summary>
        public static IEnumerable<Seat> AllStations => Seats.Concat(Posts).Concat(Stage);

        /// <summary>
        /// <b>The rooms, round 5</b> (owner 2026-12-03: "larger with a backroom for stores/kegs/maintenance",
        /// "an apartment above it"). World metres from the storey's ground centre: x east, y north at the
        /// ground's 0.64 depth scale. The room kit bakes each storey as one open room; the wall between the
        /// barroom and the backroom, the stair and the flat's bathroom closet are drawn over it by
        /// <c>docs/art/st-peters-tavern/make_tavern_rooms.py</c>, which holds the same numbers (a test reads
        /// its TavernRoomPieces.json back against these), and their colliders are the upper-level plan's
        /// (<see cref="StPetersInteriors.UpperLevelFor"/>, in the room's own turned frame).
        /// </summary>
        public static class Rooms
        {
            /// <summary>The outer walls: 12.04 m along the street, 8.88 m deep.</summary>
            public const float OuterHalfWidth = 6.02f, OuterHalfDepth = 2.8416f;
            /// <summary>The room kit's outer walls' thickness: the barroom's floor runs from x -5.72 (the west
            /// wall's inside face).</summary>
            public const float WallThickness = 0.3f;
            /// <summary>The wall between the barroom (west) and the backroom (east), on the facade's middle
            /// east window's mullion so neither room loses half a window.</summary>
            public const float PartitionX0 = 2.87f, PartitionX1 = 3.17f;
            /// <summary>The partition's doorway runs from here to the back wall, behind the bar.</summary>
            public const float PartitionDoorY0 = 1.73f;
            /// <summary>Round 6: the partition is drawn cut to a wall base this high, as the village cuts its walls,
            /// with a post rising out of it at each lamp that hangs on it (its door-end lamp and the backroom's)
            /// to this height.</summary>
            public const float PartitionStubZ = 0.45f, PartitionPostZ = 2.2f;
            public static readonly float[] PartitionPostYs = { -1.0f, 0.0f };
            /// <summary>The backroom's stair, up along the east wall, foot south and head north.</summary>
            public const float StairX0 = 4.97f, StairX1 = 5.72f, StairY0 = -0.58f, StairY1 = 1.92f;
            /// <summary>The flat's bathroom closet in the north-west corner: its east wall and its front.</summary>
            public const float ClosetX0 = -4.27f, ClosetX1 = -3.97f, ClosetFrontY0 = 0.92f, ClosetFrontY1 = 1.11f;
            /// <summary>The closet's door in its east wall.</summary>
            public const float ClosetDoorY0 = 1.56f, ClosetDoorY1 = 2.07f;

            /// <summary>The written pieces' record and its folder.</summary>
            public const string PiecesRecordPath = InteriorArtFolder + "/TavernRoomPieces.json";
            public const string PartitionStem = "TavernRoom_Partition", StairStem = "TavernRoom_Stair",
                                StairwellStem = "TavernRoom_Stairwell", ClosetStem = "TavernRoom_Closet";

            /// <summary>The box a room's lamps light, x0, x1 (the storey's whole depth): the barroom west of
            /// the partition, the backroom east of it, the flat the whole storey.</summary>
            public static (float x0, float x1) Span(TavernRoom room) => room switch
            {
                TavernRoom.Backroom => (PartitionX1, OuterHalfWidth),
                TavernRoom.Flat => (-OuterHalfWidth, OuterHalfWidth),
                _ => (-OuterHalfWidth, PartitionX0),
            };
        }

        /// <summary>Which room a piece stands in. The flat is the storey above.</summary>
        public enum TavernRoom { Public, Backroom, Flat }

        /// <summary>One of the art drop's interior sheets: eight facings in a row, its cell, its pivot from the
        /// cell's top-left and its floor footprint (InteriorProps_tavern.json).</summary>
        public readonly struct PropSheet
        {
            public readonly string Stem;
            public readonly int CellW, CellH;
            public readonly Vector2 PivotPx;
            public readonly float FootW, FootD;

            /// <summary>The folder the sheet is in: the tavern drop's interior folder, or the room kit's props
            /// folder for a kit piece the flat borrows (its bed).</summary>
            public readonly string Folder;

            public PropSheet(string stem, int cellW, int cellH, Vector2 pivotPx, float footW, float footD,
                             string folder = null)
            {
                Stem = stem; CellW = cellW; CellH = cellH; PivotPx = pivotPx; FootW = footW; FootD = footD;
                Folder = folder;
            }

            public string Path => $"{Folder ?? InteriorArtFolder}/{Stem}.png";

            /// <summary>True for a sheet of the tavern's own drop, which <see cref="SliceArt"/> slices; a kit
            /// sheet is the room kit's, already sliced by it.</summary>
            public bool OwnDrop => Folder == null;
        }

        public static readonly PropSheet BarCounter = new PropSheet("InteriorProp_barCounter", 76, 72, new Vector2(38, 47), 2.2f, 0.62f);
        public static readonly PropSheet BackShelf = new PropSheet("InteriorProp_backShelf", 50, 77, new Vector2(25, 59), 1.46f, 0.3f);
        public static readonly PropSheet Stool = new PropSheet("InteriorProp_stool", 16, 24, new Vector2(8, 18), 0.4f, 0.4f);
        public static readonly PropSheet RoundTable = new PropSheet("InteriorProp_roundTable", 44, 42, new Vector2(22, 33), 1.24f, 1.24f);
        public static readonly PropSheet WallLamp = new PropSheet("InteriorProp_wallLamp", 21, 53, new Vector2(10.5f, 53), 0.24f, 0.1f);
        public static readonly PropSheet WallLampLit = new PropSheet("InteriorProp_wallLamp_lit", 21, 53, new Vector2(10.5f, 53), 0.24f, 0.1f);

        // Round 5 (owner 2026-12-03: "the tavern should be larger with a backroom for stores/kegs/maintenance" and
        // "an apartment above it"): the backroom's kegs, crates, bench and tool shelf and the flat's armchair and
        // rug, baked by bake_tavern.mjs from the same prop rig (InteriorProps_tavern.json).
        public static readonly PropSheet Keg = new PropSheet("InteriorProp_keg", 24, 39, new Vector2(12, 31), 0.64f, 0.64f);
        public static readonly PropSheet Crate = new PropSheet("InteriorProp_crate", 32, 35, new Vector2(16, 25), 0.6f, 0.6f);
        public static readonly PropSheet Workbench = new PropSheet("InteriorProp_workbench", 52, 51, new Vector2(26, 35), 1.325f, 0.78f);
        public static readonly PropSheet ToolShelf = new PropSheet("InteriorProp_toolShelf", 40, 69, new Vector2(20, 55), 1.14f, 0.3f);
        public static readonly PropSheet Armchair = new PropSheet("InteriorProp_armchair", 36, 45, new Vector2(18, 33), 0.72f, 0.72f);
        public static readonly PropSheet Rug = new PropSheet("InteriorProp_rug", 64, 43, new Vector2(32, 22), 1.66f, 1.05f);

        /// <summary>The room kit's own pieces the flat borrows (Interiors.json): its bed, a dresser, a table and
        /// its chairs. Already sliced by the kit, by the same <c>_d{facing}</c> names.</summary>
        public const string KitPropFolder = "Assets/_Project/Art/Sprites/Interiors/Props";
        public static readonly PropSheet KitBed = new PropSheet("InteriorProp_bed", 84, 79, new Vector2(42, 51), 1.5f, 2.05f, KitPropFolder);
        public static readonly PropSheet KitDresser = new PropSheet("InteriorProp_dresser", 40, 49, new Vector2(20, 36), 1.0f, 0.5f, KitPropFolder);
        public static readonly PropSheet KitTable = new PropSheet("InteriorProp_table", 54, 53, new Vector2(27, 36), 2.315f, 0.78f, KitPropFolder);
        public static readonly PropSheet KitChair = new PropSheet("InteriorProp_chair", 24, 41, new Vector2(12, 33), 0.44f, 0.42f, KitPropFolder);

        public static readonly PropSheet[] PropSheets =
        {
            BarCounter, BackShelf, Stool, RoundTable, WallLamp, WallLampLit, Keg, Crate, Workbench, ToolShelf, Armchair, Rug,
        };

        /// <summary>One piece of furniture: which sheet, which facing, where, whether it blocks, and whether it
        /// is a wall lamp (which also carries its lit picture and glow).</summary>
        public readonly struct Piece
        {
            public readonly string Name;
            public readonly PropSheet Sheet;
            public readonly int Facing;
            public readonly Vector2 Offset;
            public readonly bool Solid;
            public readonly bool Lamp;
            public readonly LampWall Wall;
            public readonly TavernRoom Room;

            public Piece(string name, PropSheet sheet, int facing, Vector2 offset, bool solid, bool lamp = false,
                         LampWall wall = LampWall.Back, TavernRoom room = TavernRoom.Public)
            {
                Name = name; Sheet = sheet; Facing = facing; Offset = offset; Solid = solid; Lamp = lamp; Wall = wall;
                Room = room;
            }

            /// <summary>The storey it stands on: the flat is one up.</summary>
            public int Level => Room == TavernRoom.Flat ? 1 : 0;
        }

        /// <summary>Which wall a lamp hangs on: the back wall (facing the camera), or a side wall at the door end
        /// (facing across the room).</summary>
        public enum LampWall { Back, West, East }

        /// <summary>The cell of the wall lamp hung on the WEST wall (its bracket on the left, the lamp out to the
        /// right, into the room) and the one on the EAST wall (bracket on the right).</summary>
        public const int WestWallLampFacing = 6, EastWallLampFacing = 2;

        /// <summary>The flame's column in the lit wall lamp's cells, pixels from the cell's left, measured off
        /// InteriorProp_wallLamp_lit.png (the mean of its bright pixels): centred on the back-wall cell, out
        /// from the bracket on the two side cells.</summary>
        public const float WestWallLampFlameColumnPx = 16.17f, EastWallLampFlameColumnPx = 2.67f;

        /// <summary>How far up the drawn art the flame is, screen metres: the cell's pivot to the flame row, at
        /// the art's 32 pixels a metre. The glow's BLOOM is drawn there, in the lamp's glass; its foot stays on
        /// the floor at the wall, where the lamp is fixed, so its pool lights the room in front of the wall
        /// and never the wall and windows above it.</summary>
        public static float LampFlameLiftMetres => (WallLampLit.PivotPx.y - LampFlameRowFromTopPx) / ArtPixelsPerMetre;

        /// <summary>The flame's true height off the floor, metres (the screen lift undone by the camera's
        /// tilt): what the pool's shape, the cast shadows and the faces of the people in the room are lit from.</summary>
        public static float LampFlameHeightMetres => LampFlameLiftMetres / SpriteLightMath.HeightScale;

        /// <summary>Where a wall lamp's glow stands from the lamp's foot: on the floor under its flame.</summary>
        public static Vector2 GlowFootOffset(Piece p) => p.Wall switch
        {
            LampWall.West => new Vector2((WestWallLampFlameColumnPx - WallLampLit.PivotPx.x) / ArtPixelsPerMetre, 0f),
            LampWall.East => new Vector2((EastWallLampFlameColumnPx - WallLampLit.PivotPx.x) / ArtPixelsPerMetre, 0f),
            _ => Vector2.zero,
        };

        /// <summary>The placement id a wall lamp's glow is named with: the prefix its wall's mount is listed under
        /// in Resources/LampMounts, then the lamp.</summary>
        public static string GlowId(Piece p)
        {
            string prefix = p.Wall switch
            {
                LampWall.West => WestWallLampGlowIdPrefix,
                LampWall.East => EastWallLampGlowIdPrefix,
                _ => LampGlowIdPrefix,
            };
            return prefix + p.Name.Replace("wall lamp ", "").Replace(' ', '_');
        }

        /// <summary>The counter's row (round 9). At 1.5 the gap between its back and the back shelf was 0.70 m,
        /// exactly the width of a man's feet (the walker's foot circle, 0.35 m radius), so nobody could get
        /// behind the bar to the backroom doorway and the stair up to the flat was out of reach on foot. At 1.3
        /// the gap is 0.90 m; the stools and the bar seats come south with it.</summary>
        public const float BarCounterY = 1.3f;

        /// <summary>The bar stools' columns, and the places a drinker stands at the counter beside them: midway in
        /// each gap, and half a gap west of the west stool.</summary>
        public const float BarStoolWestX = 1.07f, BarStoolMiddleX = 1.77f, BarStoolEastX = 2.47f;
        public const float BarStandWestGapX = (BarStoolWestX + BarStoolMiddleX) * 0.5f;
        public const float BarStandEastGapX = (BarStoolMiddleX + BarStoolEastX) * 0.5f;
        public const float BarStandWestEndX = BarStoolWestX - (BarStoolMiddleX - BarStoolWestX) * 0.5f;

        /// <summary>
        /// <b>The furniture, three rooms</b> (round 5). Offsets from the storey's ground centre, world metres.
        ///
        /// <para><b>The barroom</b> (x -5.72 to the partition at 2.87): the counter along the partition's west
        /// side, its plain front to the room and its flap at the west end, three stools at the bar; two round
        /// tables by the front, a stool each side. The back bar behind the counter is the furniture kit's
        /// (<see cref="StPetersTavernKit"/>). The back wall west of the bar is the stage, three stools on it, and the
        /// floor in front of it the dance floor, clear of furniture (<see cref="Stage"/>, TavernStage).
        /// Three wall lamps along the back wall and one at the door end on each side, the east one on the
        /// partition.</para>
        ///
        /// <para><b>The backroom</b> (staff only, through the doorway behind the bar): the tool shelf on the back
        /// wall, the workbench in the middle of the floor, kegs along the partition and crates by the street's
        /// delivery door, the stair up the east wall, one lamp on the partition.</para>
        ///
        /// <para><b>The flat</b> (the storey above): the bed against the west wall, the dresser on the back
        /// wall, two armchairs on a rug in the front east corner, three wall lamps. Its kitchen and bathroom are
        /// the room kit's own fixtures (<see cref="FlatFixtures"/>), its stairwell and closet drawn
        /// (<see cref="Rooms"/>).</para>
        ///
        /// <para>Stools do not block: they are what the villagers sit on. The rug is walked on.</para>
        /// </summary>
        public static readonly Piece[] Furniture =
        {
            // The counter's row is BarCounterY (round 9): far enough from the back shelf to walk behind.
            // ---- the barroom
            new Piece("bar counter", BarCounter, 4, new Vector2(BarCounterX, BarCounterY), true),
            // The back shelf behind the counter and the two round tables along the back wall (by the stove and at
            // the back) with their four stools are gone: the kit's back bar stands behind the counter, and the stage
            // where the kit's two booths stood after them (StPetersTavernKit.Retired and RetiredKit, which take them
            // out of a stood prefab).
            new Piece("bar stool west", Stool, 0, new Vector2(BarStoolWestX, 0.8f), false),
            new Piece("bar stool middle", Stool, 0, new Vector2(BarStoolMiddleX, 0.8f), false),
            new Piece("bar stool east", Stool, 0, new Vector2(BarStoolEastX, 0.8f), false),
            // Moved south-east (from -3.6, -1.35) to clear the dance floor in front of the stage (TavernStage).
            new Piece("round table by the door", RoundTable, 0, new Vector2(DoorTableX, DoorTableY), true),
            new Piece("door table stool west", Stool, 0, new Vector2(DoorTableX - TableStoolAcross, DoorTableY), false),
            new Piece("door table stool east", Stool, 0, new Vector2(DoorTableX + TableStoolAcross, DoorTableY), false),
            new Piece("round table by the east window", RoundTable, 0, new Vector2(EastTableX, EastTableY), true),
            new Piece("east table stool west", Stool, 0, new Vector2(EastTableX - TableStoolAcross, EastTableY), false),
            new Piece("east table stool east", Stool, 0, new Vector2(EastTableX + TableStoolAcross, EastTableY), false),
            // The stage (TavernStage): three of the room's own stools for the seated players, against the north wall
            // where the booths stood, each under its part's spot (tavern_band.st_peters). The fiddle stands.
            new Piece("stage stool west", Stool, 0, new Vector2(StagePlayerX(0), StageStoolY), false),
            new Piece("stage stool middle", Stool, 0, new Vector2(StagePlayerX(1), StageStoolY), false),
            new Piece("stage stool east", Stool, 0, new Vector2(StagePlayerX(3), StageStoolY), false),
            new Piece("wall lamp far west", WallLamp, 0, new Vector2(-3.9f, 2.62f), false, lamp: true),
            new Piece("wall lamp west", WallLamp, 0, new Vector2(-1.4f, 2.62f), false, lamp: true),
            // In the west half of the pier between the third and fourth windows: the kit's back bar stands from
            // the pier's middle east, over the fourth window, and would hide the lamp where it hung (0.4).
            new Piece("wall lamp east", WallLamp, 0, new Vector2(-0.25f, 2.62f), false, lamp: true),
            // The door end: one lamp on each side wall, in front of the front tables, so the people at them are
            // lit on the faces the camera sees (the back-wall lamps are behind them). The east one hangs on the
            // partition. Both stand far enough back from the front wall that their pools stay indoors.
            new Piece("wall lamp door west", WallLamp, WestWallLampFacing, new Vector2(-5.65f, -1.0f), false,
                      lamp: true, wall: LampWall.West),
            new Piece("wall lamp door east", WallLamp, EastWallLampFacing, new Vector2(2.8f, -1.0f), false,
                      lamp: true, wall: LampWall.East),

            // ---- the backroom
            // Round 9: east of the staff door, not against it. At x 3.8 its west end stood 0.1 m past the
            // partition, and the gap between the two corners (0.71 m) was narrower than his feet.
            // Moved east (from 4.5) so the kitchen stove (BarStove) stands between it and the staff door.
            // The placement pass: off the back wall (where it stood over the stair's top) to the east wall, end-on.
            new Piece("tool shelf", ToolShelf, ToolShelfFacing, ToolShelfOffset, true, room: TavernRoom.Backroom),
            // Round 9: end-on against the stair run's west face, not across the middle of the floor. Square to the
            // room it spanned the backroom from the partition almost to the run (0.37 m and 0.09 m either side),
            // so nobody could get from the staff door to the stair.
            new Piece("workbench", Workbench, 2, new Vector2(4.56f, 1.2f), true, room: TavernRoom.Backroom),
            new Piece("keg by the partition north", Keg, 0, new Vector2(3.55f, -0.6f), true, room: TavernRoom.Backroom),
            new Piece("keg by the partition south", Keg, 0, new Vector2(3.55f, -1.35f), true, room: TavernRoom.Backroom),
            // Round 9: the third keg ("on the floor", at 4.2, -1.35) is gone: its corner and the stair run's left
            // a 0.71 m pinch on the only way to the stair's foot.
            new Piece("crate by the partition", Crate, 0, new Vector2(3.6f, -2.3f), true, room: TavernRoom.Backroom),
            // Keep the placement name. Stand it at the north end of the kegs, clear of the stores shelf.
            new Piece("crate by the delivery door", Crate, 0, new Vector2(3.55f, 0.2f), true, room: TavernRoom.Backroom),
            // On the partition's second post (round 6: the partition is cut to a wall base, and each lamp on it
            // hangs on a post that rises out of it, make_tavern_rooms.py), south of the doorway it would hide.
            new Piece("wall lamp backroom", WallLamp, WestWallLampFacing, new Vector2(3.24f, 0.0f), false,
                      lamp: true, wall: LampWall.West, room: TavernRoom.Backroom),

            // ---- the flat
            new Piece("bed", KitBed, 2, new Vector2(-4.69f, -0.32f), true, room: TavernRoom.Flat),
            // Against the closet's east wall (north of its door), so the kit's wardrobe and bookshelf stand beside
            // it on the north wall.
            new Piece("dresser", KitDresser, 0, new Vector2(-3.45f, 2.45f), true, room: TavernRoom.Flat),
            new Piece("rug", Rug, 0, new Vector2(3.05f, -1.7f), false, room: TavernRoom.Flat),
            new Piece("armchair east", Armchair, 2, new Vector2(4.2f, -1.7f), true, room: TavernRoom.Flat),
            new Piece("armchair west", Armchair, 6, new Vector2(1.9f, -1.7f), true, room: TavernRoom.Flat),
            // The flat's knee wall is lower than the lamp's drawing, so its back lamp is stood a little forward
            // of the wall, where its picture reaches the wall's top and not the roof above it.
            // Between the writing desk and the kitchen: where it hung (-1.0) the kit's bookshelf stands now.
            new Piece("wall lamp flat back", WallLamp, 0, new Vector2(0.9f, 2.05f), false, lamp: true,
                      room: TavernRoom.Flat),
            new Piece("wall lamp flat west", WallLamp, WestWallLampFacing, new Vector2(-5.65f, -1.6f), false,
                      lamp: true, wall: LampWall.West, room: TavernRoom.Flat),
            new Piece("wall lamp flat east", WallLamp, EastWallLampFacing, new Vector2(5.65f, -1.4f), false,
                      lamp: true, wall: LampWall.East, room: TavernRoom.Flat),
        };

        /// <summary>
        /// <b>A lamp's reach, fitted to the house</b> (the evening-indoors fix: a lamp's pool must not light the
        /// grass outside the wall). The less of the room's own cap from the tavern's data and the distance from
        /// the lamp's glow, along the floor, to each OUTER wall but the one it hangs on (its mount's wall gate
        /// already stops the pool there). Round 6: not to the partition. Round 5 stopped the barroom's pools
        /// there too, which left its east lamp a 2.5 m pool and most of the floor lit by nothing but the evening
        /// tint; the partition has no grass behind it, and in the cutaway it is a wall base the light reaches over.
        /// </summary>
        public static float LampReach(Piece p, TavernDef def)
        {
            float cap = p.Room switch
            {
                TavernRoom.Backroom => def.BackroomLampGlowReachMetres,
                TavernRoom.Flat => def.FlatLampGlowReachMetres,
                _ => p.Wall == LampWall.Back ? def.LampGlowReachMetres : def.FrontLampGlowReachMetres,
            };
            Vector2 at = p.Offset + GlowFootOffset(p);
            float x0 = -Rooms.OuterHalfWidth, x1 = Rooms.OuterHalfWidth;
            float reach = cap;
            reach = Mathf.Min(reach, at.y + Rooms.OuterHalfDepth);                       // the front wall
            if (p.Wall != LampWall.Back) reach = Mathf.Min(reach, Rooms.OuterHalfDepth - at.y);
            if (p.Wall != LampWall.West) reach = Mathf.Min(reach, at.x - x0);
            if (p.Wall != LampWall.East) reach = Mathf.Min(reach, x1 - at.x);
            return Mathf.Max(0f, reach);
        }

        /// <summary>How bright a lamp is over its preset, by its room (the tavern's data).</summary>
        public static float LampIntensity(Piece p, TavernDef def) => p.Room switch
        {
            TavernRoom.Backroom => def.BackroomLampGlowIntensityScale,
            TavernRoom.Flat => def.FlatLampGlowIntensityScale,
            _ => p.Wall == LampWall.Back ? def.LampGlowIntensityScale : def.FrontLampGlowIntensityScale,
        };

        /// <summary>
        /// <b>The flat's kitchen and bathroom</b> (standing rule: a residence has both), the room kit's own
        /// fixtures stood the way <see cref="InteriorFixturePlacement"/> stands every house's: rows in the plan
        /// frame of <see cref="RoomFixturePlan"/>, whose +y runs to the door. The tavern's room is turned a
        /// quarter (its door on the room model's side wall), so in this frame world x = -plan x and world y =
        /// -plan y x 0.64: the plan's Back wall is the flat's north wall, its Left the west. The kitchen runs
        /// along the north wall east of middle, beside the stair head; the bathroom is the closet in the
        /// north-west corner. Kept here, not in <see cref="RoomFixturePlan"/>'s table, which holds the houses'.
        /// </summary>
        public static readonly RoomFixturePlan.Row[] FlatFixtures =
        {
            // the kitchen's fridge, at the stair head end
            FlatRow(RoomFixturePlan.Kind.Fridge, new Vector2(-4.40f, -3.80f), RoomFixturePlan.Wall.Back),
            // the stove beside it
            FlatRow(RoomFixturePlan.Kind.Stove, new Vector2(-3.55f, -3.84f), RoomFixturePlan.Wall.Back),
            // the sink
            FlatRow(RoomFixturePlan.Kind.KitchenSink, new Vector2(-2.60f, -3.84f), RoomFixturePlan.Wall.Back),
            // a counter to work at, the kitchen's west end
            FlatRow(RoomFixturePlan.Kind.PrepCounter, new Vector2(-1.60f, -3.84f), RoomFixturePlan.Wall.Back),
            // the closet's toilet, against the north wall
            FlatRow(RoomFixturePlan.Kind.Toilet, new Vector2(5.37f, -3.79f), RoomFixturePlan.Wall.Back),
            // its basin, by the closet door
            FlatRow(RoomFixturePlan.Kind.BathroomSink, new Vector2(4.57f, -3.89f), RoomFixturePlan.Wall.Back),
            // the shower against the west wall
            FlatRow(RoomFixturePlan.Kind.Shower, new Vector2(5.27f, -2.215f), RoomFixturePlan.Wall.Left),
        };

        /// <summary>One of the flat's fixture rows: the tavern's id part, its building, the flat's room on the
        /// tavern's plan, the street door to the south.</summary>
        static RoomFixturePlan.Row FlatRow(RoomFixturePlan.Kind kind, Vector2 at, RoomFixturePlan.Wall wall) =>
            new RoomFixturePlan.Row(FixtureBuildingKey, ShopsRootName, BuildingName, UpperRoomKey, RoomKey, 1, kind, at,
                                    RoomFixturePlan.Compass.South, wall);

        /// <summary>The id part of the flat's fixtures: <c>fixture.st_peters.tavern.&lt;slot&gt;</c>.</summary>
        public const string FixtureBuildingKey = "tavern";

        /// <summary>The scene root the tavern hangs under.</summary>
        public const string ShopsRootName = "IslandShops";

        /// <summary>The seats' rows at <paramref name="site"/>.</summary>
        public static List<TavernStationRow> Rows(Vector2 site) => Rows(site, StairFactsFromPrefab());

        /// <summary>The seats' rows at <paramref name="site"/>, the flat's stood where the flat is drawn and walked
        /// to by <paramref name="stair"/>.</summary>
        public static List<TavernStationRow> Rows(Vector2 site, StairFacts stair) => AllStations.Select(s => s.Level == 0
            ? new TavernStationRow
            {
                Id = s.Id, Position = site + s.Offset, Heading = s.Heading, Why = s.Why,
                InsideWay = InsideWayOffsets(s)?.Select(p => site + p).ToArray(),
            }
            : new TavernStationRow
            {
                Id = s.Id, Position = site + s.Offset + stair.Lift, Heading = s.Heading, Why = s.Why,
                Storey = s.Level,
                StairApproach = new[] { site + PartitionDoorwayOffset, site + stair.FootOffset },
                StairHead = site + stair.HeadOffset,
            }).ToList();

        /// <summary>The seats and the keeper's places as a built world's station entries, for the routine
        /// builder.</summary>
        public static IEnumerable<RoutineStationEntry> Stations(BuildingInterior tavern) =>
            AllStations.Select(s => new RoutineStationEntry
            {
                Id = s.Id, Position = (Vector2)tavern.transform.position + s.Offset, StandHeadingDegrees = s.Heading,
                Interior = tavern, LaneNodeName = StPetersRoutines.LaneTavern, Why = s.Why,
                InsideWay = InsideWayOffsets(s)?.Select(p => (Vector2)tavern.transform.position + p).ToArray(),
            });

        static string SpriteName(string stem, int facing) => $"{stem}_d{facing}";

        // ---- the art ---------------------------------------------------------------------------------

        /// <summary>Slice the art drop's sheets: the shell and its light channels with the village kit's slicer,
        /// the interior pieces and the bench as eight-facing rows, the board and the delivery door as single
        /// pictures. Re-uses sprite ids by name, so re-running on unchanged art leaves the metas alone.</summary>
        public static void SliceArt()
        {
            StPetersTavernShell.Slice();
            foreach (PropSheet p in PropSheets)
                if (p.OwnDrop && !ApplianceSheetSlicer.Slice(p.Path, 1, 8, p.CellW, p.CellH, p.PivotPx, PixelsPerUnit,
                                                (r, c) => SpriteName(p.Stem, c)))
                    throw new Refusal($"slicing {p.Path} failed; see the errors above.");
            if (!ApplianceSheetSlicer.Slice(BenchPath, 1, 8, 60, 60, new Vector2(30, 42), PixelsPerUnit,
                                            (r, c) => SpriteName("TavernFront_Bench", c)))
                throw new Refusal($"slicing {BenchPath} failed; see the errors above.");
            SliceSingle(SignPath, new Vector2(0.5f, 0f));
            SliceSingle(SignNightPath, new Vector2(0.5f, 0f));
            VillageBuildingKit.Entry shell = StPetersTavernShell.Entry();
            SliceSingle(DeliveryDoorPath, VillageBuildingKit.NormalizedPivot(shell));
            // The drawn partition, stair, stairwell and closet, each pivoted on its anchor (make_tavern_rooms.py).
            foreach (RoomPieceEntry e in ReadRoomPieces().pieces)
                SliceSingle($"{InteriorArtFolder}/{e.stem}.png", new Vector2(e.pivotX, e.pivotY));
            AssetDatabase.SaveAssets();
        }

        public const int PixelsPerUnit = 32;
        public const string SignPath = ArtFolder + "/TavernFront_Sign.png";
        public const string SignNightPath = ArtFolder + "/TavernFront_SignNight.png";
        public const string BenchPath = ArtFolder + "/TavernFront_Bench.png";

        static void SliceSingle(string path, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter
                           ?? throw new Refusal($"{path} has no TextureImporter.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static Sprite LoadSprite(string path, string name = null)
        {
            Sprite s = name == null
                ? AssetDatabase.LoadAssetAtPath<Sprite>(path)
                : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(x => x.name == name);
            return s != null ? s : throw new Refusal($"no sprite {(name ?? "")} in {path}; run SliceArt.");
        }

        /// <summary>Batch: slice the art and bake the barroom into the room kit.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.PrepareArtBatch</c></summary>
        public static void PrepareArtBatch()
        {
            try
            {
                SliceArt();
                Debug.Log("[StPetersTavern] " + InteriorBakeMenu.BakeOneRoom(RoomKey));
                Debug.Log("[StPetersTavern] " + InteriorBakeMenu.BakeOneRoom(UpperRoomKey));
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        // ---- the prefab ------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Build the Prefab")]
        public static void BuildPrefab()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(DefPath)
                      ?? throw new Refusal($"no TavernDef at {DefPath}.");
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath)
                        ?? throw new Refusal($"no store front at {FrontPath}.");
            string stem = VillageBuildingKit.StemFor(RoomKey);
            Sprite sprite = LoadSprite($"{ArtFolder}/{stem}.png", SpriteName(stem, ExteriorFacing));
            Material lit = VillageBuildingCatalog.LoadLitMaterial()
                           ?? throw new Refusal($"no {VillageBuildingCatalog.LitMaterialPath}.");
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{VillageBuildingKit.StemFor(RoomKey, VillageBuildingKit.Channel.Mask)}.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{VillageBuildingKit.StemFor(RoomKey, VillageBuildingKit.Channel.Normal)}.png");
            Texture2D emit = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{VillageBuildingKit.StemFor(RoomKey, VillageBuildingKit.Channel.Emit)}.png");
            if (mask == null || normal == null || emit == null) throw new Refusal("the tavern shell's light channels are not on disk.");
            Dictionary<string, PropPieceDef> pieceDefs = WritePieceDefs();

            var go = new GameObject(BuildingName);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = VillageBuildingCatalog.SortingOrder;
                sr.sharedMaterial = lit;
                go.AddComponent<YSortSprite>();
                // The house's light response and its emitter, like every house on the rig. Its windows glow on
                // their own sheet; the tavern's hours decide which storey's (TavernLamps, by light source).
                go.AddComponent<SpriteLightBinder>().SetSheets(mask, normal, emitSheet: emit);

                // Round 5: the flat over the barroom stands through the island's own upper-level pattern (the
                // plan named after the room, StPetersInteriors.UpperLevelFor): its stair halves, the stairwell's
                // and closet's colliders, the ground floor's partition and stair run.
                var stood = BuildingInteriorStander.Stand(go, RoomKey, InteriorFamily.VillageBuilding, ExteriorFacing,
                                                          occupant: null, upperPlanKey: RoomKey, shell: sr,
                                                          logPrefix: "[StPetersTavern]");
                if (!stood.Enterable) throw new Refusal("the tavern's barroom did not stand; run PrepareArtBatch.");
                var interior = go.GetComponent<BuildingInterior>()
                               ?? throw new Refusal("the stood tavern has no BuildingInterior.");

                Transform furniture = go.transform.Find(BuildingInteriorStander.PropsChildName)
                                      ?? throw new Refusal("the stood barroom has no furniture root.");
                Transform upper = go.transform.Find(BuildingInteriorStander.UpperPropsChildName)
                                  ?? throw new Refusal("the stood tavern has no flat: its upper-level plan did not stand.");
                Vector2 lift = UpperLift(interior);
                int standIns = HideStairStandIns(go.transform);
                var litObjects = new List<GameObject>();
                var flatLit = new List<GameObject>();
                Furnish(furniture, upper, lift, front.NightSortingOrder, def, pieceDefs, litObjects, flatLit);
                // The furniture kit's pieces beside them (StPetersTavernKit), so a rebuilt prefab keeps them.
                StPetersTavernKit.StandInBuild(furniture, upper, lift);
                int drawn = StandRoomPieces(go.transform, furniture, upper, lift);
                LightTheRooms(go.transform);
                int fixtures = StandFlatFixtures(interior, upper);
                // The ground floor's kitchen stove (BarStove), as the TavernStove step stands it.
                StandTheStove(furniture, interior, apply: true);
                fixtures++;
                litObjects.Add(StandNightGlass(go.transform, furniture, def));
                go.AddComponent<TavernDoor>().Configure(def);
                go.AddComponent<TavernLamps>().Configure(def, litObjects.ToArray(), flatLit.ToArray(), sr);
                StPetersTavernKit.DressRoom(furniture, true);
                // The evening light (StPetersTavernLight): the hearth, the windows' pools outside and the chimney
                // smoke, as its own step stands them, so a rebuilt prefab keeps them.
                StPetersTavernLight.Stand(go, def, apply: true, new StringBuilder());
                // The front door that opens (StPetersTavernDoor), as its own step stands it, so a rebuilt prefab keeps it.
                StPetersTavernDoor.StandInBuild(go, def);
                // The steps' sun shadow stops at the front wall's foot (StPetersTavernStepShadow), so a rebuilt prefab keeps it.
                StPetersTavernStepShadow.StandInBuild(go);
                int gated = GateTheFlat(go, def);

                Directory.CreateDirectory(PrefabFolder);
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool saved);
                if (!saved) throw new Refusal($"could not save {PrefabPath}.");
                Debug.Log($"[StPetersTavern] Built {PrefabPath}: shell d{ExteriorFacing}, barroom, backroom and flat " +
                          $"stood ({lift.y:0.###} world up), {Furniture.Length} piece(s) of furniture, " +
                          $"{Furniture.Count(p => p.Lamp)} lamp(s) ({flatLit.Count / 2} in the flat), {drawn} drawn room " +
                          $"piece(s), {fixtures} kitchen and bathroom fixture(s), {standIns} stair stand-in(s) hidden, " +
                          $"night glass on the panes, TavernDoor on {def.Id}, {gated} stair half gated to the flat.");
            }
            finally { Object.DestroyImmediate(go); }

            ConfigureFront(front, def);
        }

        /// <summary>
        /// Round 7: each room picture gets its even room light (<see cref="RoomAmbient"/>): the ground floor's,
        /// which is the barroom and the backroom both (one picture, the partition drawn over it), and the flat's.
        /// While an indoor lamp standing on a picture is lit, its pixels take a room light of their own instead of
        /// the evening's orange and the night's black, clipped to the picture so the ground outside is untouched.
        /// Every lamp <see cref="Furnish"/> stands is marked indoor already.
        /// </summary>
        static void LightTheRooms(Transform building)
        {
            foreach (string child in new[] { BuildingInteriorStander.RoomChildName, BuildingInteriorStander.UpperRoomChildName })
            {
                var sheet = building.Find(child)?.GetComponent<SpriteRenderer>()
                            ?? throw new Refusal($"the stood tavern has no {child} picture to light.");
                RoomAmbient.Attach(sheet);
            }
        }

        /// <summary>Round 8 (owner 2026-12-04): the flat is the keeper's own until the player stands with him at
        /// <see cref="TavernDef.FlatOpensAtStage"/>. A <see cref="TavernFlatGate"/> on the building, asked by the
        /// stair's up half (the down half stays open, so nobody is ever shut upstairs). Returns how many halves.</summary>
        public static int GateTheFlat(GameObject building, TavernDef def)
        {
            var gate = building.GetComponent<TavernFlatGate>();
            if (gate == null) gate = building.AddComponent<TavernFlatGate>();
            gate.Configure(def);
            int n = 0;
            foreach (InteriorStair stair in building.GetComponentsInChildren<InteriorStair>(true))
                if (stair.FromLevel == 0 && stair.ToLevel == 1) { stair.SetGate(gate); n++; }
            if (n != 1) throw new Refusal($"the tavern has {n} up-stair halves to gate; expected one.");
            return n;
        }

        /// <summary>How far up the screen the flat stands over the barroom: its footprint's centre less the
        /// ground floor's (the rig's declared storey, projected; InteriorLevelLayout.UpperLevelY).</summary>
        public static Vector2 UpperLift(BuildingInterior interior) =>
            interior.FootprintFor(1).ModelToWorld(Vector2.zero) - interior.FootprintFor(0).ModelToWorld(Vector2.zero);

        /// <summary>The stair halves' stand-in pictures and boxes go: the stair is drawn (TavernRoom_Stair and
        /// TavernRoom_Stairwell) and its run is the plan's ground wall. Their interacts stay. Returns how many.</summary>
        static int HideStairStandIns(Transform building)
        {
            int n = 0;
            foreach (InteriorStair stair in building.GetComponentsInChildren<InteriorStair>(true))
            {
                if (stair.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
                if (stair.TryGetComponent(out PolygonCollider2D box)) box.enabled = false;
                n++;
            }
            return n;
        }

        /// <summary>Stand the furniture: the barroom's and the backroom's under the ground floor's furniture root
        /// (shown only while someone is inside), the flat's under the storey above's, lifted with it. Gathers the
        /// lamps' lit pictures and glows, the ground floor's into <paramref name="lit"/> and the flat's into
        /// <paramref name="flatLit"/>, which <see cref="TavernLamps"/> switches.</summary>
        static void Furnish(Transform ground, Transform upper, Vector2 lift, int nightSortingOrder, TavernDef def,
                            IReadOnlyDictionary<string, PropPieceDef> pieceDefs, List<GameObject> lit,
                            List<GameObject> flatLit)
        {
            foreach (Piece p in Furniture)
            {
                bool flat = p.Level == 1;
                var go = new GameObject(p.Name);
                go.transform.SetParent(flat ? upper : ground, false);
                go.transform.localPosition = p.Offset + (flat ? lift : Vector2.zero);
                var sr = go.AddComponent<SpriteRenderer>();
                pieceDefs.TryGetValue(p.Sheet.Stem, out PropPieceDef pieceDef);
                sr.sprite = pieceDef != null && pieceDef.Sprites.Length > p.Facing && pieceDef.Sprites[p.Facing] != null
                    ? pieceDef.Sprites[p.Facing]
                    : LoadSprite(p.Sheet.Path, SpriteName(p.Sheet.Stem, p.Facing));
                sr.sortingOrder = InteriorCatalog.PropSortingOrder;
                var ysort = go.AddComponent<YSortSprite>();
                ysort.SortPivotYOffset = SortPivotYOffsetOf(p, pieceDef);
                if (p.Solid)
                {
                    Vector2[] path = FootprintOf(p, pieceDef);
                    var col = go.AddComponent<PolygonCollider2D>();
                    col.pathCount = 1;
                    col.SetPath(0, path);
                }
                if (!p.Lamp) continue;

                var on = new GameObject(p.Name + " (lit)");
                on.transform.SetParent(go.transform, false);
                var onSr = on.AddComponent<SpriteRenderer>();
                onSr.sprite = LoadSprite(WallLampLit.Path, SpriteName(WallLampLit.Stem, p.Facing));
                onSr.sortingOrder = nightSortingOrder;
                on.SetActive(false);
                (flat ? flatLit : lit).Add(on);

                // Named as a placement id: the lamp mounts (Resources/LampMounts) know this prefix as a lamp on
                // its wall, so its pool lights the room in front and stops at the wall, never the wall and its
                // windows above nor the ground behind the building.
                var glow = new GameObject(GlowId(p));
                glow.transform.SetParent(go.transform, false);
                // The glow stands on the floor under the flame, and draws its bloom up in the glass. Stood at
                // the flame itself it was taken for a lamp standing behind the back wall: its pool washed the
                // wall and the panes white, and the people in the room, lit by their faces' turn toward the
                // lamp, were lit only on their edges.
                glow.transform.localPosition = GlowFootOffset(p);
                var scene = glow.AddComponent<SceneLight>();
                scene.BloomLiftMetres = LampFlameLiftMetres;
                scene.LampHeightMeters = LampFlameHeightMetres;
                // A lamp in a room: its pool takes the room's own colours under the evening grade, not the
                // dusk's orange (the evening-indoors fix, LightMath.IndoorPoolColor).
                scene.Indoor = true;
                // One of the village's own light presets, brighter or dimmer and wider by the tavern's data,
                // its reach fitted to its room so the pool never lights the ground outside the walls.
                var light = glow.AddComponent<PreconfiguredLight>();
                light.Preset = LampGlowPreset;
                light.LampType = LampKind;
                // The bloom is the lamp's own glass (the art's 0.24 m), not the preset's bulkhead fitting.
                light.FittingWidthMetres = WallLampLit.FootW;
                light.ReachOverrideMetres = LampReach(p, def);
                var so = new SerializedObject(light);
                so.FindProperty("_intensityScale").floatValue = LampIntensity(p, def);
                so.ApplyModifiedPropertiesWithoutUndo();
                glow.SetActive(false);
                (flat ? flatLit : lit).Add(glow);
            }
        }

        /// <summary>The walk-blocking footprint of one of the tavern's own pieces, local to it: its piece def's
        /// collider turned to its facing, else the box its sheet gives.</summary>
        public static Vector2[] FootprintOf(Piece p, PropPieceDef pieceDef) =>
            pieceDef != null && pieceDef.Colliders.Length > 0 ? Turned(pieceDef.Colliders[0].Points, p.Facing) : Box(p.Sheet, p.Facing);

        /// <summary>The piece def one of the tavern's own pieces is drawn from (null when its sheet has none).</summary>
        public static PropPieceDef PieceDefOf(Piece p)
        {
            PieceDefRow row = PieceDefRows.FirstOrDefault(r => r.Sheet.Stem == p.Sheet.Stem);
            return row.Id != null ? AssetDatabase.LoadAssetAtPath<PropPieceDef>(row.AssetPath) : null;
        }

        /// <summary>Whether a piece is one a body sits on: the room's stools (at the bar, at the round tables, on the stage).</summary>
        public static bool IsSeat(Piece p) => p.Sheet.Stem == Stool.Stem;

        /// <summary>Whether a piece is a table its seats' sitters sit at: the round tables.</summary>
        public static bool IsSeatTable(Piece p) => p.Sheet.Stem == RoundTable.Stem;

        /// <summary>The table seat whose sitter sits on the stool <paramref name="p"/>, if any.</summary>
        public static Seat? SitterOn(Piece p)
        {
            foreach (Seat s in Seats)
                if (StoolOf(s) is Vector2 stool && (stool - p.Offset).sqrMagnitude <= 1e-6f) return s;
            return null;
        }

        /// <summary>
        /// Where one of the tavern's own pieces is ranked on the Y-sort, as an offset from where it stands. A floor
        /// piece (the rug) at the floor's far edge: under everything standing on it. A sitter between her seat and her
        /// table (<see cref="HiddenHarbours.Core.SeatSorting"/>): a stool a rung and a margin behind its sitter's feet or its own
        /// point (a table seat's sitter faces across her table, a stage stool's player sits on its point, a bar stool
        /// has no sitter), a round table at its footprint's front edge. Anything else at the point it stands on.
        /// </summary>
        public static float SortPivotYOffsetOf(Piece p, PropPieceDef pieceDef)
        {
            if (pieceDef != null && pieceDef.IsFloor) return FloorPieceSortY - p.Offset.y;
            if (IsSeat(p))
                return (SitterOn(p) is Seat s ? HiddenHarbours.Core.SeatSorting.SeatSortY(p.Offset, s.Heading, SeatBehindFeetMetres)
                                              : HiddenHarbours.Core.SeatSorting.SeatSortY(p.Offset)) - p.Offset.y;
            if (IsSeatTable(p))
                return HiddenHarbours.Core.SeatSorting.TableSortY(p.Offset, FootprintOf(p, pieceDef).Min(q => q.y)) - p.Offset.y;
            return 0f;
        }

        /// <summary>Where a floor piece is ranked, from the storey's ground centre: a hand inside the floor's far
        /// edge, so it draws over the room's picture and under everything standing on the floor.</summary>
        public const float FloorPieceSortY = Rooms.OuterHalfDepth - FloorFarEdgeInsetMetres;

        /// <summary>How far inside the floor's far edge a floor piece or a drawn wall upstairs is ranked.</summary>
        public const float FloorFarEdgeInsetMetres = 0.1f;

        /// <summary>The footprint a sheet's facing shows, as a box: facings 0 and 4 are square to the room.</summary>
        static Vector2[] Box(PropSheet sheet, int facing)
        {
            bool across = facing % 4 == 0;
            float w = across ? sheet.FootW : sheet.FootD;
            float d = (across ? sheet.FootD : sheet.FootW) * SpriteLightMath.GroundDepthScale;
            return new[]
            {
                new Vector2(-w / 2f, -d / 2f), new Vector2(w / 2f, -d / 2f),
                new Vector2(w / 2f, d / 2f), new Vector2(-w / 2f, d / 2f),
            };
        }

        /// <summary>A piece def's collider (drawn for facing 0, world metres) for <paramref name="facing"/>: a
        /// quarter turn swaps its width and depth, the depth squashed by the ground's scale.</summary>
        public static Vector2[] Turned(Vector2[] points, int facing)
        {
            if (facing % 4 == 0) return points.ToArray();
            float k = SpriteLightMath.GroundDepthScale;
            return points.Select(q => new Vector2(q.y / k, q.x * k)).ToArray();
        }

        // ---- the backroom's and the flat's new props, as data ---------------------------------------

        /// <summary>Where the round-5 props' Defs live, one asset each.</summary>
        public const string PieceDefFolder = "Assets/_Project/Data/Regions/StPetersVillage/TavernPieces";

        /// <summary>One new prop's Def: its sheet, its stable id, its name, how tall it stands (for the record)
        /// and whether it lies on the floor.</summary>
        public readonly struct PieceDefRow
        {
            public readonly PropSheet Sheet;
            public readonly string Id, DisplayName;
            public readonly float HeightMetres;
            public readonly bool Floor;

            public PieceDefRow(PropSheet sheet, string id, string displayName, float heightMetres, bool floor = false)
            {
                Sheet = sheet; Id = id; DisplayName = displayName; HeightMetres = heightMetres; Floor = floor;
            }

            public string AssetPath => $"{PieceDefFolder}/PropPiece_Tavern{DisplayName.Replace(" ", "")}.asset";
        }

        /// <summary>The six round-5 props (InteriorProps_tavern.json, baked by bake_tavern.mjs). Heights from the
        /// prop rig's own boxes.</summary>
        public static readonly PieceDefRow[] PieceDefRows =
        {
            new PieceDefRow(Keg, "proppiece.tavern_keg", "Keg", 0.82f),
            new PieceDefRow(Crate, "proppiece.tavern_crate", "Crate", 0.55f),
            new PieceDefRow(Workbench, "proppiece.tavern_workbench", "Workbench", 0.9f),
            new PieceDefRow(ToolShelf, "proppiece.tavern_tool_shelf", "Tool Shelf", 1.75f),
            new PieceDefRow(Armchair, "proppiece.tavern_armchair", "Armchair", 0.95f),
            new PieceDefRow(Rug, "proppiece.tavern_rug", "Rug", 0.01f, floor: true),
        };

        /// <summary>Write (or refresh in place, keeping each asset's guid) the round-5 props' Defs: the eight
        /// facings' pictures, the facing-0 footprint as its collider (none for the rug, which is walked on).
        /// Returns them by sheet stem.</summary>
        public static Dictionary<string, PropPieceDef> WritePieceDefs()
        {
            Directory.CreateDirectory(PieceDefFolder);
            var byStem = new Dictionary<string, PropPieceDef>();
            foreach (PieceDefRow row in PieceDefRows)
            {
                var asset = AssetDatabase.LoadAssetAtPath<PropPieceDef>(row.AssetPath);
                bool created = asset == null;
                if (created) asset = ScriptableObject.CreateInstance<PropPieceDef>();
                asset.Id = row.Id;
                asset.DisplayName = row.DisplayName;
                asset.Layer = row.Floor ? PropPieceDef.FloorLayer : PropPieceDef.RaisedLayer;
                asset.Sprites = Enumerable.Range(0, InteriorKit.Facings)
                                          .Select(f => LoadSprite(row.Sheet.Path, SpriteName(row.Sheet.Stem, f))).ToArray();
                asset.DirectionStepDegrees = 0f;
                asset.PlanLengthMetres = 0f;
                asset.HeightMetres = row.HeightMetres;
                asset.RunColliderThicknessMetres = 0f;
                asset.Colliders = row.Floor
                    ? Array.Empty<PropPieceShape>()
                    : new[] { new PropPieceShape { Points = Box(row.Sheet, 0) } };
                asset.CastsShadow = false;
                if (created) AssetDatabase.CreateAsset(asset, row.AssetPath);
                else EditorUtility.SetDirty(asset);
                byStem[row.Sheet.Stem] = asset;
            }
            AssetDatabase.SaveAssets();
            return byStem;
        }

        // ---- the drawn walls and stair ------------------------------------------------------------

        /// <summary>How far over the room's picture the ground floor's drawn walls and stair are: over the night
        /// glass (one over), since the stair stands in front of the east window.</summary>
        public const int RoomPieceOrderOverRoom = 2;

        [Serializable] public sealed class RoomPieceEntry
        {
            public string stem;
            public int storey;
            public float anchorX, anchorY, pivotX, pivotY;
            public int w, h;
        }

        [Serializable] public sealed class RoomPiecesRecord
        {
            public int ppm;
            public RoomPieceEntry[] pieces;
            public int[] deliveryDoorBox;
            public RoomPiecesGeometry geometry;
        }

        /// <summary>The partition's cut, as the drawing script wrote it (round 6), read back by the tests.</summary>
        [Serializable] public sealed class RoomPiecesGeometry
        {
            public float partitionStubZ, partitionJambZ, partitionPostZ, partitionFrontY;
            public float[] partitionPostYs;
        }

        /// <summary>The written pieces' record (make_tavern_rooms.py).</summary>
        public static RoomPiecesRecord ReadRoomPieces()
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), Rooms.PiecesRecordPath);
            if (!File.Exists(full)) throw new Refusal($"no {Rooms.PiecesRecordPath}; run make_tavern_rooms.py.");
            var rec = JsonUtility.FromJson<RoomPiecesRecord>(File.ReadAllText(full));
            if (rec?.pieces == null || rec.pieces.Length == 0) throw new Refusal($"{Rooms.PiecesRecordPath} lists no pieces.");
            return rec;
        }

        /// <summary>Stand the drawn partition and stair over the barroom's picture and the stairwell and closet
        /// over the flat's, each at its anchor. The ground floor's draw over its room at a fixed order (the room
        /// is buried in the footprint); the flat's join the Y-sort band at the floor's far edge, as the flat's
        /// own picture does. Returns how many.</summary>
        static int StandRoomPieces(Transform building, Transform ground, Transform upper, Vector2 lift)
        {
            var room = building.Find(BuildingInteriorStander.RoomChildName)?.GetComponent<SpriteRenderer>()
                       ?? throw new Refusal("the stood barroom has no room picture.");
            var upperRoom = building.Find(BuildingInteriorStander.UpperRoomChildName)?.GetComponent<SpriteRenderer>()
                            ?? throw new Refusal("the stood flat has no room picture.");
            int n = 0;
            foreach (RoomPieceEntry e in ReadRoomPieces().pieces)
            {
                bool flat = e.storey == 1;
                var go = new GameObject(e.stem);
                go.transform.SetParent(flat ? upper : ground, false);
                go.transform.localPosition = new Vector2(e.anchorX, e.anchorY) + (flat ? lift : Vector2.zero);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite($"{InteriorArtFolder}/{e.stem}.png");
                SpriteRenderer under = flat ? upperRoom : room;
                sr.sharedMaterial = under.sharedMaterial;
                sr.sortingLayerID = under.sortingLayerID;
                if (flat)
                {
                    sr.sortingOrder = InteriorCatalog.PropSortingOrder;
                    go.AddComponent<YSortSprite>().SortPivotYOffset = FloorPieceSortY - e.anchorY;
                }
                else sr.sortingOrder = room.sortingOrder + RoomPieceOrderOverRoom;
                n++;
            }
            return n;
        }

        /// <summary>Stand the flat's kitchen and bathroom (<see cref="FlatFixtures"/>) under the storey above's
        /// furniture, the way <see cref="InteriorFixturePlacement.StandInterior"/> stands a house's: the plan row
        /// to the storey's footprint, the art turned to its wall, the interact named by the row's id. Returns
        /// how many.</summary>
        static int StandFlatFixtures(BuildingInterior interior, Transform upper)
        {
            InteriorFootprint footprint = interior.FootprintFor(1);
            int n = 0;
            foreach (RoomFixturePlan.Row row in FlatFixtures)
            {
                InteriorFixturePlacement.Site site = InteriorFixturePlacement.SiteOf(row);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(site.Prefab)
                             ?? throw new Refusal($"{site.Prefab} is missing.");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, upper);
                go.name = site.Name;
                Vector2 world = footprint.ModelToWorld(InteriorFixturePlacement.ModelPoint(footprint, site));
                go.transform.position = new Vector3(world.x, world.y, 0f);
                int modelWall = InteriorFixturePlacement.ModelWall(footprint, site);
                var art = go.GetComponentInChildren<ApplianceArt>(true);
                if (modelWall >= 0 && art != null)
                {
                    var aso = new SerializedObject(art);
                    aso.FindProperty("_wallOffset").intValue = modelWall;
                    aso.ApplyModifiedPropertiesWithoutUndo();
                }
                MonoBehaviour point = site.InteractId != null ? InteriorFixturePlacement.IdComponentOf(go) : null;
                if (point != null)
                {
                    var so = new SerializedObject(point);
                    so.FindProperty("_id").stringValue = site.InteractId;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                n++;
            }
            return n;
        }

        /// <summary>What standing the ground-floor stove does: nothing, adds it, or rewrites it.</summary>
        public enum StoveChange { Unchanged, Added, Updated }

        /// <summary>
        /// Stand the ground-floor stove (<see cref="BarStove"/>) under the barroom's furniture root
        /// <paramref name="ground"/>, the way <see cref="StandFlatFixtures"/> stands the flat's: the kit's Stove
        /// prefab, backed onto the back wall, its interact named by the row's id; at <see cref="StoveOffset"/>. Found
        /// by its name among the root's direct children; written only where it differs. With
        /// <paramref name="apply"/> false nothing is touched.
        /// </summary>
        public static StoveChange StandTheStove(Transform ground, BuildingInterior interior, bool apply)
        {
            InteriorFixturePlacement.Site site = InteriorFixturePlacement.SiteOf(BarStove);
            int wall = InteriorFixturePlacement.ModelWall(interior.FootprintFor(0), site);
            List<Transform> found = ground.Cast<Transform>().Where(t => t.name == site.Name).ToList();
            if (found.Count > 1) throw new Refusal($"the barroom's furniture has {found.Count} '{site.Name}'s.");
            GameObject go = found.Count == 1 ? found[0].gameObject : null;
            StoveChange change = go == null ? StoveChange.Added : StoveMatches(go, site, wall) ? StoveChange.Unchanged : StoveChange.Updated;
            if (!apply || change == StoveChange.Unchanged) return change;
            if (go != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) != site.Prefab)
            {
                Object.DestroyImmediate(go);
                go = null;
            }
            if (go == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(site.Prefab) ?? throw new Refusal($"{site.Prefab} is missing.");
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ground);
                go.name = site.Name;
            }
            go.transform.localPosition = new Vector3(StoveOffset.x, StoveOffset.y, 0f);
            var art = go.GetComponentInChildren<ApplianceArt>(true) ?? throw new Refusal($"{site.Prefab} has no ApplianceArt.");
            var aso = new SerializedObject(art);
            aso.FindProperty("_wallOffset").intValue = wall;
            aso.ApplyModifiedPropertiesWithoutUndo();
            MonoBehaviour point = InteriorFixturePlacement.IdComponentOf(go) ?? throw new Refusal($"{site.Prefab} has no interact id.");
            var so = new SerializedObject(point);
            so.FindProperty("_id").stringValue = site.InteractId;
            so.ApplyModifiedPropertiesWithoutUndo();
            return change;
        }

        static bool StoveMatches(GameObject go, InteriorFixturePlacement.Site site, int wall)
        {
            const float Tolerance = 1e-4f;
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) != site.Prefab) return false;
            if (((Vector2)go.transform.localPosition - StoveOffset).sqrMagnitude > Tolerance * Tolerance) return false;
            var art = go.GetComponentInChildren<ApplianceArt>(true);
            if (art == null || new SerializedObject(art).FindProperty("_wallOffset").intValue != wall) return false;
            MonoBehaviour point = InteriorFixturePlacement.IdComponentOf(go);
            return point != null && new SerializedObject(point).FindProperty("_id").stringValue == site.InteractId;
        }

        /// <summary>Move the tavern's own <paramref name="name"/> under <paramref name="root"/> to where
        /// <see cref="Furniture"/> says (the flat's lifted by <paramref name="lift"/>). Returns whether it moved (or,
        /// with <paramref name="apply"/> false, would).</summary>
        public static bool MoveOwnPiece(Transform root, string name, Vector2 lift, bool apply)
        {
            Piece own = Furniture.FirstOrDefault(p => p.Name == name);
            if (own.Name != name) throw new Refusal($"'{name}' is not in the tavern's furniture list.");
            List<Transform> found = root.Cast<Transform>().Where(t => t.name == name && t.GetComponent<SetPiecePlacement>() == null).ToList();
            if (found.Count != 1) throw new Refusal($"the prefab has {found.Count} '{name}' under {root.name}; expected one.");
            Vector2 want = own.Offset + (own.Level == 1 ? lift : Vector2.zero);
            Transform t = found[0];
            if (((Vector2)t.localPosition - want).sqrMagnitude <= 1e-8f) return false;
            if (apply) t.localPosition = new Vector3(want.x, want.y, t.localPosition.z);
            return true;
        }

        /// <summary>Stand one of the tavern's own pieces where and as <see cref="Furniture"/> says, its facing too: its
        /// place, its picture for that facing and its collider turned with it (as <see cref="Furnish"/> stands it).
        /// With <paramref name="apply"/>, writes exactly that. Returns true when anything differs.</summary>
        public static bool PlaceOwnPiece(Transform root, string name, bool apply)
        {
            Piece own = Furniture.FirstOrDefault(p => p.Name == name);
            if (own.Name != name) throw new Refusal($"'{name}' is not in the tavern's furniture list.");
            if (own.Level != 0) throw new Refusal($"'{name}' is upstairs; only ground-floor pieces are placed here.");
            List<Transform> found = root.Cast<Transform>().Where(t => t.name == name && t.GetComponent<SetPiecePlacement>() == null).ToList();
            if (found.Count != 1) throw new Refusal($"the prefab has {found.Count} '{name}' under {root.name}; expected one.");
            Transform t = found[0];
            var sr = t.GetComponent<SpriteRenderer>() ?? throw new Refusal($"'{name}' has no picture.");
            PieceDefRow row = PieceDefRows.FirstOrDefault(r => r.Sheet.Stem == own.Sheet.Stem);
            PropPieceDef def = row.Id != null ? AssetDatabase.LoadAssetAtPath<PropPieceDef>(row.AssetPath) : null;
            Sprite sprite = def != null && def.Sprites.Length > own.Facing && def.Sprites[own.Facing] != null
                ? def.Sprites[own.Facing]
                : LoadSprite(own.Sheet.Path, SpriteName(own.Sheet.Stem, own.Facing));
            if (sprite == null) throw new Refusal($"no picture for '{name}' facing {own.Facing}.");
            Vector2[] path = null;
            if (own.Solid)
                path = def != null && def.Colliders.Length > 0 ? Turned(def.Colliders[0].Points, own.Facing) : Box(own.Sheet, own.Facing);
            var col = t.GetComponent<PolygonCollider2D>();
            if (own.Solid && col == null) throw new Refusal($"'{name}' is solid but has no collider.");

            bool moved = ((Vector2)t.localPosition - own.Offset).sqrMagnitude > 1e-8f;
            bool redrawn = sr.sprite != sprite;
            bool reshaped = false;
            if (path != null)
            {
                Vector2[] now = col.pathCount == 1 ? col.GetPath(0) : null;
                reshaped = now == null || now.Length != path.Length ||
                           now.Where((p, i) => (p - path[i]).sqrMagnitude > 1e-8f).Any();
            }
            if (!(moved || redrawn || reshaped)) return false;
            if (apply)
            {
                t.localPosition = new Vector3(own.Offset.x, own.Offset.y, t.localPosition.z);
                sr.sprite = sprite;
                if (path != null)
                {
                    col.pathCount = 1;
                    col.SetPath(0, path);
                }
            }
            return true;
        }

        // ---- the night glass -------------------------------------------------------------------------

        /// <summary>The barroom's window glass at night, drawn over the room's own panes.</summary>
        public const string NightGlassName = "night glass";

        /// <summary>Written by <see cref="StandNightGlass"/> from the baked barroom, never painted by hand.</summary>
        public const string NightGlassPath = InteriorArtFolder + "/InteriorNightGlass_stPetersTavern.png";

        /// <summary>The room kit paints window glass as the pale sky of the day: (207, 230, 232) with a lighter
        /// sheen of (223, 240, 241) in Interior_stPetersTavern.png. The frames, the trim and the cream skirting
        /// beside them are as light, but grey or cream: never bluer than they are red. These two keys tell them
        /// apart.</summary>
        public const int GlassMinGreenAndBlue = 180, GlassMinBlueOverRed = 10;

        /// <summary>True for a pixel of the room's window glass.</summary>
        public static bool IsGlass(Color32 c) =>
            c.a > 0 && c.g >= GlassMinGreenAndBlue && c.b >= GlassMinGreenAndBlue && c.b - c.r >= GlassMinBlueOverRed;

        /// <summary>
        /// <b>From inside at night a window is dark glass.</b> The barroom's art paints its panes the pale day sky,
        /// so under the night grade they read pale grey from inside while the lit-window picture glows outside.
        /// This writes a picture of the room's glass alone, recoloured to <see cref="TavernDef.NightGlassColour"/>
        /// with each pixel's own sheen kept, at the room picture's own pivot and scale, and stands it just over the
        /// room in the furniture (so it shows only while someone is inside). It is switched with the lamps.
        /// </summary>
        static GameObject StandNightGlass(Transform building, Transform furniture, TavernDef def)
        {
            Transform roomTransform = building.Find(BuildingInteriorStander.RoomChildName)
                                      ?? throw new Refusal("the stood barroom has no room picture.");
            var room = roomTransform.GetComponent<SpriteRenderer>();
            if (room == null || room.sprite == null) throw new Refusal("the barroom's room picture has no sprite.");
            Sprite roomSprite = room.sprite;
            if (!Mathf.Approximately(roomSprite.pixelsPerUnit, PixelsPerUnit))
                throw new Refusal($"the barroom is drawn at {roomSprite.pixelsPerUnit} px/m, not {PixelsPerUnit}.");

            int panes = WriteNightGlass(roomSprite, def.NightGlassColour);
            SliceSingle(NightGlassPath, new Vector2(roomSprite.pivot.x / roomSprite.rect.width,
                                                    roomSprite.pivot.y / roomSprite.rect.height));

            var glass = new GameObject(NightGlassName);
            glass.transform.SetParent(furniture, false);
            glass.transform.localPosition = roomTransform.localPosition - furniture.localPosition;
            glass.transform.localScale = roomTransform.localScale;
            var sr = glass.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(NightGlassPath);
            sr.sharedMaterial = room.sharedMaterial;
            sr.sortingLayerID = room.sortingLayerID;
            sr.sortingOrder = room.sortingOrder + 1;
            glass.SetActive(false);
            Debug.Log($"[StPetersTavern] Night glass over {panes} pixel(s) of the barroom's panes.");
            return glass;
        }

        /// <summary>Writes <see cref="NightGlassPath"/> from the room picture's cell: the glass pixels in
        /// <paramref name="night"/>, scaled by each one's shade over the glass's mean shade, the rest clear.
        /// Returns how many glass pixels it found.</summary>
        static int WriteNightGlass(Sprite roomSprite, Color night)
        {
            string sheet = AssetDatabase.GetAssetPath(roomSprite.texture);
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sheet)))
                    throw new Refusal($"could not read {sheet}.");
                Rect r = roomSprite.rect;
                int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
                int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
                Color32[] px = source.GetPixels32();

                float shadeSum = 0f;
                int found = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[(y0 + y) * source.width + x0 + x];
                        if (!IsGlass(c)) continue;
                        shadeSum += c.r + c.g + c.b;
                        found++;
                    }
                if (found == 0) throw new Refusal($"no window glass found in the barroom's picture in {sheet}.");
                float meanShade = shadeSum / found;

                var output = new Texture2D(w, h, TextureFormat.RGBA32, false);
                try
                {
                    var outPx = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[(y0 + y) * source.width + x0 + x];
                            if (!IsGlass(c)) continue;
                            float sheen = (c.r + c.g + c.b) / meanShade;
                            outPx[y * w + x] = (Color32)new Color(Mathf.Clamp01(night.r * sheen),
                                                                  Mathf.Clamp01(night.g * sheen),
                                                                  Mathf.Clamp01(night.b * sheen), 1f);
                        }
                    output.SetPixels32(outPx);
                    output.Apply(false);
                    File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), NightGlassPath),
                                       output.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(output); }
                AssetDatabase.ImportAsset(NightGlassPath, ImportAssetOptions.ForceUpdate);
                return found;
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>The front: the board and its two lamps on the wall above the porch hood, the backroom's delivery door over the east window with its kegs and a
        /// crate beside it, and the bench by the door. Written onto the front's Def so its pieces are the art
        /// drop's and its dusk hour is the tavern's.</summary>
        static void ConfigureFront(StoreFrontDef front, TavernDef def)
        {
            TavernPrefabFacts facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath);
            int shellOrder = facts.OrderAt(Site.y);
            var lampLeft = LoadSprite(LampLeftPath);
            var lampRight = LoadSprite(LampRightPath);
            front.LitFromHour = def.LampsLitFromHour;
            front.Pieces = new List<StoreFrontPiece>
            {
                // No lit-window pictures: the shell's own emitter sheet lights both storeys' windows, gated by the
                // tavern's hours (TavernLamps), so a second picture over them would only double the glow.
                // The backroom's street door for deliveries, drawn over the facade's east ground window at the
                // shell's own size and pivot (make_tavern_rooms.py). A picture on the wall: the house has one
                // doorway, the front door, and this one is staff's, so it does not open.
                new StoreFrontPiece
                {
                    Id = "front.delivery_door", Sprite = LoadSprite(DeliveryDoorPath), Offset = Vector2.zero,
                    SortingOrder = shellOrder + 1, HideWhileInside = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.sign", Sprite = LoadSprite(SignPath), Offset = SignOffset, SortingOrder = shellOrder + 1,
                    HideWhileInside = true, NightSprite = LoadSprite(SignNightPath),
                    // Its lamps go out at closing, so the board they light goes dark with them.
                    NightOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.sign_lamp_left", Sprite = lampLeft, Offset = new Vector2(-LampAcross, LampUp),
                    SortingOrder = shellOrder + 2, HideWhileInside = true, Glows = true,
                    GlowOffset = new Vector2(LampGlowAcross, LampGlowUp), GlowsOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.sign_lamp_right", Sprite = lampRight, Offset = new Vector2(LampAcross, LampUp),
                    SortingOrder = shellOrder + 2, HideWhileInside = true, Glows = true,
                    GlowOffset = new Vector2(-LampGlowAcross, LampGlowUp), GlowsOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.bench", Sprite = LoadSprite(BenchPath, SpriteName("TavernFront_Bench", 0)),
                    Offset = BenchOffset, SortingOrder = facts.OrderAt(Site.y + BenchOffset.y),
                },
                Yard("front.keg_by_the_delivery_door", Keg, YardKegOffset, facts),
                Yard("front.keg_by_the_delivery_door_2", Keg, YardKeg2Offset, facts),
                Yard("front.crate_by_the_delivery_door", Crate, YardCrateOffset, facts),
            };
            EditorUtility.SetDirty(front);
            AssetDatabase.SaveAssets();
        }

        /// <summary>A prop stood on the ground in front of the house (no collider: the yard's own pieces do not
        /// block, and the path to the door stays open), ranked by its foot.</summary>
        static StoreFrontPiece Yard(string id, PropSheet sheet, Vector2 offset, TavernPrefabFacts facts) =>
            new StoreFrontPiece
            {
                Id = id, Sprite = LoadSprite(sheet.Path, SpriteName(sheet.Stem, 0)), Offset = offset,
                SortingOrder = facts.OrderAt(Site.y + offset.y),
            };

        /// <summary>The backroom's street door over the facade's east window (make_tavern_rooms.py).</summary>
        public const string DeliveryDoorPath = ArtFolder + "/TavernFront_DeliveryDoor.png";

        /// <summary>The board's foot over the door hood, in the clear shingle band between the storeys (the art
        /// drop's README; round 5 raised the eaves, so the band is measured off the new cell 2).</summary>
        public static readonly Vector2 SignOffset = new Vector2(0f, SignFootUp);
        public const float SignFootUp = 0.1875f;
        /// <summary>The gooseneck lamps over the board's ends, and where each bulb's light hangs. Each stands two
        /// texels in from its end of the board, as over LeBlanc's: the board is THE DORY &amp; LANTERN, 116 texels
        /// wide (make_tavern_pieces.py), so 56 texels out from the middle at 32 a metre. The same rise over the
        /// board's foot as before round 5.</summary>
        public const float LampAcross = 1.75f, LampUp = SignFootUp + LampRiseOverBoardFoot,
                           LampGlowAcross = 0.109f, LampGlowUp = 0.016f;
        /// <summary>The lamps' height over the board's foot (0.9375 over a foot at 0.5625 before round 5).</summary>
        public const float LampRiseOverBoardFoot = 0.375f;
        /// <summary>How far in from each end of the board its lamp stands, metres (two texels).</summary>
        public const float LampInsetFromBoardEnd = 0.0625f;
        /// <summary>The bench against the front wall between the door and the middle east window.</summary>
        public static readonly Vector2 BenchOffset = new Vector2(1.8f, -3.05f);
        /// <summary>Two kegs and a crate against the front wall west of the delivery door, clear of its step.</summary>
        public static readonly Vector2 YardKegOffset = new Vector2(3.3f, -3.15f),
                                       YardKeg2Offset = new Vector2(3.62f, -3.3f),
                                       YardCrateOffset = new Vector2(3.95f, -3.2f);

        /// <summary>Stand the prefab at <see cref="Site"/> for a moment and check the seats, the furniture and the
        /// junction against the rooms it really has: each piece on its own storey's floor, the barroom's and the
        /// backroom's on their side of the partition. Refuses a seat or a piece out of place, or a junction off
        /// the door.</summary>
        public static string CheckAgainstTheRoom()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                         ?? throw new Refusal($"no prefab at {PrefabPath}.");
            var go = (GameObject)Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(Site.x, Site.y, 0f);
                var bi = go.GetComponent<BuildingInterior>();
                InteriorFootprint floor = bi.FootprintFor(0);
                InteriorFootprint flat = bi.FootprintFor(1);
                Vector2 lift = UpperLift(bi);
                var log = new StringBuilder();
                foreach (TavernStationRow row in Rows(Site, StairFactsOf(bi, Site)))
                {
                    InteriorFootprint on = row.Storey == 1 ? flat : floor;
                    if (!on.Contains(row.Position, SeatInsetMetres))
                        throw new Refusal($"{row.Id} at {row.Position} is not {SeatInsetMetres} m inside the tavern's " +
                                          $"{(row.Storey == 1 ? "flat" : "floor")}.");
                    log.Append($"{row.Id} {row.Position} ok; ");
                }
                foreach (Piece p in Furniture)
                {
                    InteriorFootprint on = p.Level == 1 ? flat : floor;
                    Vector2 at = Site + p.Offset + (p.Level == 1 ? lift : Vector2.zero);
                    if (!on.Contains(at, p.Lamp ? LampInsetMetres : 0.1f))
                        throw new Refusal($"the {p.Name} at {at} is not on the tavern's {(p.Level == 1 ? "flat's" : "")} floor.");
                    (float x0, float x1) = Rooms.Span(p.Room);
                    if (p.Offset.x < x0 || p.Offset.x > x1)
                        throw new Refusal($"the {p.Name} at x {p.Offset.x} is not in the {p.Room} ({x0}..{x1}).");
                }
                Vector2 door = bi.DoorWorld;
                Vector2 yard = door + Vector2.down * DooryardStrideMetres;
                float off = Vector2.Distance(yard, Dooryard);
                if (off > DooryardToleranceMetres)
                    throw new Refusal($"the junction {Dooryard} is {off:0.00} m from a stride in front of the door ({yard}).");
                log.Append($"door {door}, junction {Dooryard} ({off:0.00} m off the stride), flat {lift.y:0.###} up");
                return log.ToString();
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the scene -------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Write the Patches (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Apply the Patches")]
        public static void Apply() => Run(true);

        public static List<LayerPatch> Run(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string check = CheckAgainstTheRoom();
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);

            LayerPatch instance = PlanTavernInstance(scene, facts, BuildingName, Site);
            scene = instance.Apply(scene);
            long interior = TavernInteriorId(scene, facts, BuildingName);
            LayerPatch routines = PlanTavernRoutines(scene, interior, Rows(Site), StPetersRoutines.LaneTavern, Dooryard,
                                                     StPetersRoutines.LaneGreen);
            scene = routines.Apply(scene);
            // Round 5: the keeper who lives over it, stood among the islanders at the door-yard and listed with
            // the interactor (StPetersLayerRefresh.TavernKeeper).
            LayerPatch keeper = PlanTavernKeeper(scene, Dooryard, new EditorTavernKeeperAssets());
            scene = keeper.Apply(scene);
            LayerPatch register = RegisterTavernKeeper(scene);
            scene = register.Apply(scene);
            var patches = new List<LayerPatch> { instance, routines, keeper, register };

            string after = scene.Render();
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            for (int i = 0; i < patches.Count; i++)
                File.WriteAllText(Path.Combine(PatchFolder, $"{i:00}.{patches[i].Step}.{patches[i].Root}.yaml"), patches[i].ToYaml(), utf8);
            if (apply && after != before) File.WriteAllText(ScenePath, after, utf8);
            if (apply) AssetDatabase.Refresh();
            Debug.Log($"[StPetersTavern] {(apply ? "Applied" : "Dry run")} ({check}):\n" +
                      string.Join("\n", patches.Select(p => p.Summary())));
            return patches;
        }

        /// <summary>Batch: build the prefab, patch the scene, keep the plant field off the new floor.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.ApplyBatch</c></summary>
        public static void ApplyBatch()
        {
            try
            {
                BuildPrefab();
                AssetDatabase.Refresh();
                Run(true);
                StPetersBuildingClearance.ApplyToGround();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Batch, round 5 in one pass: slice the drawn room pieces, author the keeper's routine and dress
        /// him (his outfit's skin and build), then build the prefab and patch the scene as <see cref="ApplyBatch"/>.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.KeeperBatch</c></summary>
        public static void KeeperBatch()
        {
            try
            {
                SliceArt();
                AssetDatabase.Refresh();
                RoutineDefsBuilder.Build();
                CharacterOutfitsBuilder.Build();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                BuildPrefab();
                AssetDatabase.Refresh();
                Run(true);
                StPetersBuildingClearance.ApplyToGround();
                AssetDatabase.SaveAssets();
                Debug.Log("[StPetersTavern] KeeperBatch OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
